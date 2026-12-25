"""The White House three weeks after the end: the ruin, scares, the four events, the second Forge step, the dog, the music boxes, the painted eyes (wh/..., quest/..., amb/wh_...). Names and lengths: Core/WhCues.cs.
Scares are made about 8 dB softer than a warning: they may frighten, never cover what kills."""
from dsp import *
from foley import series
from world import pick, stack, dust, chips, tick, whoosh, thump, metalring
from undead import creak, clunk, arcs, vocal
from ambience import SEC, field, wind, bed, distant, event, slow, real_drip, placed, high_wind, moan
from whitehouse import R, hit, room, done, hard, small, tt, curve, crackle, fire_bed, crystal, bell, loop_of, level_loop, blades, ignite, heavy
from whplaces import near, THEME, HARM, up, CREAKS, comb, snare
import feedback, music
from music import Tape, finish, strings, drum, bass, hz, toll

# ---- things that stand there -----------------------------------------------------------------------------
def pane_wind(i):
    """Wind over the edge of a broken pane: it leans on one note, slips off it and comes back."""
    def make(d): g = np.clip(.45 + .55 * slow(n_(d), .5, rng(3)), .06, 1.4); f = 620 * 2 ** (.35 * g + .04 * slow(n_(d), 3, rng(4))); z = noise(d, 5); return stack((sweep_filter(z, f, 14) * g ** 1.6 * 6, 0), (sweep_filter(z, f * 1.52, 18) * g ** 2 * 4, -7), (bp(z, 180, 900) * g, 0), (bp(noise(d, 6), 1500, 6000) * g ** 2, -12))
    return level_loop(loop_of(8.0, make, 1.5), -20)
def curtain(i):
    def make(d): x = R('407193', 1, d, 120); g = np.clip(.5 + .6 * slow(n_(d), .8, rng(12)), .1, 1.5); f = bp(noise(d, 11), 160, 1700) * np.clip(slow(n_(d), 6, rng(13)), 0, 2) ** 1.5 * g; return stack((f * 2, 0), (x * g if x is not None else None, -2))[:n_(d)]
    return level_loop(loop_of(6.0, make, 1.0), -21)
def drip_(i): L = 7.0; ev = [(real_drip(k, st), g, at, 0) for k, (st, g, at) in enumerate(((-2, 0, .4), (1, -5, 2.1), (-4, -1, 3.3), (2, -7, 4.0), (-1, -2, 5.7)))]; return level_loop(mono(placed(ev, L, ir(1.4, 1.8, 7, 4800, 1200, .015), -7)), -22)
def barrel_fire(i):
    """Fire in a drum: the steel booms under it and ticks as it warps."""
    def make(d): x = fire_bed(d, 31, 70, 4200, 11); x = peak(peak(x, 145, 8, 4), 310, 5, 5); T = [(metalring(700 + 130 * k, k, .25), -20 - k % 3 * 2, .4 + k * d / 7.5) for k in range(6)]; return stack((x, 0), (crackle(d, 33, 20, 900), -4), (R('483308', 11, d, 90), -8), *T)[:n_(d)]
    return level_loop(loop_of(6.0, make), -18)
def sparks(i):
    d = .9; r = rng(i + 5); g = np.zeros(n_(d))
    for a in r.uniform(0, .6, 3): g[n_(a):n_(a + r.uniform(.04, .16))] = 1
    return done(room(stack((arcs(d, i + 50, 90) * lp(g, 200), 0), (R(('449719', '393822')[i % 2], 1 + i, .7, 300), -6), (chips(.8, i, 12, 3000, 9000), -16, .1)), .8, -15), -19, .25, .1)
def plaster_fall(i): return hard(room(stack((creak(i + 70, .3), -12), (chips(.6, i, 14, 1200, 4800), -10), (hit(series('Sheyvan', 'Gravel Stone'), i + 1, 1.2, 140), -3, .35), (hit(series('Sheyvan', 'Stone Impact'), i + 3, .9, 100, -2), 0, .5), (thump(190, 80, .3, .03), -3, .5), (dust(1.2, i, 300, 3800), -9, .52)), 1.3, -13), -15, .5, 7)
COUGHS, CATCH = (0, .40, .75), 1.07   # seconds after the first cough, as in ZmGenerator
def engine_start(i):
    """The starter drags the big diesel round, three times it coughs, then it catches, races and settles towards the note of the bunker's bed with power (amb/wh_bunker_on)."""
    d = CATCH + .25; t = tt(d); load = np.interp(t, [0, .10, .30, .40, .50, .68, .75, .86, CATCH, d], [.6, .45, 1, .5, 1.05, 1.2, .6, 1.3, 1.5, 0]); f = 96 * (.55 + .45 * load); w = 2 * np.pi * np.cumsum(f) / SR; whine = bp(sat(sum(np.sin(w * k) / k for k in (1, 2, 3, 5, 7, 11, 16)), 2.2), 160, 3400) * np.interp(t, [0, .03, CATCH, d], [0, 1, 1, 0])
    def cough(k): y = R('169940', 5.2 + k * .9, .34, 45, -7 + k); return stack((y * decay(len(y), .30, .006), 2), (thump(118 - 6 * k, 48, .28, .05), -2), (clunk(k, .8), -10))
    return done(small(sat(room(stack((whine, -19), *[(cough(k), -3 + 1.5 * k, a) for k, a in enumerate(COUGHS)], (thump(104, 42, .7, .07), 4, CATCH), (clunk(1, .7), -5, CATCH), (R('169940', 2.75, 7.0, 45, 0, None, .12, 2.6), 1, CATCH - .05)), .9, -17), 1.4)), -14, 2.4, .5)
