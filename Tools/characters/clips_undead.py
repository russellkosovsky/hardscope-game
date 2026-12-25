"""Undead clips: 100STYLE mocap turned nasty, plus attacks, climbing, rising and crawling posed by hand.
  python clips_undead.py <RAW> <sampled dir> <out.hsb> [preview dir]"""
import sys, os, csv; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clip_tools import *
# ---- gaits
gait('Shamble_0', menace(moc('Zombie', 'FW', 160, 47), 8, tilt=7), 0.80, 1.45)
gait('Shamble_1', menace(moc('DragLeftLeg', 'FW', 1264, 41), 14, tilt=-12), 0.80, 1.15)
gait('Shamble_2', reach(menace(moc('LimpLeft', 'FW', 450, 40), 16, tilt=9), 0.0, 0.75, 14), 0.80, 1.25)
gait('Shamble_3', menace(moc('Drunk', 'FW', 3308, 42), 12, tilt=-6), 0.85, 1.1)
gait('Walk_0', menace(moc('Zombie', 'FR', 1826, 23), 8, tilt=5), 1.45, 1.1)
gait('Walk_1', reach(menace(moc('LimpRight', 'FR', 102, 24), 16, tilt=-10), 0.7, 0.15, 12), 1.45, 1.1)
gait('Walk_2', menace(moc('BentForward', 'FR', 730, 25), 0, stare=1.0, tilt=8), 1.45, 1.05)
gait('Walk_3', reach(menace(moc('Stiff', 'FR', 86, 19), 12, tilt=4), 0.45, 0.6, 22), 1.45, 1.05)
gait('Jog_0', reach(menace(moc('OnToesCrouched', 'FR', 54, 23), 8, tilt=6), 0.65, 0.65, 10), 3.0, 1.45, 1.3, drop=0.02)
gait('Jog_1', menace(moc('Rushed', 'FR', 946, 22), 6, tilt=-8), 3.0, 1.15)
gait('Jog_2', reach(menace(moc('LimpRight', 'FR', 102, 24), 20, tilt=10), 0.8, 0.0, 6), 3.0, 1.5, 1.3, drop=0.06)
fast, spr, lope = rb('m_run_fast_01'), rb('m_run_fast_02'), rb('m_run_neutral_01')
def square(c, k):
    """Takes this much of the twist out of the chest, so that arms that reach for somebody stay on him."""
    f = qrot(c.rot[:, I['Spine2']], [0, 0, 1.0]); y = np.degrees(np.arctan2(f[:, 0], f[:, 2])); return c.turn('Spine1', qy(-y * k / 2)).turn('Spine2', qy(-y * k / 2))
gait('Sprint_0', reach(menace(align(sk, fast), 10, tilt=6), 0.55, 0.0, 4), 5.4, 0.95)
gait('Sprint_1', reach(menace(square(align(sk, spr).turn('Hips', qx(8)), 0.75), 12, tilt=-9), 0.85, 0.85, 6), 5.4, 1.17, 1.1, drop=0.03)
gait('Sprint_2', menace(mix(align(sk, lope), align(sk, fast), 0.8).turn('Hips', qx(4)), 16, tilt=10), 5.4, 1.62, 1.3)
idle = menace(moc('Zombie', 'ID', 40, 150), 10, tilt=6); done('Idle_0', jaw(idle, 1, 6)); done('Idle_1', jaw(menace(moc('Drunk', 'ID', 40, 130), 16, tilt=-10), 2, 6))

# ---- by hand
def attack(n, wind, strike, follow, t=(0, .26, .42, .56, 1), frames=30, lean=(-10, 22, 26), step=0.30):
    P = [REST(base()), arms_at(base(lean[0], 0.86, lz=0.18), *wind, 0.0, 16), arms_at(base(lean[1], 0.80, lz=0.14 + step), *strike, 0.5, 20), arms_at(base(lean[2], 0.79, lz=0.14 + step), *follow, 1.0, 8), REST(base())]
    if n.endswith('1'): P[1].turn('Spine1', 0, 28); P[2].turn('Spine1', 0, -22); P[3].turn('Spine1', 0, -34)
    if n.endswith('2'): P[1].turn('Spine1', 0, -24); P[2].turn('Spine1', 0, 20); P[3].turn('Spine1', 0, 30)
    done(n, keys(P, t, frames, loop=False), hit=t[2] * (frames - 1) / FPS)
