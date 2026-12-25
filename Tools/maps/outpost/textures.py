"""Small generated textures: camouflage net, barrier paint, decals, stencils.  $VENV/python textures.py"""
import math, os, random, sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
H = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Game/Maps/Outpost'); T = H + '/Textures'; D = H + '/Decals'; os.makedirs(T, exist_ok=True); os.makedirs(D, exist_ok=True); rng = np.random.default_rng(7); R = random.Random(7)
def fbm(n, base=4, octaves=6, seed=0, gain=.55):
    r = np.random.default_rng(seed); out = np.zeros((n, n), np.float32); a = 1; t = 0
    for o in range(octaves):
        k = base * 2 ** o
        if k > n: break
        g = r.random((k, k), np.float32); g = np.pad(g, ((0, 1), (0, 1)), 'wrap'); y = np.linspace(0, k, n, endpoint=False); i = y.astype(int); f = y - i; f = f * f * (3 - 2 * f); gx = g[i][:, i] * (1 - f)[None] + g[i][:, i + 1] * f[None]; gy = g[i + 1][:, i] * (1 - f)[None] + g[i + 1][:, i + 1] * f[None]; out += a * (gx * (1 - f)[:, None] + gy * f[:, None]); t += a; a *= gain
    return out / t
def S(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def normal(h, k): gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0); n = np.stack([-gx * k, gy * k, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8))
def save(name, rgb, a=None, d=D): x = np.clip(np.concatenate([rgb, (a if a is not None else np.ones(rgb.shape[:2]))[..., None]], -1) if a is not None else rgb, 0, 1); Image.fromarray((x * 255).astype(np.uint8)).save(f'{d}/{name}.png')
def flat(n, c): return np.ones((n, n, 1), np.float32) * np.array(c, np.float32)
def net():
    n = 1024; im = Image.new('RGBA', (n, n), (92, 80, 58, 0)); d = ImageDraw.Draw(im); g = 32
    for i in range(0, n, n // g): d.line([(i, 0), (i, n)], fill=(84, 74, 52, 255), width=3); d.line([(0, i), (n, i)], fill=(84, 74, 52, 255), width=3)
    cols = [(150, 128, 92), (128, 108, 76), (112, 100, 66), (96, 78, 54), (170, 148, 112)]
    for _ in range(620):  # scrim: scalloped strips of cloth woven through the net
        x, y, a = R.uniform(0, n), R.uniform(0, n), R.uniform(0, math.pi); L, w = R.uniform(70, 170), R.uniform(16, 30); c = R.choice(cols); s = R.uniform(.8, 1.1); c = tuple(int(v * s) for v in c) + (255,); k = 9; p = [(t / (k - 1) * L - L / 2, math.sin(t * 1.9 + x) * 9) for t in range(k)]; up = [(u, v - w / 2 * (1 + .45 * (i % 2))) for i, (u, v) in enumerate(p)]; dn = [(u, v + w / 2 * (1 + .45 * ((i + 1) % 2))) for i, (u, v) in enumerate(p)][::-1]
        for ox in (-n, 0, n):
            for oy in (-n, 0, n): d.polygon([(x + ox + u * math.cos(a) - v * math.sin(a), y + oy + u * math.sin(a) + v * math.cos(a)) for u, v in up + dn], fill=c)
    a = np.asarray(im).astype(np.float32) / 255; a[..., :3] *= (.72 + .56 * fbm(n, 24, 4, 3))[..., None]; Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(T + '/T_CamoNet_BC.png'); normal(np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(2))).astype(np.float32) / 255 * a[..., 3], 5).save(T + '/T_CamoNet_N.png')
