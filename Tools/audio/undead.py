"""Zombies mode: voices of the dead, the Brute, hounds, boards, machines, power-ups, traps."""
from dsp import *
from foley import series, piece, clean, metal, USED
from world import pick, stack, dust, chips, tick, whoosh, thump, metalring
import feedback, music
LRF = lambda nums: [i for n in nums for i, m in USED.items() if m['author'] == 'LittleRobotSoundFactory' and m['title'] == f'Zombie {n:02d}' and have(i)]
ATTACK = (16, 17, 18, 19, 20, 26, 27, 28, 29, 30, 31, 37); CHASE = (36, 38, 39, 40, 41, 42, 43, 45, 46, 49, 52, 53, 22, 23, 25, 54, 55, 57, 58, 60); IDLE = (1, 2, 3, 6, 8, 9, 10, 11, 12, 13, 34, 50, 62, 63, 64, 65, 66, 68, 70, 71, 72, 76)
def body(x, st, seed, growl=-9, target=-14, dur=None, wetness=.0):
    """One throat: pitched, given a lower second voice and grit, trimmed of silence."""
    x = hp(x, 95, 3); m = follow(x, .003, .05); on = np.nonzero(m > m.max() * .035)[0]; x = x[max(0, on[0] - n_(.01)):on[-1] + n_(.05)]; x = x[:n_(dur)] if dur else x; x = norm(speed(x, 2 ** (st / 12)), 0)
    low = norm(speed(stretch(x, .75, .05, seed), .75), 0); low = lp(low, 1400)[:len(x)]; y = mix((x, 0), (low, growl)); y = comp(y, -20, 3, .004, .09, 4); y = sat(norm(y, 0), 1.7); y = peak(peak(y, 350, -2, 1), 2400, 2.5, 1); return fade(to_loud(y, target, .4, -1.5), .012, min(.14, len(y) / SR * .25))
def vocal(kind, i):
    r = rng(i * 11 + len(kind)); ids = dict(attack=LRF(ATTACK) + series('tonsil5', 'Growl'), chase=LRF(CHASE) + series('missozzy', '1[4-9]|2\\d'), idle=LRF(IDLE) + series('missozzy', '0\\d'), pain=series('tonsil5', 'Pain|Hit') + LRF((40, 23, 26, 21)), death=series('tonsil5', 'Death') + LRF((45, 12, 20, 36, 53)))[kind]
    if not ids: return None
    x = fs(ids[i % len(ids)]); k = i // len(ids); st = r.uniform(-1.5, 1) - 2.5 * k
    if kind == 'death':   # the voice runs down as the body does
        y = body(x, st - 1, i, -6, -14, 1.7); n = len(y); g = np.linspace(0, 1, n); idx = np.cumsum(1 - .38 * g ** 1.3); idx = idx[idx < n - 1]; y = np.interp(idx, np.arange(n), y); return fade(y, .005, .35)
    return body(x, st, i, dict(attack=-7, chase=-9, idle=-6, pain=-10)[kind], dict(attack=-12.5, chase=-14, idle=-17, pain=-14)[kind], dict(attack=1.2, chase=2.0, idle=3.4, pain=.8)[kind])
def brute(i):
    ids = ['483769', '483768', '464950', '464951', '464952', '487513', '492516', '492502', '449820'] + series('JarredGibb', 'Deep Zombie'); ids = [k for k in ids if have(k)]
    if len(ids) < 2: return None
    a = body(fs(ids[i % len(ids)]), -5, i, -4, -12, 2.4); b = body(fs(ids[(i + 3) % len(ids)]), -8, i + 9, -6, -12, 2.0); y = mix((a, 0), (b, -5, .05), (bp(noise(2.0, i), 70, 300) * decay(n_(2.0), 1.6, .15) * 2, -13)); return fade(dense(reverb(y, ir(.9, 1.2, i, 2500, 700, .02), -14), -9, .4, -1, 10), .01, .4)
