#!/usr/bin/env bash
# Installs this copy of 364 LibreOffice over the installed one: the app's self-update on macOS and Linux
# (app/Core/AppUpdate.cs). The Windows version is update.ps1.
#
# The app downloads a release ZIP, checks its signature, unpacks it and starts this script from it, then quits.
# This script waits for the app to quit, backs up the installed app, runs setup unattended (it replaces everything in
# place) and puts the backup back if setup fails, so a failed update still leaves a working app. It writes
# "ok <version>" or "failed <version>" to the result file and setup's output to update.log next to it, and with
# --relaunch opens the app again. While it runs, a "running" file next to the result keeps the app from cleaning up.
#
# Apps of older versions start this script from newer releases: keep these options working.
#   --wait-pid PID   the app's process; waited for (at most 30 seconds)
#   --result FILE    where to write the result
#   --relaunch       open the app again afterwards
set -uo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
. "$ROOT/scripts/common.sh"

WAIT_PID=""; RESULT=""; RELAUNCH=0
while [ $# -gt 0 ]; do
    case "$1" in
        --wait-pid) WAIT_PID=$2; shift ;;
        --result) RESULT=$2; shift ;;
        --relaunch) RELAUNCH=1 ;;
        *) ;;   # options from newer apps are ignored
    esac
    shift
done
[ -n "$RESULT" ] || fail 'usage: update.sh --result FILE [--wait-pid PID] [--relaunch]'
DIR=$(dirname "$RESULT")
LOG="$DIR/update.log"
RUNNING="$DIR/running"
BACKUP="$DIR/backup"
mkdir -p "$DIR"
date > "$RUNNING"
trap 'rm -f "$RUNNING"' EXIT

if [ -n "$WAIT_PID" ]; then
    for _ in $(seq 120); do kill -0 "$WAIT_PID" 2>/dev/null || break; sleep 0.25; done
fi

# The installed app, from the install record (the default places if there is none).
RECORD="$(default_app_dir)/364libreoffice-install.json"
APP=$( [ -f "$RECORD" ] && lo364 json-get "$RECORD" homeApp || true )
if [ -z "$APP" ]; then
    if [ "$OS" = mac ]; then APP="$HOME/Applications/364 LibreOffice.app"; else APP="$(default_app_dir)/app"; fi
fi

VERSION=$(lo364 version 2>/dev/null || echo '?')
{
    echo "== $(date '+%Y-%m-%d %H:%M:%S')  updating to $VERSION from $ROOT"
    rm -rf "$BACKUP"
    if [ -d "$APP" ]; then cp -Rp "$APP" "$BACKUP" && echo "backed up $APP"; fi
} >"$LOG" 2>&1

if bash "$ROOT/scripts/install.sh" --unattended >>"$LOG" 2>&1; then
    echo "ok $VERSION" >"$RESULT"
    rm -rf "$BACKUP"
else
    echo "failed $VERSION" >"$RESULT"
    if [ -d "$BACKUP" ]; then
        rm -rf "$APP" && mv "$BACKUP" "$APP" && echo "setup failed: put the previous app back in $APP" >>"$LOG"
    fi
fi

if [ $RELAUNCH = 1 ]; then
    if [ "$OS" = mac ]; then
        [ -d "$APP" ] && open "$APP"
    else
        [ -x "$APP/364LibreOffice" ] && nohup "$APP/364LibreOffice" >/dev/null 2>&1 &
    fi
fi
exit 0