attack('Attack_0', ((-0.30, 1.86, 0.16), (0.30, 1.90, 0.12)), ((-0.17, 1.40, 0.62), (0.17, 1.38, 0.64)), ((-0.12, 0.92, 0.48), (0.16, 0.88, 0.46)))
attack('Attack_1', ((-0.26, 1.15, 0.30), (0.56, 1.72, -0.02)), ((-0.28, 1.12, 0.22), (0.05, 1.38, 0.66)), ((-0.32, 1.05, 0.12), (-0.30, 1.02, 0.44)))
attack('Attack_2', ((-0.56, 1.66, 0.0), (0.28, 1.20, 0.28)), ((-0.04, 1.36, 0.66), (0.30, 1.15, 0.2)), ((0.30, 1.05, 0.42), (0.34, 1.05, 0.1)))
def tear(k):
    H = {0: ((-0.22, 1.42, 0.52), (0.22, 1.40, 0.52)), 1: ((-0.24, 1.38, 0.50), (0.24, 1.36, 0.50)), 2: ((-0.26, 1.24, 0.24), (0.27, 1.22, 0.22)), 3: ((-0.24, 1.10, 0.34), (0.26, 1.06, 0.32))}[k]; p = base({0: 14, 1: 20, 2: -16, 3: 4}[k], {0: .85, 1: .82, 2: .83, 3: .85}[k], lz=0.24, rz=-0.20); return arms_at(p, *H, 0.0 if k < 2 else 0.5, 14 if k == 2 else 4)
done('TearBoard', keys([REST(base(lz=0.2, rz=-0.18)), tear(0), tear(1), tear(0), tear(1), tear(2), REST(base(lz=0.2, rz=-0.18))], [0, .16, .30, .42, .56, .74, 1], 45, loop=False), hit=0.70 * 44 / FPS)
def climb(k):
    p = Pose(sk)
    if k == 0: p = arms_at(base(20, 0.82, 0.10, -0.24), (-0.24, 1.00, 0.46), (0.24, 1.00, 0.46), 0.1, 10)
    if k == 1: p.hips(0.02, 1.06, 0.10); p.turn('Hips', 34); p.turn('Spine1', 16); p.face('Neck', 10); p.face('Head', -6); p.foot('L', -0.20, 1.02, 0.34, pole=[-0.55, 1.5, 0.7], x_=10, y_=-20); p.foot('R', 0.12, 0.42, -0.28, x_=50); arms_at(p, (-0.34, 1.00, 0.52), (0.30, 1.00, 0.55), 0.1, 14)
    if k == 2: p.hips(0.0, 1.34, 0.12); p.turn('Hips', 48); p.turn('Spine1', 14); p.face('Neck', 14); p.face('Head', -4); p.foot('L', -0.16, 0.86, 0.46, pole=[-0.45, 1.4, 1.1], x_=20); p.foot('R', 0.24, 1.05, -0.12, pole=[0.8, 1.25, 0.35], x_=40, y_=35); arms_at(p, (-0.30, 1.02, 0.50), (0.32, 1.02, 0.48), 0.3, 14)
    if k == 3: p.hips(0.0, 0.86, 0.10); p.turn('Hips', 36); p.turn('Spine1', 20); p.face('Neck', 20); p.face('Head', 4); p.foot('L', -0.16, 0.10, 0.34); p.foot('R', 0.17, 0.42, -0.30, x_=55); arms_at(p, (-0.36, 0.95, 0.52), (0.38, 0.98, 0.42), 0.4, 10)
    if k == 4: p = REST(base(16, 0.80, 0.24, -0.10))
    return p
