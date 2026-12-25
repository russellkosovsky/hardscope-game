"""Mesh operations on triangle soups that keep every attribute: cutting limbs, stumps, welding, tangents, re-posing."""
import numpy as np
from rig import *

class Soup:
    """Corner arrays [T, 3, ...]: position, normal, uv, bone weights; plus one part id per triangle."""
    def __init__(self, p, n, uv, w, part=None): self.p, self.n, self.uv, self.w = p, n, uv, w; self.part = np.zeros(len(p), int) if part is None else part
    def take(self, i): return Soup(self.p[i], self.n[i], self.uv[i], self.w[i], self.part[i])
    @staticmethod
    def join(l): return Soup(*[np.concatenate([getattr(s, a) for s in l]) for a in ('p', 'n', 'uv', 'w', 'part')])
    def __len__(self): return len(self.p)

def repose(p, n, w, j_old, turns, j_new):
    """Linear blend skinning from one rest pose to another: turns [NB,4] are model-space rotations of each bone."""
    out = np.zeros_like(p); nn = np.zeros_like(n)
    for b in range(NB):
        k = w[..., b:b+1]
        if k.max() <= 0: continue
        out += k * (j_new[b] + qrot(turns[b], p - j_old[b])); nn += k * qrot(turns[b], n)
    return out, norm(nn)

# ---------------------------------------------------------------- limbs
PARTS = {1: 'Head', 2: 'L_Arm', 3: 'R_Arm', 4: 'L_Leg', 5: 'R_Leg'}
CUT = {1: ('Neck', 'Head', 0.30), 2: ('L_UpperArm', 'L_Forearm', 0.45), 3: ('R_UpperArm', 'R_Forearm', 0.45), 4: ('L_Thigh', 'L_Calf', 0.60), 5: ('R_Thigh', 'R_Calf', 0.60)}
def subtree(b):
    r = [I[b]]
    for i in range(NB):
        if PARENTS[i] in r: r.append(i)
    return r
def plane(part, j):
    a, b, t = CUT[part]; o = j[I[a]] + (j[I[b]] - j[I[a]]) * t; return o, norm(j[I[b]] - j[I[a]])

def clip(s, o, n):
    """Splits triangles by the plane. Returns (behind, in front, cut segments [K, 2] as corner soups)."""
    d = (s.p - o) @ n; d = np.where(np.abs(d) < 1e-6, 1e-6, d); f = d > 0; c = f.sum(1); keep, out = [s.take(c == 0)], [s.take(c == 3)]; seg = []
    for k in (1, 2):
        i = np.where(c == k)[0]
        if len(i) == 0: continue
        odd = np.argmax(f[i] if k == 1 else ~f[i], 1); r = (odd[:, None] + np.arange(3)) % 3; m = np.arange(len(i))[:, None]
        A = {a: getattr(s, a)[i][m, r] for a in ('p', 'n', 'uv', 'w')}; dd = d[i][m, r]; t1 = (dd[:, 0] / (dd[:, 0] - dd[:, 1])); t2 = (dd[:, 0] / (dd[:, 0] - dd[:, 2]))
        lerp = lambda a, x, t: a[:, 0] + (a[:, x] - a[:, 0]) * t.reshape(-1, *[1] * (a.ndim - 2)); X = {a: lerp(v, 1, t1) for a, v in A.items()}; Y = {a: lerp(v, 2, t2) for a, v in A.items()}
        tri = lambda a, b, c_: Soup(*[np.stack([a[q], b[q], c_[q]], 1) for q in ('p', 'n', 'uv', 'w')], s.part[i]); V = [{a: v[:, q] for a, v in A.items()} for q in range(3)]
        tip = tri(V[0], X, Y); quad = Soup.join([tri(X, V[1], V[2]), tri(X, V[2], Y)]); (out if k == 1 else keep).append(tip); (keep if k == 1 else out).append(quad); seg.append((np.stack([X['p'], Y['p']], 1), np.stack([X['w'], Y['w']], 1)))
    P = np.concatenate([x[0] for x in seg]) if seg else np.zeros((0, 2, 3)); Wt = np.concatenate([x[1] for x in seg]) if seg else np.zeros((0, 2, NB)); return Soup.join(keep), Soup.join(out), P, Wt

