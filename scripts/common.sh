# Shared helpers for install.sh, uninstall.sh and the tests on macOS and Linux. Source it; it does nothing by itself.
# The Windows version is common.ps1.

# ---- messages -----------------------------------------------------------------------------
if [ -t 1 ]; then C_CYAN=$'\e[36m'; C_GREEN=$'\e[32m'; C_YELLOW=$'\e[33m'; C_RED=$'\e[31m'; C_GRAY=$'\e[90m'; C_OFF=$'\e[0m'
else C_CYAN=; C_GREEN=; C_YELLOW=; C_RED=; C_GRAY=; C_OFF=; fi
title() { local dashes; dashes=$(printf '%*s' "${#1}" '' | tr ' ' '-'); printf '\n  %s%s%s\n  %s%s%s\n' "$C_CYAN" "$1" "$C_OFF" "$C_CYAN" "$dashes" "$C_OFF"; }
step()  { printf '\n  > %s\n' "$1"; }
ok()    { printf '    %sOK%s  %s\n' "$C_GREEN" "$C_OFF" "$1"; }
info()  { printf '        %s%s%s\n' "$C_GRAY" "$1" "$C_OFF"; }
warn()  { printf '    %s!   %s%s\n' "$C_YELLOW" "$1" "$C_OFF"; }
fail()  { printf '\n    %sX   %s%s\n\n' "$C_RED" "$1" "$C_OFF" >&2; exit 1; }
ask()   { local a; read -r -p "    ?   $1 (Y/N) " a; [[ "$a" =~ ^[[:space:]]*[yYsS] ]]; }

# ---- the system ---------------------------------------------------------------------------
detect_os() {
    case "$(uname -s)" in
        Darwin) echo mac ;;
        Linux)  echo linux ;;
        *) fail 'This setup is for macOS and Linux. On Windows, double-click Install.cmd.' ;;
    esac
}
OS=$(detect_os)

default_profile_dir() {
    if [ "$OS" = mac ]; then echo "$HOME/Library/Application Support/LibreOffice/4"
    else echo "${XDG_CONFIG_HOME:-$HOME/.config}/libreoffice/4"; fi
}

# Where the install record (and the folder macro's log) go. Same name as on Windows.
default_app_dir() {
    if [ "$OS" = mac ]; then echo "$HOME/Library/Application Support/364 LibreOffice"
    else echo "${XDG_DATA_HOME:-$HOME/.local/share}/364 LibreOffice"; fi
}

default_documents_dir() {
    local d=
    if [ "$OS" = linux ] && command -v xdg-user-dir >/dev/null 2>&1; then d=$(xdg-user-dir DOCUMENTS 2>/dev/null); fi
    # xdg-user-dir answers $HOME when no Documents folder is set up.
    if [ -z "$d" ] || [ "$d" = "$HOME" ]; then d="$HOME/Documents"; fi
    echo "$d"
}

# ---- LibreOffice --------------------------------------------------------------------------
# Prints the full path of soffice, or nothing.
find_soffice() {
    local p
    if [ "$OS" = mac ]; then
        for p in "/Applications/LibreOffice.app/Contents/MacOS/soffice" "$HOME/Applications/LibreOffice.app/Contents/MacOS/soffice"; do
            if [ -x "$p" ]; then echo "$p"; return; fi
        done
        return
    fi
    for p in soffice libreoffice; do
        if command -v "$p" >/dev/null 2>&1; then
            p=$(readlink -f "$(command -v "$p")")
            # Some distros link to a launcher script outside the program folder.
            case "$p" in */program/soffice) echo "$p"; return ;; esac
            for d in /usr/lib/libreoffice /usr/lib64/libreoffice /opt/libreoffice*; do
                if [ -x "$d/program/soffice" ]; then echo "$d/program/soffice"; return; fi
            done
        fi
    done
    for d in /usr/lib/libreoffice /usr/lib64/libreoffice /opt/libreoffice*; do
        if [ -x "$d/program/soffice" ]; then echo "$d/program/soffice"; return; fi
    done
}

# Flatpak and Snap keep LibreOffice and its profile in a sandbox this setup does not reach.
sandboxed_libreoffice() {
    if command -v flatpak >/dev/null 2>&1 && flatpak info org.libreoffice.LibreOffice >/dev/null 2>&1; then echo Flatpak; return; fi
    if command -v snap >/dev/null 2>&1 && snap list libreoffice >/dev/null 2>&1; then echo Snap; fi
}

unopkg_for() { echo "$(dirname "$1")/unopkg"; }

# The helper for what bash can't do well (file URLs, XML, JSON). Perl comes with macOS and every common Linux.
command -v perl >/dev/null 2>&1 || fail 'Perl was not found. Install perl and run this setup again.'
lo364() { perl "$ROOT/scripts/lo364.pl" "$@"; }

