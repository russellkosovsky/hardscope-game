"""Small repairs on finished bodies, without building them again. Run with the venv Python: python trim.py <folder with .hsb> <out> [name ...]
  heads: the second level of detail (from about 5 m) gets the balaclava, face and eyes of the first. Thinned out one by one they no longer fitted: skin came through the cloth round the eyes.
  less=(lo, hi, ...) in body_list.py: pieces of the kit that lie wholly inside one of these boxes (metres) are left out, on every level."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import atlas, hsb
from body_list import BODIES
KEYS = 'pos', 'nrm', 'tan', 'uv', 'col', 'bi', 'bw'
def take(a, k, tris):
    """The vertices these triangles need, and the triangles counted anew."""
    v, i = np.unique(tris.reshape(-1), return_inverse=True); return {n: a[k + n].reshape(len(a[k + 'pos']), -1)[v] for n in KEYS}, i.reshape(-1, 3)
def main(src, out, *names):
    for n in names or [n for n in BODIES if 'cloth' in BODIES[n] and not n.startswith('Undead')]:
        spec = BODIES[n]; W, H = spec['size']; head = a = None; parts = []
        for l in range(3):
            m = atlas.Mesh(f'{src}/{n}.hsb', l); head, a = m.head, m.a; boxes = m.boxes(); less = spec.get('less', ()); gone = [i for i, (lo, hi, _) in enumerate(boxes) if any((lo > np.array(p) - .004).all() and (hi < np.array(q) + .004).all() for p, q in zip(less[::2], less[1::2]))]; keep = ~np.isin(m.piece, gone)
            c = m.U[m.t].mean(1) * [W, -H] + [0, H]; face = np.zeros(len(c), bool)
            for t in ('mask', 'face', 'eyes'): x, y, w, h = spec['atlas'][t]; face |= (c[:, 0] >= x) & (c[:, 0] < x + w) & (c[:, 1] >= y) & (c[:, 1] < y + h)
            sets = [take(a, f'lod{l}.', m.t[keep & (~face | (l != 1))])]
            if l == 0: first = take(a, 'lod0.', m.t[face])
            if l == 1: sets.append(first)
            o = 0; tri = []
            for v, t in sets: tri.append(t + o); o += len(v['pos'])
            parts.append(({k: np.concatenate([v[k] for v, _ in sets]) for k in KEYS}, np.concatenate(tri))); print(n, 'level', l, len(m.t), 'to', len(parts[-1][1]), 'triangles,', len(gone), 'pieces left out')
        new = {k: v for k, v in a.items() if not k.startswith('lod')}
        for l, (v, t) in enumerate(parts):
            for k in KEYS: old = a[f'lod{l}.{k}']; new[f'lod{l}.{k}'] = v[k].astype(old.dtype).reshape((-1,) + old.shape[1:]) if old.ndim > 1 else v[k].astype(old.dtype).reshape(-1)
            new[f'lod{l}.idx'] = t.reshape((-1,) + a[f'lod{l}.idx'].shape[1:]).astype(a[f'lod{l}.idx'].dtype) if a[f'lod{l}.idx'].ndim > 1 else t.reshape(-1).astype(a[f'lod{l}.idx'].dtype)
        os.makedirs(out, exist_ok=True); hsb.write(f'{out}/{n}.hsb', new, **{k: v for k, v in head.items() if k != 'arrays'})
if __name__ == '__main__': main(*sys.argv[1:])
