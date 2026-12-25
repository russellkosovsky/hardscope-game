"""Walks and runs from captured strides: brings one stride of real motion to another speed the way people do it (shorter contact, longer flight, quicker steps) instead of stretching the picture,
and then lays every standing foot on the ground: it rolls from heel to ball and does not slip by a millimetre. All clips have the middle of the left foot's stand at the same point of the cycle (MID), the right one's half a cycle later, so that any two can be blended."""
import os, numpy as np
from motion import *

N, MID, RATE = 240, 0.15, 60          # working samples a stride; middle of the left stance; frames a second of the finished clips
SPINE = (('Spine', 0.35), ('Spine1', 0.7), ('Spine2', 1.0))

# ---------------------------------------------------------------- one stride as a smooth closed curve
def captured(data, name):
    """A Rocketbox movement (sampled by sample_fbx.py) on our skeleton, which is Rocketbox's own: turns are counted from the bind pose of its avatar (biped_bind.npz). Returns the clip as it was captured and its frames a second."""
    d = np.load(f'{data}/{name}.npz'); names = [str(x) for x in d['names']]; bones = {v: k for k, v in rocketbox_map().items() if k in names and k not in ('Bip01 MBottomLip', 'Bip01 MTongue', 'Bip01 LMouthBottom', 'Bip01 RMouthBottom')}; bind = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'biped_bind.npz')); r = np.zeros((len(d['pos']), NA, 4)); r[..., 3] = 1
    for b in BODY:
        if b not in bones: r[:, I[b]] = r[:, PARENTS[I[b]]]; continue
        r[:, I[b]] = unflip(m2q(d['rot'][:, names.index(bones[b])] @ bind[b].T))
    return Clip(r, d['pos'][:, names.index('Bip01 Pelvis')]), float(d['fps'])
def rocketbox(data, name):
    """One captured stride as a smooth closed curve, and how many seconds it takes."""
    c, fps = captured(data, name); c = closed(c); return curve(c), len(c) / fps
def closed(c):
    """Spreads what is missing between the last frame and the first over the whole stride. c has one frame more than the loop (its end is its beginning again)."""
    L = len(c) - 1; w = np.arange(L + 1) / L; r = c.rot.copy(); h = c.hips.copy(); h += (h[0] - h[-1]) * [0, 1, 0] * w[:, None]
    for b in range(r.shape[1]):
        d = qmul(r[0, b], qinv(r[-1, b])); r[:, b] = qmul(slerp(np.array([0, 0, 0, 1.0]), d, w), r[:, b])
    mv = (h[-1] - h[0]) * [1, 0, 1]; h = h - mv * w[:, None]; h = h[:L] - h[:L].mean(0) * [1, 0, 1]; return Clip(r[:L], h, mv)      # v: metres a stride for now
