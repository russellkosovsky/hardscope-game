"""Arms posed by hand, for what no take shows. The wrist goes along a path drawn in the player's picture, elbow and upper arm follow it, the fingers come from the author's own poses.
Path keys: seconds -> (right, up, forward in centimetres from the eye, yaw, pitch, roll in degrees). The fingers point to yaw (+ right) and pitch (+ up); roll 0 = palm down, 90 = thumb up, 180 = palm up."""
import numpy as np
import arms, takes
from scene import quat, mat

unit = arms.unit
def space(v): v = np.asarray(v, float); return np.stack([-v[..., 0], -v[..., 2], v[..., 1]], -1)              # right, up, forward to the author's axes
def _mat(p, r): m = np.zeros(p.shape[:-1] + (4, 4)); m[..., :3, :3] = r; m[..., :3, 3] = p; m[..., 3, 3] = 1; return m
def _about(axis, angle):
    """Rotation matrices about one axis per sample."""
    x, y, z = np.moveaxis(axis, -1, 0); c, s = np.cos(angle), np.sin(angle); k = 1 - c
    return np.stack([c + x * x * k, x * y * k - z * s, x * z * k + y * s, y * x * k + z * s, c + y * y * k, y * z * k - x * s, z * x * k - y * s, z * y * k + x * s, c + z * z * k], -1).reshape(axis.shape[:-1] + (3, 3))
def curve(keys, n, fps=60):
    """n samples of a smooth curve through the keys. It never overshoots a key and is level at both ends."""
    at = sorted(keys); return takes._through(np.arange(n) / fps, np.array(at, float), np.array([np.atleast_1d(keys[k]) for k in at], float))

class Eye:
    """The hip camera: author's points to the player's picture and back."""
    def __init__(s, cam):
        s.at = np.array(cam[:3], float); p, y = np.radians(cam[3]), np.radians(cam[4]); cp, sp, cy, sy = np.cos(p), np.sin(p), np.cos(y), np.sin(y)
        s.turn = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]])
    def out(s, v): return space(np.asarray(v, float) @ s.turn.T)                                              # a direction in the picture, in the author's axes
    def point(s, cm): return s.out(np.asarray(cm, float) * 0.01) + s.at
    def seen(s, p): v = np.asarray(p, float) - s.at; return np.stack([-v[..., 0], v[..., 2], -v[..., 1]], -1) @ s.turn * 100      # an author's point: right, up, forward in centimetres

def blank(t, frame, seconds):
    """A clip that stands still. Its source frames are seconds, so moments of hand-made clips are given in seconds too."""
    n = int(round(seconds * 60)) + 1; c = t.hold(frame, n - 1); c.src = np.arange(n) / 60; return c

def _set(c, w, bone, m):
    p = c.take.parent[bone]; l = np.linalg.inv(w[p]) @ m if p else m; i = c.take.index[bone]; c.p[:, i] = l[:, :3, 3]; c.q[:, i] = quat(l[:, :3, :3]); w[bone] = m

def fingers(c, side, frames, blend=None):
    """The fingers of these source frames, blended with one weight per sample and frame. A frame can also be a dictionary finger -> frame."""
    t = c.take; blend = np.ones((len(c), 1)) if blend is None else blend
    for b in t.bones:
        if not b.startswith(side + '_') or b in (side + '_arm', side + '_elbow', side + '_wrist'): continue
        i = t.index[b]; name = b[2:].rstrip('123'); q = 0; p = 0; first = None
        for k, f in enumerate(frames):
            z = t.at(np.array([float(f.get(name, f['*']) if isinstance(f, dict) else f)])); a = z.q[0, i]; first = a if first is None else first; a = -a if a @ first < 0 else a; q = q + blend[:, k:k + 1] * a; p = p + blend[:, k:k + 1] * z.p[0, i]
        c.q[:, i] = q / np.linalg.norm(q, axis=1, keepdims=True); c.p[:, i] = p / blend.sum(1, keepdims=True)
    return c

def frame_of(eye, v, side):
    """Along the fingers and across the hand (little finger to first finger), in the author's axes."""
    y, p, r = np.radians(v[:, 3]), np.radians(v[:, 4]), np.radians(v[:, 5]); o = np.zeros_like(y); k = 1 if side == 'L' else -1
    along = np.stack([np.sin(y) * np.cos(p), np.sin(p), np.cos(y) * np.cos(p)], -1); inward = np.stack([np.cos(y), o, -np.sin(y)], -1) * k; up = np.stack([-np.sin(y) * np.sin(p), np.cos(p), -np.cos(y) * np.sin(p)], -1)
    return eye.out(along), eye.out(np.cos(r)[:, None] * inward + np.sin(r)[:, None] * up)