def barrier():
    n = 256; v = (np.arange(n) // 128)[:, None]; c = np.where(v[..., None] == 0, np.array([.55, .07, .05]), np.array([.78, .74, .66])) * np.ones((n, n, 1)); w = fbm(n, 8, 5, 5); c = c * (.8 + .35 * w[..., None]); m = S(.68, .74, w)[..., None]; c = c * (1 - m) + np.array([.32, .2, .13]) * m; save('T_PaintBarrier_BC', c, None, T)
def tracks():
    n = 1024; y, x = np.mgrid[0:n, 0:n] / n; h = np.zeros((n, n), np.float32); a = np.zeros((n, n), np.float32); wob = .010 * np.sin(y * 2 * math.pi * 2) + .006 * np.sin(y * 2 * math.pi * 5)
    for cx in (.24, .76):
        u = (x - cx - wob) / .105; inside = S(1.05, .88, np.abs(u)); lug = np.maximum(S(.25, .45, np.abs(((y * 26 + np.abs(u) * .9) % 1) - .5) * 2), 0) * (np.abs(u) > .12); mid = S(.10, .06, np.abs(u)); h -= inside * (.55 + .45 * lug - .2 * mid); h += .5 * S(1.6, 1.15, np.abs(u)) * S(.95, 1.1, np.abs(u)); a = np.maximum(a, S(1.7, 1.0, np.abs(u)))
    f = fbm(n, 6, 7, 11); g = fbm(n, 3, 3, 12); h = h * (.35 + .9 * g) + .35 * f; a *= S(.18, .42, g) * (.6 + .5 * f); end = S(0, .14, y) * S(1, .86, y); a *= end; tone = np.clip(.5 + h * .5, 0, 1); c = np.array([.36, .28, .19]) * (.62 + .6 * tone[..., None]); save('D_Tracks_BC', c, a * .72); normal(np.asarray(Image.fromarray((np.clip(h * .5 + .5, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32) / 255, 9).save(D + '/D_Tracks_N.png')
def blot(name, col, seed, lo, hi, base=3, op=1., dark=.5):
    n = 512; y, x = np.mgrid[0:n, 0:n] / n - .5; r = np.hypot(x, y) * 2; f = fbm(n, base, 7, seed); m = S(lo, hi, 1 - r + (f - .5) * 1.1); g = fbm(n, 12, 5, seed + 1); c = np.array(col)[None, None] * (1 - dark + 2 * dark * g[..., None]); save(name, c, m * op * (.65 + .5 * g).clip(0, 1))
def streaks(name, col, seed, count=26):
    n = 512; a = np.zeros((n, n), np.float32); r = random.Random(seed); y = np.arange(n) / n; x = np.arange(n) / n; f = fbm(n, 6, 6, seed)
    for _ in range(count): cx, w, L, o = r.uniform(.04, .96), r.uniform(.004, .022), r.uniform(.2, .98), r.uniform(.3, 1); a += o * np.exp(-((x[None] - cx - .012 * (f - .5)) / w) ** 2) * (S(L, L * .25, y) * S(0, .03, y))[:, None]
    a = np.clip(a, 0, 1) * (.45 + .8 * f); edge = S(0, .06, x) * S(1, .94, x); save(name, flat(n, col) * (.7 + .6 * f[..., None]), np.clip(a * edge[None], 0, 1))
def base_dirt():  # splash and drift where a wall meets the ground; bottom of the picture is the ground
    n = 512; y, x = np.mgrid[0:n, 0:n] / n; f = fbm(n, 5, 7, 21); m = S(.42, .95, y + (f - .5) * .55) * S(0, .1, x) * S(1, .9, x); save('D_WallDirt_BC', flat(n, (.50, .39, .27)) * (.75 + .5 * fbm(n, 20, 5, 22)[..., None]), m * .9)
def cracks():
    n = 512; im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im); r = random.Random(4)
    def go(x, y, a, w, k):
        for _ in range(k):
            a += r.gauss(0, .35); q = (x + math.cos(a) * 13, y + math.sin(a) * 13); d.line([(x, y), q], fill=255, width=max(1, int(w))); x, y = q; w *= .965
            if r.random() < .10 and w > 1.2: go(x, y, a + r.choice((-1, 1)) * r.uniform(.5, 1.1), w * .7, k // 2)
    for i in range(4): go(n / 2, n / 2, i * 1.57 + r.uniform(-.4, .4), 3.4, 24)
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(.8))).astype(np.float32) / 255; save('D_Cracks_BC', flat(n, (.09, .08, .07)), a * .85)
def scorch():
    n = 1024; y, x = np.mgrid[0:n, 0:n] / n - .5; r = np.hypot(x, y) * 2; th = np.arctan2(y, x); ray = np.zeros_like(r); q = np.random.default_rng(3)
    for k in range(5, 60): ray += q.normal() * np.cos(k * th + q.uniform(0, 6.28)) / k ** .7
    f = fbm(n, 4, 8, 31); m = S(0, .75, .92 - r + ray * .045 + (f - .5) * .95); save('D_Scorch_BC', np.array([.05, .044, .038]) * (.55 + .9 * fbm(n, 24, 5, 32)[..., None]), m * .92)
def debris():
    n = 1024; im = Image.new('RGBA', (n, n), (0, 0, 0, 0)); d = ImageDraw.Draw(im); r = random.Random(9)
    for _ in range(420):
        t = r.uniform(0, 6.28); q = abs(r.gauss(0, .24)) * n; x, y = n / 2 + q * math.cos(t), n / 2 + q * math.sin(t); s = r.uniform(2, 11); g = r.randint(30, 120); p = [(x + s * r.uniform(.4, 1) * math.cos(k * 1.26 + t), y + s * r.uniform(.4, 1) * math.sin(k * 1.26 + t)) for k in range(5)]; d.polygon([(u + 3, v + 3) for u, v in p], fill=(20, 16, 12, 130)); d.polygon(p, fill=(g, int(g * .93), int(g * .82), 255))
    im.save(D + '/D_Debris_BC.png')
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); from where import FONTS as FONT
def stencil(name, lines, col=(.93, .89, .78), size=150, font='BarlowCondensed-Bold.ttf', wear=.5, w=None, frame=False, bg=None):
    f = ImageFont.truetype(FONT + font, size); ws = [f.getlength(l) for l in lines]; W = int(max(ws)) + 60; H_ = int(len(lines) * size * 1.02) + 50; W = max(W, w or 0); im = Image.new('L', (W, H_), 0); d = ImageDraw.Draw(im)
    for i, l in enumerate(lines): d.text(((W - ws[i]) / 2, 10 + i * size * 1.0), l, font=f, fill=255)
    if frame: d.rectangle([8, 8, W - 9, H_ - 9], outline=255, width=9)
    if bg is None:
        for i in range(len(lines)):  # stencil bridges
            for k in range(1, 40): d.line([(k * size * .47, 0), (k * size * .47, H_)], fill=0, width=0)
    W2, H2 = 1024, 512; k = min((W2 - 20) / W, (H2 - 20) / H_); im = im.resize((int(W * k), int(H_ * k)), Image.LANCZOS); c = Image.new('L', (W2, H2), 0); c.paste(im, ((W2 - im.width) // 2, (H2 - im.height) // 2)); a = np.asarray(c).astype(np.float32) / 255; n = fbm(1024, 36, 6, len(name) * 7, .7)[:H2]; big = fbm(1024, 5, 4, len(name) * 5)[:H2]; chip = S(.66, .60, n * .8 + big * .2 + (wear - .5) * .1)
    if bg is None: save(name, np.ones((H2, W2, 1), np.float32) * np.array(col) * (.85 + .3 * n[..., None]), a * chip * .92)
    else: p = np.array(bg)[None, None] * (.8 + .4 * n[..., None]); x = p * (1 - (a * chip)[..., None]) + np.array(col) * (a * chip)[..., None]; rust = (S(.60, .66, fbm(1024, 22, 7, len(name) * 3 + 1, .65)[:H2]) * S(.48, .60, fbm(1024, 4, 4, len(name))[:H2]))[..., None]; save(name, x * (1 - rust) + np.array([.30, .17, .10]) * rust, np.ones((H2, W2)))
def signs():
    tan, blk, wht = (.62, .52, .37), (.10, .09, .08), (.88, .85, .76)
    stencil('S_Name', ['FORWARD BASE', 'DUNLIN'], blk, 150, bg=(.70, .62, .47), frame=True, w=1100); stencil('S_Hospital', ['FIELD HOSPITAL', 'WALKING WOUNDED  >'], (.86, .84, .76), 130, bg=(.10, .22, .14), frame=True); stencil('S_Motor', ['MOTOR POOL', '10 KPH  -  NO SMOKING'], blk, 120, bg=(.72, .55, .14), frame=True); stencil('S_Stop', ['STOP', 'HAVE ID READY'], wht, 150, bg=(.48, .07, .05), frame=True); stencil('S_Mess', ['MESS TENT', '0530  1130  1730'], blk, 130, bg=tan, frame=True); stencil('S_Danger', ['DANGER', 'FUEL POINT'], wht, 150, bg=(.50, .08, .05), frame=True)
    stencil('S_Ops', ['OPS'], blk, 260); stencil('S_Comms', ['COMMS'], blk, 220); stencil('S_NoEntry', ['AUTHORISED', 'PERSONNEL ONLY'], (.45, .07, .05), 140); stencil('S_T1', ['T-14'], blk, 240); stencil('S_T2', ['DUNLIN 2'], blk, 200); stencil('S_Water', ['POTABLE WATER'], wht, 170); stencil('S_Diesel', ['DIESEL F-34'], wht, 170); stencil('S_Crate1', ['HANDLE WITH CARE', 'LOT 0427-B'], blk, 120); stencil('S_Crate2', ['FRAGILE', 'THIS SIDE UP'], blk, 130); stencil('S_Shelter', ['SHELTER 3', 'MAX 12 PERS.'], blk, 150); stencil('S_Workshop', ['WORKSHOP 1'], wht, 170); stencil('S_Low', ['WATCH YOUR HEAD'], (.70, .50, .08), 150)
def maps():
    n = 1024; f = fbm(n, 3, 7, 77); c = np.ones((n, n, 3), np.float32) * np.array([.80, .74, .60]); lv = f * 26; line = S(.10, .03, np.abs(lv - np.round(lv))); c *= 1 - .45 * line[..., None] * np.array([.5, .8, 1.]); w = S(.36, .355, f)[..., None]; c = c * (1 - w * .4) + np.array([.45, .58, .62]) * w * .4; im = Image.fromarray((c * 255).clip(0, 255).astype(np.uint8)); d = ImageDraw.Draw(im); r = random.Random(3)
    for i in range(0, n, 128): d.line([(i, 0), (i, n)], fill=(90, 100, 120), width=1); d.line([(0, i), (n, i)], fill=(90, 100, 120), width=1)
    p = [(0, 620)]; [p.append((p[-1][0] + 80, p[-1][1] + r.uniform(-60, 60))) for _ in range(14)]; d.line(p, fill=(150, 60, 40), width=6); ft = ImageFont.truetype(FONT + 'BarlowCondensed-SemiBold.ttf', 30)
    for t in ('DUNLIN', 'HILL 412', 'TANAH WELLS', 'OLD QUARRY', 'BRIDGE 7'): x, y = r.randint(80, 800), r.randint(80, 900); d.ellipse([x - 9, y - 9, x + 9, y + 9], outline=(170, 20, 20), width=4); d.text((x + 14, y - 16), t, font=ft, fill=(30, 30, 40))
    d.line([(300, 700), (460, 520), (640, 470)], fill=(180, 20, 20), width=7); d.polygon([(640, 470), (610, 462), (622, 492)], fill=(180, 20, 20)); im.save(D + '/M_Map_BC.png')
net(); barrier(); tracks(); blot('D_Oil_BC', (.035, .03, .026), 41, .25, .6, 3, .9, .2); blot('D_Stain_BC', (.22, .17, .12), 51, .1, .9, 4, .6, .4); blot('D_SandDrift_BC', (.62, .50, .355), 61, .15, .75, 3, .95, .15); streaks('D_Rust_BC', (.27, .13, .06), 5); streaks('D_Grime_BC', (.10, .085, .07), 6, 40); base_dirt(); cracks(); scorch(); debris(); signs(); maps(); print('ok', len(os.listdir(D)))
def details():
    """Tiling close-up detail laid over the borrowed 1K textures. Mid grey (128, linear) changes nothing."""
    n = 512; r = random.Random(12); im = Image.new('L', (n * 3, n * 3), 128); d = ImageDraw.Draw(im)
    for _ in range(150):  # short scratches, wrapped by drawing nine copies
        x, y, a, L = r.uniform(0, n), r.uniform(0, n), r.gauss(.3, .8), r.uniform(6, 70); g = r.choice((96, 104, 150, 164))
        for ox in range(3):
            for oy in range(3): d.line([(x + ox * n, y + oy * n), (x + ox * n + L * math.cos(a), y + oy * n + L * math.sin(a))], fill=g, width=1)
    sc = np.asarray(im.crop((n, n, 2 * n, 2 * n)).filter(ImageFilter.GaussianBlur(.6))).astype(np.float32) / 255 - .5; g1 = np.random.default_rng(5).random((n, n)).astype(np.float32); g1 = np.asarray(Image.fromarray((g1 * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.8))).astype(np.float32) / 255 - .5
    f = fbm(n, 8, 6, 91) - .5; pits = S(.66, .74, fbm(n, 64, 3, 92)); h = .5 + sc * .9 + g1 * .55 + f * .42 - pits * .16; save('T_DetailPaint', np.repeat(np.clip(h, .2, .8)[..., None], 3, -1), None, T); normal(np.asarray(Image.fromarray((np.clip(h, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.7))).astype(np.float32) / 255, 3.2).save(T + '/T_DetailPaint_N.png')
    y, x = np.mgrid[0:n, 0:n] / n; k = 40; over = ((np.floor(x * k) + np.floor(y * k)) % 2) == 0; u, v = (x * k) % 1 - .5, (y * k) % 1 - .5; warp, weft = np.cos(u * 3) * (1 - .35 * np.abs(v)), np.cos(v * 3) * (1 - .35 * np.abs(u)); h = np.where(over, warp, weft) * .30 + .30 + (fbm(n, 32, 4, 93) - .5) * .3 + (fbm(n, 5, 3, 94) - .5) * .2; h = h - h.mean() + .5; save('T_DetailWeave', np.repeat(np.clip(h, .2, .8)[..., None], 3, -1), None, T); normal(np.clip(h, 0, 1).astype(np.float32), 3).save(T + '/T_DetailWeave_N.png')
def whiteboard():
    W, Hh = 1024, 720; n = fbm(1024, 6, 6, 71)[:Hh]; a = np.ones((Hh, W, 3), np.float32) * np.array([.86, .87, .85]) * (.93 + .12 * n[..., None]); sm = S(.55, .75, fbm(1024, 4, 5, 72)[:Hh])[..., None]; a = a * (1 - .10 * sm); im = Image.fromarray((a.clip(0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im); ft = lambda s: ImageFont.truetype(FONT + 'BarlowCondensed-Medium.ttf', s); blk, red, blu = (40, 42, 46), (165, 36, 30), (34, 62, 130); q = random.Random(2)
    def ink(pts, c, w=4): d.line([(x + q.uniform(-1.5, 1.5), y + q.uniform(-1.5, 1.5)) for x, y in pts], fill=c, width=w, joint='curve')
    def text(x, y, t, s, c):  # letter by letter with a little wobble, so it reads as a marker, not as type
        for ch in t: d.text((x, y + q.uniform(-2.5, 2.5)), ch, font=ft(s + q.randint(-2, 2)), fill=c); x += ft(s).getlength(ch) + 1.5
    text(40, 24, 'PATROLS', 62, blk); ink([(38, 98), (330, 96)], blk); [text(46, 118 + i * 58, t, 46, c) for i, (t, c) in enumerate((('0600  N ROAD   A SECT', blk), ('0930  WELLS    B SECT', blk), ('1400  QUARRY   C SECT', blk), ('2100  STAND-TO  ALL', red)))]; ink([(44, 200), (440, 204)], red, 3)
    text(40, 392, 'WATER   2 DAYS', 52, blu); text(40, 456, 'DIESEL  LOW !', 52, red); text(40, 520, 'BIRD    NOT TODAY', 52, blk); text(40, 610, 'NET 1  46.250   NET 2  51.700', 40, blk)
    cx, cy = 760, 250; ink([(cx - 190, cy - 170), (cx + 200, cy - 175), (cx + 205, cy + 165), (cx - 185, cy + 175), (cx - 190, cy - 170)], blk, 5); ink([(cx - 60, cy + 175), (cx - 66, cy + 60), (cx - 58, cy - 60), (cx + 30, cy - 120), (cx + 200, cy - 118)], blu, 4); [ink([(x - 24, y - 16), (x + 24, y - 16), (x + 24, y + 16), (x - 24, y + 16), (x - 24, y - 16)], blk, 4) for x, y in ((cx - 130, cy - 90), (cx + 130, cy - 10), (cx + 90, cy + 110), (cx + 140, cy + 70))]; ink([(cx - 26, cy + 26), (cx + 26, cy - 26)], red, 6); ink([(cx - 26, cy - 26), (cx + 26, cy + 26)], red, 6); text(cx - 110, cy + 200, 'WRECK - KEEP CLEAR', 38, red); ink([(cx + 10, cy + 196), (cx + 2, cy + 40)], red, 3)
    [ink([(cx - 176 + i * 7, cy + 330), (cx - 176 + i * 7, cy + 372)], blk, 3) for i in range(0, 52) if i % 6 != 5]; [ink([(cx - 182 + i * 42, cy + 366), (cx - 146 + i * 42, cy + 336)], blk, 3) for i in range(8)]; im.filter(ImageFilter.GaussianBlur(.5)).save(D + '/S_Board.png')
details(); whiteboard()
