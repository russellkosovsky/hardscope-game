"""Decals and signs for DRYDOCK: wear on the ground, stains on walls, painted markings, invented signage. RGBA PNG.
   $VENV/python Tools/maps/drydock/decals.py outdir"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from weather import *
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True); F = 'BarlowCondensed-Bold.ttf'
def put(n, c, a): Image.fromarray((np.clip(np.concatenate([np.broadcast_to(c, (*a.shape, 3)), a[..., None]], -1), 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(f'{OUT}/D_{n}.png')
def edge(h, w, m=.12): y, x = np.mgrid[0:h, 0:w]; return ss(0, m, np.minimum(np.minimum(x, w - 1 - x) / w, np.minimum(y, h - 1 - y) / h))
def mix(a, b, k): return rgb(a) * (1 - k[..., None]) + rgb(b) * k[..., None]
for i in (1, 2):  # oil and old water marks
    r = np.random.default_rng(40 + i); n = fbm(512, 512, 260, r, 5); y, x = np.mgrid[0:512, 0:512]; d = np.hypot(x - 256, (y - 256) * (1.15 if i == 1 else .8)) / 256; m = ss(.28, .62, n * .75 + (1 - d) * .62 - .12) * edge(512, 512); ring = np.exp(-((m - .5) / .22) ** 2); put(f'Oil{i}', mix((14, 12, 11), (40, 34, 27), ring), np.clip(m * .72 + ring * .12, 0, 1))
r = np.random.default_rng(3); h, w = 512, 1024; y, x = np.mgrid[0:h, 0:w]; a = np.zeros((h, w), np.float32)  # tyre marks, two tracks
for c, amp in ((150, 14), (330, 18)): cy = c + amp * np.sin(x / 210 + c); t = np.exp(-(np.abs(y - cy) / 30) ** 6); tread = .55 + .45 * (np.sin((x + (y - cy) * .8) / 5.5) > -.2); a = np.maximum(a, t * tread)
put('Tyres', rgb((17, 16, 15)), a * ss(.25, .7, fbm(h, w, 160, r, 5)) * edge(h, w, .16) * .72)
for i in (1, 2, 3):  # rust weeping from a fixing: seeds at the top, runs down
    r = np.random.default_rng(60 + i); h, w = 1024, 256; s = np.zeros((h, w), np.float32); y, x = np.mgrid[0:h, 0:w]
    for _ in range(3 + i * 2): cx = 128 + r.normal(0, 30 + 12 * i); cy = 36 + r.random() * 60; s = np.maximum(s, np.exp(-((x - cx) / (5 + 7 * r.random())) ** 2 - ((y - cy) / 14) ** 2))
    m = smear(s, .9955, r, .7) * (.55 + .45 * fbm(h, w, 50, r, 4)); m *= ss(0, 40, x) * ss(0, 40, w - x) * ss(0, 60, h - y); put(f'RustRun{i}', mix((74, 38, 20), (122, 64, 30), fbm(h, w, 30, r, 3)), np.clip(m * .95, 0, .9))
r = np.random.default_rng(77); h, w = 512, 1024; y, x = np.mgrid[0:h, 0:w]; n = fbm(h, w, 120, r, 5)  # splash and dirt at the foot of a wall (bottom edge), and soot runs from the top
put('WallFoot', mix((38, 32, 26), (58, 50, 40), n), np.clip(ss(.15, 1, y / h + (n - .5) * .55) * .88, 0, 1) * ss(0, 60, x) * ss(0, 60, w - x)); g = ss(.55, .85, fbm(8, w, 34, r, 3)); s = np.zeros((h, w), np.float32); s[:20] = g[4][None]; put('RunsDark', rgb((26, 24, 21)), np.clip(smear(s, .993, r, .6) * .75, 0, .8) * ss(0, 60, x) * ss(0, 60, w - x))
put('GroundEdge', mix((34, 29, 23), (62, 54, 42), n), np.clip(ss(.05, 1, y / h + (n - .5) * .8) * .85, 0, 1) * ss(0, 80, x) * ss(0, 80, w - x))
r = np.random.default_rng(91); h = w = 1024; a = np.zeros((h, w), np.float32); im = Image.new('L', (w, h)); d = ImageDraw.Draw(im)  # cracks
for k in range(5):
    px, py, an = 512 + r.normal(0, 60), 512 + r.normal(0, 60), k * 1.256 + r.normal(0, .3)
    for s in range(70):
        nx, ny = px + 7 * np.cos(an), py + 7 * np.sin(an); d.line((px, py, nx, ny), fill=255, width=4 if s < 26 else 3 if s < 48 else 2); px, py = nx, ny; an += r.normal(0, .27)
        if r.random() < .05: qx, qy, b = px, py, an + r.choice([-1, 1]) * .9; [(d.line((qx, qy, qx + 7 * np.cos(b), qy + 7 * np.sin(b)), fill=230, width=2), (qx := qx + 7 * np.cos(b)), (qy := qy + 7 * np.sin(b)), (b := b + r.normal(0, .3))) for _ in range(18)]
c = nd.gaussian_filter(np.asarray(im, np.float32) / 255, 1.0); put('Cracks', rgb((17, 15, 13)), np.clip(c * 1.1 + nd.gaussian_filter(c, 9) * .5, 0, .92) * edge(h, w, .06))

def painted(n, im, colour, wear=.5, seed=1, ppm=256):
    a = np.asarray(im, np.float32) / 255; h, w = a.shape; r = np.random.default_rng(seed); k = fbm(h, w, .35 * ppm, r, 5) * .55 + fbm(h, w, .035 * ppm, r, 3) * .45; hold = 1 - ss(.62 - .30 * wear, .74 - .26 * wear, k); put(n, rgb(colour) * (.78 + .3 * fbm(h, w, .2 * ppm, r, 4))[..., None], a * np.clip(hold, 0, 1) * .93)
L = lambda w, h: Image.new('L', (w, h)); Y, WH = (196, 146, 24), (196, 194, 186)
im = L(1024, 64); ImageDraw.Draw(im).rectangle((0, 14, 1023, 50), fill=255); painted('LineYellow', im, Y, .55, 2); painted('LineWhite', im, WH, .7, 3)
im = L(1024, 512); d = ImageDraw.Draw(im); [d.polygon([(x, 512), (x + 70, 512), (x + 582, 0), (x + 512, 0)], fill=255) for x in range(-600, 1100, 150)]; d.rectangle((0, 0, 1023, 511), outline=255, width=26); painted('Hatch', im, Y, .6, 4)
def words(n, t, px, colour, wear, seed, font=F, pad=20): g = text(t, px, font, px * .04); im = L(g.width + pad * 2, g.height + pad * 2); im.paste(g, (pad, pad)); painted(n, im, colour, wear * .62, seed); print(n, im.size)
words('Berth4', 'BERTH 4', 300, WH, .65, 5); words('Num04', '04', 420, Y, .6, 6); words('Num07', '07', 420, Y, .7, 7); words('Row2', 'ROW 2', 300, WH, .7, 8); words('Row3', 'ROW 3', 300, WH, .6, 9); words('KeepClear', 'KEEP CLEAR', 260, Y, .6, 10); words('Shed12', 'SHED 12', 420, (206, 200, 184), .35, 11, 'SairaCondensed-Bold.ttf'); words('ShipName', 'ALMA VERITY', 300, (214, 212, 204), .22, 12, 'Archivo.ttf'); words('ShipPort', 'VALLHAVN', 160, (214, 212, 204), .25, 13, 'Archivo.ttf'); words('CraneName', 'TRENHOLM  No.4', 240, (30, 28, 26), .3, 14, 'SairaCondensed-Bold.ttf'); words('CraneSwl', 'SWL 35 t', 300, (30, 28, 26), .3, 15); words('Bay1', '1', 420, WH, .4, 16); words('Bay2', '2', 420, WH, .4, 17); words('Bay3', '3', 420, WH, .4, 18)
im = L(256, 768); d = ImageDraw.Draw(im); d.rectangle((100, 260, 156, 767), fill=255); d.polygon([(128, 0), (250, 280), (6, 280)], fill=255); painted('Arrow', im, WH, .65, 19)
im = L(512, 1024); d = ImageDraw.Draw(im)
for i in range(11): y = 24 + i * 90; d.rectangle((0, y, 60 if i % 2 else 100, y + 12), fill=255); g = text(f'{70 - i * 2}', 70, F); im.paste(g, (130, y - 20))
painted('Draught', im, WH, .25, 20)

def board(n, w, h, bg, draw, seed=1):
    """Enamelled sign plate: own colours, dirt and chipped corners."""
    r = np.random.default_rng(seed); im = Image.new('RGB', (w, h), bg); draw(ImageDraw.Draw(im), im); c = np.asarray(im, np.float32) / 255; k = fbm(h, w, 90, r, 5); chip = ss(.62, .70, fbm(h, w, 26, r, 4) * .5 + (1 - edge(h, w, .10)) * .42); c = c * (.80 + .24 * k)[..., None]; c = c * (1 - chip[..., None]) + rgb((84, 46, 26)) * chip[..., None]; run = smear(chip * ss(.4, .7, k), .985, r, .6) * .5; c = c * (1 - run[..., None]) + rgb((92, 54, 32)) * run[..., None]; put(n, c, np.ones((h, w), np.float32))
def T(im, t, x, y, px, col, font=F, centre=True):
    g = text(t, px, font, px * .02); room = 2 * min(x, im.width - x) - 50 if centre else im.width - x - 22
    if g.width > room: g = g.resize((int(room), int(g.height * room / g.width)), Image.LANCZOS)
    im.paste(Image.new('RGB', g.size, col), (int(x - (g.width / 2 if centre else 0)), int(y)), g)
def warn(title, l1, l2):
    def f(d, im): d.rectangle((14, 14, 497, 353), outline=(24, 22, 20), width=8); d.polygon([(118, 60), (206, 210), (30, 210)], fill=(24, 22, 20)); d.polygon([(118, 88), (182, 198), (54, 198)], fill=(214, 164, 26)); d.rectangle((112, 118, 124, 164), fill=(24, 22, 20)); d.ellipse((111, 172, 125, 186), fill=(24, 22, 20)); T(im, title, 344, 62, 92, (24, 22, 20)); T(im, l1, 344, 158, 46, (24, 22, 20)); T(im, l2, 256, 250, 58, (24, 22, 20))
    return f
board('SignLoads', 512, 368, (214, 164, 26), warn('DANGER', 'CRANE WORKING', 'KEEP OUT FROM UNDER LOADS'), 1); board('SignForklift', 512, 368, (214, 164, 26), warn('CAUTION', 'FORK LIFTS', 'PEDESTRIANS KEEP LEFT'), 2)
def quay(d, im): T(im, 'DEEP WATER', 256, 34, 96, (236, 234, 226)); T(im, 'NO MOORING BETWEEN', 256, 150, 52, (236, 234, 226)); T(im, 'BOLLARDS 11 - 15', 256, 214, 52, (236, 234, 226)); d.rectangle((12, 12, 499, 291), outline=(236, 234, 226), width=6)
board('SignQuay', 512, 304, (32, 66, 104), quay, 3)
def ppe(d, im):
    T(im, 'SITE SAFETY', 256, 26, 84, (236, 234, 226))
    for i, t in enumerate(('HARD HATS MUST BE WORN', 'HI-VIS IN ALL YARDS', 'REPORT TO SHED OFFICE', 'SPEED LIMIT 10 KM/H')): d.ellipse((34, 150 + i * 92, 92, 208 + i * 92), fill=(236, 234, 226)); T(im, str(i + 1), 63, 156 + i * 92, 40, (28, 74, 58)); T(im, t, 118, 158 + i * 92, 44, (236, 234, 226), centre=False)
board('SignPpe', 512, 560, (28, 74, 58), ppe, 4)
def speed(d, im): d.ellipse((8, 8, 503, 503), fill=(176, 34, 26)); d.ellipse((62, 62, 449, 449), fill=(228, 226, 218)); T(im, '10', 256, 138, 280, (24, 22, 20))
board('SignSpeed', 512, 512, (150, 150, 146), speed, 5)
def gate(d, im): T(im, 'VALLHAVN CONTAINER TERMINAL', 512, 30, 84, (236, 234, 226), 'SairaCondensed-Bold.ttf'); T(im, 'BERTH 4   SHEDS 11 - 14   NO PUBLIC ACCESS', 512, 146, 54, (222, 176, 60)); d.rectangle((0, 226, 1023, 236), fill=(222, 176, 60))
board('SignGate', 1024, 256, (26, 44, 62), gate, 6)
def exits(d, im): T(im, 'OFFICE', 220, 26, 110, (236, 234, 226)); d.polygon([(400, 88), (456, 40), (456, 70), (496, 70), (496, 106), (456, 106), (456, 136)], fill=(236, 234, 226))
board('SignOffice', 512, 176, (32, 66, 104), exits, 7)
def notice(d, im):
    r = np.random.default_rng(8); T(im, 'SHIFT ROTA', 180, 18, 56, (30, 30, 30))
    for i in range(12): d.line((20, 92 + i * 32, 340, 92 + i * 32), fill=(120, 120, 120), width=2); [d.line((30 + k * 66, 108 + i * 32, 30 + k * 66 + int(20 + 34 * r.random()), 108 + i * 32), fill=(50, 54, 90), width=5) for k in range(5)]
board('Paper', 360, 500, (214, 208, 190), notice, 9)
# hazard stripes, tiling
r = np.random.default_rng(5); n = 512; y, x = np.mgrid[0:n, 0:n]; s = ((x + y) % 256 < 128).astype(np.float32); s = nd.gaussian_filter(s, .8, mode='wrap'); p = Panel(n, n, 512, (200, 148, 22), 21, .45, None, edge=False, streak=0, grime=.6, wrap=True); q = Panel(n, n, 512, (28, 27, 26), 21, .45, None, edge=False, streak=0, grime=.6, wrap=True); a, m, he = p.done(); b, _, _ = q.done(); Image.fromarray(((a * s[..., None] + b * (1 - s[..., None])) * 255).astype(np.uint8)).save(OUT + '/T_Hazard_BC.jpg', quality=92); Image.fromarray((m * 255).astype(np.uint8), 'RGBA').save(OUT + '/T_Hazard_MAS.png')
