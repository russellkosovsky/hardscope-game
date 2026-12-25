"""Places. Beds are 48 s stereo loops built from field recordings over synthetic air; *_far and *_near are the single sounds the game scatters around the player."""
from dsp import *
from foley import series, piece
from world import pick, stack, metalring, thump, chips, tick
from undead import creak
import feedback, music
SEC = 48.0; X = 3.0
def field(i, gain=0.0, lo=60, hi=15000, seed=0, sec=SEC):
    """A mono recording made into a wide seamless bed: two different stretches of it, left and right."""
    if not have(i): return None
    x = lp(hp(fs(i), lo, 2), hi); n = n_(sec + X); r = rng(seed + int(i) % 97); x = fade(x, .02, .02); k = len(x)
    if k < n_(6): return None
    if k < n + n_(8): L = loopable(x, min(2.5, k / SR / 4)); x = np.tile(L, int(np.ceil((n * 1.6) / len(L))) + 1)
    a = int(r.integers(0, max(1, len(x) - n))); b = (a + len(x) // 2) % max(1, len(x) - n); A, B = x[a:a + n], x[b:b + n]; y = np.column_stack([A * .85 + B * .35, B * .85 + A * .35]); return loopable(to_loud(y, -23, 3.0, -3), X) * db(gain)
def wind(gain, lo, hi, q=1.2, seed=0, gust=1.0, howl=0.0, sec=SEC):
    """Air: noise through a slowly wandering filter. howl adds the whistle of wires and gaps."""
    n = n_(sec + X); t = np.arange(n) / SR; out = []
    for c in (0, 1):
        r = rng(seed + c * 5); w = sum(np.sin(2 * np.pi * r.uniform(.02, .16) * t + r.uniform(0, 6)) * r.uniform(.4, 1) for _ in range(5)) / 3; w = np.clip(w, -1, 1); f = lo * (hi / lo) ** (.5 + .5 * w * gust); s = pink(sec + X, seed + 9 + c, False, 1.1); y = sweep_filter(s, f, q) * db(6 * w * gust)
        if howl: y = y + sweep_filter(s, f * 2.1 + 90 * np.sin(2 * np.pi * .31 * t + c), 26) * howl * np.clip(w + .2, 0, 1) ** 1.5
        out.append(y)
    y = np.column_stack(out); m = y.mean(1)[:, None]; return loopable(to_loud(y * .75 + m * .25, -23, 3.0, -3), X) * db(gain)
def rain(gain, bright=9000, seed=0, drops=900, sec=SEC):
    n = n_(sec + X); r = rng(seed); y = hp(lp(noise(sec + X, seed, True), bright, 2), 900) * .5; d = np.zeros((n, 2)); at = r.integers(0, n - 600, int(drops * sec))
    k = [hp(noise(.008, j), 1500) * decay(n_(.008), .004) for j in range(12)]
    for j, a in enumerate(at.tolist()): s = k[j % 12] * r.uniform(.1, 1) ** 3 * 3; p = r.random(); d[a:a + len(s), 0] += s * (1 - p); d[a:a + len(s), 1] += s * p
    return loopable(to_loud(y + d, -23, 3.0, -3), X) * db(gain)
def hum(gain, f=50, seed=0, sec=SEC): n = n_(sec); t = np.arange(n) / SR; k = lambda f: round(f * sec) / sec; y = sum(np.sin(2 * np.pi * k(f * m) * t + m) * g for m, g in ((1, .7), (2, 1), (3, .4), (4, .35), (6, .2), (8, .1))) * (1 + .1 * np.sin(2 * np.pi * k(.21) * t)); return to_loud(stereo(y), -23, 3.0, -3) * db(gain)
def bed(target, *L): L = [x[:n_(SEC)] for x in L if x is not None]; y = sum(L); return limit(y * db(target - loud(y, 3.0)), -3)

def drydock(i): return bed(-22, wind(-4, 160, 900, 1.0, 1, .7), field('157370', 0, 90, 9000, 1), field('328808', 0, 120, 12000, 2), field('360632', -3, 150, 11000, 3), field('86737', -4, 70, 7000, 4), hum(-15, 50))
def drydock_in(i): return bed(-25, wind(-3, 90, 420, 1.3, 11, .7, .3), hum(-7, 50, 2), field('86737', -4, 60, 900, 5), field('157370', -9, 80, 1200, 6))
def outpost(i): return bed(-23, wind(0, 180, 1300, 1.0, 21, 1.0, .25), field('392674', -6, 150, 9000, 1), field('516759', -14, 50, 700, 2), hiss())
def hiss(): return loopable(to_loud(bp(noise(SEC + X, 77, True), 3500, 11000), -38, 3.0, -3), X)
def outpost_in(i): return bed(-26, wind(0, 90, 480, 1.4, 31, .9, .2), field('434078', -8, 90, 1400, 3), field('516759', -8, 45, 420, 4))
def blackridge(i): return bed(-20.5, rain(0, 8500, 41), field('614038', 0, 120, 12000, 1), wind(-3, 150, 1000, 1.3, 42, 1.0, .5), field('331892', -9, 120, 5000, 2))
def blackridge_in(i): return bed(-25, lp(rain(-5, 3000, 51, 500), 1500), field('435513', -4, 80, 1800, 3), wind(-1, 90, 520, 1.6, 52, 1.0, .8), field('331892', -7, 120, 2200, 4), hum(-13, 60, 3))

# ---- single sounds -------------------------------------------------------------------------------
def distant(x, i, cutoff=2600, t=2.2, wet=-1, target=-20):
    if x is None: return None
    y = lp(mono(x), cutoff); h = mono(ir(t, t * 1.3, i + 61, cutoff, 500, .05)); return to_loud(fade(mix((y, 0), (fftconvolve(y, h), wet)), .004, t * .5), target, .4, -3)
def drydock_far(i):
    r = rng(i)
    if i < 4: return distant(event(['462462', '586831'], i, 2.2), i, 5500, 1.2, -6, -23)
    if i < 6: x = pick(['507472', '162350'], i, 4.5); return distant(None if x is None else speed(x, .85), i, 1100, 3.2, 1, -21)
    if i < 9: return distant(modes(np.array([1, 1.53, 2.27, 3.1, 4.6]) * r.uniform(170, 330), np.array([1.8, 1.3, .9, .6, .3]), [1, .7, .6, .4, .2], 2.0, i) + pad(thump(150, 70, .3, .03) * .8, n_(2.0)), i, 2200, 3.0, 0, -22)
    return distant(pick(['452576', '401621', '44076', '630447'], i, 2.0), i, 3400, 2.2, -4, -19)
def event(ids, i, dur):
    ids = [k for k in ids if have(k)]
    if not ids: return None
    x = fs(ids[i % len(ids)]); ev = sorted(events(x, .3, 14), key=lambda e: -e[2])[:8]; return pick(ids, i, dur) if not ev else fade(cut(hp(x, 200), ev[i // len(ids) % len(ev)][0], min(dur, ev[i // len(ids) % len(ev)][1] - ev[i // len(ids) % len(ev)][0] + .2)), .02, .2)
def groan(i, f=70, sec=1.8): t = np.linspace(0, 1, n_(sec)); r = rng(i + 7); c = f * (1 + .5 * np.sin(np.pi * t * r.uniform(.8, 1.6))); return sat(peak(bp(music.saw(c, len(t)) * (1 + .5 * noise(sec, i)), 150, 2200), r.uniform(500, 900), 9, 4) * np.sin(np.pi * t) ** 1.2, 1.5)
def drydock_near(i): return to_loud(fade(reverb(groan(i, 55 + 14 * i, 1.4 + .2 * i) if i < 4 else drip(i), ir(1.2, 1.5, i, 4000, 900, .02), -9), .01, .4), -19 if i < 4 else -22, .4, -4)
def drip(i): r = rng(i + 3); n = n_(.16); t = np.arange(n) / SR; f = r.uniform(750, 1500) * (1 + 1.4 * t / .16); y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .022) * np.minimum(1, t / .001); return mix((y, 0), (tick(4200, .008, i), -14), (y * .5, 0, r.uniform(.3, .7)))
def radio(i):
    """Field radio: squelch, half-buried cadence of speech with no words in it, squelch."""
    r = rng(i + 90); d = r.uniform(1.6, 3.0); n = n_(d); t = np.arange(n) / SR; f0 = 118 * (1 + .12 * np.sin(2 * np.pi * r.uniform(.5, .9) * t + r.uniform(0, 6))); v = music.saw(f0, n); syl = np.zeros(n); a = .12; F1 = np.full(n, 500.); F2 = np.full(n, 1500.)
    while a < d - .3: w = r.uniform(.09, .2); s, e = n_(a), n_(a + w); syl[s:e] = np.sin(np.linspace(0, np.pi, e - s)) ** .6 * r.uniform(.6, 1); F1[s:] = r.uniform(300, 750); F2[s:] = r.uniform(900, 2300); a += w + (r.uniform(.02, .06) if r.random() < .8 else r.uniform(.15, .35))
    F1 = lp(F1 - 500, 12) + 500; F2 = lp(F2 - 1500, 12) + 1500; x = (sweep_filter(v, F1, 6) + .7 * sweep_filter(v, F2, 8)) * syl + bp(noise(d, i), 1800, 3400) * (syl < .1) * .1; x = sat(bp(x, 420, 2900, 3) * 6, 2.5) + bp(noise(d, i + 1), 500, 3000) * .22; q = bp(noise(.09, i), 900, 3200) * 2; return to_loud(fade(mix((q, -3), (x, 0, .08), (q, -2, d + .1), (feedback.tick(1500, .02, i), -8, d + .18)), .001, .03), -20, .4, -3)
def outpost_far(i):
    if i < 4: return distant(radio(i), i, 2600, .7, -9, -23)
    if i < 7: return distant(thump(110, 46, .7, .06) + pad(bp(noise(.4, i), 60, 300) * decay(n_(.4), .25) * 2, n_(.7)), i, 700, 3.0, 2, -21)
    x = fs('434078') if i < 9 else None; return distant(modes([310, 497, 822], [.9, .6, .3], [1, .6, .4], 1.0, i), i, 2400, 1.4, -4, -25) if x is None else distant(cut(x, 3 + i, 2.0), i, 3500, .9, -9, -24)
def outpost_near(i): x = fs('392674') if i < 2 else fs('434078'); return to_loud(fade(cut(hp(x, 140), 5 + 7 * i, 1.8), .25, .5), -20.5, .4, -3) if x is not None and i < 4 else to_loud(fade(wind(0, 300, 1800, 1.4, 100 + i, 1.0, .3, 3.0)[:, 0], .8, 1.2), -20.5, .4, -3)
def thunder(i, close=False):
    ids = series('CGEffex', 'HugeThunder|Large thunder|Rolling|Sky') ; x = fs(ids[(i * 2 + close) % len(ids)]) if ids else None
    if x is None: return None
    m = follow(x, .01, .2); a = max(0, int(np.argmax(m > m.max() * (.45 if close else .2))) - n_(.03)); y = fade(x[a:a + n_(7)], .01, 3.0); y = hp(y, 38) if close else lp(hp(y, 38), 750); 
    if close: r = rng(i + 7); rip = sum(pad(np.concatenate([np.zeros(n_(at)), hp(noise(.05, i * 9 + k), 700) * decay(n_(.05), .025) * g]), len(y)) for k, (at, g) in enumerate([(0, 1.6)] + [(r.uniform(.02, .45), r.uniform(.3, 1.1)) for _ in range(10)])); y = mix((norm(y, 0), 0), (rip, -5), (thump(120, 55, .8, .06, .7), -5))
    return to_loud(mono(y), -11 if close else -18, .4, -1.2)
def blackridge_far(i):
    r = rng(i + 5)
    if i < 3: return distant(pick([k for k in ('518649', '455830', '422682', '266767') if have(k)], i, .8, -3), i, 1300, 2.6, 2, -22)
    if i < 5: return distant(event(['405410', '523421', '104033', '178058'], i, 2.2), i, 1500, 3.0, 4, -25)
    return distant(groan(i, 60, 2.4), i, 1500, 2.6, 2, -24)
def blackridge_near(i):
    c = [k for k in ('475332', '495659', '257935', '438358') if have(k)] + series('Joao_Janz', 'Creaking')
    return to_loud(fade(reverb(drip(i), ir(1.6, 2.0, i, 5000, 1300, .02), -7), .001, .5), -24, .4, -4) if i % 3 == 0 or not c else to_loud(fade(reverb(event(c, i, 1.6), ir(1.1, 1.4, i, 3500, 900, .02), -10), .01, .4), -22, .4, -4)
def fire(i):
    L = 8.0; ids = [k for k in ('483318', '444393', '414482', '182369', '483305', '4211') if have(k)]; base = field(ids[0], 0, 80, 12000, 3, L) if ids else None; b = loopable(to_loud(bp(pink(L + X, 4, True, 1.2), 70, 900), -23, 3, -3), X); c = np.zeros((n_(L), 2)); r = rng(8)
    for _ in range(90): a = int(r.integers(0, n_(L) - 900)); s = hp(noise(.015, int(r.integers(1e6))), 1200) * decay(n_(.015), r.uniform(.003, .01)) * r.uniform(.05, 1) ** 2 * .9; c[a:a + len(s)] += pan(s, r.uniform(-.6, .6))
    return to_loud(mono(b[:n_(L)] + c * .35 + (base[:n_(L)] if base is not None else 0)), -20, .4, -2)
def steam(i): L = 6.0; x = loopable(bp(pink(L + 1, 5, False, .2), 1400, 11000), 1.0); n = len(x); t = np.arange(2 * n) / SR; k = lambda f: round(f * n / SR) * SR / n; return to_loud(peak(np.tile(x, 2), 4200, 5, 2) * (1 + .18 * np.sin(2 * np.pi * k(3.3) * t) * np.sin(2 * np.pi * k(.5) * t)), -21, .4, -3)[n:]

# ---- Highline: 130 m above a city, blue hour, windy, just after rain ------------------------------
def gusts(n, seed):
    """The wind breathing, 0-1. One curve drives the rush, the moan and the netting, so they rise and fall together."""
    t = np.arange(n) / SR; r = rng(seed); w = sum(np.sin(2 * np.pi * r.uniform(.025, .1) * t + r.uniform(0, 6)) * r.uniform(.5, 1) for _ in range(6)); w = (w - w.min()) / (w.max() - w.min()); return w ** 1.3
def slow(n, hz, r):
    """Smooth random curve around 0, about 1 high, changing roughly hz times a second."""
    k = max(8, int(n / SR * hz * 2) + 6); from_ = np.linspace(0, k - 1, n)
    from scipy.interpolate import CubicSpline
    return CubicSpline(np.arange(k), r.standard_normal(k))(from_)
def high_wind(gain, lo, hi, seed=0):
    """Steady wind at height: a broad rush that opens up as the gust comes, over the soft buffeting of air on the ears."""
    n = n_(SEC + X); out = []
    for c in (0, 1):
        g = np.roll(gusts(n, seed), n_(.35) * c); s = pink(SEC + X, seed + 11 + c, False, 1.0); rush = sweep_filter(s, lo * (hi / lo) ** g, .8) * db(-8 + 11 * g); air = bp(s, 90, 260) * db(-6 + 7 * g) * (1 + .35 * np.clip(slow(n, 5, rng(seed + 30 + c)), -2, 2)); out.append(rush + air * .7)
    y = np.column_stack(out); m = y.mean(1)[:, None]; return loopable(to_loud(y * .8 + m * .2, -23, 3.0, -3), X) * db(gain)
def moan(gain, seed=0, notes=(112, 151, 167, 226, 318)):
    """Wind across open tubes and taut cable: very narrow bands of noise that lean up in pitch with the gust. Hollow and unsteady, never a clean note."""
    n = n_(SEC + X); g = gusts(n, seed); r = rng(seed + 3); out = np.zeros((n, 2))
    for k, f in enumerate(notes):
        ph = 2 * np.pi * np.cumsum(f * (1 + .13 * (g - .5) + .012 * slow(n, .5, r))) / SR; sing = np.clip(.5 + .5 * slow(n, .09, r), .1, 1.5) * (.12 + g ** 1.6)
        for c in (0, 1): out[:, c] += (slow(n, 4.5, r) * np.cos(ph) + slow(n, 4.5, r) * np.sin(ph)) * sing * (.8, .9, .8, .6, .4)[k] * (1.15 if (k + c) % 2 else .85)
    return loopable(to_loud(out, -23, 3.0, -3), X) * db(gain)
def netting(gain, seed, floor=0.0):
    """Debris netting working in the wind, following the same gusts."""
    if not have('406380'): return None
    x = field('406380', 0, 220, 5200, seed); n = len(x); g = gusts(n_(SEC + X), seed)[:n]; k = n_(X); w = np.linspace(0, 1, k); g[:k] = g[:k] * w + gusts(n_(SEC + X), seed)[n:n + k] * (1 - w); return x * (floor + (1 - floor) * g ** 1.5)[:, None] * db(gain)
def placed(events, sec=SEC, room=None, wet=-8.0):
    """[(sound, dB, at seconds, pan)] on a loop; reverb tails run over the seam."""
    T = np.zeros((n_(sec) + n_(6), 2))
    for x, g, at, p in events:
        if x is None: continue
        y = pan(x, p) * db(g); a = n_(at); y = y[:len(T) - a]; T[a:a + len(y)] += y
    return wrap(mix((T, 0), (conv(T, room), wet)) if room is not None else T, n_(sec))
DRIPS = ((.16, 1.2), (3.27, 1.4), (4.78, 1.2), (7.97, 1.5), (10.02, 1.2)); FLUTTER = ((4.07, 1.3), (9.25, .8), (15.11, 1.3), (17.34, 2.2), (19.6, 2.6), (22.79, 1.6))
def real_drip(i, st=0.0):
    x = fs('547253'); a, d = DRIPS[i % len(DRIPS)]; return drip(i) if x is None else norm(speed(fade(hp(cut(x, a, d), 160), .001, .3), 2 ** (st / 12)), 0)
def flutter(i, st=0.0):
    x = fs('338214'); a, d = FLUTTER[i % len(FLUTTER)]; return None if x is None else norm(speed(fade(lp(hp(cut(x, a, d), 130), 6500), .12, .35), 2 ** (st / 12)), 0)
def highline(i): return bed(-22.5, high_wind(0, 230, 1250, 61), moan(-3.5, 61), field('182872', -7, 70, 1700, 7), netting(-15, 61))
def highline_in(i):
    """Under the slabs: the same wind through concrete, three leaks finding their puddles, and the netting outside lifting now and then."""
    r = rng(62); ev = []
    for period, jitter, st, g, p in ((3.7, .35, -3, -13, -.55), (6.1, .8, 1.5, -18, .45), (10.3, 1.6, -6, -14, .8)):
        at = r.uniform(.2, period); k = 0
        while at < SEC - .5: ev.append((real_drip(k + int(-st), st + r.uniform(-.4, .4)), g + r.uniform(-3, 1), at, p)); at += period + r.uniform(-jitter, jitter); k += 1
    ev += [(flutter(k + 2, -2), g, at, p) for k, (g, at, p) in enumerate(((-13, 6.5, -.8), (-10, 17.2, .7), (-15, 29.0, -.3), (-11, 40.6, .85)))]; hall = ir(1.7, 2.2, 63, 5200, 1300, .012, early=((.019, -9, -.7), (.031, -10, .8), (.047, -12, .1)), smear=.002, edark=6000)
    return bed(-25.5, lp(high_wind(0, 110, 430, 61), 620), lp(moan(-3, 61), 420), field('182872', -13, 60, 420, 8), placed(ev, SEC, hall, -4) * db(-9))
def passing(x, rise=.35, bend=.02):
    """Something driving through: swells, goes by, sinks away a hair lower in pitch."""
    if x is None: return None
    n = len(x); t = np.linspace(0, 1, n); e = np.where(t < rise, np.sin(np.clip(t / rise, 0, 1) * np.pi / 2) ** 2, np.cos(np.clip((t - rise) / (1 - rise), 0, 1) * np.pi / 2) ** 1.5); at = np.cumsum(1 + bend * .5 - bend / (1 + np.exp(-(t - rise) * 16))); at = at[at < n - 1]; return np.interp(at, np.arange(n), x * e)
def far_cut(i, a, d, lo, st=0.0, mid=0.0): x = fs(i); return None if x is None else shelf(speed(fade(hp(cut(x, a, d), lo, 3), .02, .1), 2 ** (st / 12)), 380, mid)   # mid: dB above 380 Hz, so rumbling things are heard through the wind
def highline_far(i):
    """The city, heard from above: everything arrives late, dark and already echoed by the streets."""
    street = lambda x, cutoff, target=-24, wet=0: distant(x, i, cutoff, 2.8, wet, target)
    if i == 0: return street(passing(far_cut('572365', 4, 10, 380)), 2300)
    if i == 1: return street(passing(far_cut('572365', 19, 9, 380, -.6), .55), 1900, -25)
    if i == 2: return street(passing(far_cut('577312', 80, 9.5, 420, .5), .4), 2100, -25)
    if i == 3: return street(far_cut('164627', .25, 1.9, 150, -2), 1500)
    if i == 4: return street(far_cut('322129', 4.24, .66, 150, -3), 1500, -24.5)
    if i == 5: return street(far_cut('322129', 8.12, 1.4, 150, 1), 1400, -25)
    if i == 6: return street(passing(far_cut('482204', 4.6, 8, 120, -1, 6), .5, .008), 1700, -21.5)
    if i == 7: return street(passing(far_cut('557464', 26, 11, 130, 0, 9), .55, .006), 1700, -21.5)
    if i == 8: return distant(far_cut('460235', 24.0, 2.9, 130, 2, 7), i, 1900, 2.4, 0, -21.5)
    if i == 9: return distant(far_cut('460235', 34.0, 3.4, 130, 4, 7), i, 1700, 2.4, 0, -22)
    if i == 10: x = far_cut('463678', 19.84, 2.6, 90, -7); return distant(x, i, 1900, 2.6, -1, -24)
    if i == 11: return distant(passing(far_cut('567106', 5, 13, 110, 1, 8), .45, .03), i, 1700, 1.6, -5, -21.5)
    return distant(passing(far_cut('71486', 47, 11, 110, 2, 8), .5, .02), i, 1500, 1.6, -5, -22)
def highline_near(i):
    out = lambda x, target=-23, t=.5, wet=-15: None if x is None else to_loud(fade(reverb(x, ir(t, t * 1.3, i + 90, 6500, 1800, .02), wet), .002, .25), target, .4, -3)
    if i < 3:   # netting: a crack as it goes taut, then the flutter
        x = fs('406380'); a = (8.6, 25.88, 20.18)[i]; f = flutter(i + 1, -1); return out(None if x is None or f is None else mix((norm(fade(hp(cut(x, a, .32), 160), .004, .2), 0), 0), (f, -4, .06), (bp(noise(.05, i), 500, 3800) * decay(n_(.05), .02) * 2, -9, .03)), -24)
    if i < 6: a, d = ((1.45, 1.5), (11.95, 1.0), (5.12, 1.6))[i - 3]; x = fs('162156'); return out(None if x is None else shelf(fade(hp(cut(x, a, d), 260), .01, .3), 6000, -7), -20.5)
    if i < 9: a, d, st = ((4.12, 2.2, 3), (19.84, 2.4, 5), (39.98, 2.4, 1))[i - 6]; x = fs('463678'); return out(None if x is None else speed(fade(lp(hp(cut(x, a, d), 170), 5200), .001, 1.0), 2 ** (st / 12)), -21)
    if i == 9: x = fs('622086'); return out(None if x is None else fade(lp(hp(cut(x, 40.3, 2.6), 150), 5000), .1, .8), -22.5)
    return out(real_drip(i, (-2, 2)[i % 2]), -24.5, 1.1, -8)

def build(out):
    J = [(f'amb/{c}/01.ogg', f, (0,)) for c, f in (('drydock', drydock), ('drydock_in', drydock_in), ('outpost', outpost), ('outpost_in', outpost_in), ('blackridge', blackridge), ('blackridge_in', blackridge_in), ('highline', highline), ('highline_in', highline_in))]
    for c, f, n in (('drydock_far', drydock_far, 12), ('drydock_near', drydock_near, 7), ('outpost_far', outpost_far, 10), ('outpost_near', outpost_near, 6), ('blackridge_far', blackridge_far, 8), ('blackridge_near', blackridge_near, 9), ('highline_near', highline_near, 12), ('fire', fire, 1), ('steam', steam, 1)): J += [(f'amb/{c}/{i + 1:02d}.wav', f, (i,)) for i in range(n)]
    J += [(f'amb/highline_far/{i + 1:02d}.ogg', highline_far, (i,)) for i in range(13)]
    return J + [(f'amb/thunder/{i + 1:02d}.ogg', thunder, (i, True)) for i in range(5)] + [(f'amb/thunder_far/{i + 1:02d}.ogg', thunder, (i,)) for i in range(6)]
