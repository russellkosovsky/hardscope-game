"""The killstreak's cloud and the dust its wave drives before it: simulated, drawn, packed into sheets for FxNuke.shader and FxNukeFront.shader.
  $VENV/python -I Tools/vfx/nuke/make_nuke.py <work dir> [--cells 480] [--front-cells 512]      simulates what is missing (cloud about an hour and 2 GB, front ten minutes and 1 GB), then draws and packs (minutes)
Then Tools/u.py method Hardscope.EditorTools.FxBuilder.Build. The work dir keeps the moments (*.vol, about 0.5 GB), so light, density and pictures can be changed without simulating again.
Sheets, all numbers, not colours. T_FxNukeLight: R, G, B = root of the light that arrives from the right, the left, above; A = cover. T_FxNukeHeat: R = root of the light from the front, G = brightness temperature of what glows,
B = the same for fire light on smoke, A = share of dust. T_FxNukeMove: R, G = 0.5 + metres a second / 256. T_FxNukeFront: R, G = which way the dust's surface looks (across, up), B = root of the light from above, A = cover. frames.json: how many metres each picture shows."""
import sys, os, glob, json, shutil, struct, subprocess, numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..'); TEX = ROOT + '/Assets/Game/Vfx/Textures'; W = os.path.abspath(sys.argv[1]); opt = lambda k, d: sys.argv[sys.argv.index(k) + 1] if k in sys.argv else d
PX, PY, COLS, FX, FY, FCOLS, FCOUNT = 512, 448, 8, 1024, 256, 2, 8
def run(*a): subprocess.run(['nice', '-n', '10', *map(str, a)], check=True)
def tool(n): run('clang', '-O3', '-ffast-math', '-mcpu=apple-m1', *(['-framework', 'Accelerate', '-Wno-deprecated-declarations'] if n == 'sim' else []), '-lz', f'{HERE}/{n}.c', '-o', f'{W}/{n}')
def moments(kind, folder, *a):
    d = f'{W}/{folder}'; os.makedirs(d, exist_ok=True)
    if not glob.glob(d + '/*.vol'): run(f'{W}/sim', kind, a[0], d, a[1], a[2])
    v = sorted(glob.glob(d + '/*.vol')); return v, [struct.unpack('3i2f', open(f, 'rb').read(20))[4] for f in v]
def draw(vol, kind, w, h, x, y0, y1):
    raw = W + '/p.raw'; run(f'{W}/draw', vol, raw, kind, w, h, -x, x, y0, y1); p = np.fromfile(raw, np.float32).reshape(11, h, w); os.remove(raw); return p
def filled(p, a):
    """Where there is no cloud the numbers of the nearest cloud go on, or edges get a dark seam."""
    v, w, up = p * a, a.copy(), []
    while min(w.shape) > 2: up.append((v, w)); h, l = w.shape[0] // 2 * 2, w.shape[1] // 2 * 2; q = lambda z: z[..., :h, :l].reshape(*z.shape[:-2], h // 2, 2, l // 2, 2).mean((-3, -1)); v, w = q(v), q(w)
    c = v / np.maximum(w, 1e-6)
    for v, w in reversed(up): b = np.repeat(np.repeat(c, 2, -2), 2, -1); b = np.pad(b, [(0, 0)] * (b.ndim - 2) + [(0, w.shape[0] - b.shape[-2]), (0, w.shape[1] - b.shape[-1])], mode='edge'); k = np.clip(w * 20, 0, 1); c = v / np.maximum(w, 1e-6) * k + b * (1 - k)
    return c
