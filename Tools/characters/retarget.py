"""Turns motion from any source (BVH mocap, sampled FBX/GLB) into clips on the shared skeleton."""
import numpy as np
from rig import *

HERE_JOINTS = None
def canonical(path=None):
    import os
    return Skeleton(np.load(path or os.path.join(os.path.dirname(os.path.abspath(__file__)), 'male_joints.npy')))

CHILD = {'UpperArm': 'Forearm', 'Forearm': 'Hand', 'Hand': 'Middle1', 'Thigh': 'Calf', 'Calf': 'Foot'}
def ref_frames(sk):
    """Reference-pose direction and hinge of every limb bone of the shared skeleton."""
    f = {}
    for s, sg in (('L', -1), ('R', 1)):
        g = lambda b: sk.p[I[f'{s}_{b}']]
        hinge = np.array([0.684 * sg, 0.715, 0.144]); palm_up = np.array([0.774 * sg, 0.63, -0.066]); knee = np.array([0.961, -0.04 * -sg, 0.275 * -sg])
        f[f'{s}_UpperArm'] = frame(g('Forearm') - g('UpperArm'), hinge); f[f'{s}_Forearm'] = frame(g('Hand') - g('Forearm'), hinge); f[f'{s}_Hand'] = frame(g('Middle1') - g('Hand'), palm_up)
        f[f'{s}_Thigh'] = frame(g('Calf') - g('Thigh'), knee); f[f'{s}_Calf'] = frame(g('Foot') - g('Calf'), knee)
        toe = g('Toe') - g('Foot'); f[f'{s}_Foot'] = f[f'{s}_Toe'] = frame([toe[0], 0, toe[2]], [0, 1, 0])
    return f

class Source:
    """Joint positions/rotations per frame in Unity space plus the same in a T-pose."""
    def __init__(self, names, pos, rot, ref_pos, ref_rot, fps, bmap):
        self.n = {n: i for i, n in enumerate(names)}; self.pos, self.rot, self.ref_pos, self.ref_rot, self.fps, self.map = pos, rot, ref_pos, ref_rot, fps, bmap
    def leg(self):
        p = lambda b: self.ref_pos[self.n[self.map[b]]]
        return np.linalg.norm(p('L_Thigh') - p('L_Calf')) + np.linalg.norm(p('L_Calf') - p('L_Foot'))
    def retarget(self, sk, arm_up=(0, 1, 0), leg_right=(1, 0, 0)):
        """Returns turns [F, NA, 4] and hips position [F, 3] on the shared skeleton."""
        cf = ref_frames(sk); F = len(self.pos); out = np.zeros((F, NA, 4)); out[..., 3] = 1
        rp = lambda b: self.ref_pos[self.n[self.map[b]]]
        for b in BODY:
            src = self.map.get(b)
            if src is None: out[:, I[b]] = out[:, PARENTS[I[b]]]; continue
            i = self.n[src]; D = self.rot[:, i] @ self.ref_rot[i].T
            if b in cf:
                s, k = b.split('_'); c = CHILD.get(k)
                if k in ('UpperArm', 'Forearm', 'Hand'):
                    ch = f'{s}_{c}'
                    d = (rp(ch) - rp(b)) if ch in self.map else (rp(b) - rp(f'{s}_Forearm')); sf = frame(d, arm_up)
                elif k in ('Thigh', 'Calf'): sf = frame(rp(f'{s}_{c}') - rp(b), leg_right)
                else: sf = frame([0, 0, 1], [0, 1, 0])
                D = D @ (sf @ cf[b].T)
            out[:, I[b]] = m2q(D)
        ratio = sk.leg / self.leg(); hr = rp('Hips'); hp = self.pos[:, self.n[self.map['Hips']]]
        # Hip height is measured from the T-pose, so a straight-legged stand maps to a straight-legged stand.
        hips = hp * ratio; hips[:, 1] = sk.hip + (hp[:, 1] - hr[1]) * ratio
        for b in range(NA): out[:, b] = unflip(out[:, b])
        return out, hips

