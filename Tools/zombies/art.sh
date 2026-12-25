#!/bin/zsh
# Rebuilds the zombies art: signs, models, bakes, packed textures. Then in Unity: Hardscope.EditorTools.BuildZmArt.Build
# usage: Tools/zombies/art.sh [Perk_ironhide Forge ...]
cd ${0:A:h}/../..; PY=$(python3 -I Tools/where.py python); BL=$(python3 -I Tools/where.py blender)
$PY Tools/zombies/signs.py || exit 1
$BL -b --factory-startup --disable-autoexec -P Tools/zombies/build_art.py -- "$@" 2>&1 | grep -E '^@@|Error|Traceback|line [0-9]+' 
$PY Tools/zombies/pack.py
