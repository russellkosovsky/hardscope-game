"""Hit markers, kills, medals and menu sounds, all synthesised. They live between 1.5 and 7 kHz, where gunfire leaves room, and are over before the next shot."""
from dsp import *
def room(x, wet=-20, t=.18, seed=3): return reverb(x, ir(t, t * 1.4, seed, 9000, 3000, .004), wet)
def bar(f, sec, t60, seed=0, bright=1.0): return modes(np.array([1, 2.756, 5.404, 8.933]) * f, np.array([1, .55, .3, .18]) * t60, np.array([1, .5 * bright, .28 * bright, .15 * bright]), sec, seed)
def tick(f, sec=.03, seed=0, hard=1.0): return mix((bp(noise(sec, seed), f * .7, min(f * 2.4, 16000)) * decay(n_(sec), .012) * 2, 0), (sine(f, sec) * decay(n_(sec), .02), -4 * hard))

def hit(i):
    f = 2350 * 2 ** ((i - 1.5) * .35 / 12); a = tick(f, .022, i); b = sine(f * 1.5, .06) * decay(n_(.06), .045); c = sine(f * .5, .05) * decay(n_(.05), .03)
    return to_loud(fade(sat(mix((a, 0), (b, -7, .001), (c, -8), (tick(4700, .016, i + 9), -3)), 1.8), 0, .012), -12.5, .1, -1)
def head(i):
    """The one everybody listens for: a glassy ding on top of a hard tick."""
    f = 2093 * 2 ** ((i - 1) * .2 / 12); d = modes(np.array([1, 1.506, 2.0, 2.76, 4.07]) * f, [.42, .34, .26, .16, .1], [1, .62, .5, .4, .25], .46, i); a = tick(4200, .018, i, .5); k = thump(420, 210, .05, .01)
    y = mix((d, -5), (a, 0), (k, -7)); return to_loud(room(fade(sat(y, 1.5), 0, .1), -19), -11.5, .1, -1.5)
def kill(i):
    """Heavier and lower than a hit: knock, crunch, and a short fall of a fourth."""
    r = rng(i); k = sat(thump(330, 118, .16, .025, .13), 2.4); c = bp(noise(.05, i), 900, 4200) * decay(n_(.05), .035) * 1.6; a = tick(1750, .03, i); lo = sine(np.concatenate([np.full(n_(.045), 1568.), np.full(n_(.12), 1174.7)])); lo *= np.concatenate([decay(n_(.045), .12), decay(n_(.12), .1)])
    y = mix((k, -1), (c, -2), (a, 0), (tick(3600, .024, i + 4, .6), 2), (lo, -5, .004)); return to_loud(room(fade(sat(y, 1.7), 0, .04), -22), -10, .1, -.8)
def medal(i):
    """Struck steel, a fifth apart, over a soft knock. Pitch steps up per variant; the HUD stacks them."""
    b = 784 * 2 ** ([0, 2, 4][i % 3] / 12); a = bar(b, .9, .55, i, .7); c = bar(b * 1.5, .9, .8, i + 5, .8); k = thump(240, 120, .09, .02); air = hp(noise(.35, i), 6000) * decay(n_(.35), .2, .02)
    y = mix((a, -4), (c, -3, .075), (k, -5), (tick(3400, .015, i), -10), (tick(3900, .015, i + 3), -10, .075), (air, -22, .07)); return to_loud(fade(room(stereo(y), -15, .6), .0003, .3), -15, .4, -2)

