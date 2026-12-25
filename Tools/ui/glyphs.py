"""The pictograms, one function each, drawn on a 0..100 grid. Used flat in the HUD and as relief on medals and emblems."""
import math, os
from draw import Ink
FONT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets/Game/UI/Fonts/HS-Numerals.ttf')

# ---------- parts
def cartridge(i, x, y, h, w=None):
    """A rifle round standing on its base at (x, y)."""
    w = w or h * 0.24; n = w * 0.58
    i.rect(x - w / 2, y - h * 0.045, x + w / 2, y); i.rect(x - w * 0.42, y - h * 0.075, x + w * 0.42, y - h * 0.03)
    i.poly([(x - w / 2, y - h * 0.065), (x + w / 2, y - h * 0.065), (x + w * 0.46, y - h * 0.56), (x + n / 2, y - h * 0.65), (x + n / 2, y - h * 0.72), (x - n / 2, y - h * 0.72), (x - n / 2, y - h * 0.65), (x - w * 0.46, y - h * 0.56)])
    a, b = y - h * 0.75, y - h; i.path(f'M{x-n/2} {a} C{x-n/2} {a-h*.12} {x-n*.16} {b+h*.02} {x} {b} C{x+n*.16} {b+h*.02} {x+n/2} {a-h*.12} {x+n/2} {a} Z')
def bullet(i, x, y, l, w):
    """A bullet in flight, nose at (x, y), pointing right."""
    i.path(f'M{x-l} {y-w/2} H{x-l*.45} C{x-l*.2} {y-w/2} {x-l*.06} {y-w*.18} {x} {y} C{x-l*.06} {y+w*.18} {x-l*.2} {y+w/2} {x-l*.45} {y+w/2} H{x-l} Z')
def skull(i, cx, cy, s):
    with i.move(cx - 50, cy - 50), i.scale(s / 100):
        i.path('M50 6 C22 6 8 25 8 47 C8 60 14 67 22 71 L24 86 C24 91 27 94 32 94 H68 C73 94 76 91 76 86 L78 71 C86 67 92 60 92 47 C92 25 78 6 50 6 Z')
        with i.cut():
            i.path('M20 50 C20 41 27 38 34 39 C42 40 45 46 44 53 C43 61 36 64 30 63 C23 62 20 57 20 50 Z'); i.path('M80 50 C80 41 73 38 66 39 C58 40 55 46 56 53 C57 61 64 64 70 63 C77 62 80 57 80 50 Z')
            i.path('M50 60 L56 73 H44 Z'); [i.rect(x - 2, 80, x + 2, 96) for x in (36, 45.3, 54.6, 64)]
def ticks(i, cx, cy, r0, r1, w, n=4, off=0):
    for k in range(n):
        with i.rot(off + 360 / n * k, cx, cy): i.rect(cx - w / 2, cy - r1, cx + w / 2, cy - r0)
def burst(i, cx, cy, r0, r1, n=9, seed=3):
    import random; R = random.Random(seed); pts = []
    for k in range(n * 2):
        a = math.pi * k / n; r = (r1 * R.uniform(0.82, 1.0)) if k % 2 == 0 else r0; pts.append((cx + r * math.sin(a), cy - r * math.cos(a)))
    i.poly(pts)
def rifle(i, x, y, l, t=5):
    """Side view of a scoped bolt rifle, muzzle right, bore line at y, l long."""
    k = l / 100
    with i.move(x, y), i.scale(k, 0, 0):
        i.rect(40, -1.5, 100, 1.5); i.rect(94, -2.6, 100, 2.6); i.poly([(30, -3), (62, -3), (62, 3), (30, 3.5)])
        i.path('M0 0 L4 -2 L26 -3 H62 V4 L40 5 L36 5 L30 14 H24 L26 5 C18 6 12 9 2 13 Z'); i.rect(30, -11, 58, -7.5, 1.7); i.rect(27, -12.2, 34, -6.3, 1.5); i.rect(52, -12.8, 62, -5.8, 1.5); i.rect(38, -8, 41, -2); i.rect(50, -8, 53, -2)
def flagpole(i, x, y, s):
    i.rect(x, y, x + 5 * s, y + 80 * s); i.path(f'M{x+5*s} {y+2*s} C{x+20*s} {y-6*s} {x+32*s} {y+14*s} {x+52*s} {y+4*s} V{y+38*s} C{x+32*s} {y+48*s} {x+20*s} {y+28*s} {x+5*s} {y+36*s} Z')

