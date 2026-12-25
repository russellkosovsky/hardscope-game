"""Floors for HIGHLINE: a slab as it was poured and the same slab trodden (same joints, the shader mixes them), a deck of ply sheets, chequer plate for the hung deck, and two decal atlases: traces of work, marks of the trades.
  $VENV/python Tools/maps/highline/floors.py [slab deck plate traces trades]   -> Assets/Game/Maps/Highline/{Surfaces,Decals}. atlas.txt tells the build where each picture lies."""
import json, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'drydock'))
from weather import *
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')) + '/Assets/Game/Maps/Highline'; want = sys.argv[1:] or ['slab', 'deck', 'plate', 'traces', 'trades']; N = 2048
def relief(name, reps): a = np.tile(photo(name, N // reps).mean(-1), (reps, reps)); return np.clip(a / nd.gaussian_filter(a, 90, mode='wrap'), .4, 1.7)
def save(name, kind, metres, c, h, smooth, ao, source, ppm, strength=1.0):
    d = f'{ROOT}/Surfaces/{name}'; os.makedirs(d, exist_ok=True); eight = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8); half = lambda a: np.asarray(Image.fromarray(eight(a)).resize((1024, 1024), Image.BOX)); lin = np.where(c < .04045, c / 12.92, ((np.clip(c, 0, 1) + .055) / 1.055) ** 2.4)
    Image.fromarray(eight(c)).save(f'{d}/T_{name}_BC.jpg', quality=90); n = Image.fromarray(eight(normal(h, ppm, strength, wrap=True))); (n if name == 'DeckSheets' or name == 'SlabPour' else n.resize((1024, 1024), Image.BOX)).save(f'{d}/T_{name}_N.png')
    low = h - h.min(); low /= np.percentile(low, 99.5); Image.fromarray(np.stack([half(h * 0), half(ao), half(low), half(smooth)], -1), 'RGBA').save(f'{d}/T_{name}_MAS.png'); json.dump(dict(name=name, surface=kind, metres=metres, normal=1.0, height=True, source=source), open(f'{d}/surface.json', 'w'), indent=1); print(name, 'albedo', lin.mean((0, 1)).round(3), 'smooth', smooth.mean().round(2))
def lines(n, r, length, dark, size=N, wrap=True):
    im = Image.new('L', (size, size)); d = ImageDraw.Draw(im)
    for _ in range(n):
        x, y, a, l = r.random() * size, r.random() * size, r.random() * 6.3, r.exponential(length); b = int(r.uniform(.3, 1) * dark)
        for ox in (-size, 0, size) if wrap else (0,):
            for oy in (-size, 0, size) if wrap else (0,): d.line((x + ox, y + oy, x + ox + l * np.cos(a), y + oy + l * np.sin(a)), fill=b, width=1 + (r.random() < .3))
    return np.asarray(im, np.float32) / 255
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)

