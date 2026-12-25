"""The world hitting back: bullet impacts, bodies, blasts, grenades, passing rounds, killstreaks and the player's own body."""
from dsp import *
from foley import series, piece, clean, metal
import feedback
def pick(ids, i, dur=None, st=0.0, lo=70):
    """Loudest event of the i-th source, starting on its transient."""
    ids = [k for k in ids if have(k)]
    if not ids: return None
    x = hp(fs(ids[i % len(ids)]), lo, 2); x = speed(x, 2 ** (st / 12)) if st else x; m = follow(x, .0005, .01); at = int(np.argmax(m)); th = m[at] * .1; a = at
    while a > 0 and m[a] > th and at - a < n_(.12): a -= 1
    y = x[max(0, a - 24):]; y = y[:n_(dur)] if dur else y; return fade(norm(y, 0), .0005, min(.08, len(y) / SR * .4))
def stack(*L): return mix(*[l for l in L if l[0] is not None])
def dust(sec, seed, lo=700, hi=6000): return bp(noise(sec, seed), lo, hi) * decay(n_(sec), sec * .8, .004) * 2
def chips(sec, seed, n=9, lo=1500, hi=7000):
    """Small bits landing: sparse ticks that thin out."""
    r = rng(seed); y = np.zeros(n_(sec)); 
    for _ in range(n): a = n_(r.uniform(.03, .8) ** 1.3 * sec); k = tick(r.uniform(lo, hi), r.uniform(.006, .02), int(r.integers(1e6))) * db(r.uniform(-16, 0)); k = k[:len(y) - a]; y[a:a + len(k)] += k
    return y
tick = feedback.tick
FM = lambda rx: series('FilmmakersManual', rx)
def impact(s, i):
    r = rng(i * 17 + len(s)); st = r.uniform(-1.5, 1.5); sn = tick(3800, .012, i); T = lambda f0, f1, d=.09: thump(f0, f1, d, .015)
    dirt = FM('Dirt'); conc = FM('Concrete'); wood = FM('Wood Hit') + series('NoiseCollector', 'wood'); met = FM('Metal Hit') + series('NoiseCollector', 'impact metal'); rub = series('Sheyvan', 'Stone Impact Rubble'); grav = series('Sheyvan', 'Gravel Stone')
    L = dict(concrete=[(pick(conc, i, .4, st), 0), (sn, -6), (pick(rub, i, .6, st + 2), -11, .012), (dust(.3, i), -16)], brick=[(pick(conc, i + 1, .35, st - 1.5), 0), (pick(rub, i + 2, .7, st), -7, .01), (dust(.35, i, 500, 4000), -14)],
        plaster=[(pick(conc, i + 2, .25, st + 3), -2), (T(260, 150), -5), (dust(.5, i, 1200, 9000), -10), (pick(grav, i, .5, 4), -15, .03)], tile=[(pick(['565641', '565642'], i, .5, st + 2), -3), (sn, -3), (chips(.5, i, 12, 3000, 9000), -9, .02), (pick(conc, i, .2, 4), -6)],
        metal=[(pick(met, i, .7, st), 0), (tick(2600, .02, i, .4), -5), (T(330, 190, .06), -9), (modes(np.array([1, 1.62, 2.41, 3.77]) * r.uniform(520, 900), [.3, .22, .15, .1], [1, .7, .5, .3], .4, i), -15)], wood=[(pick(wood, i, .4, st), 0), (T(300, 160), -5), (chips(.3, i, 6, 900, 3000), -14, .01), (pick(series('Sheyvan', 'Wood Break'), i, .3, 3), -12, .004)],
        dirt=[(pick(dirt, i, .5, st), 0), (T(170, 90), -4), (dust(.3, i, 300, 2500), -13)], sand=[(pick(dirt, i + 1, .4, st - 1), -4), (T(150, 85), -4), (dust(.45, i, 900, 5000), -6)], gravel=[(pick(grav, i, .8, st), -1), (pick(dirt, i + 2, .3, st + 2), -4), (chips(.5, i, 10, 1500, 5000), -10, .02)], grass=[(pick(dirt, i, .35, st - 2), -1), (dust(.18, i, 1500, 7000), -12)],
        glass=[(pick(FM('Glass') + series('MysteryPancake', 'Glass'), i, .9, st), 0), (sn, -4), (chips(.8, i, 16, 3500, 10000), -14, .05)], water=[(pick(['164593', '164596', '164595', '164594', '164591', '563858', '563860'], i, .6, st + 2), 0), (T(420, 170, .07), -5), (dust(.25, i, 1500, 8000), -14)],
        fabric=[(T(220, 110, .1), 0), (dust(.12, i, 500, 3000), -7), (pick(series('Joao_Janz', 'Clothes'), i, .25), -8)], flesh=[(pick(FM('Body'), i, .3, st), 0), (T(200, 95, .1), -2), (pick(series('JarredGibb', 'gore'), i, .3, st), -7)])[s]
    y = stack(*L); y = hp(peak(y, 230, 2, .8), 70); return fade(dense(y, -14 if s not in ('glass', 'water') else -15, .1, -1.2, 9), .0002, .06)