# ---------- kill feed
def headshot(i):
    skull(i, 50, 50, 50); i.ring(50, 50, 37, 6); ticks(i, 50, 50, 31, 49, 7)
def knife(i):
    with i.rot(-40):
        i.path('M36 40 H78 C88 41 95 46 99 52 L86 58 H36 Z'); i.rect(29, 33, 36, 65, 2); i.path('M30 42 H10 C5 42 2 45 2 49.5 C2 54 5 57 10 57 H30 Z')
        with i.cut(): i.poly([(44, 45), (74, 45), (71, 48.5), (44, 48.5)]); [i.rect(x, 40, x + 2.6, 60) for x in (12, 18, 24)]
def explosion(i): burst(i, 50, 50, 22, 48, 9); i.v = 0; burst(i, 50, 50, 8, 18, 7, 5); i.v = 255
def death(i): skull(i, 50, 50, 88)
def fire(i): i.path('M52 4 C56 22 78 32 78 60 C78 80 66 95 50 95 C34 95 22 81 22 63 C22 50 30 43 34 31 C40 36 42 41 42 47 C49 38 54 24 52 4 Z'); i.v = 0; i.path('M50 90 C41 90 36 83 36 75 C36 66 45 62 48 51 C56 58 64 65 64 76 C64 84 58 90 50 90 Z'); i.v = 255

# ---------- equipment
def frag(i):
    i.path('M50 34 C31 34 22 48 22 63 C22 82 34 96 50 96 C66 96 78 82 78 63 C78 48 69 34 50 34 Z'); i.rect(40, 18, 60, 36, 2)
    with i.cut(): i.line([(24, 56), (76, 56)], 3.6, 'butt'); i.line([(24, 74), (76, 74)], 3.6, 'butt'); i.path('M39 38 C34 55 34 76 39 95 L42.6 95 C37.6 76 37.6 55 42.6 38 Z'); i.path('M61 38 C66 55 66 76 61 95 L57.4 95 C62.4 76 62.4 55 57.4 38 Z')
    i.rect(38, 12, 63, 21, 2); i.line([(60, 16), (76, 24), (86, 44), (87, 62)], 6.5); i.ring(26, 18, 10, 4.6)
def sticky(i):
    with i.rot(24): i.rect(31, 22, 69, 92, 10); i.rect(38, 10, 62, 24, 3)
    with i.rot(24), i.cut(): i.rect(28, 38, 72, 42); i.rect(28, 74, 72, 78); i.ellipse(50, 58, 8.5)
    with i.rot(24): i.ellipse(50, 58, 4.4)
def flash(i):
    i.rect(33, 32, 67, 96, 3); i.rect(40, 16, 60, 33, 2); i.rect(37, 10, 64, 20, 2)
    with i.cut(): [i.ellipse(x, y, 5.2) for x in (43, 57) for y in (46, 64, 82)]
    i.line([(62, 14), (76, 21), (83, 38), (83, 60)], 6.5); i.ring(25, 17, 10, 4.6)
def smoke(i):
    i.rect(16, 46, 48, 96, 3); i.rect(22, 34, 42, 48, 2)
    with i.cut(): i.rect(12, 60, 52, 65); i.rect(12, 80, 52, 85)
    for x, y, r in ((58, 30, 15), (75, 22, 13), (84, 38, 12), (71, 41, 14), (45, 22, 10)): i.ellipse(x, y, r)

# ---------- stance
def stand(i):
    i.ellipse(43, 13, 8.5); i.path('M33 26 C33 23 36 22 39 22 H48 C52 22 54 24 54 28 L52 56 H35 Z'); i.taper([(40, 55), (37, 74), (32, 95)], [11, 9.5, 8]); i.taper([(48, 55), (54, 74), (54, 95)], [11, 9.5, 8]); i.taper([(47, 28), (60, 37), (70, 31)], [8, 7, 6]); i.rect(46, 25, 94, 30.5); i.poly([(36, 27), (48, 25), (48, 31), (40, 35)])
def crouch(i):
    i.ellipse(42, 33, 8.5); i.path('M32 46 C32 43 35 42 38 42 H47 C51 42 53 44 52 48 L48 72 H31 Z'); i.taper([(43, 70), (62, 68), (61, 95)], [12, 10, 8]); i.taper([(37, 70), (40, 90), (18, 94)], [12, 10, 8]); i.taper([(46, 48), (58, 57), (68, 51)], [8, 7, 6]); i.rect(45, 45, 94, 50.5); i.poly([(35, 47), (47, 45), (47, 51), (39, 55)])