def house_siren(i): return distant(R('239498', 3.35, 11.5, 120, 0, None, .3, 4.5), i, 2100, 3.0, -3, -17)   # one turn of a hand-cranked siren on the roof, heard through the house
def lamp_swing(i):
    L = 3.4; T = [(creak(80, .55), 0, .1), (creak(81, .5), -4, 1.8), (metalring(1900, 2, .15), -14, .62), (metalring(1700, 3, .15), -16, 2.25), (hit('320478', 1, .6, 300), -9, .15)]; return level_loop(wrap(mono(room(stack(*T, (noise(L) * 0, 0)), 1.3, -10)), n_(L)), -22)

# ---- scares ------------------------------------------------------------------------------------------------
SOFT = -19.5
def scare_shadow(i): y = strings(('D3', 'Eb3', 'A3'), 1.3, 900, .5, 1.1, i + 4, 13, 4); return to_loud(fade(reverb(mix((y, 0), (stereo(whoosh(i, 160, 700, 1.4, 1.3, .5)), -6)), ir(1.6, 2, 5, 2600, 700, .03), -9), .02, .6), SOFT, .4, -3)
def scare_hands(i): r = rng(i + 3); T = [(hit(('464126', '498508')[k % 2], k + i, .4, 250, -1), -2 - k % 3 * 2, k * .27 + r.uniform(0, .08)) for k in range(6)]; return done(room(stack(*T, (hit(['584941'], i, .3, 100, -4), -5, .1), (creak(i + 90, .7), -9, .5)), .7, -16), SOFT, .3, .1)
def scare_door(i): return distant(stack((creak(i + 60, 1.3), -7), (hit(['518649', '455830'], i, 1.0, 60, -4), 0, 1.35), (thump(140, 62, .5, .05), 0, 1.36), (clunk(2, 1.1), -10, 1.42)), i + 2, 1500, 3.4, 1, SOFT)
def scare_knock(i): k = hit(['584941', '361116'], i, .25, 90, -5); T = [(stack((k, 0), (thump(150, 80, .16, .02), 0)), g, a) for a, g in ((0, 0), (.42, -1), ((.84, 1.15)[i % 2], 1))]; return done(lp(mono(room(stack(*T), .9, -10)), 1500), SOFT, .4, .1)
def scare_breath(i):
    """Somebody stands behind the wall paper: in, out, and in again, held."""
    T = [(R(('426229', '204963')[i % 2], .2, 2.0, 160, -3), -4)]; at = 0
    for k, (d, a, b) in enumerate(((1.3, 700, 1500), (1.7, 1300, 480), (1.0, 700, 1700))): u = np.linspace(0, 1, n_(d)); T.append((sweep_filter(noise(d, i * 5 + k), a * (b / a) ** u, 3) * np.sin(np.pi * u ** (.8, .6, .9)[k]) * 3, -k % 2 * 2, at)); at += d + .12
    return done(lp(mono(room(stack(*T), .5, -15)), 3000), SOFT, .3, .4, .05)
def scare_scratch(i): d = 1.9; r = rng(i + 12); g = np.clip(slow(n_(d), 1.7, r) + .3, 0, 1.4) * np.clip(1 + .8 * slow(n_(d), 40, r), 0, 2); return done(lp(mono(room(stack((sweep_filter(noise(d, i), 1500 + 700 * np.clip(slow(n_(d), 1.5, r), -1, 1), 4) * g * 3, 0), (hit(['109969', '464126', '498508'], i, 1.6, 200, -2), -2)), .6, -14)), 3600), SOFT, .4, .1, .02)
def scare_run(i): s = lambda k: stack((thump(125, 66, .13, .018), 0), (hit('397333', k, .2, 90, -4), -6)); r = rng(i); T = [(s(k), -2 - abs(k - 4) * 1.4, k * .235 + r.uniform(0, .02)) for k in range(9)]; return done(lp(mono(room(stack(*T, (creak(i + 77, .4), -14, 1.2)), 1.0, -9)), 900), SOFT, .4, .1)
def scare_fall(i): return distant([lambda: stack((crystal(1.2, 5, 60), -4, .02), (hit(series('MysteryPancake', 'Glass'), 3, .9, 200), 0)), lambda: stack((hit(series('Sheyvan', 'Wood Impact Multiple'), 5, 1.2, 70, -4), 0), (thump(130, 60, .3, .03), 0)), lambda: stack(*[(metalring(620, k, .5), -3 * k, .16 * k) for k in range(6)])][i % 3](), i + 3, 2200, 1.4, -4, SOFT)
def dread(i):
    """The air goes out of the room, and something large is on its way: a falling note, one heart, one thin string."""
    d = 4.0; u = np.linspace(0, 1, n_(d)); y = stack((sine(150 * 2 ** (-1.0 * u)) * np.sin(np.pi * u ** .5) ** 1.2, 0), (sweep_filter(noise(d, 3), 1400 * 2 ** (-2.4 * u), 2) * (1 - u) ** 1.5 * 2, -3), *[(stack((thump(150, 74, .15, .02, .14), 0), (thump(140, 70, .15, .02, .14), -4, .24)), -2, a) for a in (1.7, 2.75)]); s = strings(('A5', 'Bb5'), 2.2, 3400, 1.6, .5, 6, 15, 3); return to_loud(fade(mix((reverb(y, ir(2, 2.4, 4, 1800, 600, .03), -9)[:n_(d)], 0), (s[:n_(2.6)], -13, 1.4)), .05, .3), -17, .4, -2)