def ricochet(i):
    r = rng(i + 60); n = n_(.7); t = np.arange(n) / SR; f = r.uniform(1900, 3200) * np.exp(-t / r.uniform(.5, .9)) * (1 + .012 * np.sin(2 * np.pi * r.uniform(22, 40) * t)); w = (np.sin(2 * np.pi * np.cumsum(f) / SR) + .4 * np.sin(2 * np.pi * np.cumsum(f * 1.51) / SR)) * decay(n, .55, .004); s = pick(FM('Ricochet') + ['78090', '96630', '96632'], i, .8, r.uniform(-1, 2)); return fade(dense(hp(stack((s, 0), (w, -11), (tick(4200, .014, i), -5)), 300), -17, .1, -2, 6), .0003, .2)
def headshot(i): y = stack((pick(series('Joao_Janz', 'Bone') + series('NoiseCollector', 'bone') + ['395423', '484023'], i, .22, -1), 0), (pick(series('JarredGibb', 'gore') + ['495118', '546089', '217328'], i, .38), -3, .006), (thump(260, 105, .12, .02), -2), (tick(2300, .018, i, .3), -5), (pick(FM('Body'), i, .2), -4)); return fade(dense(hp(y, 75), -9.5, .1, -1, 9), .0002, .08)
def shell(i, shotgun=False):
    if shotgun:   # a plastic hull with a brass foot: hollow, no ring
        r = rng(i); h = lambda k: bp(noise(.05, i + k), 500, 2600) * decay(n_(.05), .02) + modes([620, 1130, 1870], [.03, .02, .015], [.6, .4, .25], .05, i); y = mix((h(0), 0), (h(1), -6, r.uniform(.11, .15)), (h(2), -11, r.uniform(.21, .26)), (h(3), -16, r.uniform(.29, .33))); return to_loud(fade(y, .0005, .03), -20, .1, -3)
    y = pick(series('CGEffex', '30-06|9mm') + FM('Shells|Casing'), i, .7, rng(i).uniform(-1, 1), 400); return None if y is None else to_loud(fade(y, .0005, .15), -20, .1, -3)
def whiz(i):
    """A round going by: a narrow rush of air sweeping down past the ear."""
    r = rng(i + 5); d = r.uniform(.16, .26); n = n_(d); t = np.linspace(0, 1, n); c = r.uniform(.28, .4); f = r.uniform(3400, 5200) * (1.25 - .75 / (1 + np.exp(-(t - c) * 14))); e = np.exp(-((t - c) / np.where(t < c, .16, .3)) ** 2); y = sweep_filter(noise(d, i), f, 3.2) * e * 3 + sweep_filter(noise(d, i + 40), f * .42, 2) * e * 1.4; z = np.sin(2 * np.pi * np.cumsum(f * .5) / SR) * e * .12; return fade(dense(hp(y + z, 350), -13, .1, -1.5, 8), .003, .03)
