#!/bin/zsh
# What a match costs in the built app, windowless: live match on High and Performance, then what each feature costs (MatchPerf.cs, CostCheck.cs). See docs/PERF.md.
#   Tools/perf.sh <out dir> [scene ...]     scenes: MP_Drydock ZM_Blackridge unless named. HS_APP = another app, HS_ARGS = more arguments ("-hsLive 3 -hsPictures 1" = quick look with pictures of every step)
# The numbers only mean something while nothing else runs on the Mac. -batchmode alone would switch the render thread and graphics jobs off, which the game has: the main thread would then look more than twice as slow.
cd "${0:h}/.." || exit 1; OUT=${1:?where to?}; mkdir -p "$OUT"; OUT=${OUT:a}; shift; SCENES=($@); (( $#SCENES )) || SCENES=(MP_Drydock ZM_Blackridge); APP=${HS_APP:-Build/HARDSCOPE.app}
LIB=$OUT/libhsgputime.dylib; clang -arch arm64 -dynamiclib -O2 -fobjc-arc -fvisibility=hidden -framework Metal -framework Foundation Tools/native/gputime/hs_gputime.m -o "$LIB" || exit 1
echo "$(date +%H:%M:%S) $(pmset -g batt | head -1), $(uptime | sed 's/.*load/load/'), app of $(stat -f %Sm -t %H:%M "$APP/Contents/MacOS/HARDSCOPE")"
for S in $SCENES; do
  D=$OUT/$S; /bin/rm -rf "$D"; mkdir -p "$D"
  "$APP/Contents/MacOS/HARDSCOPE" -batchmode -force-gfx-jobs native -scenario ${HS_SCENARIO:-CostCheck} -hsScene $S -hsOut "$D" -hsSeconds 420 -hsGpuClock "$LIB" ${=HS_ARGS} -logFile "$D/player.log" >/dev/null 2>&1 & P=$!
  for i in {1..450}; do [ -f "$D/report.txt" ] && break; kill -0 $P 2>/dev/null || break; sleep 1; done; sleep 1; kill $P 2>/dev/null; wait $P 2>/dev/null
  M=$(grep -a -m1 -o "kGfxThreading.*" "$D/player.log"); [[ $M == *Jobs* ]] || echo "WRONG: Unity ran without graphics jobs ($M), the processor times below are not those of the game"
  echo "$(date +%H:%M:%S) == $S, $M"; [ -f "$D/report.txt" ] && grep "perf\|cost\|place\|FAIL\|ERROR" "$D/report.txt" | cut -c1-420 || { echo "no report"; grep -a "Exception\|rror\|Crash" "$D/player.log" | head -5 | cut -c1-200; }
done
