"""Editing tools for clips on the shared skeleton: retime, change stride, lock feet, mix halves of the body, and pose by hand."""
import numpy as np
from retarget import *

FPS = 30
UPPER = [b for b in BODY if b in ('Spine', 'Spine1', 'Spine2', 'Neck', 'Head', 'Jaw') or any(k in b for k in ('Clavicle', 'Arm', 'arm', 'Hand'))]
LOWER = ['Hips'] + [f'{s}_{b}' for s in 'LR' for b in LEG]
def desc(b): r = [b]; [r.append(c) for c in BODY if PARENT[c] in r]; return r

class Clip:
    def __init__(self, rot, hips, v=(0, 0, 0), loop=True, **meta): self.rot, self.hips, self.v, self.loop, self.meta = np.array(rot, float), np.array(hips, float), np.array(v, float), loop, meta
    def __len__(self): return len(self.rot)
    def copy(self): return Clip(self.rot.copy(), self.hips.copy(), self.v.copy(), self.loop, **self.meta)
    @property
    def speed(self): return float(np.linalg.norm(self.v))
    def resample(self, n):
        F = len(self); t = np.arange(n) * (F / n if self.loop else (F - 1) / max(1, n - 1)); i = np.floor(t).astype(int); f = t - i; a, b = i % F, (i + 1) % F if self.loop else np.minimum(i + 1, F - 1)
        r = slerp(self.rot[a % F], self.rot[b], np.repeat(f[:, None], self.rot.shape[1], 1)); h = self.hips[a % F] * (1 - f[:, None]) + self.hips[b] * f[:, None]; return Clip(r, h, self.v * F / n, self.loop, **self.meta)
    def rate(self, k): return self.resample(max(4, int(round(len(self) / k))))
    def roll(self, k): return Clip(np.roll(self.rot, -k, 0), np.roll(self.hips, -k, 0), self.v, self.loop, **self.meta)
    def mirror(self): r, h = mirror(self.rot, self.hips); return Clip(r, h, self.v * [-1, 1, 1], self.loop, **self.meta)
    def turn(self, bone, q):
        """Adds a model-space turn to a bone and everything below it."""
        q = np.broadcast_to(q, (len(self), 4))
        for b in desc(bone): self.rot[:, I[b]] = qmul(q, self.rot[:, I[b]])
        return self
    def turn_local(self, bone, q):
        """Same, but about the bone's own axes."""
        w = qmul(qmul(self.rot[:, I[bone]], np.broadcast_to(q, (len(self), 4))), qinv(self.rot[:, I[bone]])); return self.turn(bone, w)
def yaw_only(q): f = qrot(q, [0, 0, 1.0]); return qy(np.degrees(np.arctan2(f[..., 0], f[..., 2])))

def solve_legs(sk, c, feet, sides='LR'):
    """Puts ankles at the wanted positions, keeping foot turns."""
    P, _ = sk.fk(c.rot, c.hips); R = c.rot
    for s in sides:
        keep = R[:, [I[f'{s}_Foot'], I[f'{s}_Toe']]].copy(); two_bone(sk, s, P, R, feet[s]); R[:, [I[f'{s}_Foot'], I[f'{s}_Toe']]] = keep
    return c

def warp(sk, c, stride=1.0, side=None, lift=1.0, drop=0.0, bob=1.0, pitch=1.0, width=1.0, stance=0.0):
    """Longer or shorter steps along the travel direction, lower hips, flatter feet. Ground speed changes with the stride."""
    c = c.copy(); P, _ = sk.fk(c.rot, c.hips); d = norm(c.v) if c.speed > 0.05 else np.array([0, 0, 1.0]); e = np.array([d[2], 0, -d[0]]); feet = {}
    for s in 'LR':
        a = P[:, I[f'{s}_Foot']]; hipx = np.array([-0.09 if s == 'L' else 0.09, 0, 0]); q = a - hipx; al = q @ d; la = q @ e; lo = a[:, 1].min(); y = lo + (a[:, 1] - lo) * lift
        feet[s] = hipx + d * (al * stride)[:, None] + e * (la * (width if side is None else side))[:, None]; feet[s][:, 0] += -stance if s == 'L' else stance; feet[s][:, 1] = y
        for b in ('Foot', 'Toe'): k = I[f'{s}_{b}']; c.rot[:, k] = slerp(yaw_only(c.rot[:, k]), c.rot[:, k], np.full(len(c), pitch))
    m = c.hips[:, 1].mean(); c.hips[:, 1] = m + (c.hips[:, 1] - m) * bob - drop; c.v = c.v * stride; return solve_legs(sk, c, feet)