def crack(i): r = rng(i + 9); s = mix((hp(noise(.02, i), 2000) * decay(n_(.02), .006) * 3, 0), (thump(1500, 500, .018, .004), -3), (bp(noise(.12, i + 3), 1200, 8000) * decay(n_(.12), .05) * 2, -10, .002)); return fade(dense(reverb(s, ir(.18, .25, i + 2, 7000, 2500, .006), -16), -11, .1, -1, 8), .0001, .06)

# ---- blasts --------------------------------------------------------------------------------------
def blast_near(i):
    """Grenade at close range: a crack, a wall of low-mid, falling debris. The weight sits at 80-250 Hz where a laptop still plays it."""
    r = rng(i + 70); src = [('256295', .45, 3.0), ('110818', .15, 1.7), ('591998', 0, 3.0), ('621001', 0, 1.9), ('459973', 0, 3), ('110818', .15, 1.7)][i % 6]; x = fs(src[0]); s = 2 ** (r.uniform(-3, 0) / 12)
    body = None if x is None else norm(speed(hp(cut(x, src[1], src[2]), 45), s), 0); body = None if body is None else env(comp(body, -28, 4, .001, .12, 10), [(0, 0), (.35, -3), (1.2, -16), (3.2, -50)])
    n = n_(1.1); low = bp(noise(1.1, i), 60, 420) * decay(n, .6, .001) * 3.2; rub = pick(series('Sheyvan', 'Rubble|Debris'), i, 1.6, -2); rub2 = pick(series('Sheyvan', 'Gravel Stone'), i + 3, 1.6, 0)
    y = stack((body, 0), (low, -4), (sat(thump(190, 58, .5, .05, .42), 2), -2), (sat(thump(420, 140, .22, .02, .16), 2), -5), (hp(noise(.06, i), 1500) * decay(n_(.06), .02) * 3, -3), (dust(1.4, i, 250, 3500), -15, .05), (rub, -15, .22), (rub2, -17, .4)); y = peak(peak(y, 150, 2.5, .7), 420, -2, .8)
    w = width(reverb(stereo(y), ir(1.2, 1.6, i + 4, 4500, 700, .03), -13), 1.1); return fade(dense(w, -6, .1, -.7, 12), .0002, .9)
def blast_far(i):
    x = mono(blast_near(i)); x = lp(lp(x, 900, 2), 2600); r = rng(i); h = mono(ir(1.9, 2.6, i + 8, 1400, 350, .04, early=[(r.uniform(.15, .3), -9, 0), (r.uniform(.4, .7), -12, 0)], smear=.03, edark=900)); y = mix((x, 0), (fftconvolve(x, h), -4)); return fade(dense(hp(y, 55), -11, .1, -1, 9)[:n_(3.6)], .004, 1.6)
