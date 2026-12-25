#!/usr/bin/env python3
"""Draws the flat things of the White House's secret (Assets/Game/Zombies/Quest/Art): the twelve pictures of the switchboard and the same twelve for the wall map, and the papers. All our own, from this file.
  $(python3 -I Tools/where.py python) Tools/zombies/quest_art.py"""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Zombies', 'Quest', 'Art'); S = 1024  # each picture is drawn this large and shrunk
rng = np.random.default_rng(1814)

def noise(w, h, cell, octaves=4):
    out = np.zeros((h, w)); amp = 1; total = 0
    for o in range(octaves):
        c = max(1, int(cell / 2 ** o)); g = rng.random((h // c + 3, w // c + 3)).astype(np.float32); im = Image.fromarray(g).resize(((w // c + 3) * c, (h // c + 3) * c), Image.BICUBIC); out += np.asarray(im)[:h, :w] * amp; total += amp; amp *= 0.5
    return out / total

class Pen:
    """One colour on black; units 0 to 100, y down."""
    def __init__(s): s.im = Image.new('L', (S, S), 0); s.d = ImageDraw.Draw(s.im)
    def p(s, pts): return [(x * S / 100, y * S / 100) for x, y in pts]
    def poly(s, *pts, c=255): s.d.polygon(s.p(pts), fill=c)
    def line(s, *pts, w=3, c=255):
        q = s.p(pts); s.d.line(q, fill=c, width=int(w * S / 100), joint='curve'); r = w * S / 200
        for x, y in (q[0], q[-1]): s.d.ellipse((x - r, y - r, x + r, y + r), fill=c)
    def oval(s, x, y, rx, ry=None, c=255): ry = ry or rx; s.d.ellipse([v * S / 100 for v in (x - rx, y - ry, x + rx, y + ry)], fill=c)
    def ring(s, x, y, r, w=3, c=255): s.d.ellipse([v * S / 100 for v in (x - r, y - r, x + r, y + r)], outline=c, width=int(w * S / 100))
    def box(s, x0, y0, x1, y1, c=255, r=0): s.d.rounded_rectangle([v * S / 100 for v in (x0, y0, x1, y1)], radius=r * S / 100, fill=c)
    def arc(s, x, y, r, a, b, w=3, c=255, ry=None): ry = ry or r; s.line(*[(x + r * math.cos(math.radians(t)), y + ry * math.sin(math.radians(t))) for t in np.linspace(a, b, 40)], w=w, c=c)
    def bell(s, x, y, k=1.0, c=255):
        pts = [(x - 11 * k, y + 9 * k), (x - 8 * k, y + 4 * k), (x - 7 * k, y - 5 * k), (x - 4 * k, y - 10 * k), (x + 4 * k, y - 10 * k), (x + 7 * k, y - 5 * k), (x + 8 * k, y + 4 * k), (x + 11 * k, y + 9 * k)]; s.poly(*pts, c=c); s.oval(x, y + 11 * k, 3 * k, c=c); s.oval(x, y - 11 * k, 2.5 * k, c=c)

def church(p):
    p.poly((50, 6), (38, 36), (62, 36)); p.box(38, 36, 62, 88); p.line((50, 1.5), (50, 9), w=2); p.line((46.5, 4), (53.5, 4), w=2); p.poly((62, 58), (90, 58), (90, 88), (62, 88)); p.poly((60, 58), (68, 44), (86, 44), (94, 58))
    p.box(44, 42, 56, 57, c=0, r=6); p.bell(50, 50, 0.42); p.box(45, 70, 55, 88, c=0, r=5); p.box(70, 66, 75, 78, c=0, r=2); p.box(80, 66, 85, 78, c=0, r=2); p.line((8, 89), (94, 89), w=2.5)
def ship(p):
    p.poly((8, 66), (92, 62), (80, 84), (20, 84)); p.line((50, 8), (50, 66), w=2.6); p.line((27, 18), (27, 66), w=2.4); p.line((72, 20), (72, 64), w=2.4); p.line((92, 62), (99, 52), w=2.2)
    for x, y, k in ((50, 14, 1.15), (27, 24, 0.85), (72, 26, 0.85)):
        p.poly((x - 13 * k, y), (x + 9 * k, y), (x + 13 * k, y + 19 * k), (x - 10 * k, y + 19 * k)); p.poly((x - 14 * k, y + 21 * k), (x + 10 * k, y + 21 * k), (x + 14 * k, y + 38 * k), (x - 11 * k, y + 38 * k))
    for x in range(26, 78, 11): p.box(x, 70, x + 4, 74, c=0)
    p.arc(20, 92, 9, 200, 340, w=2.4); p.arc(38, 92, 9, 200, 340, w=2.4); p.arc(56, 92, 9, 200, 340, w=2.4); p.arc(74, 92, 9, 200, 340, w=2.4)
def sleigh(p):
    p.poly((16, 34), (24, 32), (32, 50), (62, 52), (74, 36), (86, 30), (84, 54), (74, 68), (30, 68), (20, 56)); p.line((12, 82), (80, 82), w=3.4); p.arc(80, 72, 10, 90, -60, w=3.4); p.line((34, 68), (30, 82), w=2.6); p.line((68, 68), (72, 82), w=2.6); p.line((24, 44), (70, 60), w=1.8, c=0)
    for x, y in ((14, 16), (26, 12), (38, 14), (50, 18), (62, 17), (74, 12)): p.oval(x, y, 4.6); p.line((x - 2.6, y + 1.4), (x + 2.6, y + 1.4), w=1.2, c=0)
    p.arc(44, 8, 34, 170, 10, w=1.6, ry=6)
def bicycle(p):
    p.ring(25, 64, 19, w=3.2); p.ring(75, 64, 19, w=3.2); p.line((25, 64), (42, 38), (68, 38), (48, 64), (25, 64), w=3); p.line((42, 38), (48, 64), w=3); p.line((75, 64), (66, 28), w=3); p.line((58, 26), (66, 28), (74, 24), w=3.2); p.line((40, 31), (42, 38), w=3); p.line((34, 30), (47, 30), w=4.4); p.oval(48, 64, 4.5); p.oval(63, 21, 4.6)
    for cx in (25, 75):
        for a in range(0, 180, 30): p.line((cx - 18 * math.cos(math.radians(a)), 64 - 18 * math.sin(math.radians(a))), (cx + 18 * math.cos(math.radians(a)), 64 + 18 * math.sin(math.radians(a))), w=0.8)
def cow(p):
    p.box(28, 36, 82, 64, r=8); p.poly((8, 34), (26, 28), (34, 40), (28, 56), (14, 56)); p.line((26, 30), (20, 20), w=2.6); p.line((14, 32), (8, 22), w=2.6); p.oval(31, 30, 5, 2.6)
    for x in (32, 42, 68, 77): p.box(x, 60, x + 6, 88)
    p.line((82, 40), (90, 52), (88, 68), w=2.4); p.poly((56, 63), (68, 63), (65, 71), (59, 71)); p.oval(17, 40, 1.8, c=0); p.oval(52, 47, 7, 5, c=0); p.oval(70, 44, 5, 4, c=0); p.line((24, 54), (32, 58), w=1.8, c=0); p.box(20, 60, 33, 63, c=0); p.bell(27, 67, 0.62)
def shop(p):
    p.poly((10, 30), (90, 30), (96, 44), (4, 44)); p.box(10, 12, 90, 27)
    for x in range(4, 96, 23): p.oval(x + 11.5, 45, 11.2, 7)
    p.box(12, 44, 88, 90, c=0); p.line((13, 50), (13, 90), w=4); p.line((87, 50), (87, 90), w=4); p.line((10, 90), (90, 90), w=4); p.box(52, 54, 78, 90); p.box(56, 59, 74, 74, c=0); p.oval(57, 80, 1.8, c=0); p.box(20, 58, 45, 80); p.box(23, 61, 42, 77, c=0); p.bell(65, 66.5, 0.55); p.box(22, 16, 78, 23, c=0)
def school(p):
    p.poly((24, 82), (32, 70), (36, 48), (43, 38), (57, 38), (64, 48), (68, 70), (76, 82)); p.oval(50, 86, 7, 6); p.box(45, 8, 55, 40, r=4); p.oval(50, 9, 6.5, 5); p.box(43, 30, 57, 35, c=255); p.line((31, 74), (69, 74), w=1.8, c=0); p.arc(16, 60, 12, 120, 240, w=2.6); p.arc(12, 60, 18, 130, 230, w=2.2); p.arc(84, 60, 12, -60, 60, w=2.6); p.arc(88, 60, 18, -50, 50, w=2.2)
def clock(p):
    p.poly((50, 3), (30, 15), (70, 15)); p.box(29, 14, 71, 44); p.box(35, 44, 65, 78); p.box(29, 78, 71, 95); p.oval(50, 29, 12.5, c=0); p.ring(50, 29, 12.5, w=1.2); p.line((50, 29), (50, 20), w=1.8); p.line((50, 29), (56, 32), w=1.8); p.box(41, 48, 59, 74, c=0, r=3); p.line((50, 48), (50, 64), w=1.4); p.oval(50, 66, 4.6)
def fire(p):
    p.box(8, 48, 62, 68); p.poly((62, 34), (82, 34), (92, 50), (92, 68), (62, 68)); p.poly((67, 38), (80, 38), (86, 50), (67, 50), c=0)
    for x in (24, 76): p.oval(x, 72, 11, c=0); p.ring(x, 72, 10, w=3.6); p.oval(x, 72, 3)
    p.line((4, 40), (66, 24), w=2.4); p.line((6, 47), (68, 31), w=2.4)
    for i in range(9): x = 9 + i * 7; p.line((x, 38.7 - i * 1.8), (x + 1, 45.7 - i * 1.8), w=1.6)
    p.bell(88, 26, 0.72); p.line((88, 34), (88, 46), w=1.8); p.box(14, 53, 50, 57, c=0)
def hotel(p):
    p.poly(*[(50 + 36 * math.cos(math.radians(a)), 68 + 34 * math.sin(math.radians(a))) for a in range(180, 361, 6)]); p.box(8, 70, 92, 80, r=3); p.box(46, 24, 54, 36); p.oval(50, 23, 8, 5); p.arc(50, 68, 26, 200, 250, w=2.6, c=0); p.line((20, 22), (12, 14), w=2.6); p.line((80, 22), (88, 14), w=2.6); p.line((32, 15), (28, 6), w=2.6); p.line((68, 15), (72, 6), w=2.6)
def ring(p):
    p.poly((10, 74), (90, 74), (98, 92), (2, 92)); p.box(12, 24, 17, 76); p.box(83, 24, 88, 76)
    for y in (34, 47, 60): p.line((14, y), (86, y), w=2.4)
    for s in (-1, 1): x = 50 + s * 13; p.oval(x, 45, 11, 12, c=0); p.oval(x, 45, 9.6, 10.6); p.oval(x + s * 7, 50, 4.4, 5.6); p.box(x - 6, 54, x + 6, 63, c=0); p.box(x - 5, 55, x + 5, 62)
    p.box(30, 80, 70, 84, c=0)
def chimes(p):
    p.oval(50, 24, 30, 6); p.line((50, 3), (24, 23), w=1.6); p.line((50, 3), (76, 23), w=1.6); p.line((50, 3), (50, 22), w=1.6)
    for x, a, b in ((24, 36, 74), (36, 38, 90), (64, 38, 84), (76, 36, 68)): p.line((x, 26), (x, a), w=1.2); p.box(x - 3.4, a, x + 3.4, b, r=2)
    p.line((50, 28), (50, 72), w=1.4); p.oval(50, 55, 6.5, 4.5); p.poly((50, 72), (57, 82), (50, 95), (43, 82))
ALL = [church, ship, sleigh, bicycle, cow, shop, school, clock, fire, hotel, ring, chimes]

def draw(f): p = Pen(); f(p); return p.im

def plates():
    """Cream enamel, blue-black pictures, chipped corners. The second sheet: the same pictures as lamps, amber on nothing."""
    c = 256; w, h = c * 4, c * 3; sheet = np.zeros((h, w, 4), np.float32); lamps = np.zeros((h, w, 4), np.float32); chip = noise(w, h, 40); dirt = noise(w, h, 120)
    for i, f in enumerate(ALL):
        inner = draw(f).resize((190, 190), Image.LANCZOS); m = np.zeros((c, c), np.float32); m[33:223, 33:223] = np.asarray(inner, np.float32) / 255; yy, xx = np.mgrid[0:c, 0:c]; e = np.minimum(np.minimum(xx, c - 1 - xx), np.minimum(yy, c - 1 - yy)).astype(np.float32); y0, x0 = i // 4 * c, i % 4 * c; ch = chip[y0:y0 + c, x0:x0 + c]; di = dirt[y0:y0 + c, x0:x0 + c]
        rim = np.clip(1 - abs(e - 13) / 2.6, 0, 1); ink = np.maximum(m, rim); base = np.array([0.86, 0.81, 0.68]) * (0.84 + 0.2 * di[..., None]); col = base * (1 - ink[..., None]) + np.array([0.035, 0.055, 0.11]) * ink[..., None]
        bare = np.clip((np.clip(1 - e / 20, 0, 1) * 1.15 + ch - 1.08) * 14, 0, 1)[..., None]; col = col * (1 - bare) + np.array([0.13, 0.075, 0.05]) * bare; sheet[y0:y0 + c, x0:x0 + c, :3] = col; sheet[y0:y0 + c, x0:x0 + c, 3] = 1
        glow = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)), np.float32) / 255; ringd = np.hypot(xx - c / 2 + 0.5, yy - c / 2 + 0.5); r = np.clip(1 - abs(ringd - 121) / 3, 0, 1); a = np.maximum(m, r); lamps[y0:y0 + c, x0:x0 + c, :3] = np.array([1, 0.72, 0.3]) * np.clip(a + 0.0, 0, 1)[..., None] + np.array([0.16, 0.08, 0.02]) * (1 - a[..., None]) * (1 + glow[..., None]); lamps[y0:y0 + c, x0:x0 + c, 3] = (ringd < 124)
    save(sheet, 'T_QuestPlates_BC.png'); save(lamps, 'T_QuestMap_BC.png')

