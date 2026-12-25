"""Blender: how open the skin of an undead head is, for undead.paint: 1 = under the open sky, 0 = inside the closed mouth.
  Blender -b --factory-startup --disable-autoexec -P openness.py -- <bodies dir> [name ...]
Reads <name>_paint.npz (written by bodies.py) and writes <name>_open.npz: one value per triangle corner, 1 below the neck."""
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rig import I
from body_list import BODIES
from mathutils.bvhtree import BVHTree
from mathutils import Vector
RAYS, NEAR, MOUTH = 96, 0.035, 0.13      # metres: what shades skin, and how far a ray can run inside a mouth

def main():
    a = sys.argv[sys.argv.index('--') + 1:]; names = a[1:] or [n for n in BODIES if BODIES[n].get('undead')]; r = np.random.default_rng(1).normal(size=(RAYS, 3)); r /= np.linalg.norm(r, axis=1, keepdims=True)
    for name in names:
        d = np.load(f'{a[0]}/{name}_paint.npz'); p, n, j = d['p'].astype(float), d['n'].astype(float), d['j']; up = j[0, 1] / 0.8952; head = p[..., 1].min(1) > j[I['Neck'], 1] - 0.02 * up; tri = p[head]; tree = BVHTree.FromPolygons([tuple(x) for x in tri.reshape(-1, 3)], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(tri))])
        key, inv = np.unique(np.round(np.concatenate([p[head], n[head]], -1).reshape(-1, 6) * [5e3, 5e3, 5e3, 8, 8, 8]).astype(np.int64), axis=0, return_inverse=True); inv = inv.ravel(); first = np.zeros(len(key), int); first[inv] = np.arange(len(inv)); P, N = p[head].reshape(-1, 3)[first], n[head].reshape(-1, 3)[first]; mid = np.repeat(tri.mean(1), 3, 0)[first]; P = P + (mid - P) * 0.05
        near, shut = np.ones(len(P)), np.ones(len(P))
        for k in range(len(P)):
            v = r + N[k] * 1.02; v /= np.maximum(np.linalg.norm(v, axis=1, keepdims=True), 1e-9); o = Vector(P[k] + N[k] * 4e-4 * up); t = np.array([h[3] if (h := tree.ray_cast(o, Vector(q), MOUTH * up))[0] is not None else 9.0 for q in v]) / up; near[k] = np.clip(t / NEAR, 0, 1).mean(); shut[k] = (t > MOUTH).mean()
        o = np.ones(p.shape[:2] + (2,), np.float32); o[head] = np.stack([near, shut], -1)[inv].reshape(-1, 3, 2); np.savez_compressed(f'{a[0]}/{name}_open.npz', open=o); print('OPEN', name, len(P), 'points, shut in', int((shut < 0.05).sum()))
main()