# ---------------------------------------------------------------- loaders
BVH_MAP = {'Hips': 'Hips', 'Spine': 'Chest2', 'Spine1': 'Chest3', 'Spine2': 'Chest4', 'Neck': 'Neck', 'Head': 'Head'}
for s, n in (('L', 'Left'), ('R', 'Right')):
    BVH_MAP.update({f'{s}_Clavicle': n + 'Collar', f'{s}_UpperArm': n + 'Shoulder', f'{s}_Forearm': n + 'Elbow', f'{s}_Hand': n + 'Wrist', f'{s}_Thigh': n + 'Hip', f'{s}_Calf': n + 'Knee', f'{s}_Foot': n + 'Ankle', f'{s}_Toe': n + 'Toe'})

def load_bvh(path, lo=0, hi=None, step=2):
    """100STYLE (right-handed, y up, facing +z, centimetres, 60 fps). step 2 gives 30 fps."""
    names, parents, off, chans, stack = [], [], [], [], []; lines = open(path).read().split('\n'); k = 0
    while not lines[k].startswith('MOTION'):
        t = lines[k].split(); k += 1
        if not t: continue
        if t[0] in ('ROOT', 'JOINT'): names.append(t[1]); parents.append(stack[-1] if stack else -1); off.append(None); chans.append([]); cur = len(names) - 1
        elif t[0] == 'End': cur = None
        elif t[0] == '{': stack.append(cur if cur is not None else stack[-1])
        elif t[0] == '}': stack.pop()
        elif t[0] == 'OFFSET' and cur is not None: off[cur] = [float(x) for x in t[1:4]]
        elif t[0] == 'CHANNELS' and cur is not None: chans[cur] = t[2:]
    ft = float(lines[k + 2].split()[-1]); rows = lines[k + 3:]; hi = hi or len(rows)
    d = np.array([[float(x) for x in r.split()] for r in rows[lo:hi:step] if r.strip()]); F = len(d); J = len(names); off = np.array(off) * [-1, 1, 1] / 100
    pos = np.zeros((F, J, 3)); rot = np.zeros((F, J, 4)); c = 0
    for j in range(J):
        q = np.array([0, 0, 0, 1.0]); p = off[j]
        for ch in chans[j]:
            v = d[:, c]; c += 1
            if ch.endswith('position'):
                if ch[0] == 'X': px = -v / 100
                elif ch[0] == 'Y': py = v / 100
                else: pz = v / 100
            else: q = qmul(q, {'X': qx(v), 'Y': qy(-v), 'Z': qz(-v)}[ch[0]])
        if parents[j] < 0: pos[:, j] = np.stack([px, py, pz], 1); rot[:, j] = q
        else: a = parents[j]; rot[:, j] = qmul(rot[:, a], q); pos[:, j] = pos[:, a] + qrot(rot[:, a], p)
    ref = np.zeros((J, 3))
    for j in range(J): ref[j] = off[j] + (ref[parents[j]] if parents[j] >= 0 else 0)
    ref[:, 1] -= ref[names.index('LeftToe'), 1] - 0.013
    return Source(names, pos, q2m(rot), ref, np.tile(np.eye(3), (J, 1, 1)), 1 / (ft * step), BVH_MAP)

def load_npz(path, bmap, ref_pos=None, ref_rot=None):
    d = np.load(path, allow_pickle=True); n = [str(x) for x in d['names']]
    return Source(n, d['pos'], d['rot'], ref_pos if ref_pos is not None else d['rest_pos'], ref_rot if ref_rot is not None else d['rest_rot'], float(d['fps']), bmap)

# ---------------------------------------------------------------- root path and loops
def heading(rot):
    """Yaw in degrees the hips face, unwrapped."""
    f = qrot(rot[:, I['Hips']], [0, 0, 1.0]); return np.degrees(np.unwrap(np.arctan2(f[:, 0], f[:, 2])))
def smooth(x, n):
    if n < 2: return np.asarray(x, float)
    k = np.hanning(n + 2)[1:-1]; k /= k.sum(); x = np.asarray(x, float); pad = n // 2
    y = np.concatenate([np.repeat(x[:1], pad, 0), x, np.repeat(x[-1:], n - 1 - pad, 0)]); return np.apply_along_axis(lambda c: np.convolve(c, k, 'valid'), 0, y)
