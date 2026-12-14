#!/usr/bin/env bash
# Installs 364 LibreOffice on macOS or Linux: makes LibreOffice look and work like Microsoft 365 for the
# current user. The Windows version is install.ps1. Safe to run again: every step replaces what an
# earlier run put there.
#
# The start screen app comes prebuilt in the release ZIP (app/bin/<os>). On macOS it goes to ~/Applications;
# on Linux into the app folder, with an entry in the applications menu. Automatic updates are Windows-only:
# LibreOffice checks for its own updates here (macOS), or the system updates it (Linux).
# The path options exist so the test suite can install into a throwaway profile and folders.
#   --profile-dir DIR  --app-dir DIR  --documents-dir DIR  --apps-dir DIR  --unattended
#   --no-shortcuts     leave out the start screen app
#   --no-auto-update   accepted for the same command line as Windows; nothing to skip
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
. "$ROOT/scripts/common.sh"

PROFILE_DIR=$(default_profile_dir); APP_DIR=$(default_app_dir); DOCUMENTS_DIR=$(default_documents_dir); APPS_DIR=$(default_apps_dir)
UNATTENDED=0; HOME_APP_WANTED=1
while [ $# -gt 0 ]; do
    case "$1" in
        --profile-dir) PROFILE_DIR=$2; shift ;;
        --app-dir) APP_DIR=$2; shift ;;
        --documents-dir) DOCUMENTS_DIR=$2; shift ;;
        --apps-dir) APPS_DIR=$2; shift ;;
        --unattended) UNATTENDED=1 ;;
        --no-shortcuts) HOME_APP_WANTED=0 ;;
        --no-auto-update) ;;
        *) fail "Unknown option: $1" ;;
    esac
    shift
done
mkdir -p "$PROFILE_DIR"
PROFILE_DIR=$(cd "$PROFILE_DIR" && pwd)
USER_DIR="$PROFILE_DIR/user"

title '364 LibreOffice setup'

# 1. LibreOffice ---------------------------------------------------------------------------
step 'Looking for LibreOffice'
SOFFICE=$(find_soffice)
if [ -z "$SOFFICE" ]; then
    warn 'LibreOffice is not installed.'
    sandbox=$(sandboxed_libreoffice)
    [ -n "$sandbox" ] && warn "The $sandbox version of LibreOffice is not supported, because its settings are kept inside the $sandbox sandbox."
    if [ "$OS" = mac ]; then
        if command -v brew >/dev/null 2>&1 && { [ $UNATTENDED = 1 ] || ask 'Install LibreOffice now with Homebrew? It is free and takes a few minutes.'; }; then
            brew install --cask libreoffice
            SOFFICE=$(find_soffice)
        fi
        [ -z "$SOFFICE" ] && fail 'Install LibreOffice from https://www.libreoffice.org/download/ and run this setup again.'
    else
        if   command -v apt-get >/dev/null 2>&1; then cmd='sudo apt-get install libreoffice libreoffice-script-provider-python'
        elif command -v dnf     >/dev/null 2>&1; then cmd='sudo dnf install libreoffice libreoffice-pyuno'
        elif command -v zypper  >/dev/null 2>&1; then cmd='sudo zypper install libreoffice libreoffice-pyuno'
        elif command -v pacman  >/dev/null 2>&1; then cmd='sudo pacman -S libreoffice-fresh'
        else cmd=''; fi
        [ -n "$cmd" ] && info "Install it with:  $cmd"
        fail 'Install LibreOffice (from your package manager or https://www.libreoffice.org/download/) and run this setup again.'
    fi
