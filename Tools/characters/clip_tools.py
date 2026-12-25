"""What the clips of the undead are made with: captured walks turned nasty, and poses by hand. Used by clips_undead.py and clips_house.py; both are called with <RAW> <sampled dir> <out>."""
import sys, os, csv, zlib; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from motion import *; import hsb
RAW, DATA, OUT = sys.argv[1:4]; sk = canonical(); clips = {}; S = RAW + '/style100/100STYLE/'
cuts = {r['STYLE_NAME']: r for r in csv.DictReader(open(S + 'Frame_Cuts.csv'))}
def done(n, c, **m): c.meta.update(m); clips[n] = c; return c
def moc(st, mv, a, L):
    s = load_bvh(f'{S}{st}/{st}_{mv}.bvh', int(cuts[st][mv + '_START']), int(cuts[st][mv + '_STOP'])); r, h = s.retarget(sk); r, h, v = cut_loop(r, h, s.fps, a, L); c = Clip(r, h, [0, 0, v[2]] if mv != 'ID' else (0, 0, 0)); return level(sk, c)
def rb(n):
    """A captured run or walk of Rocketbox, brought to a stand over its middle."""
    d = np.load(f'{DATA}/rb/{n}.npz'); names = [str(x) for x in d['names']]; RM = {v: k for k, v in rocketbox_map().items() if 'Lip' not in k and 'Tongue' not in k and 'Mouth' not in k}; bind = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'biped_bind.npz')); r = np.tile([0, 0, 0, 1.0], (len(d['pos']), NA, 1))
    for b in BODY: i = names.index(RM[b]); r[:, I[b]] = m2q(d['rot'][:, i] @ bind[b].T)
    h = d['pos'][:, names.index('Bip01 Pelvis')].copy(); h -= h[:1] * [1, 0, 1]; v = h[-1, 2] / ((len(h) - 1) / d['fps']); h[:, 2] -= v * np.arange(len(h)) / d['fps']; return level(sk, Clip(r[:-1], h[:-1], [0, 0, v]))
def pitch(c, b): f = qrot(c.rot[:, I[b]], [0, 0, 1.0]); return np.degrees(np.arcsin(np.clip(-f[:, 1], -1, 1)))
def menace(c, hunch=0, stare=0.9, tilt=0, jut=6):
    """Rounded back, head thrust forward and up so the eyes stay on the prey."""
    c = c.copy(); c.turn('Spine1', qx(hunch * 0.5)).turn('Spine2', qx(hunch * 0.5)); c.turn('Neck', qx(jut)); p = pitch(c, 'Head').mean() * stare; c.turn('Neck', qx(-p * 0.4)).turn('Head', qx(-p * 0.6)); return c.turn('Head', qz(tilt)).turn('Neck', qz(tilt * 0.4))
def jaw(c, seed, amount=9):
    r = np.random.default_rng(seed); t = np.arange(len(c)) / len(c) * 2 * np.pi; k = 4 + amount * (0.5 + 0.5 * np.sin(t + r.uniform(0, 6))) + 3 * np.sin(2 * t); return c.turn_local('Jaw', qx(np.clip(k, 0, 24)))
def reach(c, l=0.0, r=0.0, low=0.0, grip=0.0):
    """Blends the arms toward clawing forward at the prey."""
    c = c.copy(); t = np.arange(len(c)) / len(c) * 2 * np.pi; cf = ref_frames(sk)
    for s, w, sg, ph in (('L', l, -1, 0.0), ('R', r, 1, 2.2)):
        if w <= 0: continue
        body = yaw_only(c.rot[:, I['Spine2']]); pit = -8 + low + 6 * np.sin(t + ph); y = -sg * (9 + 5 * np.sin(t + ph + 1)); d = qrot(qmul(body, qmul(qy(y), qx(pit))), [0, 0, 1.0]); d2 = qrot(qmul(body, qmul(qy(y - sg * 6), qx(pit - 22))), [0, 0, 1.0]); up = np.array([-0.35 * sg, 1.0, 0])
        for b, dd in (('UpperArm', d), ('Forearm', d2)): k = I[f'{s}_{b}']; tgt = m2q(frame(dd, np.broadcast_to(up, dd.shape)) @ cf[f'{s}_{b}'].T); old = c.rot[:, k].copy(); c.rot[:, k] = slerp(old, tgt, np.full(len(c), w))
        k = I[f'{s}_Hand']; dh = qrot(qmul(body, qmul(qy(y), qx(pit + 28 + 14 * np.sin(2 * t + ph)))), [0, 0, 1.0]); tgt = m2q(frame(dh, np.broadcast_to([0, 1.0, 0], dh.shape)) @ cf[f'{s}_Hand'].T); c.rot[:, k] = slerp(c.rot[:, k], tgt, np.full(len(c), w))
    return c
