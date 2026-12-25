#!/bin/sh
# Builds HSTrackpad.bundle into the Unity project and runs its self-test. Usage: Tools/native/trackpad/build.sh
set -e
cd "$(dirname "$0")"; OUT=../../../Assets/Game/Trackpad/Plugins/macOS/HSTrackpad.bundle; TMP=$(mktemp -d)
FLAGS="-arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -O2 -fobjc-arc -fvisibility=hidden -Wall -Wno-misleading-indentation -framework Cocoa -framework IOKit -framework QuartzCore"
mkdir -p "$OUT/Contents/MacOS"
clang $FLAGS -bundle hs_trackpad.m -o "$TMP/HSTrackpad"
cp "$TMP/HSTrackpad" "$OUT/Contents/MacOS/HSTrackpad"
cat > "$OUT/Contents/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleExecutable</key><string>HSTrackpad</string><key>CFBundleIdentifier</key><string>game.hardscope.trackpad</string><key>CFBundleName</key><string>HSTrackpad</string><key>CFBundlePackageType</key><string>BNDL</string><key>CFBundleVersion</key><string>1</string><key>CFBundleShortVersionString</key><string>1.0</string></dict></plist>
P
find "$OUT" -name "*.meta" -delete # anything unsealed in there spoils the signature
codesign -s - -f "$OUT"; codesign --verify --strict "$OUT"
lipo -archs "$OUT/Contents/MacOS/HSTrackpad"
clang $FLAGS hs_test.m hs_trackpad.m -o "$TMP/hs_test"
"$TMP/hs_test" "$@"
