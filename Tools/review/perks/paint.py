"""Puts new names on the photographed machines of the zombies mode, for the review of the perks (Tools/review/perks.html). Run with the venv python: paint.py <reel folder> [align|names|ideas ...]; names and ideas come from data.json beside it, ONLY=<id> paints one of them.
The flat sign of the game is found in the photo to a fraction of a pixel, the light on it is measured against the flat picture, and a sign with another name is painted into the same light."""
import json, math, os, random, sys, tempfile
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter
from scipy.optimize import least_squares
REEL = os.path.abspath(sys.argv[1]); WHAT = sys.argv[2:] or ['names', 'ideas']; HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.abspath(HERE + '/../../..'); AWAY = tempfile.mkdtemp()  # the sign code makes folders where it thinks it lives
sys.path[:0] = [REPO + '/Tools/zombies', REPO + '/Tools']; src = open(REPO + '/Tools/zombies/signs.py').read().split('\natlas = ')[0]; exec(compile(src, 'signs', 'exec'), dict(globals(), __file__=AWAY + '/a/b/signs.py'), G := {}); globals().update(G); OUT = HERE  # the sign code has an OUT of its own
for f in ('font', 'text', 'noise', 'age', 'outline'): globals()[f].__globals__.update(G)
ATLAS = Image.open(REPO + '/Assets/Game/Zombies/Art/Signs/T_ZmSigns_BC.jpg').convert('RGB')
def seed(n): random.seed(n); globals()['age'].__globals__['rng'] = np.random.default_rng(n)

# ---- flat pictures ----
def sign(k, name, line, top='', col=None):
    W, H = 2048, 1024; bg, fg, ac = col or C[k]; im = Image.new('RGB', (W, H), bg); d = ImageDraw.Draw(im); m = W / 2; dark = tuple(int(c * .45) for c in bg); ray = tuple(min(255, int(c * 1.12) + 12) for c in bg)
    if k == 'fleetfoot':
        for i in range(6): y = 300 + i * 84; d.line((330 + i * 10, y, 640 - i * 30, y), fill=ac, width=18)
    if k == 'hairtrigger':
        for i in range(40): a = math.tau * i / 40; d.polygon([(m, H / 2), (m + 1300 * math.cos(a), H / 2 + 1300 * math.sin(a)), (m + 1300 * math.cos(a + .078), H / 2 + 1300 * math.sin(a + .078))], fill=ray)
    if k == 'deadeye':
        gold = (150, 112, 62)
        for i in range(96):
            a = math.tau * i / 96; r = 390 + 26 * (i % 3 == 0) - 22 * (i % 2)
            if abs(math.sin(a)) > .56: d.line((m + 262 * math.cos(a), H / 2 + 262 * math.sin(a), m + r * math.cos(a), H / 2 + r * math.sin(a)), fill=gold, width=9)
        d.ellipse((m - 262, H / 2 - 262, m + 262, H / 2 + 262), outline=gold, width=10); d.rectangle((m - 700, H / 2 - 178, m + 700, H / 2 + 158), fill=bg)
    for s, w, c in ((.955, 14, ac), (.915, 5, fg)): p = outline(k, W, H, s); d.line(p + p[:2], fill=c, width=w, joint='curve')
    U, L, T = name.upper(), line.upper(), top.upper()
    if k == 'ironhide': text(d, (m, 500), U, 'slab', 330, INK, 1560); text(d, (m - 7, 490), U, 'slab', 330, fg, 1560); text(d, (m, 745), L, 'bebas', 130, ac, 1250, 16); text(d, (m, 262), T, 'bebas', 100, ac, 900, 14)
    if k == 'quickhands': text(d, (m, 480), name, 'script', 420, dark, 1560); text(d, (m - 9, 468), name, 'script', 420, fg, 1560); text(d, (m, 755), L, 'bebas', 118, ac, 1050, 14); text(d, (m, 235), T, 'bebas', 92, ac, 800, 14)
    if k == 'hairtrigger': d.polygon([(330, 300), (1718, 300), (1800, 512), (1718, 690), (330, 690), (248, 512)], fill=ac); text(d, (m, 498), U, 'deco', 300, fg, 1330); text(d, (m, 800), L, 'bebas', 116, ac, 1150, 14); text(d, (m, 200), T, 'bebas', 98, ac, 1000, 14)
    if k == 'secondwind': text(d, (m, 470), name, 'lob', 360, fg, 1560); d.rectangle((560, 640, 1488, 650), fill=ac); text(d, (m, 740), L, 'bebas', 130, ac, 1050, 18); text(d, (m, 215), T, 'bebas', 100, ac, 1000, 14)
    if k == 'fleetfoot':
        t = Image.new('RGBA', (W, H)); td = ImageDraw.Draw(t); text(td, (m, 520), U, 'slab', 270, ac, 1240); text(td, (m - 8, 510), U, 'slab', 270, fg, 1240); text(td, (m + 40, 740), L, 'bebas', 122, fg, 1080, 12); t = t.transform((W, H), Image.AFFINE, (1, .28, -140, 0, 1, 0), Image.BICUBIC); im.paste(t, (90, -10), t)
    if k == 'deadeye': text(d, (m, 516), U, 'bebas', 400, fg, 1330, 40); d.rectangle((m - 330, 706, m + 330, 822), fill=ac); text(d, (m, 768), L, 'bebas', 100, fg, 590, 6)
    return age(im.resize((1024, 512), Image.LANCZOS), .8)
