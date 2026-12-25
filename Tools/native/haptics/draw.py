#!/usr/bin/env python3
"""Draws what the hand gets. Needs Pillow. The curves are what the pad is told to do, not what a finger was measured to feel.
  draw.py [out dir]                one sheet each for guns, moments and shakes, from .swarm/haptics/tapes.csv (written by the test HapticsTests.WriteTapes)
  draw.py run <haptics.csv> [png]  the timeline of a scripted run (every `u.py play` leaves its haptics.csv in its output folder), with numbers on how busy the hand was"""
import csv, math, os, re, sys
from PIL import Image, ImageDraw, ImageFont
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..'); RUN = len(sys.argv) > 2 and sys.argv[1] == 'run'
out = os.path.join(ROOT, '.swarm/haptics') if RUN or len(sys.argv) < 2 else sys.argv[1]; os.makedirs(out, exist_ok=True)
waves = {}  # the shapes come from the source, so that the picture cannot drift from the game
for m in re.finditer(r'/\* (\w+)\s*\*/ new\((.*)\),', open(os.path.join(ROOT, 'Assets/Game/Haptics/Engine/PadShape.cs')).read()):
    num = lambda s: float(s.strip().rstrip('f')); head = m.group(2).split(',')
    tones = [([num(x) for x in t.split(',')[:4]], 'Square' if 'Square' in t else 'Saw' if 'Saw' in t else 'Sine') for t in re.findall(r'PadTone\(([^)]*)\)', m.group(2))]
    waves[m.group(1)] = (num(head[0]), num(head[1]), tones)
def value(shape, s, ms):
    base, dur, tones = waves[shape]; v = 0.0
    if base and 0 <= ms <= dur: v += base * math.exp(-0.5 * ((ms - dur / 2) / (dur / 5)) ** 2)
    for (a, d, n, f), w in tones:
        if d <= ms <= d + n: p = (ms - d) * f; q = math.sin(2 * math.pi * p); v += 0.45 * a * (q if w == 'Sine' else math.copysign(1, q) if w == 'Square' else 2 * (p % 1) - 1)
    return v * s
def font(n):
    for f in ('/System/Library/Fonts/SFNS.ttf', '/System/Library/Fonts/Helvetica.ttc'):
        if os.path.exists(f): return ImageFont.truetype(f, n)
    return ImageFont.load_default()