def hover(i): return to_loud(fade(tick(3100 + 120 * i, .02, i), 0, .008), -30, .1, -6)
def click(i): return to_loud(hp(fade(mix((tick(1900, .025, i), 0), (thump(300, 170, .04, .01), -4)), 0, .01), 60), -20, .1, -3)
def back(i): return to_loud(hp(fade(mix((tick(1300, .03, i), 0), (thump(230, 120, .05, .012), -3)), 0, .01), 60), -21, .1, -3)
def confirm(i): return to_loud(fade(room(mix((bar(659, .4, .3), -3), (bar(988, .4, .4, 2), -3, .07), (thump(260, 130, .06, .015), -3)), -16, .35), 0, .1), -18, .4, -3)
def deny(i): return to_loud(fade(lp(sat(mix((sine(196, .09) * decay(n_(.09), .2), 0), (sine(185, .13) * decay(n_(.13), .2), 0, .11)), 3), 2600), .002, .02), -19, .4, -4)
def countdown(i): return to_loud(fade(room(mix((sine(880, .14) * decay(n_(.14), .22, .001), 0), (sine(1760, .14) * decay(n_(.14), .1, .001), -9), (thump(220, 110, .07, .02), -3)), -18), 0, .03), -17, .1, -3)
def streak(i):
    """A reward is ready: three rising steel notes with a radio-like edge."""
    y = mix(*[(bar(f, .8, .5, k, .9), -4, k * .085) for k, f in enumerate((587.3, 784, 1174.7))], (thump(200, 96, .16, .03), -2), (tick(4000, .02, 2), -10)); return to_loud(fade(room(stereo(sat(y, 1.3)), -14, .7), 0, .3), -15, .4, -2)

def boom(f0, f1, sec, seed): return sat(mix((thump(f0, f1, sec, sec * .08, sec * .8), 0), (thump(f0 * 2, f1 * 2, sec * .5, sec * .05, sec * .35), -5), (bp(noise(sec * .5, seed), 90, 900) * decay(n_(sec * .5), sec * .22) * 2, -4)), 1.8)
def braam(root, sec, seed=0, bright=1500):
    """Low brass-like swell: detuned saws, opening filter."""
    t = np.arange(n_(sec)) / SR; r = rng(seed); y = np.zeros((len(t), 2))
    for f, g in ((root, 1), (root * 2, .7), (root * 1.5, .45), (root * 3, .25)):
        for d in (-.12, -.05, .04, .11): ph = (t * f * 2 ** (d / 12) + r.random()) % 1; y += pan((2 * ph - 1) * g, d * 7)
    e = np.minimum(1, t / .05) * np.minimum(1, (sec - t) / (sec * .6)); y = np.column_stack([sweep_filter(y[:, c], 200 + bright * np.exp(-((t - .25) / .5) ** 2) + 200, .9, 'lp') for c in (0, 1)]); return norm(y * e[:, None], 0)
def match_start(i): y = mix((boom(150, 62, 1.1, 1), 0), (braam(73.4, 1.8, 4), -4), (bar(587, 1.4, 1.1, 3, .6), -12, .02)); return to_loud(fade(reverb(y, ir(1.6, 2.0, 8, 5000, 900, .02), -13), 0, .8), -13, .4, -1)
def flag(i, good=True):
    f = (523.3, 659.3, 784) if good else (466.2, 392, 311.1); y = mix(*[(bar(x, .9, .6, k, .6), -4, k * .12) for k, x in enumerate(f)], (thump(170, 80, .2, .03), -3)); return to_loud(fade(room(stereo(y), -14, .7), 0, .3), -17, .4, -3)
def capture_tick(i): return to_loud(fade(mix((bar(1046 * (1 + .0 * i), .1, .06), 0), (tick(2500, .015, i), -6)), 0, .02), -24, .1, -6)

def build(out):
    J = [('ui/hit', hit, 4), ('ui/hit_head', head, 3), ('ui/kill', kill, 3), ('ui/medal', medal, 3), ('ui/hover', hover, 3), ('ui/click', click, 2), ('ui/back', back, 1), ('ui/confirm', confirm, 1), ('ui/deny', deny, 1), ('ui/countdown', countdown, 1), ('ui/match_start', match_start, 1), ('ui/streak', streak, 1), ('mode/capture_tick', capture_tick, 1), ('mode/flag_taken', flag, 1)]
    return [(f'{c}/{i + 1:02d}.wav', f, (i,)) for c, f, n in J for i in range(n)] + [('mode/flag_lost/01.wav', flag, (0, False))]
