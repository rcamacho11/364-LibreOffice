#!/usr/bin/env bash
# Builds "364 LibreOffice.app" (Native AOT) for this Mac into app/publish/<rid>/.
#   --install     also copy it to ~/Applications (replacing an older copy) and open it
#   --universal   one app for Apple silicon and Intel Macs (both builds joined with lipo); for releases
#   --out DIR     put the app in DIR instead (CI puts it in app/bin/macos)
# Needs the .NET SDK (in ~/.dotnet, or on PATH) and Xcode's command line tools (swift, lipo, codesign).
# scripts/install.sh copies a prebuilt app from app/bin/macos, or runs this when there is none.
set -euo pipefail
APP_SRC=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
ROOT=$(cd "$APP_SRC/.." && pwd)
INSTALL=0; UNIVERSAL=0; OUT=
while [ $# -gt 0 ]; do
    case "$1" in
        --install) INSTALL=1 ;;
        --universal) UNIVERSAL=1 ;;
        --out) OUT=$2; shift ;;
        *) echo "Unknown option: $1" >&2; exit 1 ;;
    esac
    shift
done

case "$(uname -m)" in arm64) RID=osx-arm64 ;; x86_64) RID=osx-x64 ;; *) echo "Unsupported Mac: $(uname -m)" >&2; exit 1 ;; esac
if ! command -v dotnet >/dev/null 2>&1; then export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH"; fi
VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$APP_SRC/364LibreOffice.csproj")

publish() {
    echo "Building 364 LibreOffice $VERSION for $1..."
    dotnet publish "$APP_SRC/364LibreOffice.csproj" -c Release -r "$1" -v quiet -nologo
}

if [ $UNIVERSAL = 1 ]; then
    publish osx-arm64; publish osx-x64
    PUB="$APP_SRC/publish/osx-universal"
    rm -rf "$PUB"; mkdir -p "$PUB"
    lipo -create "$APP_SRC/publish/osx-arm64/364LibreOffice" "$APP_SRC/publish/osx-x64/364LibreOffice" -output "$PUB/364LibreOffice"
    for lib in "$APP_SRC/publish/osx-arm64/"*.dylib; do
        name=$(basename "$lib")
        # SkiaSharp, HarfBuzz and Avalonia ship their Mac libraries for both chips already; join any that don't.
        if lipo -archs "$lib" | grep -q x86_64; then cp "$lib" "$PUB/"
        else lipo -create "$lib" "$APP_SRC/publish/osx-x64/$name" -output "$PUB/$name"; fi
    done
else
    publish "$RID"
    PUB="$APP_SRC/publish/$RID"
fi

APP="${OUT:-$PUB}/364 LibreOffice.app"
mkdir -p "$(dirname "$APP")"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$PUB/364LibreOffice" "$PUB"/*.dylib "$APP/Contents/MacOS/"
swift "$APP_SRC/tools/make-mac-icon.swift" "$ROOT/docs/assets/readme/logo.svg" "$APP/Contents/Resources/AppIcon.icns"

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key><string>364 LibreOffice</string>
    <key>CFBundleDisplayName</key><string>364 LibreOffice</string>
    <key>CFBundleExecutable</key><string>364LibreOffice</string>
    <key>CFBundleIdentifier</key><string>local.364libreoffice.home</string>
    <key>CFBundleIconFile</key><string>AppIcon</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>CFBundleShortVersionString</key><string>$VERSION</string>
    <key>CFBundleVersion</key><string>$VERSION</string>
    <key>LSMinimumSystemVersion</key><string>12.0</string>
    <key>LSApplicationCategoryType</key><string>public.app-category.productivity</string>
    <key>NSHighResolutionCapable</key><true/>
    <!-- Shown when macOS first asks whether the app may read these folders (to list your documents). -->
    <key>NSDocumentsFolderUsageDescription</key><string>364 LibreOffice lists the documents in this folder so you can open them from the home screen.</string>
    <key>NSDesktopFolderUsageDescription</key><string>364 LibreOffice lists the documents in this folder so you can open them from the home screen.</string>
    <key>NSDownloadsFolderUsageDescription</key><string>364 LibreOffice lists the documents in this folder so you can open them from the home screen.</string>
    <key>NSAppleEventsUsageDescription</key><string>364 LibreOffice asks Finder to show the Get Info window for a file you choose.</string>
</dict>
</plist>
PLIST

# Ad-hoc signature: required for Apple silicon apps; not a Developer ID, so a downloaded copy would still show a warning.
codesign --force --deep --sign - "$APP" >/dev/null 2>&1
codesign --verify --deep "$APP"
echo "Built: $APP"

if [ $INSTALL = 1 ]; then
    DEST="$HOME/Applications/364 LibreOffice.app"
    mkdir -p "$HOME/Applications"
    if pgrep -x 364LibreOffice >/dev/null; then echo "364 LibreOffice is open. Quit it (⌘Q), then run this again." >&2; exit 1; fi
    rm -rf "$DEST"
    cp -R "$APP" "$DEST"
    # Tell Launchpad and Spotlight about it now rather than later.
    /System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister -f "$DEST" 2>/dev/null || true
    echo "Installed: $DEST"
    open "$DEST"
fi