def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name), optimize=True)

def paper(name, w, h, tone, age, burnt=(0, 0, 0, 0), folds=(), rough=0.0):
    """burnt: how far the fire has come in from left, right, top, bottom, as a share of the width."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); cloud = noise(w, h, w // 3); fine = noise(w, h, 6, 2); mid = noise(w, h, w // 9); col = np.array(tone)[None, None] * (0.8 + 0.28 * cloud + 0.1 * (fine - 0.5))[..., None]
    e = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)) / w; col *= (1 - age * np.clip(1 - e / 0.12, 0, 1) ** 1.5 * (0.6 + 0.6 * mid))[..., None]; stain = np.clip((cloud - 0.6) * 5, 0, 1); col *= (1 - 0.18 * age * stain)[..., None]
    for axis, at in folds: d = abs((yy / h if axis == 'y' else xx / w) - at) * (h if axis == 'y' else w); col *= (1 - 0.2 * np.exp(-(d / 2.2) ** 2) + 0.08 * np.exp(-((d - 5) / 3) ** 2))[..., None]
    alpha = np.ones((h, w), np.float32); jag = (mid * 0.75 + fine * 0.25)
    if any(burnt):
        L, R, T, B = burnt; far = np.minimum(np.minimum(xx / w - L * jag * 2 if L else 9 * np.ones_like(xx), 1 - xx / w - R * jag * 2 if R else 9 * np.ones_like(xx)), np.minimum(yy / w - T * jag * 2 if T else 9 * np.ones_like(xx), (h - yy) / w - B * jag * 2 if B else 9 * np.ones_like(xx))); alpha = np.clip(far * w / 2, 0, 1); char = np.clip(1 - far / 0.07, 0, 1); col = col * (1 - 0.93 * char[..., None] ** 1.3) + np.array([0.16, 0.07, 0.02]) * (np.clip(1 - abs(far - 0.06) / 0.05, 0, 1) * 0.25)[..., None]
    elif rough: far = e - rough * jag; alpha = np.clip(far * w / 2 + 0.5, 0, 1)
    save(np.dstack([col, alpha]), name)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); plates()
    paper('T_QuestLetter_BC.png', 768, 1024, (0.84, 0.74, 0.55), 0.55, burnt=(0, 0.045, 0, 0.12), folds=(('y', 0.34), ('y', 0.67)))
    paper('T_QuestNewspaper_BC.png', 768, 1024, (0.78, 0.71, 0.56), 0.6, folds=(('y', 0.5), ('x', 0.5)), rough=0.012)
    paper('T_QuestCard_BC.png', 512, 342, (0.86, 0.82, 0.7), 0.4)
    paper('T_QuestPhotograph_BC.png', 768, 544, (0.8, 0.74, 0.62), 0.5)
