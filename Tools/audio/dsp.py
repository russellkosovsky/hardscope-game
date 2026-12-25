"""Small audio toolkit for the sound build: load, filter, shape, layer, measure, write. Everything is float64 at 48 kHz, shape (n,) or (n, 2)."""
import os, numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, sosfiltfilt, resample_poly, fftconvolve, lfilter
from scipy.ndimage import maximum_filter1d, uniform_filter1d
from fractions import Fraction
SR = 48000
import sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from where import RAW
_cache = {}

def n_(sec): return int(round(sec * SR))
def db(x): return 10 ** (np.asarray(x, float) / 20)
def to_db(x): return 20 * np.log10(np.maximum(np.abs(x), 1e-9))

def load(path, mono=False):
    p = path if os.path.isabs(path) else os.path.join(RAW, path)
    if p not in _cache:
        x, sr = sf.read(p, always_2d=True, dtype='float64')
        if sr != SR: f = Fraction(SR, sr); x = resample_poly(x, f.numerator, f.denominator, axis=0)
        _cache[p] = x - x.mean(0)
    x = _cache[p]
    if mono or x.shape[1] == 1: return x.mean(1).copy()
    return x[:, :2].copy()

def mono(x): return x if x.ndim == 1 else x.mean(1)
def stereo(x): return x if x.ndim == 2 else np.column_stack([x, x])
def cut(x, start, dur): a = max(0, n_(start)); y = x[a:a + n_(dur)]; return pad(y, n_(dur))
def pad(x, n):
    if len(x) >= n: return x[:n].copy()
    return np.concatenate([x, np.zeros((n - len(x),) + x.shape[1:])])

# ---- filters -------------------------------------------------------------------------------------
def _sos(kind, f, order): return butter(order, np.minimum(np.asarray(f, float), SR * 0.49), kind, fs=SR, output='sos')
def hp(x, f, order=2): return sosfilt(_sos('highpass', f, order), x, axis=0)
def lp(x, f, order=2): return sosfilt(_sos('lowpass', f, order), x, axis=0)
def bp(x, lo, hi, order=2): return sosfilt(_sos('bandpass', [lo, hi], order), x, axis=0)
def zlp(x, f, order=2): return sosfiltfilt(_sos('lowpass', f, order), x, axis=0)
def zhp(x, f, order=2): return sosfiltfilt(_sos('highpass', f, order), x, axis=0)
def _biquad(b, a, x): return lfilter(np.array(b) / a[0], np.array(a) / a[0], x, axis=0)
def peak(x, f, gain, q=1.0):
    A = 10 ** (gain / 40); w = 2 * np.pi * f / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
    return _biquad([1 + al * A, -2 * c, 1 - al * A], [1 + al / A, -2 * c, 1 - al / A], x)
def shelf(x, f, gain, high=True, s=0.8):
    A = 10 ** (gain / 40); w = 2 * np.pi * f / SR; c = np.cos(w); al = np.sin(w) / 2 * np.sqrt((A + 1 / A) * (1 / s - 1) + 2); r = 2 * np.sqrt(A) * al; k = 1 if high else -1
    b = [A * ((A + 1) + k * (A - 1) * c + r), -2 * k * A * ((A - 1) + k * (A + 1) * c), A * ((A + 1) + k * (A - 1) * c - r)]
    a = [(A + 1) - k * (A - 1) * c + r, 2 * k * ((A - 1) - k * (A + 1) * c), (A + 1) - k * (A - 1) * c - r]
    return _biquad(b, a, x)
def sweep_filter(x, f, q=1.0, kind='bp'):
    """State-variable filter whose cutoff follows the array f (Hz). For whooshes, wah-like growls, moving wind."""
    f = np.broadcast_to(np.asarray(f, float), (len(x),)); g = np.tan(np.pi * np.minimum(f, SR * 0.45) / SR); k = 1 / np.broadcast_to(np.asarray(q, float), (len(x),))
    def run(s):
        out = np.empty(len(s)); a = b = 0.0; sl = s.tolist(); gl = g.tolist(); kl = k.tolist()
        for i in range(len(sl)):
            G = gl[i]; K = kl[i]; d = 1 / (1 + G * (G + K)); v1 = d * (a + G * (sl[i] - b)); v2 = b + G * v1; a = 2 * v1 - a; b = 2 * v2 - b
            out[i] = v1 * K if kind == 'bp' else v2 if kind == 'lp' else sl[i] - K * v1 - v2
        return out
    return run(x) if x.ndim == 1 else np.column_stack([run(x[:, c]) for c in range(x.shape[1])])

