"""Hands on guns, boots on ground, cloth and gear: cut from real recordings, cleaned, given a little weight and matched in loudness."""
import json
from dsp import *
USED = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sources.json')))
def series(author, rx):
    """Ids of fetched clips by one recordist whose title matches, in title order."""
    import re
    return [i for t, i in sorted((m['title'], i) for i, m in USED.items() if m['author'] == author and re.search(rx, m['title'], re.I) and have(i))]
def clean(x, lo=110, gate=-52):
    """Remove rumble and room: high-pass, then expand downwards below the gate."""
    x = norm(hp(x, lo, 4), 0); e = to_db(follow(x, .0005, .05)); g = np.minimum(0, (e - gate) * 1.5); return x * db(np.maximum(g, -40))
def piece(i, a=0.0, b=None, lo=110, st=0.0):
    x = fs(i)
    if x is None: return None
    y = clean(cut(x, a, (b - a) if b else len(x) / SR - a), lo); y = speed(y, 2 ** (st / 12)) if st else y; return fade(y, .001, .02)

# ---- weapon handling -----------------------------------------------------------------------------
def metal(i, a, b, target, st=0.0, thud=-9, lo=110, seed=1):
    """One mechanical moment: the recording, a short body thud under its loudest instant, a touch of room."""
    y = piece(i, a, b, lo, st)
    if y is None: return None
    at = int(np.argmax(follow(y, .001, .004))) / SR; y = peak(peak(y, 260, 3, .8), 3200, 2, .9); y = comp(y, -20, 3, .002, .06, 5); y = mix((norm(y, 0), 0), (thump(260, 120, .07, .014), thud, max(0, at - .003))); y = reverb(y, ir(.14, .2, seed, 6000, 2500, .003), -21); return fade(dense(y, target, .1, -1.5, 8), .0005, .03)
def join(*parts):
    """[(sound, dB, at seconds)] on one timeline: a whole reload for other people's guns and for bots."""
    p = [(x, g, t) for x, g, t in parts if x is not None]; return None if len(p) < len(parts) else mix(*p)

# ---- footsteps: heel and toe picked from long walks, plus a thump for weight ----------------------
STEP = {   # surface: (author, title, weight Hz, weight dB, treble dB)
 'concrete': ('EpicSoundEffects', 'Foot Step - Concrete', 150, -8, 0), 'gravel': ('Joao_Janz', 'Boots Gravel Footstep 1', 120, -12, 0), 'dirt': ('Joao_Janz', 'Boots Dirt Footstep 1', 115, -8, -2), 'wood': ('Joao_Janz', 'Wood Floor (Loud Rubber|Rubber|Classic) Shoe Footstep', 140, -7, 0),
 'sand': ('Joao_Janz', 'Boots Soft Gravel', 100, -11, -3), 'grass': ('Joao_Janz', 'Sneaker Shoes Forest Footstep', 105, -11, -1), 'metal': ('GiocoSound', 'Footstep Metal', 175, -8, 0), 'tile': ('DWOBoyle', 'Footsteps-Tile-(Run|\\d)', 150, -9, 1),
 'plaster': ('EpicSoundEffects', 'Foot Step - Concrete', 130, -7, -3), 'brick': ('EpicSoundEffects', 'Foot Step - Concrete', 145, -8, -1), 'glass': ('DWOBoyle', 'Footsteps-Tile-(Run|\\d)', 150, -11, 2), 'water': ('EpicSoundEffects', 'Foot Step - Concrete', 120, -9, -4), 'fabric': ('Joao_Janz', 'Wood Floor Soft|Sneaker Shoes', 110, -5, -9), 'flesh': ('Joao_Janz', 'Wood Floor Soft|Sneaker Shoes', 100, -4, -8)}
def shards(i):
    r = rng(i + 44); y = np.zeros(n_(.3))
    for _ in range(12): a = n_(r.uniform(0, .2)); k = modes(np.array([1, 1.37, 1.9]) * r.uniform(3200, 7000), [.03, .02, .015], [1, .6, .4], .05, int(r.integers(1e6))) * db(r.uniform(-18, -3)); y[a:a + len(k)] += k
    return norm(y, 0)
