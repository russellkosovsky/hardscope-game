"""Medals: struck metal, one per feat. Packed by art.py."""
import math
import numpy as np
from scipy.ndimage import distance_transform_edt
from draw import Ink
from relief import bevel, blur, finish, shade, smooth
import glyphs as g
N = 768; SIZE = 192
def ink(): return Ink(N, 1)

# ---------- what is on each medal
def headshot(i): g.skull(i, 50, 50, 62); g.ticks(i, 50, 50, 34, 50, 6)
def quickscope(i):
    i.ring(58, 50, 28, 6); g.ticks(i, 58, 50, 9, 40, 3.6); [i.rect(a, y, b, y + 5) for a, b, y in ((2, 27, 33), (-4, 22, 47.5), (2, 27, 62))]
def noscope(i):
    i.ring(50, 50, 32, 6.5); g.ticks(i, 50, 50, 8, 44, 3.6)
    with i.cut(): i.line([(13, 87), (87, 13)], 19, 'butt')
    i.line([(13, 87), (87, 13)], 8, 'butt')
def spin360(i):
    i.arc(50, 50, 36, -60, 215, 8)
    a = math.radians(-60); x, y = 50 + 36 * math.cos(a), 50 + 36 * math.sin(a)
    with i.rot(-60, x, y): i.poly([(x - 13, y + 3), (x + 13, y + 3), (x, y - 20)])
    g.ticks(i, 50, 50, 6, 20, 4.2); i.ellipse(50, 50, 3)
def head(i, x, y, s=1.0): i.ellipse(x, y - 9 * s, 12.5 * s, 15 * s); i.path(f'M{x-22*s} {y+34*s} C{x-22*s} {y+16*s} {x-12*s} {y+11*s} {x} {y+11*s} C{x+12*s} {y+11*s} {x+22*s} {y+16*s} {x+22*s} {y+34*s} Z')
def collateral(i):
    head(i, 24, 54, 0.98); head(i, 72, 54, 0.98)
    with i.cut(): i.rect(-10, 38.5, 110, 49.5)
    i.rect(-6, 42, 74, 46); g.bullet(i, 106, 44, 30, 11)
def longshot(i):
    g.bullet(i, 98, 34, 46, 17); i.rect(-2, 32, 44, 36); i.rect(-2, 78, 102, 82)
    for k in range(11): i.rect(-2 + 10 * k, 54 if k % 5 == 0 else 66, 2 + 10 * k, 80)
def pointblank(i):
    i.rect(-6, 40, 42, 60); i.rect(26, 34, 42, 66, 2); i.poly([(32, 34), (38, 34), (36.5, 25), (33.5, 25)]); g.burst(i, 72, 50, 14, 34, 9, 8)
    with i.cut(): i.rect(-6, 47.5, 26, 52.5)
def wallbang(i):
    for y, xs in ((2, ((22, 47), (51, 76))), (24, ((22, 34), (38, 63), (67, 76))), (62, ((22, 34), (38, 63), (67, 76))), (84, ((22, 47), (51, 76)))):
        for a, b in xs: i.rect(a, y, b, y + 18)
    with i.cut(): g.burst(i, 49, 52, 17, 31, 8, 4); i.rect(-10, 39, 112, 65)
    g.bullet(i, 108, 52, 58, 18); i.rect(-8, 49.6, 40, 54.4)
def airborne(i):
    for m in (0, 1):
        with (i.mirror() if m else i.move(0, 0)):
            for k, (l, y) in enumerate(((57, 26), (49, 37), (39, 48), (27, 59))): i.path(f'M44 {y+3} C{44-l*.4} {y+4} {44-l*.8} {y-1} {44-l} {y-11} C{44-l*.86} {y+7} {44-l*.5} {y+13} 44 {y+12} Z')
    g.cartridge(i, 50, 88, 80, 17)
def slidekill(i):
    with i.scale(1.06, 50, 56): g.slide(i)
def revenge(i):
    for m in (0, 1):
        with (i.mirror() if m else i.move(0, 0)), i.rot(-50):
            if m:
                with i.cut(): i.rect(20, 40, 104, 60)
            g_knife(i)