done('Climb', keys([climb(0), climb(0), climb(1), climb(2), climb(3), climb(4), REST(base())], [0, .10, .34, .54, .74, .88, 1], 48, loop=False))
def rise(k):
    p = Pose(sk)
    if k == 0: p.hips(0, -1.35, 0); p.turn('Head', -20); p.foot('L', -0.12, -2.1, 0.0); p.foot('R', 0.12, -2.1, 0.0); arms_at(p, (-0.16, -0.30, 0.16), (0.20, -0.42, 0.10), -1.2); return p
    if k == 1: p.hips(0, -1.02, 0); p.turn('Head', -24); p.foot('L', -0.12, -1.85, 0.0); p.foot('R', 0.12, -1.8, 0.0); arms_at(p, (-0.20, 0.32, 0.18), (0.24, -0.10, 0.16), -1.4); return p
    if k == 2: p.hips(0, -0.72, -0.05); p.turn('Hips', 12); p.turn('Spine1', 10); p.face('Head', -14); p.foot('L', -0.14, -1.45, -0.1); p.foot('R', 0.14, -1.40, -0.1); arms_at(p, (-0.36, 0.05, 0.34), (0.38, 0.05, 0.36), 0.0, 14); return p
    if k == 3: p.hips(0, -0.22, -0.16); p.turn('Hips', 42); p.turn('Spine1', 14); p.face('Neck', 18); p.face('Head', -4); p.foot('L', -0.16, -0.85, -0.3); p.foot('R', 0.20, -0.62, 0.0, pole=[0.5, 0.2, 0.6]); arms_at(p, (-0.36, 0.04, 0.42), (0.38, 0.04, 0.42), 0.0, 16); return p
    if k == 4: p.hips(0, 0.46, -0.16); p.turn('Hips', 52); p.turn('Spine1', 16); p.face('Neck', 24); p.face('Head', 0); p.foot('L', -0.15, 0.12, -0.50, x_=55); p.foot('R', 0.18, 0.099, 0.16, y_=14); arms_at(p, (-0.30, 0.05, 0.40), (0.26, 0.42, 0.36), 0.6, 10); return p
    return REST(base(18, 0.74))
done('Rise', keys([rise(0), rise(1), rise(2), rise(2), rise(3), rise(4), rise(5), REST(base())], [0, .14, .30, .40, .56, .74, .88, 1], 84, loop=False))
def crawl(l, r, sw):
    """Dragging the body along on the arms. l, r: 1 = hand reaching ahead, 0 = pulled in beside the ribs."""
    p = Pose(sk).hips(0.04 * sw, 0.13, -0.30); p.turn('Hips', 86, 7 * sw, 5 * sw); p.turn('Spine', -6, -4 * sw); p.turn('Spine1', -10, -7 * sw); p.turn('Spine2', -12, -5 * sw); p.face('Neck', 30, 0, 6 * sw); p.face('Head', 2, 0, 7 * sw)
    p.foot('L', -0.17, 0.09, -1.10 - 0.03 * sw, x_=80, y_=-20); p.foot('R', 0.19, 0.09, -1.10 + 0.03 * sw, x_=80, y_=24)
    for s, k, sg in (('L', l, -1), ('R', r, 1)): lift = 0.12 * np.sin(np.pi * k) if k in (0.5,) else 0; p.hand(s, sg * (0.27 + 0.02 * k), 0.05 + lift, 0.16 + 0.60 * k, pole=[sg * 0.75, 0.30, 0.10], aim=[-0.1 * sg, -0.15, 1], palm=[0, -1, -0.1])
    p.c.turn_local('Jaw', qx(10)); return p
