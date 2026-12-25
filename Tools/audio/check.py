"""Measures sounds because nobody here can listen.
  <venv python> Tools/audio/check.py                    every clip: silence, clipping, DC, late starts, loop seams; exit 1 on a fault
  <venv python> Tools/audio/check.py guns               loudness of all guns next to each other, also as a MacBook's speakers would play them
  <venv python> Tools/audio/check.py ambience           can each scattered sound be heard through its map's bed, at the levels the game plays them?
  <venv python> Tools/audio/check.py horde <dir>        what HouseSound recorded: does each warning of the White House stand out of a horde?
  <venv python> Tools/audio/check.py mix <dir>          the WAVs SoundCheck recorded, plus pictures in <dir>/mix_*.png"""
import sys, glob
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from dsp import *
CLIPS = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Audio', 'Clips')); from build import LOOP
def read(p): x, sr = sf.read(p, dtype='float64'); assert sr == SR, p; return x
def laptop(x):
    """Roughly what 14-inch MacBook Pro speakers give: nothing useful under 80 Hz, full level from about 130 Hz."""
    return hp(hp(x, 100, 2), 80, 2)
def octaves(x):
    m = mono(x); s = np.abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / SR); e = [s[(f >= a) & (f < b)].sum() for a, b in ((20, 80), (80, 250), (250, 1000), (1000, 4000), (4000, 20000))]; return [100 * v / max(1e-12, sum(e)) for v in e]
def seam(x):
    """Jump across the loop point compared with the biggest step inside the sound. Above 1 it clicks."""
    m = mono(x); d = np.abs(np.diff(m)); return abs(m[0] - m[-1]) / max(1e-9, d.max())
def clips():
    bad = 0; files = sorted(glob.glob(CLIPS + '/**/*.wav', recursive=True) + glob.glob(CLIPS + '/**/*.ogg', recursive=True)); size = sum(map(os.path.getsize, files)) / 1e6
    for p in files:
        x = read(p); n = p[len(CLIPS) + 1:]; pk = np.abs(x).max(); w = []; m = np.abs(x) if x.ndim == 1 else np.abs(x).max(1)
        if pk < .03: w.append(f'nearly silent {to_db(pk):.0f} dB')
        if (m > .9995).sum() > 3: w.append(f'clipped x{(m > .9995).sum()}')
        if abs(x.mean()) > .004: w.append(f'DC {x.mean():.3f}')
        if '/fire/' in n and np.argmax(m > pk * .3) > .005 * SR: w.append(f'transient at {np.argmax(m > pk * .3) / SR * 1000:.1f} ms')
        if n.startswith('ui/hit') and np.argmax(m > pk * .3) > .003 * SR: w.append('late')
        if LOOP.search(n) and seam(x) > 1.02: w.append(f'loop seam {seam(x):.1f}')
        if not LOOP.search(n) and m[-48:].max() > .02: w.append('ends abruptly')
        if w: bad += 1; print('FAULT', n, ', '.join(w))
    print(len(files), 'clips,', f'{size:.0f} MB,', bad, 'with faults'); return bad
def guns():
    print(f'{"weapon":10s} 100ms  400ms  laptop  loss | energy % <80  80-250  250-1k  1-4k  4k+')
    for d in sorted(glob.glob(CLIPS + '/weapon/*/fire')):
        X = [read(p) for p in sorted(glob.glob(d + '/*.wav'))]; a = np.mean([loud(x, .1) for x in X]); b = np.mean([loud(x) for x in X]); l = np.mean([loud(laptop(x), .1) for x in X]); o = np.mean([octaves(x) for x in X], 0); print(f'{d.split("/")[-2]:10s} {a:6.1f} {b:6.1f} {l:6.1f} {a - l:6.1f} |', ' '.join(f'{v:7.0f}' for v in o))