COPY = dict(ironhide=('FOR THICK SKIN\nAND STOUT BONES', 'Taken after meals\nand before trouble'), quickhands=('FOR IDLE FINGERS', 'One spoon for work,\ntwo for a hurry'), hairtrigger=('FOR DULL NERVES', 'Do not drive.\nDo not sit still'), secondwind=('FOR THE FALLEN', 'Hold under the nose\nof the departed'), fleetfoot=('FOR LEADEN LEGS', 'Rub in briskly.\nStand well clear'), deadeye=('FOR WANDERING SIGHT', 'Two drops each.\nTry not to blink'))
def poster(k, name, number=None, words=None, col=None):
    W, H = 512, 1024; bg, fg, ac = col or C[k]; paper = (226, 210, 172); im = Image.new('RGB', (W, H), paper); d = ImageDraw.Draw(im); ink = bg if k not in ('secondwind', 'fleetfoot') else fg
    if sum(ink) > 420: ink = tuple(c // 2 for c in ink)
    d.rectangle((22, 22, W - 22, H - 22), outline=ink, width=8); d.rectangle((38, 38, W - 38, H - 38), outline=ink, width=2); a, b = words or COPY[k]
    text(d, (W / 2, 120), name.upper(), 'slab', 80, ink, 410); d.multiline_text((W / 2, 225), a, font=font('bebas', 48), fill=INK, anchor='mm', align='center')
    x, y = W / 2, 520; d.polygon([(x - 34, y - 200), (x + 34, y - 200), (x + 34, y - 120), (x + 84, y - 60), (x + 84, y + 190), (x - 84, y + 190), (x - 84, y - 60), (x - 34, y - 120)], fill=ink); d.rectangle((x - 40, y - 236, x + 40, y - 200), fill=INK)
    for i in range(12): d.line((x - 70 + i * 4, y - 40, x - 70 + i * 4, y + 176 - i * 9), fill=paper, width=1)
    d.rectangle((x - 84, y + 10, x + 84, y + 120), fill=paper); text(d, (x, y + 66), 'No. ' + str(number or ORDER.index(k) + 1), 'slab', 52, ink)
    d.multiline_text((W / 2, 815), b, font=font('type', 38), fill=INK, anchor='mm', align='center', spacing=10); text(d, (W / 2, 940), 'HALLAM & SONS  BLACKSTONE', 'bebas', 36, ink, 380, 3)
    return age(im.resize((256, 512), Image.LANCZOS), 1.1)

# ---- finding a flat picture in a photo ----
PHOTO = dict(ironhide=('Z53', 'Z42'), quickhands=('Z54', 'Z43'), hairtrigger=('Z52', 'Z41'), secondwind=('Z55', None), fleetfoot=('Z51', 'Z40'), deadeye=('Z50', 'Z02')); Z = 3456 / 760
PAPER = dict(deadeye=(343, 367, 395, 364, 395, 463, 343, 468), fleetfoot=(330, 370, 386, 364, 386, 463, 330, 470), ironhide=(323, 373, 378, 368, 378, 466, 325, 470), quickhands=(333, 369, 385, 364, 385, 461, 333, 467), secondwind=(337, 369, 393, 364, 393, 460, 337, 467), hairtrigger=(321, 369, 378, 364, 378, 466, 321, 473))
START = [[(1323, 270), (2328, 311), (2306, 801), (1338, 806)], [(1322, 232), (2329, 278), (2308, 770), (1338, 772)]]  # the camera stands the same way in front of every machine
def homography(src, dst):
    """The eight numbers PIL wants: from a place in dst (photo) to the place in src (flat picture)."""
    A, b = [], []
    for (u, v), (x, y) in zip(src, dst): A += [[x, y, 1, 0, 0, 0, -u * x, -u * y], [0, 0, 0, x, y, 1, -v * x, -v * y]]; b += [u, v]
    return np.linalg.lstsq(np.array(A, float), np.array(b, float), rcond=None)[0]
def box(w, h): return [(0, 0), (w, 0), (w, h), (0, h)]
def warp(im, corners, at, size, scale=1.0, mode=Image.BICUBIC):
    """im as it stands in the photo, cut out at (at, size), all in photo pixels, drawn at scale."""
    c = [((x - at[0]) * scale, (y - at[1]) * scale) for x, y in corners]; return im.transform((round(size[0] * scale), round(size[1] * scale)), Image.PERSPECTIVE, tuple(homography(box(*im.size), c)), mode)
def level(a, s): m = gaussian_filter(a, s); v = np.sqrt(gaussian_filter((a - m) ** 2, s) + 2e-4); return (a - m) / v
def find(photo, flat, corners, mask):
    c = np.array(corners, float); lo = c.min(0) - 60; size = c.max(0) + 60 - lo; crop = photo.convert('L').crop((*lo.astype(int), *(lo + size).astype(int))); lo = lo.astype(int); size = np.array(crop.size); grey = flat.convert('L'); err = 1
    for scale, s in ((1 / 8, 6), (1 / 4, 8), (1 / 2, 10)):
        P = level(np.asarray(crop.resize(np.round(size * scale).astype(int), Image.LANCZOS), float) / 255, s); f = grey.resize((max(8, round(grey.width * scale)), max(8, round(grey.height * scale))), Image.LANCZOS)
        def res(p):
            q = p.reshape(4, 2); t = level(np.asarray(warp(f, q, lo, size, scale), float)[:P.shape[0], :P.shape[1]] / 255, s); m = np.asarray(warp(mask.resize(f.size), q, lo, size, scale, Image.BILINEAR), float) / 255; return ((P[:t.shape[0], :t.shape[1]] - t) * m)[::2, ::2].ravel()
        r = least_squares(res, c.ravel(), diff_step=None, x_scale=1.0, method='trf', jac=lambda p: np.stack([(res(p + e) - res(p - e)) / (1.0 / scale) for e in np.eye(8) * .5 / scale], 1), max_nfev=14, loss='soft_l1'); c = r.x.reshape(4, 2); err = np.sqrt(np.mean(res(r.x) ** 2))
    q = c; t = level(np.asarray(warp(grey, q, lo, size), float) / 255, 18); m = np.asarray(warp(mask, q, lo, size), float) > 128; return c, float(np.corrcoef(level(np.asarray(crop, float) / 255, 18)[m], t[m])[0, 1])
def shape(k, w, h, s): im = Image.new('L', (w, h)); ImageDraw.Draw(im).polygon(outline(k, w, h, s), fill=255); return im
def old(k, what): r = RECTS[k if what == 'sign' else 'label_' + k]; return ATLAS.crop(r)
def inner(k, what, s=.93):
    if what == 'sign': return shape(k, 1024, 512, s)
    im = Image.new('L', (256, 512)); ImageDraw.Draw(im).rectangle((7, 7, 248, 504), fill=255); return im
def align():
    out = {}
    for k in ORDER:
        ph = Image.open(f'{REEL}/{PHOTO[k][0]}.jpg').convert('RGB'); c, good = max((find(ph, old(k, 'sign'), np.array(q, float), inner(k, 'sign')) for q in START), key=lambda r: r[1])
        p = np.array(PAPER[k], float).reshape(4, 2) * Z; c2, good2 = find(ph, old(k, 'poster'), p, inner(k, 'poster')); out[k] = dict(sign=c.tolist(), poster=c2.tolist()); print(k, 'sign', round(good, 3), np.round(c).astype(int).tolist(), 'poster', round(good2, 3), np.round(c2).astype(int).tolist(), flush=True)
    json.dump(out, open(HERE + '/corners.json', 'w'), indent=1)

# ---- the same light on another picture ----
def light(photo, flat, corners, lo, size, sigma):
    P = np.asarray(photo.crop((*lo, lo[0] + size[0], lo[1] + size[1])), float) / 255; T = np.asarray(warp(flat, corners, lo, size), float) / 255; m = np.asarray(warp(Image.new('L', flat.size, 255), corners, lo, size), float)[..., None] / 255; g = lambda a: gaussian_filter(a, (sigma, sigma, 0)); n = g(m) + 1e-4
    mp, mt = g(P * m) / n, g(T * m) / n; cov = g(P * T * m) / n - mp * mt; var = g(T * T * m) / n - mt * mt; k = .004; gain = (cov + k * mp / (mt + .05)) / (var + k); return P, gain, mp - gain * mt
def film(x): return np.clip(x / (x + .75) * 1.06, 0, 1) ** (1 / 2.2)
def unfilm(p): q = np.clip(p, .001, .97) ** 2.2 / 1.06; return .75 * q / (1 - q)
def relight(photo, flat, corners, lo, size, T):
    """For a sign in other colours: how much light falls on each spot, taken from the letters and lines that are bright in every colour, then the new paint in that light."""
    P = np.asarray(photo.crop((*lo, lo[0] + size[0], lo[1] + size[1])), float) / 255; old_ = (np.asarray(warp(flat, corners, lo, size), float) / 255) ** 2.2; m = np.asarray(warp(Image.new('L', flat.size, 255), corners, lo, size), float)[..., None] / 255; g = lambda a: gaussian_filter(a, (60, 60, 0)); light = g(unfilm(P) * old_ * m) / (g(old_ * old_ * m) + 1e-5); grey = light.mean(2, keepdims=True); return film((light * .6 + grey * .4) * T ** 2.2)
def repaint(photo, k, what, corners, new, sigma=None, whole=False, onto=None):
    """Returns the cut-out of the photo with the new picture in it, and where it belongs."""
    c = np.array(corners); lo = np.floor(c.min(0) - 6).astype(int); size = (np.ceil(c.max(0) + 6) - lo).astype(int); P, gain, off = light(photo, old(k, what), c, lo, size, sigma or (34 if what == 'sign' else 26))
    T = np.asarray(warp(new, c, lo, size), float) / 255; m = np.asarray(warp(inner(k, what, .985 if whole else .94), c, lo, size, 1, Image.BILINEAR), float)[..., None] / 255; m = np.clip(gaussian_filter(m, (3, 3, 0)) * 2 - 1, 0, 1); grain = np.random.default_rng(1).normal(0, .006, T.shape[:2])[..., None]
    paint = relight(photo, old(k, what), c, lo, size, T) if whole and what == 'sign' else T * gain + off; under = P if onto is None else np.asarray(onto.crop((*lo, lo[0] + size[0], lo[1] + size[1])), float) / 255
    return Image.fromarray((np.clip(under * (1 - m) + (paint + grain) * m, 0, 1) * 255 + .5).astype('uint8')), lo, size

# ---- what the page shows ----
def percent(lo, size): return [round(100 * v, 4) for v in (lo[0] / 3456, lo[1] / 2234, size[0] / 3456, size[1] / 2234)]
def fives(c): lo = np.floor(np.array(c).min(0) - 6).astype(int); size = np.ceil((np.array(c).max(0) + 6 - lo) / 5).astype(int) * 5; return lo, size
def stack(ims, path, q=84): s = Image.new('RGB', (ims[0].width, sum(i.height for i in ims))); [s.paste(i, (0, n * ims[0].height)) for n, i in enumerate(ims)]; s.save(path, quality=q, optimize=True, subsampling=1)
def names(data, where):
    out = json.load(open(OUT + '/places.json')) if 'ONLY' in os.environ else {}
    for p in data['perks']:
        if os.environ.get('ONLY', p['id']) != p['id']: continue
        k = p['id']; flat = [old(k, 'sign')]; tags = []
        for n, o in enumerate(p['names'][1:]): seed(10 * n + 3); flat.append(sign(k, o['name'], o['line'], o.get('top', ''))); tags.append(poster(k, o['name']))
        stack([f.resize((480, 240), Image.LANCZOS) for f in flat], f'{OUT}/{k}_signs.jpg', 82); out[k] = {'shape': ', '.join(f'{50 + x * 50:.1f}% {50 - y * 100:.1f}%' for x, y in SHAPES[k])}
        for what, news in (('sign', flat[1:]), ('poster', tags)):
            for state, z in zip(('on', 'off'), PHOTO[k]):
                if not z: continue
                ph = Image.open(f'{REEL}/{z}.jpg').convert('RGB'); cuts = [repaint(ph, k, what, where[k][what], n) for n in news]; _, lo, size = cuts[0]; stack([c.resize((size[0] * 3 // 5, size[1] * 3 // 5), Image.LANCZOS) for c, _, _ in cuts], f'{OUT}/{k}_{what}_{state}.jpg'); out[k][what] = percent(lo, size)
        print(k, flush=True)
    json.dump(out, open(OUT + '/places.json', 'w'), indent=1)
BODY = dict(  # outlines of the machines in a photo 760 wide
    hairtrigger=[(301, 198), (304, 184), (316, 176), (500, 176), (513, 183), (518, 197), (512, 491), (305, 491)], ironhide=[(299, 178), (303, 174), (510, 174), (514, 178), (509, 491), (310, 491)], fleetfoot=[(302, 205), (306, 187), (317, 175), (331, 171), (482, 171), (497, 176), (506, 187), (509, 205), (502, 491), (311, 491)],
    quickhands=[(308, 225), (310, 205), (319, 188), (334, 175), (352, 170), (463, 170), (482, 175), (497, 188), (506, 205), (509, 225), (500, 491), (319, 491)], deadeye=[(312, 176), (318, 168), (494, 168), (501, 176), (493, 491), (323, 491)])
OWN = dict(hairtrigger=(20, 20, 34), ironhide=(2, 20, 34), fleetfoot=(42, 22, 36), quickhands=(125, 48, 62), deadeye=None)  # the hue of a machine and how far it strays
#            hue wanted, strength of colour, lightness; colours of the sign: ground, letters, second colour
PAINT = dict(molasses=(24, .72, .42, (58, 32, 16), (44, 24, 14), (222, 160, 62)), headachepowder=(206, .40, 1.0, (92, 138, 168), (24, 36, 60), (244, 238, 220)), doublevision=(178, .72, .70, (24, 104, 108), (30, 26, 24), (240, 150, 52)), heebiejeebies=(272, .62, 1.1, (72, 36, 104), (244, 232, 214), (232, 178, 74)),
    slipperyelm=(188, .62, 1.15, (24, 92, 100), (246, 238, 214), (238, 196, 120)), ducksinarow=(184, .40, 1.0, (134, 178, 178), (34, 42, 60), (246, 236, 208)), grasshopper=(82, .84, .86, (120, 158, 40), (28, 48, 24), (244, 238, 206)), bloodpressure=(6, .52, 1.35, (190, 92, 92), (252, 238, 220), (252, 214, 170)),
    nightcap=(222, .60, .50, (24, 34, 74), (240, 230, 204), (222, 172, 78)), fortywinks=(222, .60, 1.9, (20, 30, 58), (232, 226, 206), (92, 124, 178)))
WORDS = dict(molasses=('FOR HASTY PATIENTS', 'Pour in autumn,\ndrink at Easter'), headachepowder=('FOR SORE HEADS', 'Theirs, not yours.\nOne dose is plenty'), doublevision=('FOR LONELY PATIENTS', 'Do not mix.\nYou are mixed enough'), heebiejeebies=('FOR COLD NECKS', 'Do not turn round.\nYou will know'), slipperyelm=('FOR A SMOOTH EXIT', 'Not to be spilled\non stairs'), ducksinarow=('FOR STRAIGHT EYES', 'Wait for it.\nWait for it'), grasshopper=('FOR TIRED KNEES', 'Mind the ceiling'), bloodpressure=('FOR HEAVY HANDS', 'Press gently.\nOr do not'), nightcap=('FOR THE LAST ONE', 'One before bed.\nTheirs'), fortywinks=('FOR SHORT SIGHTS', 'Blink once.\nRepeat'))
def machine(photo, idea, base):
    """The same machine in another colour: only what has the machine's own colour, inside its outline."""
    hue, sat, val = PAINT[idea][:3]; was, near, far = OWN[base] or (None, 0, 0); m = Image.new('L', photo.size); ImageDraw.Draw(m).polygon([(x * Z, y * Z) for x, y in BODY[base]], fill=255); m = gaussian_filter(np.asarray(m, float) / 255, 2.5); a = np.asarray(photo, float) / 255; hi, lo = a.max(2), a.min(2); s = (hi - lo) / (hi + 1e-4); step = lambda x, u, v: np.clip((x - u) / (v - u), 0, 1) ** 2 * (3 - 2 * np.clip((x - u) / (v - u), 0, 1))
    d = hi - lo + 1e-6; r, g, b = np.moveaxis(a, 2, 0); h = np.where(hi == r, (g - b) / d % 6, np.where(hi == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    if was is None: w = m * (1 - step(hi, .30, .52)) * (1 - step(s, .5, .75)); h2, s2, v2 = np.full_like(h, hue), np.clip(.25 + s, 0, 1) * sat, hi * val
    else: off = np.abs((h - was + 180) % 360 - 180); w = m * (1 - step(off, near, far)) * step(s, .16, .42); h2, s2, v2 = (((h - was + 180) % 360 - 180) * .35 + hue) % 360, s * sat, hi * val
    if idea == 'doublevision': w = w * (np.arange(photo.width) < 1822)[None, :]
    v2 = np.where(v2 > .8, .8 + .2 * np.tanh((v2 - .8) / .2), v2); f = lambda n: v2 * (1 - s2 * np.clip(np.minimum((n + h2 / 60) % 6, 4 - (n + h2 / 60) % 6), 0, 1)); new = np.stack([f(5), f(3), f(1)], 2); w = w[..., None]
    return Image.fromarray((np.clip(a * (1 - w) + new * w, 0, 1) * 255 + .5).astype('uint8'))
def ideas(data, where):
    for n, i in enumerate(data['ideas']):
        if os.environ.get('ONLY', i['id']) != i['id']: continue
        k = i['base']; ph = Image.open(f'{REEL}/{PHOTO[k][0]}.jpg').convert('RGB'); col = PAINT[i['id']][3:]; out = machine(ph, i['id'], k); seed(77 + n)
        for what, new in (('sign', sign(k, i['name'], i['line'], i['top'], col)), ('poster', poster(k, i['name'], 7 + n, WORDS[i['id']], col))):
            cut, lo, _ = repaint(ph, k, what, where[k][what], new, whole=True, onto=out); out.paste(cut, tuple(int(v) for v in lo))
        out.crop((1160, 150, 2480, 2234)).resize((528, 834), Image.LANCZOS).save(f'{OUT}/{i["id"]}.jpg', quality=85, optimize=True, subsampling=1); print(i['id'], flush=True)
if __name__ == '__main__':
    data = json.load(open(HERE + '/data.json'))
    if 'align' in WHAT: align()
    where = json.load(open(HERE + '/corners.json'))
    if 'names' in WHAT: names(data, where)
    if 'ideas' in WHAT: ideas(data, where)
