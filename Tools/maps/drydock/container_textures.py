"""Paints the container atlases (rectangles as in containers.py). Lines and names are invented.
   $VENV/python Tools/maps/drydock/container_textures.py outdir [letters]"""
import os, sys, zlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from weather import *
OUT = sys.argv[1]; S = 2048; P = 300; W, H = 2.438, 2.591
LINES = {  # paint, ink, name, code, wear seed set
    'Blue': ((30, 62, 102), (214, 216, 212), 'NORDVANE', 'NDVU', 'A'), 'Green': ((34, 80, 60), (212, 208, 190), 'TASKERRY', 'TSKU', 'A'), 'White': ((190, 188, 180), (34, 62, 96), 'OSTRAVIK', 'OSVU', 'A'),
    'Orange': ((172, 72, 26), (226, 220, 206), 'HALDREN SEA', 'HDRU', 'B'), 'Grey': ((112, 118, 122), (150, 44, 32), 'KESTRIN', 'KSNU', 'B'), 'Rust': ((116, 46, 34), (206, 198, 184), 'CALDMOOR', 'CDMU', 'B') }
WEAR = {'A': 0.26, 'B': 0.50}

def groove(w, L, l, post=0.12, pitch=0.278):
    n = round(l / pitch); p = l / n; x = (np.arange(w) + 0.5) / w * L - post; t = np.abs((x % p) / p - 0.5) * 2; g = 1 - ss(0.24, 0.76, t); g[(x < 0) | (x > l)] = 0; return g[None].astype(np.float32)
def iso(name, seed):
    r = np.random.default_rng(seed); d = ''.join(str(x) for x in r.integers(0, 10, 6)); c = 10; v = {}
    for ch in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ':
        if c % 11 == 0: c += 1
        v[ch] = c; c += 1
    t = name + d; k = sum((v[a] if a.isalpha() else int(a)) * 2 ** i for i, a in enumerate(t)) % 11 % 10; return name, d, str(k)

