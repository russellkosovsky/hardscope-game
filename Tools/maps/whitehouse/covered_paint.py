"""Pictures of blood on linen: the sheets of the covered dead (T_SheetSoiled, painted from the shape covered.py gave them) and four decals for table cloths (T_LinenStain).
  S/venv/bin/python Tools/maps/whitehouse/covered_paint.py [sheets] [stains] [breath]
Blood in linen soaks: a wide soft border, brown-red, a pale ring of water outside it, a thin dark line where it dried last, and it runs downwards. Never black, never a hard edge: that is a cow hide."""
import os, sys, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom, map_coordinates
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..'); sys.path.insert(0, ROOT + '/Tools'); sys.path.insert(0, ROOT + '/Tools/characters')
from where import folder
import rig
RAW = folder('raw/whitehouse/bodies') + '/'; TEX = ROOT + '/Assets/Game/Maps/WhiteHouse/Textures/'
PALE, SOAK, DEEP, LINE = (np.array(c) for c in ((.50, .40, .31), (.335, .135, .095), (.215, .075, .052), (.20, .070, .050)))
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def mix(a, b, k): return a * (1 - k[..., None]) + np.asarray(b) * k[..., None]
def cloud(h, w, cell, seed, oct=4, rough=.55):
    """0 to 1, soft clouds; cell = pixels of the largest."""
    r = np.random.default_rng(seed); o = np.zeros((h, w)); a = 1; s = 0
    for _ in range(oct): c = max(2, cell); n = r.random((h // c + 4, w // c + 4)); y, x = np.mgrid[0:h, 0:w] / c; o += a * map_coordinates(n, [y + 1, x + 1], order=3); s += a; a *= rough; cell //= 2
    o /= s; return np.clip((o - .5) * 1.9 + .5, 0, 1)
def soak(c, img, al=None, strong=1.0):
    """c: how much blood has come here (0 to 1). Changes the picture, and an alpha if there is one."""
    halo = sm(.04, .22, c) * (1 - sm(.30, .5, c)); body = sm(.16, .56, c); core = sm(.55, .95, c); line = np.exp(-((c - .30) / .055) ** 2)
    img = mix(img, PALE, halo * .55 * strong); img = mix(img, SOAK, body * .90 * strong); img = mix(img, DEEP, core * .85 * strong); img = mix(img, LINE, line * .22 * strong)
    return img, (None if al is None else np.maximum(al, np.clip(halo * .34 + body * .93 + line * .12, 0, .95)))
def weave(h, w, seed): r = np.random.default_rng(seed); return gaussian_filter(r.random((h, w)), (0, 1.6)) * .5 + gaussian_filter(r.random((h, w)), (1.6, 0)) * .5 - .5
def sheets():
    W, H = 512, 1024; out = np.zeros((H, W * 2, 3))
    for half, n in enumerate('AB'):
        d = np.load(f'{RAW}Sheet{n}.npz'); G, X = d['G'], d['X']; J = lambda b: np.array([-X[rig.I[b]][2], X[rig.I[b]][0]]); ny, nx = G.shape[:2]; yy, xx = np.mgrid[0:H, 0:W]; gi = [np.clip((yy / H - .005) / .99, 0, 1) * (ny - 1), np.clip((xx / W - .01) / .98, 0, 1) * (nx - 1)]; P = [map_coordinates(G[..., k], gi, order=3) for k in range(3)]; z = P[2]
        z = gaussian_filter(z, 2.5)
        c = np.ones((H, W, 3)) * (.455, .445, .415); big, mid = cloud(H, W, 220, 5 + half), cloud(H, W, 60, 9 + half); c *= (.80 + .28 * big + .10 * mid)[..., None]; c *= (1 + weave(H, W, half) * .55)[..., None]
        ring = np.exp(-((cloud(H, W, 260, 21 + half) - .56) / .012) ** 2) + sm(.57, .66, cloud(H, W, 260, 21 + half)) * .35; c = mix(c, (.33, .27, .185), ring * .20)                                    # old water, brown at its edge
        wet = sm(.055, .010, z); c = mix(c, (.31, .29, .255), wet * (.25 + .45 * mid)); hem = np.minimum.reduce([yy / H, 1 - yy / H, (xx / W) * .55, (1 - xx / W) * .55]); c = mix(c, (.20, .17, .135), sm(.045, .0, hem) * (.35 + .6 * mid))          # damp where it lies on the ground, dirt at the hem
        for s, k in ((4, 26.), (11, 13.)): v = gaussian_filter(z, s * 1.6) - z; c *= (1 - np.clip(v * k, -.10, .34))[..., None]                                                                    # folds and the forms under it stay readable in flat light
        def at(p): D = (P[0] - p[0]) ** 2 + (P[1] - p[1]) ** 2; return np.unravel_index(D.argmin(), D.shape)
        def pool(p, r, seed, flat=1.0): q = at(p); wx, wy = (cloud(H, W, 70, seed) - .5) * .17, (cloud(H, W, 70, seed + 1) - .5) * .17; dx, dy = (xx - q[1]) / W * 1.62 + wx, ((yy - q[0]) / H * 2.02 + wy) * flat; return np.exp(-(np.hypot(dx, dy) / r) ** 2.1) * (.78 + .44 * cloud(H, W, 26, seed + 2))
        neck, hip = J('Neck'), J('Hips'); f = np.zeros((H, W)); rnd = np.random.default_rng(3 + half)
        if n == 'A': f = np.maximum(f, pool(neck + [-.07, -.13], .155, 31)); f = np.maximum(f, .62 * pool(neck + [.02, .15], .055, 35)); src = neck + [-.07, -.13]
        else: f = np.maximum(f, .92 * pool(hip + [.05, .20], .130, 41, 1.3)); f = np.maximum(f, .75 * pool(neck + [.01, .13], .060, 45)); src = hip + [.05, .20]
        gy, gx = np.gradient(gaussian_filter(z, 5)); run = np.zeros((H, W)); q0 = at(src)                                                                                                         # runs: down the slope of the cloth until it touches the ground
        for _ in range(9):
            a = rnd.uniform(0, 6.28); y, x = q0[0] + np.sin(a) * rnd.uniform(26, 60), q0[1] + np.cos(a) * rnd.uniform(26, 48); vy = vx = 0.; w = rnd.uniform(1.6, 3.2); L = rnd.uniform(60, 210)
            for t in range(int(L)):
                i, j = int(np.clip(y, 0, H - 1)), int(np.clip(x, 0, W - 1))
                if z[i, j] < .016: break
                g = np.array([gy[i, j], gx[i, j]]); m = np.linalg.norm(g)
                if m < 2e-5: break
                vy, vx = .7 * vy - .3 * g[0] / m, .7 * vx - .3 * g[1] / m; y, x = y + vy, x + vx; i, j = int(np.clip(y, 0, H - 1)), int(np.clip(x, 0, W - 1)); run[i, j] = max(run[i, j], w * (1 - .55 * t / L))
        r_ = np.zeros((H, W))
        for w in (1.2, 2.0, 2.8): r_ = np.maximum(r_, np.clip(gaussian_filter((run > w * .8).astype(float), w) * w * 2.7, 0, 1) * .62)
        f = np.maximum(f, r_ * (.7 + .5 * mid)); c, _ = soak(np.clip(f, 0, 1), c); out[:, half * W:half * W + W] = c
    Image.fromarray((np.clip(out, 0, 1) * 255).astype('u1')).save(TEX + 'T_SheetSoiled_BC.jpg', quality=92); print('T_SheetSoiled_BC.jpg')
def breath():
    """The sheet that breathes (Dread/SheetBody, a smooth shape 1.04 x 2.2 m, head above): the same linen as its neighbours, its folds only painted."""
    H, W = 1024, 512; y, x = np.mgrid[0:H, 0:W]; big, mid = cloud(H, W, 220, 105), cloud(H, W, 60, 109); c = np.ones((H, W, 3)) * (.455, .445, .415); c *= (.80 + .28 * big + .10 * mid)[..., None]; c *= (1 + weave(H, W, 3) * .55)[..., None]
    wy, wx = (cloud(H, W, 150, 111) - .5) * 190, (cloud(H, W, 150, 112) - .5) * 150; f = np.zeros((H, W))
    for a, s, k in ((.10, 74., 1.), (-.22, 121., .7), (.55, 167., .45)): t = ((x + wx) * np.cos(a) + (y + wy) * np.sin(a)) / s; f += k * (1 - np.abs(2 * (t % 1) - 1)) ** 5 * sm(.35, .75, cloud(H, W, 130, int(s)))
    c *= (1 - np.clip(gaussian_filter(np.roll(f, 4, 1), 2.5) - .8 * gaussian_filter(f, 2), -.10, .5) * .55)[..., None]; hem = np.minimum.reduce([y / H, 1 - y / H, x / W * .5, (1 - x / W) * .5]); c = mix(c, (.20, .17, .135), sm(.045, .0, hem) * (.35 + .6 * mid)); c = mix(c, (.31, .29, .255), sm(.16, .05, hem) * (.2 + .4 * mid))
    p = lambda cx, cy, r, s: np.exp(-(np.hypot(x - cx + (cloud(H, W, 70, s) - .5) * 90, (y - cy + (cloud(H, W, 70, s + 1) - .5) * 90) * .85) / r) ** 2.1) * (.78 + .44 * cloud(H, W, 26, s + 2)); c, _ = soak(np.clip(np.maximum(p(282, 318, 74, 121), .7 * p(262, 122, 26, 125)), 0, 1), c)
    Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1')).save(TEX + '../Dread/T_DreadSheet_BC.png'); print('T_DreadSheet_BC.png')
def stains():
    """2 x 2 cells: 0 a pool from above, 1 the edge of a table with runs, 2 a wipe of fingers; and 3, only because there was room, a pale hand under the ice of the fountain."""
    N = 512; A = np.zeros((N * 2, N * 2, 4)); y, x = np.mgrid[0:N, 0:N] / N; rnd = np.random.default_rng(12)
    def cell(k, f): f = np.clip(f, 0, 1) * sm(0, .03, x) * sm(1, .97, x) * sm(0, .02, 1 - y) * (sm(0, .03, y) if k != 1 else 1); c, a = soak(f, np.ones((N, N, 3)) * PALE, np.zeros((N, N))); c *= (.90 + .22 * cloud(N, N, 40, 60 + k))[..., None]; c *= (1 + weave(N, N, k) * .5)[..., None]; A[k // 2 * N:k // 2 * N + N, k % 2 * N:k % 2 * N + N] = np.concatenate([np.clip(c, 0, 1), (a * (.92 + .16 * cloud(N, N, 18, 80 + k)))[..., None]], 2)
    w = lambda s, c=110: (cloud(N, N, c, s) - .5); d = np.hypot((x - .47 + w(1) * .30) / .30, (y - .48 + w(2) * .30) / .25); d2 = np.hypot((x - .70 + w(3) * .2) / .13, (y - .66 + w(4) * .2) / .11); cell(0, np.maximum(np.exp(-d ** 2.4), .8 * np.exp(-d2 ** 2.2)) * (.80 + .4 * cloud(N, N, 30, 5)))
    f = np.exp(-(y / (.10 + .13 * cloud(N, N, 90, 7) * np.exp(-((x - .5) / .30) ** 2))) ** 2.2) * sm(.02, .16, x + w(8) * .1) * sm(.98, .84, x + w(9) * .1)
    for _ in range(13):
        x0, L, wd = rnd.normal(.5, .19), rnd.choice((.16, .22, .30, .45, .62, .80)) * rnd.uniform(.8, 1.1), rnd.uniform(.006, .013); path = x0 + (cloud(N, N, 150, rnd.integers(1e6))[:, :1] - .5) * .05 * y[:, :1] * 2; e = np.abs(x - path) / (wd * (1 + .9 * np.exp(-((y - L) / .02) ** 2)) * (1 - .35 * y / L.clip(.1) if hasattr(L, 'clip') else 1)); f = np.maximum(f, np.exp(-e ** 2) * sm(L + .012, L - .012, y) * (.60 + .35 * np.exp(-((y - L) / .05) ** 2)))
    cell(1, f); f = np.zeros((N, N))
    for i, (o, L) in enumerate(((0, .34), (.085, .46), (.165, .43), (.24, .30))): px = .34 + o + .10 * y ** 2 + w(20 + i) * .02; f = np.maximum(f, np.exp(-(np.abs(x - px) / .026) ** 2.6) * sm(.14, .19, y) * sm(.17 + L, .30, y) * (.40 + .55 * cloud(N, N, 24, 30 + i)))
    cell(2, np.maximum(f, .75 * np.exp(-(np.hypot((x - .47) / .10, (y - .17) / .07)) ** 2.4)))
    # 3 a hand that lies against the ice from below, the arm lost in the dark (the outline is the print in T_Decals)
    im = Image.open(TEX + 'T_Decals_BC.png').getchannel('A').crop((0, 512, 512, 1024)).resize((300, 300), Image.LANCZOS); hnd = np.zeros((N, N)); hnd[24:324, 116:416] = np.clip(gaussian_filter(np.asarray(im, float) / 255, 3) * 2.2, 0, 1); arm = np.exp(-(np.abs(x - (.545 + .10 * (y - .5))) / (.075 + .03 * y)) ** 4) * sm(.44, .50, y); hz = np.maximum(gaussian_filter(hnd, 3.0), .85 * gaussian_filter(arm, 6)); deep = sm(.30, .92, y) * .8; a = np.clip(hz * (1 - deep), 0, 1) * (.72 + .3 * cloud(N, N, 60, 90)); tone = np.array([.52, .55, .53]) * (.62 + .38 * gaussian_filter(hnd, 7))[..., None]; A[N:, N:] = np.concatenate([tone, (a * .80)[..., None]], 2)
    Image.fromarray((np.clip(A, 0, 1) * 255).astype('u1')).save(TEX + 'T_LinenStain_BC.png'); print('T_LinenStain_BC.png')
a = sys.argv[1:] or ['sheets', 'stains', 'breath']
if 'breath' in a: breath()
if 'stains' in a: stains()
if 'sheets' in a: sheets()
