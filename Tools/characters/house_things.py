"""Blender: what the undead of the White House carry and wear loose: tray, bell, shears, sack, sabre, standard, and the Detail's armour piece by piece.
  Blender -b --factory-startup --disable-autoexec -P house_things.py -- <bodies dir> <HouseThings.hsb>
Frames: tray and bell have their middle at the origin, the tray's face looks along +z. Things with a handle: grip at the origin, blade along +z, edge toward +y. Armour: seen from the joint of its bone in the reference pose of Dead_Detail. Pictures: house_things_tex.py, same cells."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from tailor import *; from things_atlas import CELLS; import hsb
a = sys.argv[sys.argv.index('--') + 1:]; arr = {}; NO = np.zeros(NB); LOG = []
def cell(n, box=(0, 0, 1, 1)): x, y, w, h = [v / 2048 for v in CELLS[n]]; return x + box[0] * w, y + box[1] * h, x + box[2] * w, y + box[3] * h
def out(name, *parts):
    s = mw.Soup.join(parts); s.w = np.zeros(s.p.shape[:2] + (NB,)); s.w[..., 0] = 1; s.part[:] = 0; b = mw.build(s); b['col'][:] = [0, 0, 0, 255]
    for q in ('pos', 'nrm', 'tan', 'uv', 'col', 'idx'): arr[f'{name}.{q}'] = b[q]
    LOG.append((name, len(b['idx']) // 3, np.round(s.p.reshape(-1, 3).min(0), 2), np.round(s.p.reshape(-1, 3).max(0), 2)))
def L(c, ax, prof, n, m, sq=(1, 1), up=(0, 1, 0.01)): return lathe(np.array(c, float), ax, prof, n, NO, sq, cell(m), up)
def grid(P, m, box=(0, 0, 1, 1), closed=False, both=False): P = np.asarray(P, float); return sheet(P, np.zeros(P.shape[:2] + (NB,)), cell(m, box), closed=closed, both=both)
def outward(s, c=(0, 0, 0)):
    if np.sum(s.n.mean(1) * (s.p.mean(1) - c), 1).sum() < 0: s.n = -s.n[:, ::-1]; s.p = s.p[:, ::-1]; s.uv = s.uv[:, ::-1]
    return s
def hard(s): s.n = np.repeat(norm(np.cross(s.p[:, 1] - s.p[:, 0], s.p[:, 2] - s.p[:, 0]))[:, None], 3, 1); return s
def box(c, r, m):
    """A block with rounded edges."""
    u = np.linspace(-1, 1, 5); u = np.sign(u) * np.abs(u) ** 0.55; A, B = np.meshgrid(u, u, indexing='ij'); f = []
    for ax in range(3):
        for sg in (-1, 1): q = np.zeros((5, 5, 3)); q[..., ax] = sg; q[..., (ax + 1) % 3] = A; q[..., (ax + 2) % 3] = B; q = q / (np.sum(np.abs(q) ** 8, -1) ** (1 / 8))[..., None]; f.append(outward(grid(q * r + c, m), c))
    return mw.Soup.join(f)

# ---- the tray: silver, 56 cm on a man of normal size (75 on him), its rim turned up. The picture lies flat on it
def disc(rows, sg):
    n = 56; t = np.arange(n) / n * 2 * np.pi; s = outward(grid([np.stack([np.cos(t) * r, np.sin(t) * r, np.full(n, z)], 1) for r, z in rows], 'tray', closed=True), (0, 0, -9 * sg)); x0, y0, x1, y1 = cell('tray' if sg > 0 else 'trayback'); q = s.p[..., :2] / 0.60 + 0.5; s.uv = np.stack([x0 + q[..., 0] * (x1 - x0), 1 - (y0 + (1 - q[..., 1]) * (y1 - y0))], -1); return s
out('tray', disc([(0.002, 0.004), (0.10, 0.004), (0.205, 0.004), (0.215, 0.006), (0.245, 0.016), (0.275, 0.024), (0.281, 0.024)], 1), disc([(0.002, -0.001), (0.12, -0.001), (0.215, -0.001), (0.247, 0.010), (0.277, 0.018), (0.283, 0.021), (0.281, 0.024)], -1))
out('bell', L((0, 0, 0), (0, -1, 0), [(-0.075, 0.001), (-0.075, 0.009), (-0.06, 0.012), (-0.035, 0.007), (-0.02, 0.007), (-0.012, 0.011), (0.0, 0.020), (0.02, 0.027), (0.04, 0.032), (0.055, 0.042), (0.058, 0.043)], 20, 'brass'), L((0, 0, 0), (0, -1, 0), [(0.02, 0.002), (0.045, 0.004), (0.053, 0.008), (0.060, 0.006), (0.063, 0.001)], 8, 'iron'))
# ---- shears: two halves about a joint 0.72 ahead of the fists; half a lies in the right hand, half b turns about the joint, which is its origin
def half(sg):
    J = 0.72; t = np.linspace(0, 1, 15); z = J - 0.03 + t * 0.90; back = sg * (0.030 + 0.105 * np.sin(np.pi * np.clip(t * 1.15, 0, 1)) ** 0.8 * (1 - t) ** 0.35); edge = -sg * (0.004 + 0.022 * np.sin(np.pi * t)); th = 0.013 * (1 - 0.75 * t); y = sg * 0.010; P = lambda x, yy: np.stack([x, yy, z], 1)
    s = hard(outward(grid(np.stack([P(back, y + th), P(back, y - th), P(edge, y - th * 0.15), P(edge, y + th * 0.15)], 1), 'blade', closed=True), (sg * 0.02, y, J + 0.4))); x0, y0, x1, y1 = cell('blade'); s.uv = np.stack([x0 + np.clip(0.5 + s.p[..., 0] * 3.2, 0, 1) * (x1 - x0), 1 - (y0 + np.clip((s.p[..., 2] - J + 0.05) / 0.95, 0, 1) * (y1 - y0))], -1)
    p = [s, L((0, 0, -0.10), (0, 0, 1), [(0, 0.004), (0.004, 0.024), (0.06, 0.027), (0.14, 0.024), (0.24, 0.022), (0.36, 0.020), (0.362, 0.025), (0.40, 0.025), (0.41, 0.016)], 12, 'wood'), L((0, 0, 0.28), (0, 0, 1), [(0, 0.015), (0.20, 0.016), (0.36, 0.021), (0.44, 0.030)], 8, 'iron', sq=(1, 0.8))]
    if sg > 0: p.append(L((0, -0.022, J), (0, 1, 0), [(0, 0.001), (0.001, 0.036), (0.006, 0.040), (0.038, 0.040), (0.044, 0.034), (0.046, 0.001)], 12, 'iron', up=(0, 0, 1)))
    return p
B = half(-1)
for q in B: q.p = q.p - [0, 0, 0.72]
out('shears_a', *half(1)); out('shears_b', *B)
# ---- sabre: 0.86 of blade, a little curved, brass guard
t = np.linspace(0, 1, 18); z = 0.05 + t * 0.86; arc = -0.075 * t ** 2; wd = 0.017 * (1 - 0.35 * t) * np.minimum(1, (1.0 - t) * 9 + 0.05); th = 0.0042 * (1 - 0.6 * t); ring = np.stack([np.stack([x * th, arc + yy * wd, z], 1) for x, yy in ((0, 1), (1, -0.2), (0.8, -1), (-0.8, -1), (-1, -0.2))], 1); blade = hard(outward(grid(ring, 'blade', closed=True), (0, -0.02, 0.5)))
g = np.linspace(0, 1, 12); gp = np.stack([0 * g, 0.012 + 0.055 * np.sin(np.pi * g) ** 0.7, 0.052 - 0.145 * g], 1); gx = np.array([1.0, 0, 0]); gu = np.cross(norm(np.gradient(gp, axis=0)), gx); guard = outward(grid(np.stack([gp + 0.0075 * np.cos(q) * gx + 0.0035 * np.sin(q) * gu for q in np.arange(6) / 6 * 2 * np.pi], 1), 'brass', closed=True), (0, 0.03, -0.02))
out('sabre', blade, guard, L((0, 0, -0.085), (0, 0, 1), [(0, 0.004), (0.004, 0.015), (0.012, 0.016), (0.016, 0.0125), (0.06, 0.0145), (0.12, 0.0125), (0.125, 0.012)], 10, 'leather', sq=(0.8, 1.1)), L((0, 0, 0.040), (0, 0, 1), [(0, 0.012), (0.003, 0.034), (0.010, 0.034), (0.013, 0.010)], 14, 'brass', sq=(0.55, 1.1)), L((0, 0, -0.10), (0, 0, 1), [(0, 0.001), (0.003, 0.014), (0.014, 0.017), (0.020, 0.012)], 10, 'brass'))
# ---- the sack: its neck at the origin, it hangs along -y, heavy at the end; something inside pushes out
n, m = 22, 14; q = np.arange(n) / n * 2 * np.pi; rows = []; gap = lambda x: np.angle(np.exp(1j * (q - x)))
for k in range(m):
    t = k / (m - 1); r = (0.055 - 0.028 * np.exp(-((t - 0.09) / 0.05) ** 2) + 0.20 * smooth(t, 0.10, 0.62)) * np.sqrt(np.clip(1 - np.clip((t - 0.74) / 0.262, 0, 1) ** 2, 0.0004, 1)); w = r * (1 + 0.10 * np.sin(q * 3 + k * 0.5) * smooth(t, 0.2, 0.6) + 0.06 * np.sin(q * 7 + k)); lump = 0.05 * np.exp(-(gap(2.1) / 0.4) ** 2 - ((t - 0.62) / 0.1) ** 2) + 0.045 * np.exp(-(gap(4.4) / 0.35) ** 2 - ((t - 0.78) / 0.09) ** 2); rows.append(np.stack([np.sin(q) * (w + lump), np.full(n, 0.07 - t * 0.92), np.cos(q) * (w * 0.9 + lump)], 1))
out('sack', outward(grid(rows, 'sack', closed=True), (0, -0.4, 0)), L((0, -0.03, 0), (0, 1, 0), [(-0.012, 0.030), (-0.010, 0.036), (0.0, 0.039), (0.010, 0.036), (0.012, 0.030)], 12, 'wood'))
# ---- the standard: an iron pole with a torn cloth; grip 0.95 above its point
u = np.linspace(0, 1, 9); cloth = np.stack([np.stack([0.02 + v * 0.50 + 0 * u, 0.03 * np.sin(v * 7 + u * 2), 1.18 - u * (0.62 - 0.22 * v + 0.07 * np.sin(v * 17))], 1) for v in np.arange(8) / 7], 1)
out('standard', L((0, 0, -0.95), (0, 0, 1), [(0, 0.001), (0.12, 0.016), (0.14, 0.022), (0.16, 0.015), (2.10, 0.013), (2.12, 0.026), (2.14, 0.026), (2.16, 0.010), (2.34, 0.001)], 10, 'iron'), L((-0.02, 0, 1.19), (1, 0, 0), [(0, 0.001), (0.001, 0.009), (0.56, 0.008), (0.561, 0.001)], 8, 'iron'), grid(cloth, 'flag', both=True))

# ---- the Detail's armour: shells over his own chest, 3 cm thick
d = np.load(f'{a[0]}/Dead_Detail_paint.npz'); j = d['j']; W = np.zeros(d['w'].shape + (NB,)); np.put_along_axis(W, d['w'][..., None].astype(int), 1, -1); s = mw.Soup(d['p'].astype(float), d['n'].astype(float), d['uv'].astype(float), W); T = Torso(Work(s, np.full(len(s), 'b'), j)); hip = j[0, 1]
def shell(name, bone, a0, a1, y0, y1, gap=0.012, thick_=0.028, cols=22, rows=18, shape=None, extra=()):
    P, _ = T.grid(np.linspace(a0, a1, cols), np.linspace(y0, y1, rows) * hip, 0.0); P = blur_grid(P, 4); D = norm(P * [1, 0, 1]); u, v = np.linspace(-1, 1, cols), np.linspace(0, 1, rows)
    if shape:
        for r in range(rows): x = u * shape(v[r]); P[r] = np.stack([np.interp(x, u, P[r][:, i]) for i in range(3)], 1); D[r] = norm(np.stack([np.interp(x, u, D[r][:, i]) for i in range(3)], 1))
    e = np.sqrt(np.clip(np.minimum(1 - np.abs(u)[None], np.minimum(v, 1 - v)[:, None] * 2) / 0.16, 0, 1)); O, N = P + D * (gap + thick_ * (0.35 + 0.65 * e))[..., None], P + D * gap; mid = P.mean((0, 1)); within = mid - D.mean((0, 1)) * 0.3; back = outward(grid(N, 'nylon', (0, 0, 0.2, 0.2)), within); back.p, back.n, back.uv = back.p[:, ::-1], -back.n[:, ::-1], back.uv[:, ::-1]
    parts = [outward(grid(O, 'nylon'), within), back] + [outward(grid(np.stack([A, B]), 'nylon', (0, 0, 1, 0.05)), mid) for A, B in ((O[0], N[0]), (O[-1], N[-1]), (O[:, 0], N[:, 0]), (O[:, -1], N[:, -1]))]; sg = np.sign(np.cos(np.radians((a0 + a1) / 2)))
    for x, y, r in extra: h = T.hit([x, y * hip, sg * 0.8], [0, 0, -sg]); parts.append(box(h[0] + [0, 0, sg * (gap + thick_ + r[2] * 0.8)], np.array(r), 'pouch'))
    for q in parts: q.p = q.p - j[I[bone]]
    out(name, *parts)
wide = lambda k: lambda v: k + (1 - k) * smooth(v, 0.05, 0.40)
shell('vest_front', 'Spine2', -46, 46, 1.62, 1.265, shape=wide(0.60), extra=[(x, 1.33, (0.032, 0.05, 0.016)) for x in (-0.085, 0, 0.085)])
shell('vest_belly', 'Spine', -54, 54, 1.25, 1.055, rows=10, extra=[(x, 1.13, (0.045, 0.05, 0.022)) for x in (-0.10, 0.10)])
shell('vest_back', 'Spine2', 130, 230, 1.62, 1.23, shape=wide(0.62), extra=[(0.0, 1.42, (0.09, 0.10, 0.018))])
shell('vest_left', 'Spine1', -128, -58, 1.36, 1.10, rows=12, cols=14); shell('vest_right', 'Spine1', 58, 128, 1.36, 1.10, rows=12, cols=14)
hsb.write(a[1], arr, name='HouseThings')
for l in LOG: print('THING', *l)