# ---- the four events ------------------------------------------------------------------------------------------
def blackout(i):
    """The mains run down, tube by tube; one relay drops; nothing."""
    d = 2.2; t = tt(d); f = 120 * np.clip(1 - (t / d) ** 1.4, .05, 1); hum_ = sum(np.sin(2 * np.pi * np.cumsum(f * k) / SR) * g for k, g in ((1, 1), (2, .8), (3, .5), (5, .3), (8, .15))) * curve(d, (0, .8), (1.7, .6), (d, 0)); T = [(stack((clunk(k, 1.5), -4), (tick(2300, .02, k), -6)), -4 - k, .1 + k * .31) for k in range(5)]
    return hard(room(stack((sat(hum_, 1.6), -4), *T, (arcs(.5, 7, 60), -12, .2), (clunk(0, .6), 1, 2.35), (sat(thump(110, 40, .8, .06), 2), 0, 2.35)), 3.2, -8, 9, 3200, 700, .04), -13, 1.4, 7, .4)
def blackout_loop(i): return level_loop(loop_of(10.0, lambda d: stack((bp(pink(d, 3, False, 1.6), 55, 240) * np.clip(1 + .5 * slow(n_(d), .4, rng(2)), .3, 2), 0), (sine(np.full(n_(d), 73.4)) * np.clip(.5 + .5 * slow(n_(d), .3, rng(4)), 0, 1.3), -8), (bp(noise(d, 5), 500, 1800) * np.clip(slow(n_(d), .5, rng(6)), 0, 1.6) ** 2, -10)), 2.0), -25)
POUND = ('587300', '528735', '362633')
def pounding(sec, seed, per, lo=70):
    r = rng(seed); T = np.zeros((n_(sec) + n_(2), 2))
    for k in range(int(sec * per)): x = stack((hit(POUND[k % 3], int(r.integers(9)), .4, lo, r.uniform(-4, 1)), 0), (thump(170, 75, .16, .02), -3), (hit(series('Sheyvan', 'Wood Impact Multiple'), int(r.integers(9)), .3, 120), -9)); a = n_(r.uniform(0, sec)); x = pan(x, r.uniform(-1, 1)) * db(r.uniform(-9, 0)); T[a:a + len(x)] += x
    return T
def crowd(kinds, at, step, seed, g=-6, dull=2600): return [(pan(lp(v, dull), p), g, at + step * k) for k, (v, p) in enumerate((vocal(kind, k + seed), p) for k, (kind, p) in enumerate(zip(kinds, (-1, .8, -.5, 1, -.8, .3, .6, -.2, 0)))) if v is not None]
def siege(i):
    y = mix((pounding(2.6, 5, 9), 0), *crowd(('chase',) * 4, .5, .3, 3, -5, 4000), (stereo(hit(series('Sheyvan', 'Wood Break'), 4, 1.0, 80, -3)), -1, 2.3), (stereo(sat(thump(120, 45, .8, .05), 2)), 0, 2.3)); return fade(dense(reverb(y, ir(1.4, 1.8, 6, 4200, 900, .02), -12), -11.5, .4, -1, 8), .001, 1.0)