# ---- shaping -------------------------------------------------------------------------------------
def fade(x, fin=0.0, fout=0.0):
    y = x.copy(); a = n_(fin); b = n_(fout)
    if a: w = np.sin(np.linspace(0, np.pi / 2, a)) ** 2; y[:a] *= w if y.ndim == 1 else w[:, None]
    if b: b = min(b, len(y)); w = np.cos(np.linspace(0, np.pi / 2, b)) ** 2; y[-b:] *= w if y.ndim == 1 else w[:, None]
    return y
def env(x, pts):
    """Multiply by a dB envelope given as [(seconds, dB), ...]."""
    t = np.arange(len(x)) / SR; e = db(np.interp(t, [p[0] for p in pts], [p[1] for p in pts])); return x * (e if x.ndim == 1 else e[:, None])
def decay(n, t60, attack=0.0):
    t = np.arange(n) / SR; e = 10 ** (-3 * t / t60)
    if attack: e *= np.minimum(1, t / attack)
    return e
def sat(x, drive=1.0, bias=0.0):
    """Soft clip. drive in linear gain; output peaks stay near 1."""
    y = np.tanh(x * drive + bias) - np.tanh(bias); return y / np.tanh(drive)
def follow(x, attack, release):
    m = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); a = np.exp(-1 / (attack * SR)); r = np.exp(-1 / (release * SR)); out = np.empty(len(m)); s = 0.0
    for i, v in enumerate(m.tolist()): c = a if v > s else r; s = c * s + (1 - c) * v; out[i] = s
    return out
def comp(x, thresh, ratio, attack=0.001, release=0.06, makeup=0.0, knee=6.0):
    e = to_db(follow(x, attack, release)); o = e - thresh; g = np.where(o <= -knee / 2, 0, np.where(o >= knee / 2, o, (o + knee / 2) ** 2 / (2 * knee))) * (1 / ratio - 1); g = db(g + makeup); return x * (g if x.ndim == 1 else g[:, None])
def limit(x, ceiling=-1.0, look=0.0015, release=0.05):
    """Look-ahead peak limiter: transparent gain dips, never exceeds the ceiling."""
    c = db(ceiling); m = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); k = max(3, n_(look) | 1); need = np.minimum(1, c / np.maximum(m, 1e-9)); g = -maximum_filter1d(-need, k)
    r = np.exp(-1 / (release * SR)); out = np.empty(len(g)); s = 1.0
    for i, v in enumerate(g.tolist()): s = v if v < s else r * s + (1 - r) * v; out[i] = s
    out = np.minimum(uniform_filter1d(out, k), 1); y = x * (out if x.ndim == 1 else out[:, None]); return np.clip(y, -c, c)
def norm(x, peak_db=-1.0): return x * (db(peak_db) / max(1e-9, np.abs(x).max()))
def mix(*layers):
    """mix((x, gain_db, at_seconds), ...) -> longest. Stereo if any layer is."""
    st = any(l[0].ndim == 2 for l in layers); n = max(len(l[0]) + n_(l[2] if len(l) > 2 else 0) for l in layers); out = np.zeros((n, 2) if st else n)
    for l in layers: x = stereo(l[0]) if st else l[0]; a = n_(l[2] if len(l) > 2 else 0); out[a:a + len(x)] += x * db(l[1])
    return out
def width(x, w):
    """Mid/side width: 0 mono, 1 as is, above 1 wider."""
    x = stereo(x); m = x.mean(1); s = (x[:, 0] - x[:, 1]) / 2 * w; return np.column_stack([m + s, m - s])
def pan(x, p): x = mono(x); a = (p + 1) * np.pi / 4; return np.column_stack([x * np.cos(a), x * np.sin(a)]) * np.sqrt(2)
def speed(x, r):
    """Varispeed: r > 1 is faster and higher."""
    if abs(r - 1) < 1e-4: return x.copy()
    n = int(len(x) / r); t = np.arange(n) * r; lo = lp(x, SR * 0.45 / r, 6) if r > 1.02 else x; i = np.arange(len(x))
    from scipy.interpolate import CubicSpline
    return CubicSpline(i, lo, axis=0)(np.minimum(t, len(x) - 1))
def stretch(x, r, win=0.06, seed=0):
    """Change length by r without changing pitch (overlap-add with best-match search)."""
    X = stereo(x); m = X.mean(1); w = n_(win) // 2 * 2; h = w // 2; s = n_(0.012); n = int(len(X) * r); out = np.zeros((n + w, 2)); W = np.hanning(w + 1)[:-1][:, None]; pos = 0; prev = 0
    for o in range(0, n, h):
        want = int(o / r)
        if o:
            ref = m[prev + h:prev + h + h]; lo = max(0, want - s); hi = min(len(m) - w, want + s)
            if hi > lo and len(ref) == h: c = np.correlate(m[lo:hi + h], ref, 'valid'); e = np.sqrt(np.convolve(m[lo:hi + h] ** 2, np.ones(h), 'valid') + 1e-9); want = lo + int(np.argmax(c / e))
        want = min(want, max(0, len(X) - w)); g = X[want:want + w]; out[o:o + len(g)] += g * W[:len(g)]; prev = want
    out = out[:n]; return out if x.ndim == 2 else out.mean(1)
