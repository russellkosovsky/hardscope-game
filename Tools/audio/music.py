"""Original music, composed and synthesised here. Loops are cut to whole bars and their reverb is folded over the seam, so they repeat without a join.
music/zombies is one piece in five stems; the game adds stems as the round rises (MusicPlayer.Intensity)."""
from dsp import *
from functools import lru_cache
def hz(n):
    """'C#3' -> Hz"""
    s = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}[n[0]] + (1 if '#' in n else -1 if 'b' in n[1:] else 0); return 440 * 2 ** ((s - 9 + 12 * (int(n[-1]) - 4)) / 12)
@lru_cache(None)
def hall(t=2.8): return ir(t, t * 1.2, 77, 6000, 1100, .025)
def saw(f, n, ph=0.0):
    """Band-limited enough: a polyBLEP saw. f may move."""
    f = np.broadcast_to(np.asarray(f, float), (n,)); dt = f / SR; p = (np.cumsum(dt) + ph) % 1; y = 2 * p - 1; a = p < dt; b = p > 1 - dt; t = p[a] / dt[a]; y[a] -= 2 * t - t * t - 1; t = (p[b] - 1) / dt[b]; y[b] -= t * t + 2 * t + 1; return y
def strings(notes, sec, bright=1500, att=.8, rel=1.2, seed=0, trem=0.0, voices=5):
    """A section: detuned saws with slow vibrato, soft edges, spread left to right."""
    n = n_(sec + rel); t = np.arange(n) / SR; r = rng(seed); y = np.zeros((n, 2))
    for k, note in enumerate(notes):
        f = hz(note) if isinstance(note, str) else note
        for v in range(voices):
            vib = 1 + .0035 * np.sin(2 * np.pi * r.uniform(4.6, 5.8) * t + r.uniform(0, 6)) * np.minimum(1, t / 1.5); y += pan(saw(f * 2 ** (r.normal(0, .07) / 12) * vib, n, r.random()), np.clip(((k / (len(notes) - 1) - .5) * .45 * (-1) ** seed if len(notes) > 1 else 0) + ((v + .5) / voices - .5) * .9 + r.normal(0, .1), -1, 1)) / voices
    e = np.minimum(1, t / att) ** 1.5 * np.clip((sec + rel - t) / rel, 0, 1) ** 1.5
    if trem: e = e * (.55 + .45 * np.abs(np.sin(np.pi * trem * t)))
    y = lp(lp(y, bright, 2), bright * 2.2, 1); y = peak(peak(y, 330, 2, 1), 900, -2, 1); return hp(y * e[:, None], 70) / np.sqrt(len(notes)) * .5
def stab(note, sec=.16, bright=2600, seed=0):
    f = hz(note); n = n_(sec + .12); t = np.arange(n) / SR; r = rng(seed); y = np.zeros((n, 2))
    for v in range(6): y += pan(saw(f * 2 ** (r.normal(0, .06) / 12), n, r.random()), r.uniform(-.7, .7))
    e = np.minimum(1, t / .006) * np.exp(-t / (sec * .55)); y = lp(y, bright) * e[:, None] * .22; return hp(y, 90) + stereo(bp(noise(sec + .12, seed), 1500, 5000)[:n] * np.exp(-t / .012) * .12)
def key(note, sec=3.5, vel=1.0, seed=0):
    """A felt piano: stiff-string partials and a soft hammer."""
    f = hz(note); n = n_(sec); t = np.arange(n) / SR; r = rng(seed); y = np.zeros(n)
    for k in range(1, 14):
        g = f * k * np.sqrt(1 + .0004 * k * k)
        if g > 9000: break
        y += np.sin(2 * np.pi * g * t + r.uniform(0, 6)) * (1 / k ** (1.5 - .35 * vel)) * 10 ** (-3 * t / (5.5 / k ** .65)) * (1 - .4 * (k % 7 == 0))
    y = y * np.minimum(1, t / .003) + bp(noise(sec, seed), 200, 1400) * np.exp(-t / .012) * .5; return pan(fade(y, 0, .4), np.clip((np.log2(f) - 8.3) * .3, -.6, .6)) * .3 * vel
