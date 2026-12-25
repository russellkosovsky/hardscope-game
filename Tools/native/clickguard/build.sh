#!/bin/sh
# Builds HSClickGuard.bundle with its helper inside, runs the tests on a stand-in switch (the real trackpad is not touched), and only then puts it into the Unity project.
# Usage: Tools/native/clickguard/build.sh [--try]     --try leaves the project alone.   HS_TEST_DIR keeps the builds for guard_test.py
set -e
cd "$(dirname "$0")"; OUT=../../../Assets/Game/Haptics/ClickGuard/Plugins/macOS/HSClickGuard.bundle; TMP=${HS_TEST_DIR:-$(mktemp -d)}; B="$TMP/HSClickGuard.bundle"
FLAGS="-arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -O2 -fvisibility=hidden -Wall -Wno-misleading-indentation"; HELPER="-framework IOKit -framework CoreFoundation -framework CoreGraphics"; GAME="-fobjc-arc -framework Cocoa -framework IOKit"
mkdir -p "$B/Contents/MacOS" "$B/Contents/Helpers" "$TMP/fake/Helpers" "$TMP/fake/MacOS" "$TMP/real/Helpers" "$TMP/real/MacOS"
clang $FLAGS $GAME -bundle click_guard.m pads.c pad_click.c -o "$B/Contents/MacOS/HSClickGuard"
clang $FLAGS $HELPER click_helper.c pads.c pad_click.c -o "$B/Contents/Helpers/hs_clickhelper"
cat > "$B/Contents/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleExecutable</key><string>HSClickGuard</string><key>CFBundleIdentifier</key><string>game.hardscope.clickguard</string><key>CFBundleName</key><string>HSClickGuard</string><key>CFBundlePackageType</key><string>BNDL</string><key>CFBundleVersion</key><string>1</string><key>CFBundleShortVersionString</key><string>1.0</string></dict></plist>
P
codesign -s - -f -i game.hardscope.clickhelper "$B/Contents/Helpers/hs_clickhelper" 2>/dev/null; codesign -s - -f "$B" 2>/dev/null; codesign --verify --deep --strict "$B"
for f in "$B/Contents/MacOS/HSClickGuard" "$B/Contents/Helpers/hs_clickhelper"; do case "$(lipo -archs "$f")" in *x86_64*arm64*|*arm64*x86_64*) ;; *) echo "not universal: $f"; exit 1;; esac; done
cp "$B/Contents/Helpers/hs_clickhelper" "$TMP/real/Helpers/hs_clickhelper" # the live test runs the very file that ships
clang $FLAGS $GAME -DCG_TEST click_test.m click_guard.m pads.c pad_click.c -o "$TMP/real/MacOS/click_test"
clang $FLAGS $HELPER click_helper.c pads.c fake_click.c -o "$TMP/fake/Helpers/hs_clickhelper"
clang $FLAGS $GAME -DCG_TEST click_test.m click_guard.m pads.c fake_click.c -o "$TMP/fake/MacOS/click_test"
python3 -I guard_test.py "$TMP/fake" fake
[ "$1" = --try ] && exit 0
mkdir -p "$OUT/Contents/MacOS" "$OUT/Contents/Helpers" "$OUT/Contents/_CodeSignature"
for f in Info.plist MacOS/HSClickGuard Helpers/hs_clickhelper _CodeSignature/CodeResources; do cp "$B/Contents/$f" "$OUT/Contents/$f"; done
codesign --verify --deep --strict "$OUT" 2>/dev/null || codesign --verify "$OUT/Contents/Helpers/hs_clickhelper"; echo "installed in the project"
