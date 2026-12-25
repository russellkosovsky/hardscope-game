"""Turns the author's one long 30 fps take into separate, clean 60 fps clips. A Clip is a stack of whole-rig poses that remembers which source frame each came from."""
import numpy as np
from scene import quat, mat

RATE = 2                                             # output samples per source frame (30 -> 60 fps)

def _nlerp(a, b, t):
    b = np.where((a * b).sum(-1, keepdims=True) < 0, -b, b); q = a + (b - a) * t; return q / np.linalg.norm(q, axis=-1, keepdims=True)
def _mul(a, b):
    w, x, y, z = np.moveaxis(a, -1, 0); W, X, Y, Z = np.moveaxis(b, -1, 0)
    return np.stack([w * W - x * X - y * Y - z * Z, w * X + x * W + y * Z - z * Y, w * Y - x * Z + y * W + z * X, w * Z + x * Y - y * X + z * W], -1)
def _inv(a): return a * np.array([1, -1, -1, -1.0])
def smooth(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def _through(x, xs, ys):
    """A curve through the points that never overshoots them, level at both ends and beyond."""
    h = np.diff(xs)[:, None]; d = np.diff(ys, axis=0) / h; g = np.zeros_like(ys); a, b = d[:-1], d[1:]; same = a * b > 0; g[1:-1][same] = (2 * a * b)[same] / (a + b)[same]
    i = np.clip(np.searchsorted(xs, x, side='right') - 1, 0, len(xs) - 2); t = np.clip((x - xs[i])[:, None] / h[i], 0, 1); u = 1 - t
    return ys[i] * u * u * (1 + 2 * t) + ys[i + 1] * t * t * (3 - 2 * t) + h[i] * (g[i] * t * u * u - g[i + 1] * t * t * u)
def _turn(e):
    """Pitch, yaw, roll in degrees as Unity counts them, seen from the grip, to rotation matrices in our axes."""
    (cx, cy, cz), (sx, sy, sz) = np.cos(np.radians(e)).T, np.sin(np.radians(e)).T; o, i = np.zeros(len(e)), np.ones(len(e)); m = lambda *v: np.stack(v, -1).reshape(-1, 3, 3); axes = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]])
    return axes.T @ (m(cy, o, sy, o, i, o, -sy, o, cy) @ m(i, o, o, o, cx, -sx, o, sx, cx) @ m(cz, -sz, o, sz, cz, o, o, o, i)) @ axes

