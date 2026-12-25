"""The White House: the sound of its wings (amb/wh_...) and its music (music/wh_...). HouseAmbience.cs and MusicPlayer.cs choose among them.
All tunes are our own, but for one that is long free: the Lullaby op. 49 no. 4 (Brahms, 1868) in the nursery, on our own music box. Rooms of the ruin: whruin.py."""
from dsp import *
from foley import series
from world import pick, stack, chips, tick, whoosh, thump, metalring
from undead import creak, clunk
from ambience import SEC, field, wind, hum, bed, distant, event, groan, slow, drip, real_drip, placed, high_wind, moan, passing
from whitehouse import R, hit, room, done, tt, curve, crackle, fire_bed, crystal, bell, horn, stone
import feedback, music
from music import Tape, finish, strings, key, drum, bass, stab, saw, hz, toll, metal, tickh, swell

# ---- beds: quiet, so that steps in the next room are the point -------------------------------------------
def dull(x, f): n = len(x); return lp(np.concatenate([x, x]), f)[n:]      # a filter on a loop: twice round, or the seam clicks
def b_snow(i): return bed(-23.5, high_wind(0, 260, 1500, 211), field('481148', -4, 90, 7000, 4), moan(-9, 211, (147, 196, 262, 349)), dull(field('400992', -9, 90, 6000, 5), 4000))
def b_west_on(i): return bed(-25, field('610548', 0, 80, 5200, 8), field('237299', -4, 70, 2600, 9), field('572700', -8, 110, 5000, 10), field('362121', -10, 140, 1800, 6), hum(-10, 60, 4))
def b_bunker(i): return bed(-28, hum(-6, 30, 6), dull(wind(0, 60, 220, 1.6, 241, .7, .1), 500), field('475509', -6, 90, 2600, 12), field('73025', -14, 60, 500, 13))
def b_bunker_on(i): return bed(-23, field('606933', 0, 60, 900, 14), field('73025', -3, 70, 2600, 15), hum(-4, 60, 7), field('237299', -9, 90, 2200, 16))
def b_tunnel(i):
    r = rng(251); ev = []
    for period, jit, st, g, p in ((2.9, .5, -3, -10, -.6), (4.7, .9, 1.5, -13, .5), (7.9, 1.6, -6, -9, .8), (11.0, 2.0, 3, -12, -.2)):
        at = r.uniform(.2, period); k = 0
        while at < SEC - .5: ev.append((real_drip(k + int(st) + 7, st + r.uniform(-.5, .5)), g + r.uniform(-4, 1), at, p)); at += period + r.uniform(-jit, jit); k += 1
    ev += [(metalring(260 + 40 * k, k, 1.2), -21 - k, 8 + 12.5 * k, (-.7, .6, -.3)[k]) for k in range(3)]; return bed(-25.5, placed(ev, SEC, ir(2.6, 3.2, 251, 4200, 900, .02), -2), dull(wind(-3, 70, 300, 1.6, 252, .8, .3), 700), field('413476', -11, 120, 1500, 17), hum(-16, 60, 8))
def alarm_bells(sec, seed, g):
    """Church bells rung by people who are afraid: no order, from all sides."""
    r = rng(seed); ev = []
    for f, period, p in ((196, 1.9, -.8), (233, 1.4, .7), (164.8, 2.6, .2)):
        at = r.uniform(0, 1)
        while at < sec - .3: ev.append((lp(bell(f, 3.2, 3.0, int(at * 10)), 1500), g + r.uniform(-5, 0), at, p)); at += period * r.uniform(.75, 1.3)
    return placed(ev, sec, ir(3.6, 4.2, seed, 1500, 500, .12), 3)
