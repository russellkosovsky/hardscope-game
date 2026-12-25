"""Blender side of the White House wardrobe: cloth and things sewn onto a body before it is fitted to the skeleton. Everything works on corner soups (meshwork.Soup) in the space of the source body (metres, y up, z forward), so the skin of the new pieces follows the same bones.
An `edit` in the body list is a chain of these: edit=chain(skirt(...), bow(...)). Each step gets a Work and changes it."""
import numpy as np
from rig import *
import meshwork as mw
from mathutils.bvhtree import BVHTree
from mathutils import Vector
smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))

class Work:
    def __init__(self, s, mats, j): self.s, self.mats, self.j = s, np.asarray(mats, dtype=object), j
    def add(self, s, mat): self.s = mw.Soup.join([self.s, s]); self.mats = np.concatenate([self.mats, np.full(len(s), mat, object)])
    def keep(self, k): self.s = self.s.take(k); self.mats = self.mats[k]
    def at(self, b): return self.j[I[b]]
def chain(*steps):
    def go(s, mats, j):
        w = Work(s, mats, j)
        for f in steps: f(w)
        return w.s, w.mats.astype(str), w.j
    return go
ARMS = [i for i, b in enumerate(BONES) if any(k in b for k in ('UpperArm', 'Forearm', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Pinky'))]
LEGS = [i for i, b in enumerate(BONES) if any(k in b for k in ('Thigh', 'Calf', 'Foot', 'Toe'))]
HEAD = [I['Head'], I['Jaw']]
def share(s, bones): return s.w[..., bones].sum(-1).mean(1)

def cut(mat, *boxes):
    """Leaves out what lies in these boxes of a material's picture (0..1, from the top left): a tie, a badge."""
    def go(w):
        k = np.ones(len(w.s), bool)
        for a, b, c, d in boxes: u, v = w.s.uv[..., 0], 1 - w.s.uv[..., 1]; k &= ~((w.mats == mat) & ((u > a) & (u < c) & (v > b) & (v < d)).all(1))
        w.keep(k)
    return go
def cut_where(f):
    """Leaves out triangles for which f(positions, weights, joints) is true."""
    def go(w): w.keep(~f(w.s.p, w.s.w, w.j))
    return go

def sheet(P, W, cell=(0, 0, 1, 1), closed=False, both=True, flip=False, lift=0.0):
    """A cloth out of a grid of points [rows, columns, 3] with weights [rows, columns, NB]. cell: which part of the material's picture it shows. both: a back side too, pushed away by lift."""
    R, C = P.shape[:2]; Q = np.concatenate([P, P[:, :1]], 1) if closed else P; X = np.concatenate([W, W[:, :1]], 1) if closed else W; C2 = Q.shape[1]
    du = np.gradient(P, axis=1) if not closed else (np.roll(P, -1, 1) - np.roll(P, 1, 1)) / 2; dv = np.gradient(P, axis=0); N = norm(np.cross(dv, du)); N = -N if flip else N; N = np.concatenate([N, N[:, :1]], 1) if closed else N
    a, b, c, d = cell; uu, vv = np.meshgrid(np.linspace(a, c, C2), 1 - np.linspace(b, d, R)); UV = np.stack([uu, vv], -1); r, q = np.mgrid[0:R - 1, 0:C2 - 1]; r, q = r.ravel(), q.ravel(); T = np.concatenate([np.stack([(r, q), (r + 1, q), (r, q + 1)], 0), np.stack([(r, q + 1), (r + 1, q), (r + 1, q + 1)], 0)], 2).transpose(2, 0, 1)
    def side(sg):
        i, k = T[..., 0], T[..., 1]; p, n = (Q - N * lift * (sg < 0))[i, k], N[i, k] * sg; s = mw.Soup(p.copy(), n.copy(), UV[i, k].copy(), X[i, k].copy()); fn = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); bad = np.sum(fn * n.mean(1), 1) < 0
        for v in ('p', 'n', 'uv', 'w'): g = getattr(s, v); g[bad] = g[bad][:, ::-1]
        ok = np.linalg.norm(fn, axis=1) > 1e-10; return s.take(ok)
    return mw.Soup.join([side(1), side(-1)]) if both else side(1)

def one(*parts):
    """Weights: ('Head', .7), ('Neck', .3)."""
    w = np.zeros(NB)
    for b, v in parts: w[I[b]] = v
    return w / w.sum()

def skirt(mat, top, hem, flare=0.10, folds=9, depth=0.018, cols=56, rows=22, margin=0.012, back=0.0, gap=0.05, cell=(0, 0, 1, 1), strip=True, tuck=0.88):
    """A skirt from the waist to the hem, heights in shares of the height of the hip joints. It hangs on the widest places, falls straight from there and opens by flare; its folds grow toward the hem. Skin it hides is left out, so nothing can poke through."""
    def go(w):
        s, j = w.s, w.j; hip = j[I['Hips'], 1]; y0, y1 = top * hip, hem * hip; body = share(s, ARMS) < 0.3; pts = s.p[body].reshape(-1, 3); th = np.arange(cols) / cols * 2 * np.pi; D = np.stack([np.sin(th), np.cos(th)], 1); P = np.zeros((rows, cols, 3)); r = np.zeros(cols); c = np.array([0, np.median(pts[np.abs(pts[:, 1] - y0) < 0.03][:, 2])])
        for k in range(rows):
            t = k / (rows - 1); y = y0 + (y1 - y0) * t; band = pts[np.abs(pts[:, 1] - y) < 0.025][:, [0, 2]] - c; h = (band @ D.T).max(0) + margin if len(band) and y > j[I['L_Calf'], 1] else r; h = np.minimum(h, 0.30); r = np.maximum(h, r + (flare / rows) * smooth(t, 0.0, 0.5)) if k else h
            # round off: hems are circles, not the outline of two legs
            q = (r * (1 - 0.55 * t) + r.mean() * 0.55 * t) * (tuck + (1 - tuck) * smooth(t, 0, 0.16)); f = depth * smooth(t, 0.10, 1.0) * (np.cos(folds * th + 0.7 * np.sin(3 * th)) + 0.4 * np.cos((folds * 2 + 1) * th + 1.3)); b = back * t * np.clip(-np.cos(th), 0, 1) ** 2; q = q + f + b; P[k] = np.stack([c[0] + D[:, 0] * q, np.full(cols, y) - 0.012 * t * np.cos(folds * th), c[1] + D[:, 1] * q], 1)
        y = P[..., 1]; t = (y0 - y) / (y0 - y1); right = smooth(P[..., 0], -0.13, 0.13); knee = j[I['L_Calf'], 1]; hipw = 1 - 0.80 * smooth((j[I['L_Thigh'], 1] + 0.03 - y), 0, 0.24); low = 0.55 * smooth(knee + 0.10 - y, 0, 0.35); W = np.zeros(P.shape[:2] + (NB,)); W[..., I['Hips']] = hipw
        for sd, v in (('L', 1 - right), ('R', right)): W[..., I[f'{sd}_Thigh']] = (1 - hipw) * v * (1 - low); W[..., I[f'{sd}_Calf']] = (1 - hipw) * v * low
        up = smooth(y, hip + 0.02, hip + 0.14)[..., None]; W = W * (1 - up) + one(('Spine', 1.0)) * up; up = smooth(y, hip + 0.10, hip + 0.30)[..., None]; W = W * (1 - up) + one(('Spine1', 1.0)) * up
        if strip: w.keep(~((s.p[..., 1].min(1) > y1 + gap) & (s.p[..., 1].max(1) < y0 - 0.03) & body))
        w.add(sheet(P, W, cell, closed=True, both=True, flip=False, lift=0.004), mat); w.hem = y1
    return go

class Torso:
    """Finds the skin around the trunk: rays from outside toward the axis, arms do not count."""
    def __init__(self, w, parts=None):
        s = w.s; k = share(s, ARMS) < 0.35 if parts is None else parts(s); self.s = s.take(k); n = len(self.s); self.tree = BVHTree.FromPolygons([tuple(x) for x in self.s.p.reshape(-1, 3)], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(n)])
    def hit(self, o, d, far=1.5):
        loc, nn, k, _ = self.tree.ray_cast(Vector(o), Vector(d), far)
        if loc is None: return None
        a, b, c = self.s.p[k]; x = np.array(loc); v0, v1, v2 = b - a, c - a, x - a; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; den = d00 * d11 - d01 * d01 or 1e-12; g, h = (d11 * d20 - d01 * d21) / den, (d00 * d21 - d01 * d20) / den; bc = np.clip([1 - g - h, g, h], 0, 1); bc /= bc.sum(); return x, bc @ self.s.w[k]
    def grid(self, ang, ys, off, cz=0.0, cx=0.0):
        """Points at off (number or grid) above the skin for angles (degrees, 0 = front, 90 = right) and heights."""
        R, C = len(ys), len(ang); P, W = np.zeros((R, C, 3)), np.zeros((R, C, NB)); got = np.zeros((R, C), bool); off = np.broadcast_to(off, (R, C)); A = np.radians(ang)
        for r, y in enumerate(ys):
            for c, a in enumerate(A):
                d = np.array([np.sin(a), 0, np.cos(a)]); h = self.hit(np.array([cx, y, cz]) + d * 0.7, -d)
                if h: P[r, c], W[r, c], got[r, c] = h[0] + d * off[r, c], h[1], True
        for r in range(R):                  # where a ray went past, the neighbours help
            if got[r].any():
                for c in np.where(~got[r])[0]: k = np.where(got[r])[0]; q = k[np.abs(k - c).argmin()]; P[r, c], W[r, c] = P[r, q], W[r, q]
        return P, W

def blur_grid(P, n=2):
    for _ in range(n): Q = P.copy(); Q[1:-1] = (P[:-2] + 2 * P[1:-1] + P[2:]) / 4; P = Q.copy(); P[:, 1:-1] = (Q[:, :-2] + 2 * Q[:, 1:-1] + Q[:, 2:]) / 4
    return P

def wrap(mat, a0, a1, y0, y1, off=0.012, cols=24, rows=18, cell=(0, 0, 1, 1), blurs=2, shape=None, fall=None, stiff=None):
    """A piece of cloth laid on the trunk between two angles and two heights (shares of the hip height). shape(u, v): how far the edge is pulled in at each side. fall: below this height it hangs straight down instead of following the body."""
    def go(w):
        hip = w.j[I['Hips'], 1]; T = Torso(w); ang = np.linspace(a0, a1, cols); ys = np.linspace(y0, y1, rows) * hip; P, W = T.grid(ang, ys, off)
        if fall is not None:
            f = fall * hip; k = int(np.argmin(np.abs(ys - f)))
            for r in range(k + 1, rows): out = np.linalg.norm(P[k][:, [0, 2]], axis=1); q = np.linalg.norm(P[r][:, [0, 2]], axis=1); m = np.maximum(q, out * (1 + 0.05 * (r - k) / rows))[:, None]; P[r][:, [0, 2]] *= m / np.maximum(q, 1e-6)[:, None]
        P = blur_grid(P, blurs); W = blur_grid(W, 3)
        if stiff: W[:] = one(*stiff)
        if shape:
            u = np.linspace(-1, 1, cols); mid = P[:, cols // 2:cols // 2 + 1]
            for r in range(rows): k = shape(r / (rows - 1)); src = np.linspace(0, cols - 1, cols); want = (u * k + 1) / 2 * (cols - 1); P[r] = np.stack([np.interp(want, src, P[r][:, q]) for q in range(3)], 1); W[r] = np.stack([np.interp(want, src, W[r][:, q]) for q in range(NB)], 1)
        w.add(sheet(P, W, cell, both=True, lift=0.004), mat)
    return go

def tails(mat, y0, y1, half=0.105, slit=0.012, out=0.016, cell=(0, 0, 1, 1), taper=0.55, flare=0.05):
    """The two tails of a coat: from the waist behind to the back of the knees, moved by the hips and a little by the thighs."""
    def go(w):
        hip = w.j[I['Hips'], 1]; T = Torso(w); rows, cols = 16, 7
        for sg in (-1, 1):
            ys = np.linspace(y0, y1, rows) * hip; P = np.zeros((rows, cols, 3)); W = np.zeros((rows, cols, NB)); zmin = 0
            for r, y in enumerate(ys):
                t = r / (rows - 1); wide = half * (1 - (1 - taper) * smooth(t, 0.15, 1.0)); xs = sg * (slit * smooth(t, 0.05, 0.4) + np.linspace(0, wide, cols))
                hits = [T.hit([x * (1 if y > hip * 0.93 else 1), y, -0.7], [0, 0, 1]) for x in xs]; z = np.array([h[0][2] if h else 0.0 for h in hits]); z = np.minimum(z - out, zmin - 0.0008 if r else 0); zmin = np.minimum(zmin, z) if r else z; P[r] = np.stack([xs, np.full(cols, y), z - flare * t * t], 1)
                k = 0.45 * smooth(t, 0.2, 0.9); up = smooth(y, hip + 0.02, hip + 0.16); W[r] = (one(('Hips', 1)) * (1 - up) + one(('Spine', 1)) * up) * (1 - k) + one(('R_Thigh' if sg > 0 else 'L_Thigh', 1)) * k
            w.add(sheet(blur_grid(P, 1), W, cell, both=True, lift=0.005), mat)
    return go

def lathe(c, axis, prof, n=16, w=None, squash=(1, 1), cell=(0, 0, 1, 1), up=(0, 1, 0.01)):
    """A turned shape: prof = [(distance along the axis, radius)], squash across the two other directions."""
    a = norm(axis); x = norm(np.cross(up, a)) if abs(np.dot(norm(up), a)) < 0.98 else norm(np.cross([1, 0, 0.01], a)); y = np.cross(a, x); t = np.arange(n) / n * 2 * np.pi; P = np.array([c + a * h + r * (np.cos(t)[:, None] * x * squash[0] + np.sin(t)[:, None] * y * squash[1]) for h, r in prof]); s = sheet(P, np.broadcast_to(w if w is not None else one(('Head', 1)), P.shape[:2] + (NB,)).copy(), cell, closed=True, both=False)
    mid = P.mean((0, 1)); f = np.sum(s.n.mean(1) * (s.p.mean(1) - mid), 1).mean()
    if f < 0: s.n = -s.n[:, ::-1]; s.p = s.p[:, ::-1]; s.uv = s.uv[:, ::-1]; s.w = s.w[:, ::-1]
    return s
def ball(c, r, w, cell=(0, 0, 1, 1), n=12, m=8):
    r = np.broadcast_to(r, 3); a = np.linspace(0, np.pi, m); s = lathe(np.zeros(3), [0, 1, 0], [(-np.cos(q), max(np.sin(q), 1e-3)) for q in a], n, w, cell=cell); s.p = s.p * r + c; s.n = norm(s.n / r); return s

def bow(mat, cell=(0, 0, 1, 1), y=None, size=1.0, z=0.0):
    """A bow tie under the chin."""
    def go(w):
        T = Torso(w); nk, h = w.at('Neck'), w.at('Head'); yy = (nk[1] * 0.80 + h[1] * 0.20) if y is None else nk[1] + y; hit = T.hit([0, yy, 0.6], [0, 0, -1]); c = hit[0] + [0, 0, 0.008 + z]; W = one(('Neck', 0.5), ('Spine2', 0.5)); w.add(ball(c + [0, 0, 0.004], np.array([0.010, 0.012, 0.009]) * size, W, cell, 8, 6), mat)
        for sg in (-1, 1): w.add(lathe(c, [sg, -0.06, -0.10], [(0.004, 0.006), (0.016, 0.013), (0.034, 0.020), (0.048, 0.022), (0.052, 0.018), (0.050, 0.004)] if size == 1 else [(d * size, r * size) for d, r in ((0.004, 0.006), (0.016, 0.013), (0.034, 0.020), (0.048, 0.022), (0.052, 0.018), (0.050, 0.004))], 10, W, (1.0, 0.36), cell, up=(0, 0, 1)), mat)
    return go

def thick(k, joints=True):
    """Makes parts stouter or thinner across the bone: {'Spine1': 1.2, 'Thigh': 0.85}; a name without a side counts for both. Shoulders and hips move out with the trunk."""
    f = {b: k.get(b, k.get(b[2:], 1.0) if b[:2] in ('L_', 'R_') else 1.0) for b in BONES}
    def go(w):
        p, j = w.s.p, w.j; nj = j.copy(); wide = k.get('shoulders', 0.0)
        for sg, sd in ((-1, 'L_'), (1, 'R_')):
            for i, b in enumerate(BONES):
                if b.startswith(sd) and i in subtree(sd + 'UpperArm'): nj[i, 0] += sg * wide
        out = np.zeros_like(p)
        for i, b in enumerate(BONES):
            q = w.s.w[..., i:i + 1]
            if q.max() <= 0: continue
            kid = next((c for c in range(NB) if PARENTS[c] == i and 'Clavicle' not in BONES[c]), None); ax = norm(j[kid] - j[i]) if kid is not None and b not in ('Hips',) else np.array([0, 1.0, 0]); ax = np.array([0, 1.0, 0]) if b in ('Spine', 'Spine1', 'Spine2', 'Hips', 'Neck', 'Head') else ax; v = p - j[i]; al = (v @ ax)[..., None] * ax; g = f[b]; g = np.array([g[0], 1, g[1]]) if isinstance(g, tuple) else g; out += q * (nj[i] + al + (v - al) * g)
        w.s.p = out; w.j[:] = nj if joints else j
    return go
subtree = mw.subtree

def raise_(f):
    """Any other change of shape: f(positions, joints, weights) gives the new positions."""
    def go(w): w.s.p = f(w.s.p, w.j, w.s.w)
    return go
def put(mat, make):
    """make(work) gives soups to add."""
    def go(w):
        for s in make(w): w.add(s, mat)
    return go

def hair(mat, n=34, length=0.42, r=(0.088, 0.100), seed=3, cell=(0, 0, 1, 1), top=0.125, front=48, wide=0.030):
    """Long strands around the head: narrow bent strips from the crown over the temples and down to the chest and the back, the face stays free."""
    def go(w):
        g = np.random.default_rng(seed); h = w.at('Head'); T = Torso(w, lambda s: share(s, HEAD) > 0.5); B = Torso(w); rows = 14
        for layer in range(2):
            for k in range(n):
                a = np.radians(front + (360 - 2 * front) * (k + g.uniform(-0.3, 0.3) + 0.5 * layer) / n); d = np.array([np.sin(a), 0, np.cos(a)]); L = length * g.uniform(0.7, 1.05); P = np.zeros((rows, 3, 3)); W = np.zeros((rows, 3, NB)); side = np.array([d[2], 0, -d[0]]); mid = h + [0, 0.085, 0.012]; roots = 5; far = 0; y0 = 0; e0 = np.radians(g.uniform(66, 84))
                for i in range(rows):
                    if i < roots:       # over the skull from the parting down to the temple
                        el = e0 + (np.radians(8) - e0) * i / (roots - 1); r_ = d * np.cos(el) + np.array([0, np.sin(el), 0]); hit = T.hit(mid + r_ * 0.5, -r_); m = (hit[0] if hit else mid + r_ * 0.10) + r_ * (0.005 + 0.004 * layer); y0 = m[1]; far = np.linalg.norm((m - mid)[[0, 2]]); y = m[1]; t = 0.0
                    else:
                        t = (i - roots + 1) / (rows - roots); y = y0 - t * L; o = np.array([mid[0], y, mid[2]]); hit = (T if y > h[1] - 0.02 else B).hit(o + d * 0.6, -d); q = np.linalg.norm((hit[0] - o)[[0, 2]]) + 0.008 + 0.005 * layer if hit else far; q = max(q, far * 0.985) if y > h[1] - 0.10 else min(max(q, 0.05), 0.17); far = q; m = o + d * q + side * (0.010 * np.sin(t * 7 + k * 2.1) * t)
                    wd = wide * (0.55 + 0.45 * min(1, i / 3)) * (1 - 0.6 * t ** 1.5) * 0.5
                    for c in range(3): P[i, c] = m + side * wd * (c - 1) + d * (0.004 if c == 1 else 0)
                    v = smooth(h[1] + 0.01 - y, 0, 0.16); W[i] = one(('Head', 1)) * (1 - v) + one(('Neck', 0.35), ('Spine2', 0.65)) * v
                a0 = cell[0] + (cell[2] - cell[0]) * (g.integers(0, 6) / 6); w.add(sheet(P, W, (a0, cell[1], a0 + (cell[2] - cell[0]) / 6, cell[3]), both=True, lift=0.001), mat)
    return go

def head_ring(w, y, n=48, off=0.004, but=()):
    """The outline of the head at a height above its joint: centre and radii for x and z."""
    k = (share(w.s, HEAD) > 0.5) & ~np.isin(w.mats.astype(str), but); p = w.s.p[k].reshape(-1, 3) - w.at('Head'); b = p[np.abs(p[:, 1] - y) < 0.012]; lo, hi = b.min(0), b.max(0); return np.array([(lo[0] + hi[0]) / 2, y, (lo[2] + hi[2]) / 2]) + w.at('Head'), (hi[0] - lo[0]) / 2 + off, (hi[2] - lo[2]) / 2 + off
def straw_hat(mat, y=0.105, brim=0.155, high=0.10, cell=(0, 0, 1, 1)):
    """A wide straw hat, bent by weather, pulled down over the forehead. Hair above its edge goes."""
    def go(w):
        c, rx, rz = head_ring(w, y); W = one(('Head', 1)); hy = c[1]; k = (share(w.s, HEAD) > 0.5) & (w.s.p[..., 1].min(1) > hy + 0.012); w.keep(~k); n = 40; t = np.arange(n) / n * 2 * np.pi; g = lambda q: 0.018 * np.sin(2 * t + 0.6) * q + 0.010 * np.sin(5 * t + 2) * q
        rows = [(1.0, -0.002, 0), (1.0, 0.004, 0), (0.99, 0.03, 0), (0.96, high * 0.6, 0), (0.88, high * 0.9, 0), (0.70, high * 1.04, 0), (0.40, high, 0), (0.05, high * 0.98, 0)]; P = np.array([np.stack([c[0] + np.sin(t) * rx * a, np.full(n, hy + b), c[2] + np.cos(t) * rz * a], 1) for a, b, _ in rows[1:]]); w.add(sheet(P[::-1], np.broadcast_to(W, P.shape[:2] + (NB,)).copy(), (cell[0], cell[1], cell[2], cell[1] + (cell[3] - cell[1]) * 0.45), closed=True, both=True, lift=0.004), mat)
        P = np.array([np.stack([c[0] + np.sin(t) * (rx + brim * q), hy + 0.004 - 0.050 * q ** 1.4 + g(q) - 0.02 * q * np.cos(t), c[2] + np.cos(t) * (rz + brim * q)], 1) for q in np.linspace(0, 1, 7)]); w.add(sheet(P, np.broadcast_to(W, P.shape[:2] + (NB,)).copy(), (cell[0], cell[1] + (cell[3] - cell[1]) * 0.45, cell[2], cell[3]), closed=True, both=True, lift=0.006), mat)
    return go
def bicorne(mat, trim, y=0.105, wide=0.245, high=0.185, tilt=8, cell=(0, 0, 1, 1), tcell=(0, 0, 1, 1)):
    """A cocked hat worn crosswise: two flaps, front and back, standing against each other, with braid along the edge."""
    def go(w):
        c, rx, rz = head_ring(w, y); W = one(('Head', 1)); k = (share(w.s, HEAD) > 0.5) & (w.s.p[..., 1].min(1) > c[1] + 0.012); w.keep(~k); u = np.linspace(-1, 1, 29); A = []
        base = -0.045 * np.abs(u) ** 2.2; top = high * (1 - 0.80 * np.abs(u) ** 1.9) + 0.012 * np.cos(u * 9)
        for sg in (1, -1):
            rows = 9; P = np.zeros((rows, len(u), 3))
            for r in range(rows): q = r / (rows - 1); depth = rz * np.sqrt(np.clip(1 - (u * wide / (rx * 1.6)) ** 2, 0, 1)) * (1 - 0.72 * q) + 0.003 + 0.030 * q * (1 - np.abs(u)); P[r] = np.stack([c[0] + u * wide, c[1] + base + (top - base) * q, c[2] + sg * depth], 1)
            A.append((sheet(P, np.broadcast_to(W, P.shape[:2] + (NB,)).copy(), cell, both=True, lift=0.004), mat)); E = np.stack([P[-1] + [0, 0.006, sg * 0.002], P[-1] + [0, 0.004, sg * 0.007], P[-2] * 0.35 + P[-1] * 0.65 + [0, 0, sg * 0.006]]); A.append((sheet(E, np.broadcast_to(W, E.shape[:2] + (NB,)).copy(), tcell, both=True, lift=0.002), trim))
        lid = np.stack([np.stack([c[0] + u * wide, c[1] + base + 0.02 + 0.09 * (1 - u * u), np.full(len(u), c[2] + z)], 1) for z in np.linspace(-0.7 * rz, 0.7 * rz, 4)]); A.append((sheet(lid, np.broadcast_to(W, lid.shape[:2] + (NB,)).copy(), cell, both=True, lift=0.003), mat)); A.append((lathe(c + [0.075, high * 0.55, rz * 0.62 + 0.012], [0.1, 0.25, 1], [(0, 0.026), (0.004, 0.026), (0.008, 0.017), (0.012, 0.010), (0.013, 0.001)], 14, W, cell=tcell), trim))
        a = np.radians(tilt); ca, sa = np.cos(a), np.sin(a)
        for s, m in A: q = s.p - c; s.p = c + np.stack([q[..., 0] * ca - q[..., 1] * sa, q[..., 0] * sa + q[..., 1] * ca, q[..., 2]], -1); w.add(s, m)
    return go
def hood(mat, visor=None, size=(0.132, 0.165, 0.140), at=(0, 0.075, 0.018), hole=(44, 34), cell=(0, 0, 1, 1), vcell=(0, 0, 1, 1), bulge=0.0, neck=0.10):
    """The hood of a protective suit with a window. visor: the material of the pane, None leaves the face open."""
    def go(w):
        c = w.at('Head') + at; r = np.array(size); n, m = 44, 26; az = np.linspace(-180, 180, n + 1); el = np.linspace(-62, 90, m); A, E = np.meshgrid(np.radians(az), np.radians(el)); f = lambda t: c + np.stack([np.sin(A) * np.cos(E) * (r[0] + t), np.sin(E) * (r[1] + t), np.cos(A) * np.cos(E) * (r[2] + t)], -1); P = f(0.0); fold = 0.004 * np.sin(A * 9 + E * 4) * np.cos(E); P[..., 0] += np.sin(A) * fold; P[..., 2] += np.cos(A) * fold
        d = np.sqrt((np.degrees(A) / hole[0]) ** 2 + ((np.degrees(E) + 4) / hole[1]) ** 2); v = smooth(-(P[..., 1] - (w.at('Head')[1] - 0.02)), 0, 0.09); W = one(('Head', 1)) * (1 - v[..., None]) + one(('Neck', 0.4), ('Spine2', 0.6)) * v[..., None]; s = sheet(P, W, cell, both=True, lift=0.004); q = s.p - c; dd = np.sqrt((np.degrees(np.arctan2(q[..., 0], q[..., 2])) / hole[0]) ** 2 + ((np.degrees(np.arcsin(np.clip(q[..., 1] / r[1], -1, 1))) + 4) / hole[1]) ** 2); w.add(s.take(dd.mean(1) > 1.0), mat)
        t = np.linspace(0, 2 * np.pi, 41)[:-1]; ring = lambda k, o: c + np.stack([(np.sin(np.radians(np.cos(t) * hole[0] * k))) * np.cos(np.radians(np.sin(t) * hole[1] * k - 4)) * (r[0] + o), np.sin(np.radians(np.sin(t) * hole[1] * k - 4)) * (r[1] + o), np.cos(np.radians(np.cos(t) * hole[0] * k)) * np.cos(np.radians(np.sin(t) * hole[1] * k - 4)) * (r[2] + o)], -1)
        R = np.stack([ring(1.10, 0.0), ring(1.08, 0.011), ring(0.98, 0.012), ring(0.96, -0.002)]); w.add(sheet(R, np.broadcast_to(one(('Head', 1)), R.shape[:2] + (NB,)).copy(), (cell[0], cell[1], cell[2], cell[1] + 0.06), closed=True, both=True, lift=0.002), mat)
        if visor: R = np.stack([ring(k, 0.004 + bulge * (1 - k * k)) for k in (0.99, 0.8, 0.6, 0.4, 0.2, 0.001)]); s = sheet(R, np.broadcast_to(one(('Head', 1)), R.shape[:2] + (NB,)).copy(), closed=True, both=False); q = (s.p - c) / r; s.uv = np.stack([vcell[0] + (q[..., 0] * 0.55 + 0.5) * (vcell[2] - vcell[0]), 1 - (vcell[1] + (0.5 - q[..., 1] * 0.62) * (vcell[3] - vcell[1]))], -1); s.n = np.where(np.sum(s.n * (s.p - c), -1, keepdims=True) < 0, -s.n, s.n); fn = np.cross(s.p[:, 1] - s.p[:, 0], s.p[:, 2] - s.p[:, 0]); b = np.sum(fn * s.n.mean(1), 1) < 0; [setattr(s, a, np.where(b.reshape(-1, *[1] * (getattr(s, a).ndim - 1)), getattr(s, a)[:, ::-1], getattr(s, a))) for a in ('p', 'n', 'uv', 'w')]; w.add(s, visor)
    return go
def epaulettes(mat, cell=(0, 0, 1, 1), size=1.0):
    """Shoulder boards with a fringe."""
    def go(w):
        for sg, sd in ((-1, 'L'), (1, 'R')):
            j = w.at(f'{sd}_UpperArm'); T = Torso(w, lambda s: np.ones(len(s), bool)); W = one((f'{sd}_Clavicle', 0.6), (f'{sd}_UpperArm', 0.4)); h = T.hit([j[0] - sg * 0.005, j[1] + 0.4, j[2]], [0, -1, 0]); top = h[0] + [0, 0.006, 0]; w.add(ball(top, np.array([0.058, 0.014, 0.050]) * size, W, cell, 16, 6), mat); c = top + [sg * 0.030, 0.0, 0]; n = 26
            for k in range(n): a = np.radians(-115 + 230 * k / (n - 1)); d = np.array([sg * np.cos(a), 0, np.sin(a)]); q = c + d * [0.045, 0, 0.052] * size; w.add(lathe(q, [d[0] * 0.25, -1, d[2] * 0.25], [(0, 0.0055), (0.045 * size, 0.0048), (0.052 * size, 0.001)], 5, W, cell=cell), mat)
    return go
def buttons(mat, xs, y0, y1, n, r=0.009, cell=(0, 0, 1, 1), off=0.012):
    def go(w):
        T = Torso(w); hip = w.j[I['Hips'], 1]
        for y in np.linspace(y0, y1, n) * hip:
            for x in xs: h = T.hit([x, y, 0.6], [0, 0, -1]); w.add(ball(h[0] + [0, 0, off * 0.2], np.array([r, r, r * 0.6]), h[1], cell, 8, 5), mat)
    return go
def ear_piece(mat, cell=(0, 0, 1, 1)):
    """A small plug in the right ear and its curled wire down into the collar."""
    def go(w):
        T = Torso(w, lambda s: share(s, HEAD) > 0.5); h = w.at('Head'); c = T.hit([0.5, h[1] + 0.062, h[2] + 0.0], [-1, 0, 0])[0]; W = one(('Head', 1)); w.add(ball(c + [0.002, 0, 0.004], [0.008, 0.010, 0.010], W, cell, 8, 6), mat); n = 60; t = np.linspace(0, 1, n); mid = c + np.stack([0.004 - 0.030 * t, -0.13 * t, -0.012 - 0.030 * t], 1); a = t * 2 * np.pi * 9; P = mid + np.stack([0.005 * np.cos(a), 0 * a, 0.005 * np.sin(a)], 1); v = smooth(t, 0.4, 1)[:, None]; X = W * (1 - v) + one(('Neck', 0.6), ('Spine2', 0.4)) * v; d = norm(np.gradient(P, axis=0)); s_ = norm(np.cross(d, [0, 1, 0.1])); u_ = np.cross(d, s_); G = np.stack([P + 0.0017 * (np.cos(q) * s_ + np.sin(q) * u_) for q in np.arange(4) * np.pi / 2], 1); w.add(sheet(G, np.repeat(X[:, None], 4, 1), cell, closed=True, both=False), mat)
    return go
def long_jaw(wide=1.16, down=0.022):
    """The lower jaw is too wide and hangs too low."""
    def go(w): k = w.s.w[..., I['Jaw']][..., None]; h = w.at('Head'); p = w.s.p; low = smooth(h[1] + 0.05 - p[..., 1], 0, 0.06)[..., None] * (w.s.w[..., HEAD].sum(-1)[..., None]); g = np.maximum(k, low * 0.8); q = p.copy(); q[..., 0] = h[0] + (p[..., 0] - h[0]) * (1 + (wide - 1) * g[..., 0]); q[..., 1] -= down * g[..., 0]; w.s.p = q
    return go
