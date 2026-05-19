#!/usr/bin/env bash
set -euo pipefail

VERSION="0.1.0"
RUNTIME="osx-arm64"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --version)
      VERSION="$2"
      shift 2
      ;;
    --runtime)
      RUNTIME="$2"
      shift 2
      ;;
    *)
      echo "Unknown argument: $1" >&2
      exit 64
      ;;
  esac
done

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
APP_DIR="$ROOT/dist/macos/$RUNTIME/Pulseboard.app"
DMG_PATH="$ROOT/dist/macos/Pulseboard-$VERSION-$RUNTIME.dmg"
TMP_DIR="$(mktemp -d)"

cleanup() { rm -rf "$TMP_DIR"; }
trap cleanup EXIT

if [[ ! -d "$APP_DIR" ]]; then
  echo "Error: $APP_DIR not found. Run build-macos.sh first." >&2
  exit 1
fi

echo "Creating DMG for $RUNTIME v$VERSION..."

# Staging area
STAGE="$TMP_DIR/stage"
mkdir -p "$STAGE"
cp -R "$APP_DIR" "$STAGE/Pulseboard.app"
chmod +x "$STAGE/Pulseboard.app/Contents/MacOS/Pulseboard"
xattr -cr "$STAGE/Pulseboard.app"
ln -s /Applications "$STAGE/Applications"

# Create writable DMG from staging area
TMP_DMG="$TMP_DIR/rw.dmg"
hdiutil create -srcfolder "$STAGE" -volname "Pulseboard $VERSION" \
  -fs HFS+ -fsargs "-c c=16,a=16,b=16" \
  -format UDRW -size 200m "$TMP_DMG" >/dev/null

# Mount, set window size/background (best-effort), unmount
MOUNT_POINT="$(hdiutil attach -readwrite -noverify -nobrowse "$TMP_DMG" | grep '/Volumes/' | awk '{print substr($0, index($0,"/Volumes/"))}')"
osascript 2>/dev/null <<APPLESCRIPT || true
tell application "Finder"
  tell disk "Pulseboard $VERSION"
    open
    set current view of container window to icon view
    set toolbar visible of container window to false
    set statusbar visible of container window to false
    set the bounds of container window to {400, 100, 900, 400}
    set theViewOptions to the icon view options of container window
    set arrangement of theViewOptions to not arranged
    set icon size of theViewOptions to 128
    set position of item "Pulseboard.app" of container window to {130, 150}
    set position of item "Applications" of container window to {380, 150}
    close
    open
    update without registering applications
    delay 2
  end tell
end tell
APPLESCRIPT
hdiutil detach "$MOUNT_POINT" >/dev/null

# Convert to compressed read-only DMG
rm -f "$DMG_PATH"
hdiutil convert "$TMP_DMG" -format UDZO -imagekey zlib-level=9 -o "$DMG_PATH" >/dev/null

echo "DMG created: $DMG_PATH"
