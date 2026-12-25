"""Pictures for the White House props: clock and watch dials, our seal (an eagle over a key, ring of 13 stars), carpets, leather with gold lines, screens, labels, newspapers, decals. All drawn here. Fonts: SIL OFL, from the raw folder.
  $VENV/python Tools/maps/whitehouse/textures.py [name ...]     writes Textures/T_*; pictures.json lists the materials"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from surfaces import N, sm, mix, normal, u8, leaf, small, ROOT, OUT
from where import FONTS
TEX = ROOT + '/Assets/Game/Maps/WhiteHouse/Textures/'; os.makedirs(TEX, exist_ok=True); ALL = {}
def pic(f): ALL[f.__name__] = f; return f
def font(n, s): return ImageFont.truetype(FONTS + n, int(s))
def arr(im): return np.asarray(im.convert('RGB'), np.float32) / 255
def jpg(a, name, n=None, q=91): im = Image.fromarray(u8(a)) if isinstance(a, np.ndarray) else a; (im.resize((n, n) if isinstance(n, int) else n, Image.LANCZOS) if n else im).save(f'{TEX}T_{name}_BC.jpg', quality=q); print('ok', name, flush=True)
def png(rgb, al, name, n=None): im = Image.fromarray(np.dstack([u8(rgb), u8(al)]), 'RGBA'); (im.resize((n, n) if isinstance(n, int) else n, Image.LANCZOS) if n else im).save(f'{TEX}T_{name}_BC.png', optimize=True); print('ok', name, flush=True)
def aged(a, seed, k=.5, tone=(.86, .74, .52)): z = N(a.shape[0], seed); return a * mix((1, 1, 1), tone, np.clip(sm(.35, 1, z(1.8)) * k + sm(.6, .9, z(1.2)) * k * .4, 0, 1)) * (.96 + .06 * z(.8))[..., None]
ROMAN = 'XII I II III IIII V VI VII VIII IX X XI'.split()
def dial(size, face, ink, name_font='LobsterTwo-BoldItalic.ttf', numerals=True):
    S = size; im = Image.new('RGB', (S, S), face); d = ImageDraw.Draw(im); c = S / 2; f = font('Archivo.ttf', S * .092); o = lambda r, w: d.ellipse([c - r, c - r, c + r, c + r], outline=ink, width=int(w))
    o(S * .478, S * .004); o(S * .448, S * .003); o(S * .30, S * .002)
    for i in range(60): a = i * math.pi / 30; r0, r1 = S * .450, S * .476; big = i % 5 == 0; d.line([c + math.sin(a) * r0, c - math.cos(a) * r0, c + math.sin(a) * r1, c - math.cos(a) * r1], fill=ink, width=int(S * (.012 if big else .004)))
    for i, t in enumerate(ROMAN):
        w = int(S * .24); g = Image.new('L', (w, w)); gd = ImageDraw.Draw(g); x = w / 2; widths = [f.getlength(q) * .62 for q in t]; x -= sum(widths) / 2; h = S * .105; y0, y1 = w / 2 - h / 2, w / 2 + h / 2; th = S * .017; tn = S * .006
        for q, wd in zip(t, widths):  # drawn, not typed: thick and thin strokes with serifs
            wd = dict(I=.024, V=.062, X=.062)[q] * S; m = x + wd / 2
            if q == 'I': gd.rectangle([m - th / 2, y0, m + th / 2, y1], fill=255); gd.rectangle([m - th, y0, m + th, y0 + tn], fill=255); gd.rectangle([m - th, y1 - tn, m + th, y1], fill=255)
            if q == 'V': gd.polygon([(x, y0), (x + th * 1.1, y0), (m + th * .55, y1), (m - th * .3, y1)], fill=255); gd.polygon([(x + wd - tn, y0), (x + wd, y0), (m + th * .3, y1), (m, y1)], fill=255); gd.rectangle([x - tn, y0, x + wd + tn, y0 + tn], fill=255)
            if q == 'X': gd.polygon([(x, y0), (x + th * 1.1, y0), (x + wd, y1), (x + wd - th * 1.1, y1)], fill=255); gd.polygon([(x + wd - tn, y0), (x + wd, y0), (x + tn, y1), (x, y1)], fill=255); gd.rectangle([x - tn, y0, x + wd + tn, y0 + tn], fill=255); gd.rectangle([x - tn, y1 - tn, x + wd + tn, y1], fill=255)
            x += wd + S * .006
        a = i * 30; g = g.rotate(-a, resample=Image.BICUBIC); r = S * .376; px, py = c + math.sin(math.radians(a)) * r, c - math.cos(math.radians(a)) * r; im.paste(Image.new('RGB', (w, w), ink), (int(px - w / 2), int(py - w / 2)), g)
    return im, d
@pic
def ClockDial():
    im, d = dial(1024, (236, 228, 206), (26, 22, 20)); c = 512
    for k in range(8): a = k * math.pi / 4; leaf(d, c + math.sin(a) * 60, c - math.cos(a) * 60, a, 150, 17, 0, 4, fill=(150, 116, 58), rib=(236, 228, 206))
    for k in range(3): d.ellipse([c - 60 + k * 8, c - 60 + k * 8, c + 60 - k * 8, c + 60 - k * 8], outline=(150, 116, 58), width=3)
    a = aged(arr(im), 3, .55); z = N(1024, 4); crack = np.exp(-(np.abs(z.warp(z(2.0), (z(1.6) - .5) * 60, (z(1.6) - .5) * 60) - .5) / .0014) ** 2) * sm(.4, .7, z(1.8)); jpg(mix(a, (.30, .22, .14), crack * .7), 'ClockDial')
@pic
def WatchDial():
    im, d = dial(1024, (232, 222, 198), (24, 20, 18)); a = aged(arr(im), 7, .8, (.62, .44, .26)); z = N(1024, 8); r = np.hypot(z.x - 512, z.y - 512) / 512; burn = sm(.35, 1.05, r * .62 + z(1.7) * .55 + (z.x - z.y) / 2600); a = mix(a, (.15, .085, .045), burn * .95); a = mix(a, (.03, .025, .022), sm(.75, 1, burn)); crack = np.exp(-(np.abs(z.warp(z(2.0), (z(1.6) - .5) * 60, (z(1.6) - .5) * 60) - .5) / .0022) ** 2); jpg(mix(a, (.08, .05, .035), crack * .8), 'WatchDial', 512)
def eagle_key(S=1024, ink=255, bg=0, stars=True, ring=True):
    """Our seal as a mask: an eagle with raised wings, a key in its claws, thirteen stars around."""
    k = S / 1024; im = Image.new('L', (S, S), bg); d = ImageDraw.Draw(im); c = S / 2; p = lambda *a: [v * k for v in a]
    L = lambda x, y, a, l, w, b=0, n=0: leaf(d, x * k, y * k, a, l * k, w * k, b, n, fill=ink, rib=bg)
    if ring:
        for r, w in ((500, 10), (478, 4), (372, 4)): d.ellipse(p(512 - r, 512 - r, 512 + r, 512 + r), outline=ink, width=max(1, int(w * k)))
    if stars:
        for i in range(13):
            a = i * 2 * math.pi / 13; x, y = 512 + math.sin(a) * 425, 512 - math.cos(a) * 425; d.polygon([(k * (x + math.sin(a + j * math.pi / 5) * (34 if j % 2 == 0 else 14)), k * (y - math.cos(a + j * math.pi / 5) * (34 if j % 2 == 0 else 14))) for j in range(10)], fill=ink)
    for s in (-1, 1):
        for i in range(9): t = i / 8; L(512 + s * (60 + 92 * t), 470 - 60 * t, s * (2.25 - 1.95 * t), 150 + 90 * t, 15 + 3 * t, -s * .35, 0)
        for i in range(7): t = i / 6; L(512 + s * (46 + 84 * t), 462 - 66 * t, s * (2.2 - 1.75 * t), 92 + 46 * t, 13, -s * .3, 0)
        d.line([(512 * k + s * 40 * k, 452 * k), (512 * k + s * 110 * k, 392 * k), (512 * k + s * 160 * k, 395 * k)], fill=ink, width=int(20 * k), joint='curve')
        for i in range(4): L(512 + s * i * 13, 600, math.pi + -s * i * .16, 120 - i * 8, 13, 0, 0)
        d.line([(512 * k + s * 30 * k, 585 * k), (512 * k + s * 62 * k, 640 * k)], fill=ink, width=int(17 * k))
        for i in (-1, 0, 1): d.line([(512 * k + s * 62 * k, 638 * k), (512 * k + s * (62 + i * 15) * k, 672 * k)], fill=ink, width=int(8 * k))
    d.polygon([(k * x, k * y) for x, y in ((470, 420), (490, 380), (534, 380), (554, 420), (566, 500), (540, 590), (512, 618), (484, 590), (458, 500))], fill=ink)
    for j in range(5):
        for i in range(-2 + j % 2, 3): x, y = 512 + i * 22 - (j % 2) * 11, 430 + j * 32; d.arc(p(x - 11, y - 11, x + 11, y + 11), 10, 170, fill=bg, width=max(1, int(3 * k)))
    d.ellipse(p(478, 318, 546, 392), fill=ink); d.polygon([(k * x, k * y) for x, y in ((482, 334), (446, 346), (436, 372), (448, 366), (470, 368), (490, 372))], fill=ink); d.ellipse(p(488, 338, 500, 350), fill=bg)
    d.line(p(352, 668, 640, 668), fill=ink, width=int(16 * k)); [d.ellipse(p(286 + o, 634 + o, 354 - o, 702 - o), outline=ink, width=int(15 * k)) for o in (0,)]
    for x, h in ((600, 44), (628, 56)): d.rectangle(p(x, 668, x + 16, 668 + h), fill=ink)
    return im
@pic
def Seal():
    """Cast bronze medallion: colour and relief."""
    from scipy.ndimage import gaussian_filter
    m = np.asarray(eagle_key(1024), np.float32) / 255; h = gaussian_filter(m, 5) * .6 + gaussian_filter(m, 1.6) * .4; z = N(1024, 9); y, x = np.mgrid[0:1024, 0:1024]; c = mix((.20, .135, .075), (.72, .53, .26), np.clip(h * .85 + .15 * z(1.3) - .1, 0, 1)); c = mix(c, (.16, .22, .17), sm(.5, .9, z(1.5)) * (1 - h) * .6); jpg(c, 'Seal', 512); Image.fromarray(u8(normal(h + .05 * z(1.2), .5, .012))).resize((512, 512), Image.LANCZOS).save(TEX + 'T_Seal_N.png', optimize=True)
def pile(c, seed, worn=.18):
    """Makes a drawing into a hand-knotted carpet: tufts, stripes of dye lots, wear, dust."""
    h, w = c.shape[:2]; n = max(h, w); z = N(n, seed); f = lambda a: a[:h, :w]; dye = f(z(1.2, 1, 40)); c = c * (.86 + .22 * f(z(.3)) + .10 * (dye - .5))[..., None]; return mix(c, c.mean(-1, keepdims=True) * np.array([1.1, 1., .86]), f(sm(.55, 1, z(1.7))) * worn)
def ring(d, c, rx, ry, col, w): d.ellipse([c[0] - rx, c[1] - ry, c[0] + rx, c[1] + ry], outline=col, width=int(w))
@pic
def CarpetOval():
    """Oval carpet, 6.4 x 5.2 m: night blue, laurel and thirteen stars, the eagle over the key in the middle."""
    W, H = 2560, 2080; k = 400; c = (W / 2, H / 2); blue, deep, gold, cream = (28, 42, 84), (19, 28, 58), (184, 144, 70), (214, 198, 160); im = Image.new('RGB', (W, H), deep); d = ImageDraw.Draw(im)
    e = lambda a, m: (c[0] + math.sin(a) * (W / 2 - m), c[1] - math.cos(a) * (H / 2 - m)); d.ellipse([20, 20, W - 20, H - 20], fill=cream); d.ellipse([34, 34, W - 34, H - 34], fill=(116, 34, 34)); d.ellipse([200, 200, W - 200, H - 200], fill=gold); d.ellipse([212, 212, W - 212, H - 212], fill=blue)
    for i in range(96):
        a = i * math.tau / 96; x, y = e(a, 118); x2, y2 = e(a + .01, 118); t = math.atan2(x2 - x, -(y2 - y)) * 1
        for s in (-1, 1): leaf(d, x, y, t + s * .62, 86, 17, -s * .4, 0, fill=(gold if i % 2 else (150, 130, 78)), rib=(116, 34, 34))
        if i % 4 == 0: d.ellipse([x - 12, y - 12, x + 12, y + 12], fill=cream)
    for i in range(72):
        a = i * math.tau / 72; r0, r1 = .52, .80; p = lambda r: (c[0] + math.sin(a) * r * (W / 2 - 212), c[1] - math.cos(a) * r * (H / 2 - 212)); d.line([p(r0), p(r1 if i % 2 == 0 else .70)], fill=(38, 55, 104), width=16)
    ring(d, c, 560, 560, gold, 10); ring(d, c, 540, 540, cream, 4); m = eagle_key(1060, stars=True, ring=False); im.paste(Image.new('RGB', m.size, cream), (int(c[0] - 530), int(c[1] - 530)), m)
    jpg(pile(arr(im), 61), 'CarpetOval', 2048, 90)
@pic
def CarpetState():
    """6 x 4 m, wine red, leaves on a net, wide border with palmettes."""
    W, H = 2400, 1600; red, dark, gold, green = (104, 24, 26), (60, 14, 20), (176, 138, 74), (74, 88, 62); im = Image.new('RGB', (W, H), dark); d = ImageDraw.Draw(im); b = 220
    d.rectangle([14, 14, W - 15, H - 15], outline=gold, width=8); d.rectangle([b - 30, b - 30, W - b + 29, H - b + 29], outline=gold, width=10); d.rectangle([b, b, W - b, H - b], fill=red)
    for x in range(400, 2001, 200):
        for y in range(300, 1301, 200):
            for q in range(8): a = q * math.pi / 4; leaf(d, x + math.sin(a) * 10, y - math.cos(a) * 10, a, 62 if q % 2 == 0 else 42, 12 if q % 2 == 0 else 8, 0, 3 if q % 2 == 0 else 0, fill=gold if q % 2 == 0 else green, rib=red)
            d.ellipse([x - 8, y - 8, x + 8, y + 8], fill=dark)
            if x < 2000 and y < 1300: d.ellipse([x + 92, y + 92, x + 108, y + 108], fill=gold)
    def border(x0, y0, x1, y1, a):
        n = round(math.hypot(x1 - x0, y1 - y0) / 126)
        for i in range(n):
            t = (i + .5) / n; x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t; f = 1 if i % 2 else -1
            for q in range(-2, 3): leaf(d, x - math.sin(a) * 42 * f, y + math.cos(a) * 42 * f, a + (0 if f > 0 else math.pi) + q * .42, 96 - 10 * abs(q), 13, q * .25, 0, fill=gold if q % 2 == 0 else green, rib=dark)
    m = 104; border(m + 80, m, W - m - 80, m, math.pi); border(m + 80, H - m, W - m - 80, H - m, 0); border(m, m + 80, m, H - m - 80, math.pi / 2); border(W - m, m + 80, W - m, H - m - 80, -math.pi / 2)
    c = (W / 2, H / 2); d.ellipse([c[0] - 330, c[1] - 330, c[0] + 330, c[1] + 330], fill=dark, outline=gold, width=10); g = eagle_key(600); im.paste(Image.new('RGB', g.size, gold), (int(c[0] - 300), int(c[1] - 300)), g); jpg(pile(arr(im), 62, .25), 'CarpetState', (2048, 1365), 90)
OSW, TYPE, SLAB = 'Oswald.ttf', 'SpecialElite-Regular.ttf', 'AlfaSlabOne-Regular.ttf'
def fit(t, f, w, h):
    z = 8
    while font(f, z + 2).getlength(t) < w and z + 2 < h: z += 2
    return font(f, z)
def house_plan(d, x, y, k, ink, w=3):
    """House and grounds from above, own invention after docs/WHITEHOUSE.md: k pixels to the metre."""
    q = lambda X, Z: (x + X * k, y - Z * k); R = lambda a, b, c, e: d.rectangle([*q(a, e), *q(c, b)], outline=ink, width=w)
    for r in ((-24, -11, 24, 11), (-24, -11, -14, 1), (-14, -11, -5.5, -1.5), (5.5, -11, 14, -1.5), (14, -11, 24, 11), (-14, -1.5, 14, 2.5), (-7, 2.5, 7, 11), (-62, -13, -40, 9), (-62, -4, -40, 0), (-54, 0, -46, 9), (40, -8, 58, 10), (40, 1, 58, 1.1), (-40, 3, -24, 6.5), (24, 3, 40, 6.5), (28, 6.5, 40, 13)): R(*r)
    for cx, cz, rx, rz in ((0, -7, 5.5, 5.2), (-45, -9, 5.4, 4.6), (0, -34, 3.7, 3.7)): a, b = q(cx - rx, cz + rz), q(cx + rx, cz - rz); d.ellipse([*a, *b], outline=ink, width=w)
    a, b = q(-24, -14), q(24, -50); d.arc([a[0], a[1] - (b[1] - a[1]) * .6, b[0], b[1]], 0, 180, fill=ink, width=w)
@pic
def Screens():
    """Eight screens of 512 x 288: noise, table of a night shift, plan, test bars, camera in the lobby, camera in a corridor with somebody in it, waves, a message."""
    A = Image.new('RGB', (2048, 576)); z = N(512, 71); r = np.random.default_rng(72); W, H = 512, 288
    def put(i, im): im = np.asarray(im.convert('RGB'), np.float32) / 255; y, x = np.mgrid[0:H, 0:W]; im = im * (.86 + .14 * np.sin(y * np.pi))[..., None] * (1 - .35 * (((x / W - .5) * 2) ** 4 + ((y / H - .5) * 2) ** 4))[..., None]; A.paste(Image.fromarray(u8(im)), (i % 4 * W, i // 4 * H))
    g = r.random((H, W)) * (.35 + .65 * (np.sin(np.arange(H) / 21)[:, None] > -.5)); put(0, Image.fromarray(u8(np.dstack([g * .8, g * .9, g]))))
    im = Image.new('RGB', (W, H), (8, 20, 26)); d = ImageDraw.Draw(im); d.rectangle([0, 0, W, 26], fill=(24, 74, 88)); d.text((12, 5), 'NIGHT SHIFT   22:47', font=font(OSW, 15), fill=(190, 230, 235))
    for i, (a, b, c) in enumerate((('NORTH DOOR', 'CLOSED', 0), ('EAST CORRIDOR', 'NO ANSWER', 1), ('GARDEN', 'SNOW 14 CM', 0), ('CELLAR, OLD PART', 'NOT ON PLAN', 1), ('LINE 4', 'RINGING', 1), ('GUESTS', '212 IN / 0 OUT', 1), ('FIRE WATCH', 'SMOKE, NO FIRE', 1))): d.text((18, 40 + i * 33), a, font=font(OSW, 19), fill=(130, 190, 200)); d.text((300, 40 + i * 33), b, font=font(OSW, 19), fill=(240, 120, 70) if c else (120, 220, 140))
    put(1, im); im = Image.new('RGB', (W, H), (4, 14, 22)); d = ImageDraw.Draw(im); [d.line([i * 32, 0, i * 32, H], fill=(10, 34, 46)) or d.line([0, i * 32, W, i * 32], fill=(10, 34, 46)) for i in range(17)]; house_plan(d, 262, 92, 3.9, (90, 190, 210), 1); [d.ellipse([a - 4, b - 4, a + 4, b + 4], fill=(240, 90, 50)) for a, b in ((250, 110), (310, 92), (200, 220), (300, 240), (440, 84))]; put(2, im)
    im = Image.new('RGB', (W, H)); d = ImageDraw.Draw(im); [d.rectangle([i * 73, 0, i * 73 + 73, 200], fill=c) for i, c in enumerate(((150, 150, 145), (150, 145, 30), (30, 145, 150), (30, 140, 40), (150, 40, 140), (150, 36, 30), (30, 34, 140)))]; d.rectangle([0, 200, W, H], fill=(16, 16, 18)); d.text((W / 2, 244), 'PLEASE STAND BY', font=font(OSW, 28), fill=(200, 200, 195), anchor='mm'); put(3, im)
    def cam(i, who):
        im = Image.new('L', (W, H), 40); d = ImageDraw.Draw(im); c = (256, 128); d.polygon([(0, 0), (190, 90), (190, 170), (0, H)], fill=66); d.polygon([(W, 0), (322, 90), (322, 170), (W, H)], fill=54); d.polygon([(0, H), (190, 170), (322, 170), (W, H)], fill=86); d.polygon([(0, 0), (190, 90), (322, 90), (W, 0)], fill=30); d.rectangle([190, 90, 322, 170], fill=20)
        for q in (.2, .5, .75): xl = 190 * q; d.rectangle([xl, 60 + 60 * q - 30 * (1 - q), xl + 34 * (1.2 - q), 240 - 60 * q], fill=22); d.rectangle([W - xl - 34 * (1.2 - q), 60 + 60 * q - 30 * (1 - q), W - xl, 240 - 60 * q], fill=18)
        d.ellipse([236, 60, 276, 74], fill=210)
        if who: d.ellipse([247, 104, 262, 122], fill=6); d.polygon([(240, 126), (269, 126), (273, 170), (278, 214), (232, 214), (236, 170)], fill=5); d.line([(241, 128), (232, 176)], fill=5, width=6); d.line([(268, 128), (277, 178)], fill=5, width=6)
        a = np.asarray(im.filter(ImageFilter.GaussianBlur(2.4)), np.float32) / 255 + r.normal(0, .035, (H, W)); im = Image.fromarray(u8(np.dstack([a * .62, a * .86, a * .74]))); d = ImageDraw.Draw(im); d.text((10, 8), f'CAM {i:02d}   23:{r.integers(10, 59)}:07', font=font(OSW, 15), fill=(210, 230, 215)); return im
    put(4, cam(3, False)); put(5, cam(11, True)); im = Image.new('RGB', (W, H), (4, 14, 10)); d = ImageDraw.Draw(im)
    for j in range(4): d.line([(x, 48 + j * 64 + 24 * math.sin(x / (9 + 4 * j)) * math.exp(-((x - 300 + 40 * j) / 90) ** 2) + r.normal(0, 1.4)) for x in range(W)], fill=(90, 230, 120), width=2)
    put(6, im); im = Image.new('RGB', (W, H), (3, 5, 8)); d = ImageDraw.Draw(im); d.text((W / 2, 120), 'THE HOUSE REMEMBERS', font=font(TYPE, 34), fill=(200, 80, 40), anchor='mm'); d.text((W / 2, 176), '24 08 1814', font=font(TYPE, 22), fill=(120, 60, 40), anchor='mm'); put(7, im); jpg(arr(A), 'Screens')
@pic
def WallMap():
    W, H = 2048, 1229; im = Image.new('RGB', (W, H), (7, 20, 29)); d = ImageDraw.Draw(im)
    for i in range(0, W, 41): d.line([i, 0, i, H], fill=(11, 34, 46), width=1 if i % 205 else 3)
    for i in range(0, H, 41): d.line([0, i, W, i], fill=(11, 34, 46), width=1 if i % 205 else 3)
    z = N(2048, 73); h = z(2.0)[:H]; cont = np.zeros((H, W), np.float32)
    for l in np.linspace(.2, .8, 13): cont = np.maximum(cont, np.exp(-(np.abs(h - l) / .0022) ** 2))
    im = Image.fromarray(u8(mix(arr(im), (.10, .34, .30), cont * .55))); d = ImageDraw.Draw(im); house_plan(d, W / 2 + 20, 420, 15.2, (136, 222, 236), 4)
    for X, Z, t in ((-2, 24, 'HOUSE'), (-51, 15, 'WEST WING'), (49, 15, 'EAST WING'), (0, -26, 'SOUTH LAWN'), (-32, -15, 'ROSE GARDEN')): d.text((W / 2 + 20 + X * 15.2, 420 - Z * 15.2), t, font=font(OSW, 34), fill=(176, 214, 214), anchor='mm')
    d.line([(W / 2 + 20 + a * 15.2, 420 - b * 15.2) for a, b in ((40, -4), (22, -4), (18, 0), (-20, 0), (-26, -6), (-48, -6))], fill=(230, 150, 60), width=5); d.text((60, H - 70), 'HOUSE AND GROUNDS   SHEET 1 OF 2', font=font(OSW, 32), fill=(140, 180, 180)); jpg(arr(im), 'WallMap')
@pic
def Gauge():
    S = 512; im = Image.new('RGB', (S, S), (224, 218, 198)); d = ImageDraw.Draw(im); c = S / 2; d.arc([40, 40, S - 40, S - 40], 140, 400, fill=(30, 28, 26), width=6); d.arc([54, 54, S - 54, S - 54], 340, 400, fill=(170, 34, 26), width=18)
    for i in range(27): a = math.radians(140 + i * 10); r0 = 178 if i % 5 == 0 else 194; d.line([c + math.cos(a) * r0, c + math.sin(a) * r0, c + math.cos(a) * 214, c + math.sin(a) * 214], fill=(30, 28, 26), width=7 if i % 5 == 0 else 3)
    for i in range(6): a = math.radians(140 + i * 50); d.text((c + math.cos(a) * 146, c + math.sin(a) * 146), str(i * 2), font=font(OSW, 44), fill=(30, 28, 26), anchor='mm')
    a = math.radians(312); d.line([c - math.cos(a) * 40, c - math.sin(a) * 40, c + math.cos(a) * 184, c + math.sin(a) * 184], fill=(20, 18, 18), width=9); d.ellipse([c - 20, c - 20, c + 20, c + 20], fill=(20, 18, 18)); jpg(aged(arr(im), 14, .5), 'Gauge', 256)
@pic
def FilmScreen():
    """What is on in the small cinema: a white house in an old film, scratched; somebody stands on the lawn."""
    W, H = 1024, 585; y, x = np.mgrid[0:H, 0:W].astype(np.float32); z = N(1024, 75); g = .52 - .25 * (y / H) + .22 * (z(1.9, 1, 2)[:H] - .5); im = Image.fromarray(u8(g)); d = ImageDraw.Draw(im); d.rectangle([0, 372, W, H], fill=74); d.rectangle([250, 250, 774, 380], fill=196); d.rectangle([240, 240, 784, 252], fill=150); d.pieslice([432, 206, 592, 300], 180, 360, fill=176); [d.rectangle([446 + i * 25, 252, 454 + i * 25, 380], fill=222) for i in range(6)]
    for i in range(11): q = 268 + i * 46; [d.rectangle([q, yy, q + 18, yy + 34], fill=30) for yy in (268, 326) if not 432 < q < 590]
    d.ellipse([640, 384, 656, 404], fill=14); d.polygon([(632, 408), (664, 408), (670, 470), (662, 520), (634, 520), (626, 470)], fill=12); a = np.asarray(im.filter(ImageFilter.GaussianBlur(2.2)), np.float32) / 255; r = np.random.default_rng(76); a += r.normal(0, .045, a.shape)
    for _ in range(9): q = r.integers(0, W); a[:, q:q + 2] += r.uniform(-.2, .25)
    a *= 1 - .55 * (((x / W - .5) * 2) ** 4 + ((y / H - .5) * 2) ** 4); jpg(np.dstack([a * 1.02, a * .97, a * .84]), 'FilmScreen')
@pic
def Signs():
    """24 plates in a grid of 4 x 8 (512 x 128 each): twelve in brass, twelve in enamel."""
    A = np.zeros((1024, 2048, 3), np.float32); T = ['CABINET ROOM', 'PRESS ROOM', 'OVAL OFFICE', 'STAFF ONLY', 'CLOAK ROOM', 'THEATRE', 'GARDEN ROOM', 'EXCHANGE', 'STATE FLOOR', 'PRIVATE ROOMS', 'EAST GALLERY', 'SILENCE PLEASE', 'SHELTER', 'DECONTAMINATION', 'GENERATOR ROOM', 'SITUATION', 'TUNNEL', 'NO ENTRY', 'DANGER', 'MAIN POWER', 'EXIT', '<EXIT', 'EXIT>', 'BUNKS']
    for i, t in enumerate(T):
        brass = i < 12; bg, fg = ((176, 136, 70), (34, 24, 14)) if brass else ((222, 218, 200), (26, 34, 34)); 
        if t in ('NO ENTRY', 'DANGER'): bg, fg = (150, 28, 22), (236, 228, 208)
        if t == 'MAIN POWER': bg, fg = (214, 164, 32), (24, 22, 18)
        if 'EXIT' in t: bg, fg = (28, 84, 56), (232, 232, 214)
        im = Image.new('RGB', (1024, 256), bg); d = ImageDraw.Draw(im); d.rectangle([16, 16, 1007, 239], outline=fg, width=5 if brass else 8); w = t.strip('<>'); f = fit(w, 'BarlowCondensed-SemiBold.ttf' if brass else OSW, 820 if w == t else 560, 150); d.text((512 + (60 if t[0] == '<' else -60 if t[-1] == '>' else 0), 128), w, font=f, fill=fg, anchor='mm')
        if t[0] == '<' or t[-1] == '>': s = -1 if t[0] == '<' else 1; c = 512 + s * 370; d.rectangle([c - 70, 116, c + 70, 140], fill=fg); d.polygon([(c + s * 110, 128), (c + s * 40, 72), (c + s * 40, 184)], fill=fg)
        a = arr(im.resize((512, 128), Image.LANCZOS)); z = N(512, 80 + i); n = z(1.4)[:128]; y, x = np.mgrid[0:128, 0:512]; e = np.minimum(np.minimum(x, 511 - x), np.minimum(y, 127 - y)); a = a * (.80 + .28 * n)[..., None]
        if not brass: ch = sm(.70, .76, z(1.1)[:128] + .30 * np.exp(-e / 9)); a = mix(a, (.20, .10, .05), ch)
        A[i // 4 * 128:i // 4 * 128 + 128, i % 4 * 512:i % 4 * 512 + 512] = a
    jpg(A, 'Signs')
@pic
def Newspapers():
    """Four front pages behind glass: a paper that never was, of 1814, 1859, 1907, 1951."""
    A = Image.new('RGB', (2048, 698)); P = (('THE DAILY LANTERN', 'August 25, 1814', 'THE HOUSE IS BURNT', 'One room was not found again', 1), ('THE DAILY LANTERN', 'December 23, 1859', 'CLOCKS STOP AT GALA', 'All four in the same minute, says steward', 2), ('THE EVENING KEY', 'January 9, 1907', 'WALL OPENED, WALL CLOSED', 'Workmen will not speak of the cellar', 3), ('THE EVENING KEY', 'November 2, 1951', 'WHO RINGS AT NIGHT?', 'Exchange of the East Wing hears bells', 4))
    for i, (a, dt, hl, sub, sd) in enumerate(P):
        W, H = 1024, 1396; im = Image.new('RGB', (W, H), (206, 190, 150)); d = ImageDraw.Draw(im); ink = (34, 28, 24); r = np.random.default_rng(sd); d.text((W / 2, 78), a, font=fit(a, SLAB, 900, 96), fill=ink, anchor='mm'); [d.line([50, y, W - 50, y], fill=ink, width=w) for y, w in ((140, 6), (150, 2), (190, 3))]; d.text((60, 158), dt, font=font(TYPE, 24), fill=ink); d.text((W - 60, 158), 'ONE CENT', font=font(TYPE, 24), fill=ink, anchor='ra'); d.text((W / 2, 262), hl, font=fit(hl, OSW, 900, 130), fill=ink, anchor='mm'); d.text((W / 2, 356), sub, font=fit(sub, TYPE, 860, 40), fill=ink, anchor='mm')
        px, py, pw, ph = (330, 420, 640, 430) if i % 2 == 0 else (54, 420, 640, 430); art = Image.open(TEX + 'T_FilmScreen_BC.jpg').convert('L').crop((150, 100, 874, 585)).resize((pw, ph)); art = art if i in (1, 3) else Image.fromarray(255 - np.asarray(art) // 2 - 60); dots = np.asarray(art, np.float32) / 255; yy, xx = np.mgrid[0:ph, 0:pw]; dots = (dots + .28 * np.sin(xx * .9) * np.sin(yy * .9) > .46); im.paste(Image.fromarray(np.where(dots[..., None], np.array([190, 174, 136], np.uint8), np.array([44, 37, 31], np.uint8)).astype(np.uint8)), (px, py)); d.rectangle([px, py, px + pw, py + ph], outline=ink, width=3)
        for c in range(3):
            x0 = 54 + c * 312; y = 410
            while y < H - 60:
                if not (y < py + ph + 14 and x0 < px + pw and x0 + 292 > px):
                    x = x0
                    while x < x0 + 280: w = r.uniform(10, 46); w = min(w, x0 + 290 - x); d.rectangle([x, y, x + w, y + 7], fill=(70, 60, 50)); x += w + 7
                y += 17 if r.random() > .05 else 40
        A.paste(Image.fromarray(u8(aged(arr(im.resize((512, 698), Image.LANCZOS)), 90 + i, .7, (.80, .66, .42)) if False else arr(im.resize((512, 698), Image.LANCZOS)) * (.86 + .2 * N(698, 90 + i)(1.6)[:, :512])[..., None])), (i * 512, 0))
    jpg(arr(A), 'Newspapers')
@pic
def AmmoSign(): im = Image.new('RGB', (1024, 134), (92, 102, 97)); d = ImageDraw.Draw(im); d.text((512, 66), 'AMMUNITION', font=fit('AMMUNITION', 'StardosStencil-Bold.ttf', 860, 120), fill=(226, 196, 60), anchor='mm'); a = arr(im); z = N(1024, 95); jpg(mix(a * (.8 + .3 * z(1.4)[:134])[..., None], (.22, .13, .08), sm(.72, .75, z(1.1)[:134])), 'AmmoSign')
# ---------------------------------------------------------------- decals, 4 x 4 cells of 512
def cells(fn, name, S=512):
    A = np.zeros((4 * S, 4 * S, 4), np.float32)
    for i, f in enumerate(fn): c, a = f(); A[i // 4 * S:i // 4 * S + S, i % 4 * S:i % 4 * S + S] = np.dstack([np.broadcast_to(np.asarray(c, np.float32), (S, S, 3)), a])
    png(A[..., :3], A[..., 3], name)
def hand_mask(S, rot, flip=1, spread=1., seed=0):
    r = np.random.default_rng(seed); k = S / 512; im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); f = lambda x, y: (S / 2 + flip * (x - 256) * k, y * k); el = lambda x, y, a, b: d.ellipse([f(x, y)[0] - a * k, f(x, y)[1] - b * k, f(x, y)[0] + a * k, f(x, y)[1] + b * k], fill=255)
    el(262, 330, 66, 58); el(236, 356, 46, 56); el(296, 352, 36, 52); el(262, 292, 72, 30)
    for bx, by, a, L, w in ((206, 288, -.30, 132, 19), (240, 272, -.09, 158, 20), (276, 274, .09, 146, 19), (310, 290, .27, 112, 16), (190, 360, -1.05, 104, 22)):
        for j, t in enumerate(np.linspace(.06, 1, 22)): q = 1 if abs((t * 3) % 1 - .02) > .10 else .55; x, y = bx + math.sin(a * spread) * L * t, by - math.cos(a * spread) * L * t; el(x, y, w * (1 - .18 * t) * q, w * (1 - .18 * t) * q)
    return np.asarray(im.rotate(rot, resample=Image.BICUBIC).filter(ImageFilter.GaussianBlur(2.2 * k)), np.float32) / 255
def foot_mask(S, shoe, flip=1):
    k = S / 512; im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); X = lambda x: S / 2 + flip * (x - 256) * k
    def el(x, y, a, b): d.ellipse([X(x) - a * k, (y - b) * k, X(x) + a * k, (y + b) * k], fill=255)
    if shoe:
        d.polygon([(X(x), y * k) for x, y in ((214, 250), (206, 170), (222, 96), (258, 66), (296, 90), (312, 160), (302, 240), (290, 292), (222, 292))], fill=255); el(256, 400, 46, 62); d.rectangle([min(X(212), X(300)), 336 * k, max(X(212), X(300)), 396 * k], fill=255); [d.line([X(204), y * k, X(316), y * k], fill=60, width=int(5 * k)) for y in range(110, 290, 24)]
    else:
        el(256, 400, 42, 54); el(276, 310, 27, 70); el(256, 214, 58, 60); el(238, 232, 44, 50); [el(x, y, a, a * 1.12) for x, y, a in ((212, 122, 27), (252, 106, 19), (282, 114, 17), (308, 132, 15), (328, 156, 13))]
    return np.asarray(im.filter(ImageFilter.GaussianBlur(2.4 * k)), np.float32) / 255
@pic
def AshPrints():
    """What the lantern shows, white so that it can be tinted: row 1 hands, row 2 bare feet left, right, shoes left, right, row 3 drag, smear, small hands, scratches, row 4 arrow of ash, circle, eagle, key."""
    S = 512; g = lambda s, b=.9: N(S, s)(b); edge = lambda: sm(0, 26, np.minimum(np.minimum(*np.mgrid[0:S, 0:S][::-1]), np.minimum(*(S - 1 - np.mgrid[0:S, 0:S])))); w = (1., .985, .95)
    dust = lambda m, s: np.clip(m * (.35 + .95 * sm(.15, .7, g(s, .55))) + .20 * sm(.35, .9, np.asarray(Image.fromarray(u8(m)).filter(ImageFilter.GaussianBlur(20)), np.float32) / 255) * sm(.5, .8, g(s + 1, .4)), 0, 1) * edge()
    y, x = np.mgrid[0:S, 0:S].astype(np.float32); drag = sm(.5, .35, np.abs(x / S - .5 - .04 * np.sin(y / 60)) * 2.6) * sm(.1, .8, g(31, 1.) * .5 + N(S, 32)(.9, 1, 22) * .6); smear = lambda: hand_mask(S, 0, 1, 1, 3) * 0 + np.maximum.reduce([np.roll(hand_mask(S, 0), int(i * 9), 0) * (1 - i / 16) for i in range(14)])
    def art(m): return np.asarray(m, np.float32) / 255
    key = Image.new('L', (S, S)); d = ImageDraw.Draw(key); d.ellipse([60, 196, 180, 316], outline=255, width=26); d.line([170, 256, 440, 256], fill=255, width=26); d.rectangle([372, 256, 396, 330], fill=255); d.rectangle([416, 256, 440, 346], fill=255); arrow = Image.new('L', (S, S)); d = ImageDraw.Draw(arrow); d.line([256, 440, 256, 130], fill=255, width=30); d.line([150, 230, 256, 90, 362, 230], fill=255, width=32, joint='curve'); circ = np.exp(-((np.hypot(x - 256, y - 256) - 190 - 6 * np.sin(np.arctan2(y - 256, x - 256) * 5)) / 13) ** 2); sc = Image.new('L', (S, S)); d = ImageDraw.Draw(sc); [d.line([(130 + i * 66 + 14 * math.sin(t * 3 + i), 60 + t * 380) for t in np.linspace(0, 1, 20)], fill=255, width=11 - i % 3 * 2) for i in range(4)]
    L = [hand_mask(S, -8, 1, 1, 1), hand_mask(S, 14, -1, 1.2, 2), hand_mask(S, -34, 1, .8, 3), hand_mask(S, 60, -1, 1.4, 4), foot_mask(S, False, 1), foot_mask(S, False, -1), foot_mask(S, True, 1), foot_mask(S, True, -1), drag, smear(), np.maximum(np.roll(np.pad(hand_mask(S // 2, 10), S // 4), -110, 1), np.roll(np.pad(hand_mask(S // 2, -20, -1), S // 4), 110, 1)), art(sc), art(arrow), circ, np.asarray(eagle_key(S, ring=False), np.float32) / 255, art(key)]
    cells([(lambda m=m, i=i: (w, dust(m, 40 + 2 * i))) for i, m in enumerate(L)], 'AshPrints')
@pic
def Decals():
    """Row 1 soot: tongue, tongue, round, corner. Row 2 blood: hand, smear, pool, spray. Row 3 ash heap, ash drift, wet boots, snow blown in. Row 4 frost: corner, corner, edge, star."""
    S = 512; y, x = np.mgrid[0:S, 0:S].astype(np.float32); Y, X = y / S, x / S; g = lambda s, b=1.6, ax=1, ay=1: N(S, s)(b, ax, ay); r_ = np.hypot(X - .5, Y - .5); edge = sm(0, .06, X) * sm(0, .06, 1 - X) * sm(0, .06, Y) * sm(0, .06, 1 - Y); so = (.022, .020, .018)
    tongue = lambda s: (so, np.clip(sm(.42, .05, np.abs(X - .5) + (g(s, 1.5, 1, 3) - .5) * .34) * sm(0, .55, Y + (g(s + 1, 1.3, 1, 4) - .5) * .6) * 1.05, 0, 1) * edge * .94)
    blood = lambda m, s: (mix((.115, .008, .006), (.030, .003, .003), np.clip(m * 1.2 * g(s), 0, 1)), np.clip(m, 0, 1) * edge * .96); hand = lambda: hand_mask(S, -12, 1, 1, 1) * np.clip(.3 + 1.1 * g(12, .8), 0, 1); sme = lambda: np.maximum.reduce([np.roll(hand_mask(S, 0), i * 9, 0) * (1 - i / 17) for i in range(15)]) * np.clip(1.5 * N(S, 13)(.9, 1, 12) - .1, 0, 1)
    def spray():
        q = np.random.default_rng(6); im = Image.new('L', (S * 2, S * 2)); d = ImageDraw.Draw(im)
        for _ in range(420): a = q.normal(-.7, .4); l = abs(q.normal(0, .38)) * S * 2; px, py = 180 + math.cos(a) * l, 800 + math.sin(a) * l; w = max(1, q.exponential(6) * (1 - l / (S * 2.6))); [d.ellipse([px + math.cos(a) * w * t * 2 - w, py + math.sin(a) * w * t * 2 - w, px + math.cos(a) * w * t * 2 + w, py + math.sin(a) * w * t * 2 + w], fill=255) for t in (-1, -.5, 0, .5, 1)]
        return np.asarray(im.resize((S, S), Image.LANCZOS), np.float32) / 255
    def boots():
        m = np.zeros((S, S), np.float32)
        for i, (a, b, f) in enumerate(((-90, -120, 1), (80, 0, -1), (-90, 130, 1))): q = np.asarray(Image.fromarray(u8(foot_mask(S, True, f))).resize((210, 210), Image.LANCZOS), np.float32) / 255; c = np.zeros((S, S), np.float32); yy, xx = 256 + b - 105, 256 + a - 105; c[yy:yy + 210, xx:xx + 210] = q; m = np.maximum(m, c)
        return m
    def ferns(kind):
        q = np.random.default_rng(20 + kind); im = Image.new('L', (S * 2, S * 2)); d = ImageDraw.Draw(im)
        def go(px, py, a, l, w):
            if l < 7: return
            ex, ey = px + math.cos(a) * l, py + math.sin(a) * l; d.line([px, py, ex, ey], fill=255, width=max(1, int(w))); n = max(2, int(l / 15))
            for i in range(n): t = (i + 1) / (n + 1); [go(px + (ex - px) * t, py + (ey - py) * t, a + s * .95, l * .40 * (1 - t * .7), w * .6) for s in (-1, 1)]
        for _ in range(26):
            if kind < 2: p = q.uniform(0, 900); px, py, a = (p, 0, q.uniform(.5, 1.7)) if q.random() < .5 else (0, p, q.uniform(-.2, 1.1)); l = q.uniform(120, 420) * (1 - p / 1300); px = S * 2 - px if kind else px; a = math.pi - a if kind else a
            elif kind == 2: px, py, a, l = q.uniform(0, S * 2), S * 2, -math.pi / 2 + q.normal(0, .35), q.uniform(120, 460)
            else: px, py, a, l = 512, 512, q.uniform(0, math.tau), q.uniform(180, 430)
            go(px, py, a, l, 5)
        m = np.asarray(im.resize((S, S), Image.LANCZOS), np.float32) / 255; return np.clip(m + .55 * np.asarray(Image.fromarray(u8(m)).filter(ImageFilter.GaussianBlur(9)), np.float32) / 255, 0, 1) * (.65 + .4 * g(60 + kind, .6))
    frost = lambda k: ((.86, .92, .97), ferns(k)); ash = lambda m, s: (mix((.30, .29, .28), (.13, .125, .12), g(s, .8)), m * edge)
    cells([lambda: tongue(1), lambda: tongue(4), lambda: (so, sm(.47, .06, r_ + (g(7) - .5) * .30) * edge * .95), lambda: (so, sm(1.05, .15, X + Y + (g(8) - .5) * .7) * .95), lambda: blood(hand(), 9), lambda: blood(sme(), 10), lambda: blood(sm(.36, .33, r_ + (g(11, 2.0) - .5) * .34), 14), lambda: blood(spray(), 15),
           lambda: ash(sm(.46, .12, r_ + (g(16, 1.5) - .5) * .35), 17), lambda: ash(sm(.40, .85, g(18, 1.3, 2.4, 1)) * .9, 19), lambda: ((.05, .055, .06), boots() * .55 * np.clip(g(21, .8) * 1.5, 0, 1)), lambda: ((.88, .91, .95), sm(.15, .75, Y + (g(22, 1.5) - .5) * .7) * sm(0, .1, X) * sm(0, .1, 1 - X) * sm(0, .04, 1 - Y)), lambda: frost(0), lambda: frost(1), lambda: frost(2), lambda: frost(3)], 'Decals')
if __name__ == '__main__':
    for k in sys.argv[1:] or ALL: ALL[k]()
