"""Builds the killstreak helicopter from the CC-BY Hind: body, rotor, tail rotor and gun turret as separate pieces with their own pivots, two LODs, one packed material.
  $VENV/python Tools/bots/gunship.py      then  python3 -I Tools/u.py method Hardscope.EditorTools.BotAssets.Build"""
import os, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '..', 'assets'))
from common import ROOT, RAW, BLENDER
from gltf_textures import Doc, pack
SRC = f'{RAW}/objaverse/bb65bdfde2c54007a52dfbe1d91d930d/model.glb'; OUT = f'{ROOT}/Assets/Game/Multiplayer/Gunship'
BL = BLENDER
r = subprocess.run([BL, '-b', '--factory-startup', '--disable-autoexec', '-P', HERE + '/gunship_blender.py', '--', SRC, OUT + '/SK_Gunship.fbx'], capture_output=True, text=True)
print('\n'.join(l for l in (r.stdout + r.stderr).splitlines() if l.startswith('@@') or 'Error' in l or 'Traceback' in l))
print(pack(Doc(SRC), 0, OUT + '/T_Gunship', 2048))

# No real nation's markings: grow the surrounding paint over the two red stars.
import numpy as np
from PIL import Image, ImageFilter
p = OUT + '/T_Gunship_BC.jpg'; im = Image.open(p).convert('RGB'); a = np.asarray(im).astype(np.float32); yy, xx = np.mgrid[:a.shape[0], :a.shape[1]]; rng = np.random.default_rng(3)
for cx, cy, r in ((139, 389, 34), (709, 6, 36)):
    inside = (xx - cx) ** 2 + (yy - cy) ** 2 < r * r; red = (a[..., 0] > a[..., 1] * 1.5) & (a[..., 0] > 90); white = a.min(-1) > 165; mask = Image.fromarray(((inside & (red | white)) * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7)); hole = np.asarray(mask) > 0; todo = hole.copy()
    while todo.any():
        k = ~todo & (a.max(-1) > 60) | hole & ~todo; k[-3:] = False; s = np.zeros_like(a); n = np.zeros(a.shape[:2], np.float32)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1): s += np.roll(a * k[..., None], (dy, dx), (0, 1)); n += np.roll(k.astype(np.float32), (dy, dx), (0, 1))
        edge = todo & (n > 0); a[edge] = s[edge] / n[edge][:, None]; todo &= ~edge
    a[hole] += rng.normal(0, 4, (hole.sum(), 1))
Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(p, quality=92)
