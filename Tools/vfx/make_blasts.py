#!/usr/bin/env python3
"""Explosions as real gas: what is thrown where (here), how the gas moves and takes the light (gas.swift, on the GPU), and the picture sheets for Hardscope/Fx/Burst.
  nice -n 10 $VENV/python -I Tools/vfx/make_blasts.py frag|sticky|mortar|roll [--cells 128] [--px 160] [--keep] [--new] [--out folder]
Again exactly as in the game: --new --out Assets/Game/Vfx/Textures, then FxBuilder.Build -- -hsOnly explosion. A frag takes the graphics chip 20 seconds; with --cells 128 it is 4 and good enough to judge a shape.
Without --out it simulates and writes <work>/<name>.jpg, a strip as the game would light it (--keep: only the strip). --out packs the last simulation into sheets (--new: after a fresh one).
T_Fx<Name>_L: light from the right, left, top, bottom.  T_Fx<Name>_D: light from the eye's side, share of soot, heat, density.  T_Fx<Name>_M: how far each point moves until the next picture (R right, G up, 0.5 = not at all)."""
import json, os, subprocess, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from where import WORK
import numpy as np
from PIL import Image
from scipy import ndimage as nd
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); WORK = os.path.join(ROOT, '.swarm/boom/sim'); os.makedirs(WORK, exist_ok=True)

def tool():
    src = os.path.join(ROOT, 'Tools/vfx/gas.swift'); exe = os.path.join(WORK, 'gas')
    if not os.path.exists(exe) or os.path.getmtime(exe) < os.path.getmtime(src): subprocess.run(['swiftc', '-O', '-suppress-warnings', src, '-o', exe], check=True)
    return exe

def swirl(n=64, seed=5):
    """A tile of random curls: xyz a flow without sources, w plain noise. Both about -1 to 1."""
    r = np.random.default_rng(seed); f = np.fft.fftfreq(n) * n; k = np.stack(np.meshgrid(f, f, f, indexing='ij')); q = np.sqrt((k ** 2).sum(0)); q[0, 0, 0] = 1
    band = np.where((q >= 2) & (q < 15), q ** -1.9, 0); v = np.fft.fftn(r.standard_normal((3, n, n, n)), axes=(1, 2, 3)) * band; v -= k * (k * v).sum(0) / q ** 2; v = np.fft.ifftn(v, axes=(1, 2, 3)).real; v /= v.std()
    s = np.fft.ifftn(np.fft.fftn(r.standard_normal((n, n, n))) * np.where((q >= 2) & (q < 20), q ** -1.7, 0)).real; s /= s.std() * 1.6
    return np.concatenate([v, s[None]]).transpose(3, 2, 1, 0).astype(np.float32)  # z, y, x, channel

