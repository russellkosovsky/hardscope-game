"""Panes that break: cracks running, a pane of safety glass going white, a window coming down, dice raining, pieces landing. From recordings of breaking glass (MysteryPancake CC BY 4.0, others CC0), layered so that each part of the
event has its own sound: what cracks is dry and near, what falls is bright and spread out in time."""
from dsp import *
from world import pick, stack, chips, tick, FM
from foley import series
SMASH = series('MysteryPancake', 'Glass Smash'); HIT = FM('Glass'); WALK = ['557154', '594542', '164457']; FALL = ['590126', '232176', '529301']
def grains(ids, sec, n, seed, front=1.6, lo=1200, size=(.05, .18)):
    """Many small pieces of recordings, thick at first and then fewer: glass still falling."""
    r = rng(seed); y = np.zeros(n_(sec)); src = [hp(fs(k), lo, 2) for k in ids if have(k)]
    for _ in range(n):
        x = src[int(r.integers(len(src)))]; d = n_(r.uniform(*size)); m = follow(x, .001, .02); a = int(r.integers(max(1, len(x) - d))); a = a + int(np.argmax(m[a:a + d * 3])) - n_(.004); a = max(0, min(a, len(x) - d)); g = norm(x[a:a + d], 0); g = speed(g, 2 ** (r.uniform(-3, 6) / 12)); g = fade(g, .001, len(g) / SR * .7)
        at = n_(r.uniform(0, 1) ** front * (sec - .25)); g = g[:len(y) - at] * db(r.uniform(-18, 0) - 10 * at / len(y)); y[at:at + len(g)] += g
    return y
def running(sec, seed, n=26):
    """Cracks on their way: a burst of dry clicks that gets thinner."""
    r = rng(seed); y = np.zeros(n_(sec))
    for _ in range(n): a = n_(r.uniform(0, 1) ** 2.2 * sec * .85); k = tick(r.uniform(2600, 9000), r.uniform(.003, .010), int(r.integers(1e6))) * db(r.uniform(-14, 0)); k = k[:len(y) - a]; y[a:a + len(k)] += k
    return y
def crack(i): st = rng(i + 5).uniform(-2, 2); y = stack((pick(HIT, i, .35, st + 3, 500), -3), (running(.4, i + 11), -2, .004), (pick(SMASH, i * 3 + 1, .3, 5, 1800), -13, .02)); return fade(dense(hp(y, 260), -17, .08, -2, 8), .0002, .1)
def craze(i): y = stack((pick(HIT, i + 2, .4, -3, 200), 0), (running(.55, i + 31, 90), -1, .002), (thump(340, 170, .09, .015), -9), (grains(WALK, .7, 34, i + 3, 1.8, 1500), -7, .02)); return fade(dense(hp(y, 130), -14, .1, -1.4, 9), .0002, .2)
def burst(i):
    r = rng(i + 70); y = stack((pick(SMASH, i, 2.0, r.uniform(-4, -1), 120), 0), (pick(SMASH, i + 4, 1.8, r.uniform(-1, 2), 200), -4, .06 + .03 * (i % 3)), (pick(FALL, i + 1, 1.4, r.uniform(-2, 1), 150), -5, .03), (running(.3, i + 51, 40), -5), (thump(210, 90, .14, .02), -7), (grains(SMASH, 1.7, 40, i + 9), -9, .12)); return fade(dense(hp(y, 90), -13, .1, -1.2, 9), .0003, .5)
def rain(i): y = stack((grains(SMASH + WALK, 2.1, 330, i + 21, 1.35, 1700, (.03, .11)), 0), (chips(2.0, i + 4, 90, 3500, 11000), -9, .03), (pick(SMASH, i + 6, 1.2, 1, 500), -9, .05), (pick(FALL, i, 1.2, 2, 700), -11, .16)); return fade(dense(hp(y, 320), -15, .1, -1.4, 9), .004, .7)
def fall(i): y = stack((grains(SMASH + FALL, 1.5, 60, i + 41, 1.9, 900), 0), (pick(FALL, i, .9, 1.5, 300), -4, .01), (chips(1.3, i + 8, 30, 2800, 9000), -10, .04)); return fade(dense(hp(y, 220), -16, .1, -1.6, 9), .001, .5)
def build(out): return [(f'glass/{n}/{i + 1:02d}.wav', f, (i,)) for n, f, k in (('crack', crack, 5), ('craze', craze, 4), ('burst', burst, 5), ('rain', rain, 4), ('fall', fall, 5)) for i in range(k)]
