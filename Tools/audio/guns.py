"""Gunshots from The Free Firearm Sound Library (CC0): each shot is rebuilt from a crack, a squeezed body, the muzzle blast heard further off, a punch and the action cycling.
Close shots are stereo and dry; the space comes from tail/*. Third person is mono; 'far' is what is left after a few hundred metres of air and echo."""
from dsp import *
LIB = 'firearm_sfx/Prepared SFX Library/'
NEAR = dict(ar='AR-15/D_32P.wav', ak='AK-47/C_28P.wav', m45='Carl Gustav M45/G_31P.wav', c45='1911/A_42P.wav', ppsh='PPSh/P_30P.wav', p9='Walther PPQ/X_39P.wav', mosin='Mosin Nagant/M_21P.wav', tikka='Tikka/W_29P.wav', sav='Savage 10 .300 Blackout/T_27P.wav',
            m1917='1917/B_24P.wav', sks='SKS/U_14P.wav', nova='Nova/O_21P.wav', m12='Model 12/K_22P.wav', cd='CD/H_21P.wav', moss='Mossberg/N_30P.wav', sw='Smith & Wesson 642/V_27P.wav', ruger='Ruger Single Six/S_14P.wav', ari='Arisaka/E_25P.wav')
MID = dict(ar='AR-15/D_24P.wav', ak='AK-47/C_31P.wav', m45='Carl Gustav M45/G_20P.wav', c45='1911/A_34P.wav', ppsh='PPSh/P_16P.wav', p9='Walther PPQ/X_31P.wav', mosin='Mosin Nagant/M_26P.wav', tikka='Tikka/W_24P.wav', sav='Savage 10 .300 Blackout/T_17P.wav',
           m1917='1917/B_16P.wav', sks='SKS/U_19P.wav', nova='Nova/O_17P.wav', m12='Model 12/K_17P.wav', cd='CD/H_16P.wav', moss='Mossberg/N_26P.wav', sw='Smith & Wesson 642/V_22P.wav', ruger='Ruger Single Six/S_11P.wav', ari='Arisaka/E_18P.wav')

def shots(path, dur):
    """Every single shot in a recording, starting exactly at its transient."""
    x = hp(load(LIB + path), 35); t = onsets(x, -12, 14, 0.9); return [cut(x, a - 0.0006, dur) for a in t if a + dur * 0.6 < len(x) / SR]
def blast(path, dur):
    """The muzzle blast on the distant microphones, without the bullet's crack that arrives before it."""
    x = hp(load(LIB + path), 35); out = []
    for a in onsets(x, -12, 14, 0.9):
        if a + dur * 0.6 > len(x) / SR: continue
        s = cut(x, a, 0.2); low = follow(bp(mono(s), 90, 500), 0.002, 0.02); out.append(cut(x, a + max(0, int(np.argmax(low)) / SR - 0.006), dur))
    return out

# punch = (from Hz, to Hz, seconds, dB). body/blast in dB, len = seconds until the body has died, tilt = dB of treble, loud = LUFS over 100 ms.
SPEC = {
 'carbine': dict(near=['ar', 'ar'],   mid=['ar'],          semis=0,    punch=(230, 88, .075, -7),  body=-3, blast=-8, len=.21, tilt=1.5, loud=-9.5, act=-19, actat=.036, var=6),
 'ak':      dict(near=['ak'],         mid=['ak'],          semis=-1.2, punch=(210, 78, .09, -5),   body=-2, blast=-6, len=.24, tilt=0,   loud=-9,   act=-17, actat=.042, var=6),
 'smg45':   dict(near=['m45', 'c45'], mid=['c45', 'm45'],  semis=-1,   punch=(200, 84, .08, -6),   body=-2, blast=-8, len=.18, tilt=-1,  loud=-10.5, act=-16, actat=.034, var=6),
 'smg9':    dict(near=['ppsh', 'p9'], mid=['ppsh', 'p9'],  semis=1,    punch=(250, 105, .055, -9), body=-3, blast=-9, len=.14, tilt=2,   loud=-10.5, act=-18, actat=.028, var=6),
 'longbow': dict(near=['mosin', 'tikka'], mid=['mosin', 'tikka'], semis=-2.5, punch=(190, 58, .2, -2), body=0, blast=-1, len=.62, tilt=.5, loud=-6, act=None, var=5),
 'warden':  dict(near=['tikka', 'm1917'], mid=['tikka', 'm1917'], semis=-1, punch=(205, 68, .16, -3), body=-1, blast=-2, len=.5, tilt=1.5, loud=-6.8, act=None, var=5),
 'reaper':  dict(near=['mosin', 'ari'], mid=['mosin', 'nova'], semis=-5, punch=(170, 50, .27, 0),  body=0, blast=1,  len=.8,  tilt=-.5, loud=-5.5, act=-15, actat=.07, var=5),
 'spx':     dict(near=['nova', 'm12'], mid=['nova', 'm12'], semis=-1.5, punch=(180, 62, .17, -2),  body=0, blast=-2, len=.42, tilt=-1,  loud=-7,   act=None, var=5),
 'sawnoff': dict(near=['cd', 'moss'], mid=['cd', 'moss'],  semis=-3.5, punch=(170, 55, .2, 0),    body=1, blast=0,  len=.5,  tilt=-1.5, loud=-6.4, act=None, var=4),
 'lmg':     dict(near=['sks', 'ari'], mid=['sks', 'ak'],   semis=-2,   punch=(200, 74, .1, -4),    body=-1, blast=-5, len=.25, tilt=-.5, loud=-8.8, act=-15, actat=.045, var=6),
 'p9':      dict(near=['p9'],         mid=['p9'],          semis=0,    punch=(235, 98, .06, -8),   body=-3, blast=-8, len=.17, tilt=1,   loud=-10.5, act=-17, actat=.034, var=5),
 'r357':    dict(near=['sw', 'ruger'], mid=['sw', 'ruger'], semis=-2.5, punch=(200, 70, .13, -3),  body=0, blast=-3, len=.36, tilt=.5,  loud=-7.8, act=None, var=5),
}

