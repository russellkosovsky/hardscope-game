"""Paints the skin of the earth-filled wall units: grey-tan felt pressed out between galvanised wires. $VENV/python hesco_tex.py out_dir
T_Hesco_BC/_N/_MAS, 2 x 2 tiles: A (top left) and B (top right) = everyday panels, C (bottom left) = torn open, D (bottom right) = the sand and stones on top.
A panel is 1.06 x 1.37 m = 14 x 18 wire squares. T_DetailFelt.png = fibres for close up: R, G = slope, B = tone. Stains and tints come from the shader, so no two units look the same."""
import os, sys, numpy as np
from PIL import Image, ImageDraw
OUT = sys.argv[1]; HOME = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Game/Maps/Outpost'); os.makedirs(OUT, exist_ok=True)
R = 1200; W, H = 1.06, 1.37; w, h = round(W * R), round(H * R); X, Y = np.meshgrid((np.arange(w) + .5) / R, H - (np.arange(h) + .5) / R)  # metres, Y up
X = X.astype(np.float32); Y = Y.astype(np.float32); SAND = np.array([.735, .625, .475], np.float32); rng = np.random.default_rng(11)
def step(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def noise(sx, sy=None, seed=0, shape=(h, w)):  # smooth noise 0..1, blobs of sx by sy metres
    sy = sy or sx; g = np.random.default_rng(seed).random((max(2, round(shape[0] / R / sy) + 3), max(2, round(shape[1] / R / sx) + 3))).astype(np.float32); m = Image.fromarray(g).resize((round(g.shape[1] * sx * R), round(g.shape[0] * sy * R)), Image.BICUBIC); return np.asarray(m)[int(sy * R / 2):, int(sx * R / 2):][:shape[0], :shape[1]]
def fbm(s, seed, n=4): return sum(noise(s / 2 ** i, seed=seed + i) * .5 ** i for i in range(n)) / sum(.5 ** i for i in range(n))
def gauss(a, r):
    f = np.fft.rfft2(np.pad(a, 64, 'edge')); fy = np.fft.fftfreq(a.shape[0] + 128)[:, None]; fx = np.fft.rfftfreq(a.shape[1] + 128)[None]; return np.fft.irfft2(f * np.exp(-2 * (np.pi * r) ** 2 * (fx * fx + fy * fy)), (a.shape[0] + 128, a.shape[1] + 128))[64:-64, 64:-64].astype(np.float32)
def panel(seed, flap, torn=False):
    n = lambda *a, k=0: noise(*a, seed=seed * 100 + k); px, py = W / 14, H / 18; rw = .0021
    gx = (X + .006 * (n(.3, .22, k=1) - .5) + .003 * (n(.07, k=2) - .5) * step(0, .04, X) * step(0, .04, W - X)) / px; gy = (Y + .010 * (n(.35, .3, k=3) - .5)) / py
    dx, dy = np.abs(gx - np.round(gx)) * px, np.abs(gy - np.round(gy)) * py; ix, iy = np.floor(gx).astype(int) % 14, np.floor(gy).astype(int) % 18
    sx, sy = 2 * (gx - np.floor(gx)) - 1, 2 * (gy - np.floor(gy)) - 1; pillow = ((1 - np.abs(sx) ** 2.4) * (1 - np.abs(sy) ** 2.4)) ** .85
    full = (.0012 + .0042 * np.random.default_rng(seed).random((18, 14)))[iy, ix] * (.30 + 1.3 * n(.45, k=4)); fabric = full * pillow
    warp = n(.10, .16, k=5); fold = 1 - np.abs(2 * noise(.055, .20, seed * 100 + 6) - 1 + (warp - .5) * .7); fabric += .0042 * np.clip(fold - .72, 0, 1) / .28 * step(.35, .75, n(.3, k=7)) * pillow ** .4  # creases
    fabric += .0011 * (fbm(.05, seed * 100 + 20) - .5) + .0002 * (np.random.default_rng(seed + 5).random((h, w)) - .5)
    hole = np.zeros((h, w), np.float32); trail = hole.copy()
    if torn:
        t = np.clip((1.06 - Y) / .56, 0, 1); cx = .36 + .30 * t ** 1.5 + .05 * np.sin(t * 7) + .012 * (n(.03, k=30) - .5) * 2; wide = .072 * np.clip(np.sin(np.pi * t), 0, 1) ** .7 + .012 * (n(.045, k=31) - .5) * 2
        edge = wide - np.abs(X - cx); hole = step(0, .004, edge) * ((Y < 1.06) & (Y > .50)); rim = step(-.03, -.002, edge) * (1 - hole) * step(.47, .53, Y) * step(1.09, 1.03, Y); fabric += rim * .010
        low = step(.66, .30, Y) * step(-.02, .08, .125 + (.66 - Y) * .10 - np.abs(X - .655)); trail = np.clip(low * (.35 + 1.2 * n(.06, .10, k=32)) + hole * 0, 0, 1) * (Y < .62)
    felt = np.stack([np.full((h, w), c, np.float32) for c in (.655, .605, .520)], -1); tone = 1 + .13 * (fbm(.22, seed * 100 + 40) - .5) + .07 * (n(.012, k=44) - .5) + .05 * (np.random.default_rng(seed + 9).random((h, w)) - .5)
    c = felt * tone[..., None]; gyh = -np.gradient(gauss(fabric, 5), 1 / R, axis=0)  # slope upwards
    dust = np.clip(-gyh * 1.5, 0, 1) * .5 + .45 * step(.42, 0, Y + .28 * (n(.10, .16, k=8) - .5)) ; dust = np.clip(dust + trail * .85, 0, .92); c = c * (1 - np.clip(gyh * .45, 0, .22))[..., None]
    drip = step(.52, .80, noise(.035, .75, seed * 100 + 9)) * step(.15, .9, Y) * .20; c *= (1 - drip)[..., None] * np.array([1, .985, .96]); c = c * (1 - dust[..., None]) + SAND * (.93 + .14 * n(.02, k=10))[..., None] * dust[..., None]
    fabric += trail * .004 * (.6 + n(.015, k=33)); ao = 1 - .46 * np.exp(-(dx / .0070) ** 2) - .38 * np.exp(-(dy / .0070) ** 2); ao = np.clip(ao, .35, 1)
    if torn:  # behind the gash: a hollow above, sand that ran out below
        deep = step(.62, 1.0, Y + .10 * (n(.05, k=34) - .5)); inside = SAND[None, None] * (.90 - .62 * deep)[..., None] * (.85 + .3 * n(.012, k=35))[..., None]; c = c * (1 - hole[..., None]) + inside * hole[..., None]; c = c * (1 + .20 * rim * step(.4, .7, n(.008, .02, k=36)))[..., None]; fabric = fabric * (1 - hole) - .016 * hole * (.4 + deep); ao = ao * (1 - hole) + hole * (.95 - .5 * deep); ao *= 1 - .35 * step(-.05, 0, edge) * (1 - hole) * (Y > .5) * (Y < 1.06)
    # wires: uprights outside, cross wires behind them, both a little bent; dull zinc, rust where water sits
    base = gauss(fabric, 7) * .25; wy = np.clip(1 - (dy / rw) ** 2, 0, 1) ** .5; wx = np.clip(1 - (dx / rw) ** 2, 0, 1) ** .5; mw = np.maximum(step(rw * 1.05, rw * .80, dy), step(rw * 1.05, rw * .80, dx)); lie = np.where(dx < rw, .0045 + wx * rw, .0022 + wy * rw) + base
    rust = step(.68, .92, fbm(.16, seed * 100 + 50) + .22 * np.exp(-(np.hypot(dx, dy) / .010) ** 2)); zinc = (np.array([.60, .60, .585], np.float32) * (1 - rust[..., None]) + np.array([.44, .30, .20], np.float32) * rust[..., None]) * (.92 + .16 * n(.03, k=11))[..., None]
    coil = np.minimum(X, W - X); wind = .5 + .5 * np.sin((Y * 2 * np.pi / .030) + coil / .026 * np.pi); mc = step(.027, .024, coil) * step(.45, .62, wind); shade = step(.034, .024, coil); mw = np.where(coil < .027, mc, mw); lie = np.where(coil < .027, .002 + .007 * np.sin(np.clip(coil / .026, 0, 1) * np.pi) + .003 * wind, lie); ao = np.where(coil < .027, .45 + .5 * mc, ao * (1 - .35 * step(.075, .027, coil)))
    # felt folded over the top wire, hanging down in front of the mesh
    fall = flap(X) + .030 * (n(.06, k=12) - .5) + .010 * (n(.008, k=13) - .5); hem = Y - (H - fall); over = step(0, .0025, hem) * (fall > .012); under = step(-.020, 0, hem) * (1 - over) * (fall > .012); pleat = noise(.05, .5, seed * 100 + 14); top = .010 + .010 * pleat + .004 * step(.02, 0, hem)
    fabric = fabric * (1 - over) + top * over; mw = mw * (1 - over); ao = ao * (1 - over) + over * (.72 + .28 * step(.25, .7, pleat)); ao *= 1 - .55 * under; c = c * (1 - over[..., None]) + (felt * 1.05 * tone[..., None] * (.90 + .16 * pleat)[..., None]) * over[..., None]
    z = np.where(mw > .5, lie, fabric); z = gauss(z, .7); c = c * (1 - mw[..., None]) + zinc * mw[..., None]; c = c * (.70 + .30 * ao)[..., None]; metal = mw * (1 - rust * .85) * .35; smooth = .07 + mw * (.38 - .22 * rust); ny, nx = np.gradient(z, 1 / R); return c, np.stack([-nx, ny], -1), np.stack([metal, ao, smooth], -1)
def fit(a, size=(1024, 1024)): return np.stack([np.asarray(Image.fromarray(a[..., i].astype(np.float32)).resize(size, Image.LANCZOS)) for i in range(a.shape[-1])], -1)
A = panel(1, lambda x: .115 * step(.06, .16, x) * step(.66, .52, x)); B = panel(2, lambda x: .075 + .07 * step(.55, .95, x) - .05 * step(.30, .22, np.abs(x - .32))); C = panel(3, lambda x: .06 * step(.62, .74, x), True)
s = f'{HOME}/Surfaces/SandStony/T_SandStony'; s = s if os.path.exists(s + '_BC.jpg') else s.replace('Maps/Outpost', 'Environment'); im = [Image.open(s + e) for e in ('_BC.jpg', '_N.png', '_MAS.png')]
def cut(i): k = i.width / 2.5 * 1.06; return np.asarray(i.convert('RGBA').crop((int(i.width * .1), int(i.height * .15), int(i.width * .1 + k), int(i.height * .15 + k))).resize((1024, 1024), Image.LANCZOS)).astype(np.float32) / 255
bc, nm, ms = map(cut, im); D = (bc[..., :3] * np.array([.86, .84, .83]), (nm[..., :2] * 2 - 1) * 1.1, np.stack([ms[..., 0], ms[..., 1], ms[..., 3] * .75], -1))
def sheet(k): a, b, c = fit(A[k]), fit(B[k]), fit(C[k]); return np.concatenate([np.concatenate([a, b], 1), np.concatenate([c, D[k]], 1)], 0)
q = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
Image.fromarray(q(sheet(0))).save(f'{OUT}/T_Hesco_BC.jpg', quality=93); g = sheet(1); g[1024:, 1024:] /= np.sqrt(np.clip(1 - (g[1024:, 1024:] ** 2).sum(-1, keepdims=True), .1, 1)); v = np.concatenate([g, np.ones_like(g[..., :1])], -1); v /= np.linalg.norm(v, axis=-1, keepdims=True); Image.fromarray(q(v * .5 + .5)).save(f'{OUT}/T_Hesco_N.png')
m = sheet(2); Image.fromarray(q(np.stack([m[..., 0], m[..., 1], 0 * m[..., 0], m[..., 2]], -1)), 'RGBA').resize((1024, 1024), Image.BOX).save(f'{OUT}/T_Hesco_MAS.png')
# fibres, seamless
n = 1024; im = Image.new('F', (n * 3, n * 3), 0.); d = ImageDraw.Draw(im); acc = np.zeros((n, n), np.float32)
for layer in range(6):
    im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im)
    for _ in range(420):
        x, y, a, bend, l = rng.random() * n, rng.random() * n, rng.random() * 6.3, rng.normal(0, .03), rng.integers(8, 22); p = []
        for _ in range(l): p.append((x, y)); x += 9 * np.cos(a); y += 9 * np.sin(a); a += bend
        for ox in (-n, 0, n):
            for oy in (-n, 0, n): d.line([(u + ox, v + oy) for u, v in p], fill=int(rng.integers(110, 255)), width=2)
    acc = np.maximum(acc * .86, np.asarray(im).astype(np.float32) / 255 * (.55 + .09 * layer))
acc = np.asarray(Image.fromarray(acc).resize((512, 512), Image.BOX)); gy, gx = np.gradient(np.pad(acc, 1, 'wrap')); gx, gy = gx[1:-1, 1:-1], gy[1:-1, 1:-1]; tone = acc - acc.mean()
Image.fromarray(q(np.stack([.5 - gx * 1.1, .5 + gy * 1.1, .5 + tone * .55], -1))).save(f'{OUT}/T_DetailFelt.png'); print('ok', [round(float(x), 3) for x in sheet(0)[:1024].reshape(-1, 3).mean(0)])