class Burst:
    """What happens in one explosion. wide/tall/deep: the box in metres; ground: which share of the picture lies under the ground; seconds: length; first: seconds between the first two pictures.
    zoom: until these times the box is half as big (and twice as fine), once for each. window: how wide the picture is by time; it grows with the cloud, so the first pictures are as sharp as the last."""
    wide, tall, deep, ground, seconds, first, pictures, cols, zoom, window = 7.6, 5.7, 5.6, 0.12, 3.2, 1 / 60, 48, 6, (0.055,), ((0, 2.6), (0.05, 3.6), (0.12, 5.2), (0.35, 6.4), (1, 7.0), (3.2, 7.6))
    kappa, spread, thin, high, down = (5.0, 9.0), 1.8, 0.2, 0.0, 0.17  # high: metres from the floor of the box to the middle of the burst. down: slope of the eye's look, so that the foot is round and stands on the ground
    def view(s, t): x = [np.log(k[0] + .03) for k in s.window]; return float(np.interp(np.log(t + .03), x, [k[1] for k in s.window]))
    def __init__(s, seed): s.r = np.random.default_rng(seed); s.jets = []; s.setup()
    def time(s):
        """Times of the pictures: even steps at first, longer and longer later."""
        n = s.pictures - 1; lo, hi = 1e-4, 1.0
        for _ in range(60):
            b = (lo + hi) / 2; a = s.first / (np.exp(b) - 1); lo, hi = (b, hi) if a * (np.exp(b * n) - 1) < s.seconds else (lo, b)
        return s.first / (np.exp(b) - 1) * (np.exp(b * np.arange(s.pictures)) - 1) + 0.006
    def jet(s, way, speed, drag, r0, r1, dust, soot=0.0, heat=0.0, life=0.2, fall=1.0, at=(0, 0.1, 0), rag=1.0, push=0.7, start=0.0, hot=0.03): s.jets.append(dict(p=np.array(at, float), v=np.array(way, float) / np.linalg.norm(way) * speed, drag=drag, r0=r0, r1=r1, dust=dust, soot=soot, heat=heat, life=life, fall=fall, rag=rag, push=push, start=start, hot=hot))
    def step(s, t, dt):
        """What blows into the gas between t and t + dt."""
        out = []
        for j in s.jets:
            u = (t - j['start']) / j['life']
            if u < 0 or u >= 1: continue
            a = j['p'].copy(); j['v'] *= np.exp(-j['drag'] * dt); j['v'][1] -= 9.8 * j['fall'] * dt; j['p'] += j['v'] * dt
            if j['p'][1] < 0.03 - s.high: j['p'][1] = 0.03 - s.high; j['v'][1] = abs(j['v'][1]) * 0.15; j['v'][[0, 2]] *= 0.7
            fade = (1 - u) ** 0.8; r = j['r0'] + (j['r1'] - j['r0']) * u ** 0.6; out.append([*a, r, *j['p'], 0, *j['v'], j['push'], j['dust'] * fade, j['soot'] * fade, j['heat'] * max(0, 1 - (t - j['start']) / j['hot']), j['rag']])
        return out + s.core(t, dt)
    def core(s, t, dt): return []
    def air(s, t):
        """The solver's numbers at a time: buoyancy, curl kept alive, turbulence, its size, settling, cooling, fading of dust and soot, drag, drag on the ground."""
        return dict(buoy=7, conf=0.35, turb=2.2, size=1.6, settle=0.25, cool=2.5, dust=0.12 + 0.35 * min(1, t), soot=0.10 + 0.35 * min(1, t), drag=0.35, grip=6)

class Frag(Burst):
    """Mostly earth and grey dust: a crown of torn jets, a dark heart, a low collar along the ground."""
    def setup(s):
        r = s.r
        def way(el): az = r.uniform(0, 2 * np.pi); el = np.radians(np.clip(el, 3, 89)); return np.array([np.cos(az) * np.cos(el), np.sin(el), np.sin(az) * np.cos(el)])
        for i in range(34):  # spears: thin, fast, dark, gone in a tenth of a second
            d = way(r.normal(44, 20)); s.jet(d, r.uniform(26, 52), r.uniform(11, 15), 0.05, r.uniform(0.09, 0.17), r.uniform(0.7, 1), r.uniform(0.4, 1.1), 0.9, life=r.uniform(0.09, 0.19), at=d * 0.15 + [0, 0.05, 0], hot=0.02)
        for i in range(46):  # clods that drag their dust along: a few big ones, many small ones
            k = min(r.pareto(2.0) + 0.4, 2.0); d = way(r.normal(50, 22)); s.jet(d, r.uniform(13, 21) * k ** 0.4, r.uniform(8, 11), 0.05 + 0.03 * k, 0.10 + 0.12 * k, r.uniform(0.6, 1), r.uniform(0, 0.7), 0.7, life=r.uniform(0.12, 0.24) * k ** 0.3, at=d * 0.2 + [0, 0.05, 0], hot=0.025)
        for i in range(34):  # the collar
            az = 2 * np.pi * (i + r.uniform(0, 0.8)) / 34; el = np.radians(r.uniform(2, 11)); d = np.array([np.cos(az) * np.cos(el), np.sin(el), np.sin(az) * np.cos(el)])
            s.jet(d, r.uniform(12, 26), r.uniform(9, 12), 0.08, r.uniform(0.14, 0.26), r.uniform(0.4, 0.8), 0, 0.2, life=r.uniform(0.14, 0.26), fall=0.3, at=d * 0.25 + [0, 0.05, 0])
    def core(s, t, dt):
        if t > 0.04: return []
        k = t / 0.04; r = 0.3 + 0.5 * k ** 0.5; return [[0, 0.22, 0, r, 0, 0.22 + 0.2 * k, 0, 60 * (1 - k), 0, 4, 0, 0.15, 0.4, 1.0, 1.1 * (1 - k) + 0.1, 1.0]]
    def air(s, t): return dict(buoy=6, conf=0.6, turb=5 if t < 0.5 else 3, size=1.3, settle=0.25, cool=16 if t < 0.15 else 4, dust=0.2 if t < 0.1 else 2.4 if t < 0.7 else 1.2, soot=0.2 if t < 0.1 else 2.6 if t < 0.7 else 1.2, drag=0.5, grip=6)