def brute_step(i): r = rng(i); return fade(dense(stack((thump(130, 58, .3, .03, .24), 0), (thump(290, 110, .12, .015), -4), (dust(.35, i, 200, 1800), -9), (pick(series('Sheyvan', 'Rubble'), i, .5, -3), -13, .03), (metalring(r.uniform(420, 520), i, .2), -17, .02)), -12, .1, -1, 9), .0005, .12)
def hound(i):
    ids = [k for k in ('341090', '461549', '483190', '401820', '395921', '260777', '361429', '204773', '332176', '390853', '625501', '444789') if have(k)]
    if not ids: return None
    x = fs(ids[i % len(ids)]); ev = sorted(events(x, .18, 14), key=lambda e: -e[2])[:6]; ev = [e for e in ev if e[1] - e[0] > .15] or [(0, 1.2, 0)]; a, b, _ = ev[(i // len(ids)) % len(ev)]; y = body(cut(x, a, min(b - a + .05, 1.5)), -3.5, i, -5, -12.5); em = bp(noise(len(y) / SR + .01, i), 2500, 9000)[:len(y)] * follow(y, .01, .08); return norm(mix((y, 0), (em, -3)), -2)

# ---- barriers and doors --------------------------------------------------------------------------
WB = lambda: series('Sheyvan', 'Wood Break') + [k for k in ('443293', '400645', '438322', '89395') if have(k)]
def board_break(i): return fade(dense(stack((pick(WB(), i, .7, rng(i).uniform(-2, 1)), 0), (tick(1500, .02, i, .4), -5), (thump(260, 130, .08, .012), -4), (creak(i, .25), -11), (pick(series('Sheyvan', 'Wood Impact Multiple'), i, .8), -7, .16)), -13, .1, -1.5, 8), .0005, .15)
def creak(i, sec): t = np.linspace(0, 1, n_(sec)); r = rng(i + 80); f = r.uniform(24, 38) + r.uniform(20, 45) * t; ph = np.cumsum(f) / SR % 1; p = np.exp(-ph * 26) ; return bp(p + .15 * noise(sec, i), 450, 2600) * np.sin(np.pi * t) * 2.2
def board_fix(i):
    r = rng(i + 4); one = lambda k: mix((pick([q for q in ('496262', '204946', '347841', '119768', '461739', '490752') if have(q)], i + k, .2, r.uniform(-1, 1)), 0), (thump(330, 170, .06, .01), -4), (metalring(2300, k, .08), -13)); a = one(0)
    return to_loud(fade(stack((pick(series('Sheyvan', 'Wood Impact Multiple'), i, .3, 0), -8), (a, 0, .1), (one(1), -1, .1 + r.uniform(.16, .2))), .001, .06), -15, .1, -1.5)
def door(i):
    src = piece('410560', 0, 5) if have('410560') else None; g = pink(1.5, 2, False, 1.2); g = bp(g, 120, 1700) * np.interp(np.arange(len(g)) / SR, [0, .15, 1.2, 1.5], [0, 1, .8, 0]) * (1 + .5 * np.sin(2 * np.pi * 23 * np.arange(len(g)) / SR)); slam = stack((thump(170, 62, .45, .04), 0), (modes([210, 337, 512, 790, 1210], [.7, .5, .4, .3, .2], [1, .7, .5, .4, .2], .9, 3), -4), (dust(.5, 3, 200, 2500), -9))
    return fade(dense(reverb(stack((src, -4), (g, -5), (creak(2, 1.1), -9, .1), (slam, 0, 1.35)), ir(1.2, 1.6, 4, 3500, 900, .02), -13), -13, .4, -1, 8), .005, .6)
def debris(i): return fade(dense(reverb(stack(*[(pick(series('Sheyvan', 'Rubble|Wood Impact|Debris'), k * 3 + 1, 1.0, -2), -k * 1.2, k * .16) for k in range(6)], (thump(150, 60, .4, .04), -2), (dust(1.3, 2, 250, 3000), -8)), ir(1.0, 1.4, 6, 3000, 800, .02), -14), -13, .4, -1, 8), .002, .6)

# ---- machines ------------------------------------------------------------------------------------
def purchase(i): return to_loud(fade(feedback.room(stereo(mix((tick(1500, .03, 1), -2), (metalring(1250, 2, .2), -5, .03), (thump(210, 105, .09, .014), 0, .05), (feedback.bar(622.3, .5, .35, 3, .7), -5, .06), (feedback.bar(932.3, .5, .4, 4, .7), -6, .14))), -15, .4), .0005, .15), -15, .4, -2)
def clunk(k, s=1.0): return stack((thump(200 - 20 * k, 72, .3, .03), 0), (modes(np.array([310, 505, 830, 1270, 2210]) * s, [.4, .3, .2, .15, .1], [1, .8, .6, .4, .3], .5, k), -3), (tick(1900, .03, k), -4))
LEVER = .42   # as long as the lever takes in ZmPowerSwitch
def power_on(i):
    """The lever of the main breaker creaks round, its blades slam home, sparks, and the mains run up under it. The relays of the house answer one by one: zm/relay."""
    d = 3.4; n = n_(d); t = np.arange(n) / SR; f = 120 * (1 - np.exp(-t / .6)) + .01; hum = sum(np.sin(2 * np.pi * np.cumsum(f * k) / SR) * g for k, g in ((.5, .5), (1, 1), (1.5, .4), (2, .6), (3, .35), (4, .25))) * np.clip(t / .5, 0, 1) * np.interp(t, [0, 1.6, 3.4], [1, 1, 0])
    y = stack((creak(5, LEVER), -3), (creak(9, .2), -5, .2), (tick(1300, .02, 4), -9, .03), (clunk(0, 1), 0, LEVER), (thump(120, 44, .5, .05), -1, LEVER), (clunk(3, .8), -2, LEVER + .11), (sat(hum, 1.5), -14, LEVER), (arcs(.9, 3) * decay(n_(.9), .7), -9, LEVER)); return fade(dense(reverb(y, ir(2.4, 3.0, 7, 3500, 800, .05), -10), -11, .4, -1, 8), .001, 1.4)
def relay(i):
    """A relay somewhere in the house: the armature slams home, the contacts bounce once, the iron hums a moment under the load."""
    r = rng(i + 60); s = r.uniform(.88, 1.2); n = n_(.8); t = np.arange(n) / SR; load = sat(sum(np.sin(2 * np.pi * f * t) * g for f, g in ((120, 1), (240, .8), (360, .5), (600, .3), (1080, .12))), 1.5) * np.interp(t, [0, .02, .12, .8], [0, 1, .4, 0])
    y = stack((clunk(i, s), 0), (tick(2700 * s, .02, i), -2), (modes(np.array([710, 1180, 1930, 3100]) * s, [.16, .12, .09, .06], [1, .7, .5, .3], .25, i + 9), -5, .002), (tick(1700 * s, .02, i + 3), -7, r.uniform(.02, .032)), (arcs(.07, i + 20, 60), -11, .004), (load, -15, .01)); return fade(dense(reverb(y, ir(1.0, 1.4, i, 3800, 900, .02), -14), -13, .1, -1, 8), .0004, .3)
def neon(i):
    """An old sign catches: two short buzzes, then it holds, crackles and calms down. The times are those of ZmMachine.Catch."""
    d = 1.5; n = n_(d); t = np.arange(n) / SR; r = rng(i + 90); g = np.interp(t, [0, .002, .055, .06, .22, .222, .286, .291, .462, .465, .62, 1.1, 1.5], [0, .9, .9, 0, 0, 1, 1, 0, 0, 1.2, .8, .3, 0]); buzz = bp(sum(np.sin(2 * np.pi * 120 * k * t + k * k * r.uniform(.9, 1.1)) * k ** -.5 for k in range(1, 36)) * .2, 220, 6500) * (1 + .25 * noise(d, i + 4))
    return fade(to_loud(stack((buzz * g, 0), (arcs(d, i + 40, 45) * g, -5), (metalring(3300 * r.uniform(.94, 1.06), i, .14), -9, .464), (tick(2400, .015, i), -8), (tick(2100, .015, i + 1), -8, .221)), -17, .1, -2), .0005, .35)
def loop_hum(i):
    L = 4.0; n = n_(L); t = np.arange(2 * n) / SR; y = sum(np.sin(2 * np.pi * f * t + p) * g for f, g, p in ((60, .5, 0), (120, 1, 1), (180, .35, 2), (240, .5, .5), (360, .3, 3), (480, .16, 1), (600, .1, 2), (1200, .04, 1))) * (1 + .06 * np.sin(2 * np.pi * .5 * t)); a = np.tile(noise(L, 5), 2); return to_loud(sat(y * .3, 1.4) + bp(a, 300, 2400) * .1, -20, .4, -3)[n:]
def perk_idle(i):
    """An old cooler with a tired music box inside: compressor hum and five soft notes that never resolve."""
    L = 8.0; n = n_(L); t = np.arange(2 * n) / SR; hum = sum(np.sin(2 * np.pi * f * t) * g for f, g in ((60, .4), (120, .8), (180, .3), (300, .2), (420, .1))) * (1 + .1 * np.sin(2 * np.pi * 1.5 * t)); T = np.zeros(n + n_(3))
    for at, f in ((.2, 622.3), (.9, 554.4), (1.6, 740), (2.9, 466.2), (3.7, 698.5)): b = lp(feedback.bar(f * .997, 2.0, 1.2, int(at * 9), .5), 3200); T[n_(at):n_(at) + len(b)] += b
    y = wrap(T, n); y = np.tile(y, 2) * (1 + .25 * np.sin(2 * np.pi * .75 * t)) * .5 + hum * .12 + bp(np.tile(noise(L, 6), 2), 200, 1800) * .05; return to_loud(y, -20, .4, -3)[n:]
def drink(i):
    g = [k for k in ('570876', '415657', '87565') if have(k)]; cap = stack((metalring(2900, 1, .1), 0), (tick(3300, .02, 1), -3), (bp(noise(.5, 2), 3000, 11000) * decay(n_(.5), .35, .01) * 2, -9, .03)); parts = [(cap, 0)]
    for k in range(3): parts.append((pick(g, k, .42, -1) if g else sweep_filter(noise(.16, k), np.linspace(700, 260, n_(.16)), 6) * 3, -4, .75 + k * .42))
    return to_loud(fade(stack(*parts, (thump(190, 90, .1, .015), -5, 2.1), (whoosh(4, 300, 1800, .5), -12, 2.1)), .001, .1), -16, .4, -2)
# A bottle bought: the times are those of Core/Drink.cs, so every moment is a cue of its own.
def ring(i, f, sec=.3, wet=.0):
    """Thick bottle glass struck: a few high partials, duller the more is in it."""
    r = rng(i + 140); return modes(np.array([1, 1.58, 2.31, 3.37, 4.6]) * f * r.uniform(.97, 1.03), np.array([1, .7, .5, .35, .22]) * sec, [1, .6 - wet, .45 - wet, .25 - wet * .5, .12], sec * 1.8, i)
def bottle_out(i):
    """The machine lets go of one: solenoid, the window drops into the front, the bottle slides to the edge and knocks against it, full."""
    r = rng(i + 120); slide = bp(noise(.13, i + 3), 500, 3200) * np.interp(np.arange(n_(.13)) / SR, [0, .03, .1, .13], [0, .6, 1, 0]); y = stack((clunk(i, r.uniform(.9, 1.1)), 0), (cut(fs('269627'), 3.04, .34) * 40 if have('269627') else None, -9, .02), (slide, -13, .07), (ring(i, 2150, .16, .25), -9, .185), (thump(240, 120, .06, .01), -5, .185), (ring(i + 5, 2300, .1, .25), -16, .26))
    return fade(dense(reverb(y, ir(.7, .9, i, 4000, 900, .015), -17), -15, .1, -1.5, 8), .0004, .15)
def bottle_open(i):
    """A thumb under the crown cap: it snaps, a breath of gas, the cap rings off to the side."""
    r = rng(i + 130); gas = bp(noise(.34, i + 7), 3200, 12000) * decay(n_(.34), r.uniform(.12, .18), .004) * 2; snap = [cut(fs('100725'), 0, .3), cut(fs('499139'), 3.66, .3)][i % 2] if have('100725') and have('499139') else tick(2600, .03, i); y = stack((norm(snap, 0), -1), (tick(3100, .02, i), -4), (gas, -7, .012), (sweep_filter(noise(.09, i + 2), np.linspace(900, 300, n_(.09)), 5) * 2, -9, .004), (metalring(r.uniform(3900, 4600), i, .12), -15, .05))
    return fade(to_loud(y, -16, .1, -2), .0004, .1)
GULPS = (.3, 1.7, 3.32, 4.7, 7.25, 8.4)
def struck(x, before=.003): k = int(np.argmax(follow(x, .001, .02))); return x[max(0, k - n_(before)):]     # from its loudest moment on
def gulp(i):
    """One swallow in a hurry, and the air that runs back into the bottle."""
    r = rng(i + 150); throat = norm(lp(speed(fade(struck(cut(fs('87565'), GULPS[i % len(GULPS)], .42), .055)[:n_(.24)], .01, .06), 1.12), 5200), 0) if have('87565') else sweep_filter(noise(.16, i), np.linspace(700, 260, n_(.16)), 6) * 3; n = n_(.11); t = np.arange(n) / SR; f = np.linspace(r.uniform(260, 310), r.uniform(420, 500), n); glug = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / .11) ** 1.5
    return fade(to_loud(stack((throat, 0), (glug, -8, .05), (glug * .7, -11, .11)), -17, .1, -2), .003, .05)
def bottle_break(i):
    """An empty bottle on a hard floor: it does not ring, it bursts, and the pieces run off."""
    r = rng(i + 160); src = [('590126', 2.62, .9), ('232176', 2.18, .8), ('529301', .66, .75)]; k, a, d = src[i % 3]; hit = norm(hp(struck(cut(fs(k), a, d + .4))[:n_(d)], 200), 0) if have(k) else hp(noise(.3, i), 2000) * decay(n_(.3), .1); y = stack((speed(hit, 2 ** (r.uniform(0, 3) / 12)), 0), (ring(i, 1750, .07), -6), (thump(260, 130, .05, .008), -8), (chips(.9, i + 21, 26, 3000, 9500), -10, .04)); return fade(dense(reverb(y, ir(.8, 1.0, i, 5000, 900, .015), -17), -15, .1, -1.4, 9), .0003, .3)
def box_open(i): return fade(dense(reverb(stack((creak(5, .8), 0), (thump(150, 80, .2, .03), -3, .8), (chord((311.1, 466.2, 622.3, 932.3), 2.2), -5, .35), (whoosh(9, 250, 1500, 1.2, 1.4, .6), -9)), ir(1.8, 2.2, 5, 6000, 1600, .02), -10), -15, .4, -1.5, 6), .003, .7)
def chord(fs_, sec): n = n_(sec); t = np.arange(n) / SR; return sum(np.sin(2 * np.pi * f * t + 1.5 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t)) * np.minimum(1, t / (.1 + .12 * k)) for k, f in enumerate(fs_)) * np.exp(-t / (sec * .5)) * .3
def box_spin(i):
    """Weapons flicking past: wooden ratchet slowing down over 3.6 s."""
    T = np.zeros(n_(4.0)); at = 0.05; k = 0
    while at < 3.5: b = mix((tick(1100 + 60 * (k % 5), .03, k), 0), (feedback.bar(523.3 * 2 ** ([0, 3, 6, 7, 10][k % 5] / 12), .22, .14, k, .5), -8)); T[n_(at):n_(at) + len(b)] += b[:len(T) - n_(at)]; at += .055 + .2 * (at / 3.5) ** 2.4; k += 1
    return to_loud(fade(feedback.room(stereo(T), -17, .5), .001, .2), -17, .4, -2)