def dense(x, n=N, keep=None):
    """Periodic samples through the given ones, as a sum of sines; keep: only so many, the rest is noise."""
    F = np.fft.rfft(x, axis=0); L = len(x); k = min(len(F) - (L % 2 == 0), (keep or 99) + 1); G = np.zeros((n // 2 + 1,) + x.shape[1:], complex); G[:k] = F[:k]; return np.fft.irfft(G, n, axis=0) * n / L
def at(x, phase, quat=False):
    """Values of a periodic curve at any phases (0..1)."""
    n = len(x); t = np.mod(phase, 1) * n; i = np.floor(t).astype(int) % n; f = (t - np.floor(t)).reshape((-1,) + (1,) * (x.ndim - 1)); a, b = x[i], x[(i + 1) % n]
    if quat: b = np.where(np.sum(a * b, -1, keepdims=True) < 0, -b, b); return norm(a * (1 - f) + b * f)
    return a * (1 - f) + b * f
def curve(c, keep=9):
    """Clip (loop) -> the same with N samples a stride."""
    r = np.array([unflip(c.rot[:, b]) for b in range(NA)]).transpose(1, 0, 2); out = np.zeros((N, NA, 4))
    for b in range(NA):
        q = r[:, b]
        if np.dot(q[0], q[-1]) < 0: q = np.concatenate([q, -q]); out[:, b] = norm(dense(q, 2 * N, keep * 2)[:N])      # comes round with the other sign
        else: out[:, b] = norm(dense(q, N, keep))
    return Clip(out, dense(c.hips, N, keep), c.v, True, **c.meta)

# ---------------------------------------------------------------- feet
def soles(sk, P, R, s):
    """Heel and ball of the foot on the floor side."""
    f, t = I[f'{s}_Foot'], I[f'{s}_Toe']; return P[:, f] + qrot(R[:, f], [0, -sk.p[f, 1], -0.055]), P[:, t] + qrot(R[:, t], [0, -sk.p[t, 1], 0])
def stance(sk, c, T, s, height=0.025, slack=0.3):
    """Phase at which a foot begins and ends to carry him: low, and at rest over the ground (c.v = metres a stride)."""
    P, R = sk.fk(c.rot, c.hips); h, b = soles(sk, P, R, s); low = np.minimum(h[:, 1], b[:, 1]); low = low - np.percentile(low, 4); n = len(low); on = np.zeros(n, bool)
    for p in (h, b): g = (np.roll(p, -1, 0) - np.roll(p, 1, 0)) * n / 2 + c.v; on |= (p[:, 1] - min(h[:, 1].min(), b[:, 1].min()) < height + 0.012) & (np.linalg.norm(g[:, [0, 2]], axis=1) < slack * np.linalg.norm(c.v))
    on &= low < height; best = (0, 0); i = 0; d = np.concatenate([on, on])
    while i < n:
        if d[i]:
            j = i
            while j < 2 * n and d[j]: j += 1
            if j - i > best[1] - best[0]: best = (i, j)
            i = j
        i += 1
    return best[0] / n, best[1] / n
def pushes(sk, c, s, edge=0.1):
    """The same for slow, dragging or skipping steps: from where the foot is furthest ahead to where it is furthest behind, less a little at both ends."""
    P, _ = sk.fk(c.rot, c.hips); x = low_pass((P[:, I[f'{s}_Foot']] - P[:, I['Hips']]) @ norm(c.v), 4); a = int(np.argmax(x)); b = int(np.argmin(x)); L = (b - a) % N; e = edge * L; return (a + e) / N, (a + L - e) / N
def symmetric(sk, c, T):
    """Mean of the stride and its mirror image half a stride on: no limp, and half the noise. Both feet stand exactly half a stride apart afterwards."""
    a, b = (sum(stance(sk, c, T, s)) / 2 for s in 'LR'); late = (b - a) % 1 - 0.5; ph = np.arange(N) / N; u = ph + late * (1 - np.cos(2 * np.pi * (ph - a))) / 2
    r = np.stack([at(c.rot[:, k], u, True) for k in range(NA)], 1); h = at(c.hips, u); m = Clip(r, h, c.v).mirror().roll(N // 2)
    return Clip(np.stack([slerp(r[:, k], m.rot[:, k], np.full(N, 0.5)) for k in range(NA)], 1), (h + m.hips) / 2, (c.v + m.v) / 2, True, **c.meta), late

def warp_phase(d0, d1):
    """New phase (0 = middle of the stand) -> old phase. The stand is stretched evenly, the swing takes what is left and meets it without a jerk."""
    def f(u):
        u = np.mod(u + 0.5, 1) - 0.5; g = d0 / d1; k = g * (1 - d1) / (1 - d0); inside = np.abs(u) <= d1 / 2; w = np.mod(u - d1 / 2, 1) / (1 - d1); w = np.clip(w, 0, 1); y = (2*w**3 - 3*w**2 + 1) * 0 + (w**3 - 2*w**2 + w) * k + (3*w**2 - 2*w**3) + (w**3 - w**2) * k
        return np.where(inside, u * g, d0 / 2 + y * (1 - d0))
    return f

def regait(sk, c, T0, speed, T, duty, shift=0.0, lift=1.0, width=1.0, drop=0.0, bob=1.0, sway=1.0, surge=1.0, hip_turn=1.0, chest=0.6, lean=None, tilt=0.0, toe_out=None, pitch=1.0, flat=True, slow=False, say=None):
    """c: dense stride (v = metres a stride, T0 seconds). Returns the stride at this speed (m/s) and time (s), feet down for this share of it. shift: where the feet land, metres forward along the way; drop: hips lower;
    bob, sway, surge: how much hips go up and down, side to side, to and fro; hip_turn, chest: how much hips and shoulders turn; lean: of the chest, tilt: of the hips on top of the source's own, degrees forward."""
    way = norm(c.v); P, R = sk.fk(c.rot, c.hips); ph = np.arange(N) / N; win = {s: pushes(sk, c, s) if slow else stance(sk, c, T0, s) for s in 'LR'}; mid = {s: sum(win[s]) / 2 for s in 'LR'}; d0 = np.mean([win[s][1] - win[s][0] for s in 'LR']); travel = speed * T
    s0 = np.linalg.norm(c.v); scale = travel * duty / (s0 * d0 if not slow else np.mean([(at(x, np.array([win[s][0]])) - at(x, np.array([win[s][1]])))[0] for s in 'LR' for x in [(P[:, I[f'{s}_Foot']] - P[:, I['Hips']]) @ way]])); side = np.array([way[2], 0, -way[0]]); f = warp_phase(d0, duty); body = ph - MID + mid['L']
    # hips and trunk keep the time of the source, measured from the middle of the left stand
    r = np.stack([at(c.rot[:, b], body, True) for b in range(NA)], 1); h = at(c.hips, body); m = h.mean(0); d = h - m; e = np.stack([d @ way, d[:, 1], d @ side], 1) * [surge, bob, sway]; h = m + e[:, :1] * way + e[:, 1:2] * [0, 1, 0] + e[:, 2:] * side; h[:, 1] -= drop
    def mean(q): q = unflip(q); return norm(q.mean(0))
    n = Clip(r, h, way * travel); hm = mean(r[:, 0]); n.turn('Hips', qmul(qx(tilt), qmul(slerp(np.tile(hm, (N, 1)), r[:, 0], np.full(N, hip_turn)), qinv(r[:, 0]))))
    q = n.rot[:, I['Spine2']].copy(); mq = mean(q); goal = euler(lean, 0, 0) if lean is not None else mq; dev = qmul(qinv(np.tile(mq, (N, 1))), q); want = qmul(goal, slerp(np.array([0, 0, 0, 1.0]), dev, np.full(N, chest))); fix = qmul(want, qinv(q)); last = np.array([0, 0, 0, 1.0])
    for b, k in SPINE: g = slerp(np.array([0, 0, 0, 1.0]), fix, np.full(N, k)); n.turn(b, qmul(g, qinv(last))); last = g
    # each foot on its own clock
    feet = {}; report = []
    for s in 'LR':
        u = f(ph - MID - (0 if s == 'L' else 0.5)) + mid[s]; a = at(P[:, I[f'{s}_Foot']] - m * [1, 0, 1], u); al = a @ way; la = a @ side; lo = P[:, I[f'{s}_Foot'], 1].min(); own = np.mean(at((P[:, I[f'{s}_Foot']] - m * [1, 0, 1]) @ way, np.array(win[s]))); a = way * (own + (al - own) * scale + shift)[:, None] + side * (la * width)[:, None] + np.array([0, 1, 0]) * (lo + (a[:, 1] - lo) * lift)[:, None]; feet[s] = a
        for b in ('Foot', 'Toe'):
            k = I[f'{s}_{b}']; q = at(c.rot[:, k], u, True); y = yaw_only(q); y = slerp(np.tile(mean(y), (N, 1)), y, np.full(N, hip_turn)); q = qmul(y, slerp(np.array([0, 0, 0, 1.0]), qmul(qinv(yaw_only(q)), q), np.full(N, pitch))); n.rot[:, k] = q if toe_out is None else qmul(qy(toe_out * (-1 if s == 'L' else 1)), q)
    plant(sk, n, feet, duty, flat, report); heel = tiptoe(sk, n, feet, duty); sunk = knees(sk, n, feet)
    if say: print(f"{say}: {speed:.2f} m/s from {s0 / T0:.2f}, {2 / T:.2f} steps/s (was {2 / T0:.2f}), {travel / 2:.2f} m a step, feet down {duty:.2f} (was {d0:.2f}), feet path x{scale:.2f}, heel up {heel:.0f} deg more, hips down {sunk * 100:.1f} cm, " + ' '.join(report))
    n.meta.update(T=T, duty=duty); return n

def plant(sk, n, feet, duty, flat, report):
    """While a foot carries him its lowest point lies on the floor and stays where it is; what that changes fades away while the foot swings."""
    ph = np.arange(N) / N
    for s in feet:
        u = np.mod(ph - MID - (0 if s == 'L' else 0.5) + 0.5, 1) - 0.5; on = np.abs(u) <= duty / 2; order = np.argsort(u); inn = order[on[order]]; f, t = I[f'{s}_Foot'], I[f'{s}_Toe']; F, To = n.rot[:, f], n.rot[:, t]
        if flat:       # the sole is level in the middle of the stand
            c = inn[int(len(inn) * 0.3):int(len(inn) * 0.55)]; up = norm(qrot(F[c], [0, 1, 0]).mean(0)); tilt = np.degrees(np.arccos(np.clip(up[1], -1, 1))); w = np.clip(1.6 - np.abs(u) / duty * 1.6, 0, 1); report.append(f'{s} sole {tilt:.0f} deg'); k = slerp(np.array([0, 0, 0, 1.0]), swing(up, [0, 1, 0]), smoothstep(w)); F[:] = qmul(k, F); To[:] = qmul(k, To)
            # the toes lie on the floor as long as they carry
            y = yaw_only(To); w = smoothstep(np.clip(np.minimum((u + duty / 2) / (duty * 0.25), (duty / 2 - u) / (duty * 0.12) + 0.35), 0, 1)) * on; To[:] = slerp(To, y, w)
        heel = qrot(F, [0, -sk.p[f, 1], -0.055]); ball = qrot(F, sk.off[t]) + qrot(To, [0, -sk.p[t, 1], 0]); k = 1 / (1 + np.exp(np.clip((heel[:, 1] - ball[:, 1]) / 0.004, -40, 40)))[:, None]      # 1: on the heel
        a = feet[s]; new = a.copy(); v = n.v / N; new[:, 1] = -np.minimum(heel[:, 1], ball[:, 1]); start = len(inn) * 2 // 5
        for way in (1, -1):
            i = inn[start]; seq = inn[start + 1:] if way > 0 else inn[:start][::-1]
            for j in seq:
                w = (k[i] + k[j]) / 2; roll = (heel[j] - heel[i]) * w + (ball[j] - ball[i]) * (1 - w); new[j, [0, 2]] = new[i, [0, 2]] - (roll + v * way)[[0, 2]]; i = j
        off = new - a; e, b = off[inn[-1]], off[inn[0]]; de = (off[inn[-1]] - off[inn[-4]]) / 3; db = (off[inn[3]] - off[inn[0]]) / 3; out = order[~on[order]]; out = np.concatenate([out[u[out] > 0], out[u[out] < 0]]); m = len(out); w = ((np.arange(m) + 1) / (m + 1))[:, None]
        off[out] = (2*w**3 - 3*w**2 + 1) * e + (w**3 - 2*w**2 + w) * de * m + (3*w**2 - 2*w**3) * b + (w**3 - w**2) * db * m; a[:] = a + off
        # a swinging foot clears the floor
        low = np.minimum(heel[:, 1], ball[:, 1]) + a[:, 1]; need = 0.028 * smoothstep(np.clip((np.abs(u) - duty / 2) / 0.045, 0, 1)); a[:, 1] += np.where(on, 0, np.maximum(0, need - low)); report.append(f'{s} moved {np.abs(off[:, [0, 2]]).max() * 100:.1f} cm')

def low_pass(x, keep): F = np.fft.rfft(x); F[keep + 1:] = 0; return np.fft.irfft(F, len(x))
def ceiling(sk, n, foot, s, most=0.99):
    """How high the hips may be at every moment for this leg to reach its foot."""
    P, _ = sk.fk(n.rot, n.hips); v = foot - P[:, I[f'{s}_Thigh']]; x2 = v[:, 0]**2 + v[:, 2]**2; return n.hips[:, 1] + v[:, 1] + np.sqrt(np.maximum(1e-4, (sk.leg * most)**2 - x2))
def tiptoe(sk, n, feet, duty, most=0.985):
    """Where the leg behind him is too short at the end of the stand, the heel comes up more, as it does in life. Returns the most that was added, degrees."""
    ph = np.arange(N) / N; top = 0.0
    for s in 'LR':
        u = np.mod(ph - MID - (0 if s == 'L' else 0.5) + 0.5, 1) - 0.5; f, t = I[f'{s}_Foot'], I[f'{s}_Toe']; add = np.zeros(N); late = (u > 0.05 * duty) & (u <= duty / 2 + 0.03)
        for _ in range(12 if abs(qrot(yaw_only(n.rot[:, f]).mean(0), [0, 0, 1.0]) @ norm(n.v)) > 0.7 else 0):
            over = np.where(late & (add < 30), np.maximum(0, n.hips[:, 1] - ceiling(sk, n, feet[s], s, most)), 0)
            if over.max() < 0.002: break
            o = np.concatenate([over, over, over]); w = np.hanning(int(N * 0.16) | 1); w /= w.max(); k = len(w) // 2; more = np.max([np.roll(o, i - k) * w[i] for i in range(len(w))], 0)[N:2 * N] * 90; add += more; side = qrot(yaw_only(n.rot[:, f]), [1.0, 0, 0]); n.rot[:, f] = qmul(aa(side, more), n.rot[:, f]); swung = np.where(np.abs(u) > duty / 2, more, 0); n.rot[:, t] = qmul(aa(side, swung), n.rot[:, t]); plant(sk, n, {s: feet[s]}, duty, False, [])
        top = max(top, add.max())
    return top
def knees(sk, n, feet, keep=5):
    """Bends the legs to their feet. The hips stay under what both legs can reach, on a smooth curve. Returns how much they had to come down at most, metres."""
    top = np.minimum(ceiling(sk, n, feet['L'], 'L'), ceiling(sk, n, feet['R'], 'R')); want = n.hips[:, 1].copy(); y = low_pass(want, keep); w = np.exp(-0.5 * (np.minimum(np.arange(N), N - np.arange(N)) / (N * 0.045))**2); w /= w.sum()
    for _ in range(60):
        over = np.maximum(0, y - top)
        if over.max() < 0.0015: break
        y = low_pass(y - 1.6 * np.fft.irfft(np.fft.rfft(over) * np.fft.rfft(w), N) - 0.15 * over.mean(), keep)
    n.hips[:, 1] = y; solve_legs(sk, n, feet); return float((want - y).max())

def turned(sk, n, by, hips=0.62):
    """The same stride going another way while he looks and aims ahead: feet and their path turn by `by` degrees (right +), the hips by this share of it, the chest not at all. This is how trained people move sideways: they run that way with a twist in the back."""
    P, _ = sk.fk(n.rot, n.hips); c = n.copy(); h = by * hips; q, qh = qy(by), qy(h); c.hips = qrot(q, n.hips); c.rot = qmul(qh, n.rot); c.v = qrot(q, n.v); feet = {s: qrot(q, P[:, I[f'{s}_Foot']]) for s in 'LR'}
    for s in 'LR':
        for b in ('Foot', 'Toe'): c.rot[:, I[f'{s}_{b}']] = qmul(q, n.rot[:, I[f'{s}_{b}']])
        for b in ('Thigh', 'Calf'): c.rot[:, I[f'{s}_{b}']] = qmul(qy((by + h) / 2), n.rot[:, I[f'{s}_{b}']])
    last = 0.0
    for b, k in SPINE: c.turn(b, qy(-h * (k - last))); last = k
    knees(sk, c, feet); return c
def backwards(c):
    """A man who runs backwards moves much like the film of a man running, played the wrong way round."""
    return Clip(c.rot[::-1].copy(), c.hips[::-1].copy(), -c.v, True, **c.meta)

def finish(sk, n, say=None):
    """Dense stride -> clip with RATE frames a second. The time is rounded to whole frames, the speed stays true to the feet."""
    T, F = n.meta['T'], max(8, int(round(n.meta['T'] * RATE))); ph = np.arange(F) / F; r = np.stack([at(n.rot[:, b], ph, True) for b in range(NA)], 1); c = Clip(r, at(n.hips, ph), n.v / (F / RATE), True, hit=n.meta['duty'], steps=[round((MID - n.meta['duty'] / 2) % 1, 3), round((MID + 0.5 - n.meta['duty'] / 2) % 1, 3)], fps=RATE); return c

def timed(sk, c, T, duty=None):
    """A finished loop (metres a second, any rate) put on the common clock and up to RATE frames a second, its motion as it is."""
    d = curve(Clip(c.rot, c.hips, c.v * T)); w = [stance(sk, d, T, s) for s in 'LR']; mid = (sum(w[0]) / 2 + (sum(w[1]) / 2 - 0.5) % 1) / 2 if abs((sum(w[1]) / 2 - 0.5) % 1 - sum(w[0]) / 2 % 1) < 0.25 else sum(w[0]) / 2; ph = np.arange(N) / N + mid - MID
    n = Clip(np.stack([at(d.rot[:, b], ph, True) for b in range(NA)], 1), at(d.hips, ph), d.v); n.meta.update(T=T, duty=duty or float(np.mean([x[1] - x[0] for x in w]))); return finish(sk, n)

def judge(sk, c, fps=RATE):
    """Slip of a standing foot (cm a step), share of the time in the air, up and down of hips and head (cm), sway of the head, lean (deg), where feet land and leave relative to the hip (cm)."""
    k = 4; F = len(c) * k; ph = np.arange(F) / F; r = np.stack([at(c.rot[:, b], ph, True) for b in range(NA)], 1); h = at(c.hips, ph); P, R = sk.fk(r, h); dt = 1 / (fps * k); slip = 0; ons = []; land = []; leave = []; way = norm(c.v)
    for s in 'LR':
        he, ba = soles(sk, P, R, s); low = np.minimum(he[:, 1], ba[:, 1]); on = low < 0.015; ons.append(on); p = np.where((he[:, 1] < ba[:, 1])[:, None], 1.0, 0.0); d = lambda q: np.roll(q, -1, 0) - q; g = (d(he) * p + d(ba) * (1 - p)) + c.v * dt; slip += np.linalg.norm(g[:, [0, 2]], axis=1)[on & np.roll(on, -1)].sum() / 2
        a = (P[:, I[f'{s}_Foot']] - P[:, I['Hips']]) @ way; st = np.where(on & ~np.roll(on, 1))[0]; en = np.where(on & ~np.roll(on, -1))[0]; land += list(a[st]); leave += list(a[en])
    up = P[:, I['Neck']] - P[:, I['Hips']]; lean = np.degrees(np.arctan2(up[:, 2], up[:, 1])); H = P[:, I['Head']]; rng = lambda x: (x.max() - x.min()) * 100
    return f'slip {slip * 100:.2f} cm/step  down {np.mean(ons) * 100:.0f} %  air {np.mean(~ons[0] & ~ons[1]) * 100:.0f} %  hip {h[:, 1].mean():.3f} up-down {rng(h[:, 1]):.1f}  head up-down {rng(H[:, 1]):.1f} side {rng(H[:, 0]):.1f} fore {rng(H[:, 2]):.1f}  lean {lean.mean():.1f}  lands {np.mean(land) * 100:.0f} leaves {np.mean(leave) * 100:.0f}  bumps {np.abs(np.diff(np.concatenate([h[:, 1], h[:2, 1]]), 2)).max() / dt**2:.0f} m/s2'
