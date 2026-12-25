"""Hound clips, synthesised: standing, leaping, snapping, rising, staggering, legs solved to the paws. The moving loops (Sprint, Jog, Walk, Shamble, Crawl) only give their speeds to the game now: how a hound moves over the ground is Characters/HoundGait.cs.  python clips_hound.py <bodies dir> <out.hsb> [preview dir]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hound_rig; from rig import *; import hsb
J = np.load(sys.argv[1] + '/Hound_paint.npz')['j']; OFF = np.array([J[i] - J[PARENTS[i]] if PARENTS[i] >= 0 else J[i] for i in range(NB)]); FPS = 30; clips = {}
yz = lambda b: J[I[b]][1:]
def seg(a, b): return float(np.linalg.norm(yz(b) - yz(a)))
def ang(v): return np.degrees(np.arctan2(v[1], v[0]))                 # angle in the (y, z) plane; a turn about x by t adds t to it
def turn_of(a, b, v): return ang(v) - ang(yz(b) - yz(a))
def solve(A, B, C, pa, pc, fwd):
    """Pitch of the two upper bones of a leg so C reaches pc. fwd: +1 bends toward +z (stifle), -1 toward -z (elbow)."""
    l1, l2 = seg(A, B), seg(B, C); v = pc - pa; d = np.clip(np.linalg.norm(v), abs(l1 - l2) + 1e-3, (l1 + l2) * 0.998); u = v / max(1e-6, np.linalg.norm(v)); ca = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d); s = np.sqrt(max(0, 1 - ca * ca)); n = np.array([-u[1], u[0]]); n = n if n[1] * fwd > 0 else -n; k = pa + (u * ca + n * s) * l1; return turn_of(A, B, k - pa), turn_of(B, C, pa + u * d - k)
def pose(hy=0.0, hz=0.0, trunk=(0, 0, 0, 0), neck=(0, 0, 0, 0), jaw=0, tail=(0, 0, 0, 0), paws=None, sway=0.0, headyaw=0.0, roll=0.0):
    """trunk/neck/tail: absolute pitch of each bone (nose down +). paws: per leg (z, y, pitch of the lower segment), relative to its rest place."""
    X = np.zeros(NB); s = lambda n, v: X.__setitem__(I[n], v)
    for n, v in zip(('Hips', 'Spine', 'Spine1', 'Spine2'), trunk): s(n, v)
    for n, v in zip(('Neck', 'Neck1', 'Neck2', 'Head'), neck): s(n, v)
    s('Jaw', neck[3] + jaw); s('L_Ear', neck[3]); s('R_Ear', neck[3])
    for n, v in zip(('Tail', 'Tail1', 'Tail2', 'Tail3'), tail): s(n, -v)
    root = J[0] + [0, hy, hz]; P = {}; 
    def at(b):
        if b in P: return P[b]
        p = PARENT[b]; P[b] = root if p is None else at(p) + qrot(qx(X[I[p]]), OFF[I[b]]); return P[b]
    for S in 'LR':
        z, y, pit = paws[S + 'F']; s(f'{S}_Clavicle', trunk[3]); sh = at(f'{S}_UpperArm')[1:]; paw = yz(f'{S}_Paw') + [y, z]; s(f'{S}_Hand', pit); s(f'{S}_Paw', min(pit, 0) * 0.2 + max(0, pit) * 0.6); c = paw - (qrot(qx(pit), OFF[I[f'{S}_Paw']]))[1:]; a, b = solve(f'{S}_UpperArm', f'{S}_Forearm', f'{S}_Hand', sh, c, -1); s(f'{S}_UpperArm', a); s(f'{S}_Forearm', b)
        z, y, pit = paws[S + 'H']; hp = at(f'{S}_Thigh')[1:]; paw = yz(f'{S}_Toe') + [y, z]; s(f'{S}_Foot', pit); s(f'{S}_Toe', pit * 0.4); c = paw - (qrot(qx(pit), OFF[I[f'{S}_Toe']]))[1:]; a, b = solve(f'{S}_Thigh', f'{S}_Calf', f'{S}_Foot', hp, c, 1); s(f'{S}_Thigh', a); s(f'{S}_Calf', b)
    q = qx(X); q = qmul(qmul(qy(np.full(NB, sway)), qz(np.full(NB, roll))), q); 
    for n in ('Neck1', 'Neck2', 'Head', 'Jaw', 'L_Ear', 'R_Ear'): q[I[n]] = qmul(qy(headyaw * (0.5 if n == 'Neck1' else 1)), q[I[n]])
    for k, n in enumerate(('Tail', 'Tail1', 'Tail2', 'Tail3')): q[I[n]] = qmul(qy(sway * 2.0 * (k + 1)), q[I[n]])
    return q, root
def cyc(x): return np.sin(2 * np.pi * x)
def leg(p, down, duty, reach, back, lift, stand=(0, 0), swing=-55):
    """One paw through its cycle: planted and travelling back at ground speed, then folded and thrown forward."""
    t = (p - down) % 1.0
    if t < duty: k = t / duty; return reach + (back - reach) * k, 0.0, stand[0] + (stand[1] - stand[0]) * k + (18 * smooth_(k, 0.7, 1.0) if swing else 0)
    k = (t - duty) / (1 - duty); e = k * k * (3 - 2 * k); return back + (reach - back) * e, lift * np.sin(np.pi * k) ** 0.9, (stand[1] + 18 * (1 - smooth_(k, 0, .25))) * (1 - k) + stand[0] * k - swing * -np.sin(np.pi * min(1, k * 1.15)) ** 1.0 * (1 if swing else 0)
def smooth_(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def make(n, frames, f, v=0.0, loop=True, hit=0.0):
    R, H = [], []
    for i in range(frames): q, r = f(i / frames if loop else i / (frames - 1)); R.append(q); H.append(r)
    clips[n] = dict(rot=np.array(R), hips=np.array(H), v=v, loop=loop, hit=hit)
def gallop(v, T, duty, flex, bounce, down):
    st = v * T * duty
    def f(p):
        F = np.cos(2 * np.pi * (p - 0.90)); hy = -0.045 + bounce * np.cos(2 * np.pi * (p - 0.38)); pit = 5 * np.cos(2 * np.pi * (p - 0.62)); tr = (pit - flex * F, pit - flex * 0.45 * F, pit + flex * 0.30 * F, pit + flex * 0.75 * F); nod = 5 * np.cos(2 * np.pi * (p - 0.55))
        paws = dict(LH=leg(p, down[0], duty, st * 0.62, -st * 0.38, 0.13, (-24, 26), 62), RH=leg(p, down[1], duty, st * 0.62, -st * 0.38, 0.13, (-24, 26), 62), LF=leg(p, down[2], duty, st * 0.56, -st * 0.44, 0.17, (-20, 22), 78), RF=leg(p, down[3], duty, st * 0.56, -st * 0.44, 0.17, (-20, 22), 78))
        return pose(hy, 0.0, tr, (14 + nod, 16 + nod, 10 + nod * .6, 2 + nod * .3), 14 + 6 * cyc(p), (-50 + 9 * F, -34 + 14 * F, -22 + 16 * F, -10 + 18 * F), paws, 2.2 * cyc(p), 0, 3 * cyc(p + 0.2))
    return f
make('Sprint_0', 13, gallop(6.0, 13 / 30, 0.24, 15, 0.045, (0.0, 0.11, 0.44, 0.57)), 6.0); make('Jog_0', 15, gallop(4.0, 15 / 30, 0.32, 11, 0.032, (0.0, 0.14, 0.42, 0.56)), 4.0)
def trot(v, T, duty, low=0.0, head=0):
    st = v * T * duty
    def f(p):
        b = 0.012 * np.cos(4 * np.pi * (p - 0.1)); paws = {}
        for k, d in (('LF', 0.0), ('RH', 0.02), ('RF', 0.5), ('LH', 0.52)): paws[k] = leg(p, d, duty, st * 0.5, -st * 0.5, 0.075 if v > 1.5 else 0.05, (-14, 14), 48 if k[1] == 'F' else 34)
        return pose(-0.02 + low + b, 0, (2, 1, 1, 3), (22 + head, 26 + head, 20 + head, 8 + head * .3 + 2 * cyc(2 * p)), 8 + 3 * cyc(p), (-22, -16, -8, 0), paws, 3 * cyc(p), 0, 1.5 * cyc(p))
    return f
make('Walk_0', 17, trot(2.4, 17 / 30, 0.46), 2.4); make('Shamble_0', 34, trot(0.9, 34 / 30, 0.62, -0.035, 10), 0.9); make('Crawl_0', 34, trot(0.9, 34 / 30, 0.62, -0.09, 14), 0.9)
REST = {k: (0.0, 0.0, 0.0) for k in ('LF', 'RF', 'LH', 'RH')}
make('Idle_0', 90, lambda p: pose(-0.025 + 0.004 * cyc(2 * p), 0, (2, 1, 1, 2 + 0.8 * cyc(2 * p)), (24, 30, 24, 10 + 3 * cyc(p + .1)), 7 + 5 * max(0, cyc(2 * p)), (-10, -6, 0, 6), {**REST, 'LF': (0.05, 0, 0), 'LH': (-0.06, 0, 4), 'RH': (0.05, 0, 0)}, 1.2 * cyc(p), 9 * cyc(p + .3)))
def keyed(keys):
    def f(t):
        i = max(0, min(len(keys) - 2, sum(t >= k[0] for k in keys) - 1)); a, b = keys[i], keys[i + 1]; w = smooth_((t - a[0]) / (b[0] - a[0]), 0, 1); L = lambda x, y: tuple(np.array(x, float) * (1 - w) + np.array(y, float) * w)
        A, B = a[1], b[1]; return pose(*L([A['hy'], A['hz']], [B['hy'], B['hz']]), L(A['trunk'], B['trunk']), L(A['neck'], B['neck']), float(L([A['jaw']], [B['jaw']])[0]), L(A['tail'], B['tail']), {k: L(A['paws'][k], B['paws'][k]) for k in REST}, 0, 0)
    return f
K = lambda hy=-0.025, hz=0, trunk=(2, 1, 1, 2), neck=(24, 28, 20, 8), jaw=8, tail=(-20, -14, -6, 0), **p: dict(hy=hy, hz=hz, trunk=trunk, neck=neck, jaw=jaw, tail=tail, paws={**REST, **p})
crouch = K(-0.13, -0.08, (10, 8, 6, 8), (30, 34, 24, 2), 14, (-40, -30, -20, -10)); fly = K(0.10, 0.34, (-26, -22, -18, -14), (-6, 2, 4, -8), 38, (-60, -40, -30, -20), LF=(0.62, 0.40, -70), RF=(0.56, 0.33, -60), LH=(0.02, 0.02, 40), RH=(-0.06, 0.0, 46)); bite = K(0.06, 0.52, (-14, -12, -8, -4), (4, 12, 14, 10), 4, (-50, -40, -30, -20), LF=(0.70, 0.30, -60), RF=(0.64, 0.20, -40), LH=(0.30, 0.10, 30), RH=(0.24, 0.05, 36)); land = K(-0.08, 0.30, (12, 8, 6, 8), (26, 30, 22, 8), 10, (-30, -20, -10, 0), LF=(0.34, 0, -8), RF=(0.28, 0, -6), LH=(0.30, 0, 0), RH=(0.24, 0, 4))
make('Attack_0', 27, keyed([(0, K()), (0.22, crouch), (0.42, fly), (0.52, bite), (0.74, land), (1, K())]), loop=False, hit=0.50 * 26 / 30)
snap = K(-0.05, 0.12, (6, 4, 2, 0), (2, 6, 8, -6), 36, LF=(0.10, 0, -6), RF=(0.02, 0, 0)); shut = K(-0.04, 0.20, (4, 4, 4, 4), (14, 20, 18, 14), 0, LF=(0.16, 0, -8), RF=(0.05, 0, 0), LH=(0.05, 0, 0)); make('Attack_1', 20, keyed([(0, K()), (0.25, K(-0.05, -0.06, (4, 4, 4, 6), (30, 36, 28, 10), 16)), (0.45, snap), (0.58, shut), (1, K())]), loop=False, hit=0.52 * 19 / 30)
make('Rise', 33, keyed([(0, K(-0.33, -0.05, (14, 10, 6, 4), (44, 50, 46, 40), 0, (-10, 0, 10, 20), LF=(0.16, 0, 0), RF=(0.12, 0, 0), LH=(0.12, 0, -10), RH=(0.10, 0, -10))), (0.35, K(-0.27, -0.04, (12, 9, 6, 4), (36, 40, 34, 20), 4, LF=(0.10, 0, 0), RF=(0.06, 0, 0))), (0.62, K(-0.03, 0, (-4, -2, 0, 2), (4, 0, -6, -24), 34)), (0.80, K(-0.02, 0, (-3, -1, 0, 2), (6, 4, -2, -20), 36)), (1, K())]), loop=False)
make('Stagger', 18, keyed([(0, K()), (0.25, K(-0.10, -0.16, (8, 10, 10, 12), (40, 44, 36, 26), 26, LF=(-0.10, 0, 6), RF=(0.02, 0, 0), LH=(-0.12, 0, 0), RH=(-0.04, 0, 0))), (1, K())]), loop=False)
def fk(c):
    R, H = c['rot'], c['hips']; P = np.zeros((len(R), NB, 3))
    for i in range(NB): p = PARENTS[i]; P[:, i] = H if p < 0 else P[:, p] + qrot(R[:, p], OFF[i])
    return P
def write(path, clips, tag):
    arr = {}; info = []
    for n, c in clips.items():
        r = np.array([unflip(c['rot'][:, b]) for b in range(NB)]).transpose(1, 0, 2); P = fk(c); arr[n + '.rot'] = np.round(r * 32767).astype('i2'); arr[n + '.hips'] = c['hips'].astype('f4'); info.append(dict(name=n, frames=len(r), loop=c['loop'], vx=0.0, vz=float(c['v']), hit=float(c['hit']), steps=[])); np.savez(f'{sys.argv[3]}/{tag}_{n}.npz', rot=r, hips=c['hips'], pos=P) if len(sys.argv) > 3 else None
    hsb.write(path, arr, fps=FPS, bones=BONES, parents=PARENTS, clips=info); print(' '.join(f"{i['name']}:{i['frames']}f/{i['vz']}/{i['hit']:.2f}" for i in info), os.path.getsize(path) // 1024, 'KB')
write(sys.argv[2], clips, 'H')

# ---------------------------------------------------------------- Good Boy: the same dog alive and friendly. Head up, tail up and wagging; he sits, lies down and digs
wag = lambda p, n: 1.0 * cyc(n * p)
make('Idle_0', 90, lambda p: pose(-0.012 + 0.004 * cyc(2 * p), 0, (1, 0, 0, 0.8 * cyc(2 * p)), (6, 8, 6, 4 + 3 * cyc(p + .1)), 5 + 5 * max(0, cyc(4 * p)), (-28, -40, -46, -40), {**REST, 'LF': (0.03, 0, 0), 'LH': (-0.04, 0, 4), 'RH': (0.03, 0, 0)}, 1.6 * wag(p, 5), 7 * cyc(p + .3)))
make('sit', 60, lambda p: pose(-0.262, -0.02, (-31, -28, -26, -24 + 0.8 * cyc(2 * p)), (-22, -12, -2, 4 + 2 * cyc(p)), 6 + 5 * max(0, cyc(4 * p)), (-12, -36, -50, -54), dict(LF=(-0.07, 0, 0), RF=(-0.06, 0, 0), LH=(0.18, 0, 52), RH=(0.18, 0, 52)), 0.9 * wag(p, 5), 8 * cyc(p + .2)))
make('lie', 90, lambda p: pose(-0.395 + 0.004 * cyc(p), -0.02, (-3, -4, -4, -3 + 1.0 * cyc(p)), (-14, -4, 6, 10 + 2 * cyc(p + .2)), 3 + 2 * max(0, cyc(2 * p)), (-26, -44, -52, -54), dict(LF=(0.22, -0.02, -70), RF=(0.20, -0.02, -70), LH=(0.24, 0, 52), RH=(0.24, 0, 52)), 0.4 * wag(p, 3), 6 * cyc(p + .3)))
def dig(p):
    paws = {}
    for k, d in (('LF', 0.0), ('RF', 0.5)): t = (p - d) % 1.0; q = t / 0.55 if t < 0.55 else (1 - t) / 0.45; paws[k] = (0.20 - 0.34 * smooth_(q, 0, 1), -0.05 + (0.02 if t < 0.55 else 0.15 * np.sin(np.pi * (t - 0.55) / 0.45)), -20 + 70 * q)
    return pose(0.0 + 0.010 * cyc(2 * p), -0.05, (15, 14, 13, 12), (34, 40, 34, 26 + 4 * cyc(2 * p)), 8, (-46, -50, -46, -36), {**paws, 'LH': (-0.10, 0, 4), 'RH': (0.02, 0, 0)}, 2.0 * cyc(p), 0, 2.5 * cyc(p))
make('dig', 12, dig)
write(os.path.join(os.path.dirname(sys.argv[2]), 'goodboy.hsb'), clips, 'B')