if 'slab' in want:   # 3 x 3 m, saw cuts on the border of the tile, so floors show them every 3 m
    M = 3.0; ppm = N / M; r = np.random.default_rng(3); chip = fbm(N, N, 26, r, 3, wrap=True); d = np.minimum(np.minimum(xx, N - xx), np.minimum(yy, N - yy)); cut = np.exp(-(d / (2.6 + 5 * ss(.62, .95, chip))) ** 4); halo = np.exp(-d / (.035 * ppm)) * (.3 + .7 * chip)
    big, mid = fbm(N, N, 1.0 * ppm, r, 5, wrap=True), fbm(N, N, .22 * ppm, r, 5, wrap=True); arcs = np.zeros((N, N), np.float32)
    for _ in range(34):   # the power float leaves arcs
        cx, cy, R, ph = r.random() * N, r.random() * N, r.uniform(.35, .55) * ppm, r.random() * 6; q = np.hypot((xx - cx + N / 2) % N - N / 2, (yy - cy + N / 2) % N - N / 2); arcs += np.sin(q / (.017 * ppm) + ph) * ss(R, R * .8, q) * ss(R * .25, R * .6, q) * r.uniform(.3, 1)
    a, b = relief('concrete_floor_worn_001', 1), relief('gravel_concrete_03', 2); pits = .7 * ss(.86, .93, fbm(N, N, 9, r, 2, wrap=True)) * ss(.5, .7, mid)
    c = rgb((158, 153, 143)) * ((.86 + .28 * big) * (.92 + .16 * mid) * (.55 + .45 * a) * (.74 + .26 * b) * (1 + .018 * arcs) * (1 - .45 * pits))[..., None]; c *= 1 - .22 * halo[..., None] * np.array((.7, .9, 1.1)); c *= (1 - .78 * cut)[..., None]
    h = .0011 * (b - 1) + .0004 * (a - 1) + .0009 * mid - .0050 * cut - .0012 * pits + .00006 * arcs; save('SlabPour', 'Concrete', M, c, h, .42 + .10 * (big - .5) + .02 * arcs - .25 * cut - .1 * pits, 1 - .55 * cut - .25 * pits, 'made here from polyhaven:concrete_floor_worn_001, gravel_concrete_03', ppm)
    # trodden: mud and cement dust carried by boots, scuffs, crumbs
    r = np.random.default_rng(4); dirt = ss(.22, .72, fbm(N, N, .55 * ppm, r, 6, wrap=True)); e = relief('concrete_floor_02', 1); scuff, pale = lines(520, r, 60, 200), lines(260, r, 45, 170); crumb = ss(.90, .93, fbm(N, N, 7, r, 2, wrap=True)) * ss(.45, .8, fbm(N, N, .3 * ppm, r, 3, wrap=True))
    mud = rgb((104, 92, 77)) * (.80 + .40 * mid[..., None]) * (.35 + .65 * e[..., None]); t = c * .80 * np.array((1, .97, .92)); t = t * (1 - .82 * dirt[..., None]) + mud * .82 * dirt[..., None]; t *= (1 - .38 * scuff)[..., None]; t += (.10 * pale * (1 - dirt))[..., None]; t = t * (1 - crumb[..., None]) + rgb((150, 142, 128)) * crumb[..., None]; t *= (1 - .55 * cut)[..., None]
    save('SlabTrod', 'Concrete', M, t, h * .8 + .0016 * dirt * (e - .8) + .0030 * crumb + .0018 * cut, .30 - .10 * dirt + .08 * mid - .1 * crumb, 1 - .35 * cut - .15 * dirt * (1 - mid), 'made here from polyhaven:concrete_floor_02, concrete_floor_worn_001', ppm)