def hull2(p):
    p = p[np.lexsort((p[:, 1], p[:, 0]))]; cr = lambda o, a, b: (a[0]-o[0])*(b[1]-o[1]) - (a[1]-o[1])*(b[0]-o[0]); r = []
    for seq in (p, p[::-1]):
        h = []
        for q in seq:
            while len(h) > 1 and cr(h[-2], h[-1], q) <= 0: h.pop()
            h.append(q)
        r += h[:-1]
    return np.array(r)

def stump(points, weights, o, n, tile, seed, bone_r=0.013, n_ring=20, sign=1.0):
    """A torn, meaty cap over a cut limb with a broken bone sticking out. tile = (u, v, size) of the flesh picture in the atlas. sign -1 builds the matching end on the severed piece."""
    rng = np.random.default_rng(seed); ax = norm(np.cross(n, [0.3, 0.2, 1.0])); ay = np.cross(n, ax); c = points.mean(0); q = np.stack([(points - c) @ ax, (points - c) @ ay], 1); h = hull2(q); h = np.concatenate([h, h[:1]]); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(h, axis=0), axis=1))]); t = np.linspace(0, L[-1], n_ring, endpoint=False)
    ring = np.stack([np.interp(t, L, h[:, 0]), np.interp(t, L, h[:, 1])], 1); cc = ring.mean(0); ring -= cc; c = c + ax * cc[0] + ay * cc[1]; rad = np.linalg.norm(ring, axis=1).mean(); wmean = weights.mean(0); d = n * sign
    rows = [(1.00, -0.012, 0.0), (0.97, 0.004, 0.006), (0.80, 0.016, 0.009), (0.52, 0.004, 0.010), (0.30, 0.010, 0.006)]; P, UV = [], []; ang = np.arange(n_ring) / n_ring * 2 * np.pi
    for k, (s_, up, j) in enumerate(rows):
        jag = rng.uniform(-1, 1, n_ring) * j; r = ring * s_ * (1 + (rng.uniform(-1, 1, (n_ring, 1)) * 0.05 if k else 0)); P.append(c + r[:, :1] * ax + r[:, 1:] * ay + d * (up + jag)[:, None]); UV.append(np.stack([np.cos(ang), np.sin(ang)], 1) * 0.48 * (s_ if k else 1.0))
    bl = 0.045 if sign > 0 else 0.02
    for s_, up in ((bone_r, 0.0), (bone_r * 1.05, bl * 0.7), (bone_r * 0.62, bl)):
        jag = rng.uniform(-1, 1, n_ring) * (0.006 if up else 0); P.append(c + (np.cos(ang) * s_)[:, None] * ax + (np.sin(ang) * s_)[:, None] * ay + d * (up + jag)[:, None]); UV.append(np.stack([np.cos(ang), np.sin(ang)], 1) * 0.48 * (0.16 if up == 0 else 0.11 if up < bl else 0.05))
    P.append(np.repeat((c + d * bl * 0.8)[None], n_ring, 0)); UV.append(np.zeros((n_ring, 2))); P = np.array(P); UV = np.array(UV); T = []
    for k in range(len(P) - 1):
        for i in range(n_ring):
            j = (i + 1) % n_ring; a, b, e, f = (k, i), (k, j), (k + 1, i), (k + 1, j); T += [(a, b, e), (b, f, e)] if sign > 0 else [(a, e, b), (b, e, f)]
    T = np.array(T); p = P[T[..., 0], T[..., 1]]; uv = UV[T[..., 0], T[..., 1]] * tile[2] + [tile[0] + tile[2] / 2, tile[1] + tile[2] / 2]
    fn = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])                                      # smooth normals over the cap grid
    acc = np.zeros(P.shape); [np.add.at(acc, (T[:, x, 0], T[:, x, 1]), fn) for x in range(3)]; nn = norm(acc); out = Soup(p, nn[T[..., 0], T[..., 1]], uv, np.broadcast_to(wmean, (len(p), 3, NB)).copy())
    if np.mean(np.sum(out.n[:n_ring * 2 * 3] * d, -1)) < 0: out.p = out.p[:, ::-1]; out.n = -out.n[:, ::-1]; out.uv = out.uv[:, ::-1]
    ok = np.linalg.norm(np.cross(out.p[:, 1] - out.p[:, 0], out.p[:, 2] - out.p[:, 0]), axis=1) > 1e-10; return out.take(ok), c, rad