def flashbang(i): b = mix((hp(noise(.09, i), 900) * decay(n_(.09), .03) * 3, 0), (sat(thump(520, 130, .16, .015, .13), 2.5), -1), (bp(noise(.5, i + 2), 200, 5000) * decay(n_(.5), .22) * 2, -8)); return fade(dense(reverb(stereo(b), ir(.8, 1.1, i + 3, 8000, 1500, .008), -12), -6.5, .1, -.8, 12), .0001, .5)
def smoke_pop(i): h = pink(3.2, i, False, .4) ; h = bp(h, 900, 7000) * np.interp(np.arange(len(h)) / SR, [0, .03, .5, 1.6, 3.2], [0, 1, .7, .3, 0]); return fade(dense(mix((sat(thump(260, 110, .12, .02), 2), -1), (tick(1800, .03, i), -6), (h, -5, .03)), -15, .1, -2, 6), .0003, 1.0)
def tinnitus(i): n = n_(5.0); t = np.arange(n) / SR; e = np.minimum(1, t / .08) * np.exp(-t / 1.7); y = (np.sin(2 * np.pi * 5230 * t) + .5 * np.sin(2 * np.pi * 5247 * t) + .3 * np.sin(2 * np.pi * 7410 * t)) * e; return to_loud(fade(np.column_stack([y, np.roll(y, 90)]), .01, 1.5), -22, .4, -6)
def pin(i): r = rng(i); y = stack((metalring(3100, i), 0), (tick(5200, .012, i), -4), (metalring(3900, i + 4), -5, .055), (piece('522261', 0, .3), -8)); return to_loud(fade(y, .0005, .06), -18, .1, -3)
def metalring(f, seed, sec=.16): return modes(np.array([1, 1.34, 1.87, 2.71]) * f, [.07, .05, .04, .03], [1, .7, .5, .4], sec, seed, .01) * .5
def throw(i): return to_loud(fade(stack((whoosh(i, 700, 2200, .24), 0), (pick(series('Joao_Janz', 'Clothes'), i, .3), -6)), .004, .06), -19, .1, -3)
def bounce(i): r = rng(i + 3); g = lambda k, f: mix((modes(np.array([1, 1.71, 2.6, 3.9]) * f, [.05, .035, .025, .02], [1, .6, .4, .3], .09, i * 5 + k), 0), (thump(330, 190, .04, .008), -2), (tick(f * 2.2, .01, k), -6)); f = r.uniform(780, 980); return to_loud(fade(mix((g(0, f), 0), (g(1, f * 1.06), -12, r.uniform(.07, .1))), .0003, .05), -15, .1, -2)
def whoosh(i, lo, hi, sec, q=1.6, peak_at=.45): t = np.linspace(0, 1, n_(sec)); e = np.exp(-((t - peak_at) / np.where(t < peak_at, .2, .26)) ** 2); return sweep_filter(noise(sec, i + 11), lo + (hi - lo) * e, q) * e * 3

# ---- the player ----------------------------------------------------------------------------------
CL = lambda i, d=.35, st=0: pick(series('Joao_Janz', 'Clothes'), i, d, st, 150)
def gear(i): return to_loud(fade(stack((CL(i, .22), 0), (chips(.16, i, 4, 1800, 4200), -15)), .004, .05), -22, .1, -4)
def ads(i, out=False): return to_loud(fade(stack((CL(i + (7 if out else 0), .2, 1), 0), (metalring(1500 if out else 1900, i, .06), -20, .05)), .004, .05), -24, .1, -5)
def scope_in(i): return to_loud(fade(mix((tick(2100, .02, i), 0), (metalring(2600, i, .09), -6), (thump(240, 130, .06, .012), -5), (whoosh(i, 500, 1500, .12), -8)), .0004, .03), -18, .1, -3)
def slide(i): n = n_(.8); t = np.arange(n) / SR; r = pink(.8, i, False, .8); r = bp(r, 180, 3800) * (1 + .5 * lp(noise(.8, i + 2), 30) * 12) * np.interp(t, [0, .04, .35, .8], [0, 1, .6, 0]); return to_loud(fade(stack((r, 0), (thump(190, 95, .12, .02), -4), (CL(i, .5, -1), -5), (chips(.6, i, 7, 700, 2200), -16)), .003, .2), -17, .1, -2)
def jump(i): return to_loud(fade(stack((CL(i + 3, .25), 0), (bp(noise(.06, i), 150, 900) * decay(n_(.06), .04) * 2, -3)), .002, .06), -21, .1, -3)
def land(i): return to_loud(fade(stack((thump(180, 78, .14, .022), 0), (bp(noise(.07, i), 150, 1500) * decay(n_(.07), .05) * 2.4, -2), (CL(i, .3, -2), -7, .01), (chips(.2, i, 5, 1500, 3800), -17, .02)), .0006, .08), -16, .1, -2)
def mantle(i): return to_loud(fade(stack((land(i), -5), (CL(i + 5, .4, -1), -2, .08), (land(i + 1), -9, .24)), .001, .1), -18, .1, -2)
def melee(i): return to_loud(fade(mix((whoosh(i, 500, 3000, .22, 1.8, .4), 0), (whoosh(i + 5, 2500, 6500, .16, 3, .4), -9, .02)), .003, .04), -16, .1, -2)
def melee_hit(i): return fade(dense(stack((pick(['427241', '345427', '345441', '209627', '535362'] + series('JarredGibb', 'Impact \\d'), i, .3), 0), (pick(series('JarredGibb', 'gore'), i, .35), -4, .01), (thump(240, 100, .12, .02), -2), (metalring(3300, i, .1), -17)), -11, .1, -1, 8), .0004, .08)
def hurt(i): return fade(dense(stack((thump(210, 92, .13, .02), 0), (pick(FM('Body'), i, .22), -3), (bp(noise(.05, i), 700, 3000) * decay(n_(.05), .02) * 2, -8)), -13, .1, -1.5, 8), .0003, .06)
def heartbeat(i):
    b = lambda g: mix((sat(thump(150, 74, .15, .02, .14), 2.6), g), (bp(noise(.09, 4), 90, 260) * decay(n_(.09), .07) * 2, g - 5)); y = mix((b(0), 0), (b(-3), 0, .25)); return to_loud(fade(y[:n_(.55)], .002, .12), -19, .4, -2)