def box_ready(i): return to_loud(fade(reverb(mix((feedback.bar(622.3, 1.4, .9, 1, .7), 0), (feedback.bar(932.3, 1.4, 1.1, 2, .7), -1, .12), (thump(170, 85, .16, .02), 0), (tick(2600, .02, 2), -8)), ir(1.4, 1.8, 3, 6000, 1500, .02), -11), .0005, .5), -15, .4, -2)
def box_leave(i): d = 2.6; n = n_(d); t = np.arange(n) / SR; f = 320 * 2 ** (-t * .5) * (1 + .03 * np.sin(2 * np.pi * 5.5 * t)); y = lp(sum(music.saw(f * k, n) * .3 for k in (1, 1.189, 1.682)), 1500) * np.interp(t, [0, .1, 2, 2.6], [0, 1, .7, 0]); return to_loud(fade(reverb(stack((y, 0), (whoosh(6, 200, 2600, 2.4, 1.5, .8), -4), (thump(120, 60, .4, .04), 0, 2.3)), ir(2, 2.5, 4, 4000, 1000, .03), -8), .01, .8), -15, .4, -1.5)
def forge(i):
    """Four seconds inside the Forge: intake, press, white heat, three hammer blows, quench."""
    d = 4.2; n = n_(d); t = np.arange(n) / SR; fire = bp(pink(d, 3, False, .9), 90, 2400) * np.interp(t, [0, .5, 3.2, 4.2], [0, 1, .8, 0]) * 1.6; drive = np.sin(2 * np.pi * np.cumsum(55 + 40 * np.clip(t / 2, 0, 1)) / SR) * np.interp(t, [0, .6, 3.3, 3.6], [0, .7, .7, 0]); blow = lambda k: stack((thump(230, 78, .3, .03), 0), (modes(np.array([523, 811, 1290, 1903, 2870]) * (1 + .02 * k), [.8, .6, .45, .3, .2], [1, .8, .6, .5, .3], 1.0, k), -4), (tick(3600, .02, k), -4)); q = bp(noise(1.0, 8), 1800, 9000) * decay(n_(1.0), .7, .02) * 2
    return fade(dense(reverb(stack((fire, -8), (sat(drive, 2), -10), (blow(0), -1, 1.0), (blow(1), 0, 1.75), (blow(2), 1, 2.5), (q, -6, 3.0), (arcs(.8, 5), -14, .5)), ir(1.6, 2, 8, 4500, 1000, .02), -12), -13, .4, -1, 8), .01, .8)
