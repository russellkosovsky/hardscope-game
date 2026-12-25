#!/bin/zsh
# Makes Build/HARDSCOPE.dmg to send to someone. Usage: Tools/make_dmg.sh [--no-build] [--without ZM_WhiteHouse]
# --without leaves a map out that is not ready for others (several with commas); with --no-build it must be the same as when the app was built.
# Without an Apple Developer ID the app is only ad-hoc signed and the friend must approve it once (explained in the DMG).
# With one:  HS_SIGN="Developer ID Application: Name (TEAMID)" HS_NOTARY=<notarytool keychain profile> Tools/make_dmg.sh
# The steps: build, take this Mac's traces out, check both processors, sign inside out, lay out the window, compress, check the finished image. Nothing is opened and nothing is sent (except to Apple with HS_NOTARY).
set -e; setopt null_glob; cd "${0:A:h}/.."; APP=Build/HARDSCOPE.app; DMG=Build/HARDSCOPE.dmg; ST=Build/dmg; RW=Build/dmg-rw.dmg; VOL=HARDSCOPE; IN=$APP/Contents
stop() { echo "STOPPED: $1"; exit 1; }
free() { [[ ! -e /Volumes/$VOL ]] || stop "a disk called $VOL is already there: eject it first"; }
BUILD=1; WITHOUT=(); while (( $# )); do case $1 in --no-build) BUILD=0;; --without) [[ -n $2 ]] || stop "--without which map?"; WITHOUT=($2); shift;; *) stop "what is $1? Usage: Tools/make_dmg.sh [--no-build] [--without ZM_WhiteHouse]";; esac; shift; done
mkdir -p Build; free
if (( BUILD )); then
  python3 -I Tools/u.py method Hardscope.EditorTools.GameBuild.Mac --timeout 3600 -- -hsUniversal ${WITHOUT:+-hsWithout} $WITHOUT | tee Build/build.txt; (( ! pipestatus[1] )) || stop "the build failed"
  ! grep -q "Shader error" Build/build.txt || stop "a shader does not compile (above): what uses it is pink or missing in the game. Repair it, or go on without it: Tools/make_dmg.sh --no-build"
fi
[[ -d $APP ]] || stop "no app at $APP"; VERSION=$(plutil -extract CFBundleShortVersionString raw $IN/Info.plist)
/bin/rm -rf $IN/Resources/Data/*_BurstDebugInformation_DoNotShip Build/*_BurstDebugInformation_DoNotShip; find $APP -name .DS_Store -delete; xattr -cr $APP
git checkout -q -- Assets/Game/Rendering/Pipeline 2>/dev/null || true # the build rewrites the four tiers, which would make the lists look old
# The lists that keep the first match on a new Mac smooth: those of the project when nothing has changed since, otherwise recorded from this very app (about ten minutes)
if python3 -I Tools/warmup.py check; then python3 -I Tools/warmup.py put $APP; else python3 -I Tools/warmup.py record $APP ${WITHOUT:+--without} $WITHOUT || stop "the list of GPU programs could not be recorded (above)"; fi
python3 -I Tools/dmg/licences.py $IN/Resources/Licences.txt; python3 -I Tools/scrub.py $APP
python3 -I Tools/dmg/identity.py $APP || stop "the main program could not get a number of its own (above)"  # or macOS may mix up which game may use the local network
plutil -replace NSDesktopFolderUsageDescription -string "The test report you asked for is saved there." $IN/Info.plist  # stands in macOS' question when somebody presses Save to Desktop
plutil -replace NSLocalNetworkUsageDescription -string "To find and join games of your friends on the same network. Nothing leaves your network." $IN/Info.plist  # and here when somebody opens Play together

# Everything that runs, deepest first: helpers and libraries inside bundles, then the bundles, then the app.
BIN=(); while IFS= read -r f; do [[ $(file -b "$f") == Mach-O* ]] && BIN+=("$f"); done < <(find $APP -type f \( -perm -u+x -o -name '*.dylib' -o -name '*.bundle' -o -path '*/MacOS/*' -o -path '*/Helpers/*' \))
for f in $BIN; do a=$(lipo -archs "$f"); [[ $a == *x86_64* && $a == *arm64* ]] || stop "runs on one kind of Mac only: $f ($a)"; done
G=$IN/PlugIns/HSClickGuard.bundle; [[ ! -d $G || -f $G/Contents/Helpers/hs_clickhelper ]] || stop "the helper that gives the Mac's click back is missing"
[[ ! -d $G || $(shasum $G/Contents/Helpers/hs_clickhelper) == f132a95a4c* || -n $HS_SIGN ]] || stop "hs_clickhelper is not the one that was reviewed and tried by hand (docs/CLICKGUARD.md)"
SIGN=${HS_SIGN:--}; O=(--force --sign "$SIGN"); E=(); if [[ $SIGN != - ]]; then O+=(--timestamp --options runtime); E=(--entitlements Build/ent.plist); cat > Build/ent.plist <<'P'
<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>com.apple.security.cs.allow-jit</key><true/><key>com.apple.security.cs.allow-unsigned-executable-memory</key><true/><key>com.apple.security.cs.disable-library-validation</key><true/></dict></plist>
P
fi
for f in ${(f)"$(for f in $BIN; do echo "${#${f//[^\/]/}} $f"; done | sort -rn | cut -d' ' -f2-)"}; do
  [[ $f == $IN/MacOS/* ]] && continue; chmod 755 "$f"; I=(); [[ $f == */hs_clickhelper ]] && I=(-i game.hardscope.clickhelper); codesign $O $I "$f" 2>/dev/null || stop "cannot sign $f"; done
