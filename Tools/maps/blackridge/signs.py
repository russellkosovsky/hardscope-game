"""Signs, notices and papers of Blackstone (inside the project: Blackridge), all written and drawn here (fonts: SIL OFL, from the raw folder). One atlas, 2048 x 2048: T_BlackridgeSigns_BC.png (alpha = torn edges), and the curtains, T_BlackridgeCurtain_BC.png.
  $VENV/python Tools/maps/blackridge/signs.py        The rectangle of every sign is in CELLS; BuildBlackridge.Stories.cs uses the same numbers."""
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont
N = 2048; import sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); from where import FONTS as F; OUT = os.path.dirname(os.path.abspath(__file__)) + '/../../../Assets/Game/Maps/Blackridge/Textures/T_BlackridgeSigns_BC.png'; rng = np.random.default_rng(31)
CELLS = dict(dining=(0, 0, 512, 192), mortuary=(512, 0, 512, 192), theatre=(1024, 0, 512, 192), boiler=(1536, 0, 512, 192), ward=(0, 192, 512, 192), sister=(512, 192, 512, 192), isolation=(1024, 192, 512, 192), silence=(1536, 192, 512, 192),
             rules=(0, 384, 512, 704), visiting=(512, 384, 512, 704), rota=(1024, 384, 512, 704), eyes=(1536, 384, 320, 440), scrap=(1856, 384, 192, 216), void=(1856, 608, 192, 216), dispensary=(1536, 824, 256, 88), linen=(1792, 824, 256, 88), store=(1536, 912, 256, 88), ward4=(1792, 912, 256, 88), office=(1536, 1000, 256, 88), closed=(1792, 1000, 256, 88), plan=(0, 1088, 1024, 640), lights=(1024, 1088, 512, 384), calendar=(1536, 1088, 512, 640), plaque=(0, 1728, 1024, 320), danger=(1024, 1472, 512, 256), sw=(1024, 1728, 512, 320), chart=(1536, 1728, 512, 320))
A = np.zeros((N, N, 4), np.float32)
OSW, OVR = 'Oswald.ttf', 'Overpass.ttf'
INK, RED, BLUE = (38, 32, 28), (124, 28, 22), (38, 44, 88)


def font(n, s): return ImageFont.truetype(F + n, s)
def sm(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def nz(h, w, beta, lo=1):
    """Periodic 1/f noise, 0-1."""
    fx = np.fft.fftfreq(w)[None] * w; fy = np.fft.fftfreq(h)[:, None] * w; f = np.hypot(fx, fy); f[0, 0] = 1; a = np.where(f >= lo, f ** -beta, 0)
    n = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((h, w))) * a)); p, q = np.percentile(n, (1, 99)); return np.clip((n - p) / (q - p), 0, 1).astype(np.float32)