def prone(i):
    i.ellipse(56, 58, 8.5); i.taper([(48, 71), (24, 82)], [15, 12]); i.taper([(26, 83), (4, 88)], [11, 8]); i.taper([(49, 72), (62, 82), (72, 71)], [9, 7, 6]); i.rect(56, 65, 99, 70.5); i.poly([(50, 66), (60, 65), (60, 71), (53, 75)])
def slide(i):
    i.ellipse(35, 34, 8.5); i.taper([(35, 50), (45, 76)], [15, 14]); i.taper([(46, 80), (68, 84), (93, 85)], [12, 10, 7]); i.taper([(46, 78), (64, 64), (73, 85)], [12, 9.5, 7]); i.taper([(37, 49), (50, 58), (60, 52)], [8, 7, 6]); i.rect(39, 46, 86, 51.5); [i.rect(a, y, b, y + 4.5) for a, b, y in ((3, 24, 58), (9, 28, 70), (3, 32, 82))]

# ---------- streaks
def recon(i):
    i.path('M50 6 C54 6 56 11 56 19 V80 L53 90 H47 L44 80 V19 C44 11 46 6 50 6 Z'); i.poly([(48, 39), (98, 46), (98, 52), (48, 53)]); i.poly([(52, 39), (2, 46), (2, 52), (52, 53)]); i.poly([(50, 76), (73, 91), (73, 96), (50, 88)]); i.poly([(50, 76), (27, 91), (27, 96), (50, 88)])
def mortar(i):
    with i.rot(38):
        i.path('M50 98 C40 90 34 76 34 63 C34 52 41 44 45 38 V26 H55 V38 C59 44 66 52 66 63 C66 76 60 90 50 98 Z'); i.path('M45 30 L33 20 V4 H40 L45 10 Z'); i.path('M55 30 L67 20 V4 H60 L55 10 Z'); i.rect(47.5, 4, 52.5, 30)
        with i.cut(): i.rect(30, 60, 70, 64)
def gunship(i):
    i.path('M2 58 C3 53 9 50 15 49 L20 42 L31 41 L34 35 C40 33 47 34 51 39 L58 43 L93 41 L97 27 H101 L100 47 L62 57 C56 64 47 67 36 67 H16 C7 67 1 64 2 58 Z'); i.rect(41, 24, 46, 37); i.rect(4, 20.5, 84, 25.5, 2)
    with i.cut(): i.path('M13 53 L22 45.5 H30 V53 Z'); i.path('M34 51 V42 L38 38.5 H45 V51 Z')
    i.poly([(40, 56), (64, 56), (60, 62), (42, 62)]); i.rect(34, 64, 66, 72, 3.5); i.line([(8, 66), (6, 74), (0, 76)], 4); i.line([(96, 20), (102, 42)], 2.6)
    with i.cut(): i.rect(40, 61, 60, 63.4)
def nuke(i):
    i.ellipse(50, 50, 9)
    for a in (0, 120, 240): i.arc(50, 50, 30.5, a - 120, a - 60, 33)

# ---------- multiplayer perks
def swift(i):
    i.ellipse(64, 13, 8.5); i.taper([(58, 28), (46, 53)], [15, 13]); i.taper([(47, 54), (67, 63), (61, 88)], [12, 10, 7.5]); i.taper([(45, 54), (34, 76), (12, 75)], [12, 9.5, 7.5]); i.taper([(58, 27), (72, 42), (87, 33)], [8, 7, 6]); i.taper([(55, 27), (37, 32), (30, 48)], [8, 7, 6]); i.rect(4, 36, 22, 40.5); i.rect(9, 52, 26, 56.5)
def sleight(i):
    i.path('M42 6 H78 V14 H75 C75 44 78 66 88 86 L54 96 C44 72 41 44 43 14 H42 Z')
    with i.cut(): i.path('M43 24 L75 22 V26 L43 28 Z'); i.path('M45 44 L76 40 L77 44 L46 48 Z')
    for x in (4, 20): i.poly([(x, 30), (x + 8, 30), (x + 22, 50), (x + 8, 70), (x, 70), (x + 14, 50)])
def steady(i):
    i.ring(50, 50, 38, 6); i.rect(2, 46.5, 34, 53.5); i.rect(66, 46.5, 98, 53.5); i.rect(46.5, 66, 53.5, 98); i.rect(34, 49, 66, 51); i.rect(49, 14, 51, 66); i.ellipse(50, 50, 4.5)