def burst(x, sec, seed):
    """The shot's own spectrum smeared into a short dense bloom: air and body between the crack and the first echo."""
    h = ir(sec, sec * 1.3, seed, 9000, 1400, 0.0); e = fade(cut(x, 0, .03), 0, .012); return norm(conv(e, h), 0)
def punch(f0, f1, sec, seed, r):
    """Chest: a falling tone buried in low noise, so it reads as a blow and not as a note."""
    n = n_(sec * 1.7); t = np.arange(n) / SR; tone = sat(thump(f0 * r.uniform(.96, 1.04), f1, sec * 1.7, sec * .2, sec), 2.2); low = bp(noise(sec * 1.7, seed), f1, f0 * 2.2); low = low / low.std() * .3 * 10 ** (-3 * t / (sec * 1.1)); return norm(mix((tone, -3), (low, 0)), 0)
def shape(s, i, dur, st=True, r=None):
    r = r or rng(i * 7 + 1); A = [y for k in s['near'] for y in shots(NEAR[k], 1.2)]; B = [y for k in s['mid'] for y in blast(MID[k], 1.2)]
    a = A[i % len(A)]; b = B[(i * 3 + 1) % len(B)]; sp = 2 ** ((s['semis'] + r.uniform(-.35, .35)) / 12); a = norm(speed(a, sp), 0); b = norm(speed(b, sp * 2 ** (r.uniform(-.3, .3) / 12)), 0); n = s['len']
    crack = fade(cut(hp(a, 900), 0, .05), 0, .03); body = env(comp(a, -34, 5, .0004, .035, 14, 8), [(0, 0), (n * .25, -2), (n * .55, -14), (n, -46), (n + 1, -80)])
    bl = env(comp(b, -30, 4, .0006, .05, 10), [(0, 0), (n * .3, -3), (n * .7, -16), (n * 1.2, -50), (3, -90)]); f0, f1, sec, pdb = s['punch']
    # The knock, an octave up, carries the punch on laptop speakers that cannot play the low part.
    L = [(crack, -2 + r.uniform(-.7, .7)), (norm(body, 0), s['body']), (norm(bl, 0), s['blast']), (burst(a, n * .85, i + 1), s['body'] - 3), (punch(f0, f1, sec, i + 3, r), pdb), (punch(f0 * 2, f1 * 2.3, sec * .6, i + 9, r), pdb - 2)]
    if s['act'] is not None: L.append((norm(action(i, sp), 0), s['act'], s['actat'] + r.uniform(-.003, .003)))
    y = mix(*L); y = peak(y, 200, 2.5, .7); y = peak(y, 480, -3.0, .9); y = peak(y, 2700, 2.0, .8); y = shelf(y, 7500, s['tilt']); y = hp(y, 48, 2); y = cut(norm(y, 0), 0, dur); return y if st else mono(y)
def action(i, sp=1.0):
    """The bolt going back and forward: two dull steel knocks."""
    r = rng(100 + i); hit = lambda f, g, seed: modes(np.array([1, 1.47, 2.09, 2.56, 3.9, 5.3]) * f, [.045, .03, .028, .02, .014, .01], [1, .8, .7, .6, .5, .4], .07, seed, .02) * g + bp(noise(.07, seed), 1800, 8000) * decay(n_(.07), .018) * 1.5 * g
    return fade(mix((hit(1250 * sp, .5, i), 0), (hit(1600 * sp, .42, i + 50), 0, .026 + r.uniform(0, .004))), 0, .02)

