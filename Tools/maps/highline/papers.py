"""Everything there is to read on HIGHLINE that is a board or a sheet of paper, on one picture: signs over the doors, plans, notices, the whiteboard.
   $VENV/python Tools/maps/highline/papers.py   -> Assets/Game/Maps/Highline/Textures/{T_Papers_BC.jpg,papers.txt}   (papers.txt: name x y w h in pixels of 2048)"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'drydock'))
from weather import *
TX = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')) + '/Assets/Game/Maps/Highline/Textures'
BOLD, MED, WIDE, HAND = 'BarlowCondensed-Bold.ttf', 'BarlowCondensed-Medium.ttf', 'SairaCondensed-Bold.ttf', next((f for f in ('Yellowtail-Regular.ttf',) if os.path.exists(FONTS + f)), 'BarlowCondensed-Medium.ttf')
if not os.path.exists(FONTS + MED): MED = BOLD
sheet = np.full((2048, 2048, 3), .5, np.float32); cells = {}; WHITE, INK, ORANGE, NAVY, GREEN, YEL, RED, BLK = (236, 234, 226), (38, 52, 84), (222, 140, 52), (22, 34, 48), (28, 104, 70), (214, 164, 26), (150, 30, 24), (22, 22, 22)
def put(n, x, y, w, h, bg, draw, kind='board', seed=1):
    r = np.random.default_rng(seed); im = Image.new('RGB', (w, h), bg); draw(ImageDraw.Draw(im), im); c = np.asarray(im, np.float32) / 255; k = fbm(h, w, 110, r, 5)[..., None]; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    if kind == 'board':
        e = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)); chip = np.clip((fbm(h, w, 22, r, 4) * .55 + np.exp(-e / 7) * .42 - .66) / .06, 0, 1)[..., None]; c = c * (.80 + .26 * k); c = c * (1 - chip) + np.array((.33, .20, .12)) * chip
        run = np.clip(fbm(1, w, 14, r, 3)[0] - .62, 0, 1)[None, :, None] * np.linspace(1, .2, h)[:, None, None]; c = c * (1 - 1.3 * np.clip(run, 0, .4))
    else:
        c = c * (np.array((1, .975, .92)) * (.86 + .14 * k)); fold = np.zeros((h, w), np.float32)
        if kind == 'plan': [np.maximum(fold, np.exp(-((xx - w * f) / 2.2) ** 2), out=fold) for f in (.25, .5, .75)]; np.maximum(fold, np.exp(-((yy - h * .5) / 2.2) ** 2), out=fold)
        c = c * (1 - .16 * fold[..., None]); dirt = np.clip(fbm(h, w, 60, r, 5) - .62, 0, 1)[..., None] * .5; c = c * (1 - np.clip(dirt, 0, .2) * np.array((.5, .62, .8)))
    sheet[y:y + h, x:x + w] = np.clip(c, 0, 1); cells[n] = (x, y, w, h)
def T(im, t, x, y, px, col, font=BOLD, mid=True, room=None):
    g = text(t, px, font, px * .02); room = room or (2 * min(x, im.width - x) - 24 if mid else im.width - x - 12)
    if g.width > room: g = g.resize((int(room), max(1, int(g.height * room / g.width))), Image.LANCZOS)
    im.paste(Image.new('RGB', g.size, col), (int(x - (g.width / 2 if mid else 0)), int(y)), g)
def title(d, im, a, b, c):
    w, h = im.size; d.rectangle((12, 12, w - 13, h - 13), outline=INK, width=3); d.rectangle((w - 292, h - 152, w - 13, h - 13), outline=INK, width=3, fill=(250, 250, 246)); d.line((w - 292, h - 96, w - 13, h - 96), fill=INK, width=2); T(im, 'HALDEN ROWE', w - 280, h - 148, 50, INK, WIDE, False, 256); T(im, a, w - 280, h - 92, 34, INK, BOLD, False, 256); T(im, b, w - 280, h - 58, 26, INK, MED, False, 180); T(im, c, w - 84, h - 60, 34, RED, BOLD, False, 60)
def plan_a(d, im):  # the map itself, 72 x 36 m at 13.6 px a metre
    k = 13.6; X = lambda x: 512 + x * k; Y = lambda z: 292 - z * k; box = lambda x0, z0, x1, z1, **a: d.rectangle((X(min(x0, x1)), Y(max(z0, z1)), X(max(x0, x1)), Y(min(z0, z1))), **a)
    for s in (-1, 1):
        box(s * 13, -16, s * 34.2, 16, outline=INK, width=5); box(s * 18.5, -4.5, s * 24, 4.5, outline=INK, width=5, fill=(196, 206, 222)); d.line((X(s * 18.5), Y(-4.5), X(s * 24), Y(4.5)), fill=INK, width=2); d.line((X(s * 18.5), Y(4.5), X(s * 24), Y(-4.5)), fill=INK, width=2)
        for z0, z1 in ((-16, -11), (-9, 2.4), (4.2, 10), (12, 16)): d.line((X(s * 26.5), Y(z0), X(s * 26.5), Y(z1)), fill=INK, width=6)
        for x in (13.7, 19.6, 25.8): [box(s * x - .35, z - .35, s * x + .35, z + .35, fill=INK) for z in (-15.5, 8.6, 15.5)]; d.line((X(s * x), Y(18.6), X(s * x), Y(-18.2)), fill=(150, 160, 184), width=1); d.ellipse((X(s * x) - 13, Y(18.6) - 26, X(s * x) + 13, Y(18.6)), outline=INK, width=2)
        for x0, x1, z in ((16, 21.5, 5.8), (16, 21.5, -5.8), (26.7, 32, 14.6), (26.7, 32, -14.6)): [d.line((X(s * (x0 + (x1 - x0) * i / 9)), Y(z - .8), X(s * (x0 + (x1 - x0) * i / 9)), Y(z + .8)), fill=INK, width=2) for i in range(10)]
        T(im, 'SITE OFFICE' if s < 0 else 'STORES', X(s * 30.4), Y(1.6), 26, RED, BOLD, True, 88); T(im, ('WEST' if s < 0 else 'EAST') + ' TOWER', X(s * 20.6), Y(-9.6), 34, INK, WIDE, True, 150)
    box(-8, -6, 8, 6, outline=INK, width=4); box(-13, 10.4, 13, 12.8, outline=INK, width=3); box(-13, -13.6, 13, -11.2, outline=INK, width=3); d.ellipse((X(0) - 14, Y(0) - 14, X(0) + 14, Y(0) + 14), outline=RED, width=4); [d.line((X(-13 + i * 1.3), Y(10.4 if i % 2 else 12.8), X(-11.7 + i * 1.3), Y(12.8 if i % 2 else 10.4)), fill=INK, width=2) for i in range(20)]; T(im, 'BRIDGE +4', X(0), Y(15), 26, INK); T(im, 'SOUTH WALK', X(0), Y(-14.2), 26, INK)
    d.arc((X(-4), Y(-1), X(9), Y(-12)), 200, 330, fill=RED, width=5); T(im, 'Pour 2', X(3), Y(-6.6), 34, RED, HAND); title(d, im, 'LEVEL 38  GENERAL PLAN', '1:100   MERIDIAN TOWERS', 'C7')
def plan_b(d, im):
    for i in range(22): y = 60 + i * 27; [d.line((x, y, x + 210, y), fill=INK, width=2) for x in (70, 560)]; T(im, str(52 - i), 40, y - 11, 20, INK, MED)
    for x in (70, 560): [d.line((x + j * 30, 60, x + j * 30, 640), fill=(120, 132, 164), width=1) for j in range(8)]; d.rectangle((x, 60, x + 210, 640), outline=INK, width=5)
    for y in (330, 438): d.rectangle((280, y, 560, y + 24), outline=INK, width=4); [d.line((280 + i * 28, y + (24 if i % 2 else 0), 308 + i * 28, y + (0 if i % 2 else 24)), fill=INK, width=2) for i in range(10)]
    d.line((420, 30, 420, 640), fill=RED, width=5); d.line((300, 44, 700, 44), fill=RED, width=4); d.line((420, 16, 700, 44), fill=RED, width=2); [d.line((800, 120 + i * 58, 990, 120 + i * 58), fill=(120, 132, 164), width=2) for i in range(7)]; T(im, 'NOTES', 800, 70, 40, INK, BOLD, False); [T(im, t, 800, 128 + i * 58, 32, INK, MED, False) for i, t in enumerate(('CORE AHEAD OF SLAB: 3', 'PROPS STAY 14 DAYS', 'WIND LIMIT 38 KM/H', 'CLOSE BRIDGE GAP: WK 52', 'GLASS FROM LEVEL 36', 'NETS BOTH SIDES'))]; title(d, im, 'ELEVATION NORTH', '1:250   MERIDIAN TOWERS', 'B2')
def gantt(d, im):
    d.rectangle((0, 0, 767, 56), fill=NAVY); T(im, 'PROGRAMME  LEVELS 36 - 40', 16, 11, 46, WHITE, WIDE, False); r = np.random.default_rng(3); cols = ((52, 96, 160), (222, 140, 52), (70, 134, 90), (160, 52, 44)); [d.line((230 + i * 42, 56, 230 + i * 42, 511), fill=(190, 190, 186), width=1) for i in range(13)]; x = 236
    for i, t in enumerate(('CORE CLIMB', 'TABLE FORMS', 'REBAR', 'POUR', 'STRIP + PROPS', 'BLOCKWORK 37', 'BLOCKWORK 38', 'GLAZING', 'SERVICES', 'BRIDGE STEEL', 'WELDING HUNG DECK', 'HOIST SERVICE')): y = 66 + i * 37; T(im, t, 12, y, 28, INK, MED, False, 206); w = int(r.integers(60, 190)); d.rectangle((x, y + 3, min(x + w, 756), y + 25), fill=cols[i % 4]); d.line((0, y + 32, 767, y + 32), fill=(200, 200, 196), width=1); x = min(236 + int(i * 36 + r.integers(-30, 30)), 640)
    d.line((520, 56, 520, 511), fill=RED, width=4)
def white(d, im):
    d.rectangle((0, 0, 639, 479), outline=(120, 124, 128), width=12); T(im, 'Today', 34, 22, 62, (20, 60, 150), HAND, False)
    for i, (t, c) in enumerate((('Blockwork 37, two lads short', BLK), ('Brackets hung deck: one left!', RED), ('Glass Tuesday 07:30', BLK), ('Nets west: check the knots', BLK), ('Hoist down 18:30 sharp', (20, 60, 150)))): T(im, t, 40, 118 + i * 62, 46, c, HAND, False, 560); i in (0, 3) and d.line((34, 146 + i * 62, 560, 140 + i * 62), fill=(30, 120, 70), width=5)
    T(im, 'Days without accident: 112', 40, 428, 40, (30, 120, 70), HAND, False, 540)
def note(head, col, lines, hand=None):
    def f(d, im):
        d.rectangle((0, 0, 255, 54), fill=col); T(im, head, 128, 12, 40, WHITE, WIDE); y = 70
        for t in lines: T(im, t, 16, y, 25, INK, MED, False) if t else d.line((16, y + 14, 240, y + 14), fill=(150, 156, 170), width=1); y += 28
        if hand: T(im, hand, 128, 300, 44, (20, 50, 150), HAND)
    return f
def big(t, sub=None): return lambda d, im: (d.rectangle((0, 170, 1023, 191), fill=ORANGE), T(im, t, 40, 30, 158, WHITE, WIDE, False, 640), T(im, sub, 716, 38, 44, ORANGE, BOLD, False, 290), T(im, 'HALDEN ROWE', 716, 92, 40, WHITE, MED, False, 290))
def letter(t, word): return lambda d, im: (d.rectangle((9, 9, 246, 246), outline=BLK, width=7), T(im, t, 128, 26, 206, BLK, WIDE), T(im, word, 128, 192, 44, BLK, BOLD, True, 210))
def level(t, up):
    def f(d, im): T(im, t, 92, 28, 190, WHITE, WIDE, True, 150); y0, y1 = (206, 60) if up else (60, 206); d.line((206, y0, 206, y1), fill=WHITE, width=18); e = 44 if up else -44; d.polygon([(206, y1 - e * .55), (172, y1 + e * .6), (240, y1 + e * .6)], fill=WHITE); d.rectangle((9, 9, 246, 246), outline=WHITE, width=5)
    return f
def door(t, sub): return lambda d, im: (T(im, t, 150, 24, 104, WHITE, WIDE, False, 330), T(im, sub, 500, 36, 54, ORANGE, BOLD, False, 256), d.line((76, 102, 76, 50), fill=WHITE, width=16), d.polygon([(76, 16), (40, 62), (112, 62)], fill=WHITE))
def hot(d, im): T(im, 'HOT WORK', 256, 30, 132, WHITE, WIDE); T(im, 'SCREENS SHUT   FIRE WATCH 60 MIN', 256, 160, 46, WHITE); d.rectangle((8, 8, 503, 247), outline=WHITE, width=5)
def hoist(d, im): T(im, 'HOIST', 170, 28, 128, BLK, WIDE, True, 290); T(im, 'WAIT BEHIND THE LINE', 256, 146, 60, BLK); T(im, 'LAST CAR 18:30', 420, 40, 60, BLK, BOLD, True, 150); d.rectangle((8, 8, 503, 247), outline=BLK, width=6)
def ppe(d, im): T(im, 'HATS AND VESTS', 256, 26, 104, WHITE, WIDE); T(im, 'BEYOND THIS WALL. NO EXCEPTIONS.', 256, 132, 52, WHITE); T(im, 'HANG THEM BACK AT NIGHT', 256, 192, 38, WHITE, MED)
P = (243, 242, 236); put('PlanA', 0, 0, 1024, 724, P, plan_a, 'plan', 1); put('PlanB', 1024, 0, 1024, 724, P, plan_b, 'plan', 2); put('Program', 0, 724, 768, 512, P, gantt, 'paper', 3); put('White', 768, 724, 640, 480, (240, 242, 243), white, 'paper', 4); put('HotWork', 1408, 724, 512, 256, RED, hot, seed=5); put('Hoist', 1408, 980, 512, 256, YEL, hoist, seed=6); put('Blank', 1960, 724, 64, 64, (170, 172, 172), lambda d, im: None, 'paper', 7)
for i, (n, w, a) in enumerate((('M8', 'M8 - M16', 1), ('CableL', 'CABLE', 1), ('PpeL', 'GLOVES', 1), ('SealL', 'SEALANT', 1), ('BladeL', 'BLADES', 1))): put(n, 1924, 800 + i * 40, 120, 34, P, lambda d, im, w=w: T(im, w, 60, -1, 32, BLK), 'paper', 20 + i)
for i, (n, a) in enumerate((('Note1', note('DELIVERY', (52, 96, 160), ('6 PALLETS BLOCK 200', '2 PALLETS MORTAR', '40 SHEETS PLY 22', '', 'GOODS SEEN BY', ''), 'M. Oduya')), ('Note2', note('INSPECTION', GREEN, ('SCAFFOLD SOUTH WALK', 'TIES       OK', 'BOARDS     OK', 'TOE BOARDS  2 LOOSE', '', 'NEXT: FRIDAY'), 'fixed. T.')), ('Note3', note('CITY POST', BLK, ('TOWERS TO MEET', 'BEFORE NEW YEAR', '', '', '', '', '', ''))), ('Note4', note('WIND', (160, 52, 44), ('MON  22 KM/H', 'TUE  31 KM/H', 'WED  44  NO LIFTS', 'THU  26 KM/H', 'FRI  18 KM/H', ''), 'nets!')), ('Note5', note('CRANE', ORANGE, ('07:00  REBAR WEST', '08:30  FORMS EAST', '10:00  GLASS', '13:00  STEEL BRIDGE', '15:30  SKIPS', ''))))): put(n, i * 256, 1236, 256, 362, P, a, 'paper', 30 + i)
put('DoorN', 1280, 1236, 768, 120, NAVY, door('NORTH AISLE', 'STAIR UP 39'), seed=41); put('DoorM', 1280, 1356, 768, 120, NAVY, door('LIFT CORE', 'TO THE DECK'), seed=42); put('DoorS', 1280, 1476, 768, 120, NAVY, door('SOUTH AISLE', 'SOUTH WALK'), seed=43)
for i, (n, bg, a) in enumerate((('N', YEL, letter('N', 'NORTH')), ('M', YEL, letter('M', 'CORE')), ('S', YEL, letter('S', 'SOUTH')), ('Up39', GREEN, level('39', True)), ('Down37', GREEN, level('37', False)))): put(n, i * 256, 1598, 256, 256, bg, a, seed=50 + i)
put('Gear', 1280, 1598, 512, 256, (32, 66, 104), ppe, seed=56); put('Up38', 1792, 1598, 256, 256, GREEN, level('38', True), seed=57); put('Office', 0, 1854, 1024, 192, NAVY, big('SITE OFFICE', 'KNOCK FIRST'), seed=58); put('Stores', 1024, 1854, 1024, 192, NAVY, big('STORES', 'SIGN FOR IT'), seed=59)
Image.fromarray((sheet * 255 + .5).astype(np.uint8)).save(TX + '/T_Papers_BC.jpg', quality=92); open(TX + '/papers.txt', 'w').write(''.join(f'{n} {" ".join(map(str, c))}\n' for n, c in cells.items())); print('ok', len(cells), 'papers')
