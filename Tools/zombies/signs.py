"""Paints every sign of the zombies machines: our own brands, one 2K atlas plus stencils. Run with the venv python. Writes to Assets/Game/Zombies/Art/Signs and scratch .swarm/zmart."""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from shapes import *
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); OUT = ROOT + '/Assets/Game/Zombies/Art/Signs'; TMP = ROOT + '/.swarm/zmart'; os.makedirs(OUT, exist_ok=True); os.makedirs(TMP, exist_ok=True)
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from where import FONTS as FD
F = dict(slab='AlfaSlabOne-Regular', script='Yellowtail-Regular', deco='Righteous-Regular', lob='LobsterTwo-BoldItalic', anton='Anton-Regular', bebas='BebasNeue-Regular', type='SpecialElite-Regular', stencil='StardosStencil-Bold')
def font(k, s): return ImageFont.truetype(FD + F[k] + '.ttf', int(s))
random.seed(4); rng = np.random.default_rng(4)
def text(d, xy, s, k, size, fill, width=None, spacing=0, stroke=0, sf=None):
    f = font(k, size)
    if width:
        w = d.textlength(s, font=f) + spacing * (len(s) - 1)
        if w > width: size = size * width / w; f = font(k, size); spacing *= width / w
    if not spacing: d.text(xy, s, font=f, fill=fill, anchor='mm', stroke_width=stroke, stroke_fill=sf); return
    w = d.textlength(s, font=f) + spacing * (len(s) - 1); x = xy[0] - w / 2
    for c in s: d.text((x, xy[1]), c, font=f, fill=fill, anchor='lm'); x += d.textlength(c, font=f) + spacing
