#!/usr/bin/env bash
set -euo pipefail

VERSION="0.1.0"
RUNTIME="osx-arm64"
NO_ZIP=0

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
    --no-zip)
      NO_ZIP=1
      shift
      ;;
    *)
      echo "Unknown argument: $1" >&2
      exit 64
      ;;
  esac
done

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PROJECT="$ROOT/src/Pulseboard/Pulseboard.csproj"
PUBLISH_DIR="$ROOT/dist/publish/$RUNTIME"
PROJECT_EXTENSIONS_DIR="$ROOT/src/Pulseboard/obj/macos/$RUNTIME"
APP_DIR="$ROOT/dist/macos/$RUNTIME/Pulseboard.app"
MACOS_DIR="$APP_DIR/Contents/MacOS"
RESOURCES_DIR="$APP_DIR/Contents/Resources"
ZIP_PATH="$ROOT/dist/macos/Pulseboard-$VERSION-$RUNTIME.zip"

export DOTNET_CLI_HOME="$ROOT/.dotnet"
export NUGET_PACKAGES="$ROOT/.nuget/packages"
mkdir -p "$DOTNET_CLI_HOME" "$NUGET_PACKAGES" "$PUBLISH_DIR"
rm -rf "$PUBLISH_DIR" "$PROJECT_EXTENSIONS_DIR" "$APP_DIR"
mkdir -p "$PUBLISH_DIR" "$PROJECT_EXTENSIONS_DIR" "$MACOS_DIR" "$RESOURCES_DIR/assets/samples" "$RESOURCES_DIR/examples"

dotnet restore "$PROJECT" -r "$RUNTIME" --configfile "$ROOT/NuGet.Config" -p:MSBuildProjectExtensionsPath="$PROJECT_EXTENSIONS_DIR"
dotnet publish "$PROJECT" -c Release -r "$RUNTIME" --self-contained true --no-restore \
  -p:PublishSingleFile=false -p:PublishTrimmed=false -p:MSBuildProjectExtensionsPath="$PROJECT_EXTENSIONS_DIR" -o "$PUBLISH_DIR"

cp -R "$PUBLISH_DIR"/. "$MACOS_DIR"/
cp "$ROOT/examples/demo.keymap" "$RESOURCES_DIR/examples/demo.keymap"
cp "$ROOT/assets/samples"/*.wav "$RESOURCES_DIR/assets/samples/"

cat > "$APP_DIR/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleExecutable</key>
  <string>Pulseboard</string>
  <key>CFBundleIdentifier</key>
  <string>com.pulseboard.app</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleName</key>
  <string>Pulseboard</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleShortVersionString</key>
  <string>$VERSION</string>
  <key>CFBundleVersion</key>
  <string>$VERSION</string>
  <key>LSMinimumSystemVersion</key>
  <string>12.0</string>
  <key>NSMicrophoneUsageDescription</key>
  <string>Pulseboard records microphone input when you start input recording.</string>
</dict>
</plist>
PLIST

chmod +x "$MACOS_DIR/Pulseboard"

if [[ "$NO_ZIP" -eq 0 ]]; then
  mkdir -p "$(dirname "$ZIP_PATH")"
  rm -f "$ZIP_PATH"
  if command -v ditto >/dev/null 2>&1; then
    (cd "$(dirname "$APP_DIR")" && ditto -c -k --sequesterRsrc --keepParent "$(basename "$APP_DIR")" "$ZIP_PATH")
  else
    (cd "$(dirname "$APP_DIR")" && zip -qry "$ZIP_PATH" "$(basename "$APP_DIR")")
  fi
  echo "macOS app archive created: $ZIP_PATH"
else
  echo "macOS app created: $APP_DIR"
fi