def g_knife(i): i.path('M34 41 H86 C96 42 103 47 106 52 L92 59 H34 Z'); i.rect(26, 32, 34, 68, 2); i.rect(-4, 42.5, 26, 57.5, 5)
def buzzkill(i):
    with i.rot(-32):
        for x, s in ((20, 1), (80, -1)):
            i.rect(x - 24, 34, x + 24, 66, 16)
            with i.cut(): i.rect(x - 14, 44, x + 14, 56, 6)
        with i.cut(): i.poly([(46, 20), (58, 20), (53, 46), (60, 50), (50, 80), (40, 80), (46, 54), (39, 50)])
    for a in (-32 - 90, -32 - 60, -32 + 90, -32 + 120): 
        with i.rot(a): i.rect(74, 47.8, 90, 52.2)
def firstblood(i):
    i.path('M50 0 C56 22 82 42 82 66 C82 85 68 98 50 98 C32 98 18 85 18 66 C18 42 44 22 50 0 Z')
    with i.cut(): i.arc(50, 66, 20, 95, 175, 6, True)
def melee(i):
    with i.scale(1.02): g.knife(i)
def explosive(i): g.frag(i)
def capture(i): g.flagpole(i, 24, 6, 1.12)
def defend(i):
    i.path('M50 0 C64 9 78 13 92 13 V48 C92 72 74 90 50 101 C26 90 8 72 8 48 V13 C22 13 36 9 50 0 Z')
    with i.cut(): i.path('M50 11 C62 18 73 21.5 83 22 V48 C83 66 69 81 50 90.5 C31 81 17 66 17 48 V22 C27 21.5 38 18 50 11 Z')
    g.flagpole(i, 36, 28, 0.62)
def special(i): g.star(i)

TURRET = {headshot: 1, quickscope: 2, noscope: 3, spin360: 3, collateral: 3, longshot: 2, pointblank: 1, wallbang: 1, airborne: 2, slidekill: 2, revenge: 1, buzzkill: 1, firstblood: 2, melee: 1, explosive: 1, capture: 1, defend: 1, special: 1}
LOOK = {1: ('steel', 'black', 'gun'), 2: ('brass', 'black', 'brass'), 3: ('black', ('enamel', (0.86, 0.38, 0.03)), 'gun')}
yy, xx = np.mgrid[0:N, 0:N] / N * 100 + 50 / N; R = np.hypot(xx - 50, yy - 50); A = np.arctan2(yy - 50, xx - 50)

def turret(draw, tier, seed):
    """The cap of a scope turret: knurled edge, engraved scale, the feat in the middle."""
    i = ink()
    with i.scale(0.585): draw(i)
    pic = np.asarray(i.m, np.float32) / 255; pic = (blur(pic, 1.6) > 0.5).astype(np.float32); top, field, rim = LOOK[tier]
    knurl = 0.5 + 0.5 * np.cos(A * 64); edge = 48.6 - 0.9 * (1 - knurl) * 1.4; body = (R < edge).astype(np.float32)
    deg = (np.degrees(A) + 90) % 360; five = np.abs((deg + 2.5) % 5 - 2.5) * np.pi / 180 * R; big = np.abs((deg + 15) % 30 - 15) * np.pi / 180 * R
    scale = ((five < 0.32) & (R > 37.0) & (R < 39.4) | (big < 0.55) & (R > 35.6) & (R < 39.4)).astype(np.float32)
    h = 3.0 * smooth(-R, -48.6, -45.2) - 1.2 * (1 - knurl) * smooth(R, 42.4, 44.6) + 1.0 * (smooth(R, 40.4, 41.6) - smooth(R, 42.1, 43.2)) - 1.5 * smooth(-R, -41.0, -39.8)
    h = h + 2.1 * bevel(pic, 2.0, N) - 0.7 * blur(scale, 1.6)
    ringm = smooth(R, 40.0, 40.7)
    return shade(h, [(np.ones_like(R), field), (ringm, rim), (blur(scale, 1.2), 'steel' if tier != 3 else 'black'), (blur(pic, 1.2), top)], seed, 1.0, 0.75, blur(body, 1.0))
