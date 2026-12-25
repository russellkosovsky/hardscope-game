"""Zombies perks and power-ups: chipped enamel service badges, a different shape and colour each. Packed by art.py."""
import math
import numpy as np
from draw import Ink
from relief import bevel, blur, finish, noise, shade, smooth
from scipy.ndimage import distance_transform_edt as edt
import glyphs as g
N = 768; SIZE = 192

# ---------- plates
def shield(i): i.path('M50 2 C66 11 80 14 93 14 V50 C93 74 74 91 50 99 C26 91 7 74 7 50 V14 C20 14 34 11 50 2 Z')
def hexagon(i): i.poly([(50 + 49 * math.sin(k * math.pi / 3 + math.pi / 6), 50 - 49 * math.cos(k * math.pi / 3 + math.pi / 6)) for k in range(6)])
def diamond(i): i.poly([(50, 0), (100, 50), (50, 100), (0, 50)])
def disc(i): i.ellipse(50, 50, 48)
def pennant(i): i.path('M8 6 H92 V58 L50 98 L8 58 Z')
def octagon(i): i.poly([(50 + 51 * math.sin((k + 0.5) * math.pi / 4), 50 - 51 * math.cos((k + 0.5) * math.pi / 4)) for k in range(8)])

# ---------- pictograms
def ironhide(i):
    i.path('M24 14 H40 C42 24 58 24 60 14 H76 L80 34 C84 39 85 44 85 50 L78 84 C62 92 38 92 22 84 L15 50 C15 44 16 39 20 34 Z')
    with i.cut(): i.rect(47.6, 28, 52.4, 90); i.path('M20 58 C38 66 62 66 80 58 V63 C62 71 38 71 20 63 Z'); [i.ellipse(x, y, 2.7) for x, y in ((31, 24), (69, 24), (27, 48), (73, 48), (31, 78), (69, 78))]
def quickhands(i):
    i.path('M40 4 H70 V11 H68 C68 34 70 50 77 66 L50 74 C43 56 40 34 41 11 H40 Z')
    with i.cut(): i.path('M41 19 L68 17 V21 L41 23 Z')
    for k, y in enumerate((78, 90)): i.poly([(26, y + 8), (50, y - 6), (74, y + 8), (74, y + 14.5), (50, y + 0.5), (26, y + 14.5)])
def hairtrigger(i):
    for y, x in ((34, 100), (66, 86)): g.bullet(i, x, y, 62, 23)
    [i.rect(a, y, b, y + 5.5) for a, b, y in ((8, 32, 25.5), (-4, 32, 37), (-6, 18, 57.5), (6, 18, 69))]
def secondwind(i):
    i.path('M50 94 C22 74 6 57 6 36 C6 20 17 10 30 10 C39 10 46 15 50 23 C54 15 61 10 70 10 C83 10 94 20 94 36 C94 57 78 74 50 94 Z')
    with i.cut(): i.line([(2, 50), (28, 50), (37, 30), (50, 70), (60, 42), (66, 50), (98, 50)], 6.5, 'butt')
def fleetfoot(i):
    i.path('M40 10 H64 L66 52 C74 60 90 62 94 72 V82 H36 C33 72 38 62 40 50 Z'); i.rect(35, 85, 95, 92, 2)
    with i.cut(): i.rect(38, 20, 66, 24); [i.line([(60, y), (71, y - 3)], 3, 'butt') for y in (56, 62)]
    for k, (l, y) in enumerate(((34, 26), (29, 38), (22, 50))): i.path(f'M34 {y+2} C{34-l*.4} {y+3} {34-l*.8} {y-3} {34-l} {y-12} C{34-l*.8} {y+7} {34-l*.4} {y+10} 34 {y+9} Z')
def deadeye(i):
    i.path('M2 50 C18 24 34 14 50 14 C66 14 82 24 98 50 C82 76 66 86 50 86 C34 86 18 76 2 50 Z')
    with i.cut(): i.path('M13 50 C26 31 38 23 50 23 C62 23 74 31 87 50 C74 69 62 77 50 77 C38 77 26 69 13 50 Z')
    i.ellipse(50, 50, 23)
    with i.cut(): i.ring(50, 50, 13, 3); g.ticks(i, 50, 50, 4, 26, 3)