byte = lambda x: (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)
def save(n, a): Image.fromarray(a).save(f'{W}/{n}.png'); shutil.copyfile(f'{W}/{n}.png', f'{TEX}/{n}.png.new'); os.replace(f'{TEX}/{n}.png.new', f'{TEX}/{n}.png'); print(n, a.shape, round(os.path.getsize(f'{TEX}/{n}.png') / 1e6, 1), 'MB', flush=True)
os.makedirs(W, exist_ok=True); [tool(n) for n in ('sim', 'draw')]; out = dict(columns=COLS, frontColumns=FCOLS)
if '--only-front' not in sys.argv:
    v, t = moments('cloud', opt('--cloud', 'big'), opt('--cells', 480), 0.25, 10.6); every = t[1] - t[0]; k = [i for i, s in enumerate(t) if s >= 0.7][:40]; n = len(k); rows = -(-n // COLS); boxes = []
    for i in k:  # how much of the world each picture has to show; the skirt may run out of it at the sides
        a = draw(v[i], 'cloud', 94, 82, 470, 0, 820)[7]; y = np.nonzero(a.max(1) > .05)[0]; top = 820 - y[0] * 10; high = a[:75] > .05; x = np.abs(np.nonzero(high.any(0))[0] * 10 - 465).max() if high.any() else 100; boxes.append((max(x * 1.27, 330), top * 1.05))
    boxes = np.maximum.accumulate(np.array(boxes)); pad = np.pad(boxes, ((2, 2), (0, 0)), mode='edge'); boxes = np.maximum(boxes, sum(pad[j:j + n] for j in range(5)) / 5); boxes[:, 1] = np.minimum(boxes[:, 1], 815)
    L, H, M = np.zeros((rows * PY, COLS * PX, 4), np.uint8), np.zeros((rows * PY, COLS * PX, 4), np.uint8), np.full((rows * PY // 4, COLS * PX // 4, 3), 128, np.uint8)
    for j, i in enumerate(k):
        p = draw(v[i], 'cloud', PX, PY, boxes[j][0], 0, boxes[j][1]); a = p[7]; q = filled(p[[0, 1, 2, 3, 4, 5, 6, 8, 9]], a); r, c = divmod(j, COLS); box = np.s_[r * PY:(r + 1) * PY, c * PX:(c + 1) * PX]; root = np.sqrt(np.clip(q[:4], 0, 1))
        L[box] = byte(np.stack([root[0], root[1], root[2], a], -1)); H[box] = byte(np.stack([root[3], np.clip(q[4], 0, 1) ** .25, np.clip(q[5], 0, 1) ** .25, q[6]], -1)); m = q[7:9].reshape(2, PY // 4, 4, PX // 4, 4).mean((2, 4)); M[r * PY // 4:(r + 1) * PY // 4, c * PX // 4:(c + 1) * PX // 4, :2] = byte(np.moveaxis(m, 0, -1) / 256 + .5)
        print(j, 'of', n, end='\r', flush=True)
    save('T_FxNukeLight', L); save('T_FxNukeHeat', H); save('T_FxNukeMove', M); out.update(first=round(t[k[0]], 4), every=round(every, 4), rows=rows, count=n, frames=[dict(x=round(float(a), 1), y=round(float(b), 1)) for a, b in boxes])
else: out.update({k: v for k, v in json.load(open(HERE + '/frames.json')).items() if not k.startswith('front')})
v, t = moments('wall', opt('--front', 'front'), opt('--front-cells', 512), 0.2, 1.9); pick = np.linspace(1, min(len(v) - 1, 9), FCOUNT).round().astype(int); F = np.zeros((FCOUNT // FCOLS * FY, FCOLS * FX, 4), np.uint8)
for j, i in enumerate(pick): p = draw(v[i], 'wall', FX, FY, 80, 0, 50); q = np.clip(filled(p[:3], p[7]), 0, 1); q[2] = np.sqrt(q[2]); r, c = divmod(j, FCOLS); F[r * FY:(r + 1) * FY, c * FX:(c + 1) * FX] = byte(np.concatenate([q, p[7:8]]).transpose(1, 2, 0))
save('T_FxNukeFront', F); out.update(frontRows=FCOUNT // FCOLS); json.dump(out, open(HERE + '/frames.json', 'w'))