def put(k, img, alpha=None): x, y, w, h = CELLS[k]; A[y:y + h, x:x + w, :3] = img; A[y:y + h, x:x + w, 3] = 1 if alpha is None else alpha
def canvas(k, bg): _, _, w, h = CELLS[k]; im = Image.new('RGB', (w * 2, h * 2), bg); return im, ImageDraw.Draw(im), w * 2, h * 2
def small(im): return np.asarray(im.resize((im.width // 2, im.height // 2), Image.LANCZOS)).astype(np.float32) / 255


def fit(text, f, wide, tall):
    s = 10
    while font(f, s + 2).getlength(text) < wide and (s + 2) * 1.05 < tall: s += 2
    return font(f, s)


def enamel(k, lines, arrow=0, bg=(222, 219, 204), fg=(24, 30, 34)):
    """Stove enamel on steel: chipped to rust at the edges and round the screws, rust running down from the chips."""
    im, d, w, h = canvas(k, bg); d.rectangle([16, 16, w - 17, h - 17], outline=fg, width=9)
    x0, x1 = 60 + (190 if arrow < 0 else 0), w - 60 - (190 if arrow > 0 else 0); y = h / 2 - (len(lines) - 1) * h * .19
    for t in lines: d.text(((x0 + x1) / 2, y), t, font=fit(t, OSW, x1 - x0, h * (.56 if len(lines) == 1 else .34)), fill=fg, anchor='mm'); y += h * .38
    if arrow: c = 150 if arrow < 0 else w - 150; d.rectangle([c - 70, h / 2 - 14, c + 70, h / 2 + 14], fill=fg); d.polygon([(c + arrow * 105, h / 2), (c + arrow * 38, h / 2 - 58), (c + arrow * 38, h / 2 + 58)], fill=fg)
    a = small(im); H, W = a.shape[:2]; z = min(1, H / 192) ** 1.5; Y, X = np.mgrid[0:H, 0:W]; edge = np.minimum(np.minimum(X, W - 1 - X), np.minimum(Y, H - 1 - Y)) / (40. * z); holes = np.min([np.hypot(X - cx, Y - cy) for cx in (22, W - 22) for cy in (22, H - 22)], 0) / (46. * z)
    f = nz(H, W, .9); wear = nz(H, W, 1.5) * .62 + f * .2 + .36 * np.exp(-edge * 1.4) + .30 * np.exp(-holes * 1.2) - .08 - .16 * (z < .6); chip = sm(.60, .70, wear)[..., None]; halo = sm(.50, .70, wear)[..., None]
    rust = np.array([.19, .085, .04]) * (.6 + .8 * f[..., None]); a = a * (1 - .5 * halo * np.array([.35, .6, .8])); run = (chip[..., 0].max(0) * nz(1, W, .8)[0])[None] * sm(0, .3, Y / H) * .35 * nz(H, W, 1.1)
    a = a * (1 - run[..., None] * np.array([.4, .7, .9])); a = a * (1 - chip) + rust * chip; a *= (.72 + .3 * nz(H, W, 1.9))[..., None]; put(k, a)


def paper(k, draw, tone=(214, 200, 164), tear=.5):
    """Old paper: foxed, folded, ringed by damp, torn at the edges and missing a corner."""
    im, d, w, h = canvas(k, tone); draw(d, w, h); a = small(im); H, W = a.shape[:2]; Y, X = np.mgrid[0:H, 0:W]; n = nz(H, W, 1.7); f = nz(H, W, .8); a *= (.80 + .25 * f)[..., None]
    for _ in range(3): q = np.hypot(X - rng.uniform(.1, .9) * W, Y - rng.uniform(.1, .9) * H) / rng.uniform(60, 190) + (n - .5) * .5; a *= 1 - (np.exp(-((q - 1) / .05) ** 2) * .30 + (q < 1) * .13)[..., None] * np.array([.5, .75, 1.])
    for t in ((.33, .66) if H > W else (.5,)): a *= 1 - .16 * np.exp(-((Y / H - t) / .004) ** 2)[..., None]; a = a + .05 * np.exp(-((Y / H - t - .006) / .004) ** 2)[..., None]
    a *= 1 - .22 * np.exp(-((X / W - .5) / .004) ** 2)[..., None]; e = np.minimum(np.minimum(X, W - 1 - X), np.minimum(Y, H - 1 - Y)).astype(np.float32); cut = 3 + 26 * tear * np.clip(n * 2 - 1.05, 0, 1) + 3 * f
    cx, cy = ((0, 0), (W, 0), (0, H), (W, H))[rng.integers(4)]; corner = np.abs(X - cx) / W + np.abs(Y - cy) / H * .8; al = sm(0, 2, e - cut) * sm(.2 * tear, .2 * tear + .008, corner + (n - .5) * .08); a = a * (1 - .3 * np.clip(np.exp(-(e - cut) / 5), 0, 1)[..., None]); put(k, a, al)


def body(d, x, y, lines, f, gap, fill=INK):
    for t in lines: d.text((x, y), t, font=f, fill=fill); y += gap


def rules(d, w, h):
    t = 'BLACKSTONE COUNTY ASYLUM'; d.text((w / 2, 88), t, font=fit(t, OSW, w * .84, 70), fill=INK, anchor='mm'); d.line([70, 142, w - 70, 142], fill=INK, width=5); d.text((w / 2, 210), 'RULES FOR PATIENTS', font=font(OSW, 86), fill=INK, anchor='mm')
    body(d, 78, 300, ['1.  Patients rise at half past six.', '2.  Beds are made before breakfast.', '3.  No patient may leave the ward', '     without an attendant.', '4.  Matches, belts and cutlery are', '     handed in at the door.', '5.  Letters are read by the ward sister.', '6.  Do not speak to patients in the', '     isolation cells.', '7.  Nobody goes near the boiler house.', '8.  Medicine is taken when it is given.', '9.  When the bell rings, lie down on', '     your bed and face the wall.'], font(OVR, 47), 66)
    d.text((w - 80, h - 130), 'By order of the Superintendent', font=font(OVR, 38), fill=INK, anchor='rm'); d.line([w - 420, h - 72, w - 90, h - 88], fill=BLUE, width=5); d.arc([w - 380, h - 130, w - 250, h - 60], 20, 300, fill=BLUE, width=5)


def visiting(d, w, h):
    d.rectangle([44, 44, w - 45, h - 45], outline=RED, width=12); d.text((w / 2, 200), 'VISITING', font=font(OSW, 200), fill=RED, anchor='mm'); d.text((w / 2, 380), 'SUNDAYS', font=font(OSW, 130), fill=INK, anchor='mm'); d.text((w / 2, 530), "2 to 4 o'clock", font=font(OSW, 110), fill=INK, anchor='mm')
    d.line([160, 660, w - 160, 660], fill=RED, width=5); body(d, 150, 710, ['Two visitors to a patient.', 'No food, no gifts, no children.', 'Leave when the bell rings.', '', 'The isolation cells receive', 'no visitors.'], font(OVR, 54), 78); t = 'SUSPENDED UNTIL FURTHER NOTICE'; d.text((w / 2, h - 130), t, font=fit(t, OSW, w * .8, 80), fill=RED, anchor='mm')


def rota(d, w, h):
    d.text((70, 90), 'NIGHT STAFF', font=font(OSW, 90), fill=INK, anchor='lm'); d.text((w - 70, 90), 'NOVEMBER', font=font(OSW, 56), fill=INK, anchor='rm'); x = [70, 330, 480, 630, 780, w - 70]; y0, rows = 170, 13
    for i in range(rows + 1): d.line([70, y0 + i * 82, w - 70, y0 + i * 82], fill=INK, width=3)
    for v in x: d.line([v, y0, v, y0 + rows * 82], fill=INK, width=3)
    names = ['', 'Ward sister', 'Night nurse', 'Attendant 1', 'Attendant 2', 'Attendant 3', 'Attendant 4', 'Porter', 'Stoker', 'Cook', 'Laundry', 'Surgeon', 'Gate']  # posts, never people
    for j, t in enumerate(('MON', 'TUE', 'WED', 'THU')): d.text(((x[j + 1] + x[j + 2]) / 2, y0 + 42), t, font=font(OSW, 44), fill=INK, anchor='mm')
    for i in range(1, rows):
        d.text((84, y0 + i * 82 + 42), names[i], font=font(OVR, 42), fill=BLUE, anchor='lm')
        for j in range(4):
            cx, cy, r = (x[j + 1] + x[j + 2]) / 2, y0 + i * 82 + 42, rng.random()
            if r < .5: d.line([cx - 18, cy, cx - 4, cy + 16], fill=BLUE, width=6); d.line([cx - 4, cy + 16, cx + 24, cy - 20], fill=BLUE, width=6)
            elif r < .5 + .015 * i * (j + 1): d.line([cx - 40, cy + 4, cx + 40, cy - 4], fill=RED, width=7)
        if i in (2, 5, 6, 8, 11): d.line([80, y0 + i * 82 + 46, 312, y0 + i * 82 + 38], fill=RED, width=7)
    d.text((80, h - 100), 'crossed out = did not come back', font=font(OVR, 40), fill=RED)


def eyes(d, w, h):
    q = h / 1408; y = 150 * q
    for t, s in (('E', 250), ('F P', 190), ('T O Z', 145), ('L P E D', 110), ('P E C F D', 84), ('E D F C Z P', 62), ('F E L O P Z D', 46), ('D E F P O T E C', 34)): d.text((w / 2, y), t, font=font(OSW, round(s * q)), fill=(24, 22, 22), anchor='mm'); y += (s * .62 + 78) * q


def calendar(d, w, h):
    d.rectangle([0, 0, w, 210], fill=(104, 34, 28)); d.text((w / 2, 104), 'NOVEMBER 1958', font=font(OSW, 104), fill=(226, 214, 184), anchor='mm')
    for j, t in enumerate('SMTWTFS'): d.text((90 + j * 141, 280), t, font=font(OSW, 60), fill=INK, anchor='mm')
    for i in range(30):  # the first of November 1958 was a Saturday
        c = i + 6; x, y = 90 + c % 7 * 141, 400 + c // 7 * 150; d.text((x, y), str(i + 1), font=font(OSW, 70), fill=RED if c % 7 == 0 else INK, anchor='mm')
        if i < 16: d.line([x - 44, y - 40, x + 44, y + 40], fill=(28, 26, 40), width=8); d.line([x + 44, y - 40, x - 44, y + 40], fill=(28, 26, 40), width=8)
        if i == 16: d.ellipse([x - 62, y - 62, x + 62, y + 62], outline=RED, width=10)


def lights(d, w, h): d.rectangle([30, 30, w - 31, h - 31], outline=INK, width=8); d.text((w / 2, 210), 'LIGHTS OUT', font=fit('LIGHTS OUT', OSW, w * .84, 300), fill=INK, anchor='mm'); d.text((w / 2, 440), "EIGHT O'CLOCK", font=fit("EIGHT O'CLOCK", OSW, w * .78, 190), fill=INK, anchor='mm'); d.text((w / 2, 640), 'no exceptions', font=font(OVR, 70), fill=RED, anchor='mm')


def chart(d, w, h):
    d.text((60, 60), 'WARD 2   BED 7', font=font(OSW, 58), fill=INK, anchor='lm'); d.text((w - 60, 60), 'TEMPERATURE', font=font(OSW, 44), fill=INK, anchor='rm'); dark, pale = (60, 70, 84), (150, 156, 160)
    for i in range(25): d.line([60 + i * 38, 120, 60 + i * 38, h - 40], fill=dark if i % 4 == 0 else pale, width=2)
    for i in range(12): d.line([60, 120 + i * 43, w - 52, 120 + i * 43], fill=dark if i % 3 == 0 else pale, width=2)
    d.line([(60 + i * 38, float(np.clip(430 - i * 3 + rng.normal(0, 22) - max(0, i - 14) * 34, 126, h - 44)) if i < 21 else h - 46) for i in range(24)], fill=RED, width=7)  # climbs, then stops


def scrap(d, w, h):  # a leaf from an exercise book, in pencil
    for i in range(7): d.line([0, 70 + i * 58, w, 70 + i * 58], fill=(150, 160, 170), width=2)
    for i, t in enumerate(('it was not us', 'who rang', 'the bell', '', 'it was not us')): d.text((34 + i * 5, 84 + i * 58), t, font=font('SpecialElite-Regular.ttf', 42), fill=(52, 50, 56))


def curtain():
    """Two strips of the same cotton side by side: hung for years in the damp, torn, moth-eaten, the hem in rags. T_BlackridgeCurtain_BC.png, 1024 x 1024."""
    n = 1024; out = np.zeros((n, n, 4), np.float32); Y = np.mgrid[0:n, 0:n // 2][0] / n; X = np.mgrid[0:n, 0:n // 2][1]
    for k in (0, 1):
        big, mid, fine = nz(n, n // 2, 1.8), nz(n, n // 2, 1.1), nz(n, n // 2, .3); streak = nz(1, n // 2, 1.0)[0][None]; a = np.array([.46, .42, .31]) * (.74 + .34 * mid + .10 * (fine - .5))[..., None]
        a = a * (1 - .10 * (X % 64 < 5))[..., None]; a = a * (1 - (.55 * sm(.35, 1, Y + (big - .5) * .7) * (.5 + .5 * streak))[..., None] * np.array([.62, .78, .95])); ring = np.exp(-((Y + (big - .5) * .30 - .62) / .006) ** 2); a *= 1 - .3 * ring[..., None]
        hem = .90 - .22 * nz(1, n // 2, .9)[0][None] - (.20 * k) * sm(.45, .8, X / (n / 2.)); al = sm(0, .006, hem + (mid - .5) * .06 - Y); al *= 1 - sm(.80, .82, big * .55 + mid * .45 + .14 * Y - .02); slit = np.abs(X - (150 + 190 * k) - 26 * np.sin(Y * 9 + k)) - 13 * sm(.42, .75, Y); al *= sm(-1, 1, slit + (Y < .42) * 9)
        a *= (1 - .45 * np.exp(-np.clip(hem - Y, 0, 1) / .02))[..., None]; e = np.minimum(X, n // 2 - 1 - X); al *= sm(3, 6, e + 5 * mid); out[:, k * n // 2:(k + 1) * n // 2, :3] = a; out[:, k * n // 2:(k + 1) * n // 2, 3] = al
    im = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), 'RGBA'); im.save(OUT.replace('Signs', 'Curtain')); return im


def plan(d, w, h):
    """The ground floor as the map is built (metres, same numbers as BuildBlackridge)."""
    k = (44, 50, 58); s, ox, oy = 26.5, 930, 805; bg = (214, 200, 164)
    def P(x, z): return ox + x * s, oy - z * s
    def room(x0, x1, z0, z1, t='', f=36): d.rectangle([*P(x0, z1), *P(x1, z0)], outline=k, width=8); d.text(P((x0 + x1) / 2, (z0 + z1) / 2), t, font=font(OSW, f), fill=k, anchor='mm')
    d.text((60, 70), 'BLACKSTONE', font=font(OSW, 84), fill=k, anchor='lm'); d.text((60, 146), 'GROUND FLOOR', font=font(OSW, 50), fill=k, anchor='lm'); d.text((60, 214), 'IN CASE OF FIRE REMAIN IN YOUR BED', font=font(OVR, 30), fill=RED, anchor='lm')
    room(-15.8, -.8, -13, -3.7, 'WARD 2'); room(-20.4, -15.8, -13, -3.7, 'STAIRS', 28); room(-.8, 15.6, -13, -.2, 'DINING HALL', 44); room(15.6, 19.2, -13, -.2, 'KITCHEN', 24); room(-15.8, -.8, -3.7, -.2); room(-15.8, -12.2, -.2, 12.4); room(-24.6, -12.2, 12.4, 20.8, 'MORTUARY'); room(-30.2, -15.8, -.6, 9.8, 'BOILERS', 40); room(-12.2, 13, -.2, 20, 'YARD', 50)
    cx, cy = P(17.5, 10); r = 8 * s; d.polygon([(cx + r * math.cos((i + .5) * math.pi / 8), cy + r * math.sin((i + .5) * math.pi / 8)) for i in range(16)], fill=bg, outline=k, width=8); d.ellipse([cx - 95, cy - 95, cx + 95, cy + 95], outline=k, width=5); d.text((cx, cy), 'THEATRE', font=font(OSW, 34), fill=k, anchor='mm')
    for x, z in ((-5, -3.7), (-.8, -2), (2, -.2), (-14, 12.4), (-12.2, 17.2), (9.6, 10), (-15.8, -5.2), (-15.8, .7)): q = P(x, z); d.ellipse([q[0] - 21, q[1] - 21, q[0] + 21, q[1] + 21], fill=bg)
    y = P(-9.5, -11); d.ellipse([y[0] - 13, y[1] - 13, y[0] + 13, y[1] + 13], fill=RED); d.text((y[0] + 24, y[1]), 'you are here', font=font(OVR, 32), fill=RED, anchor='lm'); q = P(-27.6, 1.6)
    for m in (-1, 1): d.line([q[0] - 40, q[1] - 40 * m, q[0] + 40, q[1] + 40 * m], fill=(28, 28, 60), width=9)


def plaque():
    """Letters cut into stone, the white paint in them worn, a lit lower edge, lichen."""
    im, d, w, h = canvas('plaque', (128, 128, 128)); d.text((w / 2, 230), 'BLACKSTONE', font=font(OSW, 250), fill=0, anchor='mm'); d.text((w / 2, 470), 'COUNTY ASYLUM   1887', font=font(OSW, 118), fill=0, anchor='mm'); d.rectangle([36, 36, w - 37, h - 37], outline=0, width=10); m = np.clip(1 - small(im)[..., 0] / .502, 0, 1); H, W = m.shape
    a = np.array([.34, .34, .325]) * (.72 + .5 * nz(H, W, 1.2)[..., None]) * (.8 + .3 * nz(H, W, 2)[..., None]); a = a * (1 + 1.1 * m[..., None]) * (1 - .35 * np.clip(np.roll(m, (3, 2), (0, 1)) - m, 0, 1)[..., None]) + .10 * np.clip(np.roll(m, (-2, -2), (0, 1)) - m, 0, 1)[..., None]
    lichen = sm(.66, .8, nz(H, W, 1.3))[..., None] * .55; put('plaque', a * (1 - lichen) + np.array([.30, .32, .22]) * lichen)


green, cream, red = (34, 44, 40), (214, 208, 184), (118, 28, 24)
enamel('dining', ['DINING HALL'], 1); enamel('mortuary', ['MORTUARY'], 1); enamel('theatre', ['OPERATING', 'THEATRE'], 1); enamel('boiler', ['BOILER HOUSE'], -1); enamel('ward', ['WARD 2']); enamel('sister', ['WARD SISTER'], bg=green, fg=cream); enamel('isolation', ['ISOLATION', 'CELLS'], bg=red, fg=cream); enamel('silence', ['SILENCE'], bg=green, fg=cream)
enamel('danger', ['DANGER', '400 VOLTS'], bg=(196, 152, 34), fg=(22, 20, 18)); enamel('sw', ['MAIN SWITCH', 'ENGINEER ONLY'], bg=red, fg=cream)
paper('rules', rules); paper('visiting', visiting, (204, 194, 170)); paper('rota', rota, (206, 200, 176)); paper('eyes', eyes, (216, 210, 192), .2); paper('calendar', calendar, (208, 198, 168), .3); paper('lights', lights, (206, 192, 150)); paper('chart', chart, (212, 206, 186)); paper('plan', plan, (214, 200, 164), .4); plaque()
for k, t in (('dispensary', 'DISPENSARY'), ('linen', 'LINEN'), ('store', 'STORE'), ('ward4', 'WARD 4'), ('office', 'SUPERINTENDENT')): enamel(k, [t])
enamel('closed', ['CLOSED BY ORDER'], bg=red, fg=cream); paper('scrap', scrap, (208, 202, 184), .6)
_, _, vw, vh = CELLS['void']; put('void', np.array([.020, .016, .012]) * (.5 + nz(vh, vw, 1.4))[..., None]); cur = curtain()  # void: the dark above a broken ceiling
im = Image.fromarray((np.clip(A, 0, 1) * 255).astype(np.uint8), 'RGBA'); im.save(OUT); print('ok')
if os.environ.get('PREVIEW'): b = Image.new('RGBA', (N, N), (70, 76, 70, 255)); b.alpha_composite(im); c = Image.new('RGBA', (1024, 1024), (70, 76, 70, 255)); c.alpha_composite(cur); t = Image.new('RGB', (1500, 1000)); t.paste(b.convert('RGB').resize((1000, 1000), Image.LANCZOS)); t.paste(c.convert('RGB').resize((500, 500), Image.LANCZOS), (1000, 0)); t.save(os.environ['PREVIEW'], quality=85)