def generic(i): g.star(i)
def resupply(i): [g.cartridge(i, x, 92, 84, 20) for x in (22, 50, 78)]
def deathblow(i): g.skull(i, 50, 50, 92)
def doublepay(i): i.text('×2', 50, 50, 56, g.FONT)
def zmnuke(i): g.nuke(i)
def barricade(i):
    with i.rot(-42): i.rect(44, 34, 56, 104, 3); i.path('M22 14 H70 C80 14 88 20 92 30 C84 26 78 27 74 33 H22 C19 33 18 30 18 27 V20 C18 17 19 14 22 14 Z')
def cratesale(i):
    """The price tag that floats in the yard."""
    with i.rot(14):
        i.path('M50 2 H60 L84 26 V92 C84 96 82 98 78 98 H22 C18 98 16 96 16 92 V26 L40 2 Z')
        with i.cut(): i.ellipse(50, 19, 6.5); i.text('10', 50, 61, 40, g.FONT)

RED, MUSTARD, ORANGE, TEAL, OLIVE, NAVY, BONE, SOOT = (0.30, 0.018, 0.014), (0.62, 0.32, 0.02), (0.56, 0.12, 0.012), (0.025, 0.17, 0.18), (0.13, 0.17, 0.035), (0.022, 0.05, 0.15), (0.66, 0.56, 0.38), (0.028, 0.026, 0.024)
PERKS = [('ironhide', shield, RED, ironhide, 0.62, 0), ('quickhands', hexagon, MUSTARD, quickhands, 0.58, -1), ('hairtrigger', diamond, ORANGE, hairtrigger, 0.52, 0), ('secondwind', disc, TEAL, secondwind, 0.60, 1), ('fleetfoot', pennant, OLIVE, fleetfoot, 0.54, -5), ('deadeye', octagon, NAVY, deadeye, 0.72, 0), ('unknown', disc, SOOT, generic, 0.6, 0)]
POWER = [('resupply', resupply, 0.56), ('deathblow', deathblow, 0.60), ('doublepay', doublepay, 0.76), ('nuke', zmnuke, 0.62), ('barricade', barricade, 0.60), ('cratesale', cratesale, 0.62)]

def mask(draw, scale, dy=0):
    i = Ink(N, 1)
    with i.move(0, dy), i.scale(scale): draw(i)
    return (blur(np.asarray(i.m, np.float32) / 255, 1.8) > 0.5).astype(np.float32)
def badge(plate, colour, pic, scale, dy, seed, ink=BONE):
    """Pressed steel sign: vitreous enamel, a bone rule inside the edge, chips down to rust where it has been knocked."""
    body = mask(plate, 0.97); e = edt(body) / (N / 100); p = mask(pic, scale, dy); rule = (smooth(e, 4.6, 5.1) - smooth(e, 7.0, 7.5))
    n1, n2 = noise(N, 9, seed), noise(N, 2.2, seed + 1); chipf = n1 * 0.7 + n2 * 0.55 + 2.3 * np.exp(-e / 2.4) - 1.0; chip = smooth(chipf, 1.05, 1.12); rust = smooth(chipf, 0.72, 1.05) * (1 - chip) * 0.8
    h = 2.6 * smooth(e, 0, 4.0) - 0.9 * smooth(e, 7.6, 10) + 0.55 * blur(np.maximum(p, rule), 2) - 0.75 * blur(chip, 0.8)
    stain = np.clip(noise(N, 26, seed + 2) * 0.5 + 0.2, 0, 1); col = tuple(colour)
    im = shade(h, [(np.ones_like(e), ('enamel', col)), (stain * 0.45, ('enamel', tuple(0.35 * c for c in col))), (blur(np.maximum(p, rule), 1.0) * (0.94 - 0.16 * stain), ('enamel', ink)), (rust, 'rust'), (chip, 'dark')], seed, 1.0, 0.9, blur(body, 1.0), 0.9)
    return im
def render():
    out = {'perk_' + n: finish(badge(pl, c, pic, sc, dy, 11 + 7 * k), SIZE) for k, (n, pl, c, pic, sc, dy) in enumerate(PERKS)}
    out.update({'power_' + n: finish(badge(disc, SOOT, pic, sc, 0, 91 + 7 * k), SIZE) for k, (n, pic, sc) in enumerate(POWER)}); return out
