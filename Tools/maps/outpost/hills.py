"""The valley around Outpost: a 1.2 km heightfield of eroded rock hills with a flat floor in the middle.  $VENV/python hills.py  -> Backdrop/hills.bytes (float16, 385 x 385, row 0 = south) and a preview."""
import os, sys, numpy as np
from PIL import Image
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Game/Maps/Outpost/Backdrop'); os.makedirs(out, exist_ok=True); N = 385; SIZE = 1200.; cell = SIZE / (N - 1); q = np.linspace(-SIZE / 2, SIZE / 2, N); X, Z = np.meshgrid(q, q); r = np.hypot(X, Z); rng = np.random.default_rng(12)
def noise(scale, seed):
    g = np.random.default_rng(seed).random((64, 64)).astype(np.float32); u, v = (X / scale + 900) % 63, (Z / scale + 900) % 63; i, j = u.astype(int), v.astype(int); a, b = u - i, v - j; a, b = a * a * a * (a * (a * 6 - 15) + 10), b * b * b * (b * (b * 6 - 15) + 10); return (g[j, i] * (1 - a) + g[j, i + 1] * a) * (1 - b) + (g[j + 1, i] * (1 - a) + g[j + 1, i + 1] * a) * b
def S(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
wx, wz = noise(150, 1) * 90, noise(150, 2) * 90; X0, Z0 = X.copy(), Z.copy(); X, Z = X + wx, Z + wz; ridge = np.zeros_like(r); amp = 1; tot = 0
for o in range(6): n = 1 - np.abs(noise(190 / 2 ** o, 10 + o) * 2 - 1); ridge += amp * n ** 1.7; tot += amp; amp *= .5
ridge /= tot; X, Z = X0, Z0; ang = np.arctan2(X, Z); wall = .55 + .45 * np.sin(ang * 1 + 2.2) + .25 * np.sin(ang * 3 + .6); rise = S(95, 330, r + 50 * (noise(130, 30) - .5)); H = rise * (18 + 88 * ridge ** 1.4) * (.45 + .75 * np.clip(wall, 0, 1.3)); H *= 1 - .92 * S(26, 8, np.abs(X + 9 + .10 * Z)) * (Z < 0) * S(560, 300, r) # the road leaves south through a gap
H += S(60, 260, r) * 5 * noise(60, 40)
# rain: droplets carve gullies and lay down fans
W = 1.0; Hf = H.astype(np.float64)
for it in range(26):
    n = 9000; px, py = rng.uniform(2, N - 3, n), rng.uniform(2, N - 3, n); dx = dy = np.zeros(n); sp = np.ones(n); wa = np.ones(n); se = np.zeros(n)
    for st in range(42):
        i, j = px.astype(int), py.astype(int); a, b = px - i, py - j; h00, h10, h01, h11 = Hf[j, i], Hf[j, i + 1], Hf[j + 1, i], Hf[j + 1, i + 1]; gx = (h10 - h00) * (1 - b) + (h11 - h01) * b; gy = (h01 - h00) * (1 - a) + (h11 - h10) * a; h = h00 * (1 - a) * (1 - b) + h10 * a * (1 - b) + h01 * (1 - a) * b + h11 * a * b
        dx = dx * .35 - gx * .65; dy = dy * .35 - gy * .65; l = np.hypot(dx, dy) + 1e-6; dx, dy = dx / l, dy / l; nx, ny = np.clip(px + dx, 1, N - 3), np.clip(py + dy, 1, N - 3); i2, j2 = nx.astype(int), ny.astype(int); a2, b2 = nx - i2, ny - j2; h2 = Hf[j2, i2] * (1 - a2) * (1 - b2) + Hf[j2, i2 + 1] * a2 * (1 - b2) + Hf[j2 + 1, i2] * (1 - a2) * b2 + Hf[j2 + 1, i2 + 1] * a2 * b2; dh = h2 - h
        cap = np.maximum(-dh, .02) * sp * wa * 1.6; dep = np.where(dh > 0, np.minimum(dh, se), np.where(se > cap, (se - cap) * .3, 0)); ero = np.where((dh <= 0) & (se <= cap), np.minimum((cap - se) * .28, -dh * .8), 0); ch = dep - ero; se = se - ch
        for (jj, ii, w) in ((j, i, (1 - a) * (1 - b)), (j, i + 1, a * (1 - b)), (j + 1, i, (1 - a) * b), (j + 1, i + 1, a * b)): np.add.at(Hf, (jj, ii), ch * w * .55)
        sp = np.sqrt(np.maximum(sp * sp * .9 - dh * .25, .05)); wa *= .97; px, py = nx, ny
# thermal: loose slopes settle to about 38 degrees below the crags
for _ in range(14):
    for ax in (0, 1):
        d = np.diff(Hf, axis=ax); ex = np.sign(d) * np.maximum(np.abs(d) - cell * 1.05, 0) * .22
        if ax: Hf[:, :-1] += ex; Hf[:, 1:] -= ex
        else: Hf[:-1] += ex; Hf[1:] -= ex
flat = S(52, 105, r); H = Hf * flat; H.astype('<f2').tofile(out + '/hills.bytes')
gy, gx = np.gradient(H, cell); L = np.clip((-gx * -.5 - gy * -.4 + .75) / np.sqrt(gx ** 2 + gy ** 2 + 1), 0, 1); Image.fromarray((L[::-1] * 255).astype(np.uint8)).resize((900, 900)).save(sys.argv[1] if len(sys.argv) > 1 else out + '/../../../../../.swarm/ref/hills.png'); print('max', H.max(), 'at 150-250 m', H[(r > 150) & (r < 250)].mean())
