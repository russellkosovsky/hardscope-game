"""Pictures of whole furniture made filthy for the broken pieces: Textures/T_<New>_BC/_N.   S/venv/bin/python Tools/maps/whitehouse/ruin_dirt.py [New ...]"""
import json, os, sys, numpy as np
from PIL import Image, ImageFilter
H = os.path.abspath(os.path.dirname(os.path.abspath(__file__)) + '/../../../Assets/Game/Maps/WhiteHouse') + '/'
def no(n, seed, waves): r = np.random.default_rng(seed); return sum(np.asarray(Image.fromarray((r.random((q, q)) * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255 * w for q, w in waves)
st = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))[..., None]
def filthy(src, new, tone=.62, seed=1, blood=.5, grey=.45):
    i = Image.open(f'{H}Props/{src}/T_{src}_BC.jpg').convert('RGB'); a = np.asarray(i, np.float32) / 255; n = a.shape[0]; l = a.mean(-1, keepdims=True); big, mid = no(n, seed, ((5, .5), (13, .3), (40, .2))), no(n, seed + 1, ((22, .4), (70, .35), (200, .25)))
    a = (a * .75 + l * .25) * tone; a = a * (1 - st(big, .42, .72) * .55) + np.array([.13, .105, .08]) * st(big, .42, .72) * .55; d = st(mid, .45, .75) * grey; a = a * (1 - d) + np.array([.30, .275, .245]) * d; b = st(no(n, seed + 2, ((6, .6), (30, .4))), .64, .72) * blood; a = a * (1 - b) + np.array([.10, .035, .028]) * b
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(f'{H}Textures/T_{new}_BC.jpg', quality=91); Image.open(f'{H}Props/{src}/T_{src}_N.png').convert('RGB').save(f'{H}Textures/T_{new}_N.png'); print(new, n)
def stained(new, src='LinenWhite', n=1024, seed=4):
    """One whole table cloth: wine, old blood, soot, a grey bloom of damp. UV 0 to 1."""
    t = Image.open(f'{H}Surfaces/{src}/T_{src}_BC.jpg').convert('RGB').resize((n // 4, n // 4), Image.LANCZOS); i = Image.new('RGB', (n, n)); [i.paste(t, (x * n // 4, y * n // 4)) for x in range(4) for y in range(4)]; a = np.asarray(i, np.float32) / 255 * .74
    y, x = np.mgrid[0:n, 0:n] / n; r = np.random.default_rng(seed); w = (no(n, seed, ((9, .6), (28, .3), (90, .1))) - .5); damp = st(no(n, seed + 1, ((4, .5), (11, .3), (34, .2))), .42, .75); a = a * (1 - damp * .45) + np.array([.34, .295, .22]) * damp * .45
    # four places where something was spilt or soaked in, each of another size, wide soft borders, run in one direction. Eleven round ones with a rim were a leopard
    q = no(n, seed + 7, ((5, .5), (13, .3), (40, .2))) - .5
    for cx, cy, R, sx, tilt, c, k in ((.33, .60, .20, .55, .5, (.27, .115, .10), .80), (.66, .30, .13, 1.5, -.3, (.25, .10, .075), .62), (.80, .80, .12, .8, .9, (.33, .27, .18), .55), (.14, .17, .08, 1.2, .2, (.28, .13, .10), .45)):
        dx, dy = x - cx + q * .22, y - cy + w * .34; u, v = dx + dy * tilt, (dy - dx * tilt) * sx; f = np.exp(-(np.hypot(u, v) / R) ** 2.2); m = (st(f, .10, .75) * k)[..., None] * np.ones(1); m = m if m.ndim == a.ndim else m[..., 0]; pale = (st(f, .03, .14) * (1 - st(f, .14, .4)) * .30)[..., None]; pale = pale if pale.ndim == a.ndim else pale[..., 0]; a = a * (1 - pale) + np.array([.42, .36, .27]) * pale; a = a * (1 - m) + np.array(c) * m
    g = st(no(n, seed + 5, ((60, .4), (220, .6))), .52, .8) * .28; a = a * (1 - g) + np.array([.16, .14, .12]) * g; Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(f'{H}Textures/T_{new}_BC.jpg', quality=90); print(new)
def dragged(new, src='SilkGold', n=1024, w=1.9, h=2.2, seed=9):
    """A curtain that came down three weeks ago and has been walked on: soot from above, damp that climbed from the floor, boots, old blood, dust where it lies. One picture for the whole of it, UV 0 to 1, v = 0 at the sill inside, 1 at the hem in the room."""
    m = json.load(open(f'{H}Surfaces/{src}/surface.json'))['metres']; t = Image.open(f'{H}Surfaces/{src}/T_{src}_BC.jpg').convert('RGB'); i = Image.new('RGB', (n, n)); tw, th = int(n * m / w), int(n * m / h); t = t.resize((tw, th), Image.LANCZOS); [i.paste(t, (x * tw, y * th)) for x in range(n // tw + 1) for y in range(n // th + 1)]
    a = np.asarray(i, np.float32) / 255; l = a.mean(-1, keepdims=True); a = (a * .70 + l * .30) * np.array([.92, .85, .72]); y, x = np.mgrid[0:n, 0:n] / n; big, mid, fine = no(n, seed, ((4, .5), (11, .3), (37, .2))), no(n, seed + 1, ((18, .4), (60, .35), (190, .25))), no(n, seed + 2, ((120, .5), (400, .5))); r = np.random.default_rng(seed)
    def lay(a, c, q): return a * (1 - q) + np.array(c) * q
    a = lay(a, (.125, .105, .085), st(big + (.30 - y) * .9, .46, .98) * .62)                              # soot and rain where the window was
    edge = .50 + (no(n, seed + 3, ((7, .6), (23, .4))) - .5) * .30; a = lay(a, (.29, .235, .155), st(y - edge, -.02, .10) * .45); a = lay(a, (.150, .115, .075), st(-np.abs(y - edge), -.018, -.002) * .55)      # the damp and its rim
    a = lay(a, (.36, .33, .28), st(mid + (y - .55) * .5, .50, .80) * .42); a = lay(a, (.15, .120, .085), st(fine, .58, .82) * .30)     # dust where it lies, grit
    for k in range(9):                                                                                                                     # boots across it
        cx, cy, t_ = r.uniform(.12, .88), r.uniform(.58, .97), r.uniform(-.7, .7); u, v = (x - cx) * w, (y - cy) * h; u, v = u * np.cos(t_) + v * np.sin(t_), v * np.cos(t_) - u * np.sin(t_); sole = np.maximum(st(1 - np.hypot(u / .052, (v + .06) / .085), 0, .16), st(1 - np.hypot(u / .040, (v - .10) / .045), 0, .2)); bars = .55 + .45 * (np.sin(v * 330) > -.2)[..., None]; a = lay(a, (.070, .056, .045), sole * bars * st(mid, .34, .55) * r.uniform(.5, .85))
    for cx, cy, R, c in ((.33, .70, .13, (.115, .022, .016)), (.44, .76, .07, (.10, .020, .015)), (.72, .30, .05, (.12, .030, .022)), (.62, .90, .06, (.09, .026, .020))): d = np.hypot((x - cx) * w, (y - cy) * h) + (mid - .5) * .12; q = st(-d, -R, -R * .6); a = lay(a, c, q * .82); a = lay(a, tuple(v * .55 for v in c), st(-np.abs(d - R * .92), -R * .09, 0) * .5)
    q = st(-(np.abs((x - .33 - .25 * (y - .70)) * w) + (fine - .5) * .05), -.05, -.012) * st(y, .70, .74) * (1 - st(y, .86, .95)); a = lay(a, (.11, .022, .016), q * .7)                                  # somebody was dragged off it
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).transpose(Image.FLIP_TOP_BOTTOM).save(f'{H}Textures/T_{new}_BC.jpg', quality=90); print(new)  # v grows upwards in a picture
if __name__ == '__main__':
    todo = sys.argv[1:]; want = lambda n: not todo or n in todo
    if want('SofaTorn'): filthy('SofaRed', 'SofaTorn')
    if want('ClothStained'): stained('ClothStained')
    if want('CurtainFilthy'): dragged('CurtainFilthy')