def side(L, cfg, seed, feet):
    paint, ink, name, code, wear = cfg; w = int(round(L * P)); h = 777; g = np.repeat(groove(w, L, L - 0.24), h, 0); p = Panel(h, w, P, paint, seed, WEAR[wear], g, grime=0.62).scratches(26 * feet // 20, 0.45, 1.0)
    big = text(name, 250 if feet == 20 else 330, 'Archivo.ttf' if wear == 'A' else 'SairaCondensed-Bold.ttf', 10); mx = w * (0.62 if feet == 20 else 0.5)
    if big.width > mx: big = big.resize((int(mx), int(big.height * mx / big.width)), Image.LANCZOS)
    x = (w - big.width) / 2; y = h * 0.44 - big.height / 2; p.stencil(big, x, y, ink)
    bar = Image.new('L', (big.width, 16), 255); p.stencil(bar, x, y + big.height + 34, ink); sub = text('CONTAINER LINES' if feet == 20 else 'OCEAN FREIGHT  -  CONTAINER LINES', 58, 'BarlowCondensed-SemiBold.ttf', 14); p.stencil(sub, x, y + big.height + 66, ink)
    a, d, k = iso(code, seed); t = text(f'{a} {d} {k}', 66, 'BarlowCondensed-SemiBold.ttf', 5); p.stencil(t, w - t.width - 0.22 * P, 0.16 * P, ink, 0.2); t = text('22G1' if feet == 20 else '42G1', 60, 'BarlowCondensed-SemiBold.ttf', 5); p.stencil(t, w - t.width - 0.22 * P, 0.16 * P + 84, ink, 0.2); return p.done()

def doors(cfg, seed):
    """The lettering is not painted here: it goes into a picture of its own (letters), which the wall shader draws sharp from any distance."""
    paint, ink, name, code, wear = cfg; p = Panel(777, 732, P, paint, seed + 7, WEAR[wear] + 0.05, None, grime=0.6).scratches(16, 0.3, 1.0, 0.25)
    plate = Image.new('L', (62, 92), 255); p.stencil(plate, 250, 520, (156, 158, 156), .1); q = Image.new('L', (62, 92)); dr = ImageDraw.Draw(q); [dr.line((6, 10 + i * 9, 56 - (i * 13) % 20, 10 + i * 9), fill=200, width=2) for i in range(9)]; p.stencil(q, 250, 520, (40, 42, 44), .1)
    warn = Image.new('L', (80, 72)); ImageDraw.Draw(warn).polygon([(40, 2), (78, 70), (2, 70)], fill=255); p.stencil(warn, 566, 560, (198, 156, 30), .25); warn = Image.new('L', (80, 72)); d_ = ImageDraw.Draw(warn); d_.polygon([(40, 14), (67, 63), (13, 63)], outline=255, width=3); d_.line((40, 30, 40, 48), fill=255, width=6); d_.ellipse((37, 53, 43, 59), fill=255); p.stencil(warn, 566, 560, (30, 28, 24), .25)
    letters(cfg, seed, p); b, m, he = p.done(); return b, m, he

def letters(cfg, seed, p, size=1024, fine=4, reach=5):
    """T_Container20_<colour>_INK.png, only the doors. Red: distance to the edge of the paint, 0.5 on the edge, for near. Green: how much of the pixel is painted, for far. Where the panel has lost its paint the letters end too, with a sharp edge."""
    paint, ink, name, code, wear = cfg; a, d, no = iso(code, seed); f = 'BarlowCondensed-SemiBold.ttf'; k = size * fine / 732; im = Image.new('L', (size * fine, int(777 * k)))
    def put(t, px, x, y, font=f, gap=0, widest=None, right=False):
        g = text(t, px * k, font, gap * k); x -= g.width / k * right
        if widest: g = g.resize((min(g.width, int(widest * k)), int(g.height * min(g.width, widest * k) / g.width)), Image.LANCZOS)
        im.paste(255, (int(x * k), int(y * k)), g)
    put(a, 50, 494, 112, gap=3, right=True); put(d, 50, 503, 112, gap=3); put(no, 46, 658, 115); ImageDraw.Draw(im).rectangle((int(648 * k), int(106 * k), int(692 * k), int(164 * k)), outline=255, width=int(3 * k)); put('22G1', 46, 508, 176, gap=3); put(name.split()[0], 84, 60, 120, 'Archivo.ttf', widest=250)
    for i, (l, r_) in enumerate((('MAX. GR.', '30 480 KG'), ('', '67 200 LB'), ('TARE', '2 230 KG'), ('', '4 920 LB'), ('NET', '28 250 KG'), ('', '62 280 LB'), ('CU. CAP.', '33.2 CU.M'))):
        if l: put(l, 25, 420, 262 + i * 32, gap=1)
        put(r_, 25, 548, 262 + i * 32, gap=1)
    h, w = im.height, im.width; up = lambda x: np.asarray(Image.fromarray(x.astype(np.float32)).resize((w, h), Image.BICUBIC)); rough = fbm(h, w, .012 * P * k, np.random.default_rng(seed + 90), 3); lost = up(p.halo) * .9 + up(ss(.5, .8, p.fine * .6 + p.big * .4)) * .55 + rough * .38
    on = (np.asarray(im) > 127) & (lost < np.percentile(lost[::8, ::8], 100 - {'A': 9, 'B': 15}[wear])); sd = (nd.distance_transform_edt(on) - nd.distance_transform_edt(~on)) / fine; sd = np.clip(.5 + sd / (2 * reach), 0, 1); small = lambda x: np.asarray(Image.fromarray(x.astype(np.float32)).resize((size, size), Image.BOX))
    Image.fromarray((np.stack([small(sd), small(on), np.zeros((size, size))], -1) * 255 + .5).astype(np.uint8)).save(f'{OUT}/T_Container20_{next(n for n, c in LINES.items() if c is cfg)}_INK.png')

def atlas(parts, ppm=P):
    bc = np.zeros((S, S, 3), np.float32) + 0.2; mas = np.zeros((S, S, 4), np.float32); mas[..., 1] = 1; n = np.zeros((S, S, 3), np.float32) + np.array([.5, .5, 1], np.float32)
    for (x, y), (b, m, h), pp in parts: hh, ww = h.shape; bc[y:y + hh, x:x + ww] = b; mas[y:y + hh, x:x + ww] = m; n[y:y + hh, x:x + ww] = normal(h, pp)
    return bc, mas, n
def write(name, a, maps):
    bc, mas, n = a; Image.fromarray((bc * 255 + .5).astype(np.uint8)).save(f'{OUT}/T_{name}_BC.jpg', quality=92, subsampling=0)
    if maps: Image.fromarray((mas * 255 + .5).astype(np.uint8), 'RGBA').save(f'{OUT}/T_{maps}_MAS.png'); Image.fromarray((n * 255 + .5).astype(np.uint8)).save(f'{OUT}/T_{maps}_N.png')

os.makedirs(OUT, exist_ok=True); done = set()
if 'letters' in sys.argv: [doors(c, {'A': 11, 'B': 29}[c[4]]) for c in LINES.values()]; sys.exit()  # only the pictures with the letters
for colour, cfg in LINES.items():
    paint, ink, name, code, wear = cfg; seed = {'A': 11, 'B': 29}[wear]; w = WEAR[wear]; dk = tuple(int(c * 0.9) for c in paint); first = wear not in done; done.add(wear)
    fg = np.repeat(groove(732, W, W - 0.2, 0.1, 0.27), 777, 0); front = Panel(777, 732, P, paint, seed + 3, w, fg, grime=0.6).scratches(10, 0.4, 1).done(); roof = Panel(366, 909, 150, tuple(int(c * 0.92 + 14) for c in paint), seed + 4, w + 0.16, None, streak=0, grime=0.75).done(); roof4 = Panel(366, 1828, 150, tuple(int(c * 0.92 + 14) for c in paint), seed + 5, w + 0.12, None, streak=0, grime=0.75).done()
    ig = np.repeat(groove(1135, 6.058, 6.058 - 0.24), 450, 0); inner = Panel(450, 1135, 187, (146, 146, 138), seed + 6, 0.2, 1 - ig, grime=0.8).scratches(50, 0.2, 1, 0.8).done(); frame = Panel(1000, 226, P, dk, seed + 8, w + 0.18, None, grime=0.45).scratches(14).done(); galv = Panel(250, 226, P, (128, 131, 133), seed + 9, 0.34, None, edge=False, grime=0.5).done(); dark = Panel(150, 226, P, (26, 26, 27), seed + 10, 0.1, None, edge=False, grime=0.4).done()
    write(f'Container20_{colour}', atlas([((0, 0), side(6.058, cfg, seed, 20), P), ((0, 780), doors(cfg, seed), P), ((736, 780), front, P), ((0, 1560), roof, 150), ((913, 1560), inner, 187), ((1822, 0), frame, P), ((1822, 1004), galv, P), ((1822, 1258), dark, P)]), f'Container20_{wear}' if first else None)
    b, m, h = side(12.192, cfg, seed + 100, 40); hf = h.shape[1] // 2; cut = lambda x0: tuple(q[:, x0:x0 + 1828] for q in (b, m, h)); write(f'Container40_{colour}', atlas([((0, 0), cut(0), P), ((0, 780), cut(b.shape[1] - 1828), P), ((0, 1560), roof4, 150)]), f'Container40_{wear}' if first else None); print('ok', colour, flush=True)