def pitch(x, semis): r = 2 ** (semis / 12); return speed(stretch(x, r), r)

# ---- sources -------------------------------------------------------------------------------------
def rng(seed): return np.random.default_rng(seed)
def noise(sec, seed=0, st=False): r = rng(seed); return r.standard_normal((n_(sec), 2) if st else n_(sec)) * 0.3
def pink(sec, seed=0, st=False, slope=1.0):
    n = n_(sec); r = rng(seed); f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 20.0); s = f ** (-slope / 2); s /= np.sqrt(np.mean(s ** 2))
    ch = [np.fft.irfft(np.fft.rfft(r.standard_normal(n)) * s, n) for _ in range(2 if st else 1)]; y = np.column_stack(ch) if st else ch[0]; return y * 0.3 / y.std()
def sine(f, sec=None, phase=0.0):
    f = np.broadcast_to(np.asarray(f, float), (n_(sec),)) if sec is not None else np.asarray(f, float); return np.sin(2 * np.pi * np.cumsum(f) / SR + phase)
def thump(f0, f1, sec, sweep=0.03, t60=None, click=0.0):
    """Sine drop from f0 to f1: the chest punch under guns, kills and explosions."""
    t = np.arange(n_(sec)) / SR; f = f1 + (f0 - f1) * np.exp(-t / sweep); y = np.sin(2 * np.pi * np.cumsum(f) / SR) * 10 ** (-3 * t / (t60 or sec)); y *= np.minimum(1, t / 0.0008); return fade(y, 0, min(0.02, sec / 4))
def modes(freqs, t60s, amps, sec, seed=0, detune=0.0):
    """Struck object: a bank of decaying sines."""
    r = rng(seed); t = np.arange(n_(sec)) / SR; y = np.zeros(len(t))
    for f, d, a in zip(freqs, t60s, amps): y += a * np.sin(2 * np.pi * f * (1 + r.normal(0, detune)) * t + r.uniform(0, 0.6)) * 10 ** (-3 * t / d)
    return y
def ir(t60, sec, seed=0, bright=6000, dark=1500, predelay=0.0, density=1.0, early=(), smear=0.006, edark=5000):
    """Synthetic stereo room response: exponentially decaying noise that loses treble over time, plus early echoes [(seconds, dB, pan)], each smeared in time and darkened: a clean copy would sound like a second click."""
    n = n_(sec); x = noise(sec, seed, True) / 0.3; t = np.arange(n) / SR; e = 10 ** (-3 * t / t60)
    if density < 1: x *= (rng(seed + 9).random((n, 1)) < density) / np.sqrt(density)
    a = lp(x, bright) * e[:, None]; b = lp(x, dark) * e[:, None]; k = np.clip(t / (sec * 0.6), 0, 1)[:, None]; y = a * (1 - k) + b * k; y = np.concatenate([np.zeros((n_(predelay), 2)), y]) if predelay else y; y /= np.sqrt((y ** 2).sum(0).mean())
    for k, (at, g, p) in enumerate(early):
        m = n_(smear * 6); e = lp(noise(smear * 6, seed + 20 + k), edark / (1 + at * 2)) * decay(m, smear * 5, smear); e /= np.sqrt((e ** 2).sum()); i = n_(at); e = pan(e, p)[:max(0, len(y) - i)]; y[i:i + len(e)] += e * db(g)
    return y
def conv(x, h): x = stereo(x); h = stereo(h); return np.column_stack([fftconvolve(x[:, c], h[:, c]) for c in (0, 1)])
def reverb(x, h, wet_db=-12.0, dry_db=0.0): w = conv(x, h); return mix((x, dry_db), (w, wet_db))

# ---- loops and measuring -------------------------------------------------------------------------
def loopable(x, xfade=0.5):
    """Seamless loop: the end is cross-faded (equal power) into the start. Output is xfade shorter than the input."""
    k = n_(xfade); w = np.sin(np.linspace(0, np.pi / 2, k)); w = w if x.ndim == 1 else w[:, None]; y = x[:-k].copy(); y[:k] = x[:k] * w + x[-k:] * w[::-1]; return y
def wrap(x, n):
    """Fold everything past n back onto the start, so tails ring across the seam of a loop of exactly n samples."""
    y = pad(x[:n], n)
    for a in range(n, len(x), n): s = x[a:a + n]; y[:len(s)] += s
    return y