def local(rot, hips, yaw, path):
    """Pose relative to a moving root with this yaw (deg) and ground position."""
    q = qy(-np.asarray(yaw, float)); r = qmul(q[..., None, :], rot); h = hips - np.stack([path[..., 0], 0 * path[..., 0], path[..., 2]], -1); return r, qrot(q, h)

def find_loop(sk, rot, hips, fps, lo_s, hi_s, want=None, max_turn=25, stride=2, min_speed=0.0, target_speed=None):
    """Best-closing steady stretch. want: travel direction relative to facing in degrees (0 forward, 90 right, 180 back). Returns (start, length, score, speed, dir)."""
    P, _ = sk.fk(rot, hips); yaw = smooth(heading(rot), int(fps * 1.0) | 1); path = smooth(hips * [1, 0, 1], int(fps * 0.6) | 1)
    keys = [I[b] for b in ('Head', 'L_Hand', 'R_Hand', 'L_Forearm', 'R_Forearm', 'L_Calf', 'R_Calf', 'L_Foot', 'R_Foot', 'L_Toe', 'R_Toe', 'Spine2')]
    q = qy(-yaw)[:, None, :]; X = qrot(q, P[:, keys] - path[:, None, :]); V = np.gradient(X, axis=0) * fps * 0.12; feat = np.concatenate([X, V], 1).reshape(len(X), -1)
    best = []
    for L in range(int(lo_s * fps), int(hi_s * fps) + 1):
        a = np.arange(int(fps * .5), len(feat) - L - int(fps * .5), stride)
        if len(a) == 0: continue
        d = np.linalg.norm(feat[a + L] - feat[a], axis=1); turn = np.abs(yaw[a + L] - yaw[a]); mv = path[a + L] - path[a]; sp = np.linalg.norm(mv, axis=1) / (L / fps)
        ym = np.radians((yaw[a] + yaw[a + L]) / 2); dirn = np.degrees(np.arctan2(mv[:, 0] * np.cos(ym) - mv[:, 2] * np.sin(ym), mv[:, 0] * np.sin(ym) + mv[:, 2] * np.cos(ym)))
        s = d + turn * 0.012
        if want is not None: s = s + np.abs((dirn - want + 180) % 360 - 180) * 0.012
        if target_speed: s = s + np.abs(sp - target_speed) * 0.35
        s = np.where((turn > max_turn) | (sp < min_speed), 1e9, s); k = np.argsort(s)[:3]; best += [(s[i], a[i], L, sp[i], dirn[i]) for i in k]
    best.sort(key=lambda b: b[0]); return best