def lock_feet(sk, c, height=0.045, slack=0.55, blend=3):
    """Holds each planted foot exactly still over the ground."""
    F = len(c); P, _ = sk.fk(c.rot, c.hips); feet = {s: P[:, I[f'{s}_Foot']].copy() for s in 'LR'}; con = contacts(sk, P, FPS, c.v, height, slack)
    if c.speed > 2.2:                      # running: whatever is this low is taking weight, however fast the source let it slip
        con = {s: P[:, I[f'{s}_Toe'], 1] < P[:, I[f'{s}_Toe'], 1].min() + 0.034 for s in 'LR'}
    tim = np.arange(3 * F)[:, None] / FPS * c.v if c.loop else np.arange(F)[:, None] / FPS * c.v
    for s in 'LR':
        toe = P[:, I[f'{s}_Toe']]
        if c.loop: t3 = np.tile(toe, (3, 1)) + tim; k3 = np.tile(con[s], 3)
        else: t3 = toe + tim; k3 = con[s].copy()
        fix = np.zeros_like(t3); w = np.zeros(len(t3)); i = 0
        while i < len(t3):
            if not k3[i]: i += 1; continue
            j = i
            while j < len(t3) and k3[j]: j += 1
            if j - i >= 2 and j - i < F * 2:
                m = np.median(t3[i:j], 0); lo, hi = max(0, i - blend), min(len(t3), j + blend); idx = np.arange(lo, hi); ww = smoothstep(np.minimum((idx - lo + 1) / (blend + 1), (hi - idx) / (blend + 1))); d = m - t3[idx]; d = np.where((idx < i)[:, None], m - t3[i], np.where((idx >= j)[:, None], m - t3[j - 1], d)); d[:, 1] = 0; better = ww > w[idx]; fix[idx[better]] = d[better] * ww[better][:, None]; w[idx[better]] = ww[better]
            i = j
        fix = fix[F:2 * F] if c.loop else fix; feet[s] = feet[s] + fix; feet[s][:, 1] += np.maximum(0, 0.0024 - toe[:, 1])            # no toes under the floor
        if c.speed > 2.2: feet[s][:, 1] += np.where(con[s], 0, np.maximum(0, 0.040 - np.maximum(toe[:, 1], 0.0024)))      # and none skimming it on the way down or up
    return solve_legs(sk, c, feet), con

def level(sk, c, sole=0.0):
    """Lowers or raises the hips so the lowest toe just touches the floor."""
    P, _ = sk.fk(c.rot, c.hips); lo = min(P[:, I[f'{s}_Toe'], 1].min() for s in 'LR'); lo2 = min(P[:, I[f'{s}_Foot'], 1].min() - 0.099 for s in 'LR'); c.hips[:, 1] -= min(lo - 0.0024, lo2) - sole; return c

def strikes(sk, c):
    """Frame at which each foot lands."""
    P, _ = sk.fk(c.rot, c.hips); r = {}; con = contacts(sk, P, FPS, c.v)
    for s in 'LR': k = con[s]; on = [i for i in range(len(k)) if k[i] and not k[i - 1]]; r[s] = on[0] if on else int(np.argmin(P[:, I[f'{s}_Foot'], 1]))
    return r
def align(sk, c):
    """Starts the loop when the left foot lands and notes when the right one does."""
    c = c.roll(strikes(sk, c)['L']); c.meta['steps'] = [0.0, round(strikes(sk, c)['R'] / len(c), 3)]; return c

def mix(lower, upper, w=1.0, hips_follow=0.0):
    """Legs of one loop with the upper body of another, both starting on the left foot."""
    u = upper.resample(len(lower)); c = lower.copy()
    for b in UPPER: c.rot[:, I[b]] = slerp(lower.rot[:, I[b]], u.rot[:, I[b]], np.full(len(c), w))
    return c
def blend_part(a, b, bones, w):
    b = b.resample(len(a)); c = a.copy()
    for n in bones: c.rot[:, I[n]] = slerp(a.rot[:, I[n]], b.rot[:, I[n]], np.full(len(c), w))
    return c

