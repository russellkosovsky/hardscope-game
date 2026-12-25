"""The wall of the missing: prints, flyers and notes on one atlas (T_Missing_BC, _N, _MAS, 2048 or less) and missing.json, which says where each one is, how large it is in the world and what it is. HMissing in BuildWhiteHouse.House.cs hangs them.
  $PY Tools/maps/whitehouse/missing_wall.py --sets <dir>/sets       places behind the people, blurred; then missing.py in Blender
  $PY Tools/maps/whitehouse/missing_wall.py <dir> [--look <picture>]
Hands: free fonts (SIL OFL, credits.json). Every name is invented."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.ndimage import gaussian_filter as blur, map_coordinates
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from surfaces import N, sm, mix, u8, normal, lum, ROOT
from where import RAW, FONTS
TEX = os.environ.get('HS_LOOK') or ROOT + '/Assets/Game/Maps/WhiteHouse/Textures'
def rgb(a): return Image.fromarray(u8(a))
# ================================================================ places behind the people
def discs(a, r, n, size, cols, soft=2.0, k=(.25, .8), ys=(0, 1)):
    """Lights and leaves out of focus: round spots, a little brighter at their rim."""
    H, W = a.shape[:2]
    for _ in range(n):
        q = size * r.uniform(.5, 1.3); x, y = r.uniform(-.05, 1.05) * W, r.uniform(*ys) * H; x0, x1, y0, y1 = int(max(0, x - q - 3)), int(min(W, x + q + 3)), int(max(0, y - q - 3)), int(min(H, y + q + 3))
        if x1 <= x0 or y1 <= y0: continue
        Y, X = np.mgrid[y0:y1, x0:x1]; d = np.hypot(X - x, Y - y) / q; m = sm(1.0 + soft / q, 1.0 - soft / q, d) * (.72 + .28 * d ** 4) * r.uniform(*k); c = np.asarray(cols[r.integers(len(cols))], np.float32) * r.uniform(.75, 1.2); a[y0:y1, x0:x1] = mix(a[y0:y1, x0:x1], c, m)
def sets(out):
    os.makedirs(out, exist_ok=True); W, H = 1024, 640; Y, X = np.mgrid[0:H, 0:W].astype(np.float32); u, v = X / W, Y / H; flat = lambda c: np.broadcast_to(np.asarray(c, np.float32), (H, W, 3)).copy(); z = lambda s, b=1.6, lo=1: N(1024, s)(b, lo=lo)[:H, :W]
    def save(n, a, s=0): a = blur(a, (s, s, 0)) if s else a; rgb(a).save(f'{out}/{n}.png')
    def box(a, x0, y0, x1, y1, c): a[int(y0 * H):int(y1 * H), int(x0 * W):int(x1 * W)] = c
    save('white', flat((.80, .80, .78)) * (1 - .10 * z(1))[..., None]); save('pale', mix((.50, .60, .70), (.60, .69, .77), z(2, 2.)))
    save('mottled', mix((.10, .13, .20), (.34, .40, .50), sm(.2, .9, z(3, 2.2)) * (1 - .8 * np.hypot((u - .5) * 1.5, v - .45)).clip(0, 1)), 6); save('dark', mix((.030, .028, .030), (.17, .13, .10), (1 - 1.5 * np.hypot((u - .5) * 1.4, v - .4)).clip(0, 1) * (.6 + .4 * z(4, 2.))), 5)
    a = .5 + .5 * np.sin(u * 150 + 2.4 * np.sin(u * 23)); save('curtain', mix((.24, .045, .030), (.70, .20, .09), a ** .8) * (.9 + .1 * z(5))[..., None], 1.5)
    r = np.random.default_rng(11); a = mix((.16, .24, .09), (.42, .52, .24), z(6, 1.8)); a = mix(a, (.62, .72, .80), sm(.32, .02, v + .25 * z(7, 1.8)) * .8); discs(a, r, 420, 24, [(.13, .22, .06), (.24, .36, .10), (.42, .52, .18), (.58, .66, .30)]); discs(a, r, 60, 20, [(.90, .92, .62), (.80, .90, .86)], k=(.2, .7), ys=(0, .55)); save('leaves', a, 5)
    a = blur(a, (3, 3, 0)) * .92; discs(a, r, 95, 21, [(.72, .10, .12), (.86, .30, .34), (.92, .74, .68)], k=(.5, .95), ys=(.35, 1)); save('roses', a, 4)
    a = mix((.36, .56, .80), (.78, .87, .93), sm(0, .52, v)); a = mix(a, (.16, .34, .46), sm(.500, .512, v)); a = mix(a, (.42, .62, .66), sm(.55, .66, v) * z(8, 1.4)); a = mix(a, (.80, .70, .52), sm(.66, .70, v + .02 * np.sin(u * 9))); a = mix(a, (.97, .97, .95), sm(.62, .85, N(1024, 9)(2.2, .45, 1.6)[:H, :W]) * sm(.45, .05, v) * .8); save('sea', a, 5)
    a = mix((.55, .66, .78), (.90, .92, .93), sm(0, .55, v)); ridge = .50 + .10 * (z(10, 2.2)[40] - .5) - .06 * np.sin(u[0] * 5); a = mix(a, (.80, .84, .90), sm(-.004, .004, v - ridge[None])); 
    im = rgb(a); d = ImageDraw.Draw(im)
    for _ in range(70): x, b, h = r.uniform(0, W), r.uniform(.50, .74) * H, r.uniform(40, 130); d.polygon([(x, b - h), (x - h * .24, b), (x + h * .24, b)], fill=(40, 58, 56)); d.polygon([(x, b - h), (x - h * .10, b - h * .55), (x + h * .16, b - h * .50)], fill=(196, 206, 214))
    save('snow', np.asarray(im, np.float32) / 255, 7)
    a = mix((.42, .54, .66), (.86, .87, .84), sm(0, .4, v)); x = -.02
    while x < 1: w = r.uniform(.07, .15); top = r.uniform(.05, .30); c = np.array(((.52, .30, .22), (.70, .62, .50), (.46, .44, .43), (.60, .48, .36))[r.integers(4)]) * r.uniform(.8, 1.1); box(a, max(0, x), top, min(1, x + w), .78, c); [box(a, max(0, x + w * (.12 + .3 * i)), top + .05 + .11 * j, min(1, x + w * (.27 + .3 * i)), top + .11 + .11 * j, np.array((.20, .24, .28)) * r.uniform(.7, 1.8)) for i in range(3) for j in range(6) if top + .11 + .11 * j < .74 and x + w * (.12 + .3 * i) > 0]; x += w
    box(a, 0, .78, 1, 1, (.36, .36, .37)); save('street', a, 8)
    a = mix((.45, .55, .66), (.80, .84, .86), sm(0, .7, v + .2 * z(12, 2.2))); box(a, 0, .72, 1, 1, (.40, .42, .40)); im = rgb(a); d = ImageDraw.Draw(im); d.ellipse([560, 300, 1000, 470], fill=(54, 62, 70)); d.rectangle([330, 345, 640, 380], fill=(54, 62, 70)); d.rectangle([480, 268, 1024, 278], fill=(60, 66, 72)); d.rectangle([765, 262, 785, 310], fill=(60, 66, 72)); d.ellipse([830, 330, 960, 400], fill=(150, 170, 184)); save('sky', np.asarray(im, np.float32) / 255, 8)
    a = mix((.60, .46, .30), (.44, .33, .22), v) * (.93 + .07 * np.sin(u * 190))[..., None]; box(a, .10, .12, .28, .52, (.24, .14, .07)); box(a, .12, .155, .26, .485, (.44, .48, .42)); box(a, .72, .20, .97, 1, (.20, .12, .07))
    for j in range(5): [box(a, .735 + .022 * i, .24 + .15 * j, .753 + .022 * i, .35 + .15 * j, np.array(((.46, .12, .09), (.13, .22, .28), (.50, .42, .24), (.17, .25, .15))[r.integers(4)]) * r.uniform(.6, 1.2)) for i in range(10) if r.random() > .12]
    q = np.hypot((u - .58) * 1.6, v - .30); a = a + np.array((.85, .55, .24)) * np.exp(-(q / .16) ** 2)[..., None]; save('room', a, 7)
    a = mix((.72, .66, .52), (.56, .50, .40), v); box(a, 0, .60, 1, .64, (.50, .34, .20)); [box(a, .05 + .19 * i, .05, .22 + .19 * i, .33, np.array((.44, .54, .50)) * (.94 + .1 * (i % 2))) for i in range(5)]; discs(a, r, 34, 26, [(.62, .14, .09), (.80, .62, .18), (.24, .36, .28), (.88, .86, .80), (.55, .34, .16)], k=(.8, 1), ys=(.44, .60)); discs(a, r, 9, 40, [(.45, .43, .42), (.62, .60, .57)], k=(.8, 1), ys=(.36, .5)); save('kitchen', a, 7)
    a = mix((.90, .82, .72), (.80, .70, .62), v); [box(a, i / 14, 0, i / 14 + .034, 1, (.86, .74, .68)) for i in range(14)]; box(a, .62, .30, .98, .36, (.92, .90, .86)); discs(a, r, 12, 30, [(.42, .62, .74), (.86, .54, .46), (.90, .78, .38), (.52, .66, .46)], k=(.9, 1), ys=(.18, .28)); q = sm(.5, .0, np.hypot((u - .1) * 1.4, v - .35)); a = a + np.array((.5, .5, .5))[None, None] * q[..., None] * .5; save('nursery', a, 7)
    a = flat((.050, .032, .028)) * (1 + 1.6 * z(13, 2.))[..., None]; discs(a, r, 40, 34, [(.18, .11, .07), (.10, .06, .10)], k=(.3, .7)); discs(a, r, 90, 17, [(1., .78, .40), (1., .62, .26), (.95, .22, .16), (.32, .72, .40), (1., .90, .70)], k=(.45, 1), ys=(.0, .72)); save('lights', a, 1.6)
    a = mix((.46, .38, .27), (.27, .20, .14), v); [box(a, x0, .06, x0 + .055, 1, (.78, .72, .60)) for x0 in (.12, .38, .80)]; box(a, .50, .20, .69, 1, (.17, .085, .045)); q = np.hypot((u - .27) * 1.6, v - .26); a = a + np.array((1., .70, .34)) * np.exp(-(q / .10) ** 2)[..., None]; q = np.hypot((u - .92) * 1.6, v - .22); a = a + np.array((1., .66, .30)) * np.exp(-(q / .08) ** 2)[..., None]; save('hall', a, 8); print('sets', len(os.listdir(out)))
if __name__ == '__main__' and '--sets' in sys.argv: sets(sys.argv[sys.argv.index('--sets') + 1]); sys.exit()
# ================================================================ prints
SC = 58            # pixels a centimetre while drawing; the atlas has half of it
PEN, MARK, RED, GREY, WHITE = (.055, .075, .20), (.045, .040, .045), (.52, .045, .035), (.17, .16, .17), (.90, .89, .85)
def font(n, s): return ImageFont.truetype(f'{FONTS}{n}.ttf', max(8, int(s)))
_pool = {}
def noise(r, H, W, b, lo=1):
    """Noise from a small store, each time another piece of it: one transform for each kind instead of a thousand."""
    k = (round(b, 1), lo); i = int(r.integers(2)); n = 1280
    if (k, i) not in _pool: _pool[(k, i)] = N(n, 700 + 13 * i + int(k[0] * 10) + 100 * lo)(k[0], lo=lo)
    a = np.roll(_pool[(k, i)], (int(r.integers(n)), int(r.integers(n))), (0, 1)); a = a[::-1] if r.random() < .5 else a; return a[:H, :W]
class Print:
    """A piece of paper: colour, height in millimetres (for the light), gloss. Sizes in centimetres, origin in the upper left corner."""
    def __init__(s, name, w, h, col=(.86, .85, .81), seed=0, gloss=.16):
        s.name, s.w, s.h = name, w, h; s.parts = []; s.W, s.H = int(w * SC), int(h * SC); s.r = np.random.default_rng(seed + 9000); s.y, s.x = np.mgrid[0:s.H, 0:s.W].astype(np.float32) / SC; s.a = np.broadcast_to(np.asarray(col, np.float32), (s.H, s.W, 3)) * (.95 + .07 * s.z(1.0))[..., None]; s.d = np.zeros((s.H, s.W), np.float32); s.g = np.full((s.H, s.W), gloss, np.float32); s.face = None
    def z(s, b=1.5, lo=1): return noise(s.r, s.H, s.W, b, lo)
    def edge(s): return np.minimum(np.minimum(s.x, s.w - s.x), np.minimum(s.y, s.h - s.y))
    def tint(s, m, col, k=1.): s.a = s.a * mix((1, 1, 1), col, np.clip(m * k, 0, 1))
    def ink(s, m, col, k=1.): m = np.clip(m * k, 0, 1)[..., None]; s.a = s.a * (1 - m) + np.asarray(col, np.float32) * m
    def photo(s, src, box, look, face=(.5, .36), zoom=1., shift=(0, 0)):
        """src: picture from missing.py, box: x, y, w, h on the paper. Keeps where the face is, for whoever scratches it out."""
        x, y, w, h = box; im = src if isinstance(src, Image.Image) else Image.open(src).convert('RGB'); W, H = int(w * SC), int(h * SC); k = max(W / im.width, H / im.height) * zoom; im = im.resize((math.ceil(im.width * k), math.ceil(im.height * k)), Image.LANCZOS); cx, cy = (im.width - W) * (.5 + shift[0]), (im.height - H) * (.35 + shift[1]); cx, cy = int(np.clip(cx, 0, im.width - W)), int(np.clip(cy, 0, im.height - H)); a = film(np.asarray(im.crop((cx, cy, cx + W, cy + H)), np.float32) / 255, look, s.r)
        X, Y = int(x * SC), int(y * SC); H, W = min(H, s.H - Y), min(W, s.W - X); s.a[Y:Y + H, X:X + W] = a[:H, :W]; e = EYE.get(s.name)
        if e: m = im.height / e[1]; fx, fy = im.width * (.427 if s.name == 'butler' else .5) - cx, im.height * e[0] - cy + .030 * m; s.face = [(x * SC + fx) / s.W, (y * SC + fy) / s.H, m * .235 / s.W, m * .30 / s.H, (x * SC) / s.W, (y * SC) / s.H, (x + w) * SC / s.W, (y + h) * SC / s.H]
        s.g[Y:Y + H, X:X + W] = .20 if look in ('copy', 'printer') else .60; s.d[Y:Y + H, X:X + W] -= .02; s.box = box
    def write(s, text, x, y, size, col=PEN, fn='ReenieBeanie', angle=0., wild=1., centre=False, bold=0, k=.95, lead=1.02):
        """Lines of handwriting, each word a little off; size = height of the letters in cm. Returns where it ends."""
        rows = text.split('\n'); room = (2 * min(x, s.w - x) - .55 if centre else s.w - x - .35) * SC; sz = size * SC * 1.32; sz *= min(1, room / max(font(fn, sz).getlength(l) * (1.02 if angle == 0 else 1.05) for l in rows)); f = font(fn, sz); ink = [f.getbbox(l or 'x') for l in rows]; up = min(b[1] for b in ink); tall = max(b[3] for b in ink) - up; step = tall * lead; tight = min(1, (s.h - y - .14) * SC / (step * (len(rows) - 1) + tall)) if len(rows) > 3 else 1
        if tight < 1: sz *= tight; f = font(fn, sz); up, tall, step = up * tight, tall * tight, step * tight
        y = min(y, s.h - .14 - (step * (len(rows) - 1) + tall) / SC); s.rows = [(y + i * step / SC, tall / SC, f.getlength(l) / SC) for i, l in enumerate(rows)]; im = Image.new('L', (s.W, s.H)); s.clear(y - abs(math.sin(math.radians(angle))) * room / SC, s.rows[-1][0] + tall / SC); typed = fn in ('SpecialElite-Regular', 'BarlowCondensed-Bold', 'BarlowCondensed-Medium', 'StardosStencil-Bold', 'Oswald', 'AlfaSlabOne-Regular'); t = math.radians(angle)
        for i, l in enumerate(rows):
            wide = f.getlength(l); px = (x * SC - (wide / 2 if centre else 0)); py = y * SC + i * step - up; run = 0
            for w in l.split(' '):
                q = Image.new('L', (int(f.getlength(w) + sz * 1.2), int(sz * 2))); ImageDraw.Draw(q).text((sz * .5, sz * .35), w, font=f, fill=255, stroke_width=round(sz * (.012 + bold) * (0 if typed else 1)), stroke_fill=255); a = angle * -1 + (0 if typed else s.r.normal(0, 1.2) * wild); q = q.rotate(a, resample=Image.BICUBIC, center=(sz * .5, sz)); dy = 0 if typed else s.r.normal(0, .035) * sz * wild
                im.paste(255, (int(px - sz * .5 + run * math.cos(t)), int(py - sz * .35 + dy + run * math.sin(t))), q); run += f.getlength(w + ' ') * (1 if typed else s.r.uniform(.94, 1.04))
        m = np.asarray(im, np.float32) / 255; wob = 0 if typed else .8 * wild; m = map_coordinates(m, [s.y * SC + wob * 5 * (s.z(2.) - .5), s.x * SC + wob * 5 * (s.z(2.) - .5)], order=1) if wob else m; s.ink(blur(m, .5) * (.80 + .26 * s.z(1.3)), col, k); s.d -= m * .015; return s.rows[-1][0] + tall / SC
    def clear(s, y0, y1):
        """Copies of the face keep away from what is written or stuck here."""
        if s.face: f = s.face; y0, y1 = y0 / s.h, y1 / s.h; f[7 if y0 > f[1] else 5] = min(f[7], y0 - .008) if y0 > f[1] else max(f[5], y1 + .008)
    def strip(s, x, y, w, h, angle=0., col=(.80, .72, .52), clear=.0):
        """Tape on the paper: masking tape, or the clear kind that has gone brown."""
        s.clear(y - h / 2 - w / 2 * abs(math.sin(math.radians(angle))) if abs(angle) < 20 else s.h, y + h / 2); t = math.radians(angle); u = (s.x - x) * math.cos(t) + (s.y - y) * math.sin(t); v = (s.y - y) * math.cos(t) - (s.x - x) * math.sin(t); rag = .05 * np.sign(u) * 0 + .06 * (s.z(.6) - .5); m = sm(w / 2 + rag + .012, w / 2 + rag - .012, np.abs(u)) * sm(h / 2 + .010, h / 2 - .010, np.abs(v)); c = np.asarray(col, np.float32) * (.90 + .13 * s.z(.9) + .035 * np.sin(u * 38))[..., None]
        s.a = s.a * (1 - m[..., None] * (1 - clear)) + c * (m * (1 - clear))[..., None] if clear == 0 else s.a * (1 - m[..., None]) + (s.a * np.array([.93, .84, .62]) * .86 + np.array([.10, .075, .03])) * m[..., None]; s.g = s.g * (1 - m) + (.22 if clear == 0 else .72) * m; s.d += m * .16; s.tint(blur(m, SC * .05) * (1 - m), (.78, .76, .72), .8)
    def crease(s, p, q, k=1.):
        """A fold that was opened again: the colour has cracked off along it, the paper stands up a little."""
        (x0, y0), (x1, y1) = p, q; L = math.hypot(x1 - x0, y1 - y0); nx, ny = -(y1 - y0) / L, (x1 - x0) / L; d = (s.x - x0) * nx + (s.y - y0) * ny + .10 * (s.z(2.2) - .5); t = ((s.x - x0) * (x1 - x0) + (s.y - y0) * (y1 - y0)) / (L * L); on = sm(-.04, .04, t) * sm(1.04, .96, t); c = np.exp(-(d / .022) ** 2) * sm(.36, .60, s.z(.8)) + .45 * np.exp(-(d / .06) ** 2) * sm(.58, .74, s.z(.6)); s.ink(c * on, (.84, .81, .74), .92 * k)
        s.tint(np.exp(-((d - .10) / .10) ** 2) * on, (.74, .72, .68), .55 * k); s.a = s.a * (1 + .09 * k * on * np.exp(-((d + .11) / .10) ** 2))[..., None]; s.d += k * on * .42 * np.exp(-np.abs(d) / .16); s.g *= 1 - .6 * np.clip(c * on, 0, 1)
    def crumple(s, k=1.): q = np.abs(s.z(1.9, 2) - .5); r = np.exp(-(q / .018) ** 2); s.d += k * (.5 * s.z(1.8, 2) + .16 * r); s.ink(r * sm(.4, .7, s.z(.7)), (.83, .80, .73), .55 * k); s.a = s.a * (1 - .10 * k * (s.z(1.6, 2) - .5))[..., None]
    def scratch(s, cx, cy, rad, n=46):
        """Somebody did not want to see this face any more: a knife point, down to the white of the paper."""
        im = Image.new('L', (s.W, s.H)); d = ImageDraw.Draw(im); r = s.r; base = r.uniform(-.5, .1)
        for i in range(n):
            a = base + r.normal(0, .28) + (math.pi / 2 if i % 4 == 0 else 0); l = rad * r.uniform(.7, 1.5); x, y = cx + r.normal(0, rad * .30), cy + r.normal(0, rad * .36); p = [((x + math.cos(a) * l * t + r.normal(0, .02)) * SC, (y + math.sin(a) * l * t + .10 * l * math.sin(t * 2 + i)) * SC) for t in np.linspace(-1, 1, 7)]; d.line(p, fill=int(r.uniform(150, 255)), width=int(r.integers(2, 8)), joint='curve')
        m = np.asarray(im, np.float32) / 255; m = np.clip(m * (.55 + .75 * s.z(.6)), 0, 1); hole = blur(m, SC * .05); s.tint(blur(m, 3), (.62, .56, .50), .9); s.ink(np.clip(m * 1.25 + sm(.62, .85, hole) * .9, 0, 1), (.86, .83, .77)); s.d -= m * .30; s.g *= 1 - .75 * m
    def stain(s, cx, cy, rad, col=(.66, .50, .30), k=.8, ring=True): q = np.hypot(s.x - cx, s.y - cy) / rad + (s.z(1.9) - .5) * .55; s.tint(np.maximum(sm(1, .96, q) * .42, np.exp(-((q - .97) / .035) ** 2) * .85 if ring else 0), col, k)
    def blood(s, cx, cy, rad, n=16):
        im = Image.new('L', (s.W, s.H)); d = ImageDraw.Draw(im); r = s.r
        for _ in range(n): a = r.uniform(0, 6.28); l = abs(r.normal(0, rad)); q = r.exponential(rad * .10) + .015; x, y = cx + math.cos(a) * l, cy + math.sin(a) * l; d.ellipse([(x - q) * SC, (y - q * 1.15) * SC, (x + q) * SC, (y + q * 1.15) * SC], fill=235)
        s.ink(blur(np.asarray(im, np.float32) / 255, .8), (.16, .030, .020), .93)
    def old(s, k=1., sun=0.):
        """Three weeks in a cold house, some of them many years in a purse before."""
        e = s.edge(); z = s.z(1.5); s.tint(sm(1.3, 0, e + (z - .5) * 1.6), (.86, .74, .52), .60 * k); s.a = s.a * mix((1, 1, 1), (.985, .93, .79), np.full(s.a.shape[:2], min(1, .55 * k))); s.tint(sm(.60, .95, s.z(1.7)), (.80, .72, .58), .45 * k); s.tint(sm(.66, .9, s.z(.9)), (.80, .78, .74), .35 * k); s.ink(sm(.035, .0, e + .05 * (s.z(.5) - .5)), (.80, .76, .67), .75)      # rubbed edges
        r = s.r; im = Image.new('L', (s.W, s.H)); d = ImageDraw.Draw(im)
        for _ in range(int(9 * k)): x, y, a, l = r.uniform(0, s.w), r.uniform(0, s.h), r.uniform(0, 3.14), r.exponential(.9); d.line([(x * SC, y * SC), ((x + math.cos(a) * l) * SC, (y + math.sin(a) * l) * SC)], fill=int(r.uniform(60, 150)), width=1)
        for _ in range(int(26 * k)): x, y = r.uniform(0, s.w) * SC, r.uniform(0, s.h) * SC; q = r.uniform(.5, 1.7); d.ellipse([x - q, y - q, x + q, y + q], fill=int(r.uniform(70, 170)))
        s.ink(np.asarray(im, np.float32) / 255, (.88, .85, .78), .7)
        if sun: s.a = s.a + (np.array([.80, .74, .62]) - s.a) * (sun * sm(1.15, .1, (s.x / s.w + s.y / s.h) + .3 * (z - .5)))[..., None]
def film(a, look, r):
    H, W = a.shape[:2]; y, x = np.mgrid[0:H, 0:W].astype(np.float32); vig = np.hypot((x / W - .5) * 1.25, (y / H - .5) * 1.1); l = lum(a)[..., None]; grain = blur(r.standard_normal((H, W, 3)).astype(np.float32), (.7, .7, 0)) * 1.7; g = .022; sat = lambda k: l + (a - l) * k; S = lambda v, k: v + k * (v - .5) * (1 - np.abs(2 * v - 1))
    if look == 'fresh': a = S(sat(1.02), .16)
    elif look == 'seventy': a = np.clip(sat(.80), 0, 1) ** .92 * np.array([.88, .80, .64]) + np.array([.115, .080, .070]); g = .032
    elif look == 'flash': a = S(sat(1.08) * np.array([1.02, 1, .96]), .34); a = a * (1.06 - .55 * vig[..., None] ** 2)
    elif look == 'pola': a = S(sat(.88), .10) * np.array([.92, .90, .80]) + np.array([.060, .068, .072]); a = blur(a, (.9, .9, 0)); a = a * (1.04 - .42 * vig[..., None] ** 2); g = .020
    elif look == 'cold': a = S(sat(.82), .12) * np.array([.92, .98, 1.05]); g = .026
    elif look == 'cheap': a = blur(S(sat(1.18), .26), (1.0, 1.0, 0)) * np.array([1.0, .97, .90]) + .012; g = .040
    elif look == 'bw': a = np.repeat(S(l, .30), 3, 2) * np.array([.97, .94, .87]) + .025; g = .042
    elif look == 'copy': v = blur(l[..., 0], .8); v = sm(.16, .74, (v - v.min()) / max(np.ptp(v), .1) + .06 * (blur(r.standard_normal((H, W)), 1.1) * 3)); v = v * (.90 + .10 * blur(r.standard_normal((1, W)), (0, 2)) * 2) ; a = np.repeat(v[..., None], 3, 2) * np.array([.80, .79, .75]) + .055; g = .055
    elif look == 'printer': a = S(sat(.85), .1) * np.array([1., .88, .92]) + .05; a = a * (1 - .16 * (np.sin(y * 2 * math.pi / 21) > .90) * r.uniform(.3, 1, (H, 1)))[..., None]; g = .035
    return np.clip(a + grain * g * (.5 + 1.2 * (1 - np.abs(2 * l - 1))), 0, 1)
def digits(s, text, x, y, h, col=(1.0, .50, .10)):
    """The date a small camera burns into the picture."""
    seg = {'0': 'abcdef', '1': 'bc', '2': 'abged', '3': 'abgcd', '4': 'fgbc', '5': 'afgcd', '6': 'afgedc', '7': 'abc', '8': 'abcdefg', '9': 'abcdfg'}; w = h * .52; im = Image.new('L', (s.W, s.H)); d = ImageDraw.Draw(im); t = max(2, int(h * SC * .13)); P = dict(a=((0, 0), (1, 0)), b=((1, 0), (1, .5)), c=((1, .5), (1, 1)), d=((0, 1), (1, 1)), e=((0, .5), (0, 1)), f=((0, 0), (0, .5)), g=((0, .5), (1, .5)))
    for c in text:
        for q in seg.get(c, ''): d.line([((x + u * w) * SC, (y + v * h) * SC) for u, v in P[q]], fill=255, width=t)
        if c == "'": d.line([((x + w * .5) * SC, y * SC), ((x + w * .4) * SC, (y + h * .25) * SC)], fill=255, width=t)
        x += w * (1.55 if c in seg else .8)
    m = np.asarray(im, np.float32) / 255; s.a = np.clip(s.a + (blur(m, 1.2) * .9 + blur(m, 5) * .5)[..., None] * np.asarray(col, np.float32) * .85, 0, 1)
# ================================================================ who hangs there
# Height of the eyes in the pictures of missing.py (share from the top) and metres of height in them
EYE = dict(butler=(.255, .92), clara=(.388, .40), ella=(.375, .40), mason=(.435, .46), doctor=(.38, .38), mei=(.369, .42), samuel=(.393, .42), papa=(.393, .42), ruth=(.389, .36), tom=(.375, .44), gregor=(.366, .335), elias=(.381, .42), nico=(.5, .52), dad=(.364, .44), gardener=(.4375, .48), henrik=(.375, .36), jonas=(.5, .50), nora=(.378, .37), abel=(.43, .42), pilot=(.458, .48), ilse=(.388, .40), oona=(.417, .36), amara=(.375, .40))
def bordered(n, w, h, look, D, l=.5, t=.5, r=.5, b=.5, seed=0, col=(.88, .87, .83), gloss=.40, **k): p = Print(n, w, h, col, seed, gloss); p.photo(f'{D}/{n}.png', (l, t, w - l - r, h - t - b), look, **k); return p
def people(D):
    L = []; add = lambda p: (L.append(p), p)[1]
    p = add(bordered('butler', 12.4, 16.6, 'seventy', D, .6, .6, .6, 2.5, 1)); p.write('Albert.  31 years in this house,\nand he never dropped a tray', .85, 14.42, .66, PEN, 'Cedarville-Cursive', -.6); p.crease((0, 9.4), (12.4, 8.9)); p.old(1.0); p.stain(11.2, 15.8, 1.6)
    p = add(bordered('clara', 10.4, 12.6, 'pola', D, .65, .65, .65, 2.6, 2)); p.write('Clara, November. She sings\nthe little ones to sleep', .85, 10.55, .74, MARK, 'NothingYouCouldDo', -1); p.old(.6)
    p = add(bordered('ella', 10.4, 12.6, 'pola', D, .65, .65, .65, 2.6, 3)); p.write('ELLA,  the night of the gala', 5.2, 10.85, .80, MARK, 'GloriaHallelujah', -2, centre=True); p.crease((1.2, 0), (0, 3.4), .8); p.old(.35)
    p = add(bordered('mason', 10.2, 15.2, 'cheap', D, .4, .4, .4, .4, 4)); p.old(.8); p.crease((0, 3.6), (10.2, 4.2), .7); p.scratch(4.75, 7.3, 2.5); p.write('HE OPENED IT', 5.1, 12.4, 1.45, RED, 'CoveredByYourGrace', -4, centre=True, bold=.035)
    p = add(Print('doctor', 8.6, 12.6, (.90, .90, .88), 5, .66)); m = sm(1.62, 1.58, p.y); p.ink(m, (.16, .27, .36)); p.ink(sm(.72, .70, np.abs(p.x - 4.3)) * sm(.14, .12, np.abs(p.y - .45)), (.05, .05, .05)); p.write('HOUSE INFIRMARY', 4.3, .72, .56, WHITE, 'BarlowCondensed-Bold', centre=True); p.photo(f'{D}/doctor.png', (1.9, 2.1, 4.8, 5.9), 'cold'); p.write('DR. A. MOLL', 4.3, 8.25, .86, (.10, .12, .15), 'BarlowCondensed-Bold', centre=True); p.write('PHYSICIAN   No. 0114', 4.3, 9.45, .44, (.20, .22, .25), 'BarlowCondensed-Medium', centre=True)
    r = np.random.default_rng(8); x = 1.7
    while x < 6.9: w = r.uniform(.03, .13); p.ink(sm(w / 2 + .012, w / 2 - .012, np.abs(p.x - x)) * (np.abs(p.y - 11.1) < .55), (.08, .08, .08)); x += w + r.uniform(.05, .12)
    p.old(.55); p.stain(7.4, 10.4, 1.1, (.55, .12, .08), .9, False)
    p = add(bordered('mei', 10.2, 15.0, 'fresh', D, 0, 0, 0, 0, 6)); p.old(.4); p.crease((10.2, 1.8), (7.6, 0), .9); p.strip(5.1, 13.4, 9.4, 1.75, -2.5); p.write('Mei, night nurse, 28', 5.1, 12.98, .86, MARK, 'PatrickHand-Regular', -2.5, centre=True)
    p = add(bordered('samuel', 10.4, 15.2, 'fresh', D, .5, .5, .5, .5, 7)); p.write('Samuel, 22 May', 1.0, 12.2, .86, WHITE, 'JustMeAgainDownHere', -3, bold=.02); p.write('home by Christmas, he said', 1.0, 13.35, .62, WHITE, 'JustMeAgainDownHere', -3, bold=.015); p.old(.4); p.crease((0, 11.4), (3.6, 15.2)); p.crease((5.1, 0), (5.4, 15.2), .6)
    p = add(bordered('papa', 10.4, 14.4, 'seventy', D, .55, .55, .55, 2.0, 8)); p.write('PAPA.  Grey coat, blue scarf', 5.2, 12.95, .74, MARK, 'PatrickHand-Regular', .8, centre=True); p.old(1.3); p.stain(2.0, 11.6, 2.1); p.crease((0, 6.6), (10.4, 7.0), .8)
    p = add(bordered('ruth', 7.4, 9.4, 'fresh', D, .35, .35, .35, 1.15, 9)); p.write('Ruth L., 2nd floor', 3.7, 8.35, .56, PEN, 'ShadowsIntoLight', -1, centre=True); p.crumple(.9); p.old(.6)
    p = add(Print('jun', 5.4, 18.6, (.86, .85, .82), 10, .55)); [p.photo(f'{D}/jun{i + 1}.png', (.42, .42 + 4.42 * i, 4.56, 4.12), 'bw') for i in range(4)]; p.old(.8); p.crease((0, 9.05), (5.4, 9.25), 1.0)
    p = add(Print('tom', 11.6, 15.6, (.36, .345, .32), 11, .12)); e = np.maximum(np.abs(p.x - 5.8) - 4.45, np.abs(p.y - 6.9) - 5.6); p.ink(np.exp(-(e / .035) ** 2), (.78, .72, .58)); p.ink(np.exp(-((e - .32) / .025) ** 2), (.62, .55, .40)); p.photo(f'{D}/tom.png', (1.45, 1.4, 8.7, 11.0), 'fresh'); p.write('Tom, first day.  3 Sept.', 5.8, 13.55, .84, (.86, .83, .74), 'LaBelleAurore', -1, centre=True, bold=.02); p.old(.6)
    p = add(bordered('gregor', 15.2, 10.6, 'cheap', D, .5, .5, .5, 1.5, 12)); p.write('Uncle Gregor, Easter', 7.6, 9.32, .74, PEN, 'Cedarville-Cursive', -.5, centre=True); p.old(1.1); p.crease((10.6, 0), (11.0, 10.6), .9)
    p = add(bordered('elias', 9.6, 13.4, 'cold', D, .45, .45, .45, 1.7, 13)); p.write('Elias, 2nd violin', 4.8, 11.85, .98, PEN, 'Zeyada', -2, centre=True, bold=.03); p.old(.7); p.blood(8.2, 11.6, 1.3)
    p = add(bordered('nico', 10.2, 14.4, 'flash', D, .4, .4, .4, .4, 14)); p.write('NICO, from the kitchen', 5.1, 11.2, .80, MARK, 'GloriaHallelujah', -3, centre=True, bold=.03); p.write('anybody??', 6.8, 12.5, .92, RED, 'GloriaHallelujah', -7, centre=True, bold=.03); p.old(.8); p.stain(2.3, 2.5, 2.2); p.crumple(.45)
    p = add(bordered('dad', 10.2, 14.6, 'cheap', D, .45, .45, .45, 2.3, 15)); p.write('MY DAD', 5.1, 12.7, 1.35, (.10, .22, .52), 'GloriaHallelujah', -2, wild=2, centre=True, bold=.05); p.old(.6); p.crease((0, 5.2), (10.2, 4.8), .8)
    p = add(bordered('gardener', 10.4, 15.4, 'seventy', D, .5, .5, .5, 2.2, 16)); p.write('Old Tomas and his roses, June', .8, 13.45, .62, PEN, 'Cedarville-Cursive', -.8); p.write('buried, day 3', 5.6, 14.35, .70, MARK, 'ReenieBeanie', -2, bold=.03); p.old(1.2, .55); p.crease((10.4, 9), (7.4, 15.4), .8)
    p = add(bordered('henrik', 15.2, 10.4, 'fresh', D, .45, .45, .45, .45, 17)); digits(p, "14  6 '19", 10.7, 8.95, .52); p.write('Henrik', 1.1, 8.2, 1.15, WHITE, 'NothingYouCouldDo', -4, bold=.03); p.old(.4); p.crease((3.4, 0), (3.1, 10.4), .9); p.crease((0, 7.6), (4.4, 10.4), .6)
    p = add(bordered('jonas', 10.4, 12.6, 'pola', D, .65, .65, .65, 2.6, 18)); p.write('JONAS !!  staff party, 20 Dec', 5.2, 10.9, .80, RED, 'CoveredByYourGrace', -1.5, centre=True, bold=.015); p.old(.5); p.crumple(.5)
    p = add(bordered('nora', 7.6, 9.8, 'cold', D, .35, .35, .35, .35, 19)); p.old(.35); p.strip(3.8, 8.75, 7.0, 1.35, 1.5, (.74, .77, .78)); p.write('Nora, gate 4', 3.8, 8.42, .74, MARK, 'PatrickHand-Regular', 1.5, centre=True)
    p = add(bordered('abel', 9.6, 13.2, 'fresh', D, .4, .4, .4, .4, 20)); p.write('Abel, 2 Feb.', 1.0, 11.2, .95, WHITE, 'ReenieBeanie', -3, bold=.035); p.old(.35); p.crease((9.6, 7.8), (0, 8.6), .9); p.strip(1.0, .8, 3.4, 1.5, -44, clear=.7)
    p = add(bordered('pilot', 9.4, 13.0, 'bw', D, .5, .5, .5, 2.1, 21)); p.write('He said he comes\nback for us', 4.7, 11.0, .74, PEN, 'ReenieBeanie', -2, centre=True, bold=.015); p.old(.9); p.crease((0, 2.6), (3.0, 0), 1.); p.crumple(.35)
    p = add(bordered('ilse', 10.2, 13.6, 'pola', D, .75, .75, .75, 2.0, 22)); p.ink(sm(.16, .10, p.edge() + .10 * (np.sin(p.x * 13) * np.sin(p.y * 13))), (.33, .30, .26), .6); p.write('Grandma Ilse, 80 today', 5.1, 12.0, .74, PEN, 'LaBelleAurore', -.5, centre=True, bold=.015); p.old(1.2); p.crease((0, 10.4), (10.2, 9.9), .7)
    p = add(bordered('oona', 9.6, 13.0, 'cheap', D, 0, 0, 0, 0, 23)); p.write('Oona', .9, .5, 1.3, WHITE, 'NothingYouCouldDo', -5, bold=.04); p.old(.6); p.strip(4.8, 11.35, 8.9, 1.95, 2.0); p.write('She came back on day 6.\nIt is not her.', .8, 10.68, .74, MARK, 'PatrickHand-Regular', 2.0)
    p = add(bordered('amara', 9.8, 13.6, 'fresh', D, .45, .45, .45, 1.8, 24)); p.write('Amara', 1.2, 12.0, 1.0, PEN, 'Zeyada', -2, bold=.03); p.old(.4); p.write('FOUND', 5.6, 11.95, 1.5, RED, 'CoveredByYourGrace', -8, bold=.03); q = np.hypot((p.x - 7.1) / 2.0, (p.y - 12.45) / .95) + .06 * (p.z(1.8) - .5); p.ink(np.exp(-((q - 1) / .035) ** 2), RED, .85)
    return L
def flyers(D):
    L = []; add = lambda p: (L.append(p), p)[1]; T = 'SpecialElite-Regular'; K = (.86, .85, .81)
    p = add(Print('f_mei', 14.8, 20.6, K, 40)); p.write('MISSING', 7.4, .9, 2.0, MARK, 'BarlowCondensed-Bold', centre=True); p.photo(f'{D}/mei.png', (3.2, 4.0, 8.4, 9.6), 'copy', zoom=1.05); p.write('MEI, 28, night nurse.\nWhite cardigan, small scar\non the chin. Last seen at\nthe infirmary, day 5.', 1.5, 14.4, .74, MARK, T); p.crease((0, 10.3), (14.8, 10.2)); p.old(.8)
    p = add(Print('f_papa', 14.8, 20.6, (.84, .82, .75), 41)); p.write('HAVE YOU\nSEEN HIM?', 7.4, .7, 1.75, MARK, 'CoveredByYourGrace', -2, centre=True, bold=.03); p.photo(f'{D}/papa.png', (3.6, 5.9, 7.6, 8.4), 'copy'); p.write('Walter, 71. Grey coat,\nblue scarf. He gets confused.\nPlease be kind to him.', 7.4, 15.0, 1.02, PEN, 'ReenieBeanie', -1, centre=True, bold=.03); p.old(1.0); p.stain(12.0, 4.0, 2.6); p.crumple(.4)
    p = add(Print('f_oona', 14.8, 20.6, (.88, .87, .84), 42)); p.write('MY SISTER', 7.4, .8, 1.6, (.10, .10, .11), 'BarlowCondensed-Bold', centre=True); p.photo(f'{D}/oona.png', (2.4, 3.4, 10.0, 9.8), 'printer'); p.write('red hair, laughs too loud.\nCot 14, ask for Finn', 7.4, 13.9, .98, PEN, 'NothingYouCouldDo', -1.5, centre=True, bold=.02)
    for i in range(7):
        x = 1.06 + 2.11 * i; p.ink(np.exp(-((p.x - x - 1.055) / .025) ** 2) * (p.y > 17.2), (.35, .34, .32), .7)
        if i not in (1, 4, 5): p.write('cot 14', x, 18.4, .50, PEN, 'NothingYouCouldDo', 0, bold=.02, centre=True); p.parts.append([2.11 * i / 14.8, 17.3 / 20.6, 2.11 * (i + 1) / 14.8, 1])
    p.old(.6); p.parts.append([0, 0, 1, 17.3 / 20.6])
    p = add(Print('f_samuel', 14.8, 20.6, K, 43)); p.write('IF YOU SEE HIM', 7.4, .9, 1.45, MARK, 'PatrickHand-Regular', 1, centre=True, bold=.04); p.photo(f'{D}/samuel.png', (3.0, 3.5, 8.8, 10.0), 'copy'); p.write('tell him we went\nDOWN with the others.\n                 Day 9', 1.6, 14.4, 1.10, MARK, 'PatrickHand-Regular', -1, bold=.02); p.crease((0, 6.9), (14.8, 7.1), .8); p.crease((7.3, 0), (7.5, 20.6), .7); p.old(.9)
    return L
def notes():
    L = []; add = lambda p: (L.append(p), p)[1]; crayon = lambda p, P, col, w=.16: p.ink(_crayon(p, P, w), col, .92)
    def _crayon(p, P, w):
        im = Image.new('L', (p.W, p.H)); d = ImageDraw.Draw(im)
        for l in P: d.line([(x * SC, y * SC) for x, y in l], fill=255, width=int(w * SC), joint='curve')
        m = np.asarray(im, np.float32) / 255; m = map_coordinates(m, [p.y * SC + 9 * (p.z(1.8) - .5), p.x * SC + 9 * (p.z(1.8) - .5)], order=1); return blur(m, .8) * sm(.16, .46, p.z(.5))
    circle = lambda x, y, r: [(x + r * math.cos(a), y + r * math.sin(a)) for a in np.linspace(0, 6.5, 26)]
    p = add(Print('n_ruth', 9.6, 12.4, (.86, .84, .75), 60)); [p.ink(np.exp(-((p.y - 1.6 - .92 * i) / .014) ** 2), (.45, .55, .70), .55) for i in range(12)]; p.ink(np.exp(-((p.x - 1.3) / .016) ** 2), (.75, .30, .28), .55); p.write('Ruth,\nwe sleep by the tall\nwindows. Come as\nsoon as you read\nthis. I kept you a\nblanket.\n                T.', 1.6, 1.0, .92, PEN, 'NothingYouCouldDo', 0, bold=.01); p.old(.8); p.crease((0, 6.2), (9.6, 6.1))
    p = add(Print('n_cot', 7.6, 7.6, (.84, .74, .30), 61)); p.write('Cot 9 is\nfree again', 3.8, 1.9, 1.35, MARK, 'PatrickHand-Regular', -3, centre=True, bold=.03); p.old(.5); p.d += .9 * sm(4, 7.6, p.y)
    p = add(Print('n_mum', 10.4, 7.6, (.83, .81, .76), 62)); p.write('Mum, I waited four days.\nI am with the others now.\nDon\'t be angry.\n                        N.', .8, .9, 1.02, PEN, 'ReenieBeanie', -1, bold=.03); p.old(.9); p.stain(8.6, 6.0, 1.7); p.crumple(.6)
    p = add(Print('n_list', 8.4, 15.4, (.84, .85, .80), 63)); [p.ink(np.maximum(np.exp(-(((p.x + .25) % .5 - .25) / .010) ** 2), np.exp(-(((p.y + .25) % .5 - .25) / .010) ** 2)), (.42, .58, .56), .38)]; names = ['Anton', 'Berit', 'Mr. Sand', 'Ines', 'Lotte + baby', 'Pavel', 'Ruth', 'the twins', 'Osk', 'Frieda', 'Yusuf', 'Hanne', 'me']
    p.write('\n'.join(names), 1.4, .7, .98, PEN, 'PatrickHand-Regular', 0, lead=1.12); [p.ink(np.exp(-((p.y - y - h * .56 - (p.x - 3) * p.r.normal(0, .02)) / .05) ** 4) * sm(1.0, 1.1, p.x + .1 * p.z(1.2)) * sm(1.75 + w, 1.6 + w, p.x), MARK, .95) for n, (y, h, w) in zip(names, list(p.rows)) if n not in ('the twins', 'me')]; p.old(.9); p.crease((0, 7.8), (8.4, 7.7))
    p = add(Print('n_home', 14.6, 10.4, (.88, .87, .82), 64)); crayon(p, [[(1, 9.0), (13.6, 9.1)]], (.18, .42, .14), .3); crayon(p, [[(5.2, 9), (5.2, 4.6), (10.6, 4.5), (10.7, 9)], [(4.7, 4.7), (7.9, 2.4), (11.2, 4.6)], [(7.3, 9), (7.3, 6.8), (8.5, 6.8), (8.5, 9)]], (.36, .34, .33)); crayon(p, [circle(12.8, 1.9, .8)] + [[(12.8 + 1.1 * math.cos(a), 1.9 + 1.1 * math.sin(a)), (12.8 + 1.6 * math.cos(a), 1.9 + 1.6 * math.sin(a))] for a in np.linspace(0, 5.6, 8)], (.88, .62, .06), .2)
    for x, h, c in ((1.7, 3.6, (.62, .10, .09)), (3.0, 3.0, (.12, .22, .58)), (4.1, 1.9, (.66, .16, .44))): y = 9 - h; crayon(p, [circle(x, y, .42), [(x, y + .45), (x, y + h * .62)], [(x - .6, y + 1.0), (x + .6, y + 1.0)], [(x, y + h * .62), (x - .4, 9)], [(x, y + h * .62), (x + .4, 9)]], c)
    p.write('papa mama me', .9, 9.45, .60, (.20, .20, .22), 'GloriaHallelujah', 0, wild=3); crayon(p, [[(1.0 + 1.4 * ((i * 37) % 10) / 10, 4.7 + 4.2 * i / 40), (1.0 + 1.5 * ((i * 53 + 5) % 10) / 10, 4.8 + 4.2 * i / 40)] for i in range(41)], (.05, .045, .05), .2); p.old(.7); p.crease((7.2, 0), (7.4, 10.4), .7)
    p = add(Print('n_dad', 10.4, 14.4, (.88, .86, .80), 65)); p.write('HAV YOU\nSEEN MY\nDAD', 5.2, .6, 1.25, (.62, .085, .075), 'GloriaHallelujah', 0, wild=1.6, centre=True, bold=.05, lead=1.1); x, y = 5.2, 8.9; crayon(p, [circle(x, y, .9), [(x - 1.25, y - .5), (x + 1.25, y - .5)], [(x - .9, y - .55), (x - .7, y - 1.4), (x + .7, y - 1.4), (x + .9, y - .55)], [(x - .35, y + .35), (x, y + .5), (x + .35, y + .35)]], (.12, .11, .12)); crayon(p, [[(x - .9 + .3 * i, y + 1), (x - 1.1 + .36 * i, y + 3.6)] for i in range(7)] + [[(x - 1, y + 1.4), (x - 2.3, y + 2.5)], [(x + 1, y + 1.4), (x + 2.3, y + 2.4)]], (.88, .62, .06), .24); crayon(p, [[(x - .5, y + 3.7), (x - .6, y + 5)], [(x + .5, y + 3.7), (x + .6, y + 5)]], (.12, .11, .12)); p.old(.7); p.crease((0, 7.1), (10.4, 7.3), .7)
    p = add(Print('n_gala', 10.6, 7.4, (.88, .84, .72), 66)); e = p.edge(); p.ink(np.exp(-((e - .35) / .03) ** 2) + np.exp(-((e - .48) / .015) ** 2), (.56, .40, .15), .9); p.write('WINTER GALA', 4.9, 1.2, .86, (.40, .28, .10), 'Oswald', centre=True); p.write('admit two', 4.9, 2.5, .60, (.40, .28, .10), 'LaBelleAurore', centre=True, bold=.02); p.write('She has the other half.', 4.9, 4.4, .90, PEN, 'Cedarville-Cursive', -3, centre=True, bold=.01); t = sm(8.45, 8.8, p.x + .35 * (p.z(.8) - .5)); p.ink(t, (.80, .77, .68)); p.parts.append([0, 0, .83, 1]); p.old(.7)
    p = add(Print('n_hum', 11.4, 8.4, (.80, .74, .60), 67)); p.write('To whoever finds her:\nher name is Ilse.\nShe is less afraid\nwhen somebody hums.', .9, .8, 1.10, MARK, 'ReenieBeanie', -1, bold=.03); p.old(1.0); p.crease((3.8, 0), (3.7, 8.4), .7); p.stain(10.0, 1.4, 1.5)
    p = add(Print('n_back', 9.6, 13.0, (.80, .765, .68), 68)); [p.write('photo paper', 1.2 + 3.4 * (i % 2), 1.4 + 3.1 * i, .42, (.66, .65, .62), 'BarlowCondensed-Medium', 24, k=.5) for i in range(4)]; p.write('for H.\nuntil spring', 4.8, 5.6, .95, PEN, 'LaBelleAurore', -4, centre=True, bold=.02); p.old(1.3); p.crease((0, 8.8), (9.6, 9.2), .7)
    for i, c in enumerate(((.78, .70, .50), (.70, .72, .70), (.10, .10, .11))): p = add(Print(f't_{i}', 5.2, 1.9, c, 80 + i, .24)); p.a = p.a * (.93 + .05 * np.sin(p.x * 38 + 3 * p.z(1.2)) + .10 * (p.z(.9) - .5))[..., None]; p.ink(sm(.05, .0, np.minimum(p.x, p.w - p.x) + .10 * (p.z(.6) - .5)), tuple(v * .75 for v in c), .7)
    return L
# ================================================================ one atlas
PINS = dict(red=(.42, .035, .030), blue=(.045, .10, .30), yellow=(.60, .42, .05), white=(.72, .71, .67), green=(.05, .22, .09), steel=(.34, .34, .35)); A, PAD = 2048, 5
ORDERS = (lambda w, h: -max(w, h) * 1000 - min(w, h), lambda w, h: -w * h, lambda w, h: -h * 1000 - w, lambda w, h: -w * 1000 - h, lambda w, h: -(w + h))
def pack(sizes, side): return next((o for o in (_pack(sizes, side, k) for k in ORDERS) if o), None)
def _pack(sizes, side, key):
    """Best fit into the free rectangles; None if it does not fit."""
    free = [(0, 0, side, side)]; out = {}
    for i in sorted(range(len(sizes)), key=lambda i: key(*sizes[i])):
        w, h = sizes[i]; best = min(((min(fw - w, fh - h), max(fw - w, fh - h), fx, fy) for fx, fy, fw, fh in free if fw >= w and fh >= h), default=None)
        if best is None: return None
        _, _, x, y = best; out[i] = (x, y); new = []
        for fx, fy, fw, fh in free:
            if x >= fx + fw or x + w <= fx or y >= fy + fh or y + h <= fy: new.append((fx, fy, fw, fh)); continue
            if x > fx: new.append((fx, fy, x - fx, fh))
            if x + w < fx + fw: new.append((x + w, fy, fx + fw - x - w, fh))
            if y > fy: new.append((fx, fy, fw, y - fy))
            if y + h < fy + fh: new.append((fx, y + h, fw, fy + fh - y - h))
        free = [a for i, a in enumerate(new) if not any(j != i and b[0] <= a[0] and b[1] <= a[1] and b[0] + b[2] >= a[0] + a[2] and b[1] + b[3] >= a[1] + a[3] and (a != b or j < i) for j, b in enumerate(new))]
    return out
def kind(n): return 'flyer' if n[:2] == 'f_' else 'tape' if n[:2] == 't_' else 'back' if n == 'n_back' else 'note' if n[:2] == 'n_' else 'photo'
SHARE = dict(photo=1., flyer=.78, note=.80, back=.55, tape=.62)
def atlas(L):
    """The largest scale at which everything fits, then colour, relief and gloss of each piece at its place, its edge drawn on outwards so that no neighbour shows at a distance."""
    fit = lambda k: pack([(round(p.w * k * SHARE[kind(p.name)]) + 2 * PAD, round(p.h * k * SHARE[kind(p.name)]) + 2 * PAD) for p in L] + [(24, 24)] * len(PINS), A); lo, hi = 15., 40.
    for _ in range(12): mid = (lo + hi) / 2; lo, hi = (mid, hi) if fit(mid) else (lo, mid)
    at = fit(lo); bc = np.full((A, A, 3), .30, np.float32); nn = np.zeros((A, A, 3), np.float32) + np.array([.5, .5, 1.], np.float32); gl = np.full((A, A), .2, np.float32); ao = np.ones((A, A), np.float32); J = []
    for i, p in enumerate(L):
        k = lo * SHARE[kind(p.name)]; w, h = round(p.w * k), round(p.h * k); x, y = at[i][0] + PAD, at[i][1] + PAD; to = lambda a, f=Image.LANCZOS: np.asarray(Image.fromarray(a.astype(np.float32)).resize((w, h), f)); c = np.dstack([to(p.a[..., j]) for j in range(3)]); d = to(blur(p.d, 1.2)); q = 10. / k   # millimetres a pixel
        gy, gx = np.gradient(d); n = np.dstack([-gx / q, gy / q, np.ones_like(d)]); n /= np.linalg.norm(n, axis=2, keepdims=True); e = lambda a: np.pad(a, ((PAD, PAD), (PAD, PAD)) + ((0, 0),) * (a.ndim - 2), 'edge'); s = (slice(y - PAD, y + h + PAD), slice(x - PAD, x + w + PAD)); bc[s] = e(c); nn[s] = e(n * .5 + .5); gl[s] = e(to(p.g)); ao[s] = e(np.clip(1 + to(p.d - blur(p.d, 7)) * 1.6, .45, 1))
        J.append(dict(n=p.name, face=p.face, parts=[round(v, 4) for q in p.parts for v in q], k=kind(p.name), u=[round(v, 6) for v in (x / A, 1 - (y + h) / A, (x + w) / A, 1 - y / A)], w=round(p.w / 100, 4), h=round(p.h / 100, 4)))
    for j, (n, c) in enumerate(PINS.items()): x, y = at[len(L) + j]; bc[y:y + 24, x:x + 24] = c; gl[y:y + 24, x:x + 24] = .74; J.append(dict(n='pin_' + n, k='pin', u=[round(v, 6) for v in ((x + 8) / A, 1 - (y + 16) / A, (x + 16) / A, 1 - (y + 8) / A)], w=.009, h=.009))
    return bc, nn, gl, ao, J, lo
# ================================================================ the wall
def wall(J, seed=5):
    """Who hangs where: metres to the right and up from the middle (1.75 m above the floor), seen from the room. First the thick of it, small prints one over the other; then flyers and notes; on top, at the height of the eyes and hardly covered, one good print of everybody."""
    r = np.random.default_rng(seed); by = {j['n']: i for i, j in enumerate(J)}; photos = [i for i, j in enumerate(J) if j['k'] == 'photo']; rest = [i for i, j in enumerate(J) if j['k'] in ('note', 'flyer', 'back')]; out = []; RX, RY = 1.26, .93
    def box(i, s, roll): c, q = abs(math.cos(roll)), abs(math.sin(roll)); w, h = J[i]['w'] * s, J[i]['h'] * s; return (w * c + h * q) / 2, (w * q + h * c) / 2
    def hang(i, x, y, s, roll, curl, pin=-1, tape=0, q=None): c, e = abs(math.cos(math.radians(roll))), abs(math.sin(math.radians(roll))); a, b = J[i]['w'] * s * (abs(q[2] - q[0]) if q else 1), J[i]['h'] * s * (q[3] - q[1] if q else 1); w, h = (a * c + b * e) / 2, (a * e + b * c) / 2; d = max([o['l'] for o in out if abs(o['x'] - x) < (o['_w'] + w) * .94 and abs(o['y'] - y) < (o['_h'] + h) * .94], default=-1) + 1; out.append(dict(i=i, x=round(x, 4), y=round(y, 4), r=round(roll, 2), s=round(s, 3), l=d, c=round(curl, 4), p=pin, t=tape, q=[round(v, 4) for v in q] if q else [], _w=w, _h=h))
    inside = lambda x, y, w, h, m=1.: (x / RX) ** 2 + (y / RY) ** 2 < m and -.80 < y - h and y + h < .98
    def other(i):
        """Another picture of him: only the face, cut out of a larger one, often the other way round. Left, top, right, bottom in shares of the print."""
        f = J[i].get('face')
        if not f: return None
        z = r.uniform(.92, 1.45); w, h = f[2] * z, f[3] * z; cx, cy = f[0] + r.normal(0, .05) * w, f[1] + r.normal(.03, .05) * h; w = min(w, 2 * min(cx - f[4], f[6] - cx)); h = min(h, 2 * min(cy - f[5], f[7] - cy)); q = [cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2]; return ([q[2], q[1], q[0], q[3]] if r.random() < .55 else q) if w > .1 and h > .1 and .95 < h * J[i]['h'] / (w * J[i]['w']) < 1.7 else None
    for n in range(3600):
        if len(out) > 390: break
        g = r.uniform(-1, 1, 2)
        if g[0] ** 2 + g[1] ** 2 > 1.10 - .25 * r.random(): continue
        i = int(r.choice(photos if r.random() < .80 else rest)); q = other(i) if J[i]['k'] == 'photo' and r.random() < .62 else None; s = r.uniform(.58, .86) * (.72 if J[i]['k'] == 'flyer' else 1); x, y = g[0] * RX, g[1] * RY
        if q: k = r.uniform(.055, .105) / (J[i]['w'] * abs(q[2] - q[0])); s = min(k, 2.2 if J[i]['n'] == 'butler' else 1.5)
        w, h = box(i, s, 0) if not q else (J[i]['w'] * abs(q[2] - q[0]) * s / 2, J[i]['h'] * (q[3] - q[1]) * s / 2)
        if y - h < -.84 or y + h > 1.0 or any(o['i'] == i and math.hypot(o['x'] - x, o['y'] - y) < (.40 if q is None else .27) for o in out): continue
        hang(i, x, y, s, r.normal(0, 7.5), r.uniform(.001, .004), int(r.integers(6)) if r.random() < .3 else -1, 0, q)
    big = dict(butler=1.42, clara=1.42, mason=1.25, jun=1.18, gregor=1.12, henrik=1.12, tom=1.16); order = ['butler', 'clara', 'mason', 'ella', 'oona', 'samuel', 'papa', 'dad', 'nico', 'gardener', 'jonas', 'mei', 'pilot', 'ilse', 'amara', 'abel', 'elias', 'tom', 'henrik', 'gregor', 'jun', 'doctor', 'nora', 'ruth']; first = dict(butler=(-.30, -.02), clara=(.33, .03), mason=(.02, .17)); top = []
    more = [('f_papa', .95), ('f_mei', .95), ('f_oona', .92), ('f_samuel', .92), ('n_cot', 1.15), ('n_list', 1.1), ('n_home', 1.1), ('n_dad', 1.1), ('n_ruth', 1.05), ('n_mum', 1.1), ('n_hum', 1.05), ('n_gala', 1.05)]
    for n, s in [(n, big.get(n, 1.22)) for n in order] + more:
        i = by[n]; roll = float(np.clip(r.normal(0, 4.2), -9, 9)); w, h = box(i, s, math.radians(roll)); best = None
        for _ in range(900):
            x, y = first.get(n) or (r.uniform(-RX, RX), r.uniform(-.80, .80)); x, y = (x, y) if n in first else (x, y * (.80 if n in order else 1))
            if not inside(x, y, w, h, 1.0 if n in order else 1.1): continue
            over = sum(max(0, min(x + w, a + c) - max(x - w, a - c)) * max(0, min(y + h, b + d) - max(y - h, b - d)) / (4 * min(w * h, c * d)) for a, b, c, d in top); near = min([math.hypot((x - a) / (w + c), (y - b) / (h + d)) for a, b, c, d in top], default=1); q = over * 6 + abs(near - 1.02) * (.10 if n in order else .03) + .16 * (y - .02) ** 2 + .02 * abs(x)
            if best is None or q < best[0]: best = (q, x, y)
            if n in first: break
        q, x, y = best; top.append((x, y, w, h)); hang(i, x, y, s, roll, r.uniform(.006, .016), int(r.integers(6)) if J[i]['k'] == 'photo' and n not in ('mei', 'nora') or n in ('f_papa', 'n_list', 'n_home') else -1, 0 if J[i]['k'] == 'photo' and n not in ('mei', 'nora', 'doctor') else int(r.integers(1, 4)))
    for o in out:      # what lies under another cannot curl, its corner would come through
        if any(t['l'] > o['l'] and abs(t['x'] - o['x']) < (t['_w'] + o['_w']) * .94 and abs(t['y'] - o['y']) < (t['_h'] + o['_h']) * .94 for t in out): o['c'] = .0006
        # a pin is thicker than ten sheets: only where nothing hangs over it
        t = math.radians(o['r']); h = J[o['i']]['h'] * o['s'] * (o['q'][3] - o['q'][1] if o['q'] else 1) * .455; px, py = o['x'] + h * math.sin(t), o['y'] + h * math.cos(t)
        for q in out:
            a = math.radians(q['r']); w, k = (J[q['i']][d] * q['s'] * ((abs(q['q'][2] - q['q'][0]) if d == 'w' else q['q'][3] - q['q'][1]) if q['q'] else 1) / 2 + .007 for d in 'wh'); u, v = px - q['x'], py - q['y']
            if q['l'] > o['l'] and abs(u * math.cos(a) - v * math.sin(a)) < w and abs(u * math.sin(a) + v * math.cos(a)) < k: o['p'] = -1
    print(f"{len(out)} pieces, {max(o['l'] for o in out) + 1} deep"); return [{k: v for k, v in o.items() if k[0] != '_'} for o in out]
def look(bc, J, W, path, px=700):
    """The wall as a flat picture, to judge what hangs where before Unity is asked."""
    w, h = 2.9, 2.1; H_, W_ = int(h * px), int(w * px); im = Image.new('RGB', (W_, H_), (26, 34, 24)); full = rgb(bc)
    for o in sorted(W, key=lambda o: o['l']):
        j = J[o['i']]; u = j['u']; f = o['q'] or [0, 0, 1, 1]; m = f[0] > f[2]; f = [min(f[0], f[2]), f[1], max(f[0], f[2]), f[3]]; U, V = u[0], 1 - u[3]; du, dv = u[2] - u[0], u[3] - u[1]; c = full.crop((int((U + f[0] * du) * A), int((V + f[1] * dv) * A), int((U + f[2] * du) * A), int((V + f[3] * dv) * A))); c = (c.transpose(Image.FLIP_LEFT_RIGHT) if m else c).resize((max(1, int(j['w'] * (f[2] - f[0]) * o['s'] * px)), max(1, int(j['h'] * (f[3] - f[1]) * o['s'] * px))), Image.LANCZOS).convert('RGBA'); 
        if j['parts'] and not o['q']: z = Image.new('L', c.size, 0); [z.paste(255, tuple(int(v * d) for v, d in zip(j['parts'][n:n + 4], c.size * 2))) for n in range(0, len(j['parts']), 4)]; c.putalpha(z)
        q = c.rotate(-o['r'], expand=True, resample=Image.BICUBIC); x, y = int((o['x'] + w / 2) * px - q.width / 2), int((h / 2 - o['y']) * px - q.height / 2); sh = Image.new('RGBA', q.size, (0, 0, 0, 0)); sh.putalpha(q.getchannel('A').point(lambda v: int(v * .55))); im.paste(sh, (x + 4, y + 6), sh.filter(ImageFilter.GaussianBlur(3))); im.paste(q, (x, y), q)
        if o['p'] >= 0: X, Y = int((o['x'] + w / 2) * px), int((h / 2 - o['y'] - j['h'] * (f[3] - f[1]) * o['s'] * .44) * px); ImageDraw.Draw(im).ellipse([X - 4, Y - 4, X + 4, Y + 4], fill=tuple(int(255 * v) for v in list(PINS.values())[o['p']]))
    im.save(path, quality=90)
if __name__ == '__main__':
    D = sys.argv[1]; L = people(D); print(len(L), 'people'); L += flyers(D) + notes(); bc, nn, gl, ao, J, k = atlas(L); print(f'{k:.1f} pixels a centimetre'); W = wall(J); [j.pop('face', 0) for j in J]
    Image.fromarray(u8(bc)).save(f'{TEX}/T_Missing_BC.png', optimize=True); half = lambda a: np.asarray(Image.fromarray(u8(a)).resize((A // 2, A // 2), Image.LANCZOS)); Image.fromarray(half(nn)).save(f'{TEX}/T_Missing_N.png', optimize=True); z = np.zeros((A // 2, A // 2), np.uint8); Image.fromarray(np.dstack([z, half(ao), z + 128, half(gl)]), 'RGBA').save(f'{TEX}/T_Missing_MAS.png', optimize=True)
    json.dump(dict(items=J, wall=W), open(os.path.dirname(os.path.abspath(__file__)) + '/missing.json', 'w'), separators=(',', ':'))
    if '--look' in sys.argv: look(bc, J, W, sys.argv[sys.argv.index('--look') + 1])
