"""Oil paint from plain renders and from noise: portraits (sitters.py), landscapes, a still life. Strokes are laid along the shapes in four passes, large to small, finest in the face; then canvas, cracks, brown varnish. Nobody in them ever lived.
  $VENV/python Tools/maps/whitehouse/paintings.py <folder of sitters.py> [name ...]     writes Textures/T_Art_<Name>_BC.jpg and one relief for all, T_Art_N.png"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter, sobel, map_coordinates
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from surfaces import N, sm, mix, normal, u8, lum, ROOT
TEX = ROOT + '/Assets/Game/Maps/WhiteHouse/Textures/'
def strokes(src, passes, seed, detail=None):
    """src: float picture. passes: (width, length, how different the canvas must be before a stroke is laid). Strokes follow the edges and take the colour of the picture under them."""
    H, W = src.shape[:2]; r = np.random.default_rng(seed); out = Image.fromarray(u8(gaussian_filter(src, (9, 9, 0)))); 
    for wd, ln, tol in passes:
        ref = gaussian_filter(src, (wd * .45, wd * .45, 0)); l = gaussian_filter(lum(ref), wd * .5); gx, gy = sobel(l, 1), sobel(l, 0); J = [gaussian_filter(a, wd * 1.2) for a in (gx * gx, gx * gy, gy * gy)]; ang = .5 * np.arctan2(2 * J[1], J[0] - J[2]) + np.pi / 2; coh = np.hypot(J[0] - J[2], 2 * J[1]) / (J[0] + J[2] + 1e-6); have = np.asarray(out, np.float32) / 255; err = gaussian_filter(np.abs(have - ref).sum(-1), wd * .4); d = ImageDraw.Draw(out)
        step = wd * .55; ys, xs = np.mgrid[0:H:step, 0:W:step]; P = np.stack([xs.ravel(), ys.ravel()], 1) + r.uniform(-step, step, (xs.size, 2)); r.shuffle(P)
        for x, y in P:
            i, j = int(np.clip(y, 0, H - 1)), int(np.clip(x, 0, W - 1)); t = tol * (1 if detail is None else (1.0 - .75 * detail[i, j]))
            if err[i, j] < t: continue
            c = np.clip(ref[i, j] * r.uniform(.955, 1.045) + r.normal(0, .008, 3), 0, 1); col = tuple(int(v * 255) for v in c); L = ln * r.uniform(.6, 1.2) * (.45 + .55 * coh[i, j]); pts = [(x, y)]
            for s in (1, -1):
                px, py = x, y; a0 = ang[i, j] + (0 if s > 0 else np.pi); q = []
                for _ in range(4):
                    ii, jj = int(np.clip(py, 0, H - 1)), int(np.clip(px, 0, W - 1)); a = ang[ii, jj]; a = a if np.cos(a - a0) > 0 else a + np.pi
                    if np.abs(ref[ii, jj] - ref[i, j]).sum() > .16: break
                    a0 = a; px += np.cos(a) * L / 8; py += np.sin(a) * L / 8; q.append((px, py))
                pts = q[::-1] + pts if s > 0 else pts + q
            w = max(1, wd * r.uniform(.7, 1.05)); d.line(pts, fill=col, width=int(round(w)), joint='curve')
            if w > 3: [d.ellipse([p[0] - w / 2, p[1] - w / 2, p[0] + w / 2, p[1] + w / 2], fill=col) for p in (pts[0], pts[-1])]
        out = out.filter(ImageFilter.GaussianBlur(.45))
    return np.asarray(out, np.float32) / 255
def varnish(a, seed, age=.6, dark=.35):
    """Two hundred years over candles: yellow, brown to the edges, a net of fine cracks, bloom, dirt in the weave."""
    H, W = a.shape[:2]; n = max(H, W); z = N(n, seed); f = lambda v: v[:H, :W]; y, x = np.mgrid[0:H, 0:W]; e = np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y)) / min(H, W); a = a * mix((1, 1, 1), (.96, .82, .56), np.full((H, W), age) * (.7 + .5 * f(z(1.7)))); a = a * (1 - dark * np.exp(-e / .16))[..., None]
    big = z.warp(z(1.3, lo=9), (z(1.2) - .5) * 26, (z(1.2) - .5) * 26); net = np.minimum(np.abs(big - .5), np.abs(z.warp(z(1.3, lo=9), (z(1.2) - .5) * 26, (z(1.2) - .5) * 26) - .5)); cr = f(np.exp(-(net / .0045) ** 2) * sm(.25, .7, z(1.6))); a = a * (1 - .42 * cr[..., None]); weave = (np.sin(x * np.pi / 1.5) * .5 + np.sin(y * np.pi / 1.5) * .5); return np.clip(a * (1 + .018 * weave[..., None]) + .012 * f(sm(.6, 1, z(1.5)))[..., None], 0, 1), cr
def grade(a): l = lum(a)[..., None]; a = a * np.array([1.03, 1.0, .93]); return np.clip(l + (a - l) * 1.08, 0, 1)
def out(a, name, size): Image.fromarray(u8(a)).resize(size, Image.LANCZOS).save(f'{TEX}T_Art_{name}_BC.jpg', quality=91); print('ok', name, flush=True)
def sockets(a, eyes):
    """Where sitters.py says the eyes are, only black is left, scraped into the paint: the game puts living ones in."""
    if not os.path.exists(eyes): return a
    import json; H, W = a.shape[:2]; y, x = np.mgrid[0:H, 0:W].astype(np.float32); z = N(max(H, W), 77)
    for ex, ey in json.load(open(eyes)): d = np.hypot((x - ex * W) / (W * .046), (y - (1 - ey) * H) / (H * .0215)) + (z(1.0)[:H, :W] - .5) * .22; a = mix(a, a * .42, sm(1.55, .9, d)); a = mix(a, (.006, .005, .005), sm(1.06, .86, d))
    return a
def portrait(folder, n):
    src = np.asarray(Image.open(f'{folder}/{n}.png').convert('RGB').resize((1000, 1250) if n != 'host' else (1080, 1440), Image.LANCZOS), np.float32) / 255; H, W = src.shape[:2]; y, x = np.mgrid[0:H, 0:W]; cy = .27 if n not in WOMEN else .30; face = np.exp(-(((x / W - .5) / .17) ** 2 + ((y / H - cy) / .17) ** 2) ** 2); src = np.clip(src * 1.08, 0, 1) ** .94
    z = N(max(H, W), sum(map(ord, n))); src = src + ((z(1.4)[:H, :W] - .5) * .05 * (1 - face))[..., None]; p = strokes(src, ((26, 90, .02), (13, 52, .055), (7, 26, .075), (3.4, 13, .085), (1.8, 7, .10)), len(n), face); p = mix(p, src, .42 * face); a, _ = varnish(grade(p), sum(map(ord, n)) + 3, .55, .40); a = sockets(a, f'{folder}/{n}.json'); out(a, n.capitalize(), (820, 1024) if n != 'host' else (1152, 1536))
WOMEN = ('widow', 'bride', 'governess', 'singer')
# ---------------------------------------------------------------- landscapes, from nothing but noise
def ridge(z, w, base, amp, beta, seed): r = np.random.default_rng(seed); f = np.fft.rfftfreq(w) * w; f[0] = 1; v = np.fft.irfft(np.fft.rfft(r.standard_normal(w)) * f ** -beta, w); v = (v - v.min()) / np.ptp(v); return base - amp * v
def sky(z, W, H, hor, top, low, glow, sun, cloud=.9, seed=0):
    y, x = np.mgrid[0:H, 0:W].astype(np.float32); t = np.clip(y / (hor * H), 0, 1); c = mix(top, low, t ** 1.3); d = np.hypot((x / W - sun[0]) * W / H, y / H - sun[1]); c = mix(c, glow, np.exp(-(d / .30) ** 1.5)); n = z.warp(z(2.35, 2.8, 1, 1), (z(2.1) - .5) * 120, (z(2.1) - .5) * 70)[:H, :W]; m = z(1.9, 2.2, 1)[:H, :W]; cl = sm(.42, .78, n + .10 * (m - .5)) * cloud; lit = np.clip(.45 + (n - np.roll(n, -46, 0)) * 2.6 + .3 * (m - .5), 0, 1); cc = mix(np.array(top) * .55, np.array(glow) * .98, np.clip(lit * .75 + .5 * np.exp(-(d / .5) ** 2) - .15, 0, 1)); return mix(c, cc, cl * (.75 + .25 * m)), x, y
def tree(d, x, y, h, r, cols, lean=0):
    d.line([(x, y), (x + lean * h * .4, y - h * .5), (x + lean * h, y - h * .8)], fill=cols[0], width=max(2, int(h * .045)))
    for i in range(620): a = r.uniform(0, 2 * np.pi); q = r.uniform(0, 1) ** .6; px = x + lean * h + np.cos(a) * q * h * .40; py = y - h * .72 + np.sin(a) * q * h * .33; s = h * r.uniform(.012, .040); k = np.clip(.5 - np.cos(a - .8) * -.0 + (-np.sin(a) * .5 - np.cos(a) * .35) * q + r.normal(0, .12), 0, 1); d.ellipse([px - s, py - s * .7, px + s, py + s * .7], fill=tuple(int(cols[1][j] * (1 - k) + cols[2][j] * k) for j in range(3)))
def land(name, W=1600, H=1100):
    r = np.random.default_rng(sum(map(ord, name))); z = N(1600, sum(map(ord, name))); kind = dict(River=('dusk', .52), Harbour=('sea', .55), Falls=('day', .46), Winter=('snow', .50), Storm=('storm', .58), Burning=('fire', .60))[name]; k, hor = kind
    pal = dict(dusk=((.30, .36, .42), (.86, .66, .40), (.98, .84, .54), (.70, .40)), sea=((.40, .48, .54), (.82, .76, .60), (.96, .88, .68), (.30, .34)), day=((.34, .44, .54), (.80, .78, .68), (.95, .90, .75), (.62, .20)), snow=((.44, .48, .52), (.78, .72, .64), (.90, .78, .60), (.75, .42)), storm=((.13, .15, .17), (.46, .44, .36), (.72, .66, .46), (.25, .50)), fire=((.055, .045, .045), (.36, .12, .035), (.98, .55, .16), (.46, .58)))[k]
    c, x, y = sky(z, W, H, hor, *pal[:3], pal[3], .95 if k != 'fire' else 1.); g = lambda v: v[:H, :W]
    for i, (b, am, dark) in enumerate(((hor + .01, .16, .62), (hor + .05, .11, .36), (hor + .10, .07, .20))):
        if k in ('sea', 'storm') and i > 0: break
        rd = ridge(z, W, b * H, am * H, 1.5 if i == 0 else 1.25, 40 + i + len(name)); m = sm(-1, 1.5, y - rd[None]); tint = np.array(pal[1]) * dark + np.array(pal[0]) * (dark * .45); tint = tint * (np.array([.95, 1.0, .82]) if k not in ('snow', 'fire') else 1); hi = np.array([.80, .82, .84]) * (dark + .30) if k == 'snow' else tint * 1.7; c = mix(c, mix(tint, hi, np.clip(g(z(1.2, 1.4, 1)) * 1.2 - .25, 0, 1)), m)
    wy = {'dusk': (.66, .84), 'sea': (hor, 1.), 'storm': (.62, 1.), 'snow': (.68, .82), 'day': (.72, .90), 'fire': (.80, .94)}[k]; s = np.clip((y / H - wy[0]) / .02, 0, 1) * np.clip((wy[1] - y / H + .05 * np.sin(x / W * 5 + 1)) / .02, 0, 1); mir = c[np.clip((2 * wy[0] * H - y - (g(z(.9, 9, 1)) - .5) * 26 * (y / H - wy[0]) / .2).astype(int), 0, H - 1), x.astype(int)]; c = mix(c, mir * np.array([.80, .84, .86]) + (g(z(.7, 14, 1))[..., None] - .5) * .16, s * .94)
    im = Image.fromarray(u8(c)); d = ImageDraw.Draw(im); fg = tuple(int(v * 255) for v in np.clip(np.array(pal[1]) * .16, 0, 1)); G = [(24, 20, 12), (26, 30, 16), (104, 96, 44)] if k != 'snow' else [(40, 34, 30), (70, 66, 64), (210, 212, 214)]
    if k == 'fire': G = [(10, 8, 7), (12, 9, 8), (120, 52, 18)]
    if k not in ('sea', 'storm'):
        for i in range(12): tx = r.uniform(0, 1); side = tx < .28 or tx > .74; th = r.uniform(.07, .13) if not side else r.uniform(.18, .34); tree(d, tx * W, (.70 + .12 * r.random() + (.12 if side else 0)) * H, th * H, r, G, r.uniform(-.12, .12))
        for i in range(2): tree(d, (.09 if i == 0 else .93) * W, 1.0 * H, .72 * H, r, G, .10 if i == 0 else -.12)
        for i in range(900): px, py = r.uniform(0, W), H - abs(r.normal(0, .055)) * H; d.line([(px, py), (px + r.uniform(-9, 9), py - r.uniform(8, 34))], fill=tuple(int(v * r.uniform(.6, 1.5)) for v in G[1]), width=3)
    if k in ('sea', 'storm'):
        for sx, sz in (((.60, .30), (.24, .16), (.86, .10)) if k == 'sea' else ((.58, .22),)):
            by, h, X = (.66 if sz > .2 else .585 if k == 'sea' else .74) * H, sz * H, sx * W; hull = (34, 26, 20); d.polygon([(X - h * .62, by - h * .10), (X + h * .70, by - h * .16), (X + h * .56, by + h * .05), (X - h * .50, by + h * .05)], fill=hull); d.line([(X - h * .55, by - h * .05), (X + h * .62, by - h * .09)], fill=(196, 180, 140), width=max(2, int(h * .02)))
            for mx, mh in ((-.36, .72), (.02, .95), (.38, .78)):
                d.line([(X + mx * h, by), (X + mx * h, by - mh * h)], fill=hull, width=max(2, int(h * .018)))
                for q in range(3): t0 = by - h * (.16 + q * mh * .27); w = h * (.17 - .035 * q); hh = h * mh * .22; bl = h * .05; sh = 1 - .12 * q; col = tuple(int(v * sh) for v in ((222, 204, 164) if k == 'sea' else (150, 142, 120))); d.polygon([(X + mx * h - w, t0), (X + mx * h + w, t0 - 3), (X + mx * h + w * .86 + bl, t0 - hh * .5), (X + mx * h + w * .8, t0 - hh), (X + mx * h - w * .8, t0 - hh + 3), (X + mx * h - w * .86 + bl, t0 - hh * .5)], fill=col)
            d.line([(X + h * .70, by - h * .16), (X + h * .98, by - h * .30)], fill=hull, width=max(2, int(h * .014)))
    if k == 'day':
        for i in range(700): t = r.random(); px = (.47 + .035 * r.normal()) * W; y0 = (.47 + .20 * t) * H; d.line([(px, y0), (px + r.uniform(-3, 3), y0 + r.uniform(20, 60))], fill=tuple(int(v) for v in np.array([226, 226, 214]) * r.uniform(.78, 1.05)), width=3)
        for i in range(500): px = (.47 + .07 * r.normal()) * W; py = (.72 - abs(r.normal(0, .02))) * H; s_ = r.uniform(4, 14); d.ellipse([px - s_, py - s_ * .5, px + s_, py + s_ * .5], fill=(214, 214, 204))
    if k in ('fire', 'dusk', 'snow'):  # a white house, on fire in one of them
        X, Y, s_ = (.46 if k == 'fire' else .60 if k == 'dusk' else .38) * W, (.765 if k == 'fire' else .645 if k == 'dusk' else .66) * H, (.23 if k == 'fire' else .055 if k == 'dusk' else .08) * W; wall = (196, 150, 104) if k == 'fire' else (222, 208, 180) if k == 'dusk' else (206, 196, 180); hot = (255, 196, 84) if k != 'dusk' else (92, 80, 66)
        d.rectangle([X - s_, Y - s_ * .42, X + s_, Y], fill=wall); d.rectangle([X - s_ * 1.03, Y - s_ * .46, X + s_ * 1.03, Y - s_ * .42], fill=tuple(int(v * .8) for v in wall)); d.pieslice([X - s_ * .28, Y - s_ * .56, X + s_ * .28, Y - s_ * .30], 180, 360, fill=tuple(int(v * .9) for v in wall)); [d.rectangle([X - s_ * .25 + i * s_ * .1 - s_ * .012, Y - s_ * .42, X - s_ * .25 + i * s_ * .1 + s_ * .012, Y], fill=tuple(int(v * 1.05) if v < 240 else v for v in wall)) for i in range(6)]
        for i in range(11):
            for j in range(2): q = X - s_ * .91 + i * s_ * .182; d.rectangle([q - s_ * .034, Y - s_ * (.36 - .19 * j), q + s_ * .034, Y - s_ * (.25 - .19 * j)], fill=hot)
        if k == 'fire':
            im = im.convert('RGB'); a = np.asarray(im, np.float32) / 255; fl = z.warp(z(1.25, 3.2, 1), (z(1.3) - .5) * 60, (z(1.3) - .5) * 90)[:H, :W]; hgt = np.exp(-((x - X) / (s_ * .95)) ** 4) * np.clip(1 - (Y - s_ * .40 - y) / (s_ * .95), 0, 1) * (y < Y - s_ * .30); f = np.clip(fl * 2.1 * hgt - .26, 0, 1); a = mix(a, (.93, .30, .05), sm(0, .30, f)); a = mix(a, (1., .72, .25), sm(.18, .55, f)); a = mix(a, (1., .95, .70), sm(.45, .9, f)); sm_ = g(z(1.6, 1, 1.4)) * np.exp(-((x - X - .16 * W * (1 - y / H)) / (s_ * 1.3)) ** 2) * np.clip((Y - s_ * .9 - y) / (.2 * H), 0, 1); a = mix(a, (.035, .025, .022), np.clip(sm_ * 1.4, 0, .85)); im = Image.fromarray(u8(a))
    c = np.asarray(im.filter(ImageFilter.GaussianBlur(1.0)), np.float32) / 255; p = strokes(c, ((24, 80, .02), (12, 46, .05), (6, 24, .07), (3, 12, .09)), 5); a, _ = varnish(grade(p), len(name) + 31, .50, .34); out(a, name, (1024, 704))
def still(name='Still', W=1300, H=1000):
    """Fruit, a skull-white jug, a candle that has just gone out."""
    r = np.random.default_rng(9); y, x = np.mgrid[0:H, 0:W].astype(np.float32); z = N(1300, 77); g = lambda v: v[:H, :W]; c = mix((.115, .080, .050), (.018, .013, .010), sm(.0, .75, np.hypot((x / W - .42), (y / H - .45)))); tb = sm(-2, 3, y - .70 * H - 6 * np.sin(x / 90)); c = mix(c, mix((.17, .075, .040), (.05, .022, .014), g(z(1.2, 6, 1))), tb); cloth = sm(-3, 6, y - (.74 * H + 40 * np.sin(x / 130 + .6))) * sm(.18, .20, x / W) * sm(.80, .76, x / W); c = mix(c, mix((.72, .67, .56), (.20, .17, .13), g(z(1.5, 1, 2))), cloth)
    def ball(cx, cy, rx, ry, col, gloss=.6, bump=0): 
        nonlocal c; u, v = (x - cx) / rx, (y - cy) / ry; d2 = u * u + v * v; m = sm(1.02, .97, d2); nz = np.sqrt(np.clip(1 - d2, 0, 1)); li = np.clip(-.55 * u - .55 * v + .63 * nz, 0, 1); sh = .05 + .95 * li ** 1.2 + .10 * np.clip(u * .7 + .2, 0, 1) * (1 - nz); q = np.array(col) * (sh * (1 + bump * (g(z(.8)) - .5)))[..., None] + gloss * (np.clip(-.45 * u - .50 * v + .74 * nz, 0, 1) ** 46)[..., None]; s_ = np.exp(-(((x - cx - rx * .6) / (rx * 1.25)) ** 2 + ((y - cy - ry * .85) / (ry * .35)) ** 2)); c = c * (1 - .75 * s_ * (1 - m))[..., None]; c = mix(c, np.clip(q, 0, 1), m)
    ball(860, 560, 125, 175, (.80, .78, .70), .8); ball(860, 400, 62, 40, (.62, .60, .53), .3); ball(860, 394, 46, 22, (.05, .045, .04), 0)
    for a in ((560, 640, 88, 80, (.66, .10, .05)), (420, 690, 84, 78, (.72, .36, .06)), (650, 720, 80, 74, (.52, .42, .08)), (505, 745, 74, 68, (.58, .06, .06)), (325, 760, 58, 54, (.70, .50, .14))): ball(*a, .5, .25)
    for i in range(34): a = r.uniform(0, 1); ball(985 + r.normal(0, 48), 735 + r.normal(0, 26) + a * 14, 23, 23, (.10, .035, .10) if i % 4 else (.20, .07, .16), .7)
    m = sm(14, 11, np.abs(x - 235)) * sm(395, 400, y) * sm(735, 730, y); c = mix(c, mix((.80, .74, .58), (.22, .18, .12), sm(-12, 14, x - 235)), m); ball(235, 745, 66, 20, (.50, .34, .12), .9); smk = np.exp(-((x - 238 - 26 * np.sin(y / 46) * (1 - y / 400)) / (5 + (400 - y) * .05)) ** 2) * sm(400, 380, y) * sm(60, 260, y); c = mix(c, (.42, .40, .37), smk * .42)
    p = strokes(np.clip(c, 0, 1), ((22, 70, .02), (11, 40, .05), (5.5, 20, .07), (2.6, 10, .09)), 6); a, _ = varnish(grade(p), 12, .55, .30); out(a, name, (1024, 788))
def relief():
    z = N(1024, 5); y, x = np.mgrid[0:1024, 0:1024]; h = .5 + .10 * np.sin(x * np.pi / 2) * np.cos(y * np.pi / 2) + .28 * z(1.0, 5, 1) + .20 * z(.9, 1, 4) + .18 * z(1.4); Image.fromarray(u8(normal(h, 1.0, .0022))).save(TEX + 'T_Art_N.png', optimize=True)
if __name__ == '__main__':
    fo = sys.argv[1]; want = sys.argv[2:]; L = ['River', 'Harbour', 'Falls', 'Winter', 'Storm', 'Burning']; names = want or [f[:-4] for f in sorted(os.listdir(fo)) if f.endswith('.png')] + L + ['Still']
    for n in names: land(n) if n in L else still() if n == 'Still' else portrait(fo, n)
    relief()
