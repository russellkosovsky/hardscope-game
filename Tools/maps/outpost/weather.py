"""Bleaches and dusts the borrowed props so they belong in one desert. Runs after props.sh; a prop already done (marked in its prop.json) is skipped.  $VENV/python weather.py"""
import glob, json, os, numpy as np
from PIL import Image, ImageFilter
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Game/Maps/Outpost/Props'); DUST = np.array([.60, .475, .335], np.float32)
#        name             colour x           dust  saturation
JOBS = {'BTR': ((2.1, 1.9, 1.5), .38, .8), 'TruckBox': ((1.05, .98, .86), .22, .6), 'TruckUral': ((1.15, 1.05, .9), .20, .9), 'BarrelRust': ((.62, .55, .5), .35, .55), 'BarrelBlue': ((.8, .85, .8), .32, .55), 'Barrel3': ((.9, .85, .8), .25, .7),
        'PickupArmed': ((.92, .93, .80), .30, .05), 'PortaToilet': ((.85, .88, .85), .30, .6), 'GeneratorTrailer': ((.85, .8, .75), .28, .65), 'LightTower': ((.9, .85, .8), .28, .65), 'CarBurnt': ((.62, .55, .5), .22, .75), 'TyreStack': ((1.5, 1.4, 1.25), .22, .8), 'TyreOld': ((1.3, 1.2, 1.1), .25, .8), 'WaterTote': ((.95, .9, .82), .22, .8), 'AntennaMast': ((1, .95, .9), .15, .8), 'SatDish': ((.85, .8, .72), .22, .7),
        'ShrubLeafA': ((2.3, 1.75, 1.2), .15, .6), 'ShrubDryA': ((1.5, 1.3, 1.05), .10, .75), 'FuelTanks': ((1.05, .95, .85), .15, .85), 'GeneratorOld': ((1.2, 1.05, .9), .2, .85), 'Compressor': ((1.1, 1, .9), .2, .85), 'GasBottle': ((.8, .78, .72), .2, .7), 'Extinguisher': ((.8, .7, .65), .1, .8), 'Boulder02': ((1.08, 1.0, .9), .22, .45), 'Boulder03': ((1.08, 1.0, .9), .22, .45), 'Boulder04': ((1.08, 1.0, .9), .22, .45), 'Boulder05': ((1.08, 1.0, .9), .22, .45), 'Boulder06': ((1.08, 1.0, .9), .22, .45)}
def noise(n, seed): r = np.random.default_rng(seed); o = 0; [o := o + np.asarray(Image.fromarray((r.random((k, k)) * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)).astype(np.float32) / 255 * a for k, a in ((6, .5), (24, .3), (96, .2))]; return o
for name, (mul, dust, sat) in JOBS.items():
    j = f'{P}/{name}/prop.json'; d = json.load(open(j)); key = [list(mul), dust, sat]
    if d.get('weathered') == key: continue
    if d.get('weathered'): print('already weathered differently; remake it first:', name); continue
    for m in d['materials']:
        if m.get('color'): c = np.array(m['color'][:3]); g = c.mean(); c = (g + (c - g) * sat) * mul; m['color'][:3] = [float(x) for x in np.clip(c * (1 - dust) + DUST * dust, 0, 1)]
        if not m.get('bc'): continue
        f = f'{P}/{name}/{m["bc"]}'; im = Image.open(f); a = np.asarray(im).astype(np.float32) / 255; c = a[..., :3]
        if name.startswith('ShrubDry') and f.endswith('png') and a.shape[-1] == 4 and a[..., 3].min() > .9:  # the scan's cut-out mask is a separate file; the background is black
            k = np.clip((c.max(-1) - .035) / .06, 0, 1); a = a.copy(); a[..., 3] = k; mean = c[k > .9].mean(0); c = np.where(k[..., None] > .5, c, mean); m['alpha'] = 'MASK'; m['cutoff'] = .4; m['doubleSided'] = True
        g = c.mean(-1, keepdims=True); c = (g + (c - g) * sat) * np.array(mul, np.float32); k = np.clip(dust * (.35 + 1.3 * np.asarray(Image.fromarray((noise(512, len(name)) * 255).clip(0, 255).astype(np.uint8)).resize(im.size)).astype(np.float32) / 255), 0, .9)[..., None]; c = c * (1 - k) + DUST * k
        a = np.concatenate([np.clip(c, 0, 1), a[..., 3:]], -1); Image.fromarray((a * 255).astype(np.uint8)).save(f, **({'quality': 92} if f.endswith('jpg') else {}))
    d['weathered'] = key; json.dump(d, open(j, 'w'), indent=1)
# the bag atlas has empty corners that show at the tips of the seams
f = f'{P}/Bags_Wall2/T_Bags_Wall2'; a = np.asarray(Image.open(f + '_BC.jpg').convert('RGB')).astype(np.float32); hole = a.max(-1) < 14
if hole.any():
    b = a.copy(); w = (~hole).astype(np.float32); blur = lambda x: np.asarray(Image.fromarray(x.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(24))).astype(np.float32); W = blur(w * 255) / 255; fill = np.stack([blur(a[..., i] * w) for i in range(3)], -1) / np.maximum(W, .02)[..., None]; fill = np.where(W[..., None] > .02, fill, a[~hole].mean(0)); b[hole] = fill[hole]; Image.fromarray(b.clip(0, 255).astype(np.uint8)).save(f + '_BC.jpg', quality=92)
    n = np.asarray(Image.open(f + '_N.png').convert('RGB')).copy(); n[np.asarray(n).max(-1) < 60] = (128, 128, 255); Image.fromarray(n).save(f + '_N.png'); print('bag atlas filled', hole.mean())
# keep the repo lean: masks hold little detail, small things need little
def shrink(f, n):
    im = Image.open(f)
    if max(im.size) > n: im.load(); k = n / max(im.size); im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS).save(f)
for j in glob.glob(P + '/*/prop.json'):
    d = json.load(open(j)); small = max(d['size']) < 1.3
    for f in glob.glob(os.path.dirname(j) + '/T_*.png'):
        if f.endswith('_MAS.png'): shrink(f, 512)
        elif f.endswith('_N.png') and small: shrink(f, 512)
for f in glob.glob(P + '/../Surfaces/*/T_*_MAS.png'): shrink(f, 1024)
print('ok')