def drum(size=1.0, seed=0, slap=.5):
    f = 78 / size; y = sat(thump(f * 2.3, f, 1.1 * size, .035, .75 * size), 1.6); m = modes(np.array([1.59, 2.14, 2.65, 3.6]) * f, np.array([.35, .28, .2, .12]) * size, [.4, .3, .22, .15], 1.1 * size, seed); s = bp(noise(.09, seed), 300, 3200) * decay(n_(.09), .05) * 2 * slap; return stereo(mix((y, 0), (m, -4), (s, -5)))
def metal(seed=0, f=310, sec=1.8): return stereo(modes(np.array([1, 1.41, 1.93, 2.47, 3.31, 4.13, 5.7]) * f, np.array([1.4, 1.1, .8, .7, .5, .35, .2]) * sec / 1.8, [1, .8, .7, .55, .4, .3, .2], sec, seed) * .25)
def tickh(seed=0, sec=.05): return pan(hp(noise(sec, seed), 7000) * decay(n_(sec), sec * .8) * .5, rng(seed).uniform(-.5, .5))
def swell(sec, lo, hi, seed=0): t = np.linspace(0, 1, n_(sec)); y = noise(sec, seed, True); y = np.column_stack([sweep_filter(y[:, c], lo * (hi / lo) ** t, 1.5) for c in (0, 1)]); return y * (t ** 2.5)[:, None] * 1.5
def bass(note, sec, seed=0): f = hz(note); n = n_(sec); t = np.arange(n) / SR; y = saw(f, n) * .5 + saw(f * 1.003, n, .4) * .5 + np.sin(2 * np.pi * f * t) * .5; y = sweep_filter(y, 180 + 700 * np.exp(-t / .07), 1.2, 'lp'); return stereo(sat(y * np.exp(-t / (sec * .8)) * np.minimum(1, t / .004), 1.8)) * .5

class Tape:
    def __init__(s, sec): s.n = n_(sec); s.x = np.zeros((s.n + n_(9), 2))
    def put(s, x, at, gain=0.0): a = n_(at); x = stereo(x)[:len(s.x) - a]; s.x[a:a + len(x)] += x * db(gain)
    def loop(s, wet=-9, t=2.8): y = mix((s.x, 0), (conv(s.x, hall(t)), wet)); return wrap(y, s.n)
    def once(s, wet=-9, t=2.8, tail=3.0): y = mix((s.x, 0), (conv(s.x, hall(t)), wet)); return fade(y[:s.n + n_(tail)], 0, tail)
def finish(x, target, loop=False):
    """Tilt towards laptop speakers and set the level. Loops are processed twice round, so the filters have settled at the seam."""
    n = len(x); x = np.concatenate([x, x]) if loop else x; x = shelf(hp(x, 40), 95, -6, False); x = shelf(x, 2500, 5); x = comp(x, -18, 2, .02, .2, 0); x = to_loud(x, target, 3.0, -1.5); return x[n:] if loop else x

