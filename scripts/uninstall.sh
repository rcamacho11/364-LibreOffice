#!/usr/bin/env bash
# Removes 364 LibreOffice on macOS or Linux. Your documents, including everything in
# Documents/Office Files, are never touched. The Windows version is uninstall.ps1.
#
# Removes the LibreOffice extension (LibreOffice goes back to its own look, shortcuts and file types),
# the templates, the folder macro, the start screen app and the install record.
#   --app-dir DIR  --profile-dir DIR  --unattended
#   --remove-auto-update  accepted for the same command line as Windows; nothing to remove
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
. "$ROOT/scripts/common.sh"

APP_DIR=$(default_app_dir); PROFILE_DIR=; UNATTENDED=0
while [ $# -gt 0 ]; do
    case "$1" in
        --app-dir) APP_DIR=$2; shift ;;
        --profile-dir) PROFILE_DIR=$2; shift ;;
        --unattended) UNATTENDED=1 ;;
        --remove-auto-update) ;;
        *) fail "Unknown option: $1" ;;
    esac
    shift
done

title 'Remove 364 LibreOffice'

SOFFICE=$(find_soffice)
RECORD="$APP_DIR/364libreoffice-install.json"
if [ -z "$PROFILE_DIR" ] && [ -f "$RECORD" ]; then
    PROFILE_DIR=$(lo364 json-get "$RECORD" profileDir)
fi
[ -n "$PROFILE_DIR" ] || PROFILE_DIR=$(default_profile_dir)
USER_DIR="$PROFILE_DIR/user"

[ -d "$PROFILE_DIR" ] && wait_lo_closed "$PROFILE_DIR" $UNATTENDED

if [ -n "$SOFFICE" ] && [ -d "$PROFILE_DIR" ]; then
    step 'Removing the 364 LibreOffice extension from LibreOffice'
    if "$(unopkg_for "$SOFFICE")" remove local.msoffice.look.and.keys "-env:UserInstallation=$(lo364 file-url "$PROFILE_DIR")" >/dev/null 2>&1
    then ok 'Removed'; else warn 'Not installed, or already removed.'; fi
fi

step 'Removing the templates and the folder macro'
rm -f "$USER_DIR/template/364 LibreOffice - "*
rm -f "$USER_DIR/Scripts/python/OfficeFolders.py"
ok 'Removed'

step 'Removing the 364 LibreOffice app'
HOME_APP=; DESKTOP_ENTRY=
if [ -f "$RECORD" ]; then
    HOME_APP=$(lo364 json-get "$RECORD" homeApp)
    DESKTOP_ENTRY=$(lo364 json-get "$RECORD" desktopEntry)
fi
quit_home_app
# What the record names, else the default place; and only if it really is our app.
if [ -z "$HOME_APP" ] && [ "$OS" = mac ]; then HOME_APP="$(default_apps_dir)/364 LibreOffice.app"; fi
if [ -n "$HOME_APP" ] && [ -e "$HOME_APP" ]; then
    case "$HOME_APP" in
        */"364 LibreOffice.app"|*/"364 LibreOffice"/app) rm -rf "$HOME_APP"; ok "Removed $HOME_APP" ;;
        *) warn "Left alone: $HOME_APP" ;;
    esac
else ok 'Not installed'; fi
if [ -z "$DESKTOP_ENTRY" ] && [ "$OS" = linux ]; then DESKTOP_ENTRY="$(default_apps_dir)/364-libreoffice.desktop"; fi
if [ -n "$DESKTOP_ENTRY" ] && [ -f "$DESKTOP_ENTRY" ]; then rm -f "$DESKTOP_ENTRY"; ok 'Removed from the applications menu'; fi

step 'Removing the 364 LibreOffice settings record'
rm -rf "$APP_DIR"
ok 'Removed'

title 'Done'
echo '  364 LibreOffice was removed. Your documents and the Documents/Office Files folders were kept.'
echo
