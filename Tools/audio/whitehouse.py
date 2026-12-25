"""The White House: the secret (quest/...), its undead and bosses (wh/...). Names, lengths and what each one is for: Core/WhCues.cs.
Real recordings carry it where there are good ones; everything that has to meet a picture to the tenth of a second is built around its times here."""
from dsp import *
from foley import series, clean
from world import pick, stack, dust, chips, tick, whoosh, thump, metalring
from undead import creak, clunk, arcs, body, ring
from ambience import radio, groan, slow
import feedback, music

def R(i, a, d, lo=90, st=0.0, hi=None, fi=.001, fo=.05):
    """A piece of a recording: from a, d seconds long, st semitones up. None while it is not there."""
    x = fs(i)
    if x is None: return None
    y = hp(cut(x, a, d), lo, 2); y = lp(y, hi) if hi else y; y = speed(y, 2 ** (st / 12)) if st else y; return norm(fade(y, fi, min(fo, len(y) / SR / 2)), 0)
def hit(i, k=0, d=.6, lo=90, st=0.0): return pick([i] if isinstance(i, str) else i, k, d, st, lo)
def room(x, t=1.6, wet=-13, seed=1, bright=5200, dark=1100, pre=.018): return reverb(stereo(x), ir(t, t * 1.3, seed, bright, dark, pre), wet)
def done(x, loudness, fo=.2, win=.4, fi=.0005, ceil=-1.2): return to_loud(fade(mono(x), fi, fo), loudness, win, ceil)
def small(x): return peak(shelf(hp(mono(x), 48), 105, -9, False), 230, 2.5, .8)      # laptop speakers play nothing below 90 Hz: what is down there only eats the level
def hard(x, loudness, fo=.2, drive=9, win=.1): return fade(dense(small(x), loudness, win, -1, drive), .0004, fo)
def tt(sec): return np.arange(n_(sec)) / SR
def curve(sec, *p): return np.interp(tt(sec), [a for a, _ in p], [b for _, b in p])
def fire_bed(sec, seed, lo=90, hi=5200, flutter=14, slope=.9): f = np.clip(slow(n_(sec), flutter / 2, rng(seed + 2)), -1.6, 2.2); return bp(pink(sec, seed, False, slope), lo, hi) * (1 + .4 * f)
def crackle(sec, seed, per=14, lo=900):
    r = rng(seed); y = np.zeros(n_(sec))
    for _ in range(int(sec * per)): a = int(r.integers(0, max(1, len(y) - 900))); s = hp(noise(.015, int(r.integers(1e6))), r.uniform(lo, 3000)) * decay(n_(.015), r.uniform(.003, .011)) * r.uniform(.05, 1) ** 2 * 2; y[a:a + len(s)] += s[:len(y) - a]
    return y
def bell(f, sec, t60, seed=0, partials=(.5, 1, 1.19, 1.5, 2, 2.51, 2.66, 3.01, 4.1), amps=(.5, 1, .7, .4, .7, .35, .3, .25, .15)):
    p = np.array(partials); return modes(p * f, t60 * np.array([1.2, 1, .8, .65, .55, .4, .35, .3, .2])[:len(p)], amps[:len(p)], sec, seed)
def loop_of(sec, make, x=.8):
    """make(seconds) -> sound; the seam is cross-faded."""
    return loopable(make(sec + x), x)
def level_loop(y, loudness): n = len(y); return to_loud(np.concatenate([y, y]), loudness, .4, -3)[n:]
def voice(f, sec, vowels, seed=0, breath=.12, rough=0.0, vib=.012):
    """A throat without words. f: pitch curve in Hz; vowels: [(second, F1, F2, F3)]."""
    n = n_(sec); r = rng(seed); f = np.broadcast_to(f, (n,)) * (1 + vib * np.sin(2 * np.pi * 5.1 * tt(sec) + 1) + .006 * slow(n, 6, r)); g = music.saw(f, n); g = g * (1 + rough * np.clip(slow(n, 34, r), -1, 1)) + noise(sec, seed + 1) * breath * 3; y = 0
    for k, (q, a) in enumerate(((9, 1), (12, .7), (14, .4))): y = y + sweep_filter(g, curve(sec, *[(v[0], v[k + 1]) for v in vowels]), q) * a
    return y

# ---- the house answers -----------------------------------------------------------------------------
def right(i):
    """Warm and clear: two low felt notes a fifth apart, a small bell above them, all rising."""
    T = mix((music.key('D4', 2.4, .9, 1), 0), (music.key('A4', 2.4, 1, 2), 0, .11), (music.key('F#5', 2.2, .9, 3), -2, .22), (pan(feedback.bar(1480, 1.6, 1.1, 4, .5), .2), -13, .24), (music.strings(('D3', 'A3', 'F#4'), 1.1, 1500, .12, 1.0, 5), -9)); return done(room(T, 1.8, -12, 3), -16, .7)
def sigh(i):
    """A wrong move: the old house lets out its breath, and a beam gives."""
    d = 2.2; t = np.linspace(0, 1, n_(d)); e = np.sin(np.pi * np.clip(t * 1.05, 0, 1) ** .55) ** 1.6; a = sweep_filter(noise(d, i + 3), 620 * 2 ** (-1.5 * t), 3.2) * 3 + sweep_filter(noise(d, i + 7), 1500 * 2 ** (-1.3 * t), 5) * 1.2; v = voice(150 * 2 ** (-.45 * t) * (.97 + .03 * i), d, [(0, 420, 900, 2300), (1, 520, 850, 2200), (d, 300, 700, 2100)], i, .6)
    return done(room(stack((a * e, 0), (v * e, -5), (creak(i + 3, .7), -11, .75)), 2.2, -10, i), -17, .7, fi=.03)
def step_done(i):
    T = music.Tape(5.0)
    for at, n in ((0, 'D3'), (.0, 'A3'), (.28, 'D4'), (.56, 'F#4'), (.84, 'A4'), (1.12, 'D5')): T.put(music.key(n, 3.5, .95, int(at * 9)), at, -3)
    T.put(music.strings(('D3', 'A3', 'F#4', 'D4'), 2.6, 1900, .9, 2.0, 2), .2, -5); T.put(music.toll(146.8, 4.5, 3), 1.12, -7); T.put(music.drum(1.4, 2, .2), 1.12, -8); return music.finish(T.once(-7, 3.0, 1.5), -15)
def hint_lamp(i):
    r = rng(i + 4); d = 1.6; g = np.zeros(n_(d)); a = .02
    while a < 1.2: w = r.uniform(.03, .12); g[n_(a):n_(a + w)] = r.uniform(.5, 1); a += w + r.uniform(.03, .16)
    g = lp(g, 300); t = tt(d); b = bp(sum(np.sin(2 * np.pi * 120 * k * t + k * k) * k ** -.5 for k in range(1, 30)) * .25, 240, 6000); return done(room(stack((b * g, 0), (arcs(d, i, 30) * g, -9), (metalring(4100, i, .12), -14, .02)), .9, -15, i), -20, .3)
def hint_portrait(i): d = 3.2; r = pick(['353125', '426816'], i, 1.4, -7, 200); return done(room(stack((creak(i + 12, 1.3), -7), (creak(i + 15, 1.0), -9, 1.4), (r, -7, .5), (bp(noise(d, i), 1800, 7000) * curve(d, (0, 0), (1.2, 1), (d, 0)) * (1 + .6 * np.clip(slow(n_(d), 22, rng(i)), -1, 2)) * .5, -8), (voice(98, d, [(0, 300, 700, 2100), (d, 350, 800, 2200)], 3, .4) * curve(d, (0, 0), (1.5, 1), (d, 0)), -13)), 1.8, -11, 5), -19, .8, fi=.05)
def paper(i): return done(stack((pick(['353125', '426816'], i, .9, 0, 180), 0), (crackle(.6, i, 24, 2500), -14, .05)), -20, .15)
def glass(i): return done(room(stack((ring(i, 2700, .35), 0), (tick(2100, .02, i), -5), (thump(420, 260, .05, .01), -8)), .9, -14), -19, .2)

# ---- 1: the clocks ---------------------------------------------------------------------------------
def tock(k, seed=0): f = (1150, 860)[k % 2]; return stack((hit('398275', 3 + k, .09, 300, -7), -3), (tick(f, .03, seed + k), -2), (thump(300 - 60 * (k % 2), 170, .07, .012), -3), (modes(np.array([410, 655, 1120]) * (1, .9)[k % 2], [.09, .07, .04], [1, .6, .4], .14, k), -5))
def clock_tick(i):
    L = 2.0; T = np.zeros(n_(L + 1.5)); w = [mono(room(tock(k, 5), .7, -13, 3)) for k in (0, 1)]
    for k in (0, 1): x = w[k][:len(T) - n_(.1 + k)]; T[n_(.1 + k):n_(.1 + k) + len(x)] += x
    return level_loop(wrap(T, n_(L)), -21)
def clock_turn(i): r = rng(i + 5); parts = [(tick(1500 + 300 * (k % 2), .02, i * 9 + k), -3 + r.uniform(-3, 0), k * .055 + r.uniform(0, .01)) for k in range(6)]; return done(room(stack(*parts, (clunk(1, 1.7), -7, .36), (hit('108849', i, .3, 400), -9)), .8, -15), -18, .15)
def strike(f=174.6, sec=4.2, seed=0):
    """A coiled gong in a long wooden case, with the hammer lifted just before."""
    b = bell(f, sec, 4.4, seed, (1, 2.0, 2.76, 4.07, 5.4, 6.9), (1, .8, .6, .35, .2, .12)); real = R('234268', (7.27, 8.80, 10.10, 11.4)[seed % 4], 1.25, 90, 0, None, .001, .5); return stack((b, 0), (real, -2), (thump(210, 120, .09, .012), -6))