def first_person(name, i):
    s = SPEC[name]; dur = s['len'] * 1.25; y = shape(s, i, dur); y = width(y, .8); m = mono(lp(y, 160)); y = hp(y, 160) + stereo(m)          # low end in the middle
    y = comp(y, -14, 2.5, .003, .06, 3); y = dense(y, s['loud']); return fade(y, .0002, dur * .35)
def third_person(name, i):
    s = dict(SPEC[name], var=4); B = [y for k in s['mid'] for y in blast(MID[k], .9)]; b = mono(norm(speed(B[i % len(B)], 2 ** (s['semis'] / 12)), 0)); y = shape(s, i + 11, .9, False); n = s['len']
    y = mix((y, 0), (env(comp(b, -34, 4, .001, .08, 12), [(0, -6), (.12, -9), (.5, -26), (.9, -60)]), -5)); y = shelf(y, 6000, -2); y = dense(y, s['loud'] - 1.5, ceiling=-.8); return fade(y, .0002, .3)
def far(name, i):
    """Boom and roll: no edge, ground bounce, echoes from the edges of the map."""
    s = SPEC[name]; B = [y for k in s['mid'] for y in blast(MID[k], 1.2)]; r = rng(i + 31); x = mono(norm(speed(B[(i + 1) % len(B)], 2 ** ((s['semis'] - 1.5) / 12)), 0)); big = s['len'] > .35
    x = lp(comp(x, -30, 4, .002, .09, 10), 2600 if big else 3000); x = mix((x, 0), (sat(thump(s['punch'][0] * .8, s['punch'][1], s['punch'][2] * 1.5, .04), 1.5), s['punch'][3] - 1))
    ech = np.zeros(n_(2.4 if big else 1.5)); ech[0] = 1
    for _ in range(9): ech[n_(r.uniform(.05, .9 if big else .55))] += r.uniform(.05, .22) * r.choice([-1, 1])
    ech[1:] = lp(ech, 900)[1:] * 3; y = fftconvolve(x, ech)[:len(ech)]; roll = mono(ir(1.7 if big else 1.0, len(ech) / SR, i + 3, 2200, 500, .03)); y = mix((y, 0), (fftconvolve(x, roll)[:len(ech)], -5)); y = lp(hp(y, 70), 3800); y = dense(y, s['loud'] - 4, ceiling=-1); return fade(y, .001, len(ech) / SR * .4)

# ---- the space around the shooter ----------------------------------------------------------------
KIND = dict(rifle=('ak', 0, 1.0), pistol=('p9', 1, .75), sniper=('mosin', -3, 1.7), shotgun=('nova', -2, 1.35))
def tail(kind, place, i):
    src, st, size = KIND[kind]; B = blast(MID[src], .5); x = norm(speed(fade(cut(B[i % len(B)], 0, .06), 0, .04), 2 ** (st / 12)), 0); r = rng(i + len(kind) * 5 + len(place)); x = comp(x, -20, 3, .001, .03, 6)
    if place == 'open':   # hills and nothing else: a late, dark, long roll
        h = ir(1.5 * size, 1.9 * size, i + 1, 2600, 420, .055, smear=.03, edark=1800, early=[(.16 + r.uniform(0, .05), -11, -.7), (.33 + r.uniform(0, .07), -13, .8), (.62 + r.uniform(0, .1), -17, -.3)]); y = conv(x, h); y = lp(y, 5200); lvl = -21
    elif place == 'town':  # steel and concrete: hard slaps, then a dense tail
        e = [(.034 + r.uniform(0, .01), -5, -.9), (.058 + r.uniform(0, .012), -6, .9), (.098 + r.uniform(0, .02), -8, -.5), (.151 + r.uniform(0, .02), -10, .6), (.235 + r.uniform(0, .03), -13, -.8)]; h = ir(.95 * size, 1.4 * size, i + 5, 5200, 900, .022, early=e, smear=.009, edark=5200); y = conv(x, h); y = peak(y, 900, 2, 1.2); lvl = -18.5
    else:                  # a room: immediate, thick, short
        e = [(.007, -3, -.8), (.011, -4, .8), (.017, -5, -.3), (.023, -5, .5), (.034, -7, -.9), (.047, -8, .9)]; h = ir(.55 * size, .95 * size, i + 9, 6500, 1300, .004, early=e, smear=.002, edark=8000); y = conv(x, h); y = peak(y, 320, 2.5, .9); lvl = -16
    y = hp(y, 85); lvl += dict(rifle=0, pistol=-2.5, sniper=4, shotgun=2)[kind]; y = to_loud(y, lvl, .4, -2); return fade(y, .002, len(y) / SR * .35)

