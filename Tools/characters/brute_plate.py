"""The Brute's welded face plate: a riveted steel shell fitted over the front of the skull.  python brute_plate.py <bodies dir> <source dir> <texture dir>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rig import *; import meshwork as mw, hsb; from textures import *
d = np.load(sys.argv[1] + '/Undead_Brute_prev.npz'); k = d['w'].argmax(1) == I['Head']; h = d['v'][k]; j = d['j'][I['Head']]; lo, hi = np.percentile(h, 2, 0), np.percentile(h, 98, 0); c = np.array([0, (lo[1] + hi[1]) / 2, (lo[2] + hi[2]) / 2 - 0.012]); r = np.maximum((hi - lo) / 2, 0.03) * [1.08, 1.0, 1.0] + 0.016; print('head', lo.round(3), hi.round(3), 'joint', j.round(3))
NA_, NE = 41, 29; az = np.radians(np.linspace(-98, 98, NA_)); el = np.radians(np.linspace(-46, 66, NE)); A_, E_ = np.meshgrid(az, el); 
def surf(t): x = np.sin(A_) * np.cos(E_); y = np.sin(E_); z = np.cos(A_) * np.cos(E_); f = 1 + 0.05 * np.exp(-(A_ / 0.12) ** 2); s = np.stack([x * (r[0] + t), y * (r[1] + t), z * (r[2] + t) * f], -1); return c + s
out, inn = surf(0.014), surf(-0.001); hole = np.zeros((NE - 1, NA_ - 1), bool); ce, ca = np.degrees((E_[:-1, :-1] + E_[1:, 1:]) / 2), np.degrees((A_[:-1, :-1] + A_[1:, 1:]) / 2)
for s in (-1, 1): hole |= (np.abs(ca - s * 24) < 11) & (np.abs(ce - 7 - 0.10 * (np.abs(ca) - 24)) < 4.5)          # eye slits
hole |= (np.abs(ca) < 30) & (np.abs((ca / 5.0) % 2 - 1) < 0.5) & (ce < -22) & (ce > -38)                           # breathing slots
hole |= (ce < -30) & (np.abs(ca) > 70); hole |= (ce > 52) & (np.abs(ca) > 60)
T = []; quad = lambda a, b, c_, d_: T.extend([(a, b, c_), (a, c_, d_)])
for y in range(NE - 1):
    for x in range(NA_ - 1):
        if hole[y, x]: continue
        o = [out[y, x], out[y+1, x], out[y+1, x+1], out[y, x+1]]; i_ = [inn[y, x], inn[y+1, x], inn[y+1, x+1], inn[y, x+1]]; quad(o[0], o[1], o[2], o[3]); quad(i_[3], i_[2], i_[1], i_[0])
        for (dy, dx, a, b) in ((-1, 0, 0, 3), (1, 0, 2, 1), (0, -1, 1, 0), (0, 1, 3, 2)):
            yy, xx = y + dy, x + dx
            if not (0 <= yy < NE - 1 and 0 <= xx < NA_ - 1) or hole[yy, xx]: quad(o[a], o[b], i_[b], i_[a])
T = np.array(T); fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); mid = T.mean(1); flip = np.sum(fn[:1] * (mid[:1] - c), 1)[0] < 0; T = T[:, ::-1] if flip else T
rv = []                                                                                                                                   # rivets
for a, e in [(x, 58) for x in range(-50, 51, 20)] + [(-90, y) for y in range(-20, 50, 17)] + [(90, y) for y in range(-20, 50, 17)] + [(0, y) for y in (20, 34, 47)]:
    a, e = np.radians(a), np.radians(e); n = norm(np.array([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)])); q = c + n * (r + 0.014) * [1, 1, 1 + 0.05 * np.exp(-(a / 0.12) ** 2)]; u = norm(np.cross(n, [0.1, 1, 0.2])); w = np.cross(n, u); ring = [q + (u * np.cos(t) + w * np.sin(t)) * 0.0065 for t in np.linspace(0, 2 * np.pi, 9)]
    for m in range(8): t = np.array([ring[m], q + n * 0.0055, ring[m + 1]]); rv.append(t if np.dot(np.cross(t[1] - t[0], t[2] - t[0]), n) > 0 else t[::-1])
T = np.concatenate([T, rv]); fn = norm(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])); key = (T * 2e4).round().astype(np.int64).reshape(-1, 3); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); rep = np.repeat(fn, 3, 0); acc = np.zeros((inv.max() + 1, 3)); np.add.at(acc, inv, rep); sm = norm(acc)[inv]; nrm = np.where((np.sum(sm * rep, 1) > 0.75)[:, None], sm, rep).reshape(-1, 3, 3)
q = (T - c) / r; uv = np.stack([np.arctan2(q[..., 0], q[..., 2]) / np.pi * 0.85 + 0.5, q[..., 1] * 0.45 + 0.5], -1); b = mw.build(mw.Soup(T - j, nrm, uv, np.zeros((len(T), 3, NB)))); arr = {'plate.' + n: b[n] for n in ('pos', 'nrm', 'tan', 'uv', 'col', 'idx')}; hsb.write(sys.argv[2] + '/BrutePlate.hsb', arr, name='BrutePlate'); print('plate', len(b['idx']) // 3, 'tris')
N = 1024; rust = noise(N, N, 5, 1, 6); fine = noise(N, N, 60, 2, 3); scr = np.clip(noise(N, 16, 200, 3, 2).repeat(N // 16, 1) if False else noise(N, N, 90, 3, 2), 0, 1); m = ramp(rust, 0.42, 0.62); steel = np.array([0.30, 0.30, 0.31]) * (0.7 + 0.5 * fine[..., None]); ru = np.array([0.30, 0.145, 0.075]) * (0.5 + 0.9 * noise(N, N, 24, 4)[..., None]); col = steel * (1 - m[..., None]) + ru * m[..., None]; bl = ramp(noise(N, N, 4, 9, 5), 0.60, 0.74); col = col * (1 - bl[..., None] * 0.9) + np.array([0.12, 0.012, 0.01]) * bl[..., None] * 0.9
H = blur(np.clip(0.5 + (fine - 0.5) * 0.4 * m + (noise(N, N, 9, 7) - 0.5) * 0.7, 0, 1), 1.5); gy, gx = np.gradient(H); nn = np.stack([-gx * 14, gy * 14, np.ones_like(gx)], -1); nn /= np.linalg.norm(nn, axis=-1, keepdims=True); mas = np.stack([(1 - m) * (1 - bl) * 0.95, 0.75 + 0.25 * fine, 0 * m, (0.50 + 0.2 * scr) * (1 - m) + 0.18 * m + 0.4 * bl * (1 - m)], -1)
save('BrutePlate', sys.argv[3], col.astype(np.float32), (nn * 0.5 + 0.5).astype(np.float32), mas.astype(np.float32))
