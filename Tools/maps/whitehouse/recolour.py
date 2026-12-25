"""recolour.py <Prop> cloth|green|all|heli r,g,b : gives the cloth of a prop made by prop.py another colour (sRGB 0-1). cloth = pale grey parts, green = green parts, all = everything, heli = green parts, and then soot over all of it."""
import glob, os, sys, colorsys
import numpy as np
from PIL import Image, ImageFilter
H = os.path.dirname(os.path.abspath(__file__)) + '/../../../Assets/Game/Maps/WhiteHouse/Props/'; n, how, col = sys.argv[1], sys.argv[2], np.array([float(x) for x in sys.argv[3].split(',')], np.float32)
for f in glob.glob(f'{H}{n}/T_{n}*_BC.jpg'):
    a = np.asarray(Image.open(f).convert('RGB'), np.float32) / 255; l = a @ np.array([.3, .59, .11], np.float32); hi, lo = a.max(-1), a.min(-1); s = (hi - lo) / (hi + 1e-3); st = lambda x, p, q: np.clip((x - p) / (q - p), 0, 1)
    m = dict(cloth=st(l, .34, .46) * st(s, .30, .18), green=st(a[..., 1] - a[..., 0], .005, .03), heli=st(a[..., 1] - a[..., 0], .01, .05), all=np.ones_like(l))[how]; m = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.GaussianBlur(1)), np.float32) / 255; ref = np.median(l[m > .5]) if (m > .5).any() else .5
    out = a * (1 - m[..., None]) + np.clip(col * (l / ref)[..., None] ** 1.25, 0, 1) * m[..., None]
    if how == 'heli': r = np.random.default_rng(3); k = a.shape[0]; no = sum(np.asarray(Image.fromarray((r.random((q, q)) * 255).astype(np.uint8)).resize((a.shape[1], k), Image.BICUBIC), np.float32) / 255 * w for q, w in ((6, .5), (17, .28), (60, .22))); out = out * (1 - .82 * st(no, .46, .72))[..., None]
    Image.fromarray((out * 255).astype(np.uint8)).save(f, quality=92); print('recoloured', n, f'{(m > .5).mean():.0%}')
