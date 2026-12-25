"""Paints lettering, brands and holes in the scan out of borrowed textures. Safe to run again: a texture already done is marked in its prop.json.  $VENV/python paint_out.py"""
import json, os, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Game/Maps/Outpost/Props')
def blur(x, r): return np.stack([np.asarray(Image.fromarray(x[..., i].clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) for i in range(x.shape[-1])], -1)
def grain(a, box):  # fine detail of a clean patch, mirrored so it can tile
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]; h = s - blur(s, 16); h = np.concatenate([h, h[:, ::-1]], 1); return np.concatenate([h, h[::-1]], 0)
def patch(a, box, hf, flat=None):
    """Replaces a rectangle by the tone above and below it plus grain, feathered at the edge. flat = a fixed colour instead (boards)."""
    x0, y0, x1, y1 = box; w, h = x1 - x0, y1 - y0; e = 8; u = np.linspace(0, 1, h)[:, None, None]
    if flat is None: top, bot = (blur(a[max(0, y - e):y + e, x0:x1], 6).mean(0, keepdims=True) for y in (max(e, y0 - e), min(a.shape[0] - e, y1 + e))); fill = top * (1 - u) + bot * u
    else: fill = np.ones((h, w, 1)) * np.array(flat, np.float32)
    fill = fill + np.tile(hf, (h // hf.shape[0] + 1, w // hf.shape[1] + 1, 1))[:h, :w]; m = np.minimum(np.minimum(np.arange(w), np.arange(w)[::-1])[None], np.minimum(np.arange(h), np.arange(h)[::-1])[:, None]).clip(0, 6)[..., None] / 6; a[y0:y1, x0:x1] = a[y0:y1, x0:x1] * (1 - m) + fill * m
def holes(a, below, tint=(1, 1, 1)):
    """Unscanned areas are black: grow the surroundings into them."""
    h = a.max(-1) < below; h = np.asarray(Image.fromarray((h * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5))) > 0; w = (~h).astype(np.float32)[..., None]; out = a.copy(); done = ~h
    for r in (6, 20, 60, 160):
        W = blur(w * 255, r) / 255; f = blur(a * w, r) / np.maximum(W, .01); new = h & ~done & (W[..., 0] > .06); out[new] = f[new] * np.array(tint); done |= new
    out[~done] = a[~h].mean(0) * np.array(tint); return out
def jersey(a):
    hf = grain(a, (100, 60, 300, 180))
    for b in ((305, 185, 565, 265), (620, 50, 775, 120), (185, 280, 475, 410), (148, 522, 325, 838), (645, 530, 760, 584), (470, 655, 740, 835), (880, 255, 930, 370), (622, 878, 668, 968)): patch(a, b, hf)
    return a * np.array([1.42, 1.34, 1.20])
def van(a):
    a = holes(a, 22, (1.15, .92, .78)); hf = grain(a, (170, 160, 230, 300)); board = np.median(a[200:350, 358:396].reshape(-1, 3), 0); patch(a, (354, 196, 398, 354), hf * .5, board); patch(a, (222, 36, 398, 82), hf); return a
for name, tex, fn in (('JerseyBarrier', 'T_JerseyBarrier_BC.jpg', jersey), ('VanRusty', 'T_VanRusty_BC.jpg', van)):
    j = f'{P}/{name}/prop.json'
    if not os.path.exists(j): continue
    d = json.load(open(j))
    if d.get('painted'): continue
    f = f'{P}/{name}/{tex}'; a = np.asarray(Image.open(f).convert('RGB')).astype(np.float32).copy(); Image.fromarray(fn(a).clip(0, 255).astype(np.uint8)).save(f, quality=92); d['painted'] = 1; json.dump(d, open(j, 'w'), indent=1); print('painted', name)

def clone(a, box, dx, dy, soft):
    """Covers a rectangle with the clean metal beside it, feathered at the edge."""
    x0, y0, x1, y1 = box; w, h = x1 - x0, y1 - y0; m = np.minimum(np.minimum(np.arange(w), np.arange(w)[::-1])[None], np.minimum(np.arange(h), np.arange(h)[::-1])[:, None]).clip(0, soft)[..., None] / soft; a[y0:y1, x0:x1] = a[y0:y1, x0:x1] * (1 - m) + a[y0 + dy:y1 + dy, x0 + dx:x1 + dx] * m
def powerbox(d):
    """A maker's name on the door and on the label of a breaker: the door gets a neutral plate of ours, the label stays blank."""
    f, g = f'{d}/T_PowerBox_BC.jpg', f'{d}/T_PowerBox_MAS.png'; a = np.asarray(Image.open(f).convert('RGB')).astype(np.float32).copy(); m = np.asarray(Image.open(g)).astype(np.float32).copy(); plate = (516, 525, 620, 549)
    clone(a, (503, 517, 632, 555), 0, -42, 4); clone(a, (459, 632, 475, 682), -13, 0, 2); clone(m, (250, 257, 316, 278), 0, -22, 3); clone(m, (228, 315, 238, 342), -8, 0, 2)
    big = 6; x0, y0, x1, y1 = plate; p = Image.new('RGB', ((x1 - x0) * big, (y1 - y0) * big), (186, 186, 180)); q = ImageDraw.Draw(p); font = ImageFont.truetype(os.path.join(P, '../../../UI/Fonts/HS-Text.ttf'), 13 * big); q.rectangle((big, big, p.width - big - 1, p.height - big - 1), outline=(60, 60, 60), width=big // 2)
    q.text((p.width / 2, p.height / 2), 'MAIN SUPPLY', font=font, fill=(44, 44, 46), anchor='mm'); p = np.asarray(p.rotate(180).resize((x1 - x0, y1 - y0), Image.LANCZOS)).astype(np.float32)
    dirt = blur(a, 1)[y0:y1, x0:x1].mean(-1, keepdims=True); a[y0:y1, x0:x1] = p * (dirt / dirt.mean()) ** 1.5; a[y1:y1 + 2, x0 + 1:x1 + 1] *= .72; m[y0 // 2:y1 // 2, x0 // 2:x1 // 2, 3] = 118
    Image.fromarray(a.clip(0, 255).astype(np.uint8)).save(f, quality=92); Image.fromarray(m.clip(0, 255).astype(np.uint8), Image.open(g).mode).save(g)
for map in ('Outpost', 'Blackridge'):
    d = f'{P}/../../{map}/Props/PowerBox'; j = f'{d}/prop.json'
    if not os.path.exists(j): continue
    q = json.load(open(j))
    if q.get('painted'): continue
    powerbox(d); q['painted'] = 1; json.dump(q, open(j, 'w'), indent=1); print('painted PowerBox in', map)

def plate(d):
    """The number plate of the armed pickup was the photograph of a real one. Its four fields become blank metal, in colour and in relief."""
    for f in ('BC.jpg', 'N.png'):
        f = f'{d}/T_PickupArmed_0_{f}'; a = np.asarray(Image.open(f).convert('RGB')).astype(np.float32).copy(); hf = grain(a, (100, 100, 260, 220)) * 2
        for x0, x1 in ((805, 890), (894, 1016)):
            for y0, y1 in ((882, 928), (930, 977)): q = a[y0:y1, x0:x1].reshape(-1, 3); light = q.mean(-1); patch(a, (x0, y0, x1, y1), hf, np.median(q[light > np.percentile(light, 55)] if f.endswith('jpg') else q, 0))
        im = Image.fromarray(a.clip(0, 255).astype(np.uint8)); im.save(f, quality=92) if f.endswith('jpg') else im.save(f, optimize=True)
d = f'{P}/PickupArmed'; j = f'{d}/prop.json'; q = json.load(open(j))
if not q.get('painted'): plate(d); q['painted'] = 1; json.dump(q, open(j, 'w'), indent=1); print('painted the plate of PickupArmed')

def radio(d):
    """A maker's name, three times on the field radio: plain paint."""
    for f in ('BC.jpg', 'MAS.png', 'N.png'):
        f = f'{d}/T_RadioSet_{f}'; im = Image.open(f); a = np.asarray(im).astype(np.float32).copy(); k = a.shape[0] / 1024; hf = grain(a, tuple(int(x * k) for x in (330, 40, 460, 200)))
        for b in ((368, 750, 398, 856), (483, 762, 516, 844), (926, 274, 1018, 342)): patch(a, tuple(int(round(x * k)) for x in b), hf)
        im = Image.fromarray(a.clip(0, 255).astype(np.uint8), im.mode); im.save(f, quality=92) if f.endswith('jpg') else im.save(f, optimize=True)
d = f'{P}/RadioSet'; j = f'{d}/prop.json'; q = json.load(open(j))
if not q.get('painted'): radio(d); q['painted'] = 1; json.dump(q, open(j, 'w'), indent=1); print('painted RadioSet')
