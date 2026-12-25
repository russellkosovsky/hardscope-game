"""The one humanoid skeleton every body in the game shares, plus the maths used offline.

Everything here is in Unity model space: metres, x right, y up, z forward, left-handed. In the reference pose (an A-pose)
every bone has identity rotation, so a clip frame is simply "how far each bone has turned from the reference pose" and works
on any body whatever its bone lengths."""
import numpy as np

SIDE = ['Clavicle', 'UpperArm', 'Forearm', 'Hand']
LEG = ['Thigh', 'Calf', 'Foot', 'Toe']
FINGERS = ['Thumb', 'Index', 'Middle', 'Ring', 'Pinky']
CORE = ['Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head', 'Jaw']
PARENT = {'Hips': None, 'Spine': 'Hips', 'Spine1': 'Spine', 'Spine2': 'Spine1', 'Neck': 'Spine2', 'Head': 'Neck', 'Jaw': 'Head'}
for s in 'LR':
    PARENT.update({f'{s}_Clavicle': 'Spine2', f'{s}_UpperArm': f'{s}_Clavicle', f'{s}_Forearm': f'{s}_UpperArm', f'{s}_Hand': f'{s}_Forearm'})
for s in 'LR':
    PARENT.update({f'{s}_Thigh': 'Hips', f'{s}_Calf': f'{s}_Thigh', f'{s}_Foot': f'{s}_Calf', f'{s}_Toe': f'{s}_Foot'})
BODY = list(PARENT)                       # the 23 bones clips animate
for s in 'LR':
    for f in FINGERS:
        for i in (1, 2, 3): PARENT[f'{s}_{f}{i}'] = f'{s}_Hand' if i == 1 else f'{s}_{f}{i-1}'
BONES = list(PARENT)                      # 53
INDEX = {b: i for i, b in enumerate(BONES)}
PARENTS = [INDEX[PARENT[b]] if PARENT[b] else -1 for b in BONES]
NB, NA = len(BONES), len(BODY)
I = INDEX

# 3ds Max Biped (Rocketbox) names
def rocketbox_map():
    m = {'Bip01 Pelvis': 'Hips', 'Bip01 Spine': 'Spine', 'Bip01 Spine1': 'Spine1', 'Bip01 Spine2': 'Spine2', 'Bip01 Neck': 'Neck', 'Bip01 Head': 'Head', 'Bip01 MJaw': 'Jaw', 'Bip01 MBottomLip': 'Jaw', 'Bip01 MTongue': 'Jaw', 'Bip01 LMouthBottom': 'Jaw', 'Bip01 RMouthBottom': 'Jaw'}
    for s in 'LR':
        for b in SIDE + LEG: m[f'Bip01 {s} {b if b != "Toe" else "Toe0"}'] = f'{s}_{b}'
        for i, f in enumerate(FINGERS):
            for j in (1, 2, 3): m[f'Bip01 {s} Finger{i}{"" if j == 1 else j - 1}'] = f'{s}_{f}{j}'
    return m

# ---------------------------------------------------------------- vectors, matrices, quaternions (x, y, z, w)
def norm(v, axis=-1): v = np.asarray(v, float); return v / np.maximum(np.linalg.norm(v, axis=axis, keepdims=True), 1e-12)
def qmul(a, b):
    a, b = np.broadcast_arrays(np.asarray(a, float), np.asarray(b, float)); ax, ay, az, aw = np.moveaxis(a, -1, 0); bx, by, bz, bw = np.moveaxis(b, -1, 0)
    return np.stack([aw*bx + ax*bw + ay*bz - az*by, aw*by - ax*bz + ay*bw + az*bx, aw*bz + ax*by - ay*bx + az*bw, aw*bw - ax*bx - ay*by - az*bz], -1)
def qinv(q): return np.asarray(q, float) * np.array([-1, -1, -1, 1.0])
def qrot(q, v):
    q = np.asarray(q, float); v = np.asarray(v, float); u = q[..., :3]; t = 2 * np.cross(u, v); return v + q[..., 3:4] * t + np.cross(u, t)
def aa(axis, deg):
    a = norm(axis); r = np.radians(np.asarray(deg, float))[..., None] / 2; return np.concatenate([a * np.sin(r), np.cos(r) * np.ones_like(a[..., :1])], -1)
def qx(d): return aa([1, 0, 0], d)
def qy(d): return aa([0, 1, 0], d)
def qz(d): return aa([0, 0, 1], d)
def euler(x=0, y=0, z=0):
    """Unity order: roll z, then pitch x, then yaw y."""
    return qmul(qy(y), qmul(qx(x), qz(z)))
def q2m(q):
    x, y, z, w = np.moveaxis(np.asarray(q, float), -1, 0)
    return np.stack([np.stack([1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], -1), np.stack([2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], -1), np.stack([2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)], -1)], -2)