class Sticky(Burst):
    """Plastic explosive in the open: a sharp black star in all directions, dense, hardly any dust. Has no up or down."""
    wide, tall, deep, ground, high, seconds, pictures, cols, window = 7.2, 7.2, 7.2, 0.5, 3.6, 2.6, 36, 6, ((0, 1.9), (0.05, 3.4), (0.12, 4.9), (0.35, 6.1), (1, 6.8), (2.6, 7.2))
    kappa, down = (4.0, 11.0), 0.0
    def setup(s):
        r = s.r
        def way(): d = r.standard_normal(3); return d / np.linalg.norm(d)
        for i in range(52): d = way(); s.jet(d, r.uniform(22, 48), r.uniform(13, 18), 0.05, r.uniform(0.08, 0.17), r.uniform(0.05, 0.3), r.uniform(0.7, 1.1), 0.9, life=r.uniform(0.07, 0.15), at=d * 0.15, hot=0.018, fall=0.3)
        for i in range(64): d = way(); k = min(r.pareto(1.7) + 0.4, 2.2); s.jet(d, r.uniform(8, 16) * k ** 0.4, r.uniform(9, 13), 0.08 + 0.04 * k, 0.12 + 0.14 * k, r.uniform(0.05, 0.5), r.uniform(0.6, 1.1), 0.8, life=r.uniform(0.09, 0.2), at=d * 0.25, hot=0.022, fall=0.2, rag=1.2)
    def core(s, t, dt):
        if t > 0.04: return []
        k = t / 0.04; r = 0.3 + 0.75 * k ** 0.5; return [[0, 0, 0, r, 0, 0.05, 0, 70 * (1 - k), 0, 0, 0, 0.1, 0.1, 1.0, 1.2 * (1 - k), 1.2]]
    def air(s, t): return dict(buoy=5, conf=0.6, turb=9 if t < 0.5 else 3, size=1.1, settle=0.0, cool=18 if t < 0.2 else 3, dust=0.2 if t < 0.1 else 2 if t < 0.6 else 1.2, soot=0.1 if t < 0.1 else 2.2 if t < 0.6 else 1.3, drag=0.9, grip=0)

