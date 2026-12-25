"""The record on the free gramophone was a photograph with a real company's label. Paints one of our own over it: MOTH & LANTERN, a company that never was. props.sh runs it after the model.   S/venv/bin/python label.py <T_Gramophone_BC.jpg>"""
import math, os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)) + '/../..'); from where import RAW
f = sys.argv[1]; im = Image.open(f).convert('RGB'); k = im.width / 1024; CX, CY, R, L = 557.5 * k, 656 * k, 104.5 * k, 31 * k; Z = 16; n = int(R * 2 + 6); N = n * Z; c = N / 2
y, x = np.mgrid[0:N, 0:N].astype(np.float32); x -= c; y -= c; r = np.hypot(x, y) / Z / k; a = np.arctan2(y, x); rng = np.random.default_rng(3); ring = np.interp(r, np.arange(0, 110, .25), rng.random(440))
v = 25 + 5 * ring + 22 * np.maximum(0, np.cos(2 * (a - .75))) ** 9 + 9 * np.maximum(0, np.cos(2 * (a - 2.0))) ** 14; v *= np.where((r > 99) | (np.abs(r - 58) < .7) | (np.abs(r - 78) < .6), .62, 1); v = np.where(r < 38, 21, v)          # grooves, two gaps between the pieces, light on the lacquer
disc = Image.fromarray(np.dstack([v, v, v * 1.02]).clip(0, 255).astype(np.uint8)); d = ImageDraw.Draw(disc); CREAM, WINE, GOLD = (214, 198, 160), (74, 20, 24), (168, 128, 62); q = L * Z
def ball(rad, fill): d.ellipse((c - rad, c - rad, c + rad, c + rad), fill=fill)
ball(q, CREAM); ball(q * .955, WINE); ball(q * .92, GOLD); ball(q * .90, WINE); font = lambda s, n='Righteous-Regular': ImageFont.truetype(f'{RAW}/fonts/{n}.ttf', int(q * s))
def arc(text, rad, mid, size, col, out=True):
    """Letters along a circle, their feet to the middle (out) or their heads."""
    F = font(size); w = [F.getlength(ch) for ch in text]; at = mid - sum(w) / rad / 2 * (1 if out else -1)
    for ch, l in zip(text, w):
        at += l / rad / 2 * (1 if out else -1); g = Image.new('L', (int(q * .6),) * 2); ImageDraw.Draw(g).text((g.width / 2, g.height / 2), ch, font=F, fill=255, anchor='mm'); g = g.rotate(-math.degrees(at) - (90 if out else -90), Image.BICUBIC); disc.paste(col, (int(c + rad * math.cos(at) - g.width / 2), int(c + rad * math.sin(at) - g.height / 2)), g); at += l / rad / 2 * (1 if out else -1)
arc('MOTH & LANTERN', q * .70, -math.pi / 2, .235, CREAM); arc('WALTZES  FOR  A  LONG  NIGHT', q * .76, math.pi / 2, .10, GOLD, False)
s = lambda px, py: (c + px * q, c + py * q)      # a lantern left of the hole, a moth right of it
d.rounded_rectangle((*s(-.47, -.13), *s(-.27, .17)), q * .03, outline=CREAM, width=int(q * .022)); d.polygon([s(-.49, -.13), s(-.25, -.13), s(-.31, -.22), s(-.43, -.22)], fill=CREAM); d.arc((*s(-.43, -.34), *s(-.31, -.18)), 180, 360, fill=CREAM, width=int(q * .02)); d.ellipse((*s(-.405, -.03), *s(-.335, .11)), fill=(232, 170, 70)); d.rectangle((*s(-.50, .17), *s(-.24, .21)), fill=CREAM)
for m in (-1, 1): d.polygon([s(.37, -.05), s(.37 + m * .19, -.17), s(.37 + m * .17, .03), s(.37, .05)], fill=CREAM); d.polygon([s(.37, .02), s(.37 + m * .13, .05), s(.37 + m * .07, .16), s(.37, .10)], fill=GOLD); d.line([s(.37, -.10), s(.37 + m * .05, -.19)], fill=CREAM, width=int(q * .014))
d.ellipse((*s(.345, -.11), *s(.395, .14)), fill=(120, 92, 60)); d.text(s(0, .36), 'SIDE TWO', font=font(.10), fill=CREAM, anchor='mm'); ball(q * .075, (12, 12, 12))
m = Image.new('L', (N, N)); ImageDraw.Draw(m).ellipse((c - R * Z, c - R * Z, c + R * Z, c + R * Z), fill=255); flip = Image.FLIP_TOP_BOTTOM; disc, m = [i.transpose(flip).resize((n, n), Image.LANCZOS) for i in (disc, m)]      # the model has it upside down in its picture
im.paste(disc, (int(round(CX - n / 2)), int(round(CY - n / 2))), m); im.save(f, quality=94); print('painted', f)