def step(surface, i, run):
    a, rx, f, wd, tr = STEP[surface]; ids = series(a, rx)
    if not ids: return None
    r = rng(i * 13 + run * 5 + len(surface)); x = fs(ids[(i * (2 if len(ids) > 12 else 1) + (1 if run else 0)) % len(ids)]); ev = events(x, .09, 14); a0, b0, _ = max(ev, key=lambda e: e[2]) if ev else (0, .35, 0); y = clean(cut(x, max(0, a0), min(b0 - a0 + .06, .42)), 90, -48); y = speed(y, 2 ** ((r.uniform(-.8, .8) - (1 if run else 0)) / 12)); y = shelf(y, 5000, tr + (1 if run else -1))
    at = max(0, int(np.argmax(follow(y, .002, .01))) / SR - .012); cutoff = max(0, at - .05); y = fade(y[n_(cutoff):], .004, .03); at -= cutoff
    y = mix((norm(y, 0), 0), (thump(f * 1.5, f * .75, .09 if run else .07, .018), wd + (3 if run else -2), at), (bp(noise(.05, i), 90, 420) * decay(n_(.05), .04) * 2, wd, at)); return fade(dense(y, -14 if run else -17, .1, -1.5, 10), .001, .04)

# ---- every weapon's hardware ----------------------------------------------------------------------
# (sources, pitch in semitones). A source is an id, or (id, from, to) seconds inside a long recording.
FMS = lambda rx: [i for i in series('FilmmakersManual', rx)]
AKR = '162535'
def hardware(w):
    rifle_out = [(AKR, 6.36, 6.74), '174062', '174061']; rifle_in = ['174057', (AKR, 6.93, 7.29), (AKR, .78, 1.29)]; pistol_out = [('171614', 0, .22), ('455921', 0, .5)]; pistol_in = [('171614', .22, .73), ('456195', 0, 1.0)]; back = FMS('Sliding Back'); fwd = FMS('Sliding Forward'); lm = FMS('M249'); uz = FMS('UZI.*Slide') + [('162430', 0, 1.2)]; ps = FMS('Semi Auto Pistol'); pump = ['171624', '171619'] + FMS('Shotgun - Cocking')
    rounds = [('508747', 5.04, 5.5), ('508747', 9.07, 9.62), ('508747', 13.31, 13.49)] + FMS('Ammo Loaded'); shells = [('508746', 9.42, 10.0), ('508746', 11.78, 12.3), ('508746', 13.85, 14.4), ('508746', 7.18, 7.7)]; wasr = [('171632', 0, .8), '543594', '543596', '543595', '543597']
    return dict(carbine=dict(magout=(rifle_out, 1), magin=(rifle_in, 1), bolt=(['174060', ('174059', .03, .95)], 0)), ak=dict(magout=(rifle_out, -1.5), magin=(rifle_in[1:] + rifle_in[:1], -1.5), bolt=(wasr, -1)),
        smg45=dict(magout=(rifle_out, 2.5), magin=(rifle_in, 2), bolt=(uz, -2)), smg9=dict(magout=(rifle_out[1:] + rifle_out[:1], 4), magin=(rifle_in, 4), bolt=(uz, 1.5)), longbow=dict(magout=(rifle_out, -2.5), magin=(rifle_in, -2), bolt=((back, fwd), -1.5), shell=(rounds, -1)), warden=dict(magout=(rifle_out, .5), magin=(rifle_in, 0), bolt=((back[::-1], fwd[::-1]), 1), shell=(rounds, 1), boltup=(FMS('Hammer Cock'), -1), boltback=(back[::-1], 1), tap=([(AKR, 6.93, 7.29), '174057'], -5), bolthome=(fwd[::-1], 1), boltdown=(FMS('Hammer Cock')[::-1], 2)),
        reaper=dict(magout=(rifle_out, -4.5), magin=(rifle_in, -4), bolt=(wasr + ['174060'], -4)), spx=dict(bolt=(pump, -.5), shell=(shells, 0)), sawnoff=dict(shell=(shells, -1.5), magout=(['171622'], -3), magin=(['171621'], -2)), lmg=dict(magout=(['171622'] + rifle_out, -4), magin=(['171621'] + rifle_in, -3.5), belt=(['630447', '401621'], 5)),
        p9=dict(magout=(pistol_out, 0), magin=(pistol_in, 0), bolt=(ps + ['171623'], 1)), r357=dict(magout=([('508744', 1.82, 2.28)], -1), magin=([('508744', 2.53, 3.2), ('508744', 3.42, 3.95)], -1), bolt=([('508744', 3.42, 3.95), ('508744', 4.08, 4.63)], -1.5), shell=([('508744', 6.19, 6.43), ('508744', 9.09, 9.2), ('508744', 12.68, 12.86)], 0)),
        gl6=dict(magout=([('508744', 1.82, 2.28)], -6), magin=([('508744', 3.42, 3.95)], -6), shell=(shells, -4)), inferno=dict(magout=(['171622'], -5), magin=(['171621'], -5), bolt=(['171700'], -2)), arc=dict(magout=(pistol_out, -2), magin=(pistol_in, -2), bolt=(['171700'], 2)), knife={}).get(w, {})