class Mortar(Burst):
    """A shell in the ground: a tall fountain of earth that climbs, hangs and rains down again, over a collar of dust."""
    wide, tall, deep, ground, seconds, first, pictures, cols, zoom, window = 9.0, 12.0, 6.8, 0.075, 4.6, 1 / 50, 40, 8, (0.045,), ((0, 3.0), (0.06, 4.2), (0.15, 5.6), (0.4, 7.4), (1, 8.4), (4.6, 9.0))
    kappa = (3.6, 6.0)
    def setup(s):
        r = s.r
        def way(tilt): az = r.uniform(0, 2 * np.pi); a = np.radians(tilt); return np.array([np.cos(az) * np.sin(a), np.cos(a), np.sin(az) * np.sin(a)])
        for i in range(60): d = way(abs(r.normal(0, 13))); k = min(r.pareto(1.8) + 0.4, 2.2); s.jet(d, r.uniform(17, 38), r.uniform(2.8, 4.8), 0.10 + 0.03 * k, 0.16 + 0.16 * k, r.uniform(0.6, 1), r.uniform(0.2, 0.9), 0.7, life=r.uniform(0.35, 0.85), at=d * 0.3 + [0, 0.1, 0], hot=0.05, push=0.6, fall=1.3)
        for i in range(46): d = way(r.uniform(20, 64)); k = min(r.pareto(2.0) + 0.4, 2.0); s.jet(d, r.uniform(20, 40) * k ** 0.3, r.uniform(6, 9), 0.08 + 0.03 * k, 0.12 + 0.14 * k, r.uniform(0.6, 1), r.uniform(0.1, 0.8), 0.7, life=r.uniform(0.16, 0.36), at=d * 0.3 + [0, 0.1, 0], hot=0.04)
        for i in range(36): az = 2 * np.pi * (i + r.uniform(0, 0.8)) / 36; el = np.radians(r.uniform(2, 11)); d = np.array([np.cos(az) * np.cos(el), np.sin(el), np.sin(az) * np.cos(el)]); s.jet(d, r.uniform(16, 32), r.uniform(7, 10), 0.12, r.uniform(0.2, 0.36), r.uniform(0.4, 0.8), 0, 0.2, life=r.uniform(0.2, 0.36), fall=0.3, at=d * 0.35 + [0, 0.08, 0])
    def core(s, t, dt):
        if t > 0.05: return []
        k = t / 0.05; r = 0.45 + 0.7 * k ** 0.5; return [[0, 0.3, 0, r, 0, 0.35 + 0.5 * k, 0, 60 * (1 - k), 0, 9, 0, 0.2, 0.4, 1.0, 1.1 * (1 - k) + 0.1, 1.0]]
    def air(s, t): return dict(buoy=4, conf=0.6, turb=6 if t < 0.8 else 3, size=1.9, settle=0.9, cool=12 if t < 0.2 else 4, dust=0.1 if t < 0.2 else 0.8 if t < 1.2 else 0.6, soot=0.2 if t < 0.2 else 1.1 if t < 1.2 else 0.7, drag=0.4, grip=6)

class Roll(Burst):
    """A piece of the dust front that runs along the ground, coming towards the eye: low, wide, curling over."""
    wide, tall, deep, ground, seconds, first, pictures, cols, zoom, window = 3.6, 1.35, 3.6, 0.10, 1.6, 1 / 40, 24, 4, (), ((0, 2.0), (0.1, 2.5), (0.4, 3.1), (1.6, 3.6))
    kappa, spread = (7.0, 9.0), 1.4
    def setup(s):
        r = s.r
        for i in range(44):
            x = r.uniform(-0.62, 0.62); k = r.uniform(0.6, 1.3) * (1 - 0.55 * abs(x) / 0.62); d = np.array([x * 0.9 + r.uniform(-0.15, 0.15), r.uniform(0.03, 0.30), 1.0]); s.jet(d, r.uniform(7, 14) * k, r.uniform(5, 7), 0.05, r.uniform(0.09, 0.20) * k, r.uniform(0.5, 1), 0, 0.12, life=r.uniform(0.12, 0.34), fall=0.3, at=(x, 0.05, -0.9), rag=1.2)
    def air(s, t): return dict(buoy=3, conf=0.6, turb=4 if t < 0.4 else 2, size=0.8, settle=0.35, cool=3, dust=0.6 if t < 0.3 else 1.4, soot=1, drag=0.6, grip=9)

# kind, seed, cells across the box, width of a picture: as the sheets in the game were made
RECIPES = dict(roll=(Roll, 3, 224, 256), frag=(Frag, 11, 256, 340), sticky=(Sticky, 4, 208, 256), mortar=(Mortar, 7, 208, 256))

def hush():
    """Somebody measures how fast the game runs: wait."""
    import time
    while True:
        try:
            if float(open(WORK + '/quiet').read().split()[1]) < time.time(): return
        except (OSError, ValueError, IndexError): return
        time.sleep(3)

