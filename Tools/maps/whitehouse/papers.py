"""What the people of the last three weeks left behind to read: 24 sheets on one picture (5 x 5 cells, the last one is the blank back), T_Papers_BC. Words, sizes, hands: papers.json. Letters are at least 15 mm high, so that a sheet can be read from 1.5 m.
  $VENV/python Tools/maps/whitehouse/papers.py          then Blender ... -P Tools/maps/whitehouse/papers_kit.py for P_Paper<Name>
Hands: free fonts (SIL OFL, credits.json), set word by word so that no line is straight."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter as blur, map_coordinates
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from surfaces import N, sm, mix, u8, ROOT; from textures import eagle_key
from where import FONTS
HERE = os.path.dirname(os.path.abspath(__file__)); TEX = os.environ.get('HS_LOOK') or ROOT + '/Assets/Game/Maps/WhiteHouse/Textures'; C = 1024; COLS = 5; FELL = ROOT + '/Assets/Game/Zombies/Quest/Art/Fell.ttf'
y, x = np.mgrid[0:C, 0:C].astype(np.float32)
def font(n, s): return ImageFont.truetype(FELL if n == 'Fell' else f'{FONTS}{n}.ttf', max(8, int(s)))
BASE = dict(card=(.61, .475, .325), letterhead=(.86, .82, .72), menu=(.88, .835, .72), form=(.84, .83, .78), lined=(.86, .835, .74), music=(.84, .785, .66), missing=(.88, .865, .81), exchange=(.80, .73, .56), wet=(.77, .73, .63), typed=(.86, .84, .77), graph=(.83, .85, .80), child=(.89, .87, .80), log=(.79, .80, .68), soot=(.60, .52, .40), blank=(.80, .755, .65))
INK = dict(marker=(.055, .050, .055), pen=(.060, .075, .175), pencil=(.17, .165, .17), type=(.075, .070, .070), print=(.115, .070, .045), crayon=(.62, .085, .075))
class Sheet:
    def __init__(s, p, i):
        s.p, s.i = p, i; m = max(p['w'], p['h']) * 1.03; s.k = C / m; s.W, s.H = p['w'] * s.k, p['h'] * s.k; s.x0, s.y0 = (C - s.W) / 2, (C - s.H) / 2; s.r = np.random.default_rng(500 + i); s.n = N(C, 600 + i); z = s.n; s.u, s.v = (x - s.x0) / s.W, (y - s.y0) / s.H
        c = np.asarray(BASE[p['kind']], np.float32); s.a = np.broadcast_to(c, (C, C, 3)) * (.93 + .10 * z(.7))[..., None] * mix((1, 1, 1), (.90, .81, .66), sm(.45, 1, z(1.7)) * .40); s.im = None
        if p['kind'] in ('card', 'soot'): s.a = s.a * (1 + .05 * np.sin(x * .42 + 2 * z(2.)))[..., None]
    def ink(s, m, col, k=1.): s.a = s.a * (1 - np.clip(m * k, 0, 1)[..., None]) + np.asarray(col, np.float32) * np.clip(m * k, 0, 1)[..., None]
    def pen(s): im = Image.new('L', (C, C)); return im, ImageDraw.Draw(im)
    def at(s, u, v): return s.x0 + u * s.W, s.y0 + v * s.H
    def done(s, im, soft=.7): return blur(np.asarray(im, np.float32) / 255, soft)
    def rules(s, step, col, v0=.0, v1=1., vertical=False, k=.5):
        im, d = s.pen(); t = v0 * s.H
        while t < v1 * s.H: d.line([s.at(0, t / s.H), s.at(1, t / s.H)], fill=255, width=3); t += step * s.k
        if vertical:
            t = 0
            while t < s.W: d.line([s.at(t / s.W, 0), s.at(t / s.W, 1)], fill=255, width=3); t += step * s.k
        s.ink(s.done(im), col, k)
    def words(s, lines, fn, ink, box, size=None, centre=False, lean=0., seed=0, lead=1.0, wild=1.):
        """Lines into a box (0 to 1 of the sheet), as large as they go. Gives the size used and the height of a capital in metres."""
        r = np.random.default_rng(seed + 77 * s.i); x0, y0, x1, y1 = box; bw, bh = (x1 - x0) * s.W, (y1 - y0) * s.H; f = font(fn, 200); wide = max(f.getlength(l) for l in lines); rel = (f.getbbox('Hp')[3] - f.getbbox('Hp')[1]) / 200 * 1.18 * lead; sz = min(bw / wide * 200 * .97, bh / (len(lines) * rel)); sz = min(sz, size) if size else sz; f = font(fn, sz); step = min(bh / len(lines), sz * rel * 1.25); im = Image.new('L', (C, C)); top = s.y0 + y0 * s.H + (bh - step * len(lines)) * .35; type_ = ink in ('type', 'print')
        for li, l in enumerate(lines):
            px = s.x0 + x0 * s.W + ((bw - f.getlength(l)) / 2 if centre else (0 if type_ else r.uniform(0, .02) * bw)); py = top + li * step; drift = 0 if type_ else r.normal(0, .010) * wild
            for w in (list(l) if ink == 'type' else l.split(' ')):
                q = Image.new('L', (int(f.getlength(w) + sz), int(sz * 1.9))); ImageDraw.Draw(q).text((sz * .3, sz * .3), w, font=f, fill=255 if ink != 'type' else int(r.uniform(170, 255)), stroke_width=round(sz * dict(marker=.028, crayon=.055, pencil=.018, pen=.020).get(ink, .0)), stroke_fill=255); a = lean + (0 if ink == 'print' else r.normal(0, .5) if ink == 'type' else r.normal(0, 1.1) * wild); q = q.rotate(a, resample=Image.BICUBIC, center=(sz * .3, sz)); dy = 0 if ink == 'print' else r.normal(0, .010 if ink == 'type' else .028 * wild) * sz; im.paste(255, (int(px - sz * .3), int(py - sz * .3 + dy + drift * (px - s.x0))), q); px += f.getlength(w + ('' if ink == 'type' else ' ')) * (1 if type_ else r.uniform(.97, 1.03))
        m = np.asarray(im, np.float32) / 255; wob = 0 if type_ else 3.2 * wild; m = map_coordinates(m, [y + wob * 2 * (s.n(2.) - .5) * 2, x + wob * (s.n(2.) - .5) * 2], order=1); g = s.n(.55); g2 = s.n(1.4)
        m = m * dict(marker=.86 + .14 * g2, pen=.72 + .30 * g2, pencil=sm(.16, .52, g + .15 * g2), type=.62 + .38 * sm(.2, .6, g), print=.80 + .2 * g, crayon=sm(.22, .50, g + .2 * g2))[ink]; m = blur(m, .6); s.ink(m, INK[ink], .96); return sz, (f.getbbox('H')[3] - f.getbbox('H')[1]) / s.k
    def fold(s, across, at, k=.10):
        d = (s.v if across else s.u) - at - .006 * (s.n(1.6) - .5); L = (s.H if across else s.W); s.a = s.a * (1 + k * np.exp(-(d * L / 5) ** 2) * (s.n(.8) > .3) - k * 1.2 * np.exp(-((d * L - 7) / 8) ** 2) + k * .25 * np.sign(d) * np.exp(-np.abs(d) * 5))[..., None]
    def stain(s, q, col, k): s.a = s.a * mix((1, 1, 1), col, np.clip(q * k, 0, 1))
    def ring(s, cu, cv, rad): d = np.hypot(x - s.at(cu, cv)[0], y - s.at(cu, cv)[1]) / s.k; w = s.n(1.5); s.stain((np.exp(-((d - rad) / .0016) ** 2) * sm(.25, .7, w) + .22 * sm(rad, rad - .003, d)), (.62, .42, .24), .8)
    def tide(s, side, k=1.):
        w = s.n(1.9); d = dict(b=1 - s.v, t=s.v, l=s.u, r=1 - s.u)[side] + (w - .5) * .30; s.stain(np.maximum(sm(.20, .19, d) * .30, np.exp(-((d - .195) / .008) ** 2) * .65 * (d < .21)), (.60, .47, .28), k)
    def blood(s, cu, cv, rad, seed=0, drops=14):
        r = np.random.default_rng(900 + s.i + seed); im, d = s.pen(); X, Y = s.at(cu, cv)
        for _ in range(drops): a = r.uniform(0, 6.28); l = abs(r.normal(0, rad * 2.2)) * s.k; q = r.exponential(.0022) * s.k + 1.5; d.ellipse([X + math.cos(a) * l - q, Y + math.sin(a) * l - q * 1.1, X + math.cos(a) * l + q, Y + math.sin(a) * l + q * 1.1], fill=230)
        q = np.hypot(x - X, y - Y) / s.k / rad + (s.n(1.6) - .5) * .9; s.ink(np.maximum(s.done(im) * .85, sm(1, .93, q) * (.55 + .35 * s.n(1.2))), (.20, .045, .025))
    def thumb(s, cu, cv, a=.4):
        X, Y = s.at(cu, cv); dx, dy = (x - X) / s.k, (y - Y) / s.k; u, v = dx * math.cos(a) + dy * math.sin(a), dy * math.cos(a) - dx * math.sin(a); e = np.hypot(u / .0095, v / .0135); s.ink(sm(1.05, .8, e) * (.40 + .60 * (np.sin(np.hypot(u, v * .7 + .006) * 5200 + 3 * s.n(2.)) > -.1)) * sm(.2, .5, s.n(.9)), (.22, .055, .030), .8)
    def finish(s):
        e = np.minimum(np.minimum(s.u * s.W, (1 - s.u) * s.W), np.minimum(s.v * s.H, (1 - s.v) * s.H)) / s.k; g = s.n(1.4); s.stain(sm(.016, -.006, e + (g - .5) * .022), (.70, .60, .46), .55); dirt = s.n(1.1); s.a = s.a * (1 - .13 * sm(.55, .95, dirt))[..., None]
        # The paper around the sheet goes on in its own colour, so that nothing foreign shows at a torn edge.
        return np.clip(s.a, 0, 1)
def make(a):
    p, i = a; s = Sheet(p, i); K = p['kind']; box = [.07, .07, .94, .93]; r = s.r
    if K == 'letterhead':
        q = Image.fromarray(np.asarray(eagle_key(512))).resize((int(.052 * s.k),) * 2, Image.LANCZOS); im = Image.new('L', (C, C)); X, Y = s.at(.5, 0); im.paste(q, (int(X - .026 * s.k), int(Y + .012 * s.k))); s.ink(s.done(im), (.30, .24, .13), .75); box[1] = .068 / p['h'] + .015
    if K == 'lined': s.rules(.0255, (.45, .55, .70), .14, .98, k=.42); im, d = s.pen(); d.line([s.at(.09, 0), s.at(.09, 1)], fill=255, width=3); s.ink(s.done(im), (.75, .30, .28), .45); box[0] = .11
    if K == 'graph': s.rules(.0125, (.40, .58, .56), k=.36, vertical=True)
    if K == 'log': s.rules(.030, (.35, .42, .36), .20, .98, k=.45); s.words(['FLIGHT LOG        date        time        hands'], 'SpecialElite-Regular', 'type', (.05, .04, .95, .16)); box[1] = .20
    if K == 'music':
        for j in range(4):
            im, d = s.pen(); [d.line([s.at(.04, .10 + j * .235 + l * .026), s.at(.96, .10 + j * .235 + l * .026)], fill=255, width=2) for l in range(5)]
            for _ in range(9 if j != 2 else 5): u, v = r.uniform(.08, .94), .10 + j * .235 + r.integers(0, 9) * .013; X, Y = s.at(u, v); d.ellipse([X - 8, Y - 6, X + 8, Y + 6], fill=255); d.line([X + 7, Y, X + 7, Y - 40], fill=255, width=3)
            s.ink(s.done(im), (.30, .22, .15), .42)
    if K == 'menu':
        im, d = s.pen(); [d.rectangle([*s.at(q, q * p['w'] / p['h']), *s.at(1 - q, 1 - q * p['w'] / p['h'])], outline=255, width=w) for q, w in ((.045, 7), (.062, 3))]; s.ink(s.done(im), (.56, .40, .15), .95); q = Image.fromarray(np.asarray(eagle_key(512))).resize((int(.060 * s.k),) * 2, Image.LANCZOS); im = Image.new('L', (C, C)); im.paste(q, (int(s.at(.5, 0)[0] - .030 * s.k), int(s.at(0, .045)[1]))); s.ink(s.done(im), (.52, .37, .14), .9); box = [.10, .235, .90, .90]
    if K == 'form': s.words(['HOUSE INFIRMARY'], 'SpecialElite-Regular', 'type', (.07, .03, .60, .11)); s.rules(.036, (.55, .40, .40), .13, .97, k=.35); box[1] = .135
    if K == 'exchange': s.words(['HOUSE EXCHANGE   East Wing'], 'SpecialElite-Regular', 'type', (.06, .04, .80, .13)); im, d = s.pen(); d.line([s.at(.05, .145), s.at(.95, .145)], fill=255, width=5); s.ink(s.done(im), (.30, .18, .12), .7); box[1] = .17
    if K == 'missing':
        # A pencil drawing: a girl in a long dress, no face one could know.
        im, d = s.pen(); cx, cy = s.at(.5, .20); z = .030 * s.k; line = lambda P, w=5: d.line([(cx + a * z, cy + b * z) for a, b in P], fill=235, width=w, joint='curve')
        d.ellipse([cx - .62 * z, cy - 1.75 * z, cx + .62 * z, cy - .25 * z], outline=235, width=5); line([(-.62, -1.2), (-.85, -.2), (-.62, .2)]); line([(.62, -1.2), (.9, -.3), (.7, .2)]); line([(-.18, -.25), (-.2, .1), (-.8, .35), (-1.15, 1.6)]); line([(.18, -.25), (.2, .1), (.8, .35), (1.2, 1.5)]); line([(-.55, .4), (-.45, 1.2), (-1.35, 3.1), (1.4, 3.1), (.45, 1.2), (.55, .4)]); [line([(-.45 + .12 * j, 1.25), (-1.2 + .33 * j, 3.0)], 3) for j in range(8)]; [line([(-.7 + .16 * j, -1.75 + .10 * abs(j - 4)), (-.75 + .18 * j, -1.0 + .03 * j)], 3) for j in range(9)]
        m = s.done(im, .8); s.ink(m * sm(.1, .5, s.n(.6)), (.16, .20, .17), .9); fill = sm(1.3, 1.1, np.abs(x - cx) / z / (.35 + .32 * np.clip((y - cy) / z - .8, 0, 9) + .001)) * (y > cy + 1.1 * z) * (y < cy + 3.1 * z); s.ink(fill * sm(.4, .7, s.n(.7, 1, 6)), (.20, .42, .26), .45); box = [.05, .47, .96, .96]
    if K == 'child':
        im, d = s.pen(); w = Image.new('L', (C, C)); e = ImageDraw.Draw(w); X, Y = s.at(.80, .70); z = .040 * s.k; [d.line([(X + (a + .04 * math.sin(j)) * z, Y + b * z) for a, b in P], fill=255, width=9, joint='curve') for j, P in enumerate(([(-.9, 1.6), (-.2, -.6), (.3, -.6), (1, 1.6), (-.9, 1.6)], [(-.25, -.3), (-1.2, .3)], [(.3, -.3), (1.3, .1)]))]; d.ellipse([X - .55 * z, Y - 1.75 * z, X + .60 * z, Y - .55 * z], outline=255, width=9); d.ellipse([X - .18 * z, Y - 1.15 * z, X + .22 * z, Y - .70 * z], fill=255); d.ellipse([X - .32 * z, Y - 1.48 * z, X - .16 * z, Y - 1.30 * z], fill=255); d.ellipse([X + .18 * z, Y - 1.48 * z, X + .34 * z, Y - 1.30 * z], fill=255); s.ink(s.done(im) * sm(.18, .46, s.n(.55)), (.13, .22, .48), .95); box = [.05, .06, .95, .60]
    sign = p.get('sign'); extra = p.get('pen'); cap = []
    if sign: box[3] -= .15
    if extra: box[3] -= .20 if len(extra) == 1 else .27
    wild = dict(crayon=2.4, marker=1.1).get(p['ink'], 1.)
    if K == 'missing': cap.append(s.words(p['lines'][:1], p['font'], p['ink'], (.05, .45, .96, .57), seed=1)); cap.append(s.words(p['lines'][1:], p['font'], p['ink'], (.05, .58, .96, .96), seed=2))
    elif p['name'] == 'Heat': cap.append(s.words(p['lines'][:2], p['font'], p['ink'], (.10, .07, .90, .27), seed=1)); cap.append(s.words(p['lines'][2:], p['font'], p['ink'], (.10, .31, .90, .80), seed=2))
    elif p['name'] == 'Menu': cap.append(s.words(p['lines'], p['font'], p['ink'], box, centre=True))
    else: cap.append(s.words(p['lines'], p['font'], p['ink'], box, wild=wild, lean=1.2 if p['ink'] not in ('type', 'print') else 0))
    size = cap[-1][0]
    if sign: s.words([sign], p['font'], p['ink'], (.34, box[3] + .005, .95, box[3] + .14), size=size * .92, wild=wild, seed=5)
    if extra: s.words(extra, 'JustMeAgainDownHere' if p['name'] == 'Cabinet' else 'NanumPenScript-Regular', 'pen', (.10 if len(extra) > 1 else .52, box[3] + .01, .95, .955), lean=3, seed=6)
    # What happened to it afterwards.
    if K not in ('card', 'soot', 'menu'): s.fold(True, .5 + r.normal(0, .02)); r.random() < .6 and s.fold(False, .5 + r.normal(0, .02), .08)
    if p['name'] in ('Cloak', 'Cabinet', 'Press', 'Exchange'): s.ring(r.uniform(.6, .85), r.uniform(.65, .85), .041)
    if K == 'wet' or p['name'] in ('Pilot', 'Pantry', 'Bunker', 'Lamps'): s.tide(r.choice(list('blr')), 1.); K == 'wet' and s.tide('t', .8)
    if p['name'] in ('Triage', 'Gate', 'Music', 'Pilot', 'Host'): s.blood(r.uniform(.78, .93), r.uniform(.80, .93), .010); s.thumb(r.uniform(.05, .1), r.uniform(.72, .85))
    if p['name'] in ('Menu', 'HallPicture', 'Vault', 'Host'):
        g = s.n(1.6); d = np.hypot(s.u - 1.02, s.v - .99) + (g - .5) * .20; s.ink(sm(.34, .05, d), (.10, .065, .040), .85)
    if K == 'soot': s.ink(sm(.45, .95, s.n(1.5)), (.07, .06, .055), .42)
    print(f"{p['name']:12} capitals {min(c[1] for c in cap) * 1000:.0f} mm, {len(' '.join(p['lines'] + (extra or []) + ([sign] if sign else [])).split())} words", flush=True); return s.finish()
if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    L = json.load(open(HERE + '/papers.json'))['papers']; blank = dict(name='Blank', w=.36, h=.36, kind='blank', font='SpecialElite-Regular', ink='pencil', lines=[' ']); A = np.zeros((COLS * C, COLS * C, 3), np.uint8)
    with ProcessPoolExecutor(4) as ex:
        for i, a in enumerate(ex.map(make, [(p, i) for i, p in enumerate(L)] + [(blank, 24)])): i = 24 if i == len(L) else i; A[i // COLS * C:i // COLS * C + C, i % COLS * C:i % COLS * C + C] = u8(a)
    os.makedirs(TEX, exist_ok=True); Image.fromarray(A).resize((2048, 2048), Image.LANCZOS).save(TEX + '/T_Papers_BC.jpg', quality=93); print('ok Papers')