def padded(i):
    i.path('M26 6 H38 C39 18 61 18 62 6 H74 L80 34 C88 40 88 48 88 52 V94 H12 V52 C12 48 12 40 20 34 Z')
    with i.cut(): i.rect(12, 56, 88, 60); i.rect(34, 60, 38, 94); i.rect(62, 60, 66, 94); i.rect(34, 34, 66, 38); i.rect(34, 44, 66, 48)
def ghost(i):
    for r in (22, 44, 66): i.arc(18, 82, r, -90, 0, 9)
    i.ellipse(18, 82, 8)
    with i.cut(): i.line([(10, 10), (92, 92)], 19)
    i.line([(12, 12), (90, 90)], 8)
def scavenger(i):
    for x in (18, 38, 58): cartridge(i, x, 78, 66, 15)
    i.rect(6, 62, 70, 94, 3)
    with i.cut(): i.rect(6, 71, 70, 74.5)
    i.rect(82, 26, 90, 58); i.rect(70, 38, 102, 46)

# ---------- attachments: gear_ and the id in Core/Gear.cs
def gear_dot(i): i.ring(50, 40, 31, 8.5); i.ellipse(50, 40, 7.5); i.rect(38, 70, 62, 82); i.rect(20, 80, 80, 92, 2.5)
def gear_holo(i):
    i.rect(14, 5, 86, 68, 9); i.v = 0; i.rect(23.5, 14.5, 76.5, 57, 3); i.v = 255; i.ring(50, 36, 14, 5); i.ellipse(50, 36, 4.6); i.rect(14, 60, 86, 82, 4); i.rect(30, 80, 70, 95, 2)
    with i.cut(): i.rect(14, 80.5, 86, 84)
def gear_3x(i):
    i.rect(2, 26, 30, 66, 4); i.rect(28, 34, 74, 58); i.rect(72, 29, 98, 63, 4); i.rect(43, 18, 59, 36, 2); i.rect(32, 56, 42, 76); i.rect(60, 56, 70, 76); i.rect(22, 74, 80, 85, 2)
    with i.cut(): i.rect(23, 26, 26.5, 66); i.rect(79, 29, 82.5, 63)
def gear_suppressor(i):
    i.rect(0, 34, 80, 66, 6); i.rect(78, 43, 100, 57, 2)
    with i.cut(): i.rect(9, 34, 12.5, 66); i.rect(66, 34, 69.5, 66); i.rect(86, 43, 89, 57)
def gear_brake(i):
    i.rect(14, 38, 66, 74, 4); i.rect(64, 47, 98, 65, 2)
    with i.cut():
        for x in (24, 38, 52): i.rect(x, 44, x + 6, 74)
    for x in (27, 41, 55): i.taper([(x, 32), (x - 9, 10)], [5.5, 2.5])
def gear_extended(i):
    i.path('M20 2 H54 V10 H51 C51 40 54 66 63 92 L31 100 C22 74 19 42 21 10 H20 Z'); i.rect(80, 34, 88, 66); i.rect(68, 46, 100, 54)
    with i.cut(): i.path('M20.5 34 L51.5 32 V36 L20.5 38 Z'); i.path('M23 58 L54 53 L55 57 L23.6 62 Z')

# ---------- interface marks
def check(i): i.line([(16, 54), (40, 78), (86, 24)], 11, 'butt')
def lock(i): i.rect(20, 44, 80, 92, 5); i.arc(50, 44, 21, 180, 360, 9); i.v = 0; i.ellipse(50, 63, 6.5); i.rect(47, 64, 53, 78); i.v = 255
def star(i): i.poly([(50 + r * math.sin(k * math.pi / 5), 53 - r * math.cos(k * math.pi / 5)) for k in range(10) for r in [48 if k % 2 == 0 else 20]])
def chevron(i): i.line([(34, 14), (68, 50), (34, 86)], 11, 'butt')
def mouse(i, part=None):
    i.rect(22, 4, 78, 96, 28); i.v = 0; i.rect(28, 10, 72, 90, 22); i.v = 255; i.rect(22, 42, 78, 47); i.rect(47, 8, 53, 44)
    if part == 'l': i.path('M26 40 V32 C26 18 34 9 45 8 V40 Z')
    if part == 'r':
        with i.mirror(): i.path('M26 40 V32 C26 18 34 9 45 8 V40 Z')
    if part == 'm': i.v = 0; i.rect(40, 16, 60, 40, 6); i.v = 255; i.rect(43, 19, 57, 37, 6)
