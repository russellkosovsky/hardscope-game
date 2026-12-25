"""Bring a tiling CC0 material into the game for MapKit architecture (UVs are in metres).
  $VENV/python Tools/assets/surface.py <polyhaven texture id> <Name> [--metres 2.0] [--surface Concrete] [--tex 2048] [--normal 1.0] [--tint r,g,b] [--dir Assets/Game/Environment/Surfaces]
Find ids with: python3 -I Tools/assets/polyhaven.py search textures "asphalt wet".  --metres = real width of one tile.
Then run PropBuilder.BuildAll in Unity -> M_<Name>.mat. Height is stored in the blue channel of _MAS for wetness and blending shaders."""
import json, os, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import ROOT, RAW
import numpy as np
from PIL import Image
a = sys.argv[1:]
if len(a) < 2: sys.exit(__doc__)
def opt(k, d): return a[a.index(k) + 1] if k in a else d
i, name = a[0], a[1]; size = int(opt('--tex', 2048)); d = f'{RAW}/polyhaven/tex/{i}'
subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'polyhaven.py'), 'tex', i, '--res', '2k'], check=True)
f = {os.path.splitext(x)[0]: f'{d}/{x}' for x in os.listdir(d)}; out = f"{ROOT}/{opt('--dir', 'Assets/Game/Environment/Surfaces')}/{name}"; os.makedirs(out, exist_ok=True)
def im(k, mode): return Image.open(f[k]).convert(mode).resize((size, size), Image.LANCZOS)
bc = np.asarray(im('diff', 'RGB')).astype(np.float32); t = opt('--tint', None)
if t: bc *= np.array([float(x) for x in t.split(',')], np.float32)
Image.fromarray(np.clip(bc, 0, 255).astype(np.uint8)).save(f'{out}/T_{name}_BC.jpg', quality=92); im('nor', 'RGB').save(f'{out}/T_{name}_N.png')
one = np.full((size, size), 255, np.uint8)
if 'arm' in f: arm = np.asarray(im('arm', 'RGB')); ao, ro, me = arm[..., 0], arm[..., 1], arm[..., 2]
else: ao = np.asarray(im('ao', 'L')) if 'ao' in f else one; ro = np.asarray(im('rough', 'L')) if 'rough' in f else one // 2; me = one * 0
if 'disp' in f:
    h = np.asarray(Image.open(f['disp'])).astype(np.float32); h = h[..., 0] if h.ndim == 3 else h; lo, hi = np.percentile(h, (1, 99)); h = np.clip((h - lo) / max(1e-6, hi - lo), 0, 1); hh = np.asarray(Image.fromarray((h * 255).astype(np.uint8)).resize((size, size), Image.LANCZOS))
else: hh = one // 2
Image.fromarray(np.stack([me, ao, hh, 255 - ro], -1), 'RGBA').save(f'{out}/T_{name}_MAS.png')
json.dump(dict(name=name, surface=opt('--surface', 'Concrete'), metres=float(opt('--metres', 2)), normal=float(opt('--normal', 1)), height='disp' in f, source='polyhaven:' + i), open(f'{out}/surface.json', 'w'), indent=1)
print('ok', out)