def clock_strike(i): return done(room(stack((bp(noise(.22, i), 700, 3000) * curve(.22, (0, 0), (.15, 1), (.22, 0)), -17), (strike(174.6, 4.2, i), 0, .22)), 1.8, -12), -14, 1.2)
def clocks_together(i):
    T = np.zeros((n_(9.5), 2))
    for k, (f, p, late) in enumerate(((174.6, -.5, 0), (130.8, .6, .035), (220, -.9, .06), (155.6, .9, .02))):
        for s in range(3): x = pan(strike(f, 4.4, k + s), p) * db(-3); a = n_(late + s * 1.75); x = x[:len(T) - a]; T[a:a + len(x)] += x
    return fade(dense(room(mix((T, 0), (stereo(thump(90, 45, 1.2, .1)), -5), (music.strings(('D3', 'F3', 'A3'), 5.5, 1200, 2.0, 2.0, 4, 7), -14, 1.5)), 3.4, -8, 9, 5000, 900, .04), -13, .4, -1, 6), .0005, 2.2)
def canvas_burn(i):
    def make(d): return stack((fire_bed(d, 5, 140, 6500), 0), (crackle(d, 8, 30, 1500), -4), (bp(noise(d, 9), 2500, 9000) * (1 + .7 * np.clip(slow(n_(d), 9, rng(4)), -1, 2)), -13), (R('483318', 4, d, 120), -6))
    return level_loop(loop_of(5.0, make), -19)

# ---- 2: the lantern and the hearths ----------------------------------------------------------------
def lantern_take(i): return done(stack((metalring(1500, i, .3), 0), (metalring(980, i + 2, .4), -3, .07), (ring(i, 2100, .15), -8, .05), (whoosh(i, 260, 900, .35), -6, .06), (creak(i + 20, .16), -12, .02)), -18, .12)
def lantern_set(i): return done(room(stack((thump(230, 130, .07, .012), 0), (metalring(1250, i, .25), -3), (metalring(1700, i + 3, .15), -8, .06), (ring(i + 4, 1900, .12), -9)), .7, -16), -18, .15)
def lantern(low):
    def make(d):
        if not low: return stack((fire_bed(d, 21, 110, 2600, 9), 0), (crackle(d, 22, 5, 1500), -9), (bp(noise(d, 23), 200, 520) * (1 + .5 * np.clip(slow(n_(d), 5, rng(9)), -1, 2)), -3))
        g = np.clip(.4 + .6 * slow(n_(d), 3.2, rng(31)), .05, 1.6); return stack((bp(noise(d, 32), 900, 4200) * g, 0), (crackle(d, 33, 11, 2200), 0), (bp(noise(d, 34), 160, 420) * g * g, -5))
    return level_loop(loop_of(4.0, make), -21 if low else -19)
def lantern_loop(i): return lantern(False)
def lantern_low(i): return lantern(True)
def lantern_feed(i): r = rng(i + 3); return done(room(stack((whoosh(i, 300, 2200, .5, 1.3, .35), 0), (fire_bed(.8, i + 40, 120, 3000) * curve(.8, (0, 0), (.12, 1), (.8, 0)), -1, .1), (feedback.bar(587.3 * 2 ** (r.integers(0, 3) * 2 / 12), .9, .6, i, .3), -11, .14)), 1, -14), -17, .3, fi=.01)
def lantern_out(i): d = 1.8; return done(room(stack((whoosh(i, 1600, 300, .3, 1.2, .2), 0), (bp(noise(d, 4), 2500, 9000) * decay(n_(d), 1.2, .02), -5, .05), (sine(np.linspace(392, 277, n_(1.2))) * decay(n_(1.2), 1.0, .02), -10, .1), (crackle(.8, 5, 12, 2500), -9, .2)), 1.6, -11), -17, .5)
def ignite(i, size=1.0):
    d = 1.9; g = R(('244926', '386379', '507720')[i % 3], 0, 1.2, 80, -3 * size); return stack((g, -3), (sat(thump(150 / size, 62, .4, .05, .3), 2), -4), (bp(pink(d, i + 4, False, .8), 80, 3600) * curve(d, (0, 0), (.09, 1), (.45, .7), (d, 0)) * 2, 0), (crackle(d, i + 6, 22, 1000), -6, .1))
def hearth_light(i): return hard(room(stack((ignite(i, 1.25), 0), (hit(series('Sheyvan', 'Wood Impact Multiple'), i, .5, 100, -3), -13, .3), (feedback.bar(293.7, 2.0, 1.4, i, .3), -14, .15)), 1.7, -13), -14, .8, 7, .4)
def key(i): return done(room(stack((R('495812', 0, .8, 500), -3), (metalring(2900, 1, .3), -4), (metalring(3700, 2, .25), -7, .08), (feedback.bar(1174.7, 1.4, 1.0, 3, .5), -10, .12), (feedback.bar(1760, 1.4, 1.0, 4, .4), -13, .22)), 1, -13), -17, .3)

# ---- 3: the call ------------------------------------------------------------------------------------
def phone_ring(i):
    """A black desk telephone: two seconds of bells, a pause with the bells still singing."""
    L = 5.0; x = R('456433', 19.26, 3.2, 300, -1, None, .01, .6); t = tt(2.0)
    if x is None: x = stack(((modes([980, 1230, 2610, 3420], [2.4, 2.2, 1, .7], [1, .9, .4, .3], 3.2, 1)) * curve(3.2, (0, 0), (.02, 1), (2, 1), (3.2, .1)), 0), (sum(pad(np.concatenate([np.zeros(n_(k * .05)), tick(2600, .02, k)]), n_(2.2)) for k in range(40)), -5))
    y = mono(room(stack((x, 0), (bp(noise(2.0, 3), 200, 500) * (np.sin(2 * np.pi * 20 * t) > 0), -18)), 1.3, -15, 4)); return level_loop(wrap(y, n_(L)), -14)
def phone_pick(i): return done(stack((R('444399', .2, .45, 250), 0), (thump(260, 150, .06, .01), -7, .02), (metalring(1900, 2, .5), -14, .02)), -17, .08)
def phone_down(i): return done(stack((R('467200', .15, .9, 200), 0), (thump(230, 120, .07, .01), -5, .02), (modes([980, 1230], [1.2, 1], [1, .8], 1.0, 3), -13, .02)), -16, .25)
def line(x, seed=0, crack=-34):
    """What a long bad telephone line leaves of a sound."""
    x = mono(x)[:n_(2.1)]; y = bp(sat(norm(bp(x, 380, 3100, 3), 0) * 1.6, 2.2), 420, 2900, 3); d = len(y) / SR; return stack((norm(y, 0), 0), (bp(noise(d, seed), 700, 2700), crack + 10), (crackle(d, seed + 1, 7, 1500), crack + 6))
def phone_static(i):
    def make(d): return bp(stack((bp(noise(d, 1), 500, 2800) * (1 + .4 * np.clip(slow(n_(d), 2, rng(5)), -1, 2)), 0), (crackle(d, 2, 16, 1200), 3), (sum(np.sin(2 * np.pi * 60 * k * tt(d)) / k for k in (5, 7, 9, 13)), -14), (sine(np.interp(tt(d), [0, d / 2, d], [1900, 1350, 1900])) * np.clip(slow(n_(d), .7, rng(8)), 0, 1), -16)), 380, 3000)
    return level_loop(loop_of(6.0, make), -23)
def plug_in(i): return done(stack((R('170379', 0, .5, 200) if i == 0 else R('379072', 0, .5, 200), -4), (tick(2300, .02, i), -2), (clunk(i, 1.9), -5, .035), (metalring(2600, i, .12), -9, .04)), -17, .06)
def plug_out(i): return done(stack((R('170378', 0, .4, 200), -5), (whoosh(i, 900, 2400, .07), -9), (tick(1700, .02, i), -3, .04), (thump(330, 200, .05, .01), -5, .04), (metalring(2100, i, .1), -11, .045)), -18, .06)
def line_open(i):
    r = rng(6); T = [(clunk(k, 1.3 + .1 * (k % 4)), -3 - k * .8 if k < 5 else -7, .05 + k * .16 + r.uniform(0, .05)) for k in range(10)]; hum = sum(np.sin(2 * np.pi * f * tt(3)) * g for f, g in ((120, 1), (240, .6), (360, .4))) * curve(3, (0, 0), (1.4, 1), (3, 0)); return done(room(stack(*T, (hum, -13), (mono(right(0)), -1, 1.55)), 2.0, -12, 8), -15, .8)
def map_lamp(i): return done(room(stack((clunk(i, 2.2), 0), (tick(2500, .02, i), -5), (sine(660, .5) * decay(n_(.5), .4), -11)), .8, -16), -19, .15)

