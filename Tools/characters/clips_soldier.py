"""Soldier clips. python clips_soldier.py <RAW> <sampled dir> <out.hsb> [preview dir]
Walking, running, sneaking and sprinting come from four captured strides of one man (Rocketbox, MIT), brought to the speeds of the game by gait.py: m_walk_fast_02, m_run_slow_01 (backwards), m_run_fast_01, m_run_fast_02.
Standing, kneeling, falling and lying are posed by hand; the breath and the sway in them are those of a man who stands (m_idle_breathe_01) and one who squats (m_crouch_idle).
<sampled dir>: rb (sample_fbx.py on these files of raw/rocketbox/Assets/Animations)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from motion import *; import gait, hsb
RAW, DATA, OUT = sys.argv[1:4]; sk = canonical(); clips = {}
def done(n, c, **m): c.meta.update(m); clips[n] = c; return c
def man(n): c, T = gait.rocketbox(f'{DATA}/rb', n); return gait.symmetric(sk, c, T)[0], T
walk, run, sprint, slow = (man(n) for n in ('m_walk_fast_02', 'm_run_fast_01', 'm_run_fast_02', 'm_run_slow_01')); quiet = dict(sway=0.6, surge=0.6, hip_turn=0.8)
# ahead and to the sides he runs forwards, twisted in the back; behind that he runs backwards. Degrees it is turned from the straight one
AHEAD, BACK = dict(N=0, NE=45, E=90, NW=-45, W=-90), dict(S=0, SE=-45, SW=45)
def ring(name, ahead, back, speeds):
    """The same gait in all directions. speeds: metres a second, those of the game."""
    for d, v in speeds.items(): by = (AHEAD | BACK)[d]; g = (ahead if d in AHEAD else back)(v, f'{name}_{d}'); done(f'{name}_{d}', gait.finish(sk, gait.turned(sk, g, by) if by else g))
def go(src, T, down, back=False, **k): return lambda v, say: gait.regait(sk, gait.backwards(src[0]) if back else src[0], src[1], v, T, down, say=say, **{**quiet, **k})
ring('Walk', go(walk, 0.70, 0.52, drop=0.035, bob=0.35, lean=8, tilt=3), go(walk, 0.66, 0.52, True, drop=0.03, bob=0.35, lean=7, tilt=2), dict(N=2.9, NE=2.8, E=2.7, NW=2.8, W=2.7, S=2.5, SE=2.6, SW=2.6))
ring('Run', go(run, 0.633, 0.29, shift=-0.05, sway=0.5, surge=0.5, lean=12, tilt=9), go(slow, 0.60, 0.32, True, drop=0.01, bob=0.8, lean=9, tilt=5), dict(N=5.3, NE=5.1, E=4.9, NW=5.1, W=4.9, S=4.6, SE=4.7, SW=4.7))
ring('CrouchWalk', go(walk, 0.58, 0.40, drop=0.235, bob=0.5, lean=22, tilt=6), go(walk, 0.58, 0.40, True, drop=0.235, bob=0.5, lean=22, tilt=6), {d: 2.9 for d in (*AHEAD, *BACK)})
ring('Sprint', go(sprint, 0.533, 0.215, shift=-0.02, drop=0.01, hip_turn=0.85, lean=17), None, dict(N=7.4, NE=7.4, NW=7.4))
# standing, on one knee, in the air: posed here, kept alive by what was captured
def alive(p, n, frames):
    """The pose with the small movements of a captured man on top; the feet stay where they are."""
    m, _ = gait.captured(f'{DATA}/rb', n); m = Clip(m.rot[:-1], m.hips[:-1]).resample(frames); c = Clip(np.repeat(p.c.rot, frames, 0), p.c.hips + m.hips - m.hips.mean(0)); P, _ = sk.fk(p.c.rot, p.c.hips)
    for b in ['Hips'] + UPPER: q = unflip(m.rot[:, I[b]]); c.rot[:, I[b]] = qmul(qmul(q, qinv(norm(q.mean(0)))), c.rot[:, I[b]])
    return solve_legs(sk, c, {s: np.repeat(P[:, I[f'{s}_Foot']], frames, 0) for s in 'LR'})
def holding(p, y=0.0, z=0.0):
    """Both hands where a rifle at the ready is; which gun it is, and where it points, the game says (SoldierBody.Arms)."""
    p.hand('R', 0.13, 1.19 + y, 0.26 + z, aim=[-0.25, 0.1, 1], palm=[-0.9, -0.2, -0.2]); return p.hand('L', -0.09, 1.24 + y, 0.50 + z, aim=[0.45, 0.35, 0.8], palm=[0.3, 0.9, -0.3])
def standing():
    p = Pose(sk).hips(0, 0.84, -0.03); p.turn('Hips', 3, 22); p.turn('Spine', 2, -4); p.turn('Spine1', 3, -6); p.turn('Spine2', 2, -6); p.face('Neck', 10, 4); p.face('Head', 1); p.foot('L', -0.14, 0.099, 0.20, y_=-4); p.foot('R', 0.20, 0.099, -0.26, y_=38); return holding(p)
done('Idle', level(sk, alive(standing(), 'm_idle_breathe_01', 120)))
def kneeling():
    p = Pose(sk).hips(0.02, 0.42, -0.06); p.turn('Hips', 12, 24); p.turn('Spine', 7, -5); p.turn('Spine1', 9, -6); p.turn('Spine2', 7, -6); p.face('Neck', 20, 4); p.face('Head', 2); p.foot('L', -0.13, 0.099, 0.27, pole=[-0.24, 0.7, 1.3], y_=-8); p.foot('R', 0.17, 0.168, -0.56, pole=[0.18, -0.6, 0.1], x_=62, y_=10, toe=62); return holding(p, -0.46, 0.08)
done('Crouch_Idle', alive(kneeling(), 'm_crouch_idle', 60))
def falling():
    p = Pose(sk).hips(0, sk.hip, 0); p.turn('Hips', 4, 16); p.turn('Spine', 3, -3); p.turn('Spine1', 4, -5); p.turn('Spine2', 3, -5); p.face('Neck', 12, 3); p.face('Head', 3); p.foot('L', -0.11, 0.34, 0.12, x_=22, y_=-3); p.foot('R', 0.13, 0.37, -0.30, x_=48, y_=12); return holding(p, 0.06)
air = life(alive(falling(), 'm_idle_breathe_01', 30), 7, 1.2, ('Spine2', 'L_Calf', 'R_Calf', 'L_Foot', 'R_Foot')); done('Air', air)
# lying behind the gun: chest propped on the elbows, legs apart
def prone(l=0.0, r=0.0, sway=0.0):
    p = Pose(sk).hips(0.03 * sway, 0.145, -0.42); p.turn('Hips', 88, 4 * sway, 0); p.turn('Spine', -8); p.turn('Spine1', -12); p.turn('Spine2', -14); p.face('Neck', 28); p.face('Head', 6)
    for s, sg, k in (('L', -1, l), ('R', 1, r)):
        x = sg * (0.27 + 0.20 * k); z = -1.22 + 0.42 * k; p.foot(s, x, 0.085, z, pole=[sg * (0.55 + 0.4 * k), 0.05, -0.8 + 0.4 * k], x_=78, y_=sg * (35 + 25 * k))
    return p
done('Prone_Idle', life(keys([prone(0.1), prone(0.13)], [0, 0.5], 90, loop=True), 3, 0.5, ('Spine2', 'Head')))
pc = keys([prone(1, 0, 1), prone(0.45, 0.55, 0), prone(0, 1, -1), prone(0.55, 0.45, 0)], [0, .25, .5, .75], 32, loop=True); pc.v = np.array([0, 0, 1.1]); done('Prone_Crawl', pc, steps=[0.0, 0.5])
def slide(k):
    p = Pose(sk).hips(0, 0.27 + 0.01 * k, -0.18); p.turn('Hips', -34 - 2 * k, 12, 6); p.turn('Spine', 12); p.turn('Spine1', 12); p.turn('Spine2', 10); p.face('Neck', 4); p.face('Head', 2)
    p.foot('R', 0.13, 0.13 + 0.01 * k, 0.60, pole=[0.18, 0.9, 0.4], x_=-28, y_=8); p.foot('L', -0.20, 0.10, 0.02, pole=[-0.75, 0.30, 0.55], x_=30, y_=60, z_=-50); return p
done('Slide', keys([slide(0), slide(1), slide(0), slide(-1)], [0, .25, .5, .75], 16, loop=True))
arr = {}; info = []
for n, c in clips.items():
    arr[n + '.rot'] = np.round(np.array([unflip(c.rot[:, b]) for b in range(NA)]).transpose(1, 0, 2) * 32767).astype('i2'); arr[n + '.hips'] = c.hips.astype('f4'); info.append(dict(name=n, frames=len(c), loop=bool(c.loop), vx=float(c.v[0]), vz=float(c.v[2]), hit=round(float(c.meta.get('hit', 0)), 3), fps=c.meta.get('fps', FPS), steps=[float(x) for x in c.meta.get('steps', [])]))
    if len(sys.argv) > 4: np.savez(f'{sys.argv[4]}/S_{n}.npz', rot=c.rot, hips=c.hips)
hsb.write(OUT, arr, fps=FPS, bones=BODY, parents=PARENTS[:NA], clips=info); print(' '.join(f"{i['name']}:{i['frames']}f/{(i['vx']**2+i['vz']**2)**.5:.2f}{i['steps']}" for i in info)); print(os.path.getsize(OUT) // 1024, 'KB')
