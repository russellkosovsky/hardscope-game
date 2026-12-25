#!/usr/bin/env python3
"""Plays the drawn weapon patterns on the real pad, to see whether the driver takes them in time. Usage: live_tape.py <lock file> [seconds to wait]
pad_show.py uses the first half of this file. Waits until nobody has touched keyboard or pad for 30 s, stops at the first input, about 10 s in all with the motor moving about a fifth of it."""
import csv, ctypes as C, fcntl, os, re, sys, time
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
cg = C.CDLL('/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics'); cg.CGEventSourceSecondsSinceLastEventType.restype = C.c_double; cg.CGEventSourceSecondsSinceLastEventType.argtypes = [C.c_int32, C.c_uint32]
idle = lambda: cg.CGEventSourceSecondsSinceLastEventType(1, 0xffffffff)
class Tone(C.Structure): _fields_ = [('a', C.c_float), ('d', C.c_float), ('n', C.c_float), ('f', C.c_float), ('w', C.c_int32)]
class Shape(C.Structure): _fields_ = [('base', C.c_float), ('ms', C.c_float), ('tones', C.c_int32), ('preset', C.c_int32), ('t', Tone * 5)]
class Pulse(C.Structure): _fields_ = [('at', C.c_double), ('s', C.c_float), ('shape', C.c_int16), ('lane', C.c_uint8), ('rank', C.c_uint8), ('flags', C.c_uint8), ('pad', C.c_uint8 * 7)]
class Info(C.Structure): _fields_ = [(n, C.c_int32) for n in ('mode', 'motors', 'open', 'last')] + [(n, C.c_int64) for n in ('submitted', 'played', 'dropped', 'failed', 'reopened')] + [(n, C.c_float) for n in ('click', 'tone', 'load')] + [('revision', C.c_int32)] + [(n, C.c_double) for n in ('mean', 'worst', 'late', 'last_call')]
hh = C.CDLL(os.path.join(ROOT, 'Assets/Game/Haptics/Plugins/macOS/HSHaptics.bundle/Contents/MacOS/HSHaptics')); hh.hh_now.restype = C.c_double; names = []
for m in re.finditer(r'/\* (\w+)\s*\*/ new\((.*)\),', open(os.path.join(ROOT, 'Assets/Game/Haptics/Engine/PadShape.cs')).read()):
    n = lambda s: float(s.strip().rstrip('f')); h = m.group(2).split(','); s = Shape(n(h[0]), n(h[1]), 0, int(re.match(r'\s*\d+', h[2]).group())); names.append(m.group(1))
    for t in re.findall(r'PadTone\(([^)]*)\)', m.group(2)): v = t.split(','); s.t[s.tones] = Tone(*[n(x) for x in v[:4]], 2 if 'Square' in t else 3 if 'Saw' in t else 1); s.tones += 1
    hh.hh_define(len(names) - 1, C.byref(s))
def tapes(path):
    out = {}
    for r in csv.DictReader(open(path)):
        if float(r['strength']) > 0: out.setdefault((r['group'], r['name']), []).append(Pulse(float(r['at']) + 0.02, float(r['strength']), names.index(r['shape']), int(r['lane']), int(r['rank']), 0))
    return out
if __name__ == '__main__':
    lock = open(sys.argv[1], 'a'); end = time.time() + float(sys.argv[2] if len(sys.argv) > 2 else 1500)
    while True:
        if idle() > 30:
            try: fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB); break
            except OSError: pass
        if time.time() > end: sys.exit('not run: the Mac was in use the whole time, or the lock was taken')
        time.sleep(2)
    def beat(sec):
        t = time.time()
        while time.time() - t < sec:
            if idle() < 1: hh.hh_clear(0xffffffff); hh.hh_stop(); sys.exit('stopped: input arrived')
            hh.hh_beat(1); time.sleep(0.004)
    print('mode', hh.hh_start(), flush=True); beat(0.3); past = (Pulse * 256)()
    for (group, name), p in tapes(os.path.join(ROOT, '.swarm/haptics/tapes.csv')).items():
        if group != 'gun': continue
        p = p[:60]; hh.hh_history(past, 256); a = Info(); hh.hh_info(C.byref(a)); t0 = hh.hh_now(); hh.hh_submit((Pulse * len(p))(*p), len(p), 0); beat(p[-1].at + 0.15)
        n = hh.hh_history(past, 256); b = Info(); hh.hh_info(C.byref(b)); off = max((abs(past[i].at - t0 - p[i].at) for i in range(min(n, len(p)))), default=0)
        print(f'{name:9} asked {len(p):2} played {n:2} refused {b.failed - a.failed} worst timing error {off * 1000:.2f} ms', flush=True)
    i = Info(); hh.hh_info(C.byref(i)); print(f'call {i.mean * 1000:.2f} ms, worst {i.worst * 1000:.2f} ms, last result {i.last:#x}'); hh.hh_stop()
