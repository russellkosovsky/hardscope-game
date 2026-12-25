#!/usr/bin/env python3
"""Would a player see it? Compares pictures the way an eye 60 cm from a 16 inch MacBook Pro does (105 pixels per degree), in steps of lightness from 0 = black to 100 = white, after the eye's own blur. Side by side people begin to notice about 2.
  edges.py motion <dir of EdgeLook>       still = distance to the finest picture, crawl = how much of that distance keeps changing while the camera moves (an eye that follows the thing, 33 ms per impression). m1 (no MSAA) shows what an obvious fault scores
  edges.py pairs <dir of PairLook> <name> [sheet.jpg]   the places where NN_a.png and NN_<name>.png differ most, side by side at screen size
Needs numpy and Pillow: S/venv/bin/python -I."""
import glob, os, sys
import numpy as np
from PIL import Image, ImageDraw
PPD, SIDE = 105.0, 448
K = np.exp(-0.5 * (np.arange(-5, 6) / (0.0154 * PPD)) ** 2).astype(np.float32); K /= K.sum()  # what the eye still separates (the filter for lightness from NVIDIA's FLIP)
def light(rgb):
    """Lightness from 0 (black) to 100 (white), after the eye's own blur."""
    x = rgb.astype(np.float32) / 255; x = np.where(x <= 0.04045, x / 12.92, ((x + 0.055) / 1.055) ** 2.4) @ np.array([0.2126, 0.7152, 0.0722], np.float32) + 0.004  # the screen's own reflections
    for ax in (0, 1): y = np.pad(x, [(5, 5) if a == ax else (0, 0) for a in (0, 1)], 'edge'); x = sum(k * np.take(y, range(o, o + x.shape[ax]), ax) for o, k in enumerate(K))
    return np.where(x > 0.008856, 116 * np.cbrt(x) - 16, 903.3 * x)
def path(ref):
    """Where the picture went from step to step, whole pixels."""
    out = [(0, 0)]; a = np.fft.rfft2(ref[0] - ref[0].mean())
    for y in ref[1:]:
        c = np.fft.irfft2(np.conj(a) * np.fft.rfft2(y - y.mean()), y.shape); v, u = np.unravel_index(c.argmax(), c.shape); out.append((v - SIDE * (v > SIDE // 2), u - SIDE * (u > SIDE // 2)))
    return out
def motion(d):
    kinds = ['m4', 'm2', 'm1', 'm4s', 'm2b']; tiles = []; total = {k: [] for k in kinds}
    print('place  shift   ' + ''.join(f'{k + " still/crawl":>18}' for k in kinds) + '   (99th percentile of the window)')
    for best in sorted(glob.glob(f'{d}/*_best.raw')):
        n = os.path.basename(best)[:-9]; read = lambda k: np.fromfile(f'{d}/{n}_{k}.raw', np.uint8).reshape(-1, SIDE, SIDE, 3)[:, ::-1]; ref = [light(x) for x in read('best')]; way = path(ref); way = way if max(max(abs(v), abs(u)) for v, u in way) < 96 else [(0, 0)] * len(way); m = 16 + max(max(abs(v), abs(u)) for v, u in way); row = f'{n:<6} {way[-1][1]:>3},{way[-1][0]:<3}  '
        for k in kinds:
            e = np.stack([np.roll(light(x) - r, (-v, -u), (0, 1)) for x, r, (v, u) in zip(read(k), ref, way)])[:, m:-m, m:-m]; e4 = np.stack([e[i:i + 4].mean(0) for i in range(len(e) - 3)]); s, c = np.percentile(np.abs(e4).mean(0), 99), np.percentile(e4.std(0), 99); total[k].append((s, c)); row += f'{s:>10.1f} /{c:>6.1f}'
        print(row); o = SIDE // 2 - 56; crop = [read(k)[8][o:o + 112, o:o + 112] for k in ['best', 'm4', 'm2', 'm1']]; tiles.append(np.concatenate([np.kron(c, np.ones((3, 3, 1), np.uint8)) for c in crop], 1))
    print('mean           ' + ''.join(f'{np.mean([a for a, _ in total[k]]):>10.1f} /{np.mean([b for _, b in total[k]]):>6.1f}' for k in kinds)); Image.fromarray(np.concatenate(tiles)).save(f'{d}/edges.jpg', quality=92)
def one(job):
    a, b = job; x, y = (np.asarray(Image.open(f).convert('RGB')) for f in (a, b)); lx, ly = light(x), light(y); e = np.abs(ly - lx); h, w = (s // 224 * 224 for s in e.shape); t = (np.maximum(e[:h, :w] - 1, 0) ** 2).reshape(h // 224, 224, w // 224, 224).mean((1, 3)) ** 0.5; v, u = np.unravel_index(t.argmax(), t.shape)
    v = min(max(int(v) * 224 - 80, 0), x.shape[0] - 384); u = min(max(int(u) * 224 - 200, 0), x.shape[1] - 640); return float(t.max()), os.path.basename(a)[:2], float((e > 2).mean() * 100), float((e > 5).mean() * 100), x[v:v + 384, u:u + 640], y[v:v + 384, u:u + 640], v, u
def pairs(d, name, sheet=None):
    jobs = [(a, a.replace('_a.png', f'_{name}.png')) for a in sorted(glob.glob(f'{d}/*_a.png'))]
    rows = sorted((one(j) for j in jobs if os.path.exists(j[1])), key=lambda r: -r[0])
    for r in rows: print(f'{r[1]}: worst spot {r[0]:.1f} at {r[7]},{r[6]}; {r[2]:.1f} % of the picture above 2, {r[3]:.1f} % above 5')
    if sheet:
        out = Image.fromarray(np.concatenate([np.concatenate([r[4], np.full((384, 8, 3), 255, np.uint8), r[5]], 1) for r in rows[:6]])); p = ImageDraw.Draw(out)
        for i, r in enumerate(rows[:6]): p.text((6, i * 384 + 4), f'{r[1]} now | {name}', fill=(255, 255, 0))
        out.save(sheet, quality=90)
if __name__ == '__main__':
    if sys.argv[1:2] == ['motion']: motion(sys.argv[2])
    elif sys.argv[1:2] == ['pairs']: pairs(*sys.argv[2:])
    else: sys.exit(__doc__)
