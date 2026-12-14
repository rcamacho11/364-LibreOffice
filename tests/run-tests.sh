#!/usr/bin/env bash
# Tests 364 LibreOffice end to end on macOS or Linux without touching your own LibreOffice settings.
# The Windows version is run-tests.ps1.
#   1. Static checks: every shell script parses, every XML file is valid, the Python compiles.
#   2. Installs into a brand-new LibreOffice profile and throwaway folders under tests/out.
#   3. Checks the settings, shortcuts and template results inside a private, hidden LibreOffice.
#   4. Opens Writer, Calc, Impress and Draw and checks that the Tabbed ribbon is showing.
#   5. Runs the installer a second time (it must be safe to repeat) and checks again.
#   6. Checks the start screen app: it lists the sample files within 3 seconds and follows files added
#      and deleted while it is open. Skipped when this copy has no app (no app/bin, and no .NET SDK on a Mac).
#   7. Uninstalls and checks that everything is gone except the documents.
# Needs LibreOffice. On Linux also python3 with python3-uno; on macOS the checks run inside LibreOffice,
# because macOS lets LibreOffice's Python run only there. Step 4 opens LibreOffice windows; on Linux
# without a screen it uses xvfb-run when installed and is skipped otherwise.
# Add --keep-output to keep tests/out.
set -uo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
. "$ROOT/scripts/common.sh"
KEEP=0; [ "${1:-}" = --keep-output ] && KEEP=1

OUT="$ROOT/tests/out"
rm -rf "$OUT"; mkdir -p "$OUT"
PROFILE="$OUT/profile"; APP="$OUT/app"; DOCS="$OUT/documents"; APPS="$OUT/apps"
PASS=0; FAIL=0
check() {  # name, then 0 (pass) or anything else (fail), then optional detail
    if [ "$2" = 0 ]; then PASS=$((PASS + 1)); printf '  %sPASS%s  %s\n' "$C_GREEN" "$C_OFF" "$1"
    else FAIL=$((FAIL + 1)); printf '  %sFAIL%s  %s  %s\n' "$C_RED" "$C_OFF" "$1" "${3:-}"; fi
}
t() { "$@" >/dev/null 2>&1; echo $?; }   # runs a command and prints its exit code
section() { printf '\n%s== %s%s\n' "$C_CYAN" "$1" "$C_OFF"; }
count_python() {  # counts the PASS/FAIL lines a Python check printed
    while IFS= read -r line; do
        case "$line" in
            PASS\ *) PASS=$((PASS + 1)); printf '  %s%s%s\n' "$C_GREEN" "$line" "$C_OFF" ;;
            FAIL\ *) FAIL=$((FAIL + 1)); printf '  %s%s%s\n' "$C_RED" "$line" "$C_OFF" ;;
        esac
    done <<< "$1"
}

SOFFICE=$(find_soffice)
[ -n "$SOFFICE" ] || fail 'LibreOffice is not installed.'

# A python3 for static checks. On macOS without developer tools, /usr/bin/python3 only offers to install them.
PY=
if command -v python3 >/dev/null 2>&1; then
    if [ "$OS" = linux ] || [ "$(command -v python3)" != /usr/bin/python3 ] || xcode-select -p >/dev/null 2>&1; then PY=$(command -v python3); fi
fi
if [ "$OS" = linux ]; then
    UNOPY=$PY
    [ -x "$(dirname "$SOFFICE")/python" ] && UNOPY="$(dirname "$SOFFICE")/python"
    [ -n "$UNOPY" ] && "$UNOPY" -c 'import uno' 2>/dev/null || fail 'Python cannot import uno. Install python3-uno.'
fi
PROFILE_URL=$(lo364 file-url "$OUT")/profile