def m2q(m):
    m = np.asarray(m, float); s = m.shape[:-2]; m = m.reshape(-1, 3, 3); q = np.empty((len(m), 4))
    t = np.stack([m[:, 0, 0] - m[:, 1, 1] - m[:, 2, 2], m[:, 1, 1] - m[:, 0, 0] - m[:, 2, 2], m[:, 2, 2] - m[:, 0, 0] - m[:, 1, 1], m[:, 0, 0] + m[:, 1, 1] + m[:, 2, 2]], 1); k = t.argmax(1)
    r = np.sqrt(np.maximum(1 + t[np.arange(len(m)), k], 1e-12)) * 0.5; f = 0.25 / r
    for c in range(4):
        i = k == c
        if not i.any(): continue
        a = m[i]
        if c == 3: q[i] = np.stack([(a[:, 2, 1] - a[:, 1, 2]) * f[i], (a[:, 0, 2] - a[:, 2, 0]) * f[i], (a[:, 1, 0] - a[:, 0, 1]) * f[i], r[i]], 1)
        if c == 0: q[i] = np.stack([r[i], (a[:, 0, 1] + a[:, 1, 0]) * f[i], (a[:, 0, 2] + a[:, 2, 0]) * f[i], (a[:, 2, 1] - a[:, 1, 2]) * f[i]], 1)
        if c == 1: q[i] = np.stack([(a[:, 0, 1] + a[:, 1, 0]) * f[i], r[i], (a[:, 1, 2] + a[:, 2, 1]) * f[i], (a[:, 0, 2] - a[:, 2, 0]) * f[i]], 1)
        if c == 2: q[i] = np.stack([(a[:, 0, 2] + a[:, 2, 0]) * f[i], (a[:, 1, 2] + a[:, 2, 1]) * f[i], r[i], (a[:, 1, 0] - a[:, 0, 1]) * f[i]], 1)
    return norm(q).reshape(*s, 4)
def frame(d, h):
    """Rotation matrix whose columns are d, the part of h square to d, and their cross product."""
    d = norm(d); h = norm(h - d * np.sum(d * h, -1, keepdims=True)); return np.stack([d, h, np.cross(d, h)], -1)
def swing(a, b):
    """Shortest rotation taking direction a to b."""
    a, b = np.broadcast_arrays(norm(a), norm(b)); c = np.cross(a, b); w = 1 + np.sum(a * b, -1, keepdims=True); q = np.concatenate([c, w], -1)
    bad = w[..., 0] < 1e-6
    if np.any(bad):
        o = np.cross(a, [1, 0, 0]); o2 = np.cross(a, [0, 1, 0]); o = np.where(np.linalg.norm(o, axis=-1, keepdims=True) > 0.1, o, o2); q = np.where(bad[..., None], np.concatenate([norm(o), 0 * w], -1), q)
    return norm(q)
def slerp(a, b, t):
    a = np.asarray(a, float); b = np.asarray(b, float); t = np.asarray(t, float); t = t[..., None] if t.ndim else t
    d = np.sum(a * b, -1, keepdims=True); b = np.where(d < 0, -b, b); d = np.abs(d); th = np.arccos(np.clip(d, -1, 1)); s = np.sin(th)
    near = s < 1e-5; ss = np.where(near, 1, s); wa = np.where(near, 1 - t, np.sin((1 - t) * th) / ss); wb = np.where(near, t, np.sin(t * th) / ss); return norm(wa * a + wb * b)
def unflip(q):
    """Make neighbouring frames use the same quaternion sign."""
    q = np.array(q, float)
    s = np.sign(np.sum(q[1:] * q[:-1], -1)); s[s == 0] = 1; q[1:] *= np.cumprod(s, 0)[..., None]; return q
def smoothstep(t): t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)
def angle(q): return np.degrees(2 * np.arccos(np.clip(np.abs(np.asarray(q)[..., 3]), 0, 1)))

# ---------------------------------------------------------------- skeleton
class Skeleton:
    """Reference-pose joint positions [NB, 3]."""
    def __init__(self, joints):
        self.p = np.asarray(joints, float); self.off = np.array([self.p[i] - self.p[PARENTS[i]] if PARENTS[i] >= 0 else self.p[i] for i in range(NB)])
        self.hip = self.p[I['Hips'], 1]; self.leg = np.linalg.norm(self.off[I['L_Calf']]) + np.linalg.norm(self.off[I['L_Foot']])
    def fk(self, rot, hips):
        """rot: model-space turns from the reference pose [..., n, 4] (n = NA or NB), hips: position [..., 3]. Returns joint positions and turns for all bones."""
        rot = np.asarray(rot, float); n = rot.shape[-2]; R = np.empty(rot.shape[:-2] + (NB, 4)); P = np.empty(rot.shape[:-2] + (NB, 3)); R[..., :n, :] = rot
        for i in range(NB):
            p = PARENTS[i]
            if i >= n: R[..., i, :] = R[..., p, :]
            P[..., i, :] = hips if p < 0 else P[..., p, :] + qrot(R[..., p, :], self.off[i])
        return P, R
    def save(self, path): np.save(path, self.p)
