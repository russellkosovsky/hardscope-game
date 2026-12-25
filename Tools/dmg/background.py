#!/usr/bin/env python3
"""Draws the picture behind the icons of the disk image (Tools/dmg/background.tiff, normal and Retina). Needs Pillow; run it again only to change the look."""
import os, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFilter, ImageFont
here = os.path.dirname(os.path.abspath(__file__)); game = os.path.join(here, '../../Assets/Game/UI'); W, H = 720, 480
INK, PAPER, AMBER = (11, 14, 15), (236, 233, 225), (242, 165, 46)
def draw(k):
    s = lambda v: int(round(v * k)); pic = Image.open(f'{game}/Previews/MP_Drydock.png').convert('RGB').resize((1920, 1080), Image.LANCZOS); r = max(W * k / pic.width, H * k / pic.height); pic = pic.resize((round(pic.width * r), round(pic.height * r)), Image.LANCZOS).crop((0, s(105), s(W), s(105) + s(150))); im = Image.new('RGB', (s(W), s(H)), (136, 141, 140))
    im.paste(Image.blend(pic.filter(ImageFilter.GaussianBlur(1.2 * k)), Image.new('RGB', pic.size, INK), 0.7), (0, 0)); d = ImageDraw.Draw(im); font = lambda f, z: ImageFont.truetype(f'{game}/Fonts/HS-{f}.ttf', s(z))
    d.text((s(40), s(30)), 'HARDSCOPE', font=font('Display', 46), fill=PAPER); d.rectangle((0, s(92), s(300), s(95)), fill=AMBER)
    d.text((s(40), s(106)), 'Drag it onto Applications, then open it from there.', font=font('Text', 17), fill=PAPER)
    # Finder writes the names in black or white depending on the Mac's appearance: a middle grey carries both.
    d.rectangle((0, s(150), s(W), s(151)), fill=PAPER)
    y = s(226); d.line((s(300), y, s(410), y), fill=INK, width=s(5)); d.polygon([(s(408), y - s(13)), (s(432), y), (s(408), y + s(13))], fill=INK)
    d.rectangle((s(40), s(326), s(W - 40), s(327)), fill=(104, 110, 109))
    d.text((s(240), s(364)), 'The first time, macOS will refuse to open it.', font=font('Display', 22), fill=INK); d.text((s(240), s(396)), 'Read here what to click then (one minute), and what the keys are.', font=font('Text', 17), fill=INK); return im
with tempfile.TemporaryDirectory() as t:
    for k in (1, 2): draw(k).save(f'{t}/{k}.png', dpi=(72 * k, 72 * k))
    subprocess.run(['tiffutil', '-cathidpicheck', f'{t}/1.png', f'{t}/2.png', '-out', f'{here}/background.tiff'], check=True, stdout=subprocess.DEVNULL)
    if len(sys.argv) > 1: draw(2).save(sys.argv[1])
