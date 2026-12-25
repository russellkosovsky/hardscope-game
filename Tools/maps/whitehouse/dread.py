"""Pictures for the moving ruin (WhiteHouse/Dread), all drawn here: torn net curtain, dirty plastic sheet, four sheets of paper, broken plaster around a hole. (The stained sheet of the one who breathes: covered_paint.py breath)
  $(python3 -I Tools/where.py python) -I Tools/maps/whitehouse/dread.py [name ...]"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
OUT = 'Assets/Game/Maps/WhiteHouse/Dread'
def noise(h, w, cell, seed, octaves=5, wrap=True):
    r = np.random.default_rng(seed); out = np.zeros((h, w)); amp = 1; tot = 0
    for o in range(octaves):
        c = max(2, cell >> o); g = r.random((max(1, h // c), max(1, w // c))); out += amp * nd.zoom(g, (h / g.shape[0], w / g.shape[1]), order=3, mode='grid-wrap' if wrap else 'nearest', grid_mode=wrap)[:h, :w]; tot += amp; amp *= .5
    out /= tot; return np.clip((out - out.min()) / (np.ptp(out) + 1e-9), 0, 1)
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def save(name, rgb, a=None):
    rgb = np.clip(rgb, 0, 1); im = (np.dstack([rgb, a]) if a is not None else rgb); Image.fromarray((np.clip(im, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{OUT}/T_Dread{name}_BC.png'); print(name)

def cloth(name='Cloth', seed=0, red=False):
    # u across the window, v up. Whole at the rod, ever more torn towards the hem.
    h, w = 1024, 512; y, x = np.mgrid[0:h, 0:w]; up = 1 - y / h; n = noise(h, w, 128, 3 + seed); f = noise(h, w, 32, 5 + seed); long_ = nd.zoom(np.random.default_rng(8 + seed).random((8, 64)), (h / 8, w / 64), order=3)[:h, :w]
    hem = (0.10, 0.03, 0.22)[seed // 10 % 3] + 0.20 * nd.zoom(np.random.default_rng(4 + seed).random(18), w / 18, order=3)[:w][None, :] * (0.6 + 0.8 * f); a = smooth(hem - 0.006, hem + 0.006, up)
    slit = np.zeros((h, w))
    r = np.random.default_rng(12 + seed)
    for _ in range((3, 6, 4)[seed // 10 % 3]):
        cx = r.uniform(.08, .92) * w; top = r.uniform(.25, .72); wide = r.uniform(3, 17); mid = cx + np.cumsum(r.normal(0, .55, h)); mid = nd.gaussian_filter1d(mid, 14); t = np.clip((top - up[:, 0]) / top, 0, 1); slit = np.maximum(slit, (np.abs(x - mid[:, None]) < (wide * t ** .8)[:, None]) * (t[:, None] > 0))
    holes = (n * .6 + f * .4) > ((0.76, 0.70, 0.80)[seed // 10 % 3] + 0.16 * up)
    keep = nd.gaussian_filter(1 - np.maximum(slit, holes), .8); a = a * keep
    folds = 0.86 + 0.14 * np.sin(x / w * np.pi * 26 + n * 3); dirt = smooth(.35, .0, up) * (.4 + .6 * f); water = smooth(.45, .8, long_) * smooth(.1, .5, up)
    rgb = np.array([.74, .72, .66]) * folds[..., None] * (1 - .55 * dirt[..., None] * np.array([.8, .95, 1.1])) * (1 - .28 * water[..., None] * np.array([.6, .9, 1.2]))
    if red: blood = smooth(.62, .75, noise(h, w, 170, 21)) * smooth(.12, .2, up) * smooth(.5, .35, up); rgb = rgb * (1 - blood[..., None]) + np.array([.20, .035, .025]) * blood[..., None]
    weave = .5 + .5 * np.sin(x * 2.1) * np.sin(y * 2.1); save(name, rgb * (.93 + .07 * weave[..., None]), np.clip(a, 0, 1))
def cloths(): cloth(); cloth('ClothB', 10); cloth('ClothC', 20); cloth('ClothRed', 0, True)
def plastic():
    h, w = 1024, 512; y, x = np.mgrid[0:h, 0:w]; n = noise(h, w, 160, 31); f = noise(h, w, 24, 32); long_ = nd.zoom(np.random.default_rng(9).random((5, 50)), (h / 5, w / 50), order=3)[:h, :w]; up = 1 - y / h
    a = np.ones((h, w)); r = np.random.default_rng(3)
    for c in (.27, .52, .77): mid = c * w + 5 * np.sin(y[:, 0] / 90 + c * 9); a *= 1 - (np.abs(x - mid[:, None]) < (1.6 * smooth(.9, .2, up) * (n > .42)))
    a *= smooth(.02 + .03 * f, .035 + .03 * f, up); rgb = np.array([.55, .56, .52]) * (.8 + .3 * n[..., None]) * (1 - .35 * long_[..., None] ** 2)
    m = np.zeros((h, w))
    def smear(cx, cy, dx, dy, k):  # a hand that slid down
        nonlocal m
        for i, (fx, fy) in enumerate([(-34, -44), (-14, -60), (8, -60), (28, -46), (0, 0), (-10, 10), (12, 8), (46, -6)]):
            rad = 9 if i < 4 or i == 7 else 24
            for s in np.linspace(0, 1, 60): d = np.hypot(x - (cx + fx * k + dx * s), y - (cy + fy * k + dy * s)); m = np.maximum(m, smooth(rad * k * (1 - .4 * s), rad * k * .6 * (1 - .4 * s), d) * (1 - .8 * s) * (.55 + .45 * f))
    smear(330, 420, 24, 190, .8); smear(170, 520, -12, 120, .75)
    rgb = rgb * (1 - m[..., None]) + np.array([.17, .02, .015]) * m[..., None]; dirt = smooth(.25, 0, up) * f; save('Plastic', rgb * (1 - .6 * dirt[..., None]), a)
def paper():
    # four sheets, 2 x 2: a typed page, a form, a page with a stain, a burnt one
    s = 256; im = np.zeros((2 * s, 2 * s, 4)); r = np.random.default_rng(5)
    for i in range(4):
        c = np.ones((s, s, 3)) * np.array([.80, .77, .69]) * (.9 + .1 * noise(s, s, 64, 40 + i)[..., None]); y, x = np.mgrid[0:s, 0:s]; a = ((x > 40) & (x < 216) & (y > 6) & (y < 250)).astype(float)
        for ln in range(26 if i != 1 else 12):
            yy = 26 + ln * (8 if i != 1 else 17); xx = 54
            if i == 1: c[yy:yy + 1, 54:204] *= .45
            while xx < 200 - r.integers(0, 60): wd = r.integers(4, 17); c[yy + 2:yy + 5, xx:xx + wd] *= .42; xx += wd + 4
        if i == 2: st = smooth(.5, .62, noise(s, s, 90, 77)); c = c * (1 - .85 * st[..., None]) + np.array([.19, .03, .02]) * .85 * st[..., None]
        if i == 3: e = (x + y * .8) / s + .35 * noise(s, s, 50, 66); burnt = smooth(1.05, 1.25, e); a *= 1 - smooth(1.28, 1.31, e); c *= 1 - .93 * burnt[..., None]
        im[(i // 2) * s:(i // 2 + 1) * s, (i % 2) * s:(i % 2 + 1) * s] = np.dstack([c, a])
    save('Paper', im[..., :3], im[..., 3])
def hole():
    # broken plaster round a hole; the middle is black, laths in it
    s = 1024; y, x = np.mgrid[0:s, 0:s]; u = (x / s - .5) * 2; v = (y / s - .5) * 2; ang = np.arctan2(v, u); n = noise(s, s, 200, 90, 6); d = np.hypot(u / .80, v / .62) + (n - .5) * .55
    core = smooth(.80, .77, d); brick = smooth(.98, .955, d); a = smooth(1.10 + .1 * n, 1.02 + .1 * n, d); f = noise(s, s, 40, 91)
    row = np.floor(y / 62); bx = (x + (row % 2) * 70) % 140; mortar = ((y % 62) < 8) | (bx < 8); br = np.where(mortar[..., None], np.array([.30, .28, .25]), np.array([.30, .13, .09]) * (.6 + .7 * nd.zoom(np.random.default_rng(2).random((17, 9)), (s / 17, s / 9), order=0)[:s, :s, None])) * (.6 + .6 * f[..., None])
    pl = np.array([.56, .53, .47]) * (.62 + .5 * f[..., None]); rgb = pl * (1 - brick[..., None]) + br * brick[..., None]
    lath = ((y % 92) < 34) & (noise(s, s, 256, 95) > .32); inner = np.where(lath[..., None], np.array([.055, .042, .03]) * (.5 + f[..., None]), 0.0) * smooth(.35, .75, d)[..., None]; rgb = rgb * (1 - core[..., None]) + inner * core[..., None]
    lip = np.clip(nd.gaussian_filter(core, 7) - core, 0, 1) + np.clip(nd.gaussian_filter(brick, 5) - brick, 0, 1); rgb *= (1 - .8 * lip)[..., None]
    claw = np.zeros((s, s)); r = np.random.default_rng(6)
    for k in range(3):
        cx, cy = r.uniform(200, 800), r.uniform(690, 800)
        for i in range(4): p = np.abs((x - cx - i * 22) - (y - cy) * .22 + 5 * np.sin(y / 23 + i)); claw = np.maximum(claw, smooth(4, 1.5, p) * smooth(0, 30, y - cy) * smooth(170, 60, y - cy))
    rgb = rgb * (1 - .8 * claw[..., None] * (1 - core[..., None])) + np.array([.14, .015, .01]) * .8 * (claw * (1 - core))[..., None]; save('Hole', rgb, a)
def gone(who='Widow'):
    """The same painting without the sitter: what is dark behind him is grown inwards."""
    im = np.asarray(Image.open(f'Assets/Game/Maps/WhiteHouse/Textures/T_Art_{who}_BC.jpg').convert('RGB')).astype(float) / 255; h, w, _ = im.shape; y, x = np.mgrid[0:h, 0:w]; u = x / w - .5; v = y / h
    body = np.maximum(smooth(1.05, .95, np.hypot(u / .25, (v - .33) / .24)), smooth(1.05, .95, np.hypot(u / .47, (v - 1.0) / .56))); hold = body < .02; base = im * hold[..., None]; k = hold.astype(float); out = np.zeros_like(im); wt = np.zeros((h, w))
    for s in (200, 90, 40, 16): g = nd.gaussian_filter(k, s); c = np.dstack([nd.gaussian_filter(base[..., i], s) for i in range(3)]) / (g[..., None] + 1e-5); m = np.clip(g * 6, 0, 1)[..., None]; out = out * (1 - m) + c * m
    grain = im - np.dstack([nd.gaussian_filter(im[..., i], 5) for i in range(3)]); grain = np.where(hold[..., None], grain, np.roll(grain, w // 2, 1) * .5); fill = out * (.86 + .2 * noise(h, w, 128, 7)[..., None]) + np.clip(grain, -.03, .03); m = nd.gaussian_filter(1 - k, 9)[..., None]; save('Gone', im * (1 - m) + fill * m)
def char():
    # burnt wood, once round (u) and once along a beam of 2.6 m (v): cracked into scales, fire left in the cracks at both ends only
    h, w = 1024, 512; r = np.random.default_rng(17); pts = r.random((900, 2)); best = np.full((h, w), 9.); second = np.full((h, w), 9.); y, x = np.mgrid[0:h, 0:w]; x = x / w; y = y / h
    for px, py in pts: dx = np.abs(x - px); dx = np.minimum(dx, 1 - dx) * .72; dy = np.abs(y - py) * 1.7; d = np.hypot(dx, dy); second = np.where(d < best, best, np.minimum(second, d)); best = np.minimum(best, d)
    crack = smooth(.0075, .001, second - best); f = noise(h, w, 24, 71); n = noise(h, w, 128, 72); rgb = np.array([.075, .068, .064]) * (.5 + .9 * f[..., None]) * (1 - .7 * crack[..., None]); ash = smooth(.62, .8, n) * (.3 + .7 * f); rgb = rgb * (1 - .6 * ash[..., None]) + .6 * ash[..., None] * np.array([.30, .29, .28]) * (.6 + .4 * f[..., None]); save('Char', rgb)
    ends = np.maximum(smooth(.30, .04, y), .8 * smooth(.76, .97, y)); hot = np.clip(ends * 1.3 - .75 * noise(h, w, 100, 73), 0, 1); g = np.clip(nd.gaussian_filter(crack, 1.1) * hot * 1.3 + .12 * nd.gaussian_filter(crack, 7) * hot, 0, 1); Image.fromarray((np.dstack([g, g, g]) * 255).astype(np.uint8)).save(f'{OUT}/T_DreadCharGlow.png')
def shadow(src='.swarm/sil'):
    """Eight steps of a walk, white on black, one beside the other: from the pictures of app.py play DreadSilhouette .swarm/sil"""
    if not os.path.exists(f'{src}/walk_0.png'): print('shadow: no pictures in', src, '- left as it is'); return
    n = 256; out = np.zeros((n, 8 * n))
    for i in range(8):
        im = np.asarray(Image.open(f'{src}/walk_{i}.png').convert('RGB')).astype(float) / 255; body = 1 - smooth(.25, .6, im[..., 1] - np.maximum(im[..., 0], im[..., 2])); out[:, i * n:(i + 1) * n] = np.asarray(Image.fromarray((body * 255).astype(np.uint8)).resize((n, n), Image.LANCZOS)) / 255.
        out[:, i * n:i * n + 3] = out[:, (i + 1) * n - 3:(i + 1) * n] = 0
    Image.fromarray((out * 255).astype(np.uint8)).save(f'{OUT}/T_DreadShadow.png'); print('Shadow')
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); all_ = dict(cloth=cloths, plastic=plastic, paper=paper, hole=hole, gone=gone, char=char, shadow=shadow)
    for n in sys.argv[1:] or all_: all_[n]()