def forge_ready(i): return to_loud(fade(reverb(mix((modes(np.array([440, 659.3, 1108.7, 1760, 2637]), [1.6, 1.3, 1, .6, .4], [1, .8, .6, .35, .2], 1.8, 2), 0), (thump(200, 80, .25, .03), 0), (bp(noise(.6, 4), 3000, 10000) * decay(n_(.6), .4, .02) * 2, -12)), ir(1.6, 2, 9, 7000, 1500, .02), -10), .0005, .6), -14, .4, -2)

# ---- power-ups, electricity, fire ----------------------------------------------------------------
def pu_spawn(i): return to_loud(fade(reverb(mix(*[(feedback.bar(f, 1.2, .8, k, .8), -2, k * .06) for k, f in enumerate((554.4, 740, 1108.7))], (whoosh(3, 400, 3200, .7), -7)), ir(1.8, 2.2, 2, 8000, 2000, .02), -8), .001, .7), -15, .4, -2)
def pu_grab(i): return to_loud(fade(reverb(mix(*[(feedback.bar(f, 1.2, .7, k, .9), -2, k * .05) for k, f in enumerate((740, 1108.7, 1480, 2217))], (thump(220, 80, .3, .03), 0), (whoosh(5, 600, 6000, .4, 1.5, .2), -5)), ir(1.4, 1.8, 3, 8000, 2000, .015), -10), .0005, .6), -13.5, .4, -1.5)
def pu_loop(i): L = 4.0; n = n_(L); t = np.arange(2 * n) / SR; y = sum(np.sin(2 * np.pi * round(f * L) / L * t + .8 * np.sin(2 * np.pi * r * t)) * g for f, g, r in ((554.4, .5, .5), (740, .4, .75), (1108.7, .25, 1.0), (277.2, .4, .25))) * (.75 + .25 * np.sin(2 * np.pi * 1.5 * t)); return to_loud(y + bp(np.tile(noise(L, 4), 2), 2000, 7000) * .12, -18, .4, -3)[n:]
def zm_nuke(i): import world; b = world.blast_near(2); d = 3.2; n = n_(d); t = np.arange(n) / SR; w = bp(pink(d, 6, False, 1.0), 60, 1400) * np.interp(t, [0, .08, .6, 3.2], [0, 1, .6, 0]) * 2; ring = chord((92.5, 138.6, 185), 3.0); return fade(dense(reverb(mix((b, 0), (stereo(w), -4), (stereo(ring), -6)), ir(2.6, 3.2, 5, 3000, 700, .03), -9), -8.5, .4, -.8, 10), .0005, 1.5)
def arcs(sec, seed, rate=38):
    """Electric discharge: dense random snaps over a mains-rate buzz."""
    r = rng(seed); n = n_(sec); y = np.zeros(n)
    for a in np.cumsum(r.exponential(1 / rate, int(sec * rate * 1.5))):
        k = n_(a)
        if k >= n - 10: break
        s = hp(noise(.012, int(r.integers(1e6))), r.uniform(900, 3500)) * decay(n_(.012), r.uniform(.003, .01)) * r.uniform(.4, 1.6) ** 2 * 2; s = s[:n - k]; y[k:k + len(s)] += s
    t = np.arange(n) / SR; b = np.sign(np.sin(2 * np.pi * 120 * t)) * noise(sec, seed + 1) * .8; return y + bp(b, 700, 7000)
