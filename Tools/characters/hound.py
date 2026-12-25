"""Blender: builds the hound's body from the shepherd.  Blender -b ... -P hound.py -- <RAW> <out dir> [GoodBoy]
With the name GoodBoy: the living dog, a little heavier than the scan, for the friendly one of the White House."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hound_rig, rig; from rig import *; import numpy as np, meshwork as mw, hsb
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'bodies.py')).read().replace('\nmain()\n', '\n'); exec(compile(src, 'bodies.py', 'exec'))
RAW_, OUT_ = sys.argv[sys.argv.index('--') + 1:][:2]; GOOD = 'GoodBoy' in sys.argv; NAME = 'GoodBoy' if GOOD else 'Hound'
spec = dict(file='rocketbox/Assets/Animals/Dog_GermanShepard_01/Export/Dog_GermanShepard_01.fbx', bones=hound_rig.bmap, atlas={'shepherd_dog': (0, 0, 2048, 2048)}, size=(2048, 2048))
s, mats, j, have = load(spec, RAW_); s.p[..., 1] -= s.p[..., 1].min() * 0
# subdivide once so the sculpting and the silhouette have something to work with
def split(s):
    m = lambda a: [(a[:, i] + a[:, (i + 1) % 3]) / 2 for i in range(3)]; A = {k: getattr(s, k) for k in ('p', 'n', 'uv', 'w')}; M = {k: m(v) for k, v in A.items()}; M['n'] = [norm(x) for x in M['n']]; M['p'] = [q + 0.0 for q in M['p']]
    t = lambda f: mw.Soup(*[np.stack(f(A[k], M[k]), 1) for k in ('p', 'n', 'uv', 'w')])
    return mw.Soup.join([t(lambda a, b: (a[:, 0], b[0], b[2])), t(lambda a, b: (b[0], a[:, 1], b[1])), t(lambda a, b: (b[2], b[1], a[:, 2])), t(lambda a, b: (b[0], b[1], b[2]))])
s = split(s); P_ = s.p; g = lambda q, r: np.exp(-np.sum(((P_ - np.array(q)) / np.array(r)) ** 2, -1))[..., None]; X = np.abs(P_[..., 0:1]); sx = np.sign(P_[..., 0:1])
d = np.zeros_like(P_); d += g([0, 0.40, -0.06], [0.2, 0.13, 0.15]) * np.stack([-0.28 * P_[..., 0], 0.055 * (P_[..., 1] < 0.45), 0 * P_[..., 0]], -1)        # starved belly
rib = np.sin((P_[..., 2] * 1.0 + P_[..., 1] * 0.25) * 2 * np.pi / 0.048); d += g([0, 0.46, 0.09], [0.3, 0.12, 0.14]) * s.n * (0.0065 * rib[..., None])                          # ribs
d += g([0, 0.62, 0.06], [0.035, 0.05, 0.42]) * np.array([0, 1, 0]) * (0.016 + 0.018 * np.maximum(0, np.sin(P_[..., 2:3] * 2 * np.pi / 0.055)))                                    # spine ridge
d += g([0.09, 0.50, 0.30], [0.07, 0.10, 0.10]) * sx * np.array([0.018, 0.012, 0]) + g([-0.09, 0.50, 0.30], [0.07, 0.10, 0.10]) * sx * np.array([0.018, 0.012, 0])                    # shoulders
d += g([0, 0.69, 0.62], [0.08, 0.06, 0.09]) * np.array([0, -0.004, 0.022])                                                                                                          # longer muzzle
for e in (-1, 1): ear = g([0.075 * e, 0.83, 0.50], [0.05, 0.05, 0.05]); d += ear * np.array([0.0, -0.012, -0.030]) * 1.2
for e in (-1, 1): d += g([0.050 * e, 0.735, 0.548], [0.022, 0.018, 0.025]) * np.array([-0.010 * e, 0, -0.012])                                                                     # sunken eyes
if GOOD: d = g([0, 0.44, 0.04], [0.2, 0.14, 0.26]) * s.n * 0.012 + g([0, 0.60, 0.36], [0.12, 0.12, 0.10]) * s.n * 0.012       # well fed, thick coat at the neck
s.p = s.p + d; fn = np.cross(s.p[:, 1] - s.p[:, 0], s.p[:, 2] - s.p[:, 0]); key = (P_ * 1e5).round().astype(np.int64).reshape(-1, 3); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); acc = np.zeros((inv.max() + 1, 3)); np.add.at(acc, inv, np.repeat(fn, 3, 0)); s.n = norm(acc)[inv].reshape(-1, 3, 3)
atlas_uv(s, mats, spec) if len(mats) == len(s) else None
mats = np.array(['shepherd_dog'] * len(s)); atlas_uv(s, mats, spec); L = lods(s, (len(s), 4000, 1500)); arr = dict(joints=j.astype('f4')); info = []
eyes = eye_spots(s, [((x, 0.711, 0.612), (-np.sign(x), 0, 0)) for x in (-0.05, 0.05)])
for k, l in enumerate(L):
    b = mw.build(l) if GOOD else mw.add_eyes(mw.build(l), eyes, I['Head']); info.append(len(b['idx']) // 3)
    for q, v in b.items(): arr[f'lod{k}.{q}'] = v
hsb.write(f'{OUT_}/{NAME}.hsb', arr, name=NAME, bones=BONES, parents=PARENTS, lods=len(L), limbs=False, scale=1.24 if GOOD else 1.28); np.savez_compressed(f'{OUT_}/{NAME}_paint.npz', p=s.p, n=s.n, uv=s.uv, j=j)
k = s; np.savez_compressed(f'{OUT_}/{NAME}_prev.npz', v=k.p.reshape(-1, 3), tri=np.arange(len(k) * 3).reshape(-1, 3)[:, ::-1], luv=k.uv[:, ::-1], mat=np.zeros(len(k), int), mats=['atlas'], w=k.w.reshape(-1, NB), j=j); print('BODY', NAME, info, 'joints missing', [b for b in BONES if b not in have])