def b_1814(i): return bed(-20, field('483308', 0, 60, 9000, 19), field('196619', -2, 60, 9000, 20), high_wind(-6, 200, 1200, 271), alarm_bells(SEC, 272, -20))
def b_1814_in(i): return bed(-22, dull(field('483308', 0, 50, 5000, 19), 1400), dull(field('196619', -1, 50, 5000, 21), 900), stereo(loopable(crackle(SEC + 2, 273, 7, 900), 2.0)[:n_(SEC)]) * db(-26), dull(alarm_bells(SEC, 272, -24), 700), wind(-6, 80, 380, 1.4, 274, 1.0, .6))
def b_morning(i): return bed(-27, high_wind(-2, 200, 800, 281), field('400992', -6, 120, 3000, 22), dull(field('390120', -8, 150, 3000, 23), 2200))

# ---- single sounds ---------------------------------------------------------------------------------------
def near(x, i, target=-22, t=1.2, wet=-8, fo=.4): return None if x is None else to_loud(fade(reverb(x, ir(t, t * 1.3, i + 5, 4200, 1000, .02), wet), .003, fo), target, .4, -4)
CREAKS = ['572645', '269722', '504082', '495659', '257935']
def state_far(i):   # a door, a chair, a single low piano string in the ball room, something heavy put down
    return [lambda: distant(hit(['518649', '455830', '266767'], i, .9, 70, -4), i, 1200, 3.0, 3, -23), lambda: distant(mono(key(('D2', 'A1', 'F2', 'C#3')[i // 2 % 4], 4.0, .8, i)), i, 1700, 3.4, 1, -22), lambda: distant(event(CREAKS, i, 1.5), i, 1500, 2.6, 2, -25)][i % 3]()
def snow_near(i): return near([lambda: hit(['330966', '389634'], i, .9, 200, -2), lambda: fade(wind(0, 300, 1700, 1.5, 300 + i, 1.0, .4, 3.0)[:, 0], .8, 1.2), lambda: stack((chips(.7, i, 10, 1800, 5000), -8), (whoosh(i, 300, 900, .5), 0), (thump(150, 80, .2, .03), -6, .3))][i % 3](), i, -23, .7, -16)
def snow_far(i): return distant([lambda: hit(['95259', '346140'], i, 1.6, 90, -5), lambda: groan(i, 58, 2.2), lambda: metalring(300 + 30 * i, i, 1.4), lambda: event(['204773', '461558'], i, 1.5)][i % 4](), i, 1500, 2.6, 1, -24)
def blinds(i): r = rng(i + 9); return stack(*[(metalring(r.uniform(1500, 2600), k, .07), r.uniform(-14, 0), k * .045 + r.uniform(0, .02)) for k in range(12)])
def west_near(i): return near([lambda: blinds(i), lambda: stack((clunk(i, 2.0), 0), (tick(2300, .02, i), -5, .06)), lambda: hit(['353125', '426816'], i, 1.1, 200), lambda: hit(['145113', '145120'], i, 1.2, 200)][i % 4](), i, -24, .7, -14)
def west_far(i): return distant([lambda: hit(['518649', '455830'], i, .8, 90, -2), lambda: metalring(420 + 30 * i, i, 1.0), lambda: stack(*[(tick(1600, .02, k), -k, k * .13) for k in range(5)])][i % 3](), i, 1900, 1.3, 0, -25)
def projector(i): return stack(*[(tick(1200 + 200 * (k % 2), .02, k), -8 + 3 * np.sin(k), k / 18) for k in range(int(18 * 2.2))])
def east_near(i): return near([lambda: hit(['575335', '463353'], i, 1.0, 200) if have('575335') else creak(i, .8), lambda: projector(i), lambda: hit(CREAKS, i + 2, 1.1, 120, -2), lambda: stack((clunk(i, 2.1), 0), (metalring(2400, i, .2), -5, .04))][i % 4](), i, -24, 1.0, -10)
def east_far(i): return distant([lambda: event(CREAKS, i + 3, 1.6), lambda: hit(['518649', '266767'], i, .8, 80, -3), lambda: mono(projector(i))][i % 3](), i, 1500, 2.0, 1, -25)
def bunker_near(i): return near([lambda: real_drip(i, -4), lambda: hit(['50674', '413476'], i, .8, 90, -4), lambda: groan(i, 52, 1.6), lambda: stack((clunk(i, .8), 0), (metalring(520, i, .8), -8))][i % 4](), i, -23, 2.0, -5)
def bunker_far(i): return distant([lambda: stack((thump(210, 105, .8, .06), 0), (metalring(230 + 20 * i, i, 2), -1)), lambda: groan(i + 3, 46, 2.6), lambda: hit(['234720', '473797'], i, 1.4, 60, -5)][i % 3](), i, 1100, 3.6, 3, -20)
def tunnel_near(i): return near([lambda: real_drip(i, (-5, 2, -2)[i % 3]), lambda: stack(*[(metalring(330 + 25 * i, k, .5), -3 * k, k * (.19 + .03 * i)) for k in range(4)]), lambda: hit(['569735', '569741', '569737'], i, 1.2, 150), lambda: R('452304', 1, 1.6, 150) if have('452304') else hit('475509', i, 1.4, 150)][i % 4](), i, -22, 2.8, -2)
def tunnel_far(i): return distant([lambda: stack((thump(100, 48, .7, .05), 0), (hit(['50674'], 0, .9, 80, -7), -2)), lambda: groan(i, 60, 2.4), lambda: stack(*[(metalring(250, k, .7), -4 * k, k * .4) for k in range(3)])][i % 3](), i, 1100, 4.0, 3, -22)
def upstairs_near(i): return near([lambda: hit(CREAKS, i, 1.4, 120), lambda: stack(*[(thump(170, 95, .12, .02), -2 * k, k * .62) for k in range(3)], *[(creak(i + k, .3), -13, k * .62 + .06) for k in range(3)]), lambda: hit(['575335'], i, 1.0, 200, -2) if have('575335') else creak(i + 8, 1.0)][i % 3](), i, -24, .6, -13)
def upstairs_far(i): return distant([lambda: event(CREAKS, i + 1, 1.8), lambda: stack((R('121584', 0, 2.0, 200, -3), 0), (R('121584', 0, 2.0, 200, -8), -2, .05)) if have('121584') else groan(i, 80, 1.6), lambda: hit(['518649', '266767'], i, .7, 90, -3)][i % 3](), i, 1600, 1.8, 0, -25)
def fire_near(i): return near([lambda: hit(series('Sheyvan', 'Wood Break'), i, .9, 90, -3), lambda: stack((fire_bed(1.8, i, 90, 4200) * curve(1.8, (0, 0), (.4, 1), (1.8, 0)), 0), (crackle(1.8, i, 40), -4)), lambda: crystal(1.6, i, 50)][i % 3](), i, -19, 1.0, -12)
def fire_far(i): return distant([lambda: stack((hit(series('Sheyvan', 'Rubble|Debris'), i, 2.0, 60, -6), 0), (thump(190, 90, 1.0, .08), -2), (hit(series('Sheyvan', 'Wood Break'), i, 1.2, 120, -4), 0, .1)), lambda: stack((thump(230, 95, .9, .05), -2), (bp(noise(.9, i), 250, 1500) * decay(n_(.9), .6) * 2, 0)), lambda: event(['523421', '104033', '178058'], i, 1.8)][i % 3](), i, 1500, 3.0, 0, -16.5)

# ---- an old tune from the far end of the house ----------------------------------------------------------
LULLABY = [('G4', 0, 1), ('G4', 1, 1), ('Bb4', 2, 3), ('G4', 5, 1), ('G4', 6, 1), ('Bb4', 7, 3), ('G4', 10, .9), ('Bb4', 11, .9), ('Eb5', 12, 1.8), ('D5', 14, .9), ('C5', 15, 1.8), ('C5', 17, .9), ('Bb4', 18, 1.8), ('F4', 20, .9), ('G4', 21, .9), ('Ab4', 22, 1.8), ('F4', 24, .9), ('F4', 25, .9), ('G4', 26, .9), ('Ab4', 27, 2.6)]
def comb(note, seed): f = hz(note) * 2; return modes(np.array([1, 2.98, 5.8]) * f * 2 ** (rng(seed).normal(0, .08) / 12), [1.5, .4, .15], [1, .22, .08], 1.6, seed) + pad(tick(3600, .012, seed) * .12, n_(1.6))
def musicbox(i):
    """Brahms' lullaby on a comb with a tired spring, a little slower with every note. One tooth is missing."""
    stop = (12, 19, 27)[i]; T = np.zeros(n_(26)); at = .2; last = 0
    for k, (n, b, d) in enumerate(LULLABY):
        if b > stop: break
        at += (b - last) * .46 * (1 + .55 * (b / stop) ** 2.2); last = b
        if n == 'D5': continue
        x = comb(n, k); a = n_(at); T[a:a + len(x)] += x
        if b % 3 == 2: x = comb(('Eb3', 'Bb2')[k % 2], k + 30) * .5; T[a:a + len(x)] += x
    y = T[:n_(at + 1.7)]; return to_loud(fade(reverb(y, ir(.9, 1.2, 9, 4200, 1200, .015), -9), .001, .8), -21, .4, -4)

# ---- music -------------------------------------------------------------------------------------------------
# The tune of the house, in three, D minor. The butler rides it, the general marches to it, in the morning it comes home in major.
THEME = [('A4', 0, 3), ('D5', 3, 2), ('C#5', 5, 1), ('F5', 6, 2), ('E5', 8, 1), ('D5', 9, 3), ('Bb4', 12, 2), ('A4', 14, 1), ('G4', 15, 2), ('Bb4', 17, 1), ('A4', 18, 6)]
HARM = [('D3', 'A3', 'F4'), ('D3', 'A3', 'F4'), ('A2', 'E3', 'C#4'), ('D3', 'A3', 'F4'), ('G2', 'D3', 'Bb3'), ('G2', 'D3', 'Bb3'), ('A2', 'E3', 'C#4'), ('A2', 'E3', 'G3')]
def up(n, k=1): return n[:-1] + str(int(n[-1]) + k)
def pluck(note, sec=.5, seed=0, hard_=1.0):
    """A harpsichord: quills, all edge and no body."""
    f = hz(note); n = n_(sec); t = np.arange(n) / SR; y = sum(np.sin(2 * np.pi * f * k * t + k) * (k ** -.75) * np.exp(-t * (3 + .5 * k)) for k in range(1, 22) if f * k < 9000); return pan(fade(y + bp(noise(sec, seed), 2500, 8000) * np.exp(-t / .004) * .8, 0, .05), np.clip((np.log2(f) - 8.5) * .4, -.6, .6)) * .16 * hard_
def snare(seed, g=1.0, sec=.16): return stereo(bp(noise(sec, seed), 900, 6500) * decay(n_(sec), sec * .9, .0008) * 1.4 + thump(260, 175, sec, .01) * .6) * g
def pizz(note, seed=0): f = hz(note); t = tt(.5); return pan(sum(np.sin(2 * np.pi * f * k * t) / k ** 1.4 * np.exp(-t * (8 + 3 * k)) for k in range(1, 9)) + bp(noise(.5, seed), 400, 2200) * np.exp(-t / .006) * .7, rng(seed).uniform(-.5, .5)) * .45
def house(stem):
    """Three-four, 92 to the minute, thirty-two bars. Stems: the empty ball room, the house breathing, pulse, drums, the dance goes mad. The first two are the calm bed, the rest is the fight."""
    b = 60 / 92; bar = 3 * b; N = 32; T = Tape(N * bar)
    if stem == 0:
        for i in range(8): T.put(strings(HARM[i][:2], 4 * bar - .4, 650, 2.4, 2.2, i), i * 4 * bar, -7)
        for rep, drop in ((0, ()), (16, (6, 8, 17))):
            for n, at, d in THEME:
                if at not in drop: T.put(key(n, 4.0, .75, at + rep), (rep * 3 + 3 + at * 1.0) * b + .02 * (at % 2), -6); 
        for i in range(0, N, 2): T.put(key(up(HARM[i // 4][0], -1) if HARM[i // 4][0][-1] == '3' else HARM[i // 4][0], 4.0, .6, i), i * bar, -9)
        return finish(T.loop(-4, 3.8), -22, True)
    if stem == 1:
        for i in range(8): T.put(strings((up(HARM[i][2]), up(HARM[i][1]), ('C#5', 'D5', 'Bb4', 'E5')[i % 4]), 4 * bar - 1.6, 2600, 2.6, 2.4, i + 9, 8, 4), i * 4 * bar + .6, -10)
        for k in range(N * 3): T.put(tickh(k % 7, .03), k * b, -21 + (4 if k % 3 == 0 else 0)); 
        for i, at in enumerate((7, 15, 23, 31)): T.put(metal(i, 220 + 60 * i, 2.6)[::-1] * .7, (at - .9) * bar, -14); T.put(toll(73.4, 4.5, i), at * bar, -13)
        return finish(T.loop(-5, 3.6), -23, True)
    if stem == 2:
        for i in range(N):
            c = HARM[i // 4]; T.put(bass(c[0], .5, i), i * bar, 0); T.put(bass(c[0], .22, i + 1), (i * 3 + 1.5) * b, -5); T.put(bass(c[1], .22, i + 2), (i * 3 + 2) * b, -4)
            for k in (1, 2): [T.put(pizz(n, i * 3 + k), (i * 3 + k) * b, -6) for n in c]
        return finish(T.loop(-13, 1.6), -20, True)
    if stem == 3:
        for i in range(N):
            for x, g, z in ((0, 0, 1.3), (1, -6, .8), (1.5, -4, .9), (2, -6, .8), (2.5, -8, .7)): T.put(drum(z, int(i * 7 + x * 4), .7), (i * 3 + x) * b, g - 4)
            if i % 4 == 3: [T.put(drum(.7, i + k, .8), (i * 3 + 2 + k / 3) * b, -9 + k * 1.5) for k in range(3)]
            for k in range(6): T.put(tickh(i * 6 + k, .04), (i * 3 + k / 2) * b, -24 + (4 if k % 2 else 0))
        return finish(T.loop(-11, 1.9), -20, True)
    for i in range(N):
        c = HARM[i // 4]; run = (c[2], up(c[1]), up(c[2]) if c[2][-1] == '3' else c[2], up(c[1]), c[2], 'G#4' if i % 2 else 'C#5')
        for k in range(6): T.put(stab(run[k], .13, 2300 + 30 * i, i * 6 + k), (i * 3 + k / 2) * b, -6 + (3 if k == 0 else 0))
    for rep in (0, 16):
        for n, at, d in THEME: T.put(music.brass((n[:-1] + str(int(n[-1]) - 1),), d * b * .9, at + rep, 1700), (rep * 3 + 3 + at) * b, -5)
    return finish(T.loop(-12, 1.8), -20, True)
def butler(stem):
    """The waltz with its collar buttoned: harpsichord, 168 to the minute, thirty-two bars."""
    b = 60 / 168; N = 32; T = Tape(N * 3 * b)
    if stem == 0:
        for i in range(N):
            c = HARM[i // 4]; T.put(bass(c[0], .34, i), i * 3 * b, -1)
            for k in (1, 2): [T.put(pluck(n, .3, i + k), (i * 3 + k) * b, -5) for n in c]
        for i in range(8): T.put(strings((HARM[i][0],), 12 * b - .2, 700, .5, .8, i), i * 12 * b, -8)
        return finish(T.loop(-11, 1.6), -18, True)
    if stem == 1:
        for rep in (0, 24, 48, 72):
            for n, at, d in THEME: T.put(pluck(n, .8, at), (rep + at) * b, 1); T.put(pluck(up(n), .6, at + 3), (rep + at) * b + .01, -5); [T.put(pluck(up(n, 0), .3, at + 9 + q), (rep + at + 1 + q) * b, -7) for q in range(max(0, int(d) - 1))]
        return finish(T.loop(-11, 1.6), -20, True)
    if stem == 2:
        for i in range(N):
            T.put(drum(1.3, i, .6), i * 3 * b, -2); T.put(snare(i, .5), (i * 3 + 1) * b, -8); T.put(snare(i + 40, .5), (i * 3 + 2) * b, -8)
            if i % 4 == 3: [T.put(drum(.75, i + k, .8), (i * 3 + 1.5 + k / 2) * b, -6 + k) for k in range(3)]
            if i % 8 == 0: T.put(toll(146.8, 3.5, i), i * 3 * b, -8)
        return finish(T.loop(-11, 1.7), -19, True)
    for i in range(N):
        for k in range(6): T.put(stab((HARM[i // 4][2], up(HARM[i // 4][1]), 'C#5')[k % 3], .1, 2700, i * 6 + k), (i * 3 + k / 2) * b, -8 + (3 if k == 0 else 0))
    for rep in (0, 48): [T.put(music.brass((up(n, -1),), d * b, at, 2000), (rep + at) * b, -4) for n, at, d in THEME]
    return finish(T.loop(-12, 1.7), -20, True)
def gardener(stem):
    """Slow and heavy, 72 to the minute, twelve bars, A flat against A: wood, wet strings, something dragged on the third beat."""
    b = 60 / 72; bar = 4 * b; N = 12; T = Tape(N * bar); lo = ('A2', 'A2', 'Bb2', 'A2', 'F2', 'E2')
    if stem == 0:
        for i in range(6): T.put(strings((lo[i], up(lo[i])), 2 * bar - .3, 620, .9, 1.4, i), i * 2 * bar, -4); f = hz(up(lo[i], 2)); n = n_(bar * 1.6); T.put(pan(lp(saw(f * 2 ** (np.interp(np.arange(n) / n, [0, .5, 1], [0, 1.0, -.6]) / 12), n), 1700) * np.sin(np.pi * np.arange(n) / n) ** 1.5 * .2, (-.5, .5)[i % 2]), i * 2 * bar + b, -6)
        return finish(T.loop(-7, 3.0), -19, True)
    if stem == 1:
        for i in range(N): T.put(drum(1.8, i, .5), i * bar, 0); T.put(drum(1.5, i + 20, .3), (i * 4 + 2.5) * b, -5); T.put(stereo(lp(stone(.9, i + 5), 2200)) * .35, (i * 4 + 2) * b, -6)
        return finish(T.loop(-10, 2.2), -19, True)
    if stem == 2:
        wood = lambda k: stereo(modes(np.array([1, 2.4, 3.9]) * (340 + 70 * (k % 4)), [.12, .07, .04], [1, .5, .3], .2, k) * .6)
        for i in range(N):
            for k, x in enumerate((.5, .75, 1.5, 1.75, 2, 3, 3.25, 3.5)): T.put(pan(wood(i + k), (-.6, .6)[k % 2]), (i * 4 + x) * b, -6 + (2 if x in (1.5, 3) else 0))
            for k in range(8): T.put(bass(lo[i // 2], .3, k), (i * 4 + k / 2) * b, -7 + (3 if k % 4 == 0 else 0))
        return finish(T.loop(-12, 1.6), -20, True)
    for i in range(N):
        T.put(horn(1.6, hz(lo[i // 2]), i), i * bar, -1); T.put(horn(.7, hz(lo[i // 2]) * 1.0595, i + 5), (i * 4 + 3) * b, -4)
        for k in range(16): T.put(stab(('A3', 'Bb3', 'A3', 'E4')[k % 4], .1, 1900, i * 16 + k), (i * 4 + k / 4) * b, -11 + (3 if k % 4 == 0 else 0))
    return finish(T.loop(-11, 2.0), -19, True)
def march_line(T, b, rep, put): [put(n, (rep + at * 4 / 3) * b, d * 4 / 3 * b) for n, at, d in THEME]
def general(stem):
    """A march of men who burned, 116 to the minute, sixteen bars. Stems follow his three parts: drums and fire, horns, strings, everything."""
    b = 60 / 116; N = 16; T = Tape(N * 4 * b)
    if stem == 0:
        for i in range(N):
            for x, g in ((0, 0), (1, -6), (2, -2), (3, -6)): T.put(drum(1.5, int(i * 4 + x), .5), (i * 4 + x) * b, g)
            hits = [(0, 0), (.75, -7), (1, -3), (1.75, -7), (2, -1), (2.5, -6), (2.75, -6), (3, -2)] + ([(3 + k / 8, -9 + k) for k in range(1, 8)] if i % 2 else [])
            for k, (x, g) in enumerate(hits): T.put(snare(i * 20 + k, .8), (i * 4 + x) * b, g - 5)
        for i in range(8): T.put(strings((HARM[i][0], HARM[i][1]), 8 * b - .2, 700, .3, .8, i), i * 8 * b, -6)
        return finish(T.loop(-10, 2.0), -18, True)
    if stem == 1:
        for rep in (0, 32): march_line(T, b, rep, lambda n, at, d: (T.put(music.brass((up(n, -1), up(n, -2)), d * .92, int(at * 7), 1700), at, 0)))
        return finish(T.loop(-9, 2.6), -18.5, True)
    if stem == 2:
        for i in range(N):
            c = HARM[i // 2]
            for k in range(8): T.put(bass(c[0], .24, k), (i * 4 + k / 2) * b, -3 + (3 if k % 4 == 0 else 0)); T.put(stab((c[2], up(c[1]))[k % 2], .12, 2200, i * 8 + k), (i * 4 + k / 2) * b, -6)
        return finish(T.loop(-12, 1.6), -20, True)
    for i in range(N):
        for k in range(16): T.put(stab(('D5', 'C#5', 'D5', 'F5', 'E5', 'D5', 'C#5', 'Bb4')[k % 8], .08, 3000, i * 16 + k), (i * 4 + k / 4) * b, -10 + (3 if k % 4 == 0 else 0))
        if i % 4 == 0: T.put(toll(73.4, 4.5, i), i * 4 * b, -5); T.put(feedback.braam(73.4, 3.4, i, 1500), i * 4 * b, -5)
    return finish(T.loop(-11, 2.0), -19, True)
def finale(stem):
    """The lawn in 1814 before he comes, and between his fights: bells that warn a town, 96 to the minute, sixteen bars."""
    b = 60 / 96; N = 16; L = N * 4 * b; T = Tape(L)
    if stem == 0:
        for i in range(8): T.put(strings((HARM[i][0], HARM[i][1], HARM[i][2]), 8 * b - .3, 1200, 1.6, 1.8, i), i * 8 * b, -4)
        T.x[:T.n] += alarm_bells(L, 61, -20)[:T.n]; return finish(T.loop(-6, 3.4), -20, True)
    if stem == 1:
        for i in range(N):
            for k in range(8): T.put(bass(HARM[i // 2][0], .3, k), (i * 4 + k / 2) * b, -4 + (3 if k % 4 == 0 else 0))
            for x, g in ((0, 0), (.75, -5), (2, -3)): T.put(drum(1.4, int(i * 4 + x), .4), (i * 4 + x) * b, g - 3)
        return finish(T.loop(-12, 1.9), -20, True)
    if stem == 2:
        for rep in (0, 32): march_line(T, b, rep, lambda n, at, d: (T.put(strings((n, up(n, -1)), d, 2800, .15, .5, int(at * 5), 0, 5), at, 0)))
        return finish(T.loop(-8, 2.8), -20, True)
    for i in range(N):
        for k in range(16): T.put(stab((up(HARM[i // 2][1]), HARM[i // 2][2])[k % 2], .1, 2300, i * 16 + k), (i * 4 + k / 4) * b, -9 + (3 if k % 4 == 0 else 0))
        for x in (0, 1.5, 2, 3.5): T.put(drum(1.0, int(i * 9 + x * 2), .8), (i * 4 + x) * b, -4)
    return finish(T.loop(-12, 1.8), -20, True)
def morning(i):
    """Snow, sun, and the tune at last in major and at last to its end."""
    b = 60 / 76; T = Tape(44); M = [('A4', 0, 3), ('D5', 3, 2), ('C#5', 5, 1), ('F#5', 6, 2), ('E5', 8, 1), ('D5', 9, 3), ('B4', 12, 2), ('A4', 14, 1), ('G4', 15, 2), ('B4', 17, 1), ('A4', 18, 5), ('A4', 23, 1), ('D5', 24, 2), ('E5', 26, 1), ('F#5', 27, 2), ('A5', 29, 1), ('G5', 30, 2), ('E5', 32, 1), ('D5', 33, 5)]
    C = [('D3', 'A3', 'F#4'), ('D3', 'A3', 'F#4'), ('A2', 'E3', 'C#4'), ('B2', 'F#3', 'D4'), ('G2', 'D3', 'B3'), ('E3', 'B3', 'G3'), ('A2', 'E3', 'C#4'), ('A2', 'E3', 'G3'), ('D3', 'A3', 'F#4'), ('B2', 'F#3', 'D4'), ('G2', 'D3', 'B3'), ('D3', 'A3', 'F#4'), ('D3', 'A3', 'F#4')]
    for n, at, d in M: T.put(key(n, 4.5, .8, at), (at + 3) * b, -4); T.put(strings((n,), d * b, 2400, .5, 1.2, at, 0, 4), (at + 3) * b, -13 + (4 if at >= 23 else 0))
    for k, c in enumerate(C):
        T.put(strings(c, 3 * b - .1, 1300, .9, 1.6, k), (k * 3 + 3) * b, -9)
        for j, n in enumerate(c): T.put(key(n, 3.5, .5, k * 3 + j), (k * 3 + 3 + j) * b, -10)
    for at, f in ((33 + 3, 293.7), (36 + 3, 440)): T.put(toll(f / 2, 5, at), at * b, -15)
    return finish(T.once(-6, 3.4, 5.0), -15.5)

def build(out):
    J = [(f'amb/wh_{c}/01.ogg', globals()['b_' + c], (0,)) for c in ('snow', 'west_on', 'bunker', 'bunker_on', 'tunnel', '1814', '1814_in', 'morning')]
    for z in ('state', 'snow', 'west', 'east', 'bunker', 'tunnel', 'upstairs'):
        for w, n, e in ((('near', 8, 'wav'),) if z != 'state' else ()) + (('far', 6, 'ogg'),): J += [(f'amb/wh_{z}_{w}/{i + 1:02d}.{e}', globals()[f'{z}_{w}'], (i,)) for i in range(n)]
    J += [(f'amb/wh_1814_near/{i + 1:02d}.wav', fire_near, (i,)) for i in range(6)] + [(f'amb/wh_1814_far/{i + 1:02d}.ogg', fire_far, (i,)) for i in range(6)] + [(f'amb/wh_{c}/{i + 1:02d}.ogg', f, (i,)) for c, f in (('musicbox', musicbox),) for i in range(3)]
    for c, f, n in (('house', house, 5), ('butler', butler, 4), ('gardener', gardener, 4), ('general', general, 4), ('finale', finale, 4)): J += [(f'music/wh_{c}/{i + 1:02d}.ogg', f, (i,)) for i in range(n)]
    return J + [('music/wh_morning/01.ogg', morning, (0,))]