def clear(uv, spec):
    """Triangles of a see-through layer, by their place in the atlas (corner uvs, n x 3 x 2). Eyes of downloaded models have a clear cornea in front of the iris; our bodies are drawn solid, so it would hide the eye behind the colour of glass: black holes or white balls."""
    W, H = spec['size']; out = np.zeros(len(uv), bool)
    for m, (a, b, c, d) in spec.get('clear', {}).items(): x, y, w, h = spec['atlas'][m]; px, py = (uv[..., 0] * W - x) / w, ((1 - uv[..., 1]) * H - y) / h; out |= ((px > a) & (px < c) & (py > b) & (py < d)).all(1)
    return out

def split_limbs(s, j, tile, seed=1):
    """Cuts head, arms and legs loose, adds stumps (part = 8 + limb, on the body) and returns the severed pieces as separate soups."""
    gibs = {}
    for part, (cut, _, _) in CUT.items():
        o, n = plane(part, j); sub = subtree(cut); far = [b for b in sub if b != I[cut]]; ws = s.w[..., sub].sum(-1).mean(1); wf = s.w[..., far].sum(-1).mean(1) if far else ws * 0
        own = (s.part == 0) & (ws > 0.35)
        if part == 1: own |= (s.part == 0) & (s.w[..., [I['Head'], I['Jaw']]].sum(-1).mean(1) > 0.3)
        whole = own & (wf > 0.985) & (((s.p - o) @ n).max(1) > -0.10); body = s.take(~own); lim = s.take(whole); mid = s.take(own & ~whole); keep, out, seg, sw = clip(mid, o, n)
        limb = Soup.join([lim, out]); limb.part[:] = part
        if len(seg) == 0: s = Soup.join([body, keep, limb]); continue
        r = 0.020 if part == 1 else 0.013; cap, c, rad = stump(seg.reshape(-1, 3), sw.reshape(-1, NB), o, n, tile, seed * 10 + part, r); cap.part[:] = 8 + part
        end, _, _ = stump(seg.reshape(-1, 3), sw.reshape(-1, NB), o, n, tile, seed * 10 + part + 50, r, sign=-1.0); g = Soup.join([limb, end]); g.cap = len(end); gibs[part] = (g, o); s = Soup.join([body, keep, limb, cap])
    return s, gibs

def near_cut(p, part, j):
    """1 at a cut, 0 beyond 14 cm, and which limb it belongs to. Drives the blood soak around a missing limb."""
    r = np.zeros(p.shape[:-1]); who = np.zeros(p.shape[:-1], int)
    for k in CUT:
        o, n = plane(k, j); d = np.abs((p - o) @ n); rad = np.linalg.norm((p - o) - ((p - o) @ n)[..., None] * n, axis=-1); n_ = np.clip(1 - d / 0.14, 0, 1) * (rad < 0.2); who = np.where(n_ > r, k, who); r = np.maximum(r, n_)
    return np.stack([r, who], -1)

