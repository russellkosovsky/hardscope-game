"""Puts the armoury's own sleeved arms on a rig that came with different ones, keeping the performance: every segment points where the original pointed, knuckles stay on the gun."""
import numpy as np
import rig

FINGERS = ('thumb', 'point', 'middle', 'ring', 'pink')
def unit(v): return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)

def _child(r, b):
    kids = [c for c in r.bones if r.parent[c] == b]; return kids[0] if kids else None

def _frames(r, side):
    """Anatomical frame (along the segment, across the hand) of each arm bone at rest, as an offset from the bone's own rotation."""
    P = lambda b: r.rest[b][:3, 3]; S = lambda b: f'{side}_{b}'
    across = unit(P(S('point1')) - P(S('pink1'))); along = unit(P(S('middle1')) - P(S('wrist'))); back = unit(np.cross(along, across)); out = {}
    seg = {S('arm'): S('elbow'), S('elbow'): S('wrist'), S('wrist'): S('middle1')}
    for f in FINGERS:
        for i in (1, 2, 3):
            b = S(f + str(i)); seg[b] = S(f + str(i + 1)) if i < 3 else _child(r, b)
    for b, c in seg.items():
        x = unit(P(c) - P(b) if c else P(b) - P(r.parent[b])); ref = back if 'thumb' in b else across; z = unit(ref - x * (x @ ref)); out[b] = r.rest[b][:3, :3].T @ np.stack([x, np.cross(z, x), z], 1)
    return out, seg

def transplant(r, uid):
    d = rig.load(uid); n = r.frames + 1; keep = [b for b in d.bones if b.startswith(('L_', 'R_'))]; world = {}
    for side in 'LR':
        fs, _ = _frames(r, side); fd, _ = _frames(d, side); S = lambda b: f'{side}_{b}'; rot = {b: r.world[b][:, :3, :3] @ fs[b] @ fd[b].T for b in fd}
        kn = [S(f + '1') for f in FINGERS[1:]]; centre = np.mean([r.world[k][:, :3, 3] for k in kn], 0); rw = d.rest[S('wrist')]; local = rw[:3, :3].T @ (np.mean([d.rest[k][:3, 3] for k in kn], 0) - rw[:3, 3])
        pos = {S('wrist'): centre - rot[S('wrist')] @ local}
        for b, c in ((S('elbow'), S('wrist')), (S('arm'), S('elbow'))): pos[b] = pos[c] - rot[b] @ (d.rest[b][:3, :3].T @ (d.rest[c][:3, 3] - d.rest[b][:3, 3]))
        for b in keep:                                   # parents come before children
            if not b.startswith(side) or b in pos: continue
            p = d.parent[b]; off = d.rest[p][:3, :3].T @ (d.rest[b][:3, 3] - d.rest[p][:3, 3]); pos[b] = pos[p] + rot[p] @ off
            if b not in rot: rot[b] = rot[p] @ (d.rest[p][:3, :3].T @ d.rest[b][:3, :3])
        for b in pos: m = np.zeros((n, 4, 4)); m[:, :3, :3] = rot[b]; m[:, :3, 3] = pos[b]; m[:, 3, 3] = 1; world[b] = m
    for b in [b for b in r.bones if not b.startswith('gun_')]: r.bones.remove(b); del r.parent[b], r.rest[b], r.world[b]
    for b in keep: r.bones.append(b); r.parent[b] = d.parent[b] if d.parent[b] in keep else None; r.rest[b] = d.rest[b]; r.world[b] = world[b]
    r.meshes = [m for m in r.meshes if m.name != 'arms'] + [m for m in d.meshes if m.name == 'arms']
    ok = set(keep)
    for m in r.meshes:
        if m.name == 'arms': m.weights = [(i, b if b in ok else _host(d, b, ok), w) for i, b, w in m.weights]

def mirror(r, one='R', other='L'):
    """The other arm does what this one does, as if a mirror stood between them (at x = 0)."""
    fa, _ = _frames(r, one); fb, _ = _frames(r, other); m = np.diag([-1.0, 1, 1]); n = r.frames + 1; rot, pos = {}, {}
    for b in [b for b in r.bones if b.startswith(other + '_')]:                    # parents come before children
        p = r.parent[b]; src = one + b[1:]; rot[b] = m @ r.world[src][:, :3, :3] @ fa[src] @ np.diag([1.0, 1, -1] if 'thumb' in b else [1.0, -1, 1]) @ fb[b].T if b in fb else rot[p] @ (r.rest[p][:3, :3].T @ r.rest[b][:3, :3])
        pos[b] = pos[p] + rot[p] @ (r.rest[p][:3, :3].T @ (r.rest[b][:3, 3] - r.rest[p][:3, 3])) if p in pos else r.world[src][:, :3, 3] @ m
        x = np.zeros((n, 4, 4)); x[:, :3, :3] = rot[b]; x[:, :3, 3] = pos[b]; x[:, 3, 3] = 1; r.world[b] = x

def _host(d, b, ok):
    """Weights on a tip or root joint go to the nearest kept bone."""
    p = d.parent[b]
    while p and p not in ok: p = d.parent[p]
    return p or 'R_arm'