for f in $IN/PlugIns/*.bundle(/); do codesign $O "$f" 2>/dev/null; done
codesign $O $E $APP 2>/dev/null; codesign --verify --deep --strict $APP || stop "signature is not valid"; echo "$#BIN programs and libraries, all for Intel and Apple silicon, signature ok ($SIGN)"

/bin/rm -rf $ST $RW $DMG; mkdir -p $ST/.background; /bin/cp -cR $APP $ST/ 2>/dev/null || ditto $APP $ST/HARDSCOPE.app; ln -s /Applications $ST/Applications; /bin/cp Tools/dmg/background.tiff $ST/.background/; /bin/cp Tools/dmg/disk.icns $ST/.VolumeIcon.icns
GB=$(( ($(du -sm $APP | cut -f1) + 1023) / 1024 )); NOT=(); [[ $WITHOUT == *ZM_WhiteHouse* ]] && NOT=(-e '/^Zombies has two maps/,/^$/d'); sed $NOT -e "s/VERSION/$VERSION/" -e "s/SIZE/$GB GB/" "Tools/dmg/Read me first.txt" > "$ST/Read me first.txt"; xattr -cr $ST 2>/dev/null || true
free; trap "hdiutil detach -quiet /Volumes/$VOL 2>/dev/null || true; /bin/rm -rf $ST $RW" EXIT  # without the "|| true" a disk that is already ejected ends the clean-up, and 2 GB stay behind
hdiutil create -quiet -volname $VOL -srcfolder $ST -format UDRW -fs HFS+ -ov $RW || stop "no disk image: this step needs about 4 GB of free disk"; hdiutil attach -quiet -nobrowse -noautoopen $RW
python3 -I Tools/dmg/layout.py /Volumes/$VOL /Volumes/$VOL/.background/background.tiff 720x480 "HARDSCOPE.app:200,226" "Applications:520,226" "Read me first.txt:140,392"
xattr -wx com.apple.FinderInfo "0000000000000000 0400 $(printf %044d 0)" /Volumes/$VOL  # "this disk has an icon of its own"
/bin/rm -rf /Volumes/$VOL/.fseventsd /Volumes/$VOL/.Trashes; python3 -I Tools/scrub.py /Volumes/$VOL --check --skip HARDSCOPE.app; for i in {1..5}; do hdiutil detach -quiet /Volumes/$VOL && break; sleep 2; done
hdiutil convert -quiet $RW -format ${HS_FORMAT:-ULFO} -ov -o $DMG || stop "could not compress the image: this step needs about 2 GB of free disk"  # ULMO is 5 % smaller, but takes 20 minutes to make and minutes instead of seconds to install from. HS_FORMAT=ULMO is for GitHub, which takes files up to 2 GiB
if [[ -n $HS_NOTARY ]]; then codesign --force --sign "$SIGN" --timestamp $DMG; xcrun notarytool submit $DMG --keychain-profile "$HS_NOTARY" --wait; xcrun stapler staple $DMG; fi
# The icon on the file itself. It lives beside the data, so most ways of sending drop it; the one of the disk is inside and always arrives
osascript -l JavaScript -e "ObjC.import('AppKit'); \$.NSWorkspace.sharedWorkspace.setIconForFileOptions(\$.NSImage.alloc.initWithContentsOfFile('$PWD/Tools/dmg/disk.icns'), '$PWD/$DMG', 0)" >/dev/null || echo "note: the file has no icon of its own (the disk inside has)"
hdiutil verify -quiet $DMG && echo "$DMG version $VERSION, $(du -h $DMG | cut -f1), app $(du -sh $APP | cut -f1) ready"