def take(src, st, dur, target, thud=-9, n=0, lead=None):
    """The strongest part of a source, cut on its first contact. lead = at most this long before the main clack, so it lands on the animation's moment."""
    if isinstance(src, tuple): x = piece(src[0], src[1], src[2], 130, st)
    else: x = piece(src, 0, None, 130, st)
    if x is None or np.abs(x).max() < 1e-4: return None
    m = follow(x, .0008, .03); on = np.nonzero(m > m.max() * .16)[0]; a = max(0, on[0] - 60); a = a if lead is None else max(a, int(np.argmax(m)) - n_(lead)); x = fade(x[a:][:n_(dur)], .003 if lead else .0008, .05); at = int(np.argmax(follow(x, .001, .004))) / SR; y = peak(peak(x, 260, 3, .8), 3000, 2, .9); y = comp(y, -20, 3, .002, .06, 5); y = mix((norm(y, 0), 0), (thump(250, 118, .07, .014), thud, max(0, at - .003)))
    return fade(dense(reverb(y, ir(.13, .18, 4 + n, 6000, 2500, .003), -22), target, .1, -1.5, 9), .0005, .04)
def usable(L): return [q for q in L if have(q[0] if isinstance(q, tuple) else q)]
# Steps of a reload that have a sound of their own (the Warden's bolt and tap, the new belt of the HMG-60 rattling up): length, loudness, thud under it, how long before the clack it may begin
STEPS = dict(belt=(.40, -24, -30, .12), boltup=(.15, -21, -16, .02), boltback=(.30, -18, -10, None), tap=(.22, -17.5, -1, .02), bolthome=(.32, -16.5, -6, .07), boltdown=(.18, -19.5, -12, .02))
def moment(w, m, i, target=-17):
    h = hardware(w).get(m)
    if h is None: return None
    L, st = h
    if m in STEPS: L = usable(L); dur, loud, thud, lead = STEPS[m]; return take(L[i % len(L)], st + (.6 if i >= len(L) else 0), dur, loud, thud, i, lead) if L else None
    if isinstance(L, tuple):   # bolt action: back, then home
        b, f = usable(L[0]), usable(L[1])
        if not b or not f: return None
        return mix((take(b[i % len(b)], st, .3, target - 1, -10), 0), (take(f[i % len(f)], st, .32, target, -7, lead=.07), 0, .25))
    L = usable(L); return take(L[i % len(L)], st + (.6 if i >= len(L) else 0), dict(magout=.42, magin=.45, bolt=.6, shell=.3).get(m, .5), target, lead=dict(magin=.07, shell=.08, bolt=.03 if w == 'r357' else .13).get(m)) if L else None
WEIGHT = dict(carbine=0, ak=-1, smg45=1, smg9=2, longbow=-2, warden=-1, reaper=-4, spx=-1.5, sawnoff=0, lmg=-4, p9=4, r357=3, gl6=-3, inferno=-4, arc=3, knife=6)
def cloth(i, dur, st=0):
    ids = series('Joao_Janz', 'Clothes'); return None if not ids else to_loud(fade(clean(cut(speed(fs(ids[i % len(ids)]), 2 ** (st / 12)), 0, dur), 180, -40), .02, .1), -26, .1, -6)
def draw(w, i, away=False):
    st = WEIGHT[w]; ids = usable(['171611', '171610', '171615'] if away else ['171613', '171612', '171616']); r = rng(i + len(w)); c = cloth(i + len(w), .4, -1)
    if not ids or c is None: return None
    h = take(ids[(i + len(w)) % len(ids)], st * .6, .45, -19, -9); rattle = fade(mix((bp(noise(.05, i), 1400, 5000) * decay(n_(.05), .02), -4), (modes(np.array([1, 1.6, 2.4, 3.3]) * 900 * 2 ** (st / 12), [.05, .04, .03, .02], [1, .7, .5, .3], .12, i, .02) * .4, 0)), 0, .02)
    return to_loud(fade(mix((stereo(c), 3), (h, 0, .03), (rattle, -13, .22 + r.uniform(0, .05))), .002, .06), -18, .1, -2)
def dry(w, i):
    L = usable(FMS('Dry Fir')); 
    return take(L[(i + len(w) * 2) % len(L)], WEIGHT[w] * .5, .16, -19, -8) if L else None