def mouse_left(i): mouse(i, 'l')
def mouse_right(i): mouse(i, 'r')
def mouse_wheel(i): mouse(i, 'm')
def blip_self(i): i.path('M50 6 L84 90 L50 72 L16 90 Z')
def blip_friend(i): i.path('M50 14 L80 84 L50 70 L20 84 Z')
def blip_dot(i): i.ellipse(50, 50, 32)
def hit_tick(i): i.path('M8 8 L20 8 L64 56 L56 64 L8 20 Z')

HUD = [headshot, knife, explosion, death, fire, frag, sticky, flash, smoke, stand, crouch, prone, slide, recon, mortar, gunship, nuke, swift, sleight, steady, padded, ghost, scavenger, gear_dot, gear_holo, gear_3x, gear_suppressor, gear_brake, gear_extended,
       check, lock, star, chevron, mouse_left, mouse_right, mouse_wheel, blip_self, blip_friend, blip_dot]

# ---------- trackpad gestures: a pad seen from above and the fingers on it. Wider than tall (aspect 1.5: x runs 0..150)
W = 150
def pad(i): i.rect(3, 6, W - 3, 94, 11); i.v = 0; i.rect(8.5, 11.5, W - 8.5, 88.5, 6.5); i.v = 255
def tip(i, x, y, r=12.5, lifted=False):
    """A fingertip. Lifted ones are an outline."""
    with i.cut(): i.ellipse(x, y, r + 5)
    if lifted: i.ring(x, y, r - 2, 4.5)
    else: i.ellipse(x, y, r)
def arrow(i, x0, y0, x1, y1, w=6.5, both=False):
    l = math.hypot(x1 - x0, y1 - y0); u, v = (x1 - x0) / l, (y1 - y0) / l; h = w * 2.1
    def hd(x, y, s): i.poly([(x, y), (x - s * u * h - v * h * 0.82, y - s * v * h + u * h * 0.82), (x - s * u * h + v * h * 0.82, y - s * v * h - u * h * 0.82)])
    i.line([(x0 + (u * h * 0.8 if both else 0), y0 + (v * h * 0.8 if both else 0)), (x1 - u * h * 0.8, y1 - v * h * 0.8)], w, 'butt'); hd(x1, y1, 1)
    if both: hd(x0, y0, -1)
def pad_look(i):
    pad(i); tip(i, 75, 50); arrow(i, 95, 50, 126, 50); arrow(i, 55, 50, 24, 50)
def pad_aim(i):
    pad(i); tip(i, 48, 55); tip(i, 96, 42)
    i.arc(96, 42, 21.5, 0, 360, 4)
def pad_press(i):
    pad(i); tip(i, 75, 50, 14.5); [i.arc(75, 50, r, a, a + 50, 5.5) for r in (26,) for a in (20, 110, 200, 290)]
def pad_deep(i):
    pad(i); tip(i, 75, 50, 14.5); [i.arc(75, 50, r, a, a + 50, 5) for r in (24.5, 34) for a in (20, 110, 200, 290)]
def pad_tap(i): pad(i); tip(i, 75, 52, 13, True); arrow(i, 75, 8, 75, 34, 6)
def pad_tap2(i):
    pad(i)
    for x in (51, 99): tip(i, x, 57, 13, True); arrow(i, x, 14, x, 39, 6)
def pad_spread(i): pad(i); tip(i, 58, 58, 11.5); tip(i, 92, 42, 11.5); arrow(i, 45, 64, 21, 76, 6); arrow(i, 105, 36, 129, 24, 6)
def pad_flick(i):
    pad(i); tip(i, 40, 50, 12.5); arrow(i, 60, 50, 132, 50, 7)
    [i.rect(62, y, 88 - 12 * (k % 2), y + 4) for k, y in enumerate((32, 64))]
def pad_edge(i):
    pad(i); tip(i, 124, 50, 11.5); i.rect(141, 6, 147, 94, 2)
    [i.line([(x, 38), (x + 11, 50), (x, 62)], 5.5, 'butt') for x in (50, 68, 86)]
def pad_scroll(i): pad(i); tip(i, 56, 50, 12.5); tip(i, 94, 50, 12.5); i.poly([(75, 18), (64.5, 32), (85.5, 32)]); i.poly([(75, 82), (64.5, 68), (85.5, 68)])
def pad_empty(i): pad(i)
PAD = [pad_look, pad_aim, pad_press, pad_deep, pad_tap, pad_tap2, pad_spread, pad_flick, pad_edge, pad_scroll, pad_empty]