def arc_shot(i): d = .75; n = n_(d); t = np.arange(n) / SR; f = 180 + 3000 * np.exp(-t / .05); z = np.sin(2 * np.pi * np.cumsum(f * (1 + .5 * np.sin(2 * np.pi * 91 * t))) / SR) * decay(n, .25, .0005); return fade(dense(reverb(stereo(mix((z, -3), (arcs(d, i) * decay(n, .55, .001), 0), (thump(260, 80, .25, .025), -1), (hp(noise(.03, i), 1500) * decay(n_(.03), .012) * 3, -2))), ir(.7, .9, i, 7000, 1800, .01), -14), -10, .1, -1, 10), .0002, .25)
def trap(i):
    L = 3.0; x = loopable(arcs(L + .5, 12, 60), .5); n = len(x); t = np.arange(2 * n) / SR; k = lambda f: round(f * n / SR) * SR / n; hum = sum(np.sin(2 * np.pi * k(f) * t) * g for f, g in ((60, .3), (120, 1), (240, .7), (360, .5), (480, .4), (720, .25))); y = np.tile(x, 2) + sat(hum * .5, 2.5) * .5; return to_loud(y, -13, .4, -1.5)[n:]
def flame_loop(i): L = 3.0; x = loopable(pink(L + .6, 21, True, .75), .6); n = len(x); t = np.arange(2 * n) / SR; fl = loopable(lp(noise(L + .6, 22), 14, 2) * 30, .6); X = np.tile(x, (2, 1)); y = bp(X, 90, 5200) * (1 + .35 * np.clip(np.tile(fl, 2), -1.5, 1.5))[:, None]; y = peak(peak(y, 170, 5, .8), 1300, 3, .8); return to_loud(y, -13, .4, -1.5)[n:]
def flame_burst(i): d = .55; n = n_(d); t = np.arange(n) / SR; return fade(dense(mix((bp(pink(d, i, True, .7), 110, 5000) * np.interp(t, [0, .03, .2, .55], [0, 1, .7, 0])[:, None], 0), (stereo(thump(170, 80, .2, .03)), -4), (stereo(tick(1900, .02, i)), -10)), -13, .1, -1.5, 6), .002, .15)