cr = keys([crawl(1, 0, -1), crawl(0.66, 0.5, 0), crawl(0, 1, 1), crawl(0.5, 0.66, 0)], [0, .25, .5, .75], 36, loop=True); cr.v = np.array([0, 0, 1.0]); done('Crawl_0', cr, steps=[0, 0.5])
done('CrawlAttack', keys([crawl(0.5, 0.6, 0), crawl(0.9, 0.1, -1).turn('Spine1', -10).hand('R', 0.36, 0.62, 0.30, aim=[0, 0.3, 1]), crawl(0.6, 0.6, 0).hand('R', 0.10, 0.34, 0.92, aim=[-0.2, -0.3, 1]), crawl(0.5, 0.3, 1).hand('R', -0.05, 0.08, 0.70, aim=[-0.4, -0.5, 1]), crawl(0.5, 0.6, 0)], [0, .28, .45, .62, 1], 27, loop=False), hit=0.45 * 26 / FPS)
def stag(k): p = base({0: 5, 1: -24, 2: -10}[k], {0: .845, 1: .80, 2: .82}[k], lz={0: .14, 1: .12, 2: .0}[k], rz={0: -.14, 1: -.42, 2: -.36}[k]); return arms_at(p, (-0.30, 1.2, 0.3), (0.3, 1.15, 0.28), 0.3, 6) if k == 0 else arms_at(p, (-0.46, 1.42, 0.22), (0.50, 1.36, 0.10), 0.0, 18) if k == 1 else arms_at(p, (-0.38, 1.12, 0.24), (0.40, 1.08, 0.16), 0.5, 10)
done('Stagger', keys([stag(0), stag(1), stag(2), REST(base())], [0, .20, .55, 1], 24, loop=False))

write(OUT, clips, 'U')

# ---------------------------------------------------------------- the Brute: weight, wide stance, arms like wrecking balls
walkers = dict(clips); clips.clear()
gait('Shamble_0', bulk(moc('Heavyset', 'FW', 128, 39)), 0.75, 1.0, stance=0.075)
gait('Walk_0', bulk(moc('Heavyset', 'FW', 128, 39)), 1.15, 1.25, stance=0.075); gait('Walk_1', bulk(moc('BigSteps', 'FW', 72, 46), 8), 1.15, 0.95, stance=0.075)
gait('Jog_0', bulk(moc('Heavyset', 'FR', 92, 29), 14), 2.4, 1.5, 1.2, stance=0.075)
gait('Sprint_0', bulk(menace(mix(align(sk, fast), align(sk, moc('Heavyset', 'FR', 92, 29)), 1.0), 12), 14, 0.7), 4.3, 0.85, stance=0.075)
done('Idle_0', jaw(bulk(moc('Heavyset', 'ID', 60, 120), 8), 5, 6)); done('Crawl_0', walkers['Crawl_0'])
R0 = lambda: fists(bb(6), (-0.46, 0.92, 0.22), (0.48, 0.90, 0.18))
slam = keys([R0(), fists(bb(-16, 0.84), (-0.26, 1.98, 0.02), (0.26, 2.00, 0.0), 22), fists(bb(-20, 0.86), (-0.22, 2.02, -0.08), (0.22, 2.04, -0.10), 24), fists(bb(52, 0.58, 0.34, -0.20), (-0.18, 0.34, 0.66), (0.18, 0.32, 0.68), 20), fists(bb(48, 0.60, 0.34, -0.20), (-0.20, 0.32, 0.62), (0.20, 0.31, 0.64), 10), R0()], [0, .26, .38, .50, .68, 1], 48, loop=False); done('Attack_0', slam, hit=0.50 * 47 / FPS)
sw = [R0(), fists(bb(-4, 0.80).turn('Spine1', 0, 42), (-0.34, 1.20, 0.30), (0.72, 1.42, -0.20), 18), fists(bb(18, 0.74, 0.40).turn('Spine1', 0, -26), (-0.52, 1.05, 0.02), (0.10, 1.12, 0.66), 20), fists(bb(20, 0.74, 0.40).turn('Spine1', 0, -48), (-0.56, 1.0, -0.1), (-0.42, 0.92, 0.42), 12), R0()]; done('Attack_1', keys(sw, [0, .30, .46, .60, 1], 40, loop=False), hit=0.46 * 39 / FPS)
done('Attack_2', done('tmp', done('Attack_1', clips['Attack_1']).mirror()), hit=clips['Attack_1'].meta['hit']); del clips['tmp']
for n in ('TearBoard', 'Climb', 'Rise', 'CrawlAttack', 'Stagger'): done(n, walkers[n])
write(os.path.join(os.path.dirname(OUT), 'brute.hsb'), clips, 'B')