# ---------------------------------------------------------------- output
def build(s, near=None):
    """Welds a soup into an indexed vertex buffer with tangents. Returns dict of arrays. Corners of mirrored texture never share a vertex with their mirror image: their tangents would cancel out."""
    T = len(s); p, n, uv, w = s.p.reshape(-1, 3), norm(s.n.reshape(-1, 3)), s.uv.reshape(-1, 2), s.w.reshape(-1, NB); part = np.repeat(s.part, 3); nc = np.zeros((len(p), 2)) if near is None else near.reshape(-1, 2)
    q = s.uv - s.uv[:, :1]; hand = np.repeat(np.sign(q[:, 1, 0] * q[:, 2, 1] - q[:, 1, 1] * q[:, 2, 0]), 3); key = np.concatenate([(p * 20000).round(), (n * 60).round(), (uv * 16384).round(), part[:, None], hand[:, None]], 1).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
    order = np.argsort(first); rank = np.empty_like(order); rank[order] = np.arange(len(order)); idx = rank[inv].reshape(-1, 3); first = first[order]; p, n, uv, w, part, nc = p[first], n[first], uv[first], w[first], part[first], nc[first]
    a, b, c = idx.T; good = (a != b) & (b != c) & (a != c); idx = idx[good]; e1, e2 = p[idx[:, 1]] - p[idx[:, 0]], p[idx[:, 2]] - p[idx[:, 0]]; d1, d2 = uv[idx[:, 1]] - uv[idx[:, 0]], uv[idx[:, 2]] - uv[idx[:, 0]]; det = d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]; g = np.where(np.abs(det) < 1e-14, 0, 1 / np.where(det == 0, 1, det))[:, None]
    tu = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) * g; tv = (e2 * d1[:, :1] - e1 * d2[:, :1]) * g; area = np.linalg.norm(np.cross(e1, e2), axis=1)[:, None]; tu, tv = norm(tu) * area, norm(tv) * area; U, V = np.zeros_like(p), np.zeros_like(p)
    for x in range(3): np.add.at(U, idx[:, x], tu); np.add.at(V, idx[:, x], tv)
    t = U - n * np.sum(n * U, 1, keepdims=True); bad = np.linalg.norm(t, axis=1) < 1e-9; t[bad] = np.cross(n[bad], [0.31, 0.77, 0.55]); t = norm(t); sg = np.where(np.sum(np.cross(n, t) * V, 1) < 0, -1.0, 1.0)
    bi = np.argsort(-w, 1)[:, :4]; bw = np.take_along_axis(w, bi, 1); bw = bw / np.maximum(bw.sum(1, keepdims=True), 1e-9); bi = np.where(bw > 0, bi, 0)
    return dict(pos=p.astype('f4'), nrm=n.astype('f4'), tan=np.concatenate([t, sg[:, None]], 1).astype('f4'), uv=uv.astype('f4'), col=np.stack([part * 8, (nc[:, 0] * 255).round(), nc[:, 1] * 8, 0 * part + 255], 1).astype('u1'), bi=bi.astype('u1'), bw=bw.astype('f4'), idx=idx.reshape(-1).astype('i4'))

EYE_PART = 7
def add_eyes(b, spots, bone):
    """Adds two pin-pricks of light to a built mesh: each is a quad with all four corners on the eye (colour g, b = which corner). The shader opens them at a distance, when the painted eye is too small to see."""
    if not spots: return b
    k = len(spots); n0 = len(b['pos']); rep = lambda v: np.repeat(np.asarray(v, 'f4').reshape(k, -1), 4, 0); one = lambda v, t: np.tile(np.array([v], t), (4 * k, 1)); corner = np.tile([[0, 0], [0, 255], [255, 0], [255, 255]], (k, 1))
    add = dict(pos=rep([p for p, _ in spots]), nrm=one([0, 0, 1], 'f4'), tan=one([1, 0, 0, 1], 'f4'), uv=rep([u for _, u in spots]), col=np.concatenate([np.full((4 * k, 1), EYE_PART * 8), corner, np.full((4 * k, 1), 255)], 1).astype('u1'), bi=one([bone, 0, 0, 0], 'u1'), bw=one([1, 0, 0, 0], 'f4'))
    q = np.array([0, 1, 2, 2, 1, 3]); out = {a: np.concatenate([b[a], v]) for a, v in add.items()}; out['idx'] = np.concatenate([b['idx'], (n0 + np.arange(k)[:, None] * 4 + q).reshape(-1)]).astype('i4'); return out
