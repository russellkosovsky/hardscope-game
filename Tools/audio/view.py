"""Pictures of sounds, because nobody here can listen. view.sheet([(title, x), ...], 'out.png') draws waveform + spectrogram per sound."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from dsp import *
_f = None
def font(s=12):
    try: return ImageFont.truetype('/System/Library/Fonts/Menlo.ttc', s)
    except OSError: return ImageFont.load_default()
STOPS = np.array([[0, 0, 4], [40, 11, 84], [101, 21, 110], [159, 42, 99], [212, 72, 66], [245, 125, 21], [250, 193, 39], [252, 255, 164]], float)
def cmap(v): v = np.clip(v, 0, 1) * (len(STOPS) - 1); i = np.minimum(v.astype(int), len(STOPS) - 2); f = (v - i)[..., None]; return (STOPS[i] * (1 - f) + STOPS[i + 1] * f).astype(np.uint8)
def spec(x, w, h, fmin=30, fmax=20000, top=0.0, rng_db=90.0, nfft=2048):
    m = mono(x); hop = max(1, len(m) / w); W = np.hanning(nfft); p = np.concatenate([np.zeros(nfft // 2), m, np.zeros(nfft)]); idx = (np.arange(w) * hop).astype(int)
    fr = np.stack([p[i:i + nfft] * W for i in idx]); S = to_db(np.abs(np.fft.rfft(fr, axis=1)) / (nfft / 4)); f = np.fft.rfftfreq(nfft, 1 / SR); fy = fmin * (fmax / fmin) ** (np.arange(h) / (h - 1))
    im = np.stack([np.interp(fy, f, s) for s in S], 1)[::-1]; return cmap((im - (top - rng_db)) / rng_db)
def panel(title, x, w=460, h=230, wave=56, **k):
    im = Image.new('RGB', (w, h), (18, 18, 20)); d = ImageDraw.Draw(im); m = stereo(x); n = len(m); step = max(1, n // w)
    for c, off, col in ((0, 0, (90, 200, 255)), (1, 0, (255, 170, 90))):
        if x.ndim == 1 and c: break
        s = m[:, c]; k2 = n // step; e = s[:k2 * step].reshape(k2, step); hi = e.max(1); lo = e.min(1); mid = 16 + wave // 2
        for i in range(min(k2, w)): d.line([(i, mid - hi[i] * wave / 2), (i, mid - lo[i] * wave / 2)], fill=col)
    im.paste(Image.fromarray(spec(x, w, h - wave - 18, **k)), (0, wave + 18)); f = font(11)
    for hz in (100, 1000, 10000):
        y = wave + 18 + (h - wave - 19) * (1 - np.log(hz / 30) / np.log(20000 / 30)); d.line([(0, y), (6, y)], fill=(255, 255, 255)); d.text((8, y - 6), str(hz), fill=(200, 200, 200), font=font(9))
    d.text((3, 1), f'{title}  {n / SR:.2f}s pk{to_db(np.abs(x).max()):.1f} L{loud(x, 0.1):.0f}/{loud(x):.0f}', fill=(255, 255, 255), font=f); return im
def sheet(items, out, cols=4, **k):
    ps = [panel(t, x, **k) for t, x in items]; w, h = ps[0].size; rows = (len(ps) + cols - 1) // cols; im = Image.new('RGB', (cols * (w + 4), rows * (h + 4)), (0, 0, 0))
    for i, p in enumerate(ps): im.paste(p, (i % cols * (w + 4), i // cols * (h + 4)))
    im.save(out); return out