# The twelve: each a thing one knows, struck the way that thing is struck.
def strokes(x, *at): return stack(*[(x, g, a) for a, g in at])
def bells(k):
    if k == 0: return room(stack((R('207355', 0.02, 1.95, 60, -4, None, .001, .5), 0), (bell(110, 2.6, 3.2, 1), -7)), 3.0, -9, 11, 3500, 700, .06), 1.0          # church: one deep stroke, a whole tower round it
    if k == 1: b = stack((bell(740, 1.7, 2.3, 2, (1, 2.0, 2.74, 3.76, 5.1), (1, .5, .5, .3, .2)), 0), (tick(2300, .02, 1), -9)); return room(strokes(b, (0, 0), (.36, 0)), .7, -20, 2), .8      # ship: a pair, open air
    if k == 2: s = R('448512', 0, .42, 1500); return room(stack(*[(speed(s, 2 ** (v / 12)), g, t) for t, g, v in ((0, 0, 0), (.24, -3, 1), (.48, 0, -.5), (.72, -3, .7), (.96, -1, 0))]), .4, -22), .2      # sleigh: a trot of little bells
    if k == 3: return R('519280', .84, 1.6, 500, 0, None, .001, .5), .4         # bicycle: tring tring
    if k == 4: b = modes(np.array([1, 1.48, 2.13, 2.9]) * 410, [.22, .16, .1, .07], [1, .8, .5, .3], .4, 4); c = stack((b, 0), (tick(1100, .02, 3), -7), (R('411786', 7.86, .5, 300, -5), -3)); return strokes(c, (0, 0), (.31, -4), (.78, -1), (.98, -6)), .15      # cow: dull tin, out of step
    if k == 5: return stack((clunk(2, 1.9), -13), (tick(1500, .03, 2), -13, .09), (R('494565', .29, 1.35, 400, 0, None, .001, .4), 0, .16)), .3      # shop door: latch, creak, a small bell on a spring
    if k == 6: b = lambda st: stack((bell(1175 * 2 ** (st / 12), .9, 1.0, 6, (1, 2.03, 2.9, 4.2, 5.6), (1, .7, .5, .35, .2)), 0), (R('200318', .3, .5, 500, st - 2), -6), (tick(2600, .02, 6), -6)); return stack(*[(b((.2, -.2)[j % 2]), (0, -5)[j % 2], j * .29) for j in range(6)]), .4         # school: swung by hand, clang clang clang
    if k == 7: return stack((tock(0), -2), (tock(1), -2, .4), (bp(noise(.3, 2), 600, 2600) * curve(.3, (0, 0), (.25, 1), (.3, 0)), -14, .55), (strike(130.8, 2.2, 1), 0, .85)), .7      # long case clock: tick, tock, then the gong
    if k == 8: b = stack((bell(880, .8, .9, 5, (1, 1.52, 2.36, 3.1, 4.3), (1, .8, .7, .4, .3)), 0), (tick(3000, .02, 4), -5)); return stack((strokes(b, *[(j * .105, -1 if j % 2 else 0) for j in range(13)]), 0), (R('418705', 1.35, 1.4, 300), -7)), .3      # fire engine: hammered without a pause
    if k == 9: return R('398281', 0, 1.6, 600, 3, None, .0005, .6), .6          # hotel desk: one clean ping
    if k == 10: return stack((strokes(R('66952', 0, .9, 150, 0, None, .0005, .5), (0, 0), (.21, 0), (.42, 0)), 0), (bp(pink(1.6, 6), 300, 2200) * curve(1.6, (0, .3), (.5, 1), (1.6, 0)), -25)), .4      # ring: three hard ones, and the hall wakes up
    r = rng(12); return stack(*[(modes(np.array([1, 2.76, 5.4]) * f, [1.1, .5, .25], [1, .35, .15], 1.3, j), r.uniform(-7, 0), a) for j, (f, a) in enumerate(((1568, 0), (2093, .13), (1318.5, .2), (2637, .39), (1760, .47), (2349, .7), (1568, .83), (2093, 1.1)))]), .8      # wind chimes: glassy, no order
def quest_bell(k): x, fo = bells(k); return done(x[:n_(2.4)], -14, fo, .4, .0004)
def line_bell(k): x, fo = bells(k); return done(line(mono(x), k + 3), -16, min(fo, .4), .4, .004)

# ---- 4: eagles ---------------------------------------------------------------------------------------
def stone(sec, seed, st=0.0):
    """Stone on stone: grains that catch, with weight under them."""
    n = n_(sec); r = rng(seed); g = np.clip(.55 + .5 * slow(n, 7, r), .05, 1.6) * np.clip(1 + .6 * slow(n, 45, r), .1, 2.4); y = bp(noise(sec, seed), 130, 900) * 1.6 + bp(noise(sec, seed + 1), 900, 3800) * .55; real = R('424169', .3, min(sec, 2.5), 80, st); y = y * g; return stack((norm(y, 0), 0), (real, -5), (bp(pink(sec, seed + 2, False, 1.6), 38, 130) * 3, -6))[:n]
def eagle_wake(i): return hard(room(stack((stone(1.3, 3) * curve(1.3, (0, 0), (.15, 1), (1, .8), (1.3, 0)), 0), (hit(series('Sheyvan', 'Gravel Stone'), 1, 1.2), -9, .2), (voice(curve(1.6, (0, 90), (.7, 140), (1.6, 80)), 1.6, [(0, 400, 1000, 2400), (1.6, 600, 1300, 2500)], 4, .5, .5) * curve(1.6, (0, 0), (.6, 1), (1.6, 0)), -9, .5), (feedback.bar(440, 2, 1.6, 3, .4), -12, .9)), 1.8, -12), -14, .8, 7, .4)
def ash_in(i): r = rng(i + 30); d = .9; t = np.linspace(0, 1, n_(d)); y = sweep_filter(noise(d, i + 3), 400 * 2 ** (2.6 * t), 1.6) * np.sin(np.pi * t ** 1.7) ** 1.3 * 3; return done(room(stack((y, 0), (hit(series('Sheyvan', 'Gravel Stone'), i, .5), -14, .62), (thump(200, 100, .16, .02), -5, .68), (feedback.bar((392, 440, 493.9, 587.3)[i % 4], .8, .6, i, .3), -13, .7)), 1.2, -13), -17, .3, fi=.01)
def eagle_wings(i): return hard(room(stack((stone(.9, i + 11, 2) * curve(.9, (0, 0), (.1, 1), (.7, .8), (.9, 0)), 0), (hit(series('Sheyvan', 'Gravel Stone'), i + 4, .9), -8, .3), (R(('389634', '426303')[i % 2], 0, .7, 120, -5), -7, .2), (thump(130, 62, .3, .03), -4, .8)), 1.4, -13), -15, .5, 7, .4)
def eagle_full(i):
    T = stack((stone(1.4, 21) * curve(1.4, (0, .3), (.4, 1), (1.4, 0)), -2), (R('389634', 0, .9, 100, -7), -3, .3), (R('426303', 0, .9, 100, -6), -5, .7)); cry = sum(music.saw(curve(1.1, (0, 1300 * m), (.12, 1900 * m), (.5, 1650 * m), (1.1, 1050 * m)), n_(1.1)) * .4 for m in (1, 1.01)); cry = bp(cry * (1 + .5 * noise(1.1, 3)), 900, 5200) * curve(1.1, (0, 0), (.05, 1), (.6, .7), (1.1, 0)); return hard(room(stack((T, 0), (cry, -8, .9), (mono(right(0)), -2, 1.9)), 2.2, -10, 5), -14, 1, 6, .4)
def feather(i): return done(room(stack((metalring(1900, 2, .6), -2), (feedback.bar(740, 1.8, 1.4, 5, .5), -4), (feedback.bar(1108.7, 1.8, 1.4, 6, .4), -7, .08), (whoosh(3, 500, 2600, .4), -10)), 1.2, -12), -17, .4)

# ---- 5: desk, wall, levers, door ---------------------------------------------------------------------
def desk_open(i): return done(room(stack((tick(2700, .02, 3), -4), (clunk(1, 1.8), -4, .1), (R('151906', 0, 1.4, 90), -2, .3), (creak(6, .8), -5, .35), (thump(170, 85, .18, .02), -2, 1.2), (metalring(1400, 4, .2), -14, 1.21)), 1, -14), -16, .3)
def desk_slot(i): return done(room(stack((metalring(1500 + 90 * i, i, .2), -4), (clunk(i, 1.5), 0, .09), (feedback.bar((440, 554.4, 659.3)[i % 3], 1.3, .9, i, .4), -8, .1)), 1, -14), -17, .3)
def wall_grind(i):
    d = 6.0; m = curve(d, (0, 0), (.3, 1), (5.3, 1), (5.6, 0), (d, 0)); return hard(room(stack((stone(d, 40, -5) * m, 0), (stone(d, 47, -9) * m, -4), (bp(pink(d, 8, False, 1.7), 32, 140) * m * 4, -3), (clunk(0, .6), -1), *[(hit(series('Sheyvan', 'Rubble|Debris'), k, 1.4, 80, -3), -11 + k % 3, .5 + k * .75) for k in range(6)], (sat(thump(110, 38, .9, .06), 2), 1, 5.35), (dust(1.2, 3, 200, 2600), -12, 5.4)), 3.0, -9, 6, 3500, 600, .04), -12, 1.2, 8, .4)