INK, SOFT, GRID, PAPER = (28, 30, 34), (110, 114, 122), (226, 228, 232), (255, 255, 255)
LANES = [('own weapon', (196, 62, 38)), ('being hurt', (122, 42, 140)), ('blasts', (222, 140, 30)), ('world', (74, 112, 168)), ('body', (60, 140, 110)), ('hits, menus', (130, 134, 142))]
def timeline(path, png, line=10.0):
    ps = [(float(r['at']), float(r['strength']), int(r['lane']), int(r['rank']), float(r['base']), float(r['length'])) for r in csv.DictReader(open(path))]
    if not ps: print('nothing was felt'); return
    t0 = math.floor(ps[0][0]); total = ps[-1][0] - t0 + 1; n = math.ceil(total / line); W, RH, L, S = 1500, 64, 60, 2; im = Image.new('RGB', (W * S, (84 + n * RH + 20) * S), PAPER); d = ImageDraw.Draw(im); T = lambda x, y, s, f, c: d.text((x * S, y * S), s, font=font(f * S), fill=c)
    T(20, 12, f'What the hand got: {os.path.basename(os.path.dirname(os.path.abspath(path)))}', 20, INK); x = 20
    for name, c in LANES: d.rectangle([x * S, 48 * S, (x + 10) * S, 58 * S], fill=c); T(x + 15, 45, name, 13, SOFT); x += 32 + 7 * len(name)
    px = (W - L - 20) / line
    for i in range(n):
        y = 84 + i * RH; d.line([L * S, (y + RH - 8) * S, (W - 20) * S, (y + RH - 8) * S], fill=GRID, width=S); T(14, y + RH - 22, f'{i * line:.0f} s', 12, SOFT)
        for k in range(int(line) + 1): d.line([(L + k * px) * S, (y + RH - 12) * S, (L + k * px) * S, (y + RH - 8) * S], fill=GRID, width=S)
    for at, s, lane, rank, base, ln in ps:
        i, t = divmod(at - t0, line); y = 84 + int(i) * RH + RH - 8; h = min(1.45, s * (base if base else 0.3)) / 1.45 * (RH - 14); d.rectangle([(L + t * px) * S, (y - h) * S, (L + t * px) * S + max(2, ln * px * S), y * S], fill=LANES[lane][1])
    im.resize((im.width // 2, im.height // 2), Image.LANCZOS).save(png); busy = sum(p[5] for p in ps); worst = max(sum(q[5] for q in ps if p[0] <= q[0] < p[0] + 1) for p in ps); start = last = ps[0][0]; buzz = 0
    for p in ps[1:]:
        if p[0] - last > 0.12: start = p[0]
        last = p[0]; buzz = max(buzz, last - start)
    print(f'{png}\n{len(ps)} pulses in {total:.0f} s, motor moving {busy / total * 100:.1f} % of the time, {worst * 100:.0f} % in the busiest second, longest stretch without a 0.12 s pause {buzz:.1f} s'); print('  '.join(f'{name}: {sum(p[2] == i for p in ps)}' for i, (name, _) in enumerate(LANES)))
if RUN: timeline(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else os.path.splitext(sys.argv[2])[0] + '.png'); sys.exit()
rows = {}
for r in csv.DictReader(open(os.path.join(ROOT, '.swarm/haptics/tapes.csv'))): rows.setdefault(r['group'], {}).setdefault((r['name'], r['title']), []).append(r)
COLOR = lambda rank: (196, 62, 38) if rank >= 5 else (222, 140, 30) if rank >= 3 else (74, 112, 168)
def sheet(items, title, name, span, cols=1):
    W, RH, L, S = 1500 // cols, 92 if cols == 1 else 74, 330 if cols == 1 else 120, 2; n = math.ceil(len(items) / cols); H = 90 + n * RH + 30
    im = Image.new('RGB', (W * cols * S, H * S), PAPER); d = ImageDraw.Draw(im); T = lambda x, y, s, f, c: d.text((x * S, y * S), s, font=font(f * S), fill=c)
    T(20, 14, title, 20, INK); T(20, 44, 'red: the blow    amber: second blow, clicks, hits    blue: ring and rumble    height: strength told to the motor', 13, SOFT)
    for i, ((key, label), ps) in enumerate(items):
        x0, y0 = (i // n) * W, 80 + (i % n) * RH; mid = y0 + RH * 0.62; px = (W - L - 20) / span; X = lambda t: x0 + L + t * px
        for k in range(int(span / 100) + 1): d.line([X(k * 100) * S, (y0 + 4) * S, X(k * 100) * S, (y0 + RH - 4) * S], fill=GRID, width=S)
        d.line([X(0) * S, mid * S, X(span) * S, mid * S], fill=GRID, width=S); a, _, b = label.partition('  '); T(x0 + 20, y0 + RH * 0.28, a, 15 if cols == 1 else 13, INK); T(x0 + 20, y0 + RH * 0.28 + 20, b, 12, SOFT)
        for p in ps:
            s, at, ln = float(p['strength']), float(p['at']) * 1000, float(p['length']) * 1000
            if s <= 0: continue
            pts = [(X(at + ln * j / 60) * S, (mid - value(p['shape'], s, ln * j / 60) * RH * 0.36) * S) for j in range(61)]; pts = [q for q in pts if q[0] <= X(span) * S]
            if len(pts) > 1: d.polygon([(pts[0][0], mid * S)] + pts + [(pts[-1][0], mid * S)], fill=COLOR(int(p['rank']))); d.line(pts, fill=COLOR(int(p['rank'])), width=2)
    for c in range(cols):
        for k in range(0, int(span / 100) + 1, 1 if cols == 1 else 2): T(c * W + L + k * 100 * (W - L - 20) / span - 8, H - 26, f'{k * 100}' + (' ms' if k == 0 else ''), 11, SOFT)
    im.resize((im.width // 2, im.height // 2), Image.LANCZOS).save(os.path.join(out, name)); print(os.path.join(out, name))
if 'gun' in rows: sheet(list(rows['gun'].items()), 'Every weapon in the hand: 1 round, or the first 8 of automatic fire', 'guns.png', 800)
if 'moment' in rows: sheet(list(rows['moment'].items()), 'Moments at full strength', 'moments.png', 500, 2)
if 'shake' in rows: sheet(list(rows['shake'].items()), 'Shakes: strength 1, 0.8 s', 'shakes.png', 900)