def menu():
    """D minor, 75 bpm, sixteen bars: held strings, a low heartbeat, a few piano notes, drums that never quite arrive."""
    b = 60 / 75; bar = 4 * b; T = Tape(16 * bar); prog = [('D3', 'A3', 'F4', 'D2'), ('Bb2', 'F3', 'D4', 'Bb1'), ('G2', 'D3', 'Bb3', 'G1'), ('A2', 'E3', 'C#4', 'A1')] * 2; prog[5] = ('Bb2', 'F3', 'E4', 'Bb1'); prog[6] = ('G2', 'D3', 'A3', 'G1')
    for i, (a, c, d, lo) in enumerate(prog):
        at = i * 2 * bar; T.put(strings((a, c, d), 2 * bar - .3, 1100 + 350 * (i > 3), 1.1, 1.6, i), at, -5); T.put(strings((lo.replace('1', '2'),), 2 * bar - .2, 600, .7, 1.2, i + 20), at, -7)
        for k in range(16): T.put(bass(lo.replace('1', '2') if lo[0] in 'DGAB' else lo, .3, k), at + k * b / 2, -13 + (2.5 if k % 4 == 0 else 0) - (2 if k % 2 else 0))
        if i > 3: T.put(strings((d.replace('4', '5').replace('3', '4'),), 2 * bar - .5, 2300, 1.6, 1.5, i + 40, 0, 4), at, -13)
    for at, n, v in ((2, 'A4', .8), (3.5, 'D5', .9), (4, 'F5', 1), (10, 'F4', .8), (11.5, 'Bb4', .8), (12, 'D5', .9), (18, 'G4', .8), (19.5, 'A4', .8), (20, 'Bb4', .9), (26, 'E4', .8), (27, 'G4', .7), (28, 'C#5', .9), (34, 'A4', .9), (35.5, 'D5', 1), (36, 'A5', 1), (39, 'G5', .8), (42, 'F5', .9), (44, 'D5', .8), (50, 'G4', .9), (51.5, 'Bb4', .9), (52, 'D5', 1), (55, 'A4', .7), (58, 'E5', .9), (60, 'C#5', .9)): T.put(key(n, 3.5, v, int(at * 2)), at * b, -9)
    for i in range(16):
        T.put(drum(1.25, i, .35), i * bar, -9 + (3 if i % 4 == 0 else 0))
        if i >= 8: [T.put(drum(.8, i * 7 + k, .6), (i * 4 + x) * b, -14 + g) for k, (x, g) in enumerate(((1.5, 0), (2.5, -2), (3, 1), (3.5, -3)))]
        if i >= 4: [T.put(tickh(i * 16 + k), (i * 4 + k * .5) * b, -27 + (3 if k % 4 == 2 else 0)) for k in range(8)]
    T.put(swell(bar * 1.5, 300, 5000, 5), 6.5 * bar, -20); T.put(swell(bar * 1.5, 300, 6000, 6), 14.5 * bar, -18); return finish(T.loop(-8), -17, True)