# Runs tests/<script> inside LibreOffice as a macro (macOS) and prints what it reported.
#   in_office <script.py> <headless|visible> <result file> [VAR=value ...]
in_office() {
    local script=$1 mode=$2 result=$3; shift 3
    local dir="$PROFILE/user/Scripts/python" name="lo364_test_$script"
    mkdir -p "$dir"; cp "$ROOT/tests/$script" "$dir/$name"
    local args=(--norestore --nologo "-env:UserInstallation=$PROFILE_URL")
    [ "$mode" = headless ] && args+=(--headless --invisible)
    local try pid i
    for try in 1 2; do
        # A LibreOffice still closing on this profile would take the request and then quit without running it.
        wait_profile_free
        env LO364_RESULT="$result" "$@" "$SOFFICE" "${args[@]}" "vnd.sun.star.script:$name\$run_in_office?language=Python&location=user" >/dev/null 2>&1 &
        pid=$! i=0
        while [ ! -f "$result" ] && kill -0 $pid 2>/dev/null && [ $i -lt 600 ]; do sleep 0.5; i=$((i + 1)); done
        for _ in $(seq 60); do kill -0 $pid 2>/dev/null || break; sleep 0.5; done
        kill $pid 2>/dev/null; wait $pid 2>/dev/null
        [ -f "$result" ] && break
    done
    wait_profile_free
    rm -f "$dir/$name"
    if [ -f "$result" ]; then cat "$result"; else echo 'FAIL  LibreOffice did not run the check'; fi
}
wait_profile_free() {
    local p
    for _ in $(seq 60); do
        p=$(lo_processes "$PROFILE"); [ -z "$p" ] && return
        sleep 0.5
    done
    kill $p 2>/dev/null; sleep 1
}
# The settings checks: prints the PASS/FAIL lines and returns 1 if any failed.
verify_config() {
    local n=$1 log
    if [ "$OS" = mac ]; then log=$(in_office verify_config.py headless "$OUT/verify-$n.txt")
    else log=$("$UNOPY" "$ROOT/tests/verify_config.py" "$SOFFICE" "$PROFILE_URL" 2>&1); fi
    echo "$log"
    ! grep -q '^FAIL' <<< "$log" && grep -q '^PASS' <<< "$log"
}

# 1 -----------------------------------------------------------------------------------------
section 'Static checks'
while IFS= read -r f; do check "shell script parses: ${f#$ROOT/}" "$(t bash -n "$f")"; done \
    < <(find "$ROOT" -path "$OUT" -prune -o \( -name '*.sh' -o -name '*.command' \) -type f -print | sort)
check 'Perl helper compiles' "$(t perl -c "$ROOT/scripts/lo364.pl")"
while IFS= read -r f; do
    check "XML is valid: $(basename "$f")" "$(t perl -e 'local $/; $_ = <>; exit !/\A<\?xml[^>]*\?>\s*<([\w:.-]+)[\s>].*<\/\1>\s*\z/s' "$f")"
done < <(find "$ROOT/extension" \( -name '*.xcu' -o -name '*.xml' \) -type f | sort)
if command -v xmllint >/dev/null 2>&1; then
    while IFS= read -r f; do check "XML parses (xmllint): $(basename "$f")" "$(t xmllint --noout "$f")"; done \
        < <(find "$ROOT/extension" \( -name '*.xcu' -o -name '*.xml' \) -type f | sort)