# Zips extension/ into an .oxt, leaving out the named files (and their manifest entries).
make_oxt() {
    local src=$1 dst=$2; shift 2
    local tmp f; tmp=$(mktemp -d "${TMPDIR:-/tmp}/364oxt.XXXXXX")
    cp -R "$src/." "$tmp/"
    for f in "$@"; do
        rm -f "$tmp/$f"
        NAME=$f perl -ni -e 'print unless /full-path="\Q$ENV{NAME}\E"/' "$tmp/META-INF/manifest.xml"
    done
    rm -f "$dst"
    if command -v zip >/dev/null 2>&1; then (cd "$tmp" && zip -qrX "$dst" .)
    elif [ "$OS" = mac ]; then ditto -c -k --norsrc "$tmp" "$dst"
    elif command -v python3 >/dev/null 2>&1; then python3 -c 'import shutil, sys; shutil.make_archive(sys.argv[1], "zip", sys.argv[2])' "${dst%.oxt}" "$tmp" && mv "${dst%.oxt}.zip" "$dst"
    else rm -rf "$tmp"; fail 'Neither zip nor python3 was found. Install zip and run this setup again.'; fi
    rm -rf "$tmp"
}

# LibreOffice version, like 7.6.4.1
soffice_version() { "$1" --version 2>/dev/null | grep -Eo '[0-9]+\.[0-9]+(\.[0-9]+)*' | head -n 1; }

# Runs soffice and waits, killing it after N seconds.
run_soffice_timeout() {
    local secs=$1; shift
    "$@" >/dev/null 2>&1 &
    local pid=$! i=0
    while kill -0 "$pid" 2>/dev/null; do
        if [ $i -ge $((secs * 2)) ]; then kill "$pid" 2>/dev/null; sleep 1; kill -9 "$pid" 2>/dev/null; fail 'LibreOffice did not finish in time.'; fi
        sleep 0.5; i=$((i + 1))
    done
    wait "$pid" 2>/dev/null || true
}

# Lists LibreOffice processes that use this profile. The default profile is used by every
# LibreOffice that was not started with -env:UserInstallation.
lo_processes() {
    local profile=$1 url is_default=0
    url=$(lo364 file-url "$profile")
    [ "$(cd "$profile" 2>/dev/null && pwd -P)" = "$(cd "$(default_profile_dir)" 2>/dev/null && pwd -P)" ] && is_default=1
    [ "$profile" = "$(default_profile_dir)" ] && is_default=1
    ps -axo pid=,command= 2>/dev/null | while read -r pid cmd; do
        case "$cmd" in
            */soffice|*/soffice\ *|*/soffice.bin|*/soffice.bin\ *|soffice*) ;;
            *) continue ;;
        esac
        if [[ "$cmd" == *UserInstallation=* ]]; then
            [[ "$cmd" == *"$url"* ]] && echo "$pid"
        elif [ $is_default = 1 ]; then echo "$pid"; fi
    done
}

wait_lo_closed() {
    local profile=$1 unattended=$2
    [ -z "$(lo_processes "$profile")" ] && return
    [ "$unattended" = 1 ] && fail 'LibreOffice is open. Close it and run this again.'
    warn 'LibreOffice is open. Save your work and quit LibreOffice completely.'
    while [ -n "$(lo_processes "$profile")" ]; do
        info 'Waiting for LibreOffice to close... (press Ctrl+C to cancel)'
        sleep 3
    done
    sleep 2
    ok 'LibreOffice is closed'
}

# ---- the start screen app -----------------------------------------------------------------
# Where install.sh puts the app: ~/Applications on macOS; on Linux, the .desktop entry's folder.
default_apps_dir() {
    if [ "$OS" = mac ]; then echo "$HOME/Applications"
    else echo "${XDG_DATA_HOME:-$HOME/.local/share}/applications"; fi
}

# The prebuilt app for this computer in the release ZIP (app/bin/<os>, built by CI), or nothing.
prebuilt_app() {
    if [ "$OS" = mac ]; then
        if [ -d "$ROOT/app/bin/macos/364 LibreOffice.app" ]; then echo "$ROOT/app/bin/macos/364 LibreOffice.app"; fi
        return 0
    fi
    local arch
    case "$(uname -m)" in x86_64|amd64) arch=x64 ;; aarch64|arm64) arch=arm64 ;; *) return 0 ;; esac
    if [ -x "$ROOT/app/bin/linux-$arch/364LibreOffice" ]; then echo "$ROOT/app/bin/linux-$arch"; fi
    return 0
}

# The .NET SDK, for building the app when this copy has no prebuilt one (a developer's clone).
find_dotnet() {
    if command -v dotnet >/dev/null 2>&1; then command -v dotnet
    elif [ -x "$HOME/.dotnet/dotnet" ]; then echo "$HOME/.dotnet/dotnet"; fi
}

# Quits the start screen app if it is running, so it can be replaced or removed.
quit_home_app() {
    pgrep -x 364LibreOffice >/dev/null 2>&1 || return 0
    if [ "$OS" = mac ]; then osascript -e 'quit app "364 LibreOffice"' >/dev/null 2>&1 || true
    else pkill -x 364LibreOffice 2>/dev/null || true; fi
    for _ in $(seq 20); do pgrep -x 364LibreOffice >/dev/null 2>&1 || return 0; sleep 0.25; done
    pkill -x 364LibreOffice 2>/dev/null || true
}
