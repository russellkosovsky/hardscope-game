"""Judges the pictures of ZmShowcase: how much of each thing is burnt out, how far it stands out from what is behind it, and contact sheets.
usage: sheet.py dir out_prefix [regex] [-v]     (needs Pillow and numpy; -v prints every picture, not only the doubtful ones)
A sheet has one row per thing: before the power close and far, after the power close and far. Far pictures show the middle half of the screen.
Blackridge's film curve turns white light of 1.0 into 228, 1.6 into 238, 3.2 into 248 (measured with known colours)."""
import os, re, sys, numpy as np
from PIL import Image, ImageDraw
every = '-v' in sys.argv; args = [a for a in sys.argv[1:] if a != '-v']; d, out = args[:2]; want = re.compile(args[2] if len(args) > 2 else ''); W, H = 400, 300; things = {}; loose = []
def cut(im, box, grow):
    (w, h), (x0, y0, x1, y1) = im.size, box; dx, dy = (x1 - x0) * grow, (y1 - y0) * grow
    return [int(max(0, x0 - dx) * w), int(max(0, y0 - dy) * h), int(np.ceil(min(1, x1 + dx) * w)), int(np.ceil(min(1, y1 + dy) * h))]
for line in open(f'{d}/where.txt'):
    name, *box = line.rsplit(' ', 4); box = [float(v) for v in box]
    if not want.search(name): continue
    im = Image.open(f'{d}/{name}.png').convert('RGB'); a = np.asarray(im).astype(float); x0, y0, x1, y1 = cut(im, box, 0); X0, Y0, X1, Y1 = cut(im, box, 0.5); own = a[y0:y1, x0:x1]
    if own.size == 0: print(f'{name:34s} not in the picture'); continue
    lum = own @ (0.2126, 0.7152, 0.0722); ring = np.ones(a.shape[:2], bool); ring[y0:y1, x0:x1] = False; around = (a @ (0.2126, 0.7152, 0.0722))[Y0:Y1, X0:X1][ring[Y0:Y1, X0:X1]]; back = np.median(around) if around.size else 0
    white = (own.min(2) >= 222).mean() * 100; lit = np.percentile(lum, 95); flag = '  <-- burnt' if white > 3 else '  <-- drowns' if lit - back < 28 else ''
    if every or flag: print(f'{name:34s} white {white:5.1f}%  bright parts {lit:4.0f}  mean {lum.mean():4.0f}  behind {back:4.0f}{flag}')
    if name.endswith('_far'): cx, cy = min(max((box[0] + box[2]) / 2, 0.25), 0.75), min(max((box[1] + box[3]) / 2, 0.25), 0.75); w, h = im.size; im = im.crop((int((cx - 0.25) * w), int((cy - 0.25) * h), int((cx + 0.25) * w), int((cy + 0.25) * h)))
    tile = im.resize((W, H), Image.LANCZOS); ImageDraw.Draw(tile).text((6, 4), name + flag, fill=(255, 235, 150))
    if m := re.fullmatch(r'(.+?)_(.*)_(near|far)', name): things.setdefault(m[1], {})[(m[2], m[3])] = tile
    else: loose.append(tile)
rows = []
for name, tiles in things.items():
    keys = list(tiles); rows += [[tiles[k] for k in keys[i:i + 4]] for i in range(0, len(keys), 4)]
rows += [loose[i:i + 4] for i in range(0, len(loose), 4)]
for s in range(0, len(rows), 5):
    part = rows[s:s + 5]; sheet = Image.new('RGB', (4 * W, len(part) * H))
    for y, row in enumerate(part):
        for x, tile in enumerate(row): sheet.paste(tile, (x * W, y * H))
    path = f'{out}{s // 5}.jpg'; sheet.save(path, quality=90); print('sheet', path)