def lever(i): return hard(room(stack((creak(8, .42), -3), (creak(11, .25), -6, .15), (clunk(0, .8), 0, .42), (thump(110, 46, .45, .04), -2, .42), (metalring(620, 3, .7), -9, .42), (arcs(.35, 6, 50) * decay(n_(.35), .25), -12, .43)), 2.0, -11), -13, .7, 8, .4)
def lamp_green(i): return done(room(stack((clunk(2, 1.6), 0), (sine(880, .4) * decay(n_(.4), .35, .002), -8, .06), (sine(1318.5, .5) * decay(n_(.5), .4, .002), -10, .2)), 1.6, -12), -17, .3)
def blast_door(i):
    d = 5.0; mot = lp(music.saw(curve(d, (0, 30), (.8, 92), (3.9, 92), (4.4, 40), (d, 30)), n_(d)), 900) * curve(d, (0, 0), (.4, 1), (4, 1), (4.5, 0)); return hard(room(stack((bp(noise(.9, 3), 1200, 9000) * decay(n_(.9), .6, .01) * 2, -4), (clunk(0, .55), 0, .12), (clunk(1, .7), -3, .45), (mot, -7, .4), (stone(3.6, 61, -3) * curve(3.6, (0, 0), (.3, 1), (3.3, 1), (3.6, 0)), -8, .7), (R('234720', 0, 2.5, 60, -4), -8, .8), (groan(3, 48, 2.2), -9, 1.6), (sat(thump(92, 34, 1.0, .06), 2.2), 1, 4.25), (metalring(210, 5, 1.5), -9, 4.25)), 2.8, -9, 7, 3800, 700, .03), -11.5, 1.0, 9, .4)

# ---- 6: the oath --------------------------------------------------------------------------------------
def oath_begin(i): return hard(room(stack((mono(lantern_set(1)), -2), (stone(1.0, 71, -4) * curve(1, (0, 0), (.2, 1), (1, 0)), -6, .2), (sat(thump(120, 40, 1.4, .1), 2), 0, .55), *[(ignite(k, 1.2), -4, .7 + k * .28) for k in range(4)], (mono(music.toll(73.4, 5, 3)), -3, .55)), 2.8, -9, 4), -12.5, 1.3, 7, .4)
def brazier_light(i): return hard(room(stack((ignite(i, 1.35), 0), (metalring(430, i, .5), -12, .02)), 1.8, -12), -13.5, .8, 7, .4)
def brazier_burn(i): return level_loop(loop_of(5.0, lambda d: stack((fire_bed(d, 81, 70, 3400, 11), 0), (crackle(d, 82, 16, 900), -5), (R('483308', 6, d, 90), -5))), -18)
def brazier_low(i):
    """Somebody has his hands in the fire: it spits and gutters, and a thin whine calls for help. Meant to be noticed."""
    L = 2.4; n = n_(L); t = np.arange(2 * n) / SR; g = .55 + .45 * np.clip(np.sin(2 * np.pi * t / .6 + .6), 0, 1) ** .5; z = np.tile(noise(L, 91), 2); y = bp(z, 900, 5200) * g * 1.5 + bp(z, 150, 500) * g ** 2 * 1.4 + (np.sin(2 * np.pi * 1550 * t + 5 * np.sin(2 * np.pi * t / .6)) * .22 + np.sin(2 * np.pi * 2325 * t + 5 * np.sin(2 * np.pi * t / .6)) * .13) * g ** 3; c = np.tile(crackle(L, 92, 26, 2000), 2); return to_loud(y * .5 + c * .4, -14.5, .4, -1.5)[n:]
def brazier_out(i): d = 1.6; return hard(room(stack((bp(noise(d, i + 4), 1500, 9000) * decay(n_(d), 1.0, .01) * 2, 0), (sat(thump(170, 58, .5, .05), 2), 0), (R('569609', 0, 1.2, 600), -8), (sine(np.linspace(330, 208, n_(1.0))) * decay(n_(1.0), .8, .01), -8, .05)), 1.8, -11), -13.5, .5, 7, .4)
def oath_done(i): T = music.Tape(5.5); [T.put(music.toll(f, 5, k), at, -3) for k, (f, at) in enumerate(((73.4, 0), (110, .5), (146.8, 1.0), (185, 1.5)))]; T.put(music.strings(('D3', 'A3', 'D4', 'F#4', 'A4'), 3.6, 2300, 1.0, 1.8, 3), .3, -3); T.put(stereo(ignite(1, 1.4)), 1.5, -6); T.put(music.drum(1.6, 1, .4), 1.5, -2); return music.finish(T.once(-7, 3.2, 1.8), -14)
def oath_failed(i): T = music.Tape(3.6); T.put(stereo(brazier_out(3)), 0, -3); T.put(stereo(sigh(1)), .5, 0); [T.put(music.toll(f, 4, k), .3 + k * .6, -5) for k, f in enumerate((92.5, 77.8))]; return music.finish(T.once(-8, 2.8, 1.6), -16)

# ---- 7: the night of the fire --------------------------------------------------------------------------
def era_1814(i):
    """The clocks run backwards, the air goes out of the house, and it catches fire."""
    d = 6.5; T = np.zeros((n_(d + 2), 2)); at = 0.; k = 0; r = rng(3)
    while at < 3.2: x = pan(tock(k)[::-1] if k % 2 else tock(k), r.uniform(-.8, .8)); a = n_(at); T[a:a + len(x)] += x * db(-9 + at * 2); at += .32 * .88 ** k + .035; k += 1
    suck = swell_in(3.4, 7); boomy = stereo(sat(thump(120, 32, 2.2, .14), 2.2)); roar_ = np.column_stack([fire_bed(3.8, 7 + c, 70, 3600) for c in (0, 1)]) * curve(3.8, (0, 0), (.1, 1), (1.2, .8), (3.8, 0))[:, None]
    y = mix((T, 0), (suck, -3), (boomy, 1, 3.4), (roar_, -1, 3.4), (stereo(ignite(2, 1.8)), -3, 3.38), (music.toll(69.3, 5, 2), -1, 3.4), (music.toll(65.4, 5, 5), -4, 4.4)); return fade(dense(reverb(y, ir(3.4, 4, 13, 4200, 700, .04), -9), -11, .4, -1, 8), .01, 2.2)
def swell_in(sec, seed): t = np.linspace(0, 1, n_(sec)); y = np.column_stack([sweep_filter(noise(sec, seed + c), 180 * 2 ** (4 * t), 1.4) for c in (0, 1)]) * (t ** 2.6)[:, None] * 2.6; return fade(y, .05, .02)
def valve_gurgle(i):
    """The valve that has pressure: bubbles knocking in a pipe, high enough to find it by ear through the shooting."""
    L = 3.0; r = rng(5); T = np.zeros(n_(L + 1.5)); at = 0.
    while at < L: d = r.uniform(.04, .1); f0 = r.uniform(330, 900); t = tt(d); b = np.sin(2 * np.pi * np.cumsum(f0 * (1 + 1.3 * t / d)) / SR) * np.sin(np.pi * t / d) ** 1.2 * r.uniform(.4, 1); a = n_(at); T[a:a + len(b)] += b; at += r.uniform(.03, .11)
    T = stack((T, 0), (R('62516', 0, 2.2, 150), -9), *[(metalring(f, k, .45), -5, .1 + k * .5) for k, f in enumerate((1650, 1480, 1830, 1390, 1720, 1560))]); y = mono(reverb(T, ir(.5, .6, 3, 5000, 1500, .004), -5)); return level_loop(wrap(y, n_(L)) + loopable(bp(noise(L + .5, 6), 1800, 6000), .5) * .1, -15)
def valve_burst(i): d = 3.0; return hard(room(stack((metalring(700, 1, .5), -2), (clunk(0, 1.1), -2), (R('506157', 0, 1.5, 90), 0, .08), (R('442773', 0, 1.8, 90, -2), -3, .3), (bp(noise(d, 4), 500, 8000) * curve(d, (0, 0), (.06, 1), (1.6, .8), (d, 0)), -4, .05), (bp(pink(d, 5), 90, 500) * curve(d, (0, 0), (.15, 1), (d, 0)), -3, .05)), 1, -16), -12, .7, 8, .4)
def douse(i): d = 2.8; return hard(room(stack((R(('442773', '506157')[i % 2], 0, 1.6, 80, -i), 0), (bp(noise(d, 14 + i), 2200, 11000) * decay(n_(d), 2.0, .03) * 1.6, -2, .05), (R('569609', 0, 2.0, 700), -6, .05), (sat(thump(140, 48, .6, .05), 2), -2)), 1.1, -15), -11.5, .8, 8, .4)
def horn(sec, f, seed): return music.brass((f, f * 1.5), sec, seed, 1500)
def standard_plant(i): return hard(room(stack((whoosh(4, 300, 1500, .25), -7), (sat(thump(150, 48, .5, .04), 2.2), 0, .2), (hit(series('Sheyvan', 'Rubble'), 2, .9), -7, .22), (ignite(1, 1.3), -3, .25), (mono(horn(.9, 116.5, 3)), -5, .3)), 1.6, -13), -12.5, .7, 8, .4)
def standard_loop(i):
    def make(d): flap = np.clip(slow(n_(d), 9, rng(6)), 0, 2.2); return stack((fire_bed(d, 101, 90, 3600, 12), 0), (bp(noise(d, 102), 250, 2600) * flap ** 2, -4), (crackle(d, 103, 12), -7))
    y = loop_of(4.0, make); n = len(y); t = np.arange(n) / SR; k = lambda f: round(f * n / SR) * SR / n; call = (music.saw(np.full(2 * n, k(116.5)), 2 * n)[n:] + music.saw(np.full(2 * n, k(123.5)), 2 * n)[n:]) * np.sin(np.pi * t / t[-1]) ** 2; return level_loop(norm(y, 0) + lp(call, 700) * .4, -17)