def simulate(b, cells, px, name):
    h = b.wide / cells; n = [int(round(x / h / 8)) * 8 for x in (b.wide, b.tall if b.high else b.tall * (1 - b.ground) + b.deep * b.down * 0.3, b.deep)]; wide = b.wide / 2 ** len(b.zoom); deep = b.deep / 2 ** len(b.zoom); zoom = []; later = list(b.zoom); folder = os.path.join(WORK, name); os.makedirs(folder, exist_ok=True); times = b.time(); steps, jets, count, shots = [], [], [], []; t = 0.0; k = 0
    while k < len(times):
        if later and t >= later[0]: later.pop(0); zoom.append(len(steps)); wide *= 2; deep *= 2
        dt = 1 / 480 if t < 0.05 else 1 / 240 if t < 0.25 else 1 / 120 if t < 1 else 1 / 60; hit = t + dt >= times[k] - 1e-9
        if hit: dt = max(times[k] - t, 1e-4)
        a = b.air(t); steps.append([dt, t, a['buoy'], a['conf'], a['turb'], a['size'], a['settle'], a['cool'], a['dust'], a['soot'], a['drag'], a['grip'], b.high * (1 - wide / b.wide), 0 if b.high else 1, -wide / 2, -deep / 2]); j = b.step(t, dt); [e.__setitem__(slice(None), [*e[:1], e[1] + b.high, *e[2:5], e[5] + b.high, *e[6:]]) for e in j]; jets += j; count.append(len(j)); t += dt
        if hit: shots.append(len(steps) - 1); k += 1
    np.array(steps, np.float32).tofile(folder + '/steps.f32'); np.array(jets, np.float32).tofile(folder + '/jets.f32'); swirl().tofile(folder + '/swirl.f32'); py = int(round(px * b.tall / b.wide / 4)) * 4
    win = [b.view(t) for t in times]; json.dump(dict(n=n, h=h / 2 ** len(b.zoom), jets=count, shots=shots, px=[px, py], view=[[-w / 2, b.high - b.ground * w * b.tall / b.wide, w, w * b.tall / b.wide] for w in win], kappa=b.kappa, spread=b.spread, thin=b.thin, zoom=zoom, down=b.down), open(folder + '/job.json', 'w'))
    print(name, 'cells', n, 'pictures', len(shots), 'of', (px, py), 'jets', len(jets)); exe = tool(); hush(); subprocess.run([exe, folder + '/job.json', folder], check=True); np.save(folder + '/times.npy', times); return folder

def shots(folder):
    j = json.load(open(folder + '/job.json')); return np.fromfile(folder + '/shots.f32', np.float32).reshape(len(j['shots']), 10, j['px'][1], j['px'][0]), j, np.load(folder + '/times.npy')

def fill(v, w):
    """Carries the values of filled places out into the empty ones, so that the small copies of the sheet do not mix in what nobody drew. v: planes, w: cover."""
    have = (w > .02).astype(np.float32); steps = [(v * have, have)]
    while min(steps[-1][1].shape) > 1:
        half = lambda q: (lambda e: e[..., ::2, ::2] + e[..., 1::2, ::2] + e[..., ::2, 1::2] + e[..., 1::2, 1::2])(np.pad(q, [(0, 0)] * (q.ndim - 2) + [(0, q.shape[-2] % 2), (0, q.shape[-1] % 2)])); steps.append(tuple(half(q) for q in steps[-1]))
    out = steps[-1][0] / np.maximum(steps[-1][1], 1e-6)
    for n, d in reversed(steps[:-1]): out = np.where(d > 0, n / np.maximum(d, 1e-6), out.repeat(2, -2).repeat(2, -1)[..., :d.shape[0], :d.shape[1]])
    return out
def crisp(v, w):
    """Folds stand out more: what differs from its surroundings differs more."""
    for r, k in ((1.2, .5), (4, .5)): v = v + k * (v - nd.gaussian_filter(v * w, (0, r, r)) / np.maximum(nd.gaussian_filter(w, r), 1e-3))
    return np.clip(v, 0, None)
