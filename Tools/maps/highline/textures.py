"""Netting and signs for HIGHLINE (the city is drawn by Shaders/City.shader).  $VENV/python Tools/maps/highline/textures.py   -> Assets/Game/Maps/Highline/{Textures,Decals}"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'drydock'))
from weather import *
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')) + '/Assets/Game/Maps/Highline'; TX, DC = ROOT + '/Textures', ROOT + '/Decals'; F = 'BarlowCondensed-Bold.ttf'
for d in (TX, DC): os.makedirs(d, exist_ok=True)
jpg = lambda n, a: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{TX}/{n}.jpg', quality=90)

# ---- debris netting: 2 m, woven, eyelets along the top and bottom, sagging wrinkles
n = 1024; r = np.random.default_rng(11); y, x = np.mgrid[0:n, 0:n].astype(np.float32); wr = fbm(n, n, 260, r, 4, wrap=True); thread = .5 + .25 * np.sin(x * 2 * np.pi / 8) + .25 * np.sin(y * 2 * np.pi / 8); c = rgb((38, 92, 74)) * (.6 + .7 * wr)[..., None] * (.8 + .3 * thread)[..., None]; a = np.clip(.60 + .28 * wr + .10 * thread, 0, .97); hem = (y % 512 < 26); a[hem] = .98; c[hem] *= .7
for k in range(4):
    for h in (13, 525): d = np.hypot((x - (128 + k * 256)), y - h); a[d < 7] = 0; c[(d >= 7) & (d < 11)] = rgb((150, 150, 146))
Image.fromarray((np.concatenate([np.clip(c, 0, 1), a[..., None]], -1) * 255).astype(np.uint8), 'RGBA').save(TX + '/T_Net_BC.png'); print('ok net')
# ---- an old tarpaulin: 2 m, faded, paler where it was folded, a welded seam, eyelets along it, dirt that ran down
n = 1024; r = np.random.default_rng(12); y, x = np.mgrid[0:n, 0:n].astype(np.float32); f = fbm(n, n, 300, r, 5, wrap=True); g = fbm(n, n, 60, r, 4, wrap=True); weave = .5 + .5 * np.sin(x * 2 * np.pi / 6) * np.sin(y * 2 * np.pi / 6)
near = lambda v, p: np.abs((v - p + n / 2) % n - n / 2); crease = sum(np.exp(-(near(v, p) / 5) ** 2) * (.35 + .65 * g) for v in (x, y) for p in (170, 512, 850)); c = rgb((44, 84, 128)) * (.62 + .55 * f + .10 * weave)[..., None]; c = c + (rgb((122, 146, 170)) - c) * np.clip(crease * .55, 0, .6)[..., None]
dirt = ss(.52, .85, f * .5 + g * .5)[..., None]; c = c + (rgb((92, 88, 78)) - c) * dirt * .5; seam = near(y, 0) < 26; c[seam] *= .78; c[near(y, 26) < 2] *= .6
for i in range(4): d = np.hypot(near(x, 128 + i * 256), near(y, 0)); c[d < 13] = rgb((150, 150, 146)); c[d < 7] = rgb((14, 16, 20))
jpg('T_Tarp_BC', c); print('ok tarp')

# ---- decals
def put(n, c, a): Image.fromarray((np.clip(np.concatenate([np.broadcast_to(c, (*a.shape, 3)), a[..., None]], -1), 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(f'{DC}/D_{n}.png')
def edge(h, w, m=.12): y, x = np.mgrid[0:h, 0:w]; return ss(0, m, np.minimum(np.minimum(x, w - 1 - x) / w, np.minimum(y, h - 1 - y) / h))
def painted(n, im, colour, wear=.5, seed=1, ppm=256):
    a = np.asarray(im, np.float32) / 255; h, w = a.shape; r = np.random.default_rng(seed); k = fbm(h, w, .35 * ppm, r, 5) * .55 + fbm(h, w, .035 * ppm, r, 3) * .45; hold = 1 - ss(.62 - .30 * wear, .74 - .26 * wear, k); put(n, rgb(colour) * (.78 + .3 * fbm(h, w, .2 * ppm, r, 4))[..., None], a * np.clip(hold, 0, 1) * .93)
L = lambda w, h: Image.new('L', (w, h)); OR, WH, RD, BL, BK = (214, 92, 26), (206, 204, 196), (176, 34, 26), (36, 70, 130), (24, 22, 20)
def words(n, t, px, colour, wear, seed, font=F, pad=20): g = text(t, px, font, px * .04); im = L(g.width + pad * 2, g.height + pad * 2); im.paste(g, (pad, pad)); painted(n, im, colour, wear * .62, seed); print(n, im.size)
words('Level38', '38', 520, WH, .45, 31, 'SairaCondensed-Bold.ttf'); words('Level39', '39', 520, WH, .45, 32, 'SairaCondensed-Bold.ttf'); words('Level37', '37', 520, WH, .45, 33, 'SairaCondensed-Bold.ttf'); words('TowerWest', 'WEST TOWER', 260, WH, .5, 34); words('TowerEast', 'EAST TOWER', 260, WH, .5, 35); words('EdgeText', 'OPEN EDGE', 240, OR, .5, 36); words('CraneTag', 'TC 1', 300, WH, .3, 37)
r = np.random.default_rng(41); im = L(1024, 512); d = ImageDraw.Draw(im); [d.line((0, y0, 1023, y0 + r.normal(0, 2)), fill=235, width=4) for y0 in (120, 130)]; d.line((420, 0, 424, 511), fill=235, width=4); d.line((404, 104, 440, 146), fill=255, width=4); d.line((440, 104, 404, 146), fill=255, width=4); g = text('C7  +1.000', 74, 'BarlowCondensed-Medium.ttf', 2); im.paste(g, (460, 30)); painted('SetOut1', im, BL, .15, 42)
im = L(1024, 512); d = ImageDraw.Draw(im); d.line((0, 380, 1023, 372), fill=235, width=4); d.line((700, 0, 696, 511), fill=235, width=4); d.ellipse((676, 352, 720, 396), outline=255, width=5); g = text('SLAB 38-4  POUR 2', 70, 'BarlowCondensed-Medium.ttf', 2); im.paste(g, (40, 280)); painted('SetOut2', im, RD, .15, 43)
im = L(1024, 128); ImageDraw.Draw(im).rectangle((0, 34, 1023, 94), fill=255); painted('LineOrange', im, OR, .5, 44)
n = 512; r = np.random.default_rng(45); q = fbm(n, n, 200, r, 5); y, x = np.mgrid[0:n, 0:n]; dd = np.hypot(x - 256, y - 256) / 256; m = ss(.35, .7, q * .8 + (1 - dd) * .6 - .1) * edge(n, n); put('Splash', rgb((150, 146, 138)) * (.8 + .3 * fbm(n, n, 40, r, 3))[..., None], np.clip(m * .8, 0, .85))   # spilt cement
h, w = 512, 1024; r = np.random.default_rng(46); pan = np.zeros((h, w), np.float32); y, x = np.mgrid[0:h, 0:w]; pan = np.maximum(np.exp(-((x % 512 - 4) / 3.0) ** 2), np.exp(-((y - 250) / 3.0) ** 2)) * (.5 + .5 * fbm(h, w, 80, r, 4)); hole = np.zeros_like(pan)
for k in range(4):
    for j in range(2): dd = np.hypot(x - (128 + k * 256), y - (125 + j * 256)); hole = np.maximum(hole, (dd < 11).astype(np.float32)); pan = np.maximum(pan, np.exp(-((dd - 13) / 3) ** 2) * .5)
put('FormMarks', rgb((44, 42, 40)), np.clip(pan * .55 + nd.gaussian_filter(hole, 1) * .95, 0, .95) * edge(h, w, .02))   # shutter joints and tie holes on a poured wall, 4 x 2 m
def board(n, w, h, bg, draw, seed=1):
    r = np.random.default_rng(seed); im = Image.new('RGB', (w, h), bg); draw(ImageDraw.Draw(im), im); c = np.asarray(im, np.float32) / 255; k = fbm(h, w, 90, r, 5); chip = ss(.66, .74, fbm(h, w, 26, r, 4) * .5 + (1 - edge(h, w, .10)) * .42); c = c * (.80 + .24 * k)[..., None]; c = c * (1 - chip[..., None]) + rgb((84, 46, 26)) * chip[..., None]; run = smear(ss(.7, .95, fbm(h, w, 40, r, 4)), .985, r, .6) * .35; put(n, c * (1 - run[..., None] * .5), np.ones((h, w), np.float32))
def T(im, t, x, y, px, col, font=F, centre=True):
    g = text(t, px, font, px * .02); room = 2 * min(x, im.width - x) - 50 if centre else im.width - x - 22
    if g.width > room: g = g.resize((int(room), int(g.height * room / g.width)), Image.LANCZOS)
    im.paste(Image.new('RGB', g.size, col), (int(x - (g.width / 2 if centre else 0)), int(y)), g)
def fall(d, im):
    d.rectangle((14, 14, 497, 353), outline=BK, width=8); d.polygon([(118, 60), (206, 210), (30, 210)], fill=BK); d.polygon([(118, 88), (182, 198), (54, 198)], fill=(214, 164, 26)); d.polygon([(70, 190), (110, 190), (110, 176), (84, 176)], fill=BK); d.ellipse((130, 118, 146, 134), fill=BK); d.line((124, 140, 146, 172), fill=BK, width=9); d.line((124, 140, 104, 134), fill=BK, width=6); T(im, 'DANGER', 344, 62, 92, BK); T(im, 'OPEN EDGE', 344, 158, 60, BK); T(im, 'CLIP ON BEYOND THIS POINT', 256, 262, 52, BK)
board('SignFall', 512, 368, (214, 164, 26), fall, 51)
def load(d, im): T(im, 'LOADING PLATFORM', 256, 30, 74, (236, 234, 226)); T(im, 'SWL 3000 kg', 256, 118, 96, (236, 234, 226)); T(im, 'GATE STAYS SHUT WHEN EMPTY', 256, 234, 44, (236, 234, 226)); d.rectangle((12, 12, 499, 291), outline=(236, 234, 226), width=6)
board('SignPlatform', 512, 304, RD, load, 52)
def stair(d, im): T(im, 'STAIR', 300, 26, 96, (236, 234, 226)); T(im, '37 - 39', 300, 112, 60, (236, 234, 226)); [d.rectangle((30 + i * 24, 150 - i * 26, 150, 176 - i * 26), fill=(236, 234, 226)) for i in range(5)]
board('SignStair', 512, 200, (28, 104, 70), stair, 53)
def site(d, im):
    T(im, 'HALDEN ROWE', 512, 26, 170, (236, 234, 226), 'SairaCondensed-Bold.ttf'); T(im, 'MERIDIAN TOWERS   52 FLOORS   TWO SKY BRIDGES', 512, 222, 62, (222, 140, 52)); d.rectangle((0, 306, 1023, 319), fill=(222, 140, 52))
board('Banner', 1024, 320, (22, 34, 48), site, 54)
def rules(d, im):
    T(im, 'BEFORE YOU GO UP', 256, 24, 72, (236, 234, 226))
    for i, t in enumerate(('HARNESS CHECKED TODAY', 'TOOLS ON LANYARDS', 'WIND OVER 38 KM/H: NO LIFTS', 'LAST HOIST DOWN 18:30')): d.ellipse((34, 140 + i * 88, 88, 194 + i * 88), fill=(236, 234, 226)); T(im, str(i + 1), 61, 144 + i * 88, 38, BL); T(im, t, 112, 146 + i * 88, 42, (236, 234, 226), centre=False)
board('SignRules', 512, 512, (32, 66, 104), rules, 55)
print('ok decals')