def standard_pull(i): return hard(room(stack((creak(3, .3), -5), (R('593875', 0, .8, 90), -8), (sat(thump(170, 66, .3, .03), 2), 0, .28), (hit(series('Sheyvan', 'Rubble'), 4, .8), -7, .28), (bp(noise(1.2, 5), 1800, 8000) * decay(n_(1.2), .9, .02) * 1.6, -5, .35), (feedback.bar(293.7, 1.5, 1.1, 2, .4), -9, .4)), 1.3, -14), -13, .5, 8, .4)
def dawn(i):
    T = music.Tape(9.0); T.put(music.strings(('D3', 'A3', 'D4', 'F#4'), 6.0, 1500, 2.6, 2.6, 1), .2, -2); T.put(music.strings(('A4', 'D5', 'F#5'), 4.5, 3200, 2.6, 2.4, 2), 2.2, -8); d = 5.0; T.put(np.column_stack([sweep_filter(noise(d, c), 2600 * 2 ** (-2.6 * np.linspace(0, 1, n_(d))), 1.2) for c in (0, 1)]) * curve(d, (0, .1), (.4, 1), (d, 0))[:, None], 0, -3)
    for at, n in ((2.6, 'D5'), (3.3, 'F#5'), (4.0, 'A5'), (5.2, 'D6')): T.put(music.key(n, 3.5, .7, int(at * 3)), at, -9)
    return music.finish(T.once(-6, 3.6, 2.6), -15)
def ember_ready(i): return done(room(stack((lantern_feed(2), 0), (feedback.bar(587.3, 1.4, 1, 1, .5), -4, .15), (feedback.bar(880, 1.4, 1, 2, .5), -6, .27)), 1.3, -13), -16, .4)
def ember(i): d = 2.4; return hard(room(stack((ignite(1, 1.7), 0), (sat(thump(190, 46, .9, .07), 2.4), 0), (whoosh(7, 200, 2600, 1.4, 1.1, .3), 2, .02), (bp(pink(d, 9, False, .7), 80, 4200) * curve(d, (0, 0), (.06, 1), (.7, .7), (d, 0)) * 2, 0), (crackle(d, 4, 40, 1200), -5, .2)), 1.7, -13), -9, .9, 10, .4)

# ---- traps ----------------------------------------------------------------------------------------------
def crystal(sec, seed, per=60):
    r = rng(seed); y = np.zeros(n_(sec))
    for _ in range(int(sec * per)): a = int(len(y) * r.random() ** 1.6 * .9); k = modes(np.array([1, 1.62, 2.4]) * r.uniform(2300, 6500), [.16, .1, .06], [1, .5, .3], .2, int(r.integers(1e6))) * db(r.uniform(-20, 0)) * (1 - a / len(y)); k = k[:len(y) - a]; y[a:a + len(k)] += k
    return y
def chandelier_fall(i): return hard(room(stack((creak(2, .25), -4), (metalring(900, 2, .3), -3, .03), (crystal(1.0, 4, 40)[::-1][:n_(.9)], -10), (whoosh(6, 200, 900, .85, 1.4, .95), -3, .05), (R('541601', 0, 2.5, 100), 0, .9), (sat(thump(120, 40, .9, .05), 2.4), 0, .9), (modes(np.array([170, 263, 411, 640, 1010]), [1.4, 1.1, .8, .6, .4], [1, .8, .7, .5, .3], 1.6, 3), -5, .9), (crystal(2.2, 8, 70), -5, .92), (ignite(2, 1.3), -7, .95)), 2.0, -12), -9.5, 1.0, 10, .4)
def chandelier_winch(i):
    L = 1.6; T = np.zeros(n_(L + .8))
    for k in range(8): x = stack((tick(1300 + 160 * (k % 2), .03, k % 4), 0), (metalring(760, k % 3, .2), -8), (thump(240, 130, .05, .01), -6)); a = n_(k * .2); T[a:a + len(x)] += x
    return level_loop(wrap(stack((T, 0), (creak(5, .9), -12, .3), (crystal(1.6, 6, 12), -16)), n_(L)), -19)

# ---- the special undead ----------------------------------------------------------------------------------
def detail_step(i): r = rng(i + 70); return hard(room(stack((thump(150, 66, .2, .025), 0), (thump(320, 140, .07, .012), -5), (R(('475854', '475856', '475861', '475863')[i % 4], 0, .3, 100, -3), -3), (metalring(r.uniform(1500, 2000), i, .1), -17, .04), (hit(series('Joao_Janz', 'Clothes'), i, .25), -10, .02)), .7, -17, i), -14, .1, 7)
def detail_radio(i): return done(radio(i + 40), -18, .05)
def detail_plate(i): r = rng(i + 90); return hard(stack((hit(series('FilmmakersManual', 'Metal Hit'), i, .35, 120, -4), -3), (modes(np.array([1, 1.7, 2.6, 3.9]) * r.uniform(640, 760), [.1, .07, .05, .03], [1, .7, .5, .3], .16, i), 0), (thump(280, 120, .1, .014), 0), (tick(2900, .015, i), -4)), -11.5, .06, 8)
def detail_break(i): return hard(room(stack((detail_plate(i), 0), (hit(series('Sheyvan', 'Wood Break'), i + 3, .7, 150, 2), -1, .01), (chips(.9, i + 5, 30, 1600, 5200), 2, .03), (tick(2700, .05, i), 2), (sat(thump(210, 70, .35, .03), 2), -5), (hit(series('Sheyvan', 'Stone Impact'), i + 2, .9, 140, 1), -4, .06), (metalring(1100, i, .4), -6, .22), (metalring(1500, i + 1, .3), -9, .38)), 1.1, -14), -9.5, .3, 9)
def burster_hiss(i):
    L = 1.5; n = n_(L); t = np.arange(2 * n) / SR; z = np.tile(noise(L, 3), 2); p = np.clip(np.sin(2 * np.pi * 2 * t), 0, 1) ** .6; y = norm(bp(z, 2600, 9000) * (.25 + .75 * p) + bp(z, 700, 2200) * .35 * p + (np.sin(2 * np.pi * 2300 * t + 2 * np.sin(2 * np.pi * 2 * t)) + .5 * np.sin(2 * np.pi * 3440 * t + 3 * np.sin(2 * np.pi * 2 * t))) * p * .16, 0); real = R('575261', 1, L + .3, 900)
    if real is not None: y = y + np.tile(loopable(real, .3), 2)[:2 * n] * (.3 + .7 * p) * .5
    b = np.zeros(n); r = rng(4)
    for k in range(5): d = r.uniform(.05, .09); s = tt(d); g = np.sin(2 * np.pi * np.cumsum(r.uniform(180, 420) * (1 + s / d)) / SR) * np.sin(np.pi * s / d); a = int(r.integers(0, n - len(g))); b[a:a + len(g)] += g
    return to_loud(y * .6 + np.tile(b, 2) * .4, -16, .4, -2)[n:]
def burster_fuse(i):
    d = 1.2; t = tt(d); u = t / d; ph = np.cumsum(4.5 * 2 ** (2.6 * u)) / SR; g = lp(.2 + .8 * (np.sin(2 * np.pi * ph) > -.2), 90); y = sweep_filter(noise(d, i + 5), 2200 * 2 ** (1.3 * u), 1.8) * 2.4; w = np.sin(2 * np.pi * np.cumsum(780 * 2 ** (1.4 * u)) / SR) * .5; return fade(dense(stack(((y + w) * g * (.8 + .2 * u), 0), (groan(i + 2, 110, 1.2)[:n_(d)], -14)), -11.5, .1, -1, 9), .005, .01)
def burster_burst(i): d = 2.0; g = series('JarredGibb', 'gore'); return hard(room(stack((sat(thump(230, 52, .5, .04), 2.4), 0), (hit(g, i, .6, 70, -4), 0), (hit(['546089', '495118'] + g, i, .7, 90, -5), -2, .02), (hp(noise(.05, i), 700) * decay(n_(.05), .02) * 3, -2), (bp(noise(d, i + 3), 900, 9500) * decay(n_(d), 1.4, .01) * 2, -3, .02), (hit(g, i + 3, .5, 100, -2), -9, .25), (hit(g, i + 5, .4, 100, 0), -12, .5)), 1.2, -14), -8.5, .7, 11)
def burster_gas(i): return level_loop(loop_of(4.0, lambda d: stack((bp(noise(d, 7), 1500, 8000) * (1 + .35 * np.clip(slow(n_(d), 2, rng(2)), -1.5, 2)), 0), (bp(noise(d, 8), 250, 900) * (1 + .5 * np.clip(slow(n_(d), 5, rng(3)), -1, 2)), 0), (crackle(d, 9, 9, 1800), -12))), -20)
def wailer_hum(i):
    """She hums to herself, somewhere: three notes that slide and do not close."""
    r = rng(i + 7); d = 3.2; a = 392 * 2 ** (r.integers(-2, 3) / 12); p = [(0, a), (.7, a * 1.189), (1.5, a * 1.122), (2.3, a * .944), (d, a * .92)]; y = voice(curve(d, *p), d, [(0, 330, 800, 2600), (1.5, 380, 950, 2700), (d, 300, 750, 2500)], i, .25, 0, .016) * curve(d, (0, 0), (.3, 1), (1.3, .8), (1.5, .9), (2.6, .7), (d, 0)); return done(room(y, 2.8, -4, i + 3, 4200, 900, .05), -20, .8, fi=.03)