fi
for f in "$ROOT"/extension/*.xcu; do
    check "manifest lists $(basename "$f")" "$(t grep -qF "\"$(basename "$f")\"" "$ROOT/extension/META-INF/manifest.xml")"
done
if [ -n "$PY" ]; then
    while IFS= read -r f; do
        check "Python compiles: $(basename "$f")" "$(t "$PY" -c 'import ast, sys; ast.parse(open(sys.argv[1], encoding="utf-8").read())' "$f")"
    done < <(find "$ROOT" -path "$OUT" -prune -o -name '*.py' -type f -print | sort)
else echo '  Python compile checks skipped: no python3 (the checks inside LibreOffice still load every test script)'; fi
for f in "$ROOT"/templates/*; do
    enc=$(perl -e '$_ = shift; s/([^A-Za-z0-9._~-])/sprintf("%%%02X", ord $1)/ge; print' "$(basename "$f")")
    check "template referenced by Setup.xcu: $(basename "$f")" "$(t grep -qF "$enc" "$ROOT/extension/Setup.xcu")"
done
check 'managed settings read from common.ps1' "$([ "$(lo364 rules | wc -l)" -ge 10 ]; echo $?)"

# 2 -----------------------------------------------------------------------------------------
section 'Install into a brand-new LibreOffice profile'
INSTALL=("$ROOT/scripts/install.sh" --profile-dir "$PROFILE" --app-dir "$APP" --documents-dir "$DOCS" --apps-dir "$APPS" --unattended)
bash "${INSTALL[@]}" > "$OUT/install-1.log" 2>&1; check 'installer finished' "$?" 'see tests/out/install-1.log'
check 'install record written' "$(t grep -q '"profileDir"' "$APP/364libreoffice-install.json")"
check 'install record names the profile' "$([ "$(lo364 json-get "$APP/364libreoffice-install.json" profileDir)" = "$PROFILE" ]; echo $?)"
for d in Documents Workbooks Presentations Drawings; do check "folder Office Files/$d" "$(t test -d "$DOCS/Office Files/$d")"; done
check 'Jobs.xcu left out (update check stays on)' "$([ -z "$(find "$PROFILE/user/uno_packages" -name Jobs.xcu 2>/dev/null)" ]; echo $?)"

# 3 -----------------------------------------------------------------------------------------
section 'Settings, shortcuts and templates (inside LibreOffice)'
count_python "$(verify_config 1)"

# 4 -----------------------------------------------------------------------------------------
section 'Tabbed ribbon in every app (visible windows)'
RUNNER=()
if [ "$OS" = linux ] && [ -z "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]; then
    if command -v xvfb-run >/dev/null 2>&1; then RUNNER=(xvfb-run -a -s '-screen 0 1600x1000x24'); else RUNNER=(skip); fi
fi
if [ "${RUNNER[0]:-}" = skip ]; then
    echo '  skipped: no screen and no xvfb-run'
else
    for n in 1 2 3; do
        vis="$OUT/visual-$n"; mkdir -p "$vis"
        # No screenshots here, so every app is let through at once.
        for a in writer calc impress draw; do touch "$vis/done-$a"; done
        if [ "$OS" = mac ]; then
            log=$(in_office visual_check.py visible "$vis/log.txt" LO364_OUT="$vis")
        else
            log=$(${RUNNER[@]+"${RUNNER[@]}"} "$UNOPY" "$ROOT/tests/visual_check.py" "$SOFFICE" "$PROFILE_URL" "$vis" 2> "$vis/err.txt")
        fi
        if [ $n = 1 ]; then
            count_python "$log"
            check 'LibreOffice did not crash' "$(t bash -c "! grep -qs Traceback '$vis/err.txt' && ! grep -q 'check stopped' <<< \"\$1\"" _ "$log")" "$(head -c 400 "$vis/err.txt" 2>/dev/null)"
        else
            # The crashes this caught came and went, so switching apps is repeated.
            reached=$(grep -cE '^PASS +[a-z]+ +Tabbed ribbon' <<< "$log")
            check "switching between all four apps, round $n" "$([ "$reached" = 4 ]; echo $?)" "$(grep -m1 '^FAIL' <<< "$log")"
        fi
    done
fi

# 5 -----------------------------------------------------------------------------------------
section 'Run the installer again (must be safe to repeat)'
bash "${INSTALL[@]}" > "$OUT/install-2.log" 2>&1; check 'second install finished' "$?" 'see tests/out/install-2.log'
again=$(verify_config 2); code=$?
check 'all settings still correct after the second install' "$code" "$(grep '^FAIL' <<< "$again" | tr '\n' ';')"

# 6 -----------------------------------------------------------------------------------------
section 'The 364 LibreOffice app'
if [ "$OS" = mac ]; then HOME_BIN="$APPS/364 LibreOffice.app/Contents/MacOS/364LibreOffice"; else HOME_BIN="$APP/app/364LibreOffice"; fi
if [ ! -x "$HOME_BIN" ]; then
    echo '  skipped: this copy has no start screen app for this computer (see the install log)'
else
    check 'app installed' 0
    rec_app=$(lo364 json-get "$APP/364libreoffice-install.json" homeApp)
    check 'install record names the app' "$([ -n "$rec_app" ] && [ -e "$rec_app" ]; echo $?)" "$rec_app"
    if [ "$OS" = linux ]; then
        check 'applications menu entry' "$(t grep -q "^Exec=\"$APP/app/364LibreOffice\"" "$APPS/364-libreoffice.desktop")"
    else
        check 'app is signed (ad hoc)' "$(t codesign --verify --deep "$APPS/364 LibreOffice.app")"
    fi
    # The sample files live in the temp folder: macOS would ask before letting the app read Desktop or Documents.
    demo=$(mktemp -d "${TMPDIR:-/tmp}/lo364-demo.XXXXXX")
    samples=('Budget 2027.xlsx' 'Cover letter.docx' 'Meeting notes.docx' 'Project kickoff.pptx' 'Quarterly report.docx' 'Sales by region.xlsx' 'Training plan.pptx')
    i=0; for f in "${samples[@]}"; do echo x > "$demo/$f"; touch -t "$(perl -MPOSIX -e 'print strftime("%Y%m%d%H%M.%S", localtime(time - 3 * 3600 * $ARGV[0]))' $i)" "$demo/$f"; i=$((i + 1)); done
    timing="$OUT/app-timing.log"
    APP_RUNNER=()
    if [ "$OS" = linux ] && [ -z "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ] && command -v xvfb-run >/dev/null 2>&1; then APP_RUNNER=(xvfb-run -a); fi
    LOHOME_DEMO_ROOT="$demo" LOHOME_TEST_TIMING="$timing" LOHOME_TEST_LANG=en ${APP_RUNNER[@]+"${APP_RUNNER[@]}"} "$HOME_BIN" > "$OUT/app.log" 2>&1 &
    app_pid=$!
    wait_line() { for _ in $(seq 60); do grep -qE "$1" "$timing" 2>/dev/null && return 0; sleep 0.1; done; return 1; }
    n=${#samples[@]}
    wait_line "shown recent=[0-9]+ mine=$n( |$)"
    shown=$(grep -m1 -E "shown recent=[0-9]+ mine=$n( |$)" "$timing" 2>/dev/null)
    check 'app lists every sample file' "$([ -n "$shown" ]; echo $?)" "$(tr '\n' '|' < "$timing" 2>/dev/null)"
    if [ -n "$shown" ]; then ms=${shown%%$'\t'*}; check "files on screen fast ($ms ms after start)" "$([ "$ms" -lt 3000 ]; echo $?)"; fi
    cp "$demo/Meeting notes.docx" "$demo/Added while open.docx"
    wait_line "mine=$((n + 1))( |$)"
    check 'new file shows up while the app is open' "$(t grep -qE "mine=$((n + 1))( |$)" "$timing")"
    rm "$demo/Added while open.docx"
    for _ in $(seq 60); do tail -n 1 "$timing" | grep -qE "mine=$n( |$)" && break; sleep 0.1; done
    check 'deleted file disappears while the app is open' "$(t bash -c "tail -n 1 '$timing' | grep -qE 'mine=$n( |$)'")"
    kill $app_pid 2>/dev/null; wait $app_pid 2>/dev/null
    rm -rf "$demo"
fi

# 7 -----------------------------------------------------------------------------------------
section 'Uninstall'
bash "$ROOT/scripts/uninstall.sh" --app-dir "$APP" --profile-dir "$PROFILE" --unattended > "$OUT/uninstall.log" 2>&1
check 'uninstaller finished' "$?" 'see tests/out/uninstall.log'
check 'install record removed' "$(t test ! -e "$APP")"
check 'templates removed' "$([ -z "$(find "$PROFILE/user/template" -name '364 LibreOffice - *' 2>/dev/null)" ]; echo $?)"
check 'macro removed' "$(t test ! -e "$PROFILE/user/Scripts/python/OfficeFolders.py")"
check 'Office Files folders kept' "$(t test -d "$DOCS/Office Files/Documents")"
check 'app removed' "$(t test ! -e "$APPS/364 LibreOffice.app")"
check 'applications menu entry removed' "$(t test ! -e "$APPS/364-libreoffice.desktop")"
list=$("$(unopkg_for "$SOFFICE")" list "-env:UserInstallation=$PROFILE_URL" 2>&1)
check 'extension removed from LibreOffice' "$(! grep -q local.msoffice.look.and.keys <<< "$list"; echo $?)"

echo
if [ $FAIL = 0 ]; then color=$C_GREEN; else color=$C_RED; fi
printf '  %s%d passed, %d failed%s\n' "$color" $PASS $FAIL "$C_OFF"
if [ $KEEP = 0 ] && [ $FAIL = 0 ]; then rm -rf "$OUT"; fi
[ $FAIL = 0 ]
