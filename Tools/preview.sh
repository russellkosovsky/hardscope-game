#!/bin/zsh
# Build the current state, check that it really draws the game, then open it in a window. Usage: Tools/preview.sh [--no-open]
cd "${0:A:h}/.."; mkdir -p .swarm/pshot; /bin/rm -rf .swarm/pshot; mkdir -p .swarm/pshot
python3 -I Tools/u.py method Hardscope.EditorTools.GameBuild.Mac --timeout 1500 || exit 1
APP=$PWD/Build/HARDSCOPE.app; BIN=$APP/Contents/MacOS/HARDSCOPE
P=(); MAPS=(MP_Drydock ZM_Blackridge); [[ -e Assets/Game/Maps/WhiteHouse/ZM_WhiteHouse.unity ]] && MAPS+=ZM_WhiteHouse
for m in $MAPS; do $BIN -batchmode -scenario PreviewCheck -hsOut $PWD/.swarm/pshot/$m -hsSeconds 15 -hsScene $m -logFile $PWD/.swarm/pshot_$m.log > /dev/null 2>&1 & P+=$!; done
for i in {1..75}; do kill -0 $P[1] 2>/dev/null || kill -0 $P[2] 2>/dev/null || kill -0 ${P[3]:-$P[1]} 2>/dev/null || break; sleep 1; done; kill $P 2>/dev/null
for m in $MAPS; do echo "== $m"; cat .swarm/pshot/$m/report.txt 2>/dev/null || echo "NO REPORT"; grep -aE 'Exception|Shader error' .swarm/pshot_$m.log | sort | uniq -c | sort -rn | head -5; done
[[ $1 == --no-open ]] || open -n $APP --args -screen-fullscreen 0 -screen-width ${HS_W:-3200} -screen-height ${HS_H:-1960} -logFile $PWD/.swarm/preview_player.log