def wailer_breath(i):
    """Breathes in for exactly 1.5 s, higher and higher: whoever hears it has that long to hit her."""
    d = 1.5; t = np.linspace(0, 1, n_(d)); a = sweep_filter(noise(d, i + 3), 700 * 2 ** (2.3 * t), 3.4) * 3 + sweep_filter(noise(d, i + 5), 1900 * 2 ** (1.5 * t), 6) * 2; v = voice(260 * 2 ** (1.55 * t), d, [(0, 500, 1300, 2700), (d, 900, 1900, 3300)], i, .5, .5) ; real = R(('241563', '242618')[i % 2], 0, 1.0, 300, -3); e = (.6 + .4 * t) * (1 + .18 * np.sin(2 * np.pi * np.cumsum(7 + 14 * t) / SR)); w = (np.sin(2 * np.pi * np.cumsum(1500 * 2 ** (1.25 * t)) / SR) + .6 * np.sin(2 * np.pi * np.cumsum(2260 * 2 ** (1.25 * t)) / SR)) * (.8 + .2 * t); y = stack((norm(a * e, 0), 0), (norm(v, 0) * t ** 1.2, -7), (real, -9, .1), (w, -8)); return fade(dense(cut(y, 0, d), -10, .1, -1, 9), .03, .012)
def wailer_scream(i):
    d = 2.1; x = fs(('261419', '278108', '384213')[i % 3]); real = None
    if x is not None: m = follow(x, .01, .2); a = max(0, int(np.argmax(m > m.max() * .3)) - n_(.02)); real = comp(norm(hp(fade(x[a:a + n_(d)], .003, .5), 250), 0), -20, 4, .002, .1, 6)
    f = curve(d, (0, 900), (.08, 1480), (.9, 1320), (1.5, 1180), (d, 700)) * (1 + .02 * i); v = sum(voice(f * k, d, [(0, 900, 1700, 3200), (.2, 1050, 2100, 3600), (d, 700, 1500, 3000)], i + j, .3, .9, .03) for j, k in enumerate((1, 1.06, .5))); e = curve(d, (0, .5), (.04, 1), (1.4, .85), (d, 0)); hiss = sweep_filter(noise(d, i), 3600, 2) * 2
    return hard(room(stack((real, 0), (norm(v * e, 0), -3), (hiss * e, -13)), 2.4, -10, i + 2, 6500, 1200, .03), -8.5, .7, 10, .4)
def wailer_choke(i): d = .55; t = np.linspace(0, 1, n_(d)); v = voice(700 * 2 ** (-1.6 * t), d, [(0, 900, 1700, 3000), (d, 450, 1000, 2400)], i, .6, 1.4) * (1 - t) ** .7 * (1 + .6 * np.sign(np.sin(2 * np.pi * 21 * t * d))); return hard(room(stack((v, 0), (hit(series('tonsil5', 'Hit|Pain'), i, .5, 150, 4), -3), (bp(noise(.3, i), 800, 5000) * decay(n_(.3), .2) * 2, -7, .1)), 1.4, -13), -13, .3, 7, .4)
def lamp_burst(i): return hard(room(stack((R(('565637', '558969', '126465')[i % 3], 0, .9, 400, 1), 0), (hp(noise(.02, i), 2500) * decay(n_(.02), .006) * 3, -2), (arcs(.4, i + 5, 60) * decay(n_(.4), .3), -7, .01), (chips(.8, i + 9, 14, 3500, 9500), -9, .15)), 1.1, -14), -13, .3, 8)
def lamps_back(i): from undead import neon; return done(room(stack((clunk(1, 1.4), -5), *[(neon(k), -7 - k, .12 + k * .27) for k in range(3)])[:n_(1.75)], 1.2, -14), -20, .4)

# ---- the bosses -------------------------------------------------------------------------------------------
GROWL = ('483769', '483768', '483753', '483757', '483714', '487513', '492516', '449820')
def growl(i, st, target, d): return body(fs(GROWL[i % 8]), st, i, -4, target, d) if have(GROWL[i % 8]) else None
def roar(i, st, seed=0, rough=.8, f=62, d=1.8): t = np.linspace(0, 1, n_(d)); v = voice(f * (1 + .5 * np.sin(np.pi * t)), d, [(0, 350, 800, 2300), (d * .3, 700, 1200, 2600), (d, 380, 800, 2200)], seed + i, .35, rough, .02) * np.sin(np.pi * t ** .6) ** .8; return stack((growl(i, st, -12, d), 0), (norm(v, 0), -4))
def heavy(i, f=110): return stack((sat(thump(f, f * .42, .4, .035, .32), 2.2), 0), (thump(f * 2.4, f, .12, .015), -4), (dust(.4, i, 160, 1700), -10))
def boss_vanish(i): d = .9; t = np.linspace(0, 1, n_(d)); return hard(room(stack((sweep_filter(noise(d, 4), 2600 * 2 ** (-3.2 * t), 1.3) * (1 - t) ** 1.2 * 3, 0), (hit(series('Sheyvan', 'Gravel Stone'), 6, .8), -8, .12), (sat(thump(160, 44, .5, .05), 2), -2), (crackle(d, 5, 40, 1200), -7)), 1.5, -12), -13, .4, 7, .4)
def boss_appear(i): d = .9; return hard(room(stack((mono(swell_in(d, 5)), 0), (crackle(d, 6, 60, 1800) * np.linspace(.7, 1, n_(d)), 0), (sweep_filter(noise(d, 8), np.linspace(1300, 3600, n_(d)), 5) * 3 * np.linspace(.6, 1, n_(d)), -1), ((sine(np.linspace(1250, 2500, n_(d))) + .6 * sine(np.linspace(1880, 3760, n_(d)))) * np.linspace(.5, 1, n_(d)), -9), (sine(np.linspace(110, 330, n_(d))) * np.linspace(0, 1, n_(d)) ** 2, -7), (sat(thump(140, 44, .6, .05), 2), 0, d - .02)), 1.6, -13), -12.5, .5, 8, .4)
# THE BUTLER: silver and old manners
def butler_step(i): return hard(room(stack((heavy(i, 125), 0), (R(('475854', '475856', '475861')[i % 3], 0, .3, 120, -5), -5), (creak(i + 31, .22), -13, .05), (metalring(2300, i, .08), -20)), 1.4, -14, i), -12.5, .2, 8)
def butler_voice(i): return hard(room(roar(i, -4, 0, .5, 74, 1.5), 1.5, -13, i), -12, .4, 8, .4)
def tray(f=430, sec=2.6, seed=0): return modes(np.array([1, 1.58, 2.24, 2.91, 3.63, 4.41, 5.9, 7.2]) * f, np.array([2.2, 1.9, 1.6, 1.3, 1, .8, .5, .4]) * sec / 2.6, [1, .8, .9, .7, .6, .45, .3, .2], sec, seed, .004)
def butler_comes(i): T = music.Tape(4.2); T.put(stereo(strokes(bell(988, 1.6, 1.6, 2), (0, 0), (.42, 0), (.84, 0))), 0, -4); T.put(stereo(heavy(1, 92)), 1.5, 2); T.put(stereo(tray(330, 3, 2)), 1.5, -6); T.put(stereo(roar(2, -6, 3, .7, 58, 2.2)), 1.75, 1); return music.finish(T.once(-8, 2.4, 1.2), -11.5)
def butler_warn(i):
    """Silver drawn over a glove, up to a bright edge just before the blow lands."""
    d = .7; t = np.linspace(0, 1, n_(d)); s = sweep_filter(noise(d, i), 1900 * 2 ** (1.5 * t), 7) * 4 + sum(np.sin(2 * np.pi * np.cumsum(f * 2 ** (.5 * t)) / SR) * g for f, g in ((1580, .5), (2390, .35), (3130, .25))); return fade(dense(stack((s * (.45 + .55 * t ** 1.3), 0), (R(GROWL[i % 4], .1, .7, 120, 2), -9))[:n_(d)], -9.5, .1, -1, 9), .01, .008)
