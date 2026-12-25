"""Four puffs of thick smoke as volumes, lit from six sides, for the column over the crash.  $VENV/python smoke.py out.png [preview.jpg]
Left half: R, G, B, A = how much light arrives from the right, left, top, bottom. Right half: R = from the front, G = from behind, A = density. Each half holds 2 x 2 puffs."""
import sys, numpy as np
from PIL import Image
N, D = 352, 144; ax = np.linspace(-1, 1, N, dtype=np.float32); az = np.linspace(-1, 1, D, dtype=np.float32); X, Y, Z = np.meshgrid(ax, -ax, az, indexing='xy')  # rows go down, Y up, Z towards the eye
def noise(f, r):  # smooth 3-D value noise, f cells across
    g = r.random((f + 2,) * 3).astype(np.float32)
    for k, a in enumerate((ax, ax, az)):
        t = (a * .5 + .5) * f; i = np.minimum(t.astype(int), f); w = t - i; w = (w * w * (3 - 2 * w)).reshape([-1 if j == k else 1 for j in range(3)]); g = np.take(g, i, k) * (1 - w) + np.take(g, i + 1, k) * w
    return g
def puff(seed):
    r = np.random.default_rng(seed); big = noise(3, r) - .5; bill = sum(np.abs(2 * noise(f, r) - 1) * a for f, a in ((5, .5), (10, .27), (20, .15), (40, .08))); rad = np.sqrt((X * r.uniform(1.0, 1.12)) ** 2 + (Y * r.uniform(1.0, 1.12)) ** 2 + Z ** 2)
    rho = np.clip((.93 - rad + .34 * big + .52 * (bill - .36)) / .20, 0, 1); rho = rho * rho * (3 - 2 * rho) * np.clip((1 - np.maximum(np.maximum(np.abs(X), np.abs(Y)), np.abs(Z))) / .06, 0, 1) * (.55 + .9 * noise(6, r)); dx, dz = 2 / N, 2 / D
    def light(axis, flip, d): a = np.flip(rho, axis) if flip else rho; t = (np.cumsum(a, axis) - a * .5) * d; t = np.flip(t, axis) if flip else t; return .68 * np.exp(-6.5 * t) + .32 * np.exp(-1.5 * t)  # the second term stands for light scattered many times
    step = 1 - np.exp(-rho * 5.2 * dz); see = np.flip(np.cumprod(np.flip(1 - step, 2), 2), 2) / np.maximum(1 - step, 1e-4); w = see * step; a = w.sum(2); out = [(w * light(*s)).sum(2) / np.maximum(a, 1e-3) for s in ((1, True, dx), (1, False, dx), (0, False, dx), (0, True, dx), (2, True, dz), (2, False, dz))]
    return [np.asarray(Image.fromarray(o.astype(np.float32)).resize((512, 512), Image.BICUBIC)) for o in out + [a]]
P = [puff(s) for s in (3, 8, 14, 21)]; tile = lambda k: np.concatenate([np.concatenate([P[0][k], P[1][k]], 1), np.concatenate([P[2][k], P[3][k]], 1)], 0); T = [tile(k) for k in range(7)]
top = np.percentile(np.stack(T[:6])[:, T[6] > .5], 99); q = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8); L = [q(t / top) for t in T[:6]]; a = q(T[6] / T[6].max())
Image.fromarray(np.concatenate([np.stack(L[:4], -1), np.stack([L[4], L[5], 0 * a, a], -1)], 1), 'RGBA').save(sys.argv[1]); print('brightest', round(float(top), 3), 'densest', round(float(T[6].max()), 3))
if len(sys.argv) > 2:
    s = np.array([.5, .62, .35]) / np.linalg.norm([.5, .62, .35]); lit = (T[0] * s[0] ** 2 + T[2] * s[1] ** 2 + T[4] * s[2] ** 2) / top; c = (.22 * (lit[..., None] * 4.2 * np.array([1, .95, .86]) + T[2][..., None] / top * np.array([.5, .62, .85]))); al = (T[6] / T[6].max())[..., None]; Image.fromarray(q((c * al + np.array([.36, .5, .72]) * (1 - al)).clip(0, 1) ** (1 / 2.2))).resize((560, 560)).save(sys.argv[2], quality=88)