def build(out):
    J = [(f'zm/{k}/{i + 1:02d}.wav', vocal, (k, i)) for k, n in (('idle', 18), ('chase', 20), ('attack', 14), ('pain', 10), ('death', 10)) for i in range(n)]
    for c, f, n in (('zm/brute_roar', brute, 6), ('zm/brute_step', brute_step, 5), ('zm/hound', hound, 14), ('zm/board_break', board_break, 6), ('zm/board_fix', board_fix, 5), ('zm/door', door, 1), ('zm/debris', debris, 1), ('zm/purchase', purchase, 1), ('zm/power_on', power_on, 1), ('zm/relay', relay, 5), ('zm/neon', neon, 3), ('zm/power_hum', loop_hum, 1), ('zm/perk_idle', perk_idle, 1), ('zm/perk_drink', drink, 1), ('zm/bottle_out', bottle_out, 3), ('zm/bottle_open', bottle_open, 2), ('zm/gulp', gulp, 6), ('zm/bottle_break', bottle_break, 3), ('zm/box_open', box_open, 1), ('zm/box_spin', box_spin, 1),
        ('zm/box_ready', box_ready, 1), ('zm/box_leave', box_leave, 1), ('zm/forge', forge, 1), ('zm/forge_ready', forge_ready, 1), ('zm/powerup_spawn', pu_spawn, 1), ('zm/powerup_grab', pu_grab, 1), ('zm/powerup_loop', pu_loop, 1), ('zm/nuke', zm_nuke, 1), ('zm/arc', arc_shot, 4), ('zm/trap_loop', trap, 1), ('weapon/inferno/loop', flame_loop, 1), ('weapon/inferno/fire', flame_burst, 3), ('weapon/arc/fire', arc_shot, 4)): J += [(f'{c}/{i + 1:02d}.wav', f, (i,)) for i in range(n)]
    return J