def butler_blow(i): return hard(room(stack((whoosh(i, 300, 1900, .16), -4), (heavy(i, 130), 0, .05), (tray(480, .9, i) * decay(n_(.9), .5), -3, .05), (hit(['427241', '535362', '345441'], i, .3, 90, -3), -2, .05)), 1.1, -15), -9, .35, 10)
def tray_block(i): r = rng(i + 40); return hard(room(stack((tray(r.uniform(470, 640), 1.6, i), 0), (tick(3300, .015, i), -2), (hit(['96629', '96630', '96631', '96632'], i, .5, 300), -6)), .8, -17), -12, .5, 8)
def tray_throw(i): return hard(room(stack((whoosh(i, 900, 4200, .45, 1.8, .3), 0), (tray(700, 1.6, i), 2), (metalring(2500, i, .8), 0), (tray(1130, 1.2, i + 3), -3), (growl(i, -3, -14, .6), -8)), .9, -16), -9.5, .3, 9)
def tray_fly(i): L = .8; n = n_(L); t = np.arange(2 * n) / SR; b = np.clip(np.sin(2 * np.pi * 10 * t), 0, 1) ** 1.5; z = np.tile(noise(L, 6), 2); y = bp(z, 500, 3200) * b * 3 + sum(np.sin(2 * np.pi * f * t) * g for f, g in ((950, .3), (1500, .25), (2125, .15))) * (.45 + .55 * b) * 1.5; return to_loud(y, -11.5, .4, -1.2)[n:]
def tray_catch(i): return hard(room(stack((tray(500, 1.0, 3) * decay(n_(1.0), .4), 0), (thump(240, 110, .1, .012), -1), (hit(series('Joao_Janz', 'Clothes'), 2, .3), -8)), .8, -16), -13, .25, 7)
def tray_knocked(i):
    T = [(tray(420, 2.6, 5), 0), (sat(thump(210, 80, .25, .03), 2), 0), (R('438329', 0, 2.0, 150), -6, .1)]; at = .35; g = .3
    while g > .02: T.append((tray(520, .5, int(at * 50) % 9) * decay(n_(.5), .3), -5 - 9 * (1 - g / .3), at)); at += g; g *= .8      # a plate settling: the taps come faster and faster
    return hard(room(stack(*T), 1.3, -14), -10.5, .4, 9, .4)
def butler_bell(i): b = stack((bell(1244.5, 1.2, 1.1, 3, (1, 2.4, 3.8, 5.2), (1, .5, .3, .2)), 0), (tick(3800, .015, 2), -8)); return done(room(strokes(b, *[(k * .13, -2 * (k % 2)) for k in range(9)]), 2.0, -10), -12.5, .7)
def butler_open(i): return hard(room(stack((roar(5, -1, 6, 1.2, 96, 1.1), 0), (tray(420, 1.6, 8), -8), (hit(series('tonsil5', 'Pain'), i, .7, 90, -6), -4)), 1.3, -14), -12, .3, 8, .4)
def butler_slam(i): return hard(room(stack((heavy(1, 100), 1), (tray(260, 2.8, 4), -1), (tray(395, 2.0, 7), -5), (hit(series('Sheyvan', 'Stone Impact'), 3, .9, 80, -2), -3, .02), (chips(.9, 6, 16), -10, .1)), 2.0, -12), -8.5, .8, 11, .4)
def part(i, st, extra): return hard(room(stack((roar(i, st, i, 1.1, 66, 1.8), 0), (extra, -4, .1)), 2.0, -11), -9, .5, 10, .4)
def butler_part(i): return part(5, -3, tray(300, 1.7, 3))
def boss_death(st, f, extra):
    """The voice runs down, the body comes down, and what held it together goes out."""
    v = roar(4, st, 9, 1.0, f, 2.4); g = np.linspace(0, 1, len(v)); idx = np.cumsum(1 - .5 * g ** 1.2); v = np.interp(idx[idx < len(v) - 1], np.arange(len(v)), v); return hard(room(stack((v, 0), *extra, (heavy(2, 95), 1, 2.3), (heavy(3, 80), -2, 2.75), (dust(1.6, 5, 200, 3200), -9, 2.4), (crackle(1.8, 8, 26), -11, 2.5)), 2.6, -9, 6), -9.5, 1.3, 9, .4)
def butler_death(i): return boss_death(-4, 70, [(tray(420, 2.6, 4), -5, 1.4), (tray(520, .8, 5), -8, 2.9), (tray(560, .6, 6), -11, 3.2), (tray(580, .5, 7), -13, 3.4), (bell(988, 2.0, 2.0, 2), -10, 3.7)])
# THE GARDENER: iron, wet earth, wood
def gardener_step(i): return hard(room(stack((heavy(i + 10, 95), 0), (hit(series('FilmmakersManual', 'Dirt'), i, .4, 70, -5), -2), (hit(['546089', '495118'], i, .3, 100, -6), -11, .06), (creak(i + 41, .3), -13, .08)), .7, -19, i), -12, .2, 8)
def gardener_voice(i): return hard(room(stack((roar(i + 3, -7, 20, 1.0, 52, 1.8), 0), (creak(i + 50, 1.0), -10, .2)), .9, -17, i), -12, .4, 8, .4)
def gardener_drag(i):
    def make(d): g = np.clip(.5 + .6 * slow(n_(d), 1.6, rng(3)), .08, 1.6); return stack((bp(noise(d, 11), 160, 1500) * g * (1 + .4 * np.clip(slow(n_(d), 30, rng(4)), -1, 2)), 0), (R('571673', .5, d, 90, -3), -6), (bp(pink(d, 12, False, 1.4), 60, 220) * g, -2))[:n_(d)]
    return level_loop(loop_of(3.2, make), -17)
def blades(sec, seed, up=True): t = np.linspace(0, 1, n_(sec)); u = t if up else 1 - t; return (sweep_filter(noise(sec, seed), 1500 * 2 ** (1.7 * u), 8) * 4 + sum(np.sin(2 * np.pi * np.cumsum(f * 2 ** (.35 * u)) / SR + 2 * np.sin(2 * np.pi * 31 * t * sec)) * g for f, g in ((1130, .4), (1830, .4), (2870, .25)))) * (.3 + .7 * u)
def gardener_warn(i): d = .7; return fade(dense(stack((blades(d, i), 0), (metalring(840, i, .35), -4), (creak(i + 60, .5), -7, .1)), -11, .1, -1, 8), .004, .008)
def gardener_shears(i): return hard(room(stack((blades(.09, i + 3, False), -4), (clunk(1, 1.5), 0, .08), (metalring(1500, i, .5), 0, .08), (metalring(2350, i + 2, .4), -3, .085), (hit('563654', i, .4, 400, -6), -2, .05), (thump(210, 80, .16, .02), 0, .08)), .8, -17), -8.5, .2, 10)
def roots_warn(i):
    """The ground works: cracks and a growl from below, thicker until they break out."""
    d = .8; t = np.linspace(0, 1, n_(d)); w = [(hit(['95259', '346140', '443293', '418500'], k + i, .3, 200, -2), -8 + k, .06 + k * .11) for k in range(6)]; return fade(dense(cut(stack((bp(noise(d, i + 2), 90, 700) * (1 + .8 * np.clip(slow(n_(d), 28, rng(i)), -1, 2)) * (.4 + .6 * t) * 3, -3), (chips(d, i + 7, 40, 1600, 5200), 2), (sweep_filter(noise(d, i), 1300 * 2 ** (1.4 * t), 5) * (.4 + .6 * t) * 3, 0), *w), 0, d), -9.5, .1, -1, 9), .008, .01)
def roots(i): return hard(room(stack((sat(thump(170, 46, .5, .04), 2.4), 0), (hit(series('FilmmakersManual', 'Dirt'), i + 2, .5, 70, -4), 0), (hit(series('Sheyvan', 'Wood Break'), i * 2 + 1, .9, 110, -4), -1, .01), (hit(series('Sheyvan', 'Gravel Stone'), i + 2, 1.2), -6, .1), (whoosh(i, 200, 1500, .3), -6)), .8, -18), -9, .4, 10)
def gardener_comes(i): T = music.Tape(4.4); T.put(stereo(blades(1.0, 5)), 0, -7); T.put(stereo(gardener_shears(0)), 1.0, -1); T.put(stereo(heavy(3, 85)), 1.7, 2); T.put(stereo(hit(series('Sheyvan', 'Wood Break'), 4, 1.0, 80, -6)), 1.72, -3); T.put(stereo(roar(6, -8, 4, 1.0, 48, 2.4)), 1.9, 1); return music.finish(T.once(-10, 1.8, 1.2), -11.5)
def gardener_part(i): return part(6, -7, hit(series('Sheyvan', 'Wood Break'), 6, 1.2, 80, -5))
def gardener_ground(i): return hard(room(stack((heavy(4, 105), 1), (metalring(620, 3, .8), -1), (metalring(980, 5, .6), -4, .01), (blades(.3, 7, False), -8, .02), (hit(series('FilmmakersManual', 'Dirt'), 3, .5, 70, -4), -1)), .8, -18), -9.5, .4, 10, .4)
def gardener_furrow(i): d = 1.1; return hard(room(stack((bp(noise(d, 6), 90, 1500) * curve(d, (0, .4), (.15, 1), (.85, .9), (d, 0)) * (1 + .7 * np.clip(slow(n_(d), 24, rng(4)), -1, 2)) * 2, 0), *[(hit(series('FilmmakersManual', 'Dirt') + series('Sheyvan', 'Wood Break'), k * 3, .5, 80, -4), -3 + k * .3, .04 + k * .13) for k in range(7)], (hit(series('Sheyvan', 'Gravel Stone'), 5, 1.3), -6, .4)), .8, -18), -10, .3, 9, .4)
def gardener_death(i): return boss_death(-8, 50, [(blades(.8, 9, False), -10, 1.2), (metalring(700, 2, 1.0), -4, 2.0), (metalring(1050, 4, .8), -7, 2.5), *[(hit(series('Sheyvan', 'Wood Break'), k * 2, 1.0, 80, -5), -5, .7 + k * .45) for k in range(4)]])
# THE GENERAL: fire and a blade
def general_step(i): return hard(room(stack((heavy(i + 20, 110), 0), (bp(noise(.5, i + 5), 1800, 8000) * decay(n_(.5), .35, .01), -10, .03), (metalring(2600, i, .14), -15, .02), (crackle(.4, i, 30), -11, .03)), .7, -19, i), -12, .2, 8)
def general_voice(i): d = 1.7; return hard(room(stack((roar(i + 1, -5, 30, 1.3, 68, d), 0), (fire_bed(d, i + 6, 200, 5000) * curve(d, (0, 0), (.3, 1), (d, 0)), -6)), .9, -16, i), -11.5, .4, 8, .4)
def general_fire(i): return level_loop(loop_of(4.0, lambda d: stack((fire_bed(d, 121, 80, 4200, 16), 0), (crackle(d, 122, 26, 1000), -5), (R('483304', 5, d, 90), -4), (bp(pink(d, 123, False, 1.3), 60, 260), -2))), -16)
def general_deflect(i): r = rng(i + 80); return hard(stack((whoosh(i, 900, 3800, .22, 1.5, .2), 0), (bp(noise(.3, i), 2500, 9000) * decay(n_(.3), .2, .002) * 2, -3), (thump(r.uniform(260, 330), 140, .08, .015), -4)), -15, .1, 7)
def general_warn(i):
    """The sabre goes back and sings: a pure rising edge that nothing else in the fight has."""
    d = .7; t = np.linspace(0, 1, n_(d)); f = 1480 * 2 ** (.75 * t); y = sum(np.sin(2 * np.pi * np.cumsum(f * k) / SR) * g for k, g in ((1, 1), (1.503, .6), (2.01, .4), (2.76, .25))) * (.25 + .75 * t); r = R(('563694', '577619', '276872')[i % 3], 0, .7, 700); return fade(dense(stack((y, -4), (r, -2), (sweep_filter(noise(d, i), f * 1.4, 6) * 3 * t, -4))[:n_(d)], -11, .1, -1, 8), .004, .008)
