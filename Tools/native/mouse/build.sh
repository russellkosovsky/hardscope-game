#!/bin/sh
# Builds Assets/Game/Player/Plugins/macOS/HsMouse.dylib (arm64 + x86_64).
set -e
here="$(cd "$(dirname "$0")" && pwd)"; out="$here/../../../Assets/Game/Player/Plugins/macOS/HsMouse.dylib"
clang -dynamiclib -fobjc-arc -O2 -arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -install_name @rpath/HsMouse.dylib -framework Foundation -framework GameController -o "$out" "$here/HsMouse.m"
codesign -f -s - "$out"