def siege_loop(i): x = mono(wrap(reverb(pounding(8.0, 9, 5.5), ir(1.2, 1.6, 6, 2600, 700, .02), -8), n_(8.0))); return level_loop(lp(np.tile(x, 2), 2600)[len(x):], -21)
def storm(d, seed): g = np.clip(.65 + .4 * slow(n_(d), .35, rng(seed)), .25, 1.5); return stack((sweep_filter(pink(d, seed, False, .8), 420 * 2 ** (1.7 * g), .9) * g * 2, 0), (sweep_filter(noise(d, seed + 1), 760 * 2 ** (.7 * g), 16) * g ** 2 * 5, -5), (sweep_filter(noise(d, seed + 2), 1210 * 2 ** (.6 * g), 20) * g ** 3 * 4, -10), (bp(noise(d, seed + 3), 4000, 11000) * g ** 2, -11), (R('438862', 5, d, 90), -4))[:n_(d)]
def whiteout(i): d = 5.0; y = storm(d, 41) * curve(d, (0, .05), (.5, .5), (.62, 1), (3, 1), (d, .55)); return hard(room(stack((creak(5, .5), -8), (R('613879', 0, 1.6, 150), 0, .55), (R('487137', .2, 2.0, 150), -4, .6), (crystal(1.8, 6, 50), -8, .6), (y, 0), (hit('518649', 0, .8, 60, -4), -3, 1.7)), 1.3, -15), -12, 1.0, 7, .4)
def whiteout_loop(i): return level_loop(loop_of(14.0, lambda d: storm(d, 61), 2.5), -19)
def dinner_bell(i):
    """A hand bell from the dining room, three strokes. Then, from everywhere, the answer."""
    b = stack((bell(1046.5, 1.6, 1.7, 3, (1, 2.03, 2.9, 4.2, 5.6), (1, .6, .5, .35, .2)), 0), (tick(2900, .02, 5), -6)); y = mix((reverb(stack(*[(b, 0, k * .62) for k in range(3)]), ir(2.2, 2.8, 4, 5500, 1300, .03), -7), 0), *crowd(('chase', 'attack') * 4 + ('chase',), 2.1, .16, 2), (stereo(sat(thump(105, 42, 1.0, .08), 2)), -3, 2.1)); return fade(dense(y, -12, .4, -1, 7), .0005, 1.0)
def dinner_loop(i): L = 6.0; b = lp(bell(1046.5, 1.6, 1.5, 3, (1, 2.03, 2.9), (1, .5, .3)), 2200); T = [(b, -6, .2), (b, -9, 3.2)] + [(stack((thump(120, 58, .2, .03), 0), (thump(200, 100, .1, .012), -8)), -1 - 4 * (k % 2), k * .5) for k in range(12)]; return level_loop(wrap(mono(room(stack(*T), 2.0, -7)), n_(L)), -21)
def event_over(i): d = 3.6; u = np.linspace(0, 1, n_(d)); w = sweep_filter(noise(d, 8), 1500 * 2 ** (-2.4 * u), 1.6) * (1 - u) ** 1.4 * 2.5; return to_loud(fade(mix((reverb(w, ir(2, 2.4, 3, 2600, 700, .03), -9), -2), (strings(('D3', 'A3', 'E4'), 2.2, 1300, .9, 1.6, 4), -4, .4), (toll(146.8, 4, 6), -12, .9)), .03, 1.2), -17, .4, -3)
def wave(i): d = 2.5; u = np.linspace(0, 1, n_(d)); return to_loud(fade(reverb(stack((sum(music.saw(np.full(n_(d), f), n_(d)) for f in (73.4, 74.1, 110.2)) * .3 * u ** 1.8 * (u < .93), 0), (sweep_filter(noise(d, 4), 200 * 2 ** (2.6 * u), 1.5) * u ** 1.6 * 2.4, 0), (sum(np.sin(2 * np.pi * np.cumsum(f * 2 ** (.6 * u)) / SR) * g for f, g in ((588, .5), (880, .4), (1310, .3), (1760, .2))) * (.25 + .75 * u) * (1 + .5 * np.sin(2 * np.pi * 5 * u * d)), 3), (sat(thump(130, 50, .5, .05), 2), 0, d * .93)), ir(1.6, 2, 6, 2400, 600, .02), -10), .02, .9), -13, .4, -1.5)

# ---- a boss is on his way: far off, but nothing else sounds like it ---------------------------------------------
def far_off(x, i, cutoff, target=-17): return distant(x, i, cutoff, 3.6, 0, target)
def butler_near(i): b = bell(988, 1.8, 1.9, 2); return far_off(stack((b, 0), (b, 0, .55), (b, 0, 1.1), *[(heavy(k, 110), 0, 2.1 + k * .62) for k in range(3)], (metalring(1300, 3, .6), -8, 2.12)), 3, 3000)
def gardener_near(i): s = stack((blades(.28, 3, False), -3), (metalring(1500, 2, .4), 0, .28), (clunk(1, 1.5), 0, .28)); return far_off(stack((s, 0), (s, 0, .75), (s, 0, 1.5), (bp(noise(1.6, 5), 160, 1400) * np.sin(np.linspace(0, np.pi, n_(1.6))) * 2, 0, 2.1), (creak(33, 1.2), -4, 2.3)), 4, 3000)
def general_near(i): return far_off(stack(*[(mono(snare(k)), -14 + 14 * k / 40, k * .075) for k in range(40)], (mono(drum(1.6, 1, .5)), 2, 3.05), (fire_bed(3.2, 6, 120, 3000) * np.linspace(0, 1, n_(3.2)) ** 1.5, -4), (ignite(1, 1.8), -2, 3.05)), 5, 2600)
def boss_nears(i):
    """Seven seconds before he steps out: a servants' bell rings by itself inside the wall, the glass of the chandelier begins to chatter, and then somebody large holds his breath."""
    b = stack((bell(1568, .8, .8, 4, (1, 2.4, 3.9), (1, .5, .3)), 0), (tick(3300, .015, 2), -8)); T = [(b, -1 - k * .35 - 3 * (k % 2), .1 + k * .125) for k in range(15)]; c = crystal(3.2, 14, 46)[::-1] * curve(3.2, (0, .2), (2.8, 1), (3.2, .9)); u = np.linspace(0, 1, n_(1.5)); a = sweep_filter(noise(1.5, 9), 420 * 2 ** (1.5 * u), 3) * u ** .7 * 3
    return hard(room(stack(*T, (c, 1, 1.6), (R('345745', 0, 3.0, 400), -5, 1.8), (bp(pink(4.2, 7), 45, 160) * curve(4.2, (0, 0), (3.6, 1), (4.2, 0)) * 3, -13, .8), (a, -1, 4.45)), 1.4, -13), -10.5, .12, 9, .1)