def gait(n, c, speed, stride=1.0, lift=1.0, **k):
    """Sets the stride, then the cadence that gives exactly this ground speed, then plants the feet."""
    seed = zlib.crc32(n.encode()) % 9999; c = warp(sk, c, stride=stride, lift=lift, **k); c = c if k.get('drop') else level(sk, c); g = ground_speed(sk, c.rot, c.hips, FPS)[0][2]; c.v = np.array([0, 0, g if g > c.speed * 0.6 else c.speed]); c = c.rate(speed / c.speed); c.v = np.array([0, 0, speed]); c = align(sk, lock_feet(sk, lock_feet(sk, c)[0])[0]); done(n, jaw(c, seed), steps=[0.0, 0.5]); return c
def base(lean=0, hy=0.845, lz=0.14, rz=-0.14, yaw=0):
    p = Pose(sk).hips(0, hy, 0); p.turn('Hips', 4 + lean * 0.3, yaw); p.turn('Spine', 5 + lean * 0.3); p.turn('Spine1', 7 + lean * 0.4); p.turn('Spine2', 6); p.face('Neck', 16 + lean * 0.3, yaw); p.face('Head', 2, yaw, 5); p.foot('L', -0.13, 0.099, lz, y_=-10); p.foot('R', 0.14, 0.099, rz, y_=16, x_=4); return p
def arms_at(p, l, r, down=0.2, open_=0):
    for s, h, sg in (('L', l, -1), ('R', r, 1)): p.hand(s, *h, aim=[-0.15 * sg, -down, 0.9], palm=[0.25 * -sg, -0.9, -0.25])
    p.c.turn_local('Jaw', qx(6 + open_)); return p
REST = lambda p: arms_at(p, (-0.24, 1.10, 0.30), (0.26, 1.02, 0.24), 0.7)
def bulk(c, lean=6, arms=0.55):
    """Shoulders forward, gauntlets carried wide and low, head level."""
    c = menace(c, lean, stare=1.0, jut=2); t = np.arange(len(c)) / len(c) * 2 * np.pi; cf = ref_frames(sk)
    for s, sg, ph in (('L', -1, 0.0), ('R', 1, np.pi)):
        sw = 14 * np.sin(t + ph); body = yaw_only(c.rot[:, I['Spine2']])
        for b, x, z, w in (('UpperArm', 18 + 0.9 * sw, 34, arms), ('Forearm', -14 + 1.2 * sw, 16, arms)):
            d = qrot(qmul(body, qmul(qz(sg * z), qx(-x if b == 'UpperArm' else x - 10))), [0, -1.0, 0]); h = np.broadcast_to(cf[f'{s}_{b}'][:, 1], d.shape); k = I[f'{s}_{b}']; tgt = m2q(frame(d, h) @ cf[f'{s}_{b}'].T); c.rot[:, k] = slerp(c.rot[:, k], tgt, np.full(len(c), w))
        c.rot[:, I[f'{s}_Hand']] = c.rot[:, I[f'{s}_Forearm']]
    return c
def bb(lean=0, hy=0.80, lz=0.12, rz=-0.12): p = base(lean, hy, lz, rz); p.foot('L', -0.24, 0.099, lz, y_=-18); p.foot('R', 0.25, 0.099, rz, y_=20); return p
def fists(p, l, r, jaw_=8):
    for s, h, sg in (('L', l, -1), ('R', r, 1)): p.hand(s, *h); p.c.rot[:, I[f'{s}_Hand']] = p.c.rot[:, I[f'{s}_Forearm']]
    p.c.turn_local('Jaw', qx(jaw_)); return p
def write(path, clips, tag):
    arr = {}; info = []
    for n, c in clips.items():
        arr[n + '.rot'] = np.round(np.array([unflip(c.rot[:, b]) for b in range(NA)]).transpose(1, 0, 2) * 32767).astype('i2'); arr[n + '.hips'] = c.hips.astype('f4'); info.append(dict(name=n, frames=len(c), loop=bool(c.loop), vx=float(c.v[0]), vz=float(c.v[2]), hit=float(c.meta.get('hit', 0)), steps=[float(x) for x in c.meta.get('steps', [])]))
        if len(sys.argv) > 4: np.savez(f'{sys.argv[4]}/{tag}_{n}.npz', rot=c.rot, hips=c.hips)
    hsb.write(path, arr, fps=FPS, bones=BODY, parents=PARENTS[:NA], clips=info); print(tag, ' '.join(f"{i['name']}:{i['frames']}f/{i['vz']:.2f}/{i['hit']:.2f}" for i in info)); print(os.path.getsize(path) // 1024, 'KB')