def cylinder(count, seed):
    """A revolver cylinder from behind: one loaded chamber per kill."""
    slots = 8 if count > 6 else 6; tier = 3 if count >= 5 else 2 if count >= 3 else 1; body = (R < 48).astype(np.float32); h = 3.2 * smooth(-R, -48, -44.6); cases = np.zeros_like(R); prim = np.zeros_like(R); holes = np.zeros_like(R); rc, hr = (30.0, 11.4) if slots == 6 else (31.8, 9.3)
    for k in range(slots):
        a = -math.pi / 2 + 2 * math.pi * k / slots; d = np.hypot(xx - 50 - rc * math.cos(a), yy - 50 - rc * math.sin(a)); h -= 3.0 * smooth(-d, -hr - 0.6, -hr + 0.5)
        b = a + math.pi / slots; f = np.hypot(xx - 50 - 51.5 * math.cos(b), yy - 50 - 51.5 * math.sin(b)); body *= smooth(f, 6.6, 7.0); h -= 2.0 * smooth(-f, -10, -7)
        if k < count:
            h += 3.6 * smooth(-d, -hr + 0.4, -hr + 1.8) - 0.9 * smooth(-d, -hr * 0.47, -hr * 0.40) + 0.6 * smooth(-d, -hr * 0.40, -hr * 0.30) - 0.8 * smooth(-d, -hr * 0.15, 0); cases = np.maximum(cases, smooth(-d, -hr + 0.2, -hr + 0.6)); prim = np.maximum(prim, smooth(-d, -hr * 0.43, -hr * 0.40))
        else: holes = np.maximum(holes, smooth(-d, -hr - 0.2, -hr + 0.4))
    hub = smooth(-R, -12.5, -12); h += 1.0 * smooth(-R, -12.8, -11.2)
    i = ink(); i.text(str(count), 50, 50, 21, g.FONT); num = (np.asarray(i.m, np.float32) / 255 > 0.5).astype(np.float32); h = h - 0.9 * blur(num, 1.5)
    return shade(h, [(np.ones_like(R), 'dark'), (holes, 'black'), (cases, 'brass' if tier < 3 else 'amber'), (prim, 'steel' if tier < 3 else 'copper'), (hub, 'steel'), (blur(num, 1), 'black')], seed, 1.0, 0.7, blur(body, 1.0))
def tag(count, seed):
    """A dog tag stamped with the streak."""
    i = ink(); i.rect(17, 2, 83, 98, 24); body = np.asarray(i.m, np.float32) / 255; tier = 3 if count >= 20 else 2 if count >= 10 else 1; metal = {1: 'steel', 2: 'brass', 3: 'amber'}[tier]
    j = ink(); j.text(str(count), 50, 58, 50 if count >= 10 else 58, g.FONT); num = (np.asarray(j.m, np.float32) / 255 > 0.5).astype(np.float32)
    k = ink(); [k.rect(26 + x * 12.2, 83, 26 + x * 12.2 + (9.6), 86.5) for x in range(4)]; bars = (np.asarray(k.m, np.float32) / 255 > 0.5).astype(np.float32)
    d = np.hypot(xx - 50, yy - 14); hole = smooth(d, 5.0, 5.5); edge = distance_transform_edt(body > 0.5) / (N / 100)
    h = 1.6 * smooth(edge, 0, 2.2) - 1.1 * smooth(edge, 3.4, 5.4) + 1.9 * bevel(num, 1.7, N) + 0.9 * bevel(bars, 1.0, N) + 0.9 * (smooth(-d, -8.4, -7.0) - smooth(-d, -7.0, -5.6))
    return shade(h, [(np.ones_like(R), metal), (smooth(edge, 3.6, 4.4), 'dark' if tier < 3 else 'black'), (blur(num, 1.0), metal), (blur(bars, 1.0), metal), (smooth(-d, -8.6, -8.0), metal)], seed, 1.0, 0.9, blur(body, 1.0) * hole)

def render():
    out = {f.__name__: turret(f, t, k + 3) for k, (f, t) in enumerate(TURRET.items())}
    out.update({f'multi{n}': cylinder(n, 40 + n) for n in range(2, 9)}); out.update({f'streak{n}': tag(n, 60 + n) for n in (5, 10, 15, 20, 25)})
    return {'medal_' + k: finish(v, SIZE) for k, v in out.items()}