class Clip:
    """p: (samples, bones, 3) local positions, q: (samples, bones, 4) local rotations, src: source frame of each sample."""
    def __init__(s, take, p, q, src): s.take, s.p, s.q, s.src = take, p, q, src
    def __len__(s): return len(s.p)
    @property
    def seconds(s): return (len(s) - 1) / 60
    def then(s, o, ease=0):
        """Appends another clip. ease = samples over which the jump between the two poses melts away (0 = they already match)."""
        p, q = o.p.copy(), o.q.copy()
        if ease:
            dp = s.p[-1] - p[0]; q0 = q[0]; last = np.where((s.q[-1] * q0).sum(-1, keepdims=True) < 0, -s.q[-1], s.q[-1]); dq = _mul(last, _inv(q0)); one = np.zeros_like(dq); one[..., 0] = 1
            for i in range(min(ease, len(p))):
                k = 1 - smooth(i / ease); p[i] += dp * k; q[i] = _mul(_nlerp(one, dq, k), q[i])
        return Clip(s.take, np.concatenate([s.p, p[1:]]), np.concatenate([s.q, q[1:]]), np.concatenate([s.src, o.src[1:]]))
    def only(s, a, b):
        """Keeps the samples between two source frames. Cut wider and soften first: then the ends are as smooth as the middle, and a stretch the author repeats exactly still loops without a seam."""
        m = (s.src > a - 1e-6) & (s.src < b + 1e-6); return Clip(s.take, s.p[m], s.q[m], s.src[m])
    def into(s, o, ease):
        """Bends the last samples so that the clip ends on another one's first pose."""
        n = len(s); dp = o.p[0] - s.p[-1]; a = np.where((o.q[0] * s.q[-1]).sum(-1, keepdims=True) < 0, -o.q[0], o.q[0]); dq = _mul(a, _inv(s.q[-1])); one = np.zeros_like(dq); one[..., 0] = 1
        for i in range(max(0, n - ease), n): k = smooth((i - (n - ease) + 1) / ease); s.p[i] += dp * k; s.q[i] = _mul(_nlerp(one, dq, k), s.q[i])
        return s
    def lock(s, parts, frame, until=None, start=None):
        """Holds gun parts where they are at a source frame, for samples whose source frame lies in [start, until]."""
        m = np.ones(len(s), bool)
        if until is not None: m &= s.src <= until
        if start is not None: m &= s.src >= start
        c = s.take.at(np.array([float(frame)]))
        for part in parts: b = s.take.index[part]; s.p[m, b] = c.p[0, b]; s.q[m, b] = c.q[0, b]
        return s
    def pace(s, points, floor=8, arrive=1):
        """The same motion in the same time at an even speed: the author's dashes get time from his pauses. points: (bone, point in it) to watch, the fastest of them counts. floor: millimetres a source frame costs in any case, so that pauses stay pauses. arrive: 2 = quick at first, then slower and slower until it is there."""
        w = world_of(s); v = np.max([np.linalg.norm(np.diff(np.einsum('nij,j->ni', w[b], np.append(p, 1.0))[:, :3], axis=0), axis=1) for b, p in points], 0) * 1000 + floor / RATE
        n = len(s); t = np.append(0, np.cumsum(v)); x = np.interp(t[-1] * (1 - (1 - np.linspace(0, 1, n)) ** arrive), t, np.arange(n)); i = np.minimum(x.astype(int), n - 2); k = (x - i)[:, None, None]; q = np.where((s.q[i] * s.q[i + 1]).sum(-1, keepdims=True) < 0, -s.q[i + 1], s.q[i + 1])
        return Clip(s.take, s.p[i] * (1 - k) + s.p[i + 1] * k, _nlerp(s.q[i], q, k), np.interp(x, np.arange(n), s.src))
    def held(s, part, hand, a, b):
        """After soften(but=[part]): the part rides with the softened hand as it did with the author's, and from source frame a to b passes over to the gun, where it stays."""
        raw = world_of(s.take.at(s.src)); now = world_of(s); i, up = s.take.index[part], s.take.parent[part]; x, y = (now[h] @ np.linalg.inv(raw[h]) @ raw[part] for h in (hand, up)); k = smooth((s.src - a) / (b - a))[:, None]
        m = np.linalg.inv(now[up]); s.p[:, i] = (m @ x)[:, :3, 3] * (1 - k) + (m @ y)[:, :3, 3] * k; s.q[:, i] = _nlerp(quat((m @ x)[:, :3, :3]), quat((m @ y)[:, :3, :3]), k); return s
    def close(s, samples):
        """Bends the last samples back to the first pose so the clip loops."""
        n = len(s)
        for i in range(max(1, n - samples), n):
            k = smooth((i - (n - samples) + 1) / samples); s.p[i] += (s.p[0] - s.p[i]) * k; s.q[i] = _nlerp(s.q[i], s.q[0], k)
        s.p[-1], s.q[-1] = s.p[0], s.q[0]; return s
    def early(s, n):
        """Leaves out the first n samples, in which nothing is in the picture yet, and stands still for as long at the end: what one sees moves exactly as before, only earlier."""
        k = np.minimum(np.arange(n, len(s) + n), len(s) - 1); return Clip(s.take, s.p[k], s.q[k], s.src[k])
    def rise(s, metres, samples):
        """Brings the whole rig up from below over the first samples."""
        top = [i for i, b in enumerate(s.take.bones) if not s.take.parent[b]]
        for i in range(min(samples, len(s))): s.p[i, top, 2] -= metres * (1 - i / samples) ** 2
        return s
    def sink(s, metres, samples):
        """Lowers the whole rig out of sight over the last samples."""
        top = [i for i, b in enumerate(s.take.bones) if not s.take.parent[b]]; n = len(s)
        for i in range(max(0, n - samples), n): s.p[i, top, 2] -= metres * ((i - (n - samples) + 1) / samples) ** 2
        return s
    def carry(s, keys, bones=None, about=(0, 0, 0), clock=False):
        """Moves the whole rig, or some bones and what hangs on them, on top of the author's motion, to bring the work into the picture.
        keys: source frame (clock: second of the clip) -> (right, up, forward in centimetres, pitch, yaw, roll in degrees as in Unity), a smooth curve through them, level at the ends. about: what it turns around, a bone or a point in the gun's own space."""
        at = sorted(keys); v = _through(np.arange(len(s)) / 60 if clock else s.src, np.array(at, float), np.array([keys[k] for k in at], float)); m = np.zeros((len(s), 4, 4)); m[:, 3, 3] = 1
        r = m[:, :3, :3] = _turn(v[:, 3:]); w = world_of(s); a = w[about][:, :3, 3] if isinstance(about, str) else np.full((len(s), 3), about, float)
        m[:, :3, 3] = v[:, [0, 2, 1]] * (-0.01, -0.01, 0.01) + a - np.einsum('nij,nj->ni', r, a)
        return s.moved(m, w, bones)
    def moved(s, m, w, bones=None):
        """Puts the whole rig, or some bones and what hangs on them, somewhere else: m = one matrix per sample, w = world_of(s)."""
        for b in bones or [b for b in s.take.bones if not s.take.parent[b]]:
            p = s.take.parent[b]; x = m @ w[b]; x = np.linalg.inv(w[p]) @ x if p else x; i = s.take.index[b]; s.p[:, i] = x[:, :3, 3]; s.q[:, i] = quat(x[:, :3, :3])
        return s
    def calm(s, move, turn, rest=None, part='gun_base'):
        """The gun takes only a share of the author's way (move) and turning (turn), the hands go along and keep their hold. Shares of what? Of his detours from the straight way between first and last pose, or, with rest, of all that leads away from the pose at that source frame."""
        w = world_of(s); g = w[part]; k = smooth(np.linspace(0, 1, len(s)))[:, None]; q = quat(g[:, :3, :3])
        if rest is None: p0, q0 = g[0, :3, 3] * (1 - k) + g[-1, :3, 3] * k, _nlerp(np.broadcast_to(q[0], q.shape), q[-1], k)
        else: r = world_of(s.take.at(np.array([float(rest)])))[part][0]; p0, q0 = np.broadcast_to(r[:3, 3], (len(s), 3)), np.broadcast_to(quat(r[None, :3, :3]), q.shape)
        one = np.zeros_like(q); one[:, 0] = 1; m = np.zeros((len(s), 4, 4)); m[:, 3, 3] = 1; m[:, :3, 3] = p0 + (g[:, :3, 3] - p0) * move; m[:, :3, :3] = mat(_mul(_nlerp(one, _mul(q, _inv(q0)), turn), q0))
        return s.moved(m @ np.linalg.inv(g), w)
    def graft(s, o, arm, part, parts, keys):
        """Takes one arm's work, and the gun parts it moves, from another clip of the same length, sitting on the gun as it does there. keys: second -> how much of the arm, 0 to 1."""
        i = s.take.index; mine, his = world_of(s), world_of(o); at = sorted(keys); k = _through(np.arange(len(s)) / 60, np.array(at, float), np.array([[keys[x]] for x in at], float)); below = lambda b: b == arm or bool(s.take.parent[b]) and below(s.take.parent[b])
        m = mine[part] @ np.linalg.inv(his[part]) @ his[arm]; p, q = o.p.copy(), o.q.copy(); p[:, i[arm]] = m[:, :3, 3]; q[:, i[arm]] = quat(m[:, :3, :3])
        for b in s.take.bones:
            if below(b): s.p[:, i[b]] += (p[:, i[b]] - s.p[:, i[b]]) * k; s.q[:, i[b]] = _nlerp(s.q[:, i[b]], q[:, i[b]], k)
            elif b in parts: s.p[:, i[b]], s.q[:, i[b]] = p[:, i[b]], q[:, i[b]]
        return s
    def mark(s, **seconds):
        """Names moments by the clip's own clock, for work that the source frames no longer tell apart."""
        s.marks = seconds; return s
    def soften(s, sigma, bones=None, but=(), loop=False):
        """Gaussian in time (samples). Rounds the author's straight-line motion; the ends stay put. but: parts that jump out of sight on purpose, left as they are. loop: the last pose is the first one again, smooth across it."""
        if sigma <= 0 or len(s) < 5: return s
        r = int(np.ceil(sigma * 3)); k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2); k /= k.sum(); sel = np.array([s.take.index[b] for b in (s.take.bones if bones is None else bones) if b not in but])
        q = s.q[:, sel].copy()
        for i in range(1, len(q)): q[i] = np.where((q[i] * q[i - 1]).sum(-1, keepdims=True) < 0, -q[i], q[i])
        def run(a):                                  # odd reflection at both ends keeps the first and last pose exact
            if loop: pad = np.concatenate([a[-r - 1:-1], a, a[1:r + 1]]); return np.stack([(pad[i:i + 2 * r + 1] * k.reshape((-1,) + (1,) * (a.ndim - 1))).sum(0) for i in range(len(a))])
            pad = np.concatenate([2 * a[0] - a[r:0:-1], a, 2 * a[-1] - a[-2:-r - 2:-1]]) if len(a) > r + 1 else np.concatenate([np.repeat(a[:1], r, 0), a, np.repeat(a[-1:], r, 0)])
            return np.stack([(pad[i:i + 2 * r + 1] * k.reshape((-1,) + (1,) * (a.ndim - 1))).sum(0) for i in range(len(a))])
        s.p[:, sel] = run(s.p[:, sel]); q = run(q); s.q[:, sel] = q / np.linalg.norm(q, axis=-1, keepdims=True); return s
    def time_of(s, frame):
        """Seconds at which the clip first reaches a source frame."""
        d = np.abs(s.src - frame); return float(np.argmin(d)) / 60