fi
PROGRAM=$(dirname "$SOFFICE")
VERSION=$(soffice_version "$SOFFICE")
ok "LibreOffice $VERSION in $PROGRAM"
major=${VERSION%%.*}; rest=${VERSION#*.}; minor=${rest%%.*}
if [ -z "$VERSION" ] || [ "$major" -lt 7 ] || { [ "$major" -eq 7 ] && [ "$minor" -lt 6 ]; }; then
    fail '364 LibreOffice needs LibreOffice 7.6 or newer. Update LibreOffice and run this setup again.'
fi
if [ "$OS" = linux ] && [ ! -e "$PROGRAM/pythonscript.py" ]; then
    warn 'LibreOffice has no Python macro support, so new files will not open in Documents/Office Files.'
    info 'Install the package libreoffice-script-provider-python (Debian, Ubuntu) or libreoffice-pyuno (Fedora, openSUSE).'
fi
PROFILE_URL=$(lo364 file-url "$PROFILE_DIR")

# 2. LibreOffice must be closed while its settings are changed ------------------------------
wait_lo_closed "$PROFILE_DIR" $UNATTENDED

# 3. Make sure the LibreOffice profile exists -----------------------------------------------
REG="$USER_DIR/registrymodifications.xcu"
if [ ! -f "$REG" ]; then
    step 'Creating your LibreOffice settings for the first time'
    run_soffice_timeout 180 "$SOFFICE" --headless --norestore --nologo --terminate_after_init "-env:UserInstallation=$PROFILE_URL"
    for _ in $(seq 60); do [ -f "$REG" ] && break; sleep 0.5; done
    [ -f "$REG" ] || fail "LibreOffice did not create its settings in $USER_DIR."
fi

# 4. Clear older personal values for the settings 364 LibreOffice manages ------------------------
#    Values saved in the profile override the extension, so they are removed (after a backup).
#    The update check is left alone: without the Windows updater, LibreOffice's own check stays on.
step 'Clearing old values for the settings 364 LibreOffice sets'
BACKUP="$REG.bak-364libreoffice-$(date +%Y%m%d-%H%M%S)"
cp "$REG" "$BACKUP"
removed=$(lo364 clear-overrides "$REG" --skip UpdateCheck)
ok "$removed old value(s) cleared. Backup: $(basename "$BACKUP")"

# 5. The extension: shortcuts, Tabbed ribbon, Office file types, AutoSave, and more ---------
step 'Installing the 364 LibreOffice extension into LibreOffice'
OXT="${TMPDIR:-/tmp}/364LibreOffice-$$-$RANDOM.oxt"
# Jobs.xcu turns off LibreOffice's update check because the Windows updater replaces it; keep it on here.
make_oxt "$ROOT/extension" "$OXT" Jobs.xcu
if ! out=$("$(unopkg_for "$SOFFICE")" add --force --suppress-license "-env:UserInstallation=$PROFILE_URL" "$OXT" 2>&1); then
    rm -f "$OXT"; fail "LibreOffice refused the extension: $out"
fi
rm -f "$OXT"
ok 'Extension installed'

# 6. Templates (Calibri, Office spacing and margins) and the folder macro -------------------
step 'Adding the Office-style templates and the Office Files macro'
mkdir -p "$USER_DIR/template"
cp -f "$ROOT/templates/"* "$USER_DIR/template/"
# Versions before 1.8 also had a Calc template; it is no longer used (see extension/VCL.xcu).
rm -f "$USER_DIR/template/364 LibreOffice - Excel.ots"
mkdir -p "$USER_DIR/Scripts/python"
cp -f "$ROOT/macros/OfficeFolders.py" "$USER_DIR/Scripts/python/"
ok 'Templates and macro added'

# 7. Documents/Office Files ------------------------------------------------------------------
step 'Creating Documents/Office Files'
for d in Documents Workbooks Presentations Drawings; do mkdir -p "$DOCUMENTS_DIR/Office Files/$d"; done
ok "$DOCUMENTS_DIR/Office Files"

# 8. The 364 LibreOffice start screen app -----------------------------------------------------
HOME_APP=; DESKTOP_ENTRY=
if [ $HOME_APP_WANTED = 1 ]; then
    step 'Adding the 364 LibreOffice app'
    src=$(prebuilt_app)
    if [ -z "$src" ] && [ "$OS" = mac ] && [ -n "$(find_dotnet)" ] && command -v swift >/dev/null 2>&1; then
        # A developer's copy: no prebuilt app, but the .NET SDK is here, so build it.
        info 'Building it from source (a minute or two)...'
        build="${TMPDIR:-/tmp}/364LibreOffice-build-$$"
        dotnet_dir=$(dirname "$(find_dotnet)")
        if DOTNET_ROOT="$dotnet_dir" PATH="$dotnet_dir:$PATH" bash "$ROOT/app/tools/make-mac-app.sh" --out "$build" > "$build.log" 2>&1
        then src="$build/364 LibreOffice.app"
        else warn "The build failed; see $build.log"; fi
    fi
    if [ -z "$src" ]; then
        warn 'This copy of 364 LibreOffice has no start screen app for this computer, so it was skipped.'
        info 'The release ZIP on GitHub includes it. Open Writer, Calc or Impress from your apps as usual.'
    elif [ "$OS" = mac ]; then
        quit_home_app
        HOME_APP="$APPS_DIR/364 LibreOffice.app"
        mkdir -p "$APPS_DIR"; rm -rf "$HOME_APP"; cp -R "$src" "$HOME_APP"
        # Our own copy from a downloaded ZIP: without this, macOS refuses to open the unsigned app the first time.
        xattr -dr com.apple.quarantine "$HOME_APP" 2>/dev/null || true
        /System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister -f "$HOME_APP" 2>/dev/null || true
        ok "$HOME_APP"
    else
        quit_home_app
        HOME_APP="$APP_DIR/app"
        rm -rf "$HOME_APP"; mkdir -p "$HOME_APP"
        cp -R "$src/." "$HOME_APP/"
        cp "$ROOT/docs/assets/readme/logo.svg" "$HOME_APP/364libreoffice.svg"
        DESKTOP_ENTRY="$APPS_DIR/364-libreoffice.desktop"
        mkdir -p "$APPS_DIR"
        {
            echo '[Desktop Entry]'
            echo 'Type=Application'
            echo 'Name=364 LibreOffice'
            echo 'GenericName=Office start screen'
            echo 'Comment=Create and open documents, workbooks and presentations'
            echo "Exec=\"$HOME_APP/364LibreOffice\""
            echo "Icon=$HOME_APP/364libreoffice.svg"
            echo 'Terminal=false'
            echo 'Categories=Office;'
            echo 'StartupWMClass=364LibreOffice'
        } > "$DESKTOP_ENTRY"
        chmod +x "$DESKTOP_ENTRY"
        if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database "$APPS_DIR" >/dev/null 2>&1 || true; fi
        ok "$HOME_APP, in the applications menu as 364 LibreOffice"
    fi
fi
step 'Automatic updates'
if [ "$OS" = mac ]; then info 'LibreOffice checks for its own updates.'
else info 'LibreOffice is updated with the rest of your system.'; fi

# 9. Remember what was installed, for Uninstall.command --------------------------------------
mkdir -p "$APP_DIR"
j() { lo364 json-str "$1"; }
cat > "$APP_DIR/364libreoffice-install.json" <<EOF
{
    "installed": $(j "$(date +%Y-%m-%dT%H:%M:%S)"),
    "version": $(j "$(lo364 version)"),
    "profileDir": $(j "$PROFILE_DIR"),
    "appDir": $(j "$APP_DIR"),
    "homeApp": $(j "$HOME_APP"),
    "desktopEntry": $(j "$DESKTOP_ENTRY"),
    "shortcuts": [],
    "autoUpdate": "unsupported",
    "settingsBackup": $(j "$BACKUP")
}
EOF

title 'Done'
if [ -n "$HOME_APP" ] && [ "$OS" = mac ]; then echo '  Open 364 LibreOffice from your Applications folder to get started.'
elif [ -n "$HOME_APP" ]; then echo '  Open 364 LibreOffice from your applications menu to get started.'
else echo '  Open Writer, Calc or Impress to get started.'; fi
echo '  Word, Excel and PowerPoint shortcuts work in LibreOffice, and files save as .docx, .xlsx and .pptx.'
echo