if 'deck' in want:   # two rows of shuttering ply, 2.44 x 1.22 m, joints staggered
    M = 2.44; ppm = N / M; r = np.random.default_rng(5); H = N // 2; row = (yy >= H); y = yy % H; x = (xx + row * H) % N; d = np.minimum(np.minimum(x, N - x), np.minimum(y, H - y)); wob = fbm(N, N, 40, r, 3, wrap=True); gap = np.exp(-(d / (2.4 + 3 * ss(.6, .95, wob))) ** 4)
    p = photo('plywood', H); p = p / p.mean((0, 1)); wood = np.concatenate([np.concatenate([p, p[::-1]], 1), np.concatenate([p[:, ::-1], np.roll(p, 300, 0)], 1)], 0); big, mid, fine = fbm(N, N, 1.1 * ppm, r, 5, wrap=True), fbm(N, N, .25 * ppm, r, 5, wrap=True), fbm(N, N, 18, r, 3, wrap=True)
    base = np.where(row[..., None], rgb((150, 129, 104)), rgb((163, 135, 100))); c = base * (.42 + .58 * np.clip(wood, .3, 1.7)); grey = c.mean(-1, keepdims=True) * np.array((1.03, 1.0, .95)); k = (.30 + .5 * ss(.3, .8, big))[..., None]; c = c * (1 - k) + grey * k; c *= (.84 + .32 * mid)[..., None]
    edge_ = np.exp(-d / (.022 * ppm)); c = c * (1 - .42 * edge_[..., None] * np.array((.6, .9, 1)))   # wet swells the edges first
    nail, rust = np.zeros((N, N), np.float32), np.zeros((N, N), np.float32)
    for rw in (0, 1):
        for i in range(8):
            for v in (.024 * ppm, H / 2, H - .024 * ppm):
                if v == H / 2 and i % 2: continue
                cx, cy = ((i + .5) * 256 + r.normal(0, 7) + rw * H) % N, rw * H + v + r.normal(0, 4); q = np.hypot((xx - cx + N / 2) % N - N / 2, yy - cy); nail = np.maximum(nail, ss(4.6, 3.2, q)); rust = np.maximum(rust, np.exp(-(q / r.uniform(6, 15)) ** 2) * r.uniform(.2, .8))
    c *= 1 - rust[..., None] * np.array((.25, .55, .75)); c = c * (1 - nail[..., None]) + .16 * nail[..., None]
    lime = ss(.62, .74, fbm(N, N, .42 * ppm, r, 6, wrap=True) * .88 + fine * .12) * (.70 + .30 * fine); tread = ss(.45, .85, fbm(N, N, .7 * ppm, r, 5, wrap=True)); scuff = lines(420, r, 70, 220); c *= (1 - .34 * tread)[..., None] * np.array((1, .98, .95)); c = c * (1 - .5 * lime[..., None]) + rgb((152, 147, 138)) * (.85 + .2 * fine[..., None]) * .5 * lime[..., None]; c *= (1 - .34 * scuff)[..., None]; c *= (1 - .86 * gap)[..., None]
    g = wood.mean(-1); save('DeckSheets', 'Wood', M, c, .0005 * np.clip(g, .5, 1.5) + .0010 * lime * fine + .0010 * edge_ * mid - .0060 * gap - .0010 * nail, .34 + .10 * tread - .08 * lime + .3 * nail - .3 * gap, 1 - .7 * gap - .2 * edge_, 'made here from polyhaven:plywood', ppm)