def kweight(x):
    x = _biquad([1.53512485958697, -2.69169618940638, 1.19839281085285], [1.0, -1.69065929318241, 0.73248077421585], x); return _biquad([1.0, -2.0, 1.0], [1.0, -1.99004745483398, 0.99007225036621], x)
def loud(x, win=0.4):
    """Loudest K-weighted window in LUFS (BS.1770 weighting). win = 0.4 is momentary loudness; use 0.1 for gunshots."""
    y = stereo(x); y = kweight(pad(y, max(len(y), n_(win)))); p = (y ** 2).sum(1); c = np.concatenate([[0], np.cumsum(p)]); w = n_(win); return -0.691 + 10 * np.log10(max(1e-12, (c[w:] - c[:-w]).max() / w))
def to_loud(x, target, win=0.4, ceiling=-1.0):
    """Set loudness, then catch the peaks."""
    for _ in range(3):
        y = x * db(target - loud(x, win)); y = limit(y, ceiling) if np.abs(y).max() > db(ceiling) else y
        if abs(loud(y, win) - target) < 0.3: break
        x = y
    return y
def dense(x, target, win=0.1, ceiling=-0.6, most=14.0):
    """Reach a loudness by clipping softly instead of by limiting: how gunshots get loud without pumping."""
    x = norm(x, 0); best = x; k = np.arctanh(0.98)
    for d in np.arange(0, most + .1, 1.0):
        best = np.tanh(x * db(d) * k * .5) ; best = norm(best, ceiling)
        if loud(best, win) >= target: break
    return best * db(min(0, target - loud(best, win)))
def onsets(x, thresh=-22.0, jump=14.0, gap=0.045):
    m = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); b = SR // 1000; k = len(m) // b; e = to_db(m[:k * b].reshape(k, b).max(1)); out = []; i = 5
    while i < k:
        prev = np.median(e[max(0, i - 60):i - 1]) if i > 6 else -90
        if e[i] > thresh and e[i] - prev > jump and (not out or i - out[-1] > gap * 1000): out.append(i); i += int(gap * 900)
        else: i += 1
    return [refine(m, o * b) for o in out]
def refine(m, i, frac=0.12):
    """Exact start of the transient near sample i, in seconds."""
    a = max(0, i - 96); s = m[a:i + 480]; t = s.max() * frac; return (a + int(np.argmax(s > t))) / SR
def write(path, x, q=None, peak_ok=-0.1):
    """16-bit WAV with dither, or Ogg Vorbis when the path ends in .ogg (q 0..1)."""
    os.makedirs(os.path.dirname(path), exist_ok=True); x = np.asarray(x); pk = np.abs(x).max()
    if not np.isfinite(pk): raise ValueError('NaN in ' + path)
    if pk > db(peak_ok): x = x * db(peak_ok) / pk
    if path.endswith('.ogg'):
        with sf.SoundFile(path, 'w', SR, 1 if x.ndim == 1 else x.shape[1], format='OGG', subtype='VORBIS', compression_level=1 - (0.7 if q is None else q)) as f:
            for i in range(0, len(x), 65536): f.write(x[i:i + 65536])   # one huge write overflows libvorbis' stack
    else:
        r = rng(len(x)); d = (r.random(x.shape) - r.random(x.shape)) / 32768; sf.write(path, np.clip(x + d, -1, 32767 / 32768), SR, subtype='PCM_16')
def fs(i, m=True):
    """A Freesound source by id, or None while it has not been fetched."""
    if not have(i): return None
    touched.add(str(i)); return load(f'{RAW}/freesound/{i}.flac', m)
touched = set()   # which recordings the sound being built used; build.py turns this into credits
_sure = None
def have(i):
    """Only clips whose identity was confirmed against the data set count (verified.txt), so every credit is true."""
    global _sure
    if _sure is None: _sure = set(open(f'{RAW}/freesound/verified.txt').read().split())
    return str(i) in _sure and os.path.exists(f'{RAW}/freesound/{i}.flac')
def events(x, gap=0.12, over=16.0, floor=None, lo=180, least=0.012, pre=0.004):
    """Split a recording into separate sounds: [(start, end, peak dB)]. gap = seconds of quiet that ends one."""
    m = np.abs(hp(mono(x), lo, 4)); b = SR // 500; k = len(m) // b; e = to_db(m[:k * b].reshape(k, b).max(1)); th = (np.percentile(e, 30) if floor is None else floor) + over; on = e > th; out = []; i = 0; g = int(gap * 500)
    while i < k:
        if not on[i]: i += 1; continue
        j = i; last = i
        while j < k and j - last <= g:
            if on[j]: last = j
            j += 1
        if (last - i) / 500 >= least: out.append((max(0, i / 500 - pre), (last + 1) / 500, float(e[i:last + 1].max())))
        i = j
    return out