# ---- flavours ------------------------------------------------------------------------------------
QUIET = dict(rifle='carbine', pistol='p9', sniper='longbow', shotgun='spx')
def quiet(kind, i, st=True):
    """Suppressed: the crack is gone, what is left is a thud, a hiss of gas and the action."""
    s = SPEC[QUIET[kind]]; x = shape(dict(s, punch=(170, 90, .06, -6), len=.16, act=None), i, .3, True); x = lp(x, 1900, 2); g = fade(bp(noise(.22, i, True), 900, 6500) * decay(n_(.22), .09, .001)[:, None], 0, .05)
    y = mix((x, 0), (g, -9, .001), (norm(action(i, .9), 0), -13, .03)); y = to_loud(y, -15 if kind != 'sniper' else -12, .1, -2); return fade(y if st else mono(y), .0003, .08)
def forge(kind, i, st=True):
    """Laid over a normal shot from an upgraded weapon: a hot tearing edge and a deep ember bloom."""
    r = rng(i * 3 + 7); n = n_(.42); t = np.arange(n) / SR; f = 260 + 2600 * np.exp(-t / .035); car = np.sin(2 * np.pi * np.cumsum(f * (1 + .7 * np.sin(2 * np.pi * 173 * t))) / SR) * decay(n, .13, .0005)
    zap = hp(car, 500); sub = thump(150, 72, .4, .06, .32); hiss = bp(noise(.42, i, True), 2500, 9000) * decay(n, .22, .002)[:, None] * (1 + .6 * np.sin(2 * np.pi * (38 + 6 * i) * t))[:, None]
    y = mix((np.column_stack([zap, np.roll(zap, n_(.0007))]), -13 + r.uniform(-1, 1)), (sub, -8), (hiss, -9)); y = sat(y, 1.6); y = to_loud(y, -15.5, .1, -3); return fade(y if st else mono(y), .0005, .15)

def launcher(i):
    """GL-6: a hollow cough from a wide tube, not a crack."""
    r = rng(i + 77); f = 178 * 2 ** (r.uniform(-.5, .5) / 12); tube = modes(np.array([1, 2.02, 3.05, 4.1]) * f, [.16, .1, .07, .05], [1, .6, .35, .2], .4, i); gas = bp(noise(.3, i, True), 350, 3200) * decay(n_(.3), .14, .002)[:, None] * 2; y = mix((punch(300, 92, .13, i, r), 0), (tube, -2), (gas, -5), (norm(action(i, .8), 0), -14, .05), (hp(noise(.02, i), 1200) * decay(n_(.02), .008) * 2, -6)); return fade(dense(y, -9, .1, -.8, 10), .0002, .12)
def special(w, kind, i):
    """Launcher, arc pistol and flamethrower as others hear them."""
    import undead; x = mono(launcher(i) if w == 'gl6' else undead.arc_shot(i) if w == 'arc' else undead.flame_burst(i))
    if kind == 'fire_3p': return fade(dense(shelf(x, 6000, -2), -11, .1, -1, 8), .0003, .1)
    h = mono(ir(1.2, 1.6, i + 3, 2000, 500, .03)); return fade(dense(hp(mix((lp(x, 2200), 0), (fftconvolve(lp(x, 2200), h), -4)), 70), -15, .1, -1.5, 8), .001, .6)

def build(out, only=None):
    jobs = []
    for w, s in SPEC.items():
        if only and w not in only: continue
        jobs += [(f'weapon/{w}/fire/{i + 1:02d}.wav', first_person, (w, i)) for i in range(s['var'])] + [(f'weapon/{w}/fire_3p/{i + 1:02d}.wav', third_person, (w, i)) for i in range(4)] + [(f'weapon/{w}/fire_far/{i + 1:02d}.wav', far, (w, i)) for i in range(3)]
    jobs += [(f'weapon/gl6/fire/{i + 1:02d}.wav', launcher, (i,)) for i in range(4)] + [(f'weapon/{w}/{k}/{i + 1:02d}.wav', special, (w, k, i)) for w in ('gl6', 'arc', 'inferno') for k in ('fire_3p', 'fire_far') for i in range(3)]
    for k in KIND:
        jobs += [(f'tail/{k}/{p}/{i + 1:02d}.wav', tail, (k, p, i)) for p in ('open', 'town', 'indoor') for i in range(3)]
        jobs += [(f'suppressed/{k}/fire/{i + 1:02d}.wav', quiet, (k, i)) for i in range(4)] + [(f'suppressed/{k}/fire_3p/{i + 1:02d}.wav', quiet, (k, i, False)) for i in range(3)]
        jobs += [(f'forge/{k}/fire/{i + 1:02d}.wav', forge, (k, i)) for i in range(3)] + [(f'forge/{k}/fire_3p/{i + 1:02d}.wav', forge, (k, i, False)) for i in range(2)]
    return jobs
