"""Decal atlas for Blackridge, 4 x 4 cells of 512 px, all drawn here: T_BlackridgeDecals_BC.png (colour + alpha).
  $VENV/python Tools/maps/blackridge/decals.py       font: Oswald (SIL OFL) from the raw folder
 row 0: leak, leak, leak, rust run | row 1: blood drag, blood pool, blood spatter, hand smears | row 2: cracks, cracks, mould, soot | row 3: tally marks, 'WARD 2', 'MORTUARY', 'NO ADMITTANCE'"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
S = 512; rng = np.random.default_rng(3); HERE = os.path.dirname(os.path.abspath(__file__)); OUT = HERE + '/../../../Assets/Game/Maps/Blackridge/Textures/T_BlackridgeDecals_BC.png'; import sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); from where import FONTS; FONT = FONTS + 'Oswald.ttf'
fx = np.fft.fftfreq(S)[None, :] * S; fy = np.fft.fftfreq(S)[:, None] * S; Y, X = np.mgrid[0:S, 0:S] / S
def nz(beta, ax=1., ay=1., lo=1.):
    f = np.sqrt((fx * ax) ** 2 + (fy * ay) ** 2); f[0, 0] = 1; a = np.where(f >= lo, f ** -beta, 0); n = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((S, S))) * a)); p, q = np.percentile(n, (1, 99)); return np.clip((n - p) / (q - p), 0, 1)
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def cell(rgb, a): return np.dstack([np.broadcast_to(np.asarray(c, float) if np.ndim(c) else np.full((S, S), c), (S, S)) for c in rgb] + [np.clip(a, 0, 1)])
edge = lambda m=.06: sm(0, m, X) * sm(0, m, 1 - X) * sm(0, m, Y) * sm(0, m, 1 - Y)
def leak(c0, c1, k):
    s = nz(1.2, 1, 16); t = nz(.8, 1, 40); reach = .35 + .6 * nz(1.6, 1, 60)[:1]; body = np.clip(s * 1.5 - .45, 0, 1) * (.5 + .5 * t); a = body * sm(0, .22, reach - Y) * (1 - .55 * Y) * sm(0, .02, Y) * sm(0, .16, X) * sm(0, .16, 1 - X); rim = np.exp(-((Y - reach * .97) / .012) ** 2) * body * .5; m = nz(1.4)
    return cell([c0[i] * m + c1[i] * (1 - m) for i in range(3)], (a * k + rim * edge(.14)) * 1.15)
def blood(mask, dry=.5):
    m = nz(1.5); thick = np.clip(mask * 1.2, 0, 1); return cell([.060 * (1 - thick * dry) + .012 * m, .006 + .004 * m, .004 + .004 * m], np.clip(mask, 0, 1))
def drag():
    w = .5 + (nz(2.2, 40, 1)[:, :1] - .5) * .22; d = np.abs(X - w); body = sm(.24, .10, d + (nz(1.2, 1, 14) - .5) * .16); st = np.clip(nz(.9, 1, 34) * 1.7 - .35, 0, 1); return blood(body * (.25 + .75 * st) * sm(0, .08, Y) * sm(0, .55, 1 - Y) * edge(.04))
def pool(): r = np.hypot(X - .5, Y - .5) + (nz(2.1) - .5) * .34; b = sm(.36, .335, r); rim = np.exp(-((r - .345) / .012) ** 2); return blood(np.clip(b * .94 + rim * .2, 0, 1) * edge(), .75)
def spatter():
    im = Image.new('L', (S * 2, S * 2)); d = ImageDraw.Draw(im); o = np.array([.18, .72]) * S * 2
    for _ in range(420): a = rng.normal(-.62, .42); q = abs(rng.normal(0, .36)) * S * 2; p = o + np.array([np.cos(a), np.sin(a)]) * q; r = max(1, rng.exponential(6) * (1 - q / (S * 2.4))); l = r * (1 + q / S * 1.4); u = np.array([np.cos(a), np.sin(a)]); [d.ellipse([*(p + u * l * t - r * (1 - abs(t) * .7)), *(p + u * l * t + r * (1 - abs(t) * .7))], fill=255) for t in np.linspace(-1, 1, 7)]
    return blood(np.asarray(im.resize((S, S), Image.LANCZOS)) / 255. * edge(.03), .3)
def hands():
    im = Image.new('L', (S, S)); d = ImageDraw.Draw(im)
    for cx, cy, s, rot in ((150, 120, 1., -.15), (330, 170, .95, .2)):
        for i, (fxo, l) in enumerate(((-34, 62), (-12, 74), (10, 70), (31, 56))):
            for t in np.linspace(0, 1, 60): x = cx + fxo * s + rot * t * 240 + rng.normal(0, 1.2); y = cy + t * (120 + l * 2.6); w = 9 * s * (1 - t * .55); d.ellipse([x - w, y - w, x + w, y + w], fill=int(235 * (1 - t) ** .6))
        d.ellipse([cx - 44, cy - 58, cx + 44, cy + 20], fill=225)
    m = np.asarray(im.filter(ImageFilter.GaussianBlur(1.6))) / 255.; return blood(m * (.35 + .65 * np.clip(nz(.9, 1, 9) * 1.6 - .3, 0, 1)), .2)
def cracks(n):
    im = Image.new('L', (S * 2, S * 2)); d = ImageDraw.Draw(im)
    def go(p, a, w, l):
        while l > 0 and w > .5:
            a += rng.normal(0, .32); q = p + np.array([np.cos(a), np.sin(a)]) * 13; d.line([*p, *q], fill=255, width=int(max(1, w))); p = q; l -= 13; w *= .992
            if rng.random() < .07: go(p, a + rng.choice([-1, 1]) * rng.uniform(.5, 1.1), w * .6, l * .5)
    for _ in range(n): go(np.array([rng.uniform(.3, .7) * S * 2, rng.uniform(.02, .2) * S * 2]), 1.57 + rng.normal(0, .3), 7, 900)
    m = np.asarray(im.resize((S, S), Image.LANCZOS)) / 255.; soft = np.asarray(im.filter(ImageFilter.GaussianBlur(9)).resize((S, S))) / 255.; return cell([.05, .042, .035], (m * .95 + soft * .5) * edge(.05))
def mould(): r = np.hypot(X - .5, Y - .5); a = sm(.5, .12, r + (nz(1.8) - .5) * .5) * np.clip(nz(.75) * 2.1 - .75, 0, 1); return cell([.045, .055, .035], a * edge(.05) * .9)
def soot(): r = np.hypot((X - .5) * 1.1, (Y - .62) * .8); return cell([.018, .016, .014], sm(.47, .02, r + (nz(1.7) - .5) * .3) * edge(.05) * .92)
def tally():
    im = Image.new('L', (S * 2, S * 2)); d = ImageDraw.Draw(im); 
    for row in range(5):
        for g in range(4 if row < 4 else 2):
            x0 = 120 + g * 205 + rng.normal(0, 9); y0 = 110 + row * 170 + rng.normal(0, 8)
            for i in range(4): x = x0 + i * 30 + rng.normal(0, 3); d.line([x, y0, x + rng.normal(0, 7), y0 + 105 + rng.normal(0, 9)], fill=235, width=5)
            d.line([x0 - 22, y0 + 84 + rng.normal(0, 8), x0 + 118, y0 + 24 + rng.normal(0, 8)], fill=235, width=5)
    return cell([.62, .58, .50], np.asarray(im.resize((S, S), Image.LANCZOS)) / 255. * (.45 + .55 * nz(.9)))
def stencil(lines, col):
    im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); f = ImageFont.truetype(FONT, 10)
    hs = []; 
    for t in lines:
        z = 20
        while ImageFont.truetype(FONT, z + 4).getlength(t) < S * .86 and z < 190: z += 4
        hs.append((t, ImageFont.truetype(FONT, z), z))
    y = (S - sum(h[2] * 1.12 for h in hs)) / 2
    for t, f, z in hs: d.text((S / 2, y + z * .56), t, font=f, fill=255, anchor='mm'); y += z * 1.12
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(.7))) / 255.; wear = sm(.24, .42, nz(1.1)) * sm(.05, .2, nz(.7)); return cell(col, a * wear * .92)
sepia, umber = (.24, .15, .07), (.10, .065, .035); C = [[leak(sepia, umber, .85), leak(sepia, umber, .7), leak((.12, .12, .08), umber, .8), leak((.40, .16, .05), (.18, .07, .03), .95)], [drag(), pool(), spatter(), hands()], [cracks(2), cracks(1), mould(), soot()], [tally(), stencil(['WARD', '2'], (.09, .11, .10)), stencil(['MORTUARY'], (.10, .12, .12)), stencil(['NO', 'ADMITTANCE', 'STAFF ONLY'], (.42, .06, .04))]]
A = np.vstack([np.hstack(r) for r in C]); A[..., :3] = np.clip(A[..., :3], 0, 1) ** (1 / 2.2); Image.fromarray((np.clip(A, 0, 1) * 255).astype(np.uint8), 'RGBA').save(OUT); print('ok', OUT)