def voice_death(i):
    x = pick(series('MrFossy', 'DeathScream|PainGrunts'), i * 2, 1.4, rng(i).uniform(-1.5, .5), 110); return None if x is None else to_loud(fade(comp(x, -18, 3, .003, .08, 0), .002, .15), -16, .1, -2)
def voice_hurt(i): x = pick(series('MrFossy', 'PainGrunts'), i, .6, rng(i + 5).uniform(-1.5, 1), 110); return None if x is None else to_loud(fade(comp(x, -18, 3, .003, .08, 0), .002, .08), -17, .1, -2)
def own_death(i): x = pick(series('MrFossy', 'DeathScream'), i, 1.2, -1, 100); return None if x is None else fade(dense(reverb(stack((x, 0), (thump(170, 70, .4, .05), -3), (hurt(i), -3)), ir(1.1, 1.5, 5, 3500, 900, .02), -11), -14, .1, -1.5, 6), .001, .5)

# ---- killstreaks ---------------------------------------------------------------------------------
def uav(i):
    ping = lambda f, g: stereo(sine(f, 1.1) * decay(n_(1.1), .8, .002)) * db(g); sw = whoosh(3, 300, 2400, 1.4, 2.5, .6); y = mix((ping(1318, -4), 0), (ping(1318, -9), 0, .55), (ping(1976, -12), 0, .55), (stereo(sw), -13), (feedback.boom(120, 60, .7, 3), -9)); return to_loud(fade(reverb(y, ir(1.4, 1.8, 6, 5000, 1500, .03), -10), .001, .6), -16, .4, -2)
def mortar(i):
    """A shell coming down: a thin falling whistle with a flutter, louder all the way."""
    d = 1.7; n = n_(d); t = np.linspace(0, 1, n); f = (2350 - 90 * i) * (1 - .62 * t ** 1.4); y = np.sin(2 * np.pi * np.cumsum(f * (1 + .004 * np.sin(2 * np.pi * 19 * t * d))) / SR); a = sweep_filter(noise(d, i), f, 9) * 5 + sweep_filter(noise(d, i + 4), f * .5, 3) * 1.5; e = db(-30 + 30 * t ** .8); return fade(dense((y * .35 + a) * e, -13, .1, -1.5, 6), .02, .03)