def ambience():
    """Each single sound against the bed it plays over, in third-octaves: how far the best band stands out (dB). Below about 3 it is lost."""
    import re; table = [l.split('#')[0].split() for l in open(os.path.join(CLIPS, '..', 'Cues.txt')) if l.strip() and l[0] != '#']
    def row(cue): return [r for r in table if re.fullmatch(re.escape(r[0]).replace(r'\*', '.*'), cue)][-1]
    edges = 100 * 2 ** (np.arange(0, 19) / 3); weak = 0
    def bands(x, win=.25):
        m = mono(x); w = n_(win); m = pad(m, max(len(m), w)); F = np.stack([np.abs(np.fft.rfft(m[a:a + w] * np.hanning(w))) ** 2 for a in range(0, len(m) - w + 1, w // 2)]); f = np.fft.rfftfreq(w, 1 / SR); return np.stack([F[:, (f >= a) & (f < b)].sum(1) for a, b in zip(edges[:-1], edges[1:])], 1)
    mid = np.sqrt(edges[:-1] * edges[1:]); roof = -6 - 10 * np.log10(1 + (mid / 1100) ** 4)   # what the engine does to far-off sounds under a roof
    for place in ('drydock', 'outpost', 'blackridge', 'highline', 'wh_state', 'wh_snow', 'wh_west', 'wh_east', 'wh_bunker', 'wh_tunnel', 'wh_upstairs', 'wh_1814'):
        base = [np.percentile(bands(read(f'{CLIPS}/amb/{place}{k}/01.ogg')) * 10 ** (float(row(f'amb/{place}{k}')[2]) / 10), 60, 0) for k in (('', '_in') if os.path.isdir(f'{CLIPS}/amb/{place}_in') else ('', '_on') if os.path.isdir(f'{CLIPS}/amb/{place}_on') else ('', ''))]
        for kind, away in (('far', 44), ('near', 9.5)):
            r = row(f'amb/{place}_{kind}'); g = float(r[2]) - 2.5 + 20 * .65 * min(0, np.log10(float(r[5]) / away)); out = []
            for p in sorted(glob.glob(f'{CLIPS}/amb/{place}_{kind}/*.*')):
                if p.endswith('.meta'): continue
                e = np.percentile(bands(read(p)), 90, 0) * 10 ** (g / 10); top = [10 * np.log10((e * (10 ** (roof / 10) if k and kind == 'far' and 'clear' not in r else 1) / base[k]).max()) for k in (0, 1)]; weak += max(top) < 3; out.append(f'{os.path.basename(p)[:2]}:{top[0]:+.0f}/{top[1]:+.0f}')
            print(f'{place + "_" + kind:16s}', ' '.join(out))
    print('outside/inside, dB.', weak, 'sounds are lost in both beds')
def horde(d):
    """Third-octaves, 0.1 s at a time. The horde sets a level in every band that it passes a quarter of the time; a warning counts as heard where it is 6 dB above that. Laptop speakers assumed."""
    edges = 200 * 2 ** (np.arange(0, 17) / 3); w = n_(.1)
    def bands(x): m = laptop(mono(x)); F = np.stack([np.abs(np.fft.rfft(m[a:a + w] * np.hanning(w))) ** 2 for a in range(0, len(m) - w + 1, w // 2)]); f = np.fft.rfftfreq(w, 1 / SR); return 10 * np.log10(np.stack([F[:, (f >= a) & (f < b)].sum(1) for a, b in zip(edges[:-1], edges[1:])], 1) + 1e-9)
    H = bands(read(d + '/horde.wav')); base = np.percentile(H, 75, 0); weak = []; print(f'{"warning":26s} loud  horde | best band   bands over 6 dB   share of its time clear   first clear after')
    for p in sorted(glob.glob(d + '/alone_*.wav')):
        x = read(p); B = bands(x) - base; best = B.max(1); clear = (B > 6).sum(1) >= 2; n = os.path.basename(p)[6:-4]; k = int(np.argmax(B.max(1))); late = np.argmax(clear) * .05 if clear.any() else 9; ok = n in ('quest_phone_ring', 'quest_right', 'quest_sigh') or n == 'wh_wave' and clear.any() or late <= .35 and clear.mean() >= .3 or late <= .1 and clear.sum() >= 4     # clear for a third of its time, or for a fifth of a second right at its start (what is thrown). The three named answer after the fight, not over it; the wave is a swell that stands out in its second half
        if not ok: weak.append(n)
        print(f'{n:26s} {loud(x):5.1f} {loud(read(d + "/horde.wav")):5.1f} | {best.max():+5.1f} dB at {np.sqrt(edges[:-1] * edges[1:])[int(np.argmax(B[k]))]:5.0f} Hz   {(B > 6).sum(1).max():2d}   {100 * clear.mean():4.0f} %   {late:.2f} s {"" if ok else "  WEAK"}')
    S = {os.path.basename(p)[5:-4]: loud(read(p), .1) for p in glob.glob(d + '/soft_*.wav')}; W = {k: loud(read(f'{d}/alone_{k}.wav'), .1) for k in ('wh_butler_warn', 'wh_gardener_warn', 'wh_general_warn', 'wh_roots_warn', 'wh_wailer_breath', 'wh_burster_fuse')}
    if S: far = min(W.values()) - max(S.values()); print('scares', ' '.join(f'{k} {v:.0f}' for k, v in sorted(S.items())), f'| the loudest is {far:.1f} dB below the softest warning', '' if far >= 5 else 'TOO LOUD'); weak += ['scares'] if far < 5 else []
    print('weak:', ' '.join(weak) or 'none'); return len(weak)
def mix_(d):
    import view; it = []
    for p in sorted(glob.glob(d + '/*.wav')):
        x = read(p); n = os.path.basename(p)[:-4]; m = np.abs(x).max(1); jump = np.abs(np.diff(x, axis=0)).max() if len(x) > 1 else 0; print(f'{n:22s} peak {to_db(m.max()):6.1f}  loud {loud(x, .1):6.1f} / {loud(x):6.1f}  laptop {loud(laptop(x), .1):6.1f}  L-R {loud(stereo(x[:, 0])) - loud(stereo(x[:, 1])):5.1f} dB  widest step {jump:.2f}'); it.append((n, x))
    for k in range(0, len(it), 20): view.sheet(it[k:k + 20], f'{d}/mix_{k // 20}.png', cols=5, w=380, h=190, wave=50)
if __name__ == '__main__':
    a = sys.argv[1:]
    if not a: sys.exit(1 if clips() else 0)
    sys.exit(1 if horde(a[1]) else 0) if a[0] == 'horde' else guns() if a[0] == 'guns' else ambience() if a[0] == 'ambience' else mix_(a[1])
