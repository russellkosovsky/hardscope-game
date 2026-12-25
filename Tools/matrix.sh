#!/bin/zsh
# Plays the built app from menu to end screen, without a window: every mode on every map, quitting in every phase, matches in a row, Zombies, the range.
#   Tools/matrix.sh [--build] [--app X.app] [--jobs 1] [--fixed 60|0] [--score N] [--out dir] ["plan" ...]
# A plan is a list for one process, e.g. "tdm@MP_Drydock;dom@MP_Drydock" (kinds in Assets/Game/Harness/Matrix/Matrix.cs). Without any, everything runs.
# One process at a time: each holds gigabytes, and several at once push the Mac into swap. Raise --jobs only on an idle Mac with memory to spare.
# --fixed 60 plays as fast as the Mac allows; --fixed 0 plays in real time, which is what frame times need. Pictures, logs and rows end up in --out.
setopt no_bg_nice; cd "${0:A:h}/.."; APP=$PWD/Build/HARDSCOPE.app; JOBS=1; FIXED=60; SCORE=0; OUT=$PWD/.swarm/matrix; P=(); BUILD=0; MAPS=()
while (( $# )); do case $1 in --build) BUILD=1;; --app) APP=${2:A}; shift;; --jobs) JOBS=$2; shift;; --fixed) FIXED=$2; shift;; --score) SCORE=$2; shift;; --out) OUT=${2:A}; shift;; *) P+=("$1");; esac; shift; done
(( BUILD )) && { python3 -I Tools/u.py method Hardscope.EditorTools.GameBuild.Mac --timeout 2400 || exit 1; }
for f in Assets/Game/Maps/*/MP_*.unity(N); do MAPS+=(${f:t:r}); done
if (( ! $#P )); then for m in $MAPS; do P+=("tdm@$m;dom@$m;clock@$m" "ffa@$m;snipers@$m;gun@$m" "quit@$m"); done; P+=("zm@ZM_Blackridge:15" "quit@ZM_Blackridge" "soak@$MAPS[1]:10" "range@Practice_Range"); [[ -e Assets/Game/Maps/WhiteHouse/ZM_WhiteHouse.unity ]] && P+=("zm@ZM_WhiteHouse:15" "quit@ZM_WhiteHouse"); fi
# Only ever clears a folder that an earlier run of this script made.
if [[ -e $OUT && ! -f $OUT/summary.txt && -n "$(/bin/ls -A $OUT)" ]]; then echo "$OUT is not empty and not from this script: choose another --out"; exit 1; fi
/bin/rm -rf $OUT; mkdir -p $OUT; COMMIT=$(git rev-parse --short HEAD); echo "matrix of $APP (this copy is at $COMMIT), $#P processes, $JOBS at a time, load $(sysctl -n vm.loadavg)" | tee $OUT/summary.txt
space() { local g=$(( $(df -k /private/tmp | awk 'END {print $4}') / 1048576 )); (( g >= 8 )) || { echo "Only $g GB of disk left: not starting the game. Swap needs room."; return 1; }; }
# What Activity Monitor calls Memory. Resident memory would look small exactly when the Mac is short of it.
mb() { footprint -p $1 2>/dev/null | awk 'match($0, /Footprint: [0-9.]+ [KMG]B/) {split(substr($0, RSTART, RLENGTH), f, " "); v = f[2]; if (f[3] == "GB") v *= 1024; if (f[3] == "KB") v /= 1024; printf "%.0f", v; exit}'; }
one() {
  local d=$OUT/$1; mkdir -p $d; $APP/Contents/MacOS/HARDSCOPE -batchmode -scenario Matrix -hsPlan "$2" -hsOut $d -hsSeconds 100000 -hsFixed $FIXED -hsScore $SCORE -logFile $d/player.log > /dev/null 2>&1 & local pid=$!
  local n=0; while kill -0 $pid 2>/dev/null; do (( n++ % 20 )) || echo "$(date +%H:%M:%S) $(mb $pid) $(sysctl -n vm.loadavg)" >> $d/memory.txt; sleep 1; done; wait $pid; local code=$?
  local quit="?"; [[ -f $d/report.txt ]] && quit=$(( $(date +%s) - $(stat -f %m $d/report.txt) ))
  { echo "== $1  $2  (exit $code)"; cat $d/rows.txt 2>/dev/null || echo "NO ROWS: it never finished an item"; [[ -f $d/report.txt ]] || echo "NO REPORT: crashed or killed"
    grep -aE 'Exception|Shader error|Crash|^ERROR' $d/player.log | sort | uniq -c | sort -rn | head -8; awk '{if ($2 > m) m = $2} END {printf "peak footprint %.0f MB", m}' $d/memory.txt; echo ", quit took $quit s, load $(sysctl -n vm.loadavg)"; } > $d/summary.txt
}
i=0; R=(); for p in $P; do i=$((i + 1)); while (( ${(%):-%j} >= JOBS )); do sleep 2; done; space || break; one $(printf '%02d' $i)_${${p%%;*}//[@:]/_} "$p" & done; wait
cat $OUT/*/summary.txt | tee -a $OUT/summary.txt; echo "load at the end $(sysctl -n vm.loadavg)" | tee -a $OUT/summary.txt; ! grep -qE '^FAIL|^NO ' $OUT/summary.txt
