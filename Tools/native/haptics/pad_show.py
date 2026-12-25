#!/usr/bin/env python3
"""Plays the game's vibration patterns on the trackpad with spoken names, for a video. About 40 s. Only plays waveforms, changes no setting. Stop with ctrl-C.
  Tools/native/haptics/pad_show.py            the patterns the owner approved
  --now  no countdown      --current  what the engine does today (.swarm/haptics/tapes.csv, written by the test WriteTapes)      --check  plays nothing
It does not wait for an idle Mac: only the person at the pad starts it. Without a terminal it needs --asked, for when they asked somebody to start it for them."""
import ctypes as C, fcntl, os, subprocess, sys, tempfile, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
from live_tape import ROOT, Info, Pulse, hh, tapes
SHOW = [('gun', 'p9', 'Pistol', 3), ('gun', 'smg9', 'S M G', 2), ('gun', 'ak', 'Assault rifle', 1), ('gun', 'lmg', 'Machine gun', 2), ('gun', 'r357', 'Revolver', 3), ('gun', 'longbow', 'Sniper', 2),
        ('gun', 'sawnoff', 'Shotgun', 2), ('moment', 'Hurt', 'Getting shot', 4), ('moment', 'Heartbeat', 'Low health', 4), ('moment', 'Explosion', 'Explosion', 1), ('shake', 'Blast', 'Big blast', 2)]
tape = tapes(os.path.join(ROOT, '.swarm/haptics/tapes.csv' if '--current' in sys.argv else 'Assets/Game/Haptics/Tests/Approved/tapes.csv'))
if '--check' in sys.argv: print([k for k in SHOW if (k[0], k[1]) not in tape] or 'all there'); sys.exit()
if not sys.stdin.isatty() and '--asked' not in sys.argv: sys.exit('only the person at the pad starts this')
lock = open(os.environ.get('HS_PAD_LOCK', os.path.join(tempfile.gettempdir(), 'hardscope_pad.lock')), 'a')
try: fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
except OSError: sys.exit('something else is using the pad, try again in a minute')
say = lambda t: subprocess.run(['/usr/bin/say', t])
def beat(sec):
    t = time.time()
    while time.time() - t < sec: hh.hh_beat(1); time.sleep(0.004)
try:
    if '--now' not in sys.argv: say('Trackpad vibration demo in ten seconds. Start your video.'); time.sleep(7); say('three. two. one.')
    mode = hh.hh_start(); beat(0.3)
    for group, name, title, times in SHOW:
        say(title); beat(0.35); p = tape[group, name][:80]
        for _ in range(times): hh.hh_submit((Pulse * len(p))(*p), len(p), 0); beat(p[-1].at + 0.6)
    say('That is all.'); i = Info(); hh.hh_info(C.byref(i)); print('mode', mode, 'played', i.played, 'failed', i.failed)
except KeyboardInterrupt: pass
finally: hh.hh_clear(0xffffffff); hh.hh_stop()