def butler_drinks(i): return done(room(stack((metalring(2900, 1, .35), -3), (bell(1975, .8, 1.0, 3, (1, 2.7), (1, .3)), -9), (R('87565', 1.7, .4, 90, -3), 0, .3), (R('87565', 4.7, .4, 90, -4), -1, .58), (whoosh(3, 260, 1300, .5), -6, .7), (feedback.bar(392, .8, .6, 2, .3), -9, .8)), .9, -15), -14, .2)
def gardener_hedge(i): d = 1.2; return hard(room(stack((bp(noise(d, 6), 130, 1600) * curve(d, (0, 0), (.2, 1), (1.0, .9), (d, 0)) * (1 + .7 * np.clip(slow(n_(d), 26, rng(8)), -1, 2)) * 2, 0), *[(hit(series('Sheyvan', 'Wood Break'), k * 2 + 1, .5, 110, -5), -2 - k % 3 * 2, .05 + k * .13) for k in range(8)], (creak(15, 1.1), -4, .1), (thump(150, 62, .4, .04), 0, 1.05)), .9, -17), -11.5, .3, 8, .4)

# ---- the Forge, second step ----------------------------------------------------------------------------------------
def forge_again(i):
    import undead; y = undead.forge(0); return fade(dense(stack((mono(y), 0), (sum(np.sin(2 * np.pi * np.cumsum(f * (1 + .5 * np.linspace(0, 1, n_(4.2)))) / SR) * g for f, g in ((330, .4), (495, .3), (742, .2))) * curve(4.2, (0, 0), (2.4, .8), (3.0, 1), (3.1, 0), (4.2, 0)), -6), (sat(thump(130, 40, .9, .06), 2.3), 1, 2.5), (arcs(1.0, 12, 70) * decay(n_(1.0), .8), -7, 2.52), (bell(293.7, 2.0, 2.4, 4), -5, 2.5)), -11.5, .4, -1, 9), .01, .9)
def forge_draw(i): N = ('D5', 'F5', 'A5', 'C6'); T = [(feedback.bar(hz(N[k % 4]), .3, .18, k, .7), -6, .02 + 1.45 * (k / 13) ** 1.5) for k in range(13)]; return done(room(stack(*T, (feedback.bar(hz('D5'), 1.5, 1.2, 3, .8), 0, 1.62), (feedback.bar(hz('A5'), 1.5, 1.2, 4, .7), -3, 1.64), (thump(190, 80, .3, .03), 0, 1.62)), 1.4, -13), -15, .5)
def shot_fire(i): d = .6; return done(stack((bp(pink(d, i, False, .8), 130, 4200) * curve(d, (0, 0), (.03, 1), (.25, .6), (d, 0)) * 2, 0), (thump(210, 90, .15, .02), -3), (crackle(d, i + 4, 40, 1400), -6)), -16, .2, .1)
def shot_lightning(i): d = .5; return done(stack((arcs(d, i + 70, 110) * decay(n_(d), .4), 0), (R(('375164', '375168')[i % 2], 0, .45, 250), -5), (hp(noise(.02, i), 2000) * decay(n_(.02), .008) * 3, 0)), -16, .12, .1)
def shot_frost(i): d = .7; return done(stack((hit(('177216', '262634', '168712')[i % 3], i, .5, 500, 3), 0), (bp(noise(d, i), 5000, 12000) * decay(n_(d), .5, .01), -8), (chips(.5, i + 3, 14, 4500, 10000), -5, .03), (feedback.bar(2637 * (1 + .06 * i), .5, .4, i, .4), -14)), -16.5, .2, .1)
def shot_burst(i): return hard(stack((sat(thump(260, 70, .28, .03), 2.4), 0), (hp(noise(.04, i), 900) * decay(n_(.04), .015) * 3, -2), (dust(.4, i, 300, 4000), -6), (chips(.4, i, 9, 1500, 5000), -13, .04)), -13, .12, 9)
def frost_break(i): return done(room(stack((hit(('329744', '168712')[i % 2], i, .8, 300), 0), (hit(series('MysteryPancake', 'Glass'), i, .7, 500, 4), -4, .01), (chips(1.0, i + 8, 34, 3500, 10000), -5, .03), (thump(230, 100, .12, .015), -4)), .9, -15), -14, .3, .1)