def breech(w, i):
    """Break-open and belt guns fire 'bolt' twice in one reload: 01 opens (latch, hinge, hollow), 02 closes (one solid clap)."""
    st = WEIGHT[w] - 2; ham = usable(FMS('Hammer Cock')); lids = usable(['171622', '171621']); lm = usable(FMS('M249') + ['171632']); clap = usable(['171631', ('508746', 15.73, 16.3), '174060'])
    if not ham or not lids or not clap or not lm: return None
    if w == 'lmg': return mix((take(lm[i % len(lm)], -2.5, .6, -17), 0)) if i == 0 else fade(dense(mix((take(lids[0], -4, .4, -17), 0), (take(clap[0], -4, .35, -16, -4, lead=.02), 1, .16), (thump(190, 82, .14, .02), -7, .17)), -16, .1, -1.5, 6), .0005, .05)
    if i == 0: return fade(dense(mix((take(ham[0], st + 2, .15, -18), 0), (take(lids[0], st, .4, -18, -5), -1, .07), (np.zeros(10), 0)), -17.5, .1, -1.5, 6), .0005, .05)
    return fade(dense(mix((take(clap[i % len(clap)], st, .3, -16, -3), 0), (thump(230, 96, .12, .016), -5, .004), (take(ham[1 % len(ham)], st + 1, .12, -20), -4, .03)), -15.5, .1, -1.2, 6), .0003, .05)
def pin(i, release=False):
    """The small part of a throw: the ring sliding free, or the lever springing away. The big pin sound is grenade/pin."""
    from world import metalring, chips, tick
    return to_loud(fade(mix((metalring(2700 if release else 3600, i, .18), 0), (tick(1800 if release else 4400, .012, i), -3), (chips(.12, i + 5, 3, 2500, 6000), -9, .02)), .0005, .05), -20, .1, -4)
def reload(w, empty):
    """The whole job on one track, for soldiers seen from outside."""
    g = lambda m, i=0: moment(w, m, i, -16); c = cloth(len(w), .5, -2); P = [(c, 4, 0)]
    if w in ('sawnoff', 'gl6'): P += [(breech(w, 0), 0, .2), (g('shell', 0), 0, .9), (g('shell', 1), 0, 1.35), (breech(w, 1), 0, 2.0)]
    elif w == 'warden': P += [(g(m), 0, max(0, s * (1.3 if empty else 1) - .05)) for m, s in dict(boltup=.31, boltback=.43, magout=.78, magin=1.67, tap=1.92, bolthome=2.14, boltdown=2.23).items()]
    elif w in ('spx', 'r357'): P += [(g('magout'), -2, .1)] if g('magout') is not None else []; P += [(g('shell', k), 0, .5 + k * .48) for k in range(3)] + [(g('bolt'), 0, 2.05)]
    else: P += [(g('magout'), 0, .25), (cloth(3, .5), 2, .7), (g('magin'), 0, 1.25)] + ([(g('bolt'), 0, 1.95)] if empty else [])
    P = [p for p in P if p[0] is not None]; return to_loud(mix(*P), -17, .1, -1.5) if len(P) > 1 else None

def build(out):
    J = []
    for w in WEIGHT:
        J += [(f'weapon/{w}/{m}/{i + 1:02d}.wav', moment, (w, m, i)) for m in hardware(w) for i in range(4 if m == 'shell' or (m == 'bolt' and w in ('longbow', 'warden', 'spx')) else 2)]
        J += [(f'weapon/{w}/draw/{i + 1:02d}.wav', draw, (w, i)) for i in range(2)] + [(f'weapon/{w}/holster/{i + 1:02d}.wav', draw, (w, i, True)) for i in range(2)]
        if w != 'knife': J += [(f'weapon/{w}/dry/{i + 1:02d}.wav', dry, (w, i)) for i in range(2)] + [(f'weapon/{w}/reload/01.wav', reload, (w, False)), (f'weapon/{w}/reload_empty/01.wav', reload, (w, True))]
    J += [(f'weapon/{w}/bolt/{i + 1:02d}.wav', breech, (w, i)) for w in ('sawnoff', 'gl6', 'lmg') for i in range(2)] + [(f'weapon/any/{m}/{i + 1:02d}.wav', pin, (i, m == 'release')) for m in ('pin', 'release') for i in range(2)]
    J += [(f'weapon/any/{m}/01.wav', moment, ('carbine', m, 1)) for m in ('magout', 'magin', 'bolt')] + [('weapon/any/shell/01.wav', moment, ('spx', 'shell', 1)), ('weapon/any/dry/01.wav', dry, ('carbine', 1)), ('weapon/any/draw/01.wav', draw, ('carbine', 1)), ('weapon/any/holster/01.wav', draw, ('carbine', 1, True)), ('weapon/any/reload/01.wav', reload, ('carbine', False)), ('weapon/any/reload_empty/01.wav', reload, ('carbine', True))]
    return J + [(f'foot/{s}/{"run" if run else "walk"}/{i + 1:02d}.wav', step, (s, i, run)) for s in STEP for run in (0, 1) for i in range(8)]