def general_sabre(i): return hard(room(stack((whoosh(i, 600, 5200, .26, 2.4, .35), 0), (whoosh(i + 4, 200, 1400, .32, 1.4, .4), -1), (fire_bed(.6, i + 3, 150, 4600) * curve(.6, (0, 0), (.12, 1), (.6, 0)), -2), (metalring(2100, i, .5), -7, .08)), .8, -17), -9.5, .25, 10)
def general_steam(i): d = 1.6; return done(stack((bp(noise(d, i + 3), 2200, 11000) * curve(d, (0, 0), (.08, 1), (.5, .6), (d, 0)), 0), (R('569609', .2 + i * .5, 1.2, 800), -5)), -17, .4, fi=.01)
def general_doused(i): return hard(room(stack((douse(1), 0), (roar(7, 0, 33, 1.4, 105, 1.4), -1, .25), (bp(noise(3, 8), 2500, 11000) * decay(n_(3), 2.4, .05) * 1.5, -5, .2)), 1.0, -15), -9.5, .9, 9, .4)
def general_relight(i): return hard(room(stack((mono(swell_in(.6, 4)), -3), (ignite(2, 1.8), 0, .5), (roar(1, -6, 35, 1.0, 64, 1.4), -2, .6)), 1.2, -14), -10, .6, 9, .4)
def general_comes(i): T = music.Tape(5.0); T.put(swell_in(1.4, 9), 0, -2); T.put(stereo(ignite(1, 2.0)), 1.4, 1); T.put(stereo(sat(thump(110, 34, 1.4, .1), 2.4)), 1.4, 1); T.put(stereo(general_warn(0)), 1.8, -6); T.put(stereo(roar(5, -7, 5, 1.2, 56, 2.6)), 2.3, 1); T.put(horn(2.0, 73.4, 5), 1.5, -4); return music.finish(T.once(-9, 2.2, 1.4), -10.5)
def general_part(i): return part(7, -5, ignite(0, 1.8))
def general_lunge(i): d = .7; return hard(room(stack((whoosh(i, 250, 3200, .62, 1.3, .7), 1), (fire_bed(d, 7, 140, 5000) * curve(d, (0, .2), (.5, 1), (d, 0)), 0), (general_warn(i)[:n_(.4)], -9, .15), *[(heavy(k, 120), -5, k * .17) for k in range(4)]), .8, -18), -10, .2, 9, .4)
def general_brand(i): d = .9; t = np.linspace(0, 1, n_(d)); return done(stack((sweep_filter(noise(d, i), 1500 * 2 ** (-1.1 * t), 1.4) * 2.4 * (1 + .6 * np.sin(2 * np.pi * 9 * t * d)) * curve(d, (0, 0), (.06, 1), (d, .5)), 0), (fire_bed(d, i + 4, 120, 3000), -3), (crackle(d, i, 24), -7)), -14, .05, fi=.003)
def brand_lands(i): return hard(room(stack((ignite(i, 1.4), 0), (heavy(i, 140), -4), (crackle(1.2, i + 4, 40), -5, .05)), .8, -18), -11.5, .6, 8, .4)
def general_slam(i): return hard(room(stack((heavy(5, 90), 2), (metalring(880, 2, 1.0), -4), (metalring(1330, 4, .8), -7), (ember(0), -2, .05), (hit(series('Sheyvan', 'Stone Impact'), 7, 1.0, 80, -3), -4, .02)), 1.4, -14), -8, .9, 11, .4)
def general_burnt(i): d = 2.6; return hard(room(stack((bp(pink(d, 6, False, .8), 80, 4600) * curve(d, (0, 1), (.5, .8), (2.0, .1), (d, 0)) * 2, 0), (sweep_filter(noise(d, 3), 3000 * 2 ** (-3 * np.linspace(0, 1, n_(d))), 1.4) * curve(d, (0, 1), (1.8, .4), (d, 0)) * 2, -2), (roar(2, -6, 40, 1.5, 78, 1.6), -3, .4), (heavy(6, 95), 0, 1.75), (metalring(1500, 6, .8), -8, 1.8), (crackle(2.4, 9, 34), -6, .4)), 1.4, -14), -10, .6, 9, .4)
def general_death(i): return boss_death(-6, 60, [(ignite(1, 2.0), -3, .5), (metalring(1500, 3, 1.4), -4, 2.6), (metalring(2100, 5, 1.0), -7, 2.95), (metalring(1800, 4, .8), -10, 3.2), (bp(noise(2.6, 5), 1500, 9000) * decay(n_(2.6), 2.2, .1), -7, 2.4), (bell(146.8, 3.0, 4.0, 3), -5, 3.0)])

def build(out):
    J = []; g = globals(); W = lambda c, f, n=1, e='wav': J.extend((f'{c}/{i + 1:02d}.{e}', f, (i,)) for i in range(n))
    for c, n in dict(right=1, sigh=2, step_done=1, hint_lamp=3, hint_portrait=1, paper=2, glass=1, clock_tick=1, clock_turn=4, clock_strike=2, canvas_burn=1, lantern_take=1, lantern_set=2, lantern_loop=1, lantern_low=1, lantern_feed=4, lantern_out=1, hearth_light=3, key=1, phone_ring=1, phone_pick=1, phone_down=1, phone_static=1, plug_in=2, plug_out=2, line_open=1, map_lamp=3, eagle_wake=1, ash_in=5, eagle_wings=3, eagle_full=1, feather=1, desk_open=1, desk_slot=3, lever=1, lamp_green=1,
        brazier_light=3, brazier_burn=1, brazier_low=1, brazier_out=2, valve_gurgle=1, valve_burst=1, douse=3, standard_plant=1, standard_loop=1, standard_pull=1, ember_ready=1, ember=1).items(): W('quest/' + c, g[c], n)
    for c in ('clocks_together', 'wall_grind', 'blast_door', 'oath_begin', 'oath_done', 'oath_failed', 'era_1814', 'dawn'): W('quest/' + c, g[c], 1, 'ogg')
    for k in range(12): J += [(f'quest/bell_{k}/01.wav', quest_bell, (k,)), (f'quest/line_{k}/01.wav', line_bell, (k,))]
    for c, n in dict(chandelier_fall=1, chandelier_winch=1, detail_step=5, detail_radio=5, detail_plate=5, detail_break=2, burster_hiss=1, burster_fuse=2, burster_burst=3, burster_gas=1, wailer_hum=4, wailer_breath=2, wailer_scream=3, wailer_choke=3, lamp_burst=5, lamps_back=1, boss_vanish=1, boss_appear=1,
        butler_step=4, butler_voice=4, butler_warn=3, butler_blow=3, tray_block=6, tray_throw=2, tray_fly=1, tray_catch=1, tray_knocked=1, butler_bell=1, butler_open=2, butler_slam=1, butler_part=1, gardener_step=4, gardener_voice=4, gardener_drag=1, gardener_warn=3, gardener_shears=3, roots_warn=3, roots=4, gardener_part=1, gardener_ground=1, gardener_furrow=1,
        general_step=4, general_voice=4, general_fire=1, general_deflect=5, general_warn=3, general_sabre=3, general_steam=3, general_doused=1, general_relight=1, general_part=1, general_lunge=2, general_brand=2, brand_lands=3, general_slam=1, general_burnt=1).items(): W('wh/' + c, g[c], n)
    for c in ('butler_comes', 'butler_death', 'gardener_comes', 'gardener_death', 'general_comes', 'general_death'): W('wh/' + c, g[c], 1, 'ogg')
    return J
