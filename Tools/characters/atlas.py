"""What the finished meshes know about their own atlas: which piece of the kit a texel belongs to, where on the body it sits, where the sharp edges run. For painting (kit.py) and for looking without Unity (view)."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hsb
class Mesh:
    def __init__(s, path, lod=0):
        s.head, a = hsb.read(path); k = f'lod{lod}.'; s.a = a; s.P, s.N, s.T, s.U, s.C = (a[k + n] for n in ('pos', 'nrm', 'tan', 'uv', 'col')); s.t = a[k + 'idx'].reshape(-1, 3).astype(np.int64)
        s.weld = np.unique(np.round(s.P * 20000).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1); s.piece = s.pieces()
    def pieces(s):
        """Number of the connected piece of every triangle, largest first."""
        lab = np.arange(s.weld.max() + 1); w = s.weld[s.t]
        while True:
            low = lab[w].min(1); new = lab.copy()
            for k in range(3): np.minimum.at(new, w[:, k], low)
            new = new[new]
            if (new == lab).all(): break
            lab = new
        l = lab[w[:, 0]]; ids, inv, cnt = np.unique(l, return_inverse=True, return_counts=True); rank = np.empty(len(ids), int); rank[np.argsort(-cnt, kind='stable')] = np.arange(len(ids)); return rank[inv.reshape(-1)]
    def boxes(s): return [(s.P[v].min(0), s.P[v].max(0), n) for v, n in ((np.unique(s.t[s.piece == i]), (s.piece == i).sum()) for i in range(s.piece.max() + 1))]
def fill(XY, Z, t, W, H, *attrs):
    """Triangles into a W x H picture, nearest (largest Z) wins. Returns triangle number per pixel (-1 none) and the attributes blended across the triangles."""
    who = np.full((H, W), -1, np.int32); deep = np.full((H, W), -1e9, np.float32); bary = np.zeros((H, W, 3), np.float32)
    lo, hi = np.floor(XY[t].min(1) - 0.5).astype(int), np.ceil(XY[t].max(1) + 0.5).astype(int)
    for i in range(len(t)):
        x0, y0 = max(lo[i, 0], 0), max(lo[i, 1], 0); x1, y1 = min(hi[i, 0], W), min(hi[i, 1], H)
        if x0 >= x1 or y0 >= y1: continue
        (ax, ay), (bx, by), (cx, cy) = XY[t[i]]; d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(d) < 1e-9: continue
        gx = np.arange(x0, x1) + 0.5 - cx; gy = (np.arange(y0, y1) + 0.5 - cy)[:, None]; a = ((by - cy) * gx + (cx - bx) * gy) / d; b = ((cy - ay) * gx + (ax - cx) * gy) / d; c = 1 - a - b; z = a * Z[t[i, 0]] + b * Z[t[i, 1]] + c * Z[t[i, 2]]
        on = (a >= -1e-4) & (b >= -1e-4) & (c >= -1e-4) & (z > deep[y0:y1, x0:x1])
        if on.any(): who[y0:y1, x0:x1][on] = i; deep[y0:y1, x0:x1][on] = z[on]; bary[y0:y1, x0:x1][on] = np.stack([a, b, c], -1)[on]
    m = who >= 0; out = []
    for q in attrs: r = np.zeros((H, W, q.shape[1]), np.float32); r[m] = (q[t[who[m]]] * bary[m][..., None]).sum(1); out.append(r)
    return who, out
def grow(who, *maps, px=8):
    """Carries every island a few pixels over its rim, so that smaller mips do not mix in what lies beside it."""
    who = who.copy(); maps = [m.copy() for m in maps]
    for _ in range(px):
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            o = np.roll(who, (dy, dx), (0, 1)); k = (who < 0) & (o >= 0); who[k] = o[k]
            for m in maps: m[k] = np.roll(m, (dy, dx), (0, 1))[k]
    return who, maps
def edges(m, angle=32):
    """Sharp outward edges as pairs of texture coordinates, one pair per triangle that has the edge: this is where cloth and nylon wear through."""
    p = m.P[m.t]; n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12; n *= np.sign((n * m.N[m.t].mean(1)).sum(1))[:, None]; mid = p.mean(1); seen = {}; out = []; cos = np.cos(np.radians(angle))
    for i, tri in enumerate(m.t):
        for k in range(3):
            a, b = tri[k], tri[(k + 1) % 3]; key = tuple(sorted((m.weld[a], m.weld[b]))); o = seen.setdefault(key, (i, a, b))
            if o[0] != i and n[i] @ n[o[0]] < cos and (mid[o[0]] - mid[i]) @ n[i] < 0: out += [(i, m.U[a], m.U[b]), (o[0], m.U[o[1]], m.U[o[2]])]
    return out
