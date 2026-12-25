#!/bin/sh
# Builds HSHaptics.bundle into the Unity project and tests it with the hardware cut out. Usage: Tools/native/haptics/build.sh
# On the real pad (waits until the Mac has been left alone for 30 s): build.sh --live <lock file> [seconds to wait]
set -e
cd "$(dirname "$0")"; OUT=../../../Assets/Game/Haptics/Plugins/macOS/HSHaptics.bundle; TMP=$(mktemp -d); trap 'rm -rf "$TMP"' EXIT
FLAGS="-arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -O2 -fobjc-arc -fvisibility=hidden -Wall -Wno-misleading-indentation -Wno-logical-op-parentheses -framework Cocoa -framework IOKit -framework QuartzCore"
clang $FLAGS hh_test.m hs_haptics.m hh_core.c -o "$TMP/hh_test"
if [ "$1" = --live ]; then "$TMP/hh_test" "$@"; exit; fi
mkdir -p "$OUT/Contents/MacOS"
clang $FLAGS -bundle hs_haptics.m hh_core.c -o "$OUT/Contents/MacOS/HSHaptics"
cat > "$OUT/Contents/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleExecutable</key><string>HSHaptics</string><key>CFBundleIdentifier</key><string>game.hardscope.haptics</string><key>CFBundleName</key><string>HSHaptics</string><key>CFBundlePackageType</key><string>BNDL</string><key>CFBundleVersion</key><string>1</string><key>CFBundleShortVersionString</key><string>1.0</string></dict></plist>
P
find "$OUT" -name "*.meta" -delete # anything unsealed in there spoils the signature
codesign -s - -f "$OUT"; codesign --verify --strict "$OUT"
lipo -archs "$OUT/Contents/MacOS/HSHaptics"
clang -arch arm64 -arch arm64e -arch x86_64 -dynamiclib -framework IOKit hh_dry.c -o "$TMP/hh_dry.dylib"
REC=${HH_REC:-/dev/null}
DYLD_INSERT_LIBRARIES="$TMP/hh_dry.dylib" "$TMP/hh_test" 3> "$REC"
echo "--- a system without own waveforms"; HH_OLD=1 DYLD_INSERT_LIBRARIES="$TMP/hh_dry.dylib" "$TMP/hh_test" 3> /dev/null | grep -E "FAIL|mode|good"
[ "$(uname -m)" != arm64 ] || ! arch -x86_64 /usr/bin/true 2>/dev/null || { echo "--- as Intel code"; arch -x86_64 env DYLD_INSERT_LIBRARIES="$TMP/hh_dry.dylib" "$TMP/hh_test" 3> /dev/null | grep -E "FAIL|mode|good"; }