def heli_loop(i):
    """Attack helicopter: blade slap at 11 per second over turbine whine and rotor wash. Exactly 22 beats, so it loops."""
    r = 11.0; L = 2.0; n = n_(L); t = np.arange(2 * n) / SR; ph = (t * r) % 1; b = (t * r).astype(int); lev = np.array([1, .86, .95, .82])[b % 4]; slap = np.exp(-ph / .16) * np.minimum(1, ph / .01) * lev; nz = np.tile(noise(L, 3), 2)
    y = bp(nz, 70, 420) * slap * 6 + bp(nz, 420, 2200) * np.exp(-ph / .07) * np.minimum(1, ph / .006) * lev * 2.4 + bp(np.tile(noise(L, 5), 2), 200, 1600) * (.35 + .25 * np.cos(2 * np.pi * r * t)) * 1.2; k = lambda f: round(f * L) / L
    for f, g in ((k(1480), .05), (k(2210), .03), (k(3725), .02), (k(740), .05)): y += np.sin(2 * np.pi * f * t + .4 * np.sin(2 * np.pi * k(3) * t)) * g
    y += np.sin(2 * np.pi * r * 8 * t) * slap * .5; return to_loud(y, -14, .4, -2)[n:]
def heli_gun(i): import guns; x = mono(guns.shape(dict(guns.SPEC['lmg'], semis=-4, len=.2, punch=(200, 78, .1, -2), loud=-9), i, .4)); return fade(dense(x, -9.5, .1, -1, 12), .0002, .15)
def nuke(i):
    """Civil-defence siren, two voices beating, winding up twice, with the ground starting to shake."""
    d = 10.0; n = n_(d); t = np.arange(n) / SR; f = 230 + 270 * np.clip(np.sin(np.pi * (t % 5) / 5) * 1.35, 0, 1); from music import saw; y = lp(saw(f, n) * .5 + saw(f * 1.2, n, .3) * .4, 2600); y = peak(y, 900, 5, 1.5) * np.minimum(1, t / .5); rum = bp(pink(d, 4, False, 1.6), 45, 220) * (t / d) ** 2 * 5; y = mix((stereo(y), -3), (stereo(rum), -3)); return to_loud(fade(reverb(y, ir(2.6, 3.2, 9, 3200, 700, .09, early=[(.21, -6, -.7), (.37, -8, .7)], smear=.02, edark=2000), -4), .05, 2.0), -14, .4, -1.5)

def nuke_blast(i):
    """Everything after the flash, in one piece, so that nothing can slip: silence, the ground growling louder, a breath without any sound, then the wave, 3.7 s after the light (Bomb.Arrives)."""
    A = 3.7; d = 11.5; t = np.arange(n_(d)) / SR; T = np.clip(t / (A - .12), 0, 1)
    before = stereo(bp(pink(d, 4, False, 1.4), 40, 190)) * ((T ** 3.2) * (.75 + .25 * np.sin(2 * np.pi * 7 * t + 2 * np.sin(5 * t))))[:, None] * 4 + bp(noise(d, 6, True), 180, 1400) * (np.clip((t - 2.5) / (A - 2.62), 0, 1) ** 4)[:, None] * .9; before = fade(cut(before, 0, A - .1), .8, .03); before = norm(before, -9)
    L = d - A; n = n_(L); u = np.arange(n) / SR; wob = lp(np.abs(noise(L, 31)), 5, 1); wob = wob / wob.mean(); wob2 = lp(np.abs(noise(L, 32)), 9, 1); wob2 = wob2 / wob2.mean(); R = lambda z, *p: env(z, list(p)); x = fs('256295'); body = None if x is None else R(comp(norm(speed(hp(cut(x, .45, 3.0), 60), .5), 0), -26, 4, .001, .15, 10), (0, 0), (.8, -4), (2.5, -20), (6, -60))
    low = stereo(R(bp(pink(L, 8, False, 1.0), 48, 330) * wob * 5, (0, 0), (.5, -1), (2.2, -7), (5, -20), (L, -48))); roar = R(np.column_stack([bp(noise(L, 9), 110, 2800) * wob2, bp(noise(L, 10), 110, 2800) * wob]) * 2.2, (0, -16), (.12, 0), (.7, -4), (2.4, -14), (5, -30), (L, -60)); rush = R(np.column_stack([bp(noise(L, 11), 900, 6000), bp(noise(L, 12), 900, 6000)]), (0, -20), (.10, 0), (.5, -7), (1.6, -24), (3, -60))
    rub = [pick(series('Sheyvan', 'Rubble|Debris'), k, 2.2, -3) for k in range(3)]; stones = pick(series('Sheyvan', 'Gravel Stone'), 5, 2.0, 0); crack_ = lambda k, s: hp(noise(s, k), 900) * decay(n_(s), s * .35) * 3
    y = stack((body, 0), (sat(thump(150, 34, 1.5, .11, 1.1), 2.4), -1), (sat(thump(240, 62, .8, .06, .6), 2.2), -2), (sat(thump(520, 150, .3, .02, .2), 2), -5), (crack_(1, .1), 4), (crack_(2, .35), -2, .01), (low, -5), (roar, -6), (rush, -3), (sat(thump(110, 40, 1.2, .1, .9), 2), -7, .62), (dust(4.5, 7, 300, 5200), -8, .2), (rub[0], -5, .28), (rub[1], -6, .75), (rub[2], -9, 1.5), (stones, -8, 1.0))
    w = reverb(stereo(y), ir(4.8, 5.2, 14, 3600, 600, .05, early=[(.34, -7, -.6), (.61, -9, .7), (1.15, -12, -.2)], smear=.04, edark=1400), -9); w = fade(dense(width(peak(cut(w, 0, L), 160, 2.5, .7), 1.25), -5.5, .1, -1.3, 12), .0002, 3.0); return stack((before, 0), (w, 0, A))