def zombies(stem):
    """C sharp, 84 bpm, sixteen bars. Stems: drone, unease, pulse, drums, frenzy."""
    b = 60 / 84; bar = 4 * b; T = Tape(16 * bar); L = 16 * bar; t = np.arange(n_(L)) / SR; w = lambda k, p=0: np.sin(2 * np.pi * k * t / L + p)
    if stem == 0:
        k = lambda f: round(f * L) / L; t = np.arange(2 * n_(L)) / SR     # whole cycles in the loop; played twice, second time kept
        y = np.zeros((len(t), 2))
        for f, g, p in ((k(69.3), 1, 0), (k(69.65), 1, -.5), (k(68.9), 1, .5), (k(103.8), .5, .3), (k(138.6), .45, -.3), (k(146.8), .16, .6), (k(207.6), .1, -.7)): y += pan(saw(np.full(len(t), f), len(t)) * g, p)
        y = np.column_stack([sweep_filter(y[:, c], 330 + 190 * w(3, c) + 90 * w(7, 2 + c), 1.1, 'lp') for c in (0, 1)]); air = loopable(pink(L + 2, 3, True, 1.4), 2.0)[:n_(L)]; air = np.concatenate([air, air]); air = np.column_stack([sweep_filter(air[:, c], 480 + 260 * w(2, c * 2), 2.5) for c in (0, 1)]); T.put(y[n_(L):], 0, -10); T.put(air[n_(L):], 0, -2)
        for i in (0, 8): T.put(drum(1.6, i, .1), i * bar, -9)
        return finish(T.loop(-10, 3.6), -21, True)
    if stem == 1:
        for i in range(8):
            n = [('C#5', 'D5', 'G5'), ('C5', 'C#5', 'F#5'), ('G#4', 'A4', 'D5'), ('C#5', 'D5', 'G#5')][i % 4]; T.put(strings(n, 2 * bar - 1.5, 3000, 2.2, 2.2, i, 11, 4), i * 2 * bar + .5, -10)
            if i % 2: f0, f1 = hz('G5'), hz('G5') * 1.12; n2 = n_(bar * 1.4); g = np.linspace(0, 1, n2); T.put(pan(lp(saw(f0 * (f1 / f0) ** g, n2), 3500) * np.sin(np.pi * g) ** 2 * .2, -.6 + .3 * i), i * 2 * bar + bar, -7)
        for i, at in enumerate((3.5, 9, 13.25)): T.put(metal(i, 190 + 70 * i, 3)[::-1] * .8, at * bar, -13); T.put(metal(i + 4, 530, 2.5), (at + .9) * bar, -19)
        return finish(T.loop(-5, 3.8), -23, True)
    if stem == 2:
        for i in range(16):
            for k, n in enumerate(('C#2', 'C#2', 'C#2', 'D2', 'C#2', 'C#2', 'G2' if i % 4 == 3 else 'E2', 'D2')): T.put(bass(n, .32, k), (i * 4 + k * .5) * b, -3 + (2 if k % 4 == 0 else 0))
            for x, g in ((0, 0), (.33, -4)): T.put(drum(1.1, i, .1), (i * 4 + x) * b, -8 + g)
        return finish(T.loop(-14, 1.6), -20, True)
    if stem == 3:
        for i in range(16):
            for x, g, z in ((0, 0, 1.3), (1.5, -5, .8), (2, -3, 1), (2.75, -7, .7), (3.5, -4, .8)): T.put(drum(z, int(i * 9 + x * 4), .7), (i * 4 + x) * b, g - 4)
            if i % 4 == 3: [T.put(drum(.7, i + k, .8), (i * 4 + 3 + k * .25) * b, -10 + k * 1.5) for k in range(4)]
            if i % 2: T.put(metal(i, 240, 1.5), (i * 4 + 2) * b, -15)
            for k in range(16): T.put(tickh(i * 16 + k, .04), (i * 4 + k * .25) * b, -25 + (4 if k % 4 == 2 else 0))
        return finish(T.loop(-11, 2.0), -20, True)
    line = ['C#4', 'D4', 'C#4', 'G4', 'C#4', 'D4', 'E4', 'D4', 'C#4', 'C4', 'C#4', 'G#4', 'G4', 'E4', 'D4', 'C4']
    for i in range(16):
        for k in range(16): n = line[k]; n = n[:-1] + '5' if i % 4 == 3 and k % 4 == 3 else n; T.put(stab(n, .11, 2400 + 60 * i, k), (i * 4 + k * .25) * b, -7 + (3 if k % 4 == 0 else 0)); T.put(stab(line[k].replace('4', '3'), .11, 1500, k + 40), (i * 4 + k * .25) * b, -9)
        if i % 4 == 0:
            from feedback import braam
            T.put(braam(hz('C#2'), 3.6, i, 1400), i * bar, -9)
    return finish(T.loop(-12, 1.8), -20, True)

def brass(notes, sec, seed=0, bright=1900): return sum(strings((n,), sec, bright, .05, .5, seed + i, 0, 4)[:n_(sec + .5)] for i, n in enumerate(notes)) * 1.3
def victory(i):
    b = 60 / 96; T = Tape(14 * b)
    for at, ch, d in ((0, ('Bb2', 'F3', 'D4', 'Bb3'), 2.8), (3, ('C3', 'G3', 'E4', 'C4'), 1.9), (5, ('D3', 'A3', 'F#4', 'D4', 'A4'), 7)): T.put(brass(ch, d * b, int(at)), at * b, -3); T.put(strings([c[:-1] + str(int(c[-1]) + 1) for c in ch], d * b, 3200, .15, 1.6, int(at) + 9), at * b, -10)
    for x, g in ((0, 0), (.75, -5), (1.5, -4), (2, -3), (2.5, -5), (3, 0), (4, -3), (4.5, -3), (4.75, -4), (5, 2), (7, -5), (9, -6)): T.put(drum(1.1, int(x * 4), .7), x * b, g - 3)
    for at, n in ((5, 'D5'), (5.5, 'F#5'), (6, 'A5'), (7, 'D5')): T.put(key(n, 3, 1, int(at * 2)), at * b, -11)
    return finish(T.once(-9, 2.8, 3.0), -13)
