#!/usr/bin/env python3
"""Two games on this Mac, a host and a guest who only use the menus (scenario TogetherReal), without windows and only over 127.0.0.1.
  python3 -I Tools/netmenus.py <outdir> [--no-make] [--shut 25] [--night [--vanish]]
--night: Zombies with friends (scenario TogetherRealNight), the way in open. --vanish: the host is killed in the third night.
--shut: for so many seconds after its start the guest's macOS turns every packet away, as it does on a new Mac until somebody presses Allow."""
import os, signal, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); sys.path.insert(0, ROOT + '/Tools')
import app
def main(a):
    make = '--no-make' not in a; a = [x for x in a if x != '--no-make']
    shut = app.opt(a, '--shut'); night = '--night' in a; vanish = '--vanish' in a; a = [x for x in a if x not in ('--night', '--vanish')]
    if len(a) != 1: sys.exit(__doc__)
    out = os.path.abspath(a[0]); make and app.make(); place = app.turn(); games = {}; port = str(20000 + os.getpid() % 20000)
    try:
        for who in ('host', 'guest'):
            d = f'{out}/{who}'; subprocess.run(['/bin/rm', '-rf', d], check=True); os.makedirs(d)
            games[who] = subprocess.Popen([f'{app.APP}/Contents/MacOS/HARDSCOPE', '-batchmode', '-scenario', 'TogetherRealNight' if night else 'TogetherReal', '-hsWho', who, '-hsOut', d, '-hsSeconds', '330' if night else '200', '-hsFixed', '0', '-logFile', f'{d}/player.log', '-hsNetLocal'] + (['-hsNights'] if night else []) + (['-hsVanish', '1'] if vanish else []) + (['-hsNetPort', port] if who == 'host' else ['-hsNetShut', shut] if shut else []), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
        end = time.time() + (420 if night else 330)
        while any(p.poll() is None for p in games.values()) and time.time() < end:
            time.sleep(0.5)
            if vanish and os.path.exists(f'{out}/host/third.txt') and games['host'].poll() is None: time.sleep(4); os.killpg(games['host'].pid, signal.SIGKILL)
    finally:
        for how in (signal.SIGTERM, signal.SIGKILL):
            for p in games.values():
                if p.poll() is None: os.killpg(p.pid, how)
            time.sleep(1)
        place.close()
    bad = 0
    for who in games:
        if vanish and who == 'host': continue
        try: r = open(f'{out}/{who}/report.txt', errors='replace').read()
        except OSError: r = '[HS] FAIL no report'
        for l in r.splitlines():
            if 'FAIL' in l or 'ERROR' in l: bad += 1; print(who, l[:400])
        print(who, r.count('[HS] pass'), 'passed')
    print('GREEN' if not bad else 'RED'); return bad > 0
if __name__ == '__main__': sys.exit(main(sys.argv[1:]))