def build(out):
    J = [(f'impact/{s}/{i + 1:02d}.wav', impact, (s, i)) for s in ('concrete', 'metal', 'wood', 'dirt', 'sand', 'gravel', 'grass', 'plaster', 'brick', 'tile', 'glass', 'water', 'fabric', 'flesh') for i in range(6)]
    for c, f, n in (('impact/ricochet', ricochet, 6), ('impact/headshot', headshot, 5), ('impact/shell', shell, 8), ('bullet/whiz', whiz, 8), ('bullet/crack', crack, 5), ('explosion/near', blast_near, 5), ('explosion/far', blast_far, 4), ('explosion/flash', flashbang, 2), ('explosion/smoke', smoke_pop, 2),
        ('player/tinnitus', tinnitus, 1), ('grenade/pin', pin, 2), ('grenade/throw', throw, 3), ('grenade/bounce', bounce, 5), ('foot/gear', gear, 8), ('player/ads_in', ads, 4), ('player/scope_in', scope_in, 2), ('player/slide', slide, 3), ('player/jump', jump, 4), ('player/land', land, 4), ('player/mantle', mantle, 3), ('player/melee', melee, 4), ('player/melee_hit', melee_hit, 4),
        ('player/hurt', hurt, 4), ('player/heartbeat', heartbeat, 1), ('player/death', own_death, 3), ('voice/soldier_death', voice_death, 10), ('voice/soldier_hurt', voice_hurt, 10), ('streak/uav', uav, 1), ('streak/mortar_incoming', mortar, 3), ('streak/heli_loop', heli_loop, 1), ('streak/heli_gun', heli_gun, 4)): J += [(f'{c}/{i + 1:02d}.wav', f, (i,)) for i in range(n)]
    return J + [(f'impact/body/{i + 1:02d}.wav', impact, ('flesh', i + 6)) for i in range(6)] + [(f'player/ads_out/{i + 1:02d}.wav', ads, (i, True)) for i in range(4)] + [(f'impact/shell_shotgun/{i + 1:02d}.wav', shell, (i, True)) for i in range(5)] + [('streak/nuke_siren/01.ogg', nuke, (0,)), ('streak/nuke_blast/01.ogg', nuke_blast, (0,))]