def noise(w, h, cell):
    a = rng.random((h // cell + 2, w // cell + 2)); return np.asarray(Image.fromarray((a * 255).astype('uint8')).resize((w, h), Image.BICUBIC), float) / 255
def age(im, amount=1.0):
    """Sixty winters: yellowed, dusty at the edges, flaked and scratched."""
    w, h = im.size; a = np.asarray(im.convert('RGB'), float) / 255; n = noise(w, h, 96) * .5 + noise(w, h, 24) * .3 + noise(w, h, 6) * .2
    a = a * (1 - .2 * amount * n[..., None]) * np.array([1, .97, .9]) ** amount; flake = np.clip((noise(w, h, 5) * .5 + noise(w, h, 60) * .7 - .98) * 9, 0, .85)[..., None] * amount; a = a * (1 - flake) + np.array([.2, .13, .09]) * flake
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im, 'RGBA')
    for _ in range(int(16 * amount)): x, y = random.random() * w, random.random() * h; L = random.uniform(10, 70); t = random.uniform(-.5, .5); d.line((x, y, x + L * math.cos(t), y + L * math.sin(t)), fill=(235, 225, 200, 60), width=1)
    return im
CREAM = (238, 224, 190); INK = (34, 26, 22)
C = dict(ironhide=((126, 22, 16), CREAM, (214, 160, 62)), quickhands=((18, 78, 52), (244, 236, 204), (226, 178, 70)), hairtrigger=((196, 92, 20), (40, 22, 14), CREAM), secondwind=((222, 226, 210), (24, 74, 112), (170, 40, 30)), fleetfoot=((232, 178, 36), (22, 36, 70), CREAM), deadeye=((30, 28, 28), (232, 222, 198), (168, 32, 24)))
def outline(k, w, h, scale): return [(w / 2 + x * w / 2 * scale, h / 2 - y * h * (1 - (1 - scale) * 1.9 / 1)) for x, y in SHAPES[k]]
def marquee(k):
    W, H = 2048, 1024; bg, fg, ac = C[k]; im = Image.new('RGB', (W, H), bg); d = ImageDraw.Draw(im)
    if k == 'fleetfoot':
        for i in range(6): y = 300 + i * 84; d.line((330 + i * 10, y, 640 - i * 30, y), fill=ac, width=18)
    if k == 'hairtrigger':
        for i in range(40): a = math.tau * i / 40; d.polygon([(W / 2, H / 2), (W / 2 + 1300 * math.cos(a), H / 2 + 1300 * math.sin(a)), (W / 2 + 1300 * math.cos(a + .078), H / 2 + 1300 * math.sin(a + .078))], fill=(214, 112, 34))
    if k == 'deadeye': # an iris in woodcut strokes, the name across it
        for i in range(96):
            a = math.tau * i / 96; r = 390 + 26 * (i % 3 == 0) - 22 * (i % 2)
            if abs(math.sin(a)) > .56: d.line((W / 2 + 262 * math.cos(a), H / 2 + 262 * math.sin(a), W / 2 + r * math.cos(a), H / 2 + r * math.sin(a)), fill=(150, 112, 62), width=9)
        d.ellipse((W / 2 - 262, H / 2 - 262, W / 2 + 262, H / 2 + 262), outline=(150, 112, 62), width=10); d.rectangle((W / 2 - 700, H / 2 - 178, W / 2 + 700, H / 2 + 158), fill=bg)
    for s, w, c in ((.955, 14, ac), (.915, 5, fg)): p = outline(k, W, H, s); d.line(p + p[:2], fill=c, width=w, joint='curve')
    m = W / 2
    if k == 'ironhide': text(d, (m, 500), 'IRONHIDE', 'slab', 330, INK, 1560); text(d, (m - 7, 490), 'IRONHIDE', 'slab', 330, fg, 1560); text(d, (m, 745), 'BLOOD & IRON TONIC', 'bebas', 130, ac, 1250, 16); text(d, (m, 262), 'DR. HALLAM\'S', 'bebas', 100, ac, None, 14)
    if k == 'quickhands': text(d, (m, 480), 'Quickhands', 'script', 420, (8, 40, 26), 1560); text(d, (m - 9, 468), 'Quickhands', 'script', 420, fg, 1560); text(d, (m, 755), 'NIMBLE NERVE SYRUP', 'bebas', 118, ac, 1050, 14); text(d, (m, 235), 'STEADY & SWIFT', 'bebas', 92, ac, None, 14)
    if k == 'hairtrigger': d.polygon([(330, 300), (1718, 300), (1800, 512), (1718, 690), (330, 690), (248, 512)], fill=ac); text(d, (m, 498), 'HAIR TRIGGER', 'deco', 300, fg, 1330); text(d, (m, 800), 'STRONG BLACK BITTERS', 'bebas', 116, ac, 1150, 14); text(d, (m, 200), 'WAKES THE NERVES', 'bebas', 98, ac, 1000, 14)
    if k == 'secondwind': text(d, (m, 470), 'Second Wind', 'lob', 360, fg, 1560); d.rectangle((560, 640, 1488, 650), fill=ac); text(d, (m, 740), 'REVIVING SALTS', 'bebas', 130, ac, 1050, 18); text(d, (m, 215), 'UP YOU GET!', 'bebas', 100, ac, None, 14)
    if k == 'fleetfoot':
        t = Image.new('RGBA', (W, H)); td = ImageDraw.Draw(t); text(td, (m, 520), 'FLEETFOOT', 'slab', 270, ac, 1240); text(td, (m - 8, 510), 'FLEETFOOT', 'slab', 270, fg, 1240); text(td, (m + 40, 740), 'LIVELY LEG LINIMENT', 'bebas', 122, fg, 1080, 12); t = t.transform((W, H), Image.AFFINE, (1, .28, -140, 0, 1, 0), Image.BICUBIC); im.paste(t, (90, -10), t)
    if k == 'deadeye': text(d, (m, 516), 'DEAD EYE', 'bebas', 400, fg, 1330, 40); d.rectangle((m - 330, 706, m + 330, 822), fill=ac); text(d, (m, 768), 'CLEAR SIGHT DROPS', 'bebas', 100, fg, 590, 6)
    return age(im.resize((1024, 512), Image.LANCZOS), .8)
def label(k):
    W, H = 512, 1024; bg, fg, ac = C[k]; paper = (226, 210, 172); im = Image.new('RGB', (W, H), paper); d = ImageDraw.Draw(im); ink = bg if k not in ('secondwind', 'fleetfoot') else fg
    d.rectangle((22, 22, W - 22, H - 22), outline=ink, width=8); d.rectangle((38, 38, W - 38, H - 38), outline=ink, width=2)
    copy = dict(ironhide=('IRONHIDE', 'FOR THICK SKIN\nAND STOUT BONES', 'Taken after meals\nand before trouble'), quickhands=('QUICKHANDS', 'FOR IDLE FINGERS', 'One spoon for work,\ntwo for a hurry'), hairtrigger=('HAIR TRIGGER', 'FOR DULL NERVES', 'Do not drive.\nDo not sit still'), secondwind=('SECOND WIND', 'FOR THE FALLEN', 'Hold under the nose\nof the departed'), fleetfoot=('FLEETFOOT', 'FOR LEADEN LEGS', 'Rub in briskly.\nStand well clear'), deadeye=('DEAD EYE', 'FOR WANDERING SIGHT', 'Two drops each.\nTry not to blink'))[k]
    text(d, (W / 2, 120), copy[0], 'slab', 80, ink, 410); d.multiline_text((W / 2, 225), copy[1], font=font('bebas', 48), fill=INK, anchor='mm', align='center')
    # a bottle, drawn like a woodcut
    x, y = W / 2, 520; b = [(x - 34, y - 200), (x + 34, y - 200), (x + 34, y - 120), (x + 84, y - 60), (x + 84, y + 190), (x - 84, y + 190), (x - 84, y - 60), (x - 34, y - 120)]; d.polygon(b, fill=ink); d.rectangle((x - 40, y - 236, x + 40, y - 200), fill=INK)
    for i in range(12): d.line((x - 70 + i * 4, y - 40, x - 70 + i * 4, y + 176 - i * 9), fill=paper, width=1)
    d.rectangle((x - 84, y + 10, x + 84, y + 120), fill=paper); text(d, (x, y + 66), 'No. ' + str(ORDER.index(k) + 1), 'slab', 52, ink)
    d.multiline_text((W / 2, 815), copy[2], font=font('type', 38), fill=INK, anchor='mm', align='center', spacing=10); text(d, (W / 2, 940), 'HALLAM & SONS  BLACKSTONE', 'bebas', 36, ink, 380, 3)
    return age(im.resize((256, 512), Image.LANCZOS), 1.1)
def plate(size, bg, fg, lines, k='bebas', border=True):
    w, h = size[0] * 2, size[1] * 2; im = Image.new('RGB', (w, h), bg); d = ImageDraw.Draw(im)
    if border: d.rectangle((14, 14, w - 14, h - 14), outline=fg, width=6)
    for s, y, sz, f in lines: text(d, (w / 2, y * h), s, f or k, sz, fg, w * .88, 6)
    return age(im.resize(size, Image.LANCZOS), 1)
atlas = Image.new('RGB', (S, S), (40, 36, 32))
for k in ORDER: atlas.paste(marquee(k), RECTS[k][:2]); atlas.paste(label(k), RECTS['label_' + k][:2])
sz = lambda n: (RECTS[n][2] - RECTS[n][0], RECTS[n][3] - RECTS[n][1])
atlas.paste(plate(sz('rules'), (214, 204, 176), INK, [('ONE BOTTLE PER PATIENT', .2, 88, None), ('INSERT PAYMENT', .43, 62, None), ('PULL LEVER FIRMLY', .62, 62, None), ('NO REFUNDS TO THE DECEASED', .83, 50, 'type')]), RECTS['rules'][:2])
atlas.paste(plate(sz('breaker'), (150, 26, 18), CREAM, [('MAIN BREAKER', .38, 130, 'slab'), ('STAFF ONLY   600 VOLTS', .76, 66, None)]), RECTS['breaker'][:2])
atlas.paste(plate(sz('forge'), (24, 26, 25), (206, 168, 92), [('THE FORGE', .4, 150, 'slab'), ('BLACKSTONE ENGINEERING WORKS  1951', .8, 54, None)]), RECTS['forge'][:2])
atlas.save(OUT + '/T_ZmSigns_BC.jpg', quality=93); atlas.save(TMP + '/signs.png')
def stencil(name, size, items):
    im = Image.new('L', size, 0); d = ImageDraw.Draw(im)
    for x, y, s, k, px, w in items: text(d, (x, y), s, k, px, 255, w, 6)
    a = np.asarray(im, float) / 255; n = noise(*size, 5) * .6 + noise(*size, 30) * .5; Image.fromarray((a * np.clip((.86 - n) * 6, 0, 1) * 255).astype('uint8')).save(f'{TMP}/{name}.png')
stencil('st_crate', (1024, 384), [(512, 120, 'ORDNANCE', 'stencil', 190, 900), (512, 250, 'CONTENTS UNKNOWN', 'stencil', 92, 860), (512, 335, 'LOT 47-B   DO NOT TUMBLE', 'stencil', 50, 700)])
stencil('st_ammo', (512, 384), [(256, 110, 'CAL .30', 'stencil', 120, 460), (256, 230, 'ALL TYPES', 'stencil', 84, 440), (256, 320, 'FULL', 'stencil', 84, 300)])
stencil('st_coin', (512, 512), [(256, 262, '2X', 'slab', 270, 420)]); stencil('st_tag', (512, 512), [(256, 200, '10', 'slab', 260, 420), (256, 400, 'ALL MUST GO', 'bebas', 100, 440)])
print('signs ok')