def pack(name, out, quarter=4):
    """The three sheets."""
    kind = RECIPES[name][0]; s, j, times = shots(os.path.join(WORK, name)); n, _, H, Wd = s.shape; cols, rows = kind.cols, n // kind.cols; y, x = np.mgrid[0:H, 0:Wd]; rim = np.clip((np.minimum(np.minimum(x, Wd - 1 - x), y) - 1) / 10, 0, 1) * np.clip((H - 1 - y - 1) / 3, 0, 1)  # nothing on the border, or the neighbour in the sheet shows
    s[:, 7] = s[:, 7] * rim; a = 1.004 - np.exp(-s[:, 7]) * 1.004; top = max(np.percentile(s[:, k][a > .5], 99.7) for k in range(5)); step = np.append(np.diff(times), times[-1] - times[-2]); sheet = lambda p: np.concatenate([np.concatenate(p[r * cols:(r + 1) * cols], 1) for r in range(rows)], 0)
    V = j['view']; V = V + [V[-1]]; px, py = (x + .5) / Wd - .5, 1 - (y + .5) / H - kind.ground
    go = lambda f: np.stack([(px * V[f][2] + s[f, 8] * step[f]) / V[f + 1][2] - px, (py * V[f][3] + s[f, 9] * step[f]) / V[f + 1][3] - py]); whole = [fill(np.concatenate([crisp(s[f, :5] / top, a[f] + 1e-4), s[f, 5:6], go(f)]), a[f]) for f in range(n)]; heat = [s[f, 6] for f in range(n)]
    q = lambda v: (np.clip(v, 0, 1) * 255 + .5).astype(np.uint8); L = np.stack([sheet([l[k] for l in whole]) for k in range(4)], -1); D = np.stack([sheet([l[4] for l in whole]), sheet([l[5] for l in whole]), sheet(heat), sheet(list(a))], -1)
    mv = [l[6:].reshape(2, H // quarter, quarter, Wd // quarter, quarter).mean((2, 4)).transpose(1, 2, 0) for l in whole]; most = .06; M = sheet([np.clip(m / most, -1, 1) * .5 + .5 for m in mv]); M = np.concatenate([M, np.zeros_like(M[..., :1])], -1)
    T = 'T_Fx' + name.capitalize(); os.makedirs(out, exist_ok=True); Image.fromarray(q(L), 'RGBA').save(f'{out}/{T}_L.png'); Image.fromarray(q(D), 'RGBA').save(f'{out}/{T}_D.png'); Image.fromarray(q(M), 'RGB').save(f'{out}/{T}_M.png')
    life = times / times[-1]; keys = sorted({0, 1, 2, 3, 5, 7, 10, 14, 19, 25, 32, 40, 50, n - 1} & set(range(n))); row = lambda v: 'new[] { ' + ', '.join(f'{x:.4f}f' for x in v) + ' }'; F = os.path.join(ROOT, 'Assets/Game/Vfx/Editor/FxBuilder.Films.cs')
    line = f'            ["{name.capitalize()}"] = new Film({cols}, {rows}, {kind.wide / kind.tall:.4f}f, {kind.ground:.3f}f, {times[-1]:.2f}f, {row(life[k] for k in keys)}, {row(k / n for k in keys)}, {row(V[k][2] / V[-1][2] for k in keys)}),'
    old = open(F).read().splitlines() if os.path.exists(F) else []; lines = sorted([l for l in old if l.startswith('            ["') and not l.startswith(f'            ["{name.capitalize()}"]')] + [line])
    open(F, 'w').write('using System.Collections.Generic;\n\nnamespace Hardscope.EditorTools\n{\n    // Written by Tools/vfx/make_blasts.py together with the sheets: columns, rows, wide / tall, share under the ground, seconds; then by age: which picture, and how big the card is.\n    public static partial class FxBuilder\n    {\n        static readonly Dictionary<string, Film> Films = new()\n        {\n' + '\n'.join(lines) + '\n        };\n    }\n}\n')
    print(T, L.shape, M.shape, 'brightest light', round(float(top), 3), 'fastest', round(float(np.percentile(np.abs(np.stack(mv)), 99.8)), 3), 'of', most)

def look(s, sun, dust, soot, back, times, seconds, glow=9.0):
    """The strip: lit as Hardscope/Fx/Burst does it. sun: towards the sun in the picture's own axes (right, up, to the eye)."""
    L = np.array(sun, float); L /= np.linalg.norm(L); a = 1 - np.exp(-s[7]); a = np.clip(a, 0, 1); w = L ** 2; own = (s[0] if L[0] > 0 else s[1]) * w[0] + (s[2] if L[1] > 0 else s[3]) * w[1] + (s[4] * w[2] if L[2] > 0 else (1 - a) * w[2]); body = np.array(dust) * (1 - s[5][..., None]) + np.array(soot) * s[5][..., None]
    lit = body * (own[..., None] * np.array([5.0, 4.6, 4.0]) + s[2][..., None] * np.array([.42, .52, .70]) + s[3][..., None] * np.array([.30, .24, .17])); h = np.clip(s[6], 0, 1)[..., None]; fire = np.array([1, .50, .16]) * h ** 2 * glow + np.array([1, .9, .7]) * np.clip(h - .6, 0, 1) * glow * 2
    c = (lit + fire) * a[..., None] + np.asarray(back) * (1 - a[..., None]); c = c * (1 + c / 6) / (1 + c); return (np.clip(c, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)

def strip(name, pick=(0, 1, 2, 3, 5, 7, 10, 13, 17, 22, 27, 33, 40, 47), cols=7, size=200, sun=(0.62, 0.62, 0.35), out=None):
    s, j, times = shots(os.path.join(WORK, name)); pick = [min(i * len(s) // 48, len(s) - 1) for i in pick]; g = np.linspace(0, 1, s.shape[2])[:, None, None]; cut = 1 - RECIPES[name][0].ground; sky = np.where((g > cut) & (RECIPES[name][0].high == 0), np.array([.42, .34, .25]) * 1.4, np.array([.30, .42, .62]) * (1 - g) + np.array([.62, .55, .44]) * g) * np.ones((1, s.shape[3], 1))
    pics = [look(s[min(i, len(s) - 1)], sun, (.55, .45, .34), (.12, .10, .085), sky, times, 0) for i in pick]; H = int(size * s.shape[2] / s.shape[3]); pics = [np.asarray(Image.fromarray(p).resize((size, H), Image.LANCZOS)) for p in pics]
    while len(pics) % cols: pics.append(pics[0] * 0)
    Image.fromarray(np.vstack([np.hstack(pics[i:i + cols]) for i in range(0, len(pics), cols)])).save(out or os.path.join(WORK, name + '.jpg'), quality=90); a = 1 - np.exp(-s[:, 7])
    print('times', ' '.join(f'{times[min(i, len(times) - 1)]:.2f}' for i in pick)); print('cover', ' '.join(f'{x:.2f}' for x in a.mean((1, 2))[list(pick)]), 'heat', ' '.join(f'{x:.2f}' for x in s[:, 6].max((1, 2))[list(pick)]), 'light p99', np.round([np.percentile(s[:, k][a > .5], 99) for k in range(5)], 2))

if __name__ == '__main__':
    a = sys.argv[1:]; opt = lambda k, d: type(d)(a[a.index(k) + 1]) if k in a else d; name = a[0]; kind, seed, cells, px = RECIPES[name]
    if '--keep' not in a and '--out' not in a or '--new' in a: simulate(kind(opt('--seed', seed)), opt('--cells', cells), opt('--px', px), name)
    if '--out' in a: pack(name, opt('--out', '')); sys.exit()
    strip(name); strip(name, (2, 5, 12, 24), 4, 360 if kind.wide >= kind.tall else 300, out=os.path.join(WORK, name + '_big.jpg'))