def reach(c, side, wrist, shoulder, pole, ref, share=0.55):
    """Puts the wrist where it is told (one matrix per sample) and lets the arm follow: two bones, the elbow points to pole (a direction), the shoulder gives when the arm is too short. ref: source frame whose elbow and sleeve look natural. share: how much of the wrist's roll the forearm takes."""
    t = c.take; A, B, C = (f'{side}_{b}' for b in ('arm', 'elbow', 'wrist')); r = takes.world_of(t.at(np.array([float(ref)]))); a, b, w = r[A][0], r[B][0], r[C][0]
    l1, l2 = np.linalg.norm(b[:3, 3] - a[:3, 3]), np.linalg.norm(w[:3, 3] - b[:3, 3]); W = wrist[:, :3, 3]; S = np.broadcast_to(np.asarray(shoulder, float), W.shape).copy(); d = W - S; n = np.linalg.norm(d, axis=1, keepdims=True); d = d / n; most = (l1 + l2) * 0.985; S = np.where(n > most, W - d * most, S); n = np.minimum(n, most)
    e = (l1 ** 2 - l2 ** 2 + n ** 2) / (2 * n); h = np.sqrt(np.maximum(l1 ** 2 - e ** 2, 1e-9)); pole = np.broadcast_to(np.asarray(pole, float), W.shape); out = unit(pole - d * (pole * d).sum(1, keepdims=True)); E = S + d * e + out * h
    def fr(x, hinge): return np.stack([x, np.cross(hinge, x), hinge], -1)
    x1, x2 = unit(b[:3, 3] - a[:3, 3]), unit(w[:3, 3] - b[:3, 3]); hr = unit(np.cross(x1, x2)); X1, X2 = unit(E - S), unit(W - E); H = unit(np.cross(X1, X2))
    RA = fr(X1, H) @ fr(x1, hr).T @ a[:3, :3]; RB = fr(X2, H) @ fr(x2, hr).T @ b[:3, :3]; carried = RB @ b[:3, :3].T @ w[:3, :3]; off = quat(wrist[:, :3, :3] @ np.swapaxes(carried, 1, 2)); twist = 2 * np.arctan2((off[:, 1:] * X2).sum(1), off[:, 0]); twist = np.unwrap((twist + np.pi) % (2 * np.pi) - np.pi)
    RB = _about(X2, twist * share) @ RB; W4 = takes.world_of(c); _set(c, W4, A, _mat(S, RA)); _set(c, W4, B, _mat(E, RB)); _set(c, W4, C, wrist); c.twist = np.degrees(twist); return c

def rest_frame(t, side, frame):
    """The wrist bone's own turn against the hand's frame (along, across), read off a source frame."""
    w = takes.world_of(t.at(np.array([float(frame)]))); P = lambda b: w[f'{side}_{b}'][0][:3, 3]; along = unit(P('middle1') - P('wrist')); across = P('point1') - P('pink1'); across = unit(across - along * (across @ along))
    return np.stack([along, np.cross(across, along), across], 1).T @ w[f'{side}_wrist'][0][:3, :3]

def path(c, side, eye, keys, shoulder, pole, ref, share=0.55, grip=0):
    """The whole arm along a path. shoulder in centimetres as the keys, pole a direction in the picture. grip: centimetres from the wrist to the point the keys mean (0 = the wrist, 8 = the middle of the palm)."""
    v = curve(keys, len(c)) if isinstance(keys, dict) else keys; along, across = frame_of(eye, v, side); r = np.stack([along, np.cross(across, along), across], -1) @ rest_frame(c.take, side, ref); p = eye.point(v[:, :3]) - along * grip * 0.01
    sh = curve(shoulder, len(c)) if isinstance(shoulder, dict) else np.asarray(shoulder, float); return reach(c, side, _mat(p, r), eye.point(sh), eye.out(pole), ref, share)

def park(c, side):
    """Takes an arm out of the picture for good."""
    i = c.take.index[side + '_arm']; c.p[:, i] = (0, 0.6, -0.9); return c

def lies(c, part, by, place):
    """A thing without a parent goes with a hand. place: its matrix in the wrist's own space."""
    w = takes.world_of(c); _set(c, w, part, w[by] @ place); return c

def hinges(r, side):
    """For each finger joint the axis it bends about, in the joint's own space, kept with the take as take.hinge. Called while the rig is still at hand."""
    f, _ = arms._frames(r, side); return {b: m[:, 2] for b, m in f.items() if b[-1] in '123'}

def curl(c, side, degrees, weight=None):
    """Bends fingers further: finger -> degrees for its three joints, + closes the hand. weight: one number per sample."""
    k = np.ones(len(c)) if weight is None else weight
    for name, d in degrees.items():
        for j, a in enumerate(d):
            b = f'{side}_{name}{j + 1}'; i = c.take.index[b]; x = np.radians(-a if side == 'L' else a) * k / 2; ax = c.take.hinge[b]; c.q[:, i] = takes._mul(c.q[:, i], np.concatenate([np.cos(x)[:, None], np.sin(x)[:, None] * ax], 1))
    return c

def driven(t, seconds, frames, eye, side='R', wrist=None, turn=None, also=(), soft=1.0):
    """The author's poses in a new time and place. frames: seconds -> source frame, wrist: seconds -> right, up, forward (centimetres from the eye), turn: seconds -> pitch, yaw, roll about the wrist on top. also: what goes with the arm."""
    n = int(round(seconds * 60)) + 1; c = t.at(curve(frames, n)[:, 0]).soften(soft); w = takes.world_of(c); at = w[f'{side}_wrist'][:, :3, 3]; to = eye.point(curve(wrist, n)) if wrist else at
    r = takes._turn(curve(turn, n)) if turn else np.broadcast_to(np.eye(3), (n, 3, 3)); m = _mat(to - np.einsum('nij,nj->ni', r, at), r); c.moved(m, w, [f'{side}_arm', *also]); c.src = np.arange(n) / 60; return c
