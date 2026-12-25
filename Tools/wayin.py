#!/usr/bin/env python3
"""A player's way into a night in the finished game, by the pointer alone (scenario WayIn): title, Zombies, White House, Start, loading card, a gun that shoots, pause, leave, again, Blackridge. With an empty shader cache, as after a new build.
  python3 -I Tools/wayin.py [--profile beta1 | new] [--warm] [--quality 3] [--maps ridge,house] [--app <finished game>] [--out .swarm/way]
        --profile beta1: saved settings with the keys that version 0.1.453 wrote (house settings, HUD 0.8, the chosen quality tier); new: a first launch. --warm: the shader cache of the last run stays, as for a second start. --app: that game exactly as it is. --maps: these nights, in this order, without this copy's code (the program of a disk image, for example).
The copy that runs has a bundle identifier of its own (Tools/coldstart.py) and scripted runs never read or write saved settings: neither the player's game nor their profile is touched."""
import json, os, re, shutil, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); os.chdir(ROOT); sys.path.insert(0, ROOT + '/Tools'); import app, coldstart
LATER = {'playerName', 'zmRecords', 'zmSecrets'}  # saved by versions after 0.1.453

def beta1(path, quality):
    d = json.load(open('Assets/Game/Core/Resources/HouseSettings.json')); d.update(pointer=0, trackpadIntroDone=True, quality=quality, autoQuality=2, autoStepped=False, renderScale=1.0, selectedClass=1, zmBestRound=9, zmBestScore=8450, totalKills=312, totalQuickscopes=14, totalHeadshots=71, xp=5400, gunHeadshots=[dict(gun='longbow', count=14, news=False)],
        trackpadFireForce=0.0, trackpadReleaseForce=0.0, trackpadAimForce=0.0, trackpadAimReleaseForce=0.0, trackpadRestForce=0.0, trackpadPressForce=0.0)
    src = re.search(r'class SettingsData(.*?)\n    \}', open('Assets/Game/Core/Session.cs').read(), re.S).group(1); src = re.sub(r'//[^\n]*', '', src); names = set()
    for m in re.finditer(r'public (?!static|const)[\w<>]+ ([^;{}]+);', src): names |= {re.match(r'\s*(\w+)', x).group(1) for x in re.sub(r'new\(\)', '', m.group(1)).split(',') if re.match(r'\s*[A-Za-z_]', x)}
    odd = (names - LATER) ^ set(d); print('profile of 0.1.453:', len(d), 'keys' + (f', not the same as the class has: {sorted(odd)}' if odd else '')); json.dump(d, open(path, 'w')); return path

def main(a):
    warm = '--warm' in a; a = [x for x in a if x != '--warm']; given = app.opt(a, '--app'); profile, quality, out = app.opt(a, '--profile', 'beta1'), int(app.opt(a, '--quality', '3')), os.path.abspath(app.opt(a, '--out', '.swarm/way')); os.makedirs(out, exist_ok=True)
    for f in os.listdir(out): os.remove(f'{out}/{f}')
    maps = app.opt(a, '--maps'); base = given or app.make(app.opt(a, '--base')); game, _ = coldstart.prepare(given or app.APP); cache = subprocess.run(['getconf', 'DARWIN_USER_CACHE_DIR'], capture_output=True, text=True).stdout.strip() + '/' + coldstart.ID
    if not warm: shutil.rmtree(cache, ignore_errors=True)
    seat = app.turn(); load = os.getloadavg()[0]; cmd = [f'{game}/Contents/MacOS/HARDSCOPE', '-batchmode', '-force-gfx-jobs', 'native', '-screen-width', '3456', '-screen-height', '2234', '-scenario', 'WayIn', '-hsScreen', '3456x2234', '-hsFixed', '0', '-hsOut', out, '-hsSeconds', '400', '-logFile', out + '/player.log']
    cmd += ['-hsProfile', beta1(out + '/profile.json', quality)] if profile == 'beta1' else ['-firstlaunch']; cmd += ['-hsMaps', maps] if maps else []; t = time.time(); p = subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
    try: rc = app.patient(p, 900)
    except subprocess.TimeoutExpired: p.kill(); rc = 'TIMEOUT'
    except BaseException: p.kill(); raise
    seat.close(); print(f'{base}, profile {profile}, {"cache of the last run" if warm else "empty shader cache"}, load of the Mac {load:.0f} to {os.getloadavg()[0]:.0f}: exit {rc} after {time.time() - t:.0f} s')
    for l in open(out + '/player.log', errors='replace'):
        if re.search(r'^\[HS\]|Exception|Shader error|Shaders ready|Settings reset', l): print(l.rstrip()[:900])
if __name__ == '__main__': main(sys.argv[1:])