def cut_loop(rot, hips, fps, a, L, fade=None, turn_with=None):
    """In-place loop of frames a..a+L that wraps without a seam: the end is cross-faded into the stretch before the start."""
    yaw = heading(rot); ys = smooth(yaw, int(fps * 1.0) | 1); ps = smooth(hips * [1, 0, 1], int(fps * 0.6) | 1); fade = min(fade or L // 3, a)
    def rel(i):   # pose at frame i relative to a root moving steadily along the loop
        t = (i - a) / L; y = ys[a] + (ys[a + L] - ys[a]) * t; p = ps[a] + (ps[a + L] - ps[a]) * t[:, None]; return local(rot[i], hips[i], y, p)
    i = a + np.arange(L); r, h = rel(i); r2, h2 = rel(i - L); w = smoothstep((np.arange(L) - (L - fade)) / fade)
    out = np.array([slerp(r[:, b], r2[:, b], w) for b in range(r.shape[1])]).transpose(1, 0, 2); hh = h + (h2 - h) * w[:, None]
    mv = ps[a + L] - ps[a]; ym = np.radians((ys[a] + ys[a + L]) / 2); v = np.array([mv[0] * np.cos(ym) - mv[2] * np.sin(ym), 0, mv[0] * np.sin(ym) + mv[2] * np.cos(ym)]) / (L / fps)
    hh[:, 0] -= hh[:, 0].mean(); hh[:, 2] -= hh[:, 2].mean(); return out, hh, v
def mirror(rot, hips):
    r = rot.copy(); m = np.array([1, -1, -1, 1.0])
    for b in BODY[:rot.shape[1]]:
        o = b.replace('L_', '#').replace('R_', 'L_').replace('#', 'R_') if b[1] == '_' else b; r[:, I[b]] = rot[:, I[o]] * m
    return r, hips * [-1, 1, 1]

# ---------------------------------------------------------------- legs and feet
def two_bone(sk, side, P, R, target, pole=None, limb='leg'):
    """Moves the end joint of a limb to target [F,3], keeping the bend plane (or bending toward pole). Rotations edited in place."""
    A, B, C = (('Thigh', 'Calf', 'Foot') if limb == 'leg' else ('UpperArm', 'Forearm', 'Hand')); a, b, c = I[f'{side}_{A}'], I[f'{side}_{B}'], I[f'{side}_{C}']
    pa, pb, pc = P[:, a], P[:, b], P[:, c]; l1 = np.linalg.norm(sk.off[b]); l2 = np.linalg.norm(sk.off[c]); v = target - pa; d = np.clip(np.linalg.norm(v, axis=1), abs(l1 - l2) + 1e-3, l1 + l2 - 1e-3); u = norm(v)
    sg = -1 if side == 'L' else 1; knee = limb == 'leg' and pole is None                       # a leg with no pole bends the way its knee faces
    bend = qrot(R[:, a], norm([0.27 * sg, 0, 0.96])) if knee else (pb - pa) if pole is None else np.asarray(pole, float) - pa; bend = norm(bend - u * np.sum(bend * u, 1, keepdims=True)); ca = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d); sa = np.sqrt(np.maximum(0, 1 - ca * ca)); nb = pa + (u * ca[:, None] + bend * sa[:, None]) * l1; nc = pa + u * d[:, None]
    # turn each bone so both its direction and its hinge follow
    def turn(i, o0, o1, n0, n1, h0, h1): R[:, i] = qmul(m2q(frame(n1 - n0, h1) @ np.swapaxes(frame(o1 - o0, h0), -1, -2)), R[:, i])
    h_old = np.cross(pb - pa, pc - pb); h_new = np.cross(nb - pa, nc - nb); h_old = qrot(R[:, a], np.array([0.961, -0.04 * -sg, 0.275 * -sg])) if limb == 'leg' else h_old
    weak = np.linalg.norm(h_old, axis=1) < 1e-4; h_old = np.where(weak[:, None], h_new, h_old)
    turn(a, pa, pb, pa, nb, h_old, h_new); turn(b, pb, pc, nb, nc, h_old, h_new)

def contacts(sk, P, fps, v, height=0.05, slack=0.5):
    """Which frames each foot is planted, for an in-place clip travelling at v (m/s). Uses ankle and toe heights above their own minimum plus ground-relative speed."""
    r = {}
    for s in 'LR':
        toe, ank = P[:, I[f'{s}_Toe']], P[:, I[f'{s}_Foot']]; lo = np.minimum(toe[:, 1] - toe[:, 1].min(), ank[:, 1] - ank[:, 1].min())
        vel = np.linalg.norm((np.gradient(toe, axis=0) * fps + v)[:, [0, 2]], axis=1); r[s] = (lo < height) & (vel < max(0.35, np.linalg.norm(v) * slack))
    return r

def ground_speed(sk, rot, hips, fps, loop=True):
    """Travel velocity implied by the planted feet of an in-place clip (x right, z forward)."""
    P, _ = sk.fk(rot, hips); vs = []
    for s in 'LR':
        t = P[:, I[f'{s}_Toe']]; tt = np.concatenate([t[-1:], t, t[:1]]) if loop else np.concatenate([t[:1], t, t[-1:]]); vel = (tt[2:] - tt[:-2]) * fps / 2; low = t[:, 1] < t[:, 1].min() + 0.02; vs.append(-np.median(vel[low], 0))
    return np.mean(vs, 0) * [1, 0, 1], vs
