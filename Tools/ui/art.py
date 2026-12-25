"""Renders every icon, medal and emblem and packs them into two sheets with an index the Unity importer reads.
  <venv>/bin/python -I Tools/ui/art.py [icons] [medals] [--sheet out/dir]      then in Unity: Hardscope/UI/Build Assets
To add an icon: write a function in glyphs.py and add it to HUD. To add a medal: medals.py, TURRET."""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from PIL import Image
import draw, emblems, icons, medals
OUT = os.path.join(HERE, '..', '..', 'Assets/Game/UI/Art'); os.makedirs(OUT, exist_ok=True); GAP = 8

def pack(ims, name, width):
    x = y = GAP; row = 0; place = {}
    for k, im in sorted(ims.items(), key=lambda e: (-e[1].height, -e[1].width, e[0])):
        if x + im.width + GAP > width: x = GAP; y += row + GAP; row = 0
        place[k] = (x, y); x += im.width + GAP; row = max(row, im.height)
    h = 1
    while h < y + row + GAP: h *= 2
    solid = name == 'T_Icons'; sheet = Image.new('RGBA', (width, h), (255, 255, 255, 0) if solid else (0, 0, 0, 0))
    for k, (px, py) in place.items(): sheet.paste(ims[k], (px, py))
    sheet.save(f'{OUT}/{name}.png', optimize=True)
    # Unity counts rows from the bottom
    json.dump({'sprites': [dict(name=k, x=px, y=h - py - ims[k].height, w=ims[k].width, h=ims[k].height) for k, (px, py) in sorted(place.items())]}, open(f'{OUT}/{name}.json', 'w'), indent=0)
    print(name, len(ims), 'sprites in', sheet.size)

args = sys.argv[1:]; view = args[args.index('--sheet') + 1] if '--sheet' in args else None; what = [a for a in args if a in ('icons', 'medals')] or ['icons', 'medals']
if 'icons' in what:
    a = icons.render(); pack(a, 'T_Icons', 1024)
    if view: draw.sheet(list(a.values()), f'{view}/icons.png', labels=list(a))
if 'medals' in what:
    a = {**medals.render(), **emblems.render()}; pack(a, 'T_Medals', 2048)
    if view: draw.sheet(list(a.values()), f'{view}/medals.png', cell=200, cols=9, labels=list(a))
