#!/usr/bin/env python3
"""A picture for docs/making-of: joins, cuts and labels pictures and saves one JPEG of at most 200 KB, without any data about where it was made.

  python3 Tools/making_of/picture.py docs/making-of/pictures/name.jpg before.png after.png --label "Before" "After"
  ... --columns 2          so many side by side (default: all in one row)
  ... --crop 0,0.1,1,0.9   the part to keep: left, top, right, bottom, from 0 to 1. Once for all pictures, or once for each
  ... --width 1600         width of the result

Needs Pillow (pip install pillow). One moment of a film: Tools/review/film picture film.mp4 moment.png 120"""
import argparse, io
from PIL import Image, ImageDraw, ImageFont

LIMIT = 200_000
p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
p.add_argument('out'); p.add_argument('pictures', nargs='+'); p.add_argument('--label', nargs='*', default=[]); p.add_argument('--columns', type=int); p.add_argument('--crop', nargs='*', default=[]); p.add_argument('--width', type=int, default=1600); p.add_argument('--gap', type=int, default=6)
o = p.parse_args(); columns = o.columns or len(o.pictures); cell = (o.width - o.gap * (columns - 1)) // columns; cells = []
for i, path in enumerate(o.pictures):
    im = Image.open(path).convert('RGB'); crop = o.crop[min(i, len(o.crop) - 1)] if o.crop else None
    if crop: l, t, r, b = (float(v) for v in crop.split(',')); im = im.crop((round(l * im.width), round(t * im.height), round(r * im.width), round(b * im.height)))
    cells.append(im.resize((cell, round(im.height * cell / im.width)), Image.LANCZOS))
    if i < len(o.label) and o.label[i]:
        try: font = ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc', max(15, o.width // 70), index=1)
        except OSError: font = ImageFont.load_default()
        d = ImageDraw.Draw(cells[-1], 'RGBA'); x0, y0, x1, y1 = d.textbbox((0, 0), o.label[i], font=font); pad = max(6, o.width // 170)
        d.rectangle((0, 0, x1 - x0 + 2 * pad, y1 - y0 + 2 * pad), fill=(0, 0, 0, 175)); d.text((pad - x0, pad - y0), o.label[i], font=font, fill=(255, 255, 255, 255))
rows = [cells[i:i + columns] for i in range(0, len(cells), columns)]; heights = [max(c.height for c in r) for r in rows]
sheet = Image.new('RGB', (o.width, sum(heights) + o.gap * (len(rows) - 1)), (255, 255, 255)); y = 0
for r, h in zip(rows, heights):
    for k, c in enumerate(r): sheet.paste(c, (k * (cell + o.gap), y))
    y += h + o.gap
while True:
    for quality in range(88, 55, -4):
        b = io.BytesIO(); sheet.save(b, 'JPEG', quality=quality, optimize=True, progressive=True)
        if b.tell() <= LIMIT: open(o.out, 'wb').write(b.getvalue()); print(f'{o.out}: {sheet.width} x {sheet.height}, quality {quality}, {b.tell() / 1000:.0f} KB'); raise SystemExit
    sheet = sheet.resize((sheet.width * 9 // 10, sheet.height * 9 // 10), Image.LANCZOS)