# ---------------------------------------------------------------- decals: many pictures on one sheet, so a whole floor of them is one draw
class Sheet:
    def __init__(s, name, w, h): s.name, s.a, s.at = name, np.zeros((h, w, 4), np.float32), {}
    def put(s, n, x, y, c, a):
        h, w = a.shape; v = np.minimum(np.minimum(np.arange(w), np.arange(w)[::-1])[None] , np.minimum(np.arange(h), np.arange(h)[::-1])[:, None]); s.a[y:y + h, x:x + w, :3] = c; s.a[y:y + h, x:x + w, 3] = np.clip(a, 0, 1) * ss(5, 16, v); s.at[n] = (x, y, w, h)
    def save(s):
        full = s.a[..., 3:] > .004; hole = nd.distance_transform_edt(~full[..., 0], return_distances=False, return_indices=True); s.a[..., :3] = s.a[..., :3][tuple(hole)]; Image.fromarray((np.clip(s.a, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(f'{ROOT}/Decals/D_{s.name}.png'); f = f'{ROOT}/Decals/atlas.txt'
        old = [l for l in open(f).read().splitlines() if l.split()[1] != s.name] if os.path.exists(f) else []; H, W = s.a.shape[:2]; open(f, 'w').write('\n'.join(sorted(old + [f'{n} {s.name} {x} {y} {w} {h} {W} {H}' for n, (x, y, w, h) in s.at.items()])) + '\n'); print(s.name, len(s.at))
def grid(h, w): return np.mgrid[0:h, 0:w].astype(np.float32)

if 'plate' in want:   # 2 x 2 m: two sheets of dull galvanised steel, bolted down. The scan it takes its lozenges from is brown all over, and that repeated every half metre: orange clouds on the floor under a warm lamp
    M = 2.0; ppm = N / M; r = np.random.default_rng(12); src = np.asarray(Image.open(ROOT + '/../Drydock/Surfaces/ChequerPlate/T_ChequerPlate_MAS.png'), np.float32)[..., 2] / 255; src -= nd.gaussian_filter(src, 16, mode='wrap'); k = N // 4; loz = np.tile(np.asarray(Image.fromarray(src.astype(np.float32)).resize((k, k), Image.BICUBIC)), (4, 4)); loz = np.clip((loz - np.percentile(loz, 20)) / (np.percentile(loz, 97) - np.percentile(loz, 20)), 0, 1); top = ss(.45, .85, loz)
    big, mid, chip = fbm(N, N, .8 * ppm, r, 5, wrap=True), fbm(N, N, .10 * ppm, r, 4, wrap=True), fbm(N, N, 30, r, 3, wrap=True); sx = np.minimum(xx % (N // 2), N // 2 - xx % (N // 2)); sy = np.minimum(yy, N - yy); d = np.minimum(sx, sy); joint = np.exp(-(d / 3.2) ** 4); bolt = np.hypot(sx - .055 * ppm, np.minimum(sy, np.abs(yy - N / 2)) - .055 * ppm); head = ss(13, 10, bolt); ring = np.exp(-((bolt - 15) / 3) ** 2)
    dirt = ss(.45, .8, .6 * big + .4 * mid) * (1 - .75 * top); rust = np.clip(np.exp(-d / 14) * ss(.5, .75, chip) + .6 * ring * ss(.4, .7, mid), 0, 1); scuff = lines(420, r, 70, 190); c = rgb((112, 114, 115)) * ((.86 + .26 * big) * (.93 + .14 * mid) * (1 + .20 * top + .10 * scuff) * np.where(xx < N // 2, 1, .94))[..., None]
    c = c * (1 - .42 * dirt[..., None]) + rgb((78, 73, 67)) * .42 * dirt[..., None]; c = c * (1 - .55 * rust[..., None]) + rgb((98, 72, 52)) * .55 * rust[..., None]; c *= (1 - .8 * joint - .25 * ring * (1 - joint))[..., None]; h = .0020 * loz - .0045 * joint + .0045 * head
    save('DeckPlate', 'Metal', M, c, h, .40 + .16 * top + .08 * scuff - .16 * dirt - .2 * rust, 1 - .6 * joint - .3 * ring - .12 * (1 - top) * dirt, 'made here, lozenges from polyhaven:metal_plate', ppm, .8)

if 'traces' in want:
    s = Sheet('Traces', 2048, 2048); r = np.random.default_rng(6); n = 512; y, x = grid(n, n); q = np.hypot(x - n / 2, y - n / 2) / (n / 2)
    for i in (0, 1):   # spilt cement: a body with a hard broken edge, drops flung out, scraped off in the middle
        v = fbm(n, n, 170, r, 5); f = fbm(n, n, 15, r, 3); body = ss(.55, .60, v * .55 + (1 - q) * .75 - .10 + .10 * f); drops = np.zeros((n, n), np.float32)
        for _ in range(70): a, l = r.random() * 6.3, r.uniform(.45, .93) * n / 2; R = r.exponential(4) + 1.5; drops = np.maximum(drops, ss(R + 1.2, R - .6, np.hypot(x - n / 2 - l * np.cos(a), (y - n / 2 - l * np.sin(a)))))
        s.put(f'Splash{i + 1}', i * n, 0, rgb((126, 122, 114)) * (.72 + .5 * f)[..., None], np.maximum(body * (.30 + .60 * ss(.35, .6, f)), drops * .8) * .80)
    v, f = fbm(n, n, 130, r, 5), fbm(n, n, 6, r, 2); s.put('Sawdust', 1024, 0, rgb((186, 148, 92)) * (.62 + .62 * f)[..., None], ss(.42, .75, v * .5 + (1 - q) * .8 - .12) * (.25 + .75 * ss(.35, .65, f)) * .9)
    a = np.zeros((n, n), np.float32); v, f = fbm(n, n, 90, r, 5), fbm(n, n, 10, r, 3)   # where a pallet stood: three runners, the boards a shade paler between them
    for cy in (.14, .5, .86): a = np.maximum(a, ss(.066, .050, np.abs(y / n - cy) + .02 * (f - .5)))
    boards = (ss(.055, .045, np.abs((x / n * 7) % 1 - .5) / 7 * 1.2)) * .35; a = np.maximum(a, boards) * ss(.5, .47, np.abs(x / n - .5)) * ss(.5, .47, np.abs(y / n - .5)); s.put('Pallet', 1536, 0, rgb((52, 46, 38)) * (.8 + .4 * f)[..., None], a * ss(.22, .62, v) * .72)
    h, w = 256, 1024; y, x = grid(h, w); f, v = fbm(h, w, 12, r, 3), fbm(h, w, 150, r, 5); boots = Image.new('L', (w, h)); dr = ImageDraw.Draw(boots)
    for i in range(7):   # seven steps, muddier at the start
        cx, up = 74 + i * 142 + r.normal(0, 6), i % 2; cy = 88 if up else 168; k = int(255 * (1 - .10 * i)); dr.rounded_rectangle((cx - 6, cy - 22, cx + 62, cy + 22), 21, fill=k); dr.rounded_rectangle((cx - 54, cy - 18, cx - 16, cy + 18), 12, fill=k)
        for j in range(9): X = cx - 50 + j * 13; dr.line((X, cy - 26, X + 5, cy + 26), fill=0, width=4)
    s.put('Boots', 0, 512, rgb((74, 62, 48)) * (.75 + .5 * f)[..., None], nd.gaussian_filter(np.asarray(boots, np.float32) / 255, 1.3) * ss(.25, .6, f * .6 + v * .4) * .88)
    path = 128 + 15 * np.sin(x / 260) ; a = np.zeros((h, w), np.float32)
    for o, k in ((-70, 1), (-52, .8), (52, .9), (70, 1)): a = np.maximum(a, ss(8, 5, np.abs(y - path - o)) * k)
    s.put('Truck', 1024, 512, rgb((58, 52, 45)) * (.8 + .4 * f)[..., None], a * ss(.20, .60, v * .7 + f * .3) * ss(0, .12, x / w) * ss(1, .8, x / w) * .66)
    a = np.zeros((h, w), np.float32); ring = a.copy()   # drips from the edge above: a row of washed craters in a dirty wet band
    for _ in range(95): cx, cy, R = r.random() * w, 128 + r.normal(0, 13), r.uniform(3, 11); q = np.hypot(x - cx, y - cy); a = np.maximum(a, ss(R + 2, R - 1, q)); ring = np.maximum(ring, np.exp(-((q - R - 4) / 3) ** 2))
    band = np.exp(-((y - 128 + 26 * (v - .5)) / 46) ** 2); lime = np.clip(ring - a, 0, 1) * (.4 + .6 * f); al = np.clip(band * (.32 + .35 * f) + a * .5, 0, .85); s.put('Drips', 0, 768, rgb((60, 55, 48))[None, None] * (1 - lime[..., None]) + rgb((172, 168, 158)) * lime[..., None], np.maximum(al, lime * .75))
    tide = ss(.35, .40, v + (1 - y / h) * .55 - .18); rim = np.exp(-((v + (1 - y / h) * .55 - .18 - .375) / .018) ** 2); s.put('Soffit', 1024, 768, rgb((84, 72, 58)) * (.8 + .4 * f)[..., None] * (1 - rim[..., None] * .35), (tide * (.18 + .22 * f) + rim * .55) * ss(1, .55, y / h) * ss(0, .06, x / w) * ss(1, .94, x / w))
    m = (ss(.60, .92, fbm(h, w, 34, r, 4)) * (y < 26)).astype(np.float32); run = smear(m, .982, r, .5); m2 = (ss(.74, .95, fbm(h, w, 60, r, 3)) * (y < 20)).astype(np.float32); ru = smear(m2, .985, r, .5); al = np.clip(run * .75 + ru * .8, 0, .9); k = (ru / (run + ru + 1e-3))[..., None]; s.put('EdgeRuns', 0, 1024, rgb((46, 43, 39)) * (1 - k) + rgb((112, 60, 30)) * k, al)
    lug = ((x + np.abs(y - 128) * .9) % 62 < 34) & (np.abs(y - 128) < 88) & (np.abs(y - 128) > 7); s.put('Tyre', 1024, 1024, rgb((66, 56, 44)) * (.75 + .5 * f)[..., None], nd.gaussian_filter(lug.astype(np.float32), 1.5) * ss(.38, .66, v * .72 + f * .28) * ss(0, .1, x / w) * ss(1, .8, x / w) * .85)
    g, u = 256, grid(256, 256)
    for i in (0, 1): f2 = fbm(g, g, 60, r, 4); q = np.hypot(u[1] - 128, u[0] - 128) / 128; ring2 = np.exp(-((q - .34 - .16 * (f2 - .5)) / .10) ** 2); s.put(f'Rust{i + 1}', i * g, 1280, rgb((122, 62, 28)) * (.6 + .6 * f2)[..., None], np.clip(ring2 * .8 + ss(.95, .2, q + .5 * (f2 - .5)) * .38, 0, .9) * ss(1, .8, q))
    path = 128 + 40 * np.sin(x / 190 + 1); al = ss(15, 10, np.abs(y - path)) * ss(.25, .55, f * .5 + v * .5) * (.6 + .4 * (np.sin(x / 5) > 0)); s.put('Barrow', 1024, 1280, rgb((92, 84, 72)) * (.8 + .4 * f)[..., None], al * ss(0, .1, x / w) * ss(1, .75, x / w) * .7)
    for i in (0, 1): v2, f3 = fbm(n, n, 200, r, 6), fbm(n, n, 14, r, 3); q = np.hypot(grid(n, n)[1] - 256, grid(n, n)[0] - 256) / 256; s.put(f'Mud{i + 1}', i * n, 1536, rgb((82, 69, 53)) * (.7 + .55 * f3)[..., None], ss(.40, .62, v2 * .7 + (1 - q) * .55 - .10) * (.35 + .5 * ss(.3, .6, f3)) * .85)
    h, w = 512, 1024; im = Image.new('L', (w, h)); dr = ImageDraw.Draw(im)
    for _ in range(46): y0 = r.normal(256, 95); x0, l = r.uniform(40, 420), r.uniform(150, 560); dr.line((x0, y0, x0 + l, y0 + r.normal(18, 9)), fill=int(r.uniform(90, 255)), width=1 + int(r.random() * 3))
    f = fbm(h, w, 14, r, 3); s.put('Drag', 1024, 1536, np.where((f > .5)[..., None], rgb((168, 163, 152)), rgb((58, 54, 48))), nd.gaussian_filter(np.asarray(im, np.float32) / 255, .8) * ss(.2, .55, f) * .85); s.save()

if 'trades' in want:
    s = Sheet('Trades', 2048, 1024); r = np.random.default_rng(8); OR, BL, WH, RD = (222, 96, 30), (44, 92, 168), (214, 212, 204), (190, 44, 34); MED = 'BarlowCondensed-Medium.ttf'
    def by_hand(n, x, y, w, h, draw, col, spray=True):   # wobbles like a hand, then either sprayed or chalked
        im = Image.new('L', (w, h)); draw(ImageDraw.Draw(im), im); a = np.asarray(im, np.float32) / 255; Y, X = grid(h, w); a = nd.map_coordinates(a, (Y + 7 * (fbm(h, w, 70, r, 2) - .5), X + 7 * (fbm(h, w, 70, r, 2) - .5)), order=1); f, g = fbm(h, w, 7, r, 2), fbm(h, w, 60, r, 4)
        if spray: a = np.clip(nd.gaussian_filter(a, 1.6) * 1.25, 0, 1) * (.80 + .2 * g) + nd.gaussian_filter(a, 9) * .55 * (f > .60)
        else: a = nd.gaussian_filter(a, .8) * ss(.30, .55, f * .7 + g * .3)
        s.put(n, x, y, rgb(col) * (.82 + .3 * g)[..., None], a * ss(.03, .15, g) * .92)
    def word(im, t, x, y, px, font=MED): g = text(t, px, font, 2); im.paste(255, (int(x), int(y)), g); return g.width
    def level(t):
        def f(d, im): d.line((30, 150, 480, 150), fill=255, width=6); d.line((60, 104, 112, 104, 86, 148, 60, 104), fill=255, width=6); word(im, t, 134, 62, 74)
        return f
    by_hand('Level1', 0, 0, 512, 256, level('+1.000'), BL); by_hand('Level2', 512, 0, 512, 256, level('FFL +38'), RD)
    for n, x, y, left in (('StairL', 1024, 0, True), ('StairR', 0, 768, False)):
        def go(d, im, left=left): a, b = (90, 380) if left else (934, 644); k = 1 if left else -1; d.line((a, 128, b, 128), fill=255, width=20); d.line((a + 78 * k, 66, a, 128, a + 78 * k, 190), fill=255, width=20, joint='curve'); word(im, 'STAIR', 440 if left else 130, 38, 158, 'BarlowCondensed-Bold.ttf')
        by_hand(n, x, y, 1024, 256, go, OR)
    for i, t in enumerate(('C7', 'C8', 'D7', 'D8')):
        def axis(d, im, t=t): d.ellipse((58, 58, 198, 198), outline=255, width=7); [d.line(l, fill=255, width=5) for l in ((128, 8, 128, 54), (128, 202, 128, 248), (8, 128, 54, 128), (202, 128, 248, 128))]; g = text(t, 88, 'BarlowCondensed-Bold.ttf', 2); im.paste(255, (128 - g.width // 2, 128 - g.height // 2), g)
        by_hand('Axis' + t, i * 256, 256, 256, 256, axis, RD)
    def core(t): return lambda d, im: (d.ellipse((46, 26, 210, 190), outline=255, width=9), d.line((26, 108, 230, 108), fill=255, width=5), d.line((128, 8, 128, 208), fill=255, width=5), word(im, t, 74, 186, 56))
    by_hand('Core1', 1024, 256, 256, 256, core('DN150'), OR); by_hand('Core2', 1280, 256, 256, 256, core('DN110'), BL)
    by_hand('BoxE', 1536, 256, 256, 256, lambda d, im: (d.rectangle((40, 40, 216, 190), outline=255, width=8), d.line((40, 40, 216, 190), fill=255, width=5), word(im, 'E 16A', 60, 192, 52)), RD); by_hand('Checked', 1792, 256, 256, 256, lambda d, im: (d.line((40, 120, 92, 178, 210, 40), fill=255, width=16, joint='curve'), word(im, 'KW 14/11', 40, 186, 50)), WH, False)
    by_hand('Dims', 0, 512, 1024, 256, lambda d, im: (d.line((40, 170, 984, 164), fill=255, width=5), [d.line((X - 16, 186, X + 16, 148), fill=255, width=6) for X in (60, 420, 964)], word(im, '1250', 170, 84, 72), word(im, '2400', 620, 80, 72)), WH, False)
    def stencil(t, sub=None):
        def f(d, im): g = text(t, 178 if not sub else 120, 'StardosStencil-Bold.ttf', 6); g = g.resize((min(g.width, 960), g.height)); im.paste(255, ((1024 - g.width) // 2, 128 - g.height // 2 - (46 if sub else 0)), g); sub and (lambda q: im.paste(255, ((1024 - q.width) // 2, 160), q))(text(sub, 70, 'BarlowCondensed-Bold.ttf', 6))
        return f
    by_hand('KeepClear', 1024, 512, 1024, 256, stencil('KEEP CLEAR'), OR); by_hand('MaxLoad', 1024, 768, 1024, 256, stencil('MAX 5 kN/m2', 'NOT MORE THAN TWO PALLETS'), WH); s.save()