class Take:
    def __init__(s, bones, parent, world):
        s.bones, s.parent = bones, parent; s.index = {b: i for i, b in enumerate(bones)}; n = len(world[bones[0]]); s.last = n - 1
        s.p = np.empty((n, len(bones), 3)); s.q = np.empty((n, len(bones), 4))
        for i, b in enumerate(bones):
            m = world[b] if not parent[b] else np.linalg.inv(world[parent[b]]) @ world[b]; s.p[:, i] = m[:, :3, 3]; s.q[:, i] = quat(m[:, :3, :3])
        for f in range(1, n): s.q[f] = np.where((s.q[f] * s.q[f - 1]).sum(-1, keepdims=True) < 0, -s.q[f], s.q[f])
    def at(s, frames):
        f = np.clip(np.asarray(frames, float), 0, s.last); a = np.minimum(np.floor(f).astype(int), s.last - 1); t = (f - a)[:, None, None]
        return Clip(s, s.p[a] * (1 - t) + s.p[a + 1] * t, _nlerp(s.q[a], s.q[a + 1], t), f)
    def cut(s, a, b, speed=1.0):
        n = max(1, int(round(abs(b - a) * RATE / speed))); return s.at(np.linspace(a, b, n + 1))
    def timed(s, keys):
        """The author's motion at a pace of our own. keys: second -> source frame; it runs smoothly from one to the next and rests where two are the same."""
        at = sorted(keys); return s.at(_through(np.arange(int(round(at[-1] * 60)) + 1) / 60, np.array(at, float), np.array([[keys[x]] for x in at], float))[:, 0])
    def eased(s, a, b, seconds, power=2.0):
        """a -> b in the given time, arriving gently (used to raise a weapon)."""
        n = int(round(seconds * 60)); t = np.linspace(0, 1, n + 1); return s.at(a + (b - a) * (1 - (1 - t) ** power))
    def hold(s, frame, samples): return s.at(np.full(samples + 1, float(frame)))
    def idle(s, a, b, seconds, amount=1.0, base=0):
        """The author's short ambient loop, slower and calmer, centred so that it starts and ends exactly on the base pose."""
        n = int(round(seconds * 60)); c = s.at(np.linspace(a, b, n + 1)); z = s.at(np.array([float(base)])); w = np.minimum(1, np.minimum(np.arange(n + 1), np.arange(n, -1, -1)) / 12.0); k = amount * smooth(w)[:, None, None]
        c.p = z.p + (c.p - z.p) * k; c.q = _nlerp(np.broadcast_to(z.q, c.q.shape), c.q, k); return c

def world_of(clip):
    """Local poses back to one world matrix per bone."""
    t = clip.take; out = {}
    for i, b in enumerate(t.bones):
        m = np.zeros((len(clip), 4, 4)); m[:, :3, :3] = mat(clip.q[:, i]); m[:, :3, 3] = clip.p[:, i]; m[:, 3, 3] = 1; out[b] = out[t.parent[b]] @ m if t.parent[b] else m
    return out
