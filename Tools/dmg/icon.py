#!/usr/bin/env python3
"""Draws the icon of the disk image (Tools/dmg/disk.icns): a small drive with the game's scope on it, so that it is not mistaken for the game itself. Needs Pillow; run it again only to change the look.
  python3 Tools/dmg/icon.py [look.png]
make_dmg.sh puts it on the disk that appears when the image is opened, and on the file."""
import os, subprocess, sys, tempfile
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
here = os.path.dirname(os.path.abspath(__file__)); ui = os.path.join(here, '../../Assets/Game/UI'); N, K = 1024, 2
def s(*v): return tuple(int(round(x * K)) for x in v)
def fade(top, bottom): # a picture that goes from one colour to the other, from above to below
    g = Image.linear_gradient('L').resize((N * K, N * K)); return Image.composite(Image.new('RGB', g.size, bottom), Image.new('RGB', g.size, top), g)
def shape(box, r):
    m = Image.new('L', (N * K, N * K)); ImageDraw.Draw(m).rounded_rectangle(s(*box), s(r)[0], fill=255); return m
def band(y0, y1): m = Image.new('L', (N * K, N * K)); ImageDraw.Draw(m).rectangle(s(0, y0, N, y1), fill=255); return m
def draw():
    im = Image.new('RGBA', (N * K, N * K)); body = (150, 84, 874, 924); whole = shape(body, 108); face = 772
    soft = ImageChops.offset(whole, 0, s(14)[0]).filter(ImageFilter.GaussianBlur(s(16)[0])); im.paste((0, 0, 0, 255), (0, 0), soft.point(lambda v: int(v * .42)))
    im.paste(fade((226, 228, 230), (158, 162, 166)), (0, 0), whole)                                                    # the lid
    front = ImageChops.multiply(whole, band(face, N)); im.paste(fade((78, 82, 86), (34, 36, 39)), (0, 0), front)       # the side that faces us
    edge = ImageChops.subtract(whole, ImageChops.offset(whole, 0, s(5)[0])); im.paste((250, 251, 252, 255), (0, 0), edge)
    im.paste((244, 245, 246, 255), (0, 0), ImageChops.multiply(whole, band(face - 5, face))); im.paste((22, 24, 26, 255), (0, 0), ImageChops.multiply(whole, band(face, face + 4)))
    app = Image.open(f'{ui}/Icon/AppIcon.png').convert('RGBA'); r, R = 343, 300; scope = app.crop((512 - r, 512 - r, 512 + r, 512 + r)).resize(s(2 * R, 2 * R), Image.LANCZOS); hole = Image.new('L', scope.size); ImageDraw.Draw(hole).ellipse((K, K, scope.width - K, scope.height - K), fill=255)
    at = s(512 - R, 432 - R); under = Image.new('L', im.size); under.paste(hole, (at[0], at[1] + s(10)[0])); im.paste((0, 0, 0, 255), (0, 0), under.filter(ImageFilter.GaussianBlur(s(12)[0])).point(lambda v: int(v * .55))); im.paste(scope, at, hole)
    d = ImageDraw.Draw(im); d.text(s(204, 850), 'HARDSCOPE', font=ImageFont.truetype(f'{ui}/Fonts/HS-Display.ttf', s(74)[0]), fill=(236, 233, 225, 255), anchor='lm')
    lamp = Image.new('L', im.size); ImageDraw.Draw(lamp).ellipse(s(796, 834, 828, 866), fill=255); im.paste((242, 165, 46, 255), (0, 0), lamp.filter(ImageFilter.GaussianBlur(s(12)[0])).point(lambda v: int(v * .7))); im.paste((255, 196, 92, 255), (0, 0), lamp)
    return im.resize((N, N), Image.LANCZOS)
pic = draw()
with tempfile.TemporaryDirectory() as t:
    os.mkdir(t + '/d.iconset')
    for z in (16, 32, 128, 256, 512):
        for k in (1, 2): pic.resize((z * k, z * k), Image.LANCZOS).save(f'{t}/d.iconset/icon_{z}x{z}{"@2x" if k > 1 else ""}.png')
    subprocess.run(['iconutil', '-c', 'icns', t + '/d.iconset', '-o', here + '/disk.icns'], check=True)
if len(sys.argv) > 1: pic.save(sys.argv[1])
print(here + '/disk.icns', os.path.getsize(here + '/disk.icns'), 'bytes')