# ---------------------------------------------------------------- posing by hand
class Pose:
    """One pose. Turns are in degrees; positive x pitches forward/down, positive y yaws right, positive z rolls left."""
    def __init__(self, sk, base=None, f=0):
        self.sk = sk; self.c = Clip(base.rot[f:f+1], base.hips[f:f+1]) if base else Clip(np.tile([0, 0, 0, 1.0], (1, NA, 1)), np.array([[0, sk.hip, 0]]))
    def hips(self, x=None, y=None, z=None):
        for i, v in enumerate((x, y, z)):
            if v is not None: self.c.hips[0, i] = v
        return self
    def turn(self, bone, x=0, y=0, z=0): self.c.turn(bone, euler(x, y, z)); return self
    def face(self, bone, x=0, y=0, z=0):
        """Sets a bone's absolute facing; what hangs off it comes along."""
        q = euler(x, y, z); return self._to(bone, q)
    def _to(self, bone, q): self.c.turn(bone, qmul(q, qinv(self.c.rot[0, I[bone]]))); return self
    def hand(self, s, x, y, z, pole=None, aim=None, palm=None):
        """Wrist target in model space; pole = elbow side; aim = finger direction, palm = palm normal."""
        P, _ = self.sk.fk(self.c.rot, self.c.hips); k = [I[f'{s}_Hand']]; keep = self.c.rot[:, k].copy(); old = self.c.rot[0, I[f'{s}_Forearm']].copy(); sg = -1 if s == 'L' else 1
        pole = pole if pole is not None else (P[0, I[f'{s}_UpperArm']] + [0.35 * sg, -0.35, -0.25]); two_bone(self.sk, s, P, self.c.rot, np.array([[x, y, z]], float), np.array([pole], float), 'arm')
        self.c.rot[:, k] = qmul(qmul(self.c.rot[0, I[f'{s}_Forearm']], qinv(old)), keep)
        if aim is not None:
            cf = ref_frames(self.sk)[f'{s}_Hand']; q = m2q(frame(np.array(aim, float), -np.array(palm if palm is not None else [0, -1, 0], float)) @ cf.T); self.c.rot[:, k] = q
            f = self.c.rot[0, I[f'{s}_Forearm']]; P, _ = self.sk.fk(self.c.rot, self.c.hips); ax = norm(P[0, I[f'{s}_Hand']] - P[0, I[f'{s}_Forearm']]); rel = qmul(q, qinv(f)); tw = np.append(ax * np.dot(rel[:3], ax), rel[3]); tw = norm(tw); self.c.rot[:, I[f'{s}_Forearm']] = qmul(slerp(np.array([0, 0, 0, 1.0]), tw, 0.5), f)
        return self
    def foot(self, s, x, y, z, pole=None, x_=0, y_=0, z_=0, toe=0):
        """Ankle target; x_/y_/z_ = foot pitch (toes down +), yaw, roll; toe = extra toe bend up."""
        P, _ = self.sk.fk(self.c.rot, self.c.hips); two_bone(self.sk, s, P, self.c.rot, np.array([[x, y, z]], float), None if pole is None else np.array([pole], float)); q = euler(x_, y_, z_); self.c.rot[0, I[f'{s}_Foot']] = q; self.c.rot[0, I[f'{s}_Toe']] = qmul(q, qx(-toe)); return self
def keys(poses, times, frames, loop=False, ease=True, **meta):
    """Clip through poses at the given times (0..1), Catmull-Rom in time so motion does not stop at each key."""
    R = np.array([p.c.rot[0] for p in poses]); H = np.array([p.c.hips[0] for p in poses]); t = np.array(times, float); n = len(t)
    if loop: R = np.concatenate([R[-1:], R, R[:2]]); H = np.concatenate([H[-1:], H, H[:2]]); t = np.concatenate([[t[-1] - 1], t, [1 + t[0], 1 + t[1]]])
    else: R = np.concatenate([R[:1], R, R[-1:]]); H = np.concatenate([H[:1], H, H[-1:]]); t = np.concatenate([[t[0] - 0.1], t, [t[-1] + 0.1]])
    for i in range(1, len(R)): s = np.sign(np.sum(R[i] * R[i-1], -1, keepdims=True)); s[s == 0] = 1; R[i] *= s
    X = np.concatenate([R.reshape(len(R), -1), H], 1); u = np.arange(frames) / (frames if loop else frames - 1); out = []
    for v in u:
        i = int(np.clip(np.searchsorted(t, v, 'right') - 1, 1, len(t) - 3)); h = t[i+1] - t[i]; s = np.clip((v - t[i]) / h, 0, 1); m0 = (X[i+1] - X[i-1]) / (t[i+1] - t[i-1]) * h; m1 = (X[i+2] - X[i]) / (t[i+2] - t[i]) * h
        lim = np.abs(X[i+1] - X[i]) * 3 + 1e-6; m0, m1 = np.clip(m0, -lim, lim), np.clip(m1, -lim, lim); out.append((2*s**3 - 3*s**2 + 1) * X[i] + (s**3 - 2*s**2 + s) * m0 + (-2*s**3 + 3*s**2) * X[i+1] + (s**3 - s**2) * m1)
    out = np.array(out); return Clip(norm(out[:, :-3].reshape(frames, -1, 4)), out[:, -3:], loop=loop, **meta)
def life(c, seed, amp=1.0, bones=('Spine1', 'Spine2', 'Neck', 'Head', 'L_UpperArm', 'R_UpperArm', 'L_Forearm', 'R_Forearm')):
    """Small looping drift so held poses breathe and twitch."""
    r = np.random.default_rng(seed); t = np.arange(len(c)) / len(c) * 2 * np.pi
    for b in bones:
        e = [sum(np.sin(t * k + r.uniform(0, 6.28)) * r.uniform(.4, 1) / k for k in (1, 2, 3)) * amp for _ in range(3)]; c.turn(b, qmul(qx(e[0]), qmul(qy(e[1]), qz(e[2]))))
    return c