def defeat(i):
    b = 60 / 66; T = Tape(9 * b)
    for at, ch, d in ((0, ('D3', 'A3', 'F4'), 1.9), (2, ('C3', 'G3', 'E4'), 1.9), (4, ('Bb2', 'F3', 'D4'), 1.9), (6, ('D2', 'A2', 'D3'), 3)): T.put(strings(ch, d * b, 1100, .25, 1.4, int(at)), at * b, -3); T.put(brass((ch[0],), d * b, int(at) + 5, 800), at * b, -9)
    for x, g in ((0, 0), (2, -2), (4, -2), (6, 1), (7.5, -9)): T.put(drum(1.4, int(x), .3), x * b, g - 3)
    for at, n in ((1, 'A4'), (3, 'G4'), (5, 'F4'), (6, 'D4')): T.put(key(n, 3.5, .8, int(at)), at * b, -10)
    return finish(T.once(-8, 3.2, 3.5), -14.5)

# ---- zombies stingers ----------------------------------------------------------------------------
def toll(f=98, sec=5.0, seed=0): return stereo(modes(np.array([.5, 1, 1.19, 1.5, 2, 2.51, 2.66, 3.01, 4.1]) * f * 2, np.array([4.5, 3.4, 2.6, 2.2, 1.8, 1.2, 1, .8, .5]) * sec / 5, [.6, 1, .75, .4, .6, .3, .25, .25, .15], sec, seed) * .3)
def round_start(i):
    T = Tape(5.5); T.put(drum(1.7, 1, .5), 0, 0); T.put(toll(92.5), 0, -2); T.put(toll(92.5, 4, 4), 1.7, -5); T.put(strings(('C#4', 'G4', 'C5'), 3.4, 1700, 1.6, 1.4, 3, 9), .3, -8); T.put(swell(1.6, 200, 3000, 2)[::-1], .02, -14); T.put(drum(1.4, 2, .3), 1.7, -6); return finish(T.once(-6, 3.4, 2.0), -14)
def round_end(i):
    T = Tape(4.5); [T.put(toll(f, 4.5, k), k * .55, -4 - k) for k, f in enumerate((146.8, 123.5, 92.5))]; T.put(strings(('C#4', 'E4', 'G#4'), 2.6, 1500, .9, 1.8, 6), .5, -9); T.put(drum(1.3, 3, .2), 1.1, -5); return finish(T.once(-6, 3.4, 2.0), -16)
def game_over(i):
    from feedback import braam
    T = Tape(9); [T.put(toll(f, 5, k), k * 1.5, -4) for k, f in enumerate((92.5, 87.3, 82.4, 69.3))]; [T.put(drum(1.7, k, .4), k * 1.5, -2) for k in range(4)]; T.put(braam(hz('C#2'), 4.5, 3, 900), 4.5, -4); T.put(strings(('C#3', 'E3', 'G3', 'C#4'), 7, 1200, 2, 2.2, 8, 7), .5, -7); return finish(T.once(-6, 3.8, 3.5), -14)
def hound_round(i):
    T = Tape(6); n = n_(4.2); g = np.linspace(0, 1, n); f = 220 * (1 + 1.1 * np.sin(np.pi * np.minimum(1, g * 1.15)) ** 1.4); how = sum(saw(f * 2 ** (d / 12), n, d) for d in (-.15, 0, .13, 7.05)) * .16; how = np.column_stack([sweep_filter(how, f * 2.6, 2.2), sweep_filter(how, f * 3.1, 2.2)]) * (np.sin(np.pi * g) ** .7)[:, None]
    T.put(how, .5, 0); [T.put(drum(1.5, k, .5), x, -3) for k, x in enumerate((0, .28, 1.6, 1.88, 3.2, 3.48))]; T.put(strings(('C#3', 'D3', 'G3'), 4.6, 1300, 1.2, 1.4, 4, 13), .3, -6); return finish(T.once(-5, 3.6, 2.0), -14)

def build(out):
    return [('music/menu/01.ogg', menu, ())] + [(f'music/zombies/{i + 1:02d}.ogg', zombies, (i,)) for i in range(5)] + [('music/victory/01.ogg', victory, (0,)), ('music/defeat/01.ogg', defeat, (0,)), ('zm/round_start/01.ogg', round_start, (0,)), ('zm/round_end/01.ogg', round_end, (0,)), ('zm/game_over/01.ogg', game_over, (0,)), ('zm/hound_round/01.ogg', hound_round, (0,))]