# ---- Good Boy ----------------------------------------------------------------------------------------------------------
def tag(i): return stack((metalring(3300 + 200 * i, i, .16), 0), (metalring(3900, i + 2, .14), -4, .05), (metalring(3500, i + 5, .12), -7, .11))
def collar(i): return done(stack((R('433993', 0, 1.0, 250), 0), (tag(0), -5, .05)), -19, .2)
def bowl_down(i): return done(room(stack((hit(['342111', '488609'], i, .9, 200), 0), (thump(260, 140, .06, .01), -5), (metalring(980, 3, .6), -9)), .6, -17), -18, .3)
BARK = ('495658', '490911', '533826')
def bark(i, k=0): return hit(BARK[i % 3], k + i // 3, .45, 160, -1)
def boy_bark(i): return done(room(stack((bark(i), 0), (bark(i, 1) if i % 2 else None, -1, .34)), .7, -18), -15, .1, .1)
def boy_come(i): return done(room(stack((bark(0), -2), (bark(1), 0, .4), (tag(1), -9, .6), (tag(3), -10, .85), (R('533825', 1, 1.6, 200), -8, .75)), 1.0, -15), -16, .4)
def boy_growl(i): return done(hit(['444789', '483190'], i, 1.4, 100, 1), -18, .3, .4, .05)
def boy_bite(i): return done(stack((bark(i), 0), (hit(series('Joao_Janz', 'Clothes'), i, .4, 200), -4, .1), (whoosh(i, 400, 1800, .2), -8)), -15, .1, .1)
def boy_dig(i): return done(stack((hit(['461563', '461525'], i, 1.9, 150), 0), *[(hit(series('FilmmakersManual', 'Dirt'), k, .2, 120, 2), -8, .1 + k * .19) for k in range(9)], (tag(2), -14, .6)), -18, .3, .4, .01)
def boy_whine(i): return done(hit(('118970', '155321', '505827')[i % 3], i, 1.3, 250), -18, .25, .4, .02)
def boy_sleep(i): d = 3.4; u = tt(d); b = bp(noise(d, 4), 200, 1100) * np.clip(np.sin(2 * np.pi * u / 1.7), 0, 1) ** 1.5; return done(stack((hit('118970', 0, 1.0, 250, -3), -9), (thump(140, 80, .2, .03), -4, .8), (tag(4), -16, .82), (b, -5, 1.0)), -21, .6, .4, .03)
def boy_pant(i):
    L = 3.0; t = np.arange(2 * n_(L)) / SR; p = 2 * np.pi * t * 10 / 3; z = np.tile(noise(L, 2), 2); y = bp(z, 900, 4200) * np.clip(np.sin(p), 0, 1) ** 1.3 + bp(z, 450, 1900) * np.clip(-np.sin(p), 0, 1) ** 1.6 * .8; return to_loud(y * (1 + .25 * np.sin(2 * np.pi * t / L)), -23, .4, -3)[n_(L):]

# ---- The Last Dance: the tune of the house on three boxes ------------------------------------------------------------------
BEAT = 60 / 104; LEN = 24 * 2 * BEAT
def run_down(x, at, over=1.6):
    """The spring gives out: pitch and speed sink to nothing from this second on."""
    n = len(x); t = np.arange(n) / SR; v = np.clip(1 - (t - at) / over, 0, 1) ** .8; v[t < at] = 1; p = np.cumsum(v); k = int(np.argmax(v <= 0)) if (v <= 0).any() else n; return fade(np.interp(p[:k], np.arange(n), x), 0, .1)
def box_voice(v, seed, detune, passes=2):
    """v 0: the tune, 1: the step under it, 2: the answer above. Twenty-four beats a time round."""
    T = np.zeros(n_(passes * 24 * BEAT + 3)); r = rng(seed)
    def put(n, at, g, o=0): x = speed(comb(up(n, o), int(at * 7) + seed), 2 ** (detune / 12)) * db(g); a = n_(at * BEAT + r.uniform(0, .012)); x = x[:len(T) - a]; T[a:a + len(x)] += x
    for p in range(passes):
        if v == 0:
            for n, at, d in THEME: put(n, p * 24 + at, 0); [put(n, p * 24 + at + k, -8) for k in range(1, int(min(d, 3)))]
        for bar in range(8):
            c = HARM[bar]
            if v == 1: put(c[0], p * 24 + bar * 3, 0); [put(n, p * 24 + bar * 3 + k, -5) for k in (1, 2) for n in c[1:]]
            if v == 2: [put((c[2], c[1], c[2], up(c[1]), c[2])[k], p * 24 + bar * 3 + .5 + k * .5, -3 - 3 * (k % 2), 1) for k in range(5)]
    return T
def box(v): return level_loop(mono(wrap(reverb(box_voice(v, (3, 11, 23)[v], (0, -.18, .14)[v]), ir(.5, .7, 8, 4500, 1300, .01), -14), n_(LEN))), -22)
def box_wind(i): return done(stack(*[(stack((tick(1700 + 120 * (k % 3), .02, k), 0), (metalring(2500, k % 4, .05), -10)), -2 - (k % 4) * 1.5, k * .062 + (.18 if k > 10 else 0)) for k in range(21)], (creak(4, .5), -17, .1)), -19, .08)
def waltz(i):
    """Three boxes, not quite together; from the second time on a ball room answers that has been empty for weeks; then the springs run down one after the other. The first phrase ends on beat 17, ten seconds in: the dance."""
    P = 4; L = P * 24 * BEAT; T = Tape(L + 4); b = BEAT
    for v, (det, p, late, g) in enumerate(((0, -.5, 0, 2), (-.18, .1, .035, -1), (.14, .6, .07, -2))): T.put(pan(run_down(box_voice(v, (3, 11, 23)[v], det, P), L - 5.5 + v * .9, 3.0), p), late, g)
    for bar in range(8, 8 * P - 2):
        c = HARM[bar % 8]; T.put(bass(c[0], .5, bar), bar * 3 * b, -12)
        for k in (1, 2): T.put(strings(c, .16, 1500, .02, .18, bar * 3 + k, 0, 3), (bar * 3 + k) * b, -13)
    for p in (1, 2, 3): [T.put(strings((up(n, -1), n) if p > 1 else (n,), d * b * .92, (1500, 2100, 2600)[p - 1], .12, .5, int(at) + p, 0, 4), (p * 24 + at) * b, -11 + p * 1.5) for n, at, d in THEME if p < 3 or at < 15]
    [T.put(drum(1.5, p, .2), 24 * b * p, -11) for p in (0, 1, 2)]; T.put(toll(146.8, 4, 1), 17.3 * b, -9); return finish(T.once(-7, 2.8, 3.0), -13)
def dance_end(i): return done(room(stack((run_down(box_voice(0, 3, 0, 1)[:n_(4.5)], .1, 1.5), 0), (clunk(1, 2.2), -7, 1.45), (metalring(1900, 3, .3), -13, 1.5)), 1.4, -12), -18, .5)

# ---- Eyes in the paintings -----------------------------------------------------------------------------------------------------
def eye_move(i): return done(stack((hit(('448641', '516643')[i % 2], i, .22, 500, 3), 0), (creak(i + 20, .1), -14)), -23, .05, .1)
def eye_burst(i): return done(room(stack((hit(('516643', '448641', '546089')[i % 3], i, .4, 200, -1), 0), (hit(series('MysteryPancake', 'Glass'), i, .35, 1500, 5), -9), (thump(280, 120, .07, .012), -3)), .6, -17), -14, .1, .1)
def painting_open(i): return done(room(stack((clunk(2, 2.0), -3), (creak(55, 1.4), -2, .15), (dust(.8, 5, 600, 4000), -15, .3), (thump(180, 95, .12, .02), -6, 1.6), (feedback.bar(587.3, 1.4, 1, 4, .4), -11, 1.6)), 1.1, -13), -17, .3)

# ---- the ruin as a place: beds and far things ----------------------------------------------------------------------------------
def b_state(i):
    """An empty shell: the wind goes in and out through rooms without panes, cloth moves, water finds its way."""
    ev = [(real_drip(k, (-3, 1, -5)[k % 3]), -16 - k % 4 * 2, 2 + k * 5.1, (-.7, .5, .8, -.2)[k % 4]) for k in range(9)] + [(hit(['407193'], k, 1.6, 150), -20, 6 + k * 13, (-.8, .7, 0)[k]) for k in range(3)]
    return bed(-27, high_wind(-3, 150, 700, 401), moan(-3, 402, (131, 175, 208, 311)), field('575286', -2, 70, 2600, 3), placed(ev, SEC, ir(2.2, 2.8, 403, 3800, 900, .02), -3))
def b_upstairs(i):
    r = rng(261); c = ['572645', '269722', '504082']; ev = [(hit(c, k, 1.1, 120, r.uniform(-3, 0)), r.uniform(-22, -16), 3 + k * 6.6 + r.uniform(-2, 2), r.uniform(-.9, .9)) for k in range(7)]; return bed(-25, wind(0, 130, 800, 1.7, 411, 1.0, .9), field('575243', -2, 80, 2200, 18), moan(-8, 412, (147, 220, 294)), placed(ev, SEC, ir(.8, 1.0, 6, 3200, 900, .01), -8) * db(-2))
def b_east(i): r = rng(231); ev = [(creak(k + 40, r.uniform(.5, 1.1)), r.uniform(-24, -18), 5 + k * 9.3 + r.uniform(-2, 2), r.uniform(-.8, .8)) for k in range(5)] + [(real_drip(k + 3, -2), -18, 3 + k * 7.7, .6) for k in range(6)]; return bed(-26, wind(0, 100, 620, 1.4, 421, 1.0, .6), field('113174', -3, 90, 1900, 11), placed(ev, SEC, ir(1.1, 1.4, 5, 3500, 900, .02), -6) * db(-3))
def b_west(i): return bed(-26.5, wind(0, 100, 600, 1.3, 431, .9, .5), field('362121', -4, 120, 1800, 6), high_wind(-8, 150, 600, 432))
def state_near(i): return near([lambda: chips(1.0, i + 3, 16, 900, 4200), lambda: hit(CREAKS, i, 1.2, 120), lambda: crystal(1.0, i + 3, 16) * .7, lambda: hit(['353125', '426816'], i, 1.0, 200, -1)][i % 4](), i, -23, 1.8, -7)
def city(i):
    """The city around the house is still dying: single shots and bursts that stop, a scream, something that falls, a car alarm nobody turns off, dogs."""
    r = rng(i + 500)
    if i < 3: return distant(hit(['541164', '431823', '384717'], i, 1.8, 70), i, 1800, 3.6, 0, -21)
    if i < 6: s = hit(['384715', '431823', '541164'], i, .5, 90, 1); n = (5, 9, 3)[i - 3]; return distant(stack(*[(s, -r.uniform(0, 3), k * .115 + (.5 if k > 5 else 0)) for k in range(n)]), i, 1700, 3.4, 0, -21)
    if i < 9: return distant(hit([('261419', '384213', '173945')[i - 6]], 0, 2.0, 250, -1), i, 1300, 3.8, 5, -23.5)
    if i < 11: return distant(hit(['156500', '523224'], i, 3.0, 50), i, 900, 3.4, 1, -20)
    if i == 11: a = np.sin(2 * np.pi * np.cumsum(np.where(tt(5.0) % .8 < .4, 780, 620)) / SR); return distant(lp(sat(a, 2), 2500) * curve(5, (0, 0), (.3, 1), (4.6, 1), (5, 0)), i, 1200, 3.2, 3, -25)
    return distant(event(['328729', '461558'], i, 2.5), i, 1500, 3.0, 2, -23)
def waltz_far(i):
    """The tune of the house on a gramophone two rooms away, once in a long while. It stops in the middle of a bar."""
    b = 60 / 96; stop = (11, 14.5, 20)[i]; T = np.zeros(n_(stop * b + 3))
    def put(x, at, g): a = n_(at * b); y = mono(x)[:len(T) - a] * db(g); T[a:a + len(y)] += y
    for n, at, d in THEME:
        if at < stop: put(strings((n,), d * b * .9, 2100, .06, .25, int(at), 0, 3), at, 0)
    for bar in range(int(stop) // 3 + 1):
        c = HARM[bar]; put(bass(c[0], .35, bar), bar * 3, -9); [put(strings(c, .15, 1600, .02, .15, bar + k, 0, 2), bar * 3 + k, -10) for k in (1, 2) if bar * 3 + k < stop]
    y = run_down(T, stop * b - .8, (1.8, .05, 2.4)[i]); w = np.arange(len(y)); y = np.interp(w + 30 * np.sin(2 * np.pi * .55 * w / SR), w, y); d = len(y) / SR; return distant(bp(y, 260, 3000) + pad(crackle(d, 5, 9, 1500), len(y)) * .06, i + 3, 1900, 2.8, 1, -20)

def build(out):
    J = []; g = globals(); W = lambda c, f, n=1, e='wav': J.extend((f'{c}/{i + 1:02d}.{e}', f, (i,)) for i in range(n))
    for c, n in dict(pane_wind=1, curtain=1, barrel_fire=1, sparks=4, plaster_fall=4, lamp_swing=1, engine_start=1, scare_hands=3, scare_door=3, scare_knock=3, scare_breath=3, scare_scratch=3, scare_run=2, scare_fall=3, blackout_loop=1, siege_loop=1, dinner_loop=1, wave=1, forge_again=1, forge_draw=1, shot_fire=4, shot_lightning=4, shot_frost=4, shot_burst=4, frost_break=3, boss_nears=1, butler_drinks=2, gardener_hedge=1).items(): W('wh/' + c, g[c], n)
    W('wh/drip', drip_)
    for c, n in dict(house_siren=1, scare_shadow=2, dread=1, blackout=1, siege=1, whiteout=1, whiteout_loop=1, dinner_bell=1, event_over=1, butler_near=1, gardener_near=1, general_near=1).items(): W('wh/' + c, g[c], n, 'ogg')
    for c, n in dict(collar=1, bowl_down=1, boy_come=1, boy_bark=5, boy_growl=2, boy_bite=3, boy_dig=2, boy_whine=3, boy_sleep=1, boy_pant=1, box_wind=1, dance_end=1, eye_move=4, eye_burst=4, painting_open=1).items(): W('quest/' + c, g[c], n)
    J += [(f'quest/box_{v + 1}/01.ogg', box, (v,)) for v in range(3)] + [('quest/waltz/01.ogg', waltz, (0,))]
    J += [(f'amb/wh_{c}/01.ogg', g['b_' + c], (0,)) for c in ('state', 'upstairs', 'east', 'west')] + [(f'amb/wh_state_near/{i + 1:02d}.wav', state_near, (i,)) for i in range(8)] + [(f'amb/wh_city/{i + 1:02d}.ogg', city, (i,)) for i in range(14)] + [(f'amb/wh_waltz/{i + 1:02d}.ogg', waltz_far, (i,)) for i in range(3)]
    return J
