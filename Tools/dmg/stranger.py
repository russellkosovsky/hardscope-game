#!/usr/bin/env python3
"""Tries a finished DMG as the friend gets it, without a window:  python3 -I Tools/dmg/stranger.py Build/HARDSCOPE.dmg [--quick] [--intel] [--out dir]
Mounts it out of sight, checks what is inside, then plays: the first offer and the firing range straight from the image, then, from a copy as in Applications, a match to its end on every map, six rounds of Zombies on Blackstone and the White House left in every phase of a night, and quits.
--quick: only the first start and the range. --intel: the Intel half, through Rosetta (must already be installed).
The game runs in a fence (sandbox-exec): the saved settings of this Mac are closed to it, so every start is a first start; no network; it may write only into a home folder of its own.
Everything it tries beyond that is listed and counts as a failure. What this cannot see: windows, macOS' own questions to a downloaded app, the trackpad, sound."""
import fcntl, os, plistlib, re, shutil, signal, subprocess, sys, time
a = sys.argv[1:]; quick, intel = '--quick' in a, '--intel' in a; out = os.path.abspath(a[a.index('--out') + 1] if '--out' in a else '.swarm/stranger'); dmg = os.path.abspath(a[0]) if a and not a[0].startswith('-') else sys.exit(__doc__)
VOL = '/Volumes/HARDSCOPE'; APP = VOL + '/HARDSCOPE.app'; HELPER = APP + '/Contents/PlugIns/HSClickGuard.bundle/Contents/Helpers/hs_clickhelper'; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from where import WORK; SLOTS = WORK + '/slots'
FENCE = r'''(version 1)(allow default)
(deny mach-lookup (global-name "com.apple.cfprefsd.agent") (global-name "com.apple.cfprefsd.daemon"))
(deny file-read* (regex #"^/Users/[^/]+/Library/(Preferences|Application Support/Hardscope|Logs/Hardscope|Caches)(/|$)"))
(deny network* (remote ip)) (deny network* (local ip)) (deny network-outbound (literal "/private/var/run/mDNSResponder"))
(deny file-write*) (allow file-write* (subpath (param "OUT")) (regex #"^/private/var/folders/") (regex #"^/dev/"))'''
bad = []
def check(ok, what): print(('pass ' if ok else 'FAIL ') + what, flush=True); ok or bad.append(what); return ok
def sh(*c, to=120):
    try: r = subprocess.run(c, capture_output=True, text=True, errors='replace', timeout=to); return r.returncode, r.stdout + r.stderr
    except subprocess.TimeoutExpired: return 1, ''
def menu():
    """The multiplayer maps a player can choose: those with a picture in the menu's catalogue."""
    t = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Game/UI/Resources/MapCatalog.asset')).read(); return [m for m, pic in re.findall(r'- scene: (MP_\w+).*?preview: \{fileID: (\d+)', t, re.S) if pic != '0']
def turn():
    """One of the few places for running games while a swarm is at work (see Tools/app.py), kept for the whole check. Alone on this Mac it goes on at once."""
    if not os.path.isdir(SLOTS) or os.environ.get('HS_ALONE'): return None
    said = False
    while True:
        try: quiet = float(open(SLOTS + '/../quiet').read().split()[1]) > time.time()
        except (OSError, ValueError, IndexError): quiet = False
        try: n = int(open(SLOTS + '/apps_at_once').read())
        except (OSError, ValueError): n = 2
        for i in range(0 if quiet else n):
            f = open(f'{SLOTS}/app{i}', 'a')
            try: fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB); return f
            except OSError: f.close()
        if not said: print('waiting for my turn...', flush=True); said = True
        time.sleep(1.5)

def inside():
    plist = plistlib.load(open(APP + '/Contents/Info.plist', 'rb')); version = plist['CFBundleShortVersionString']; readme = open(VOL + '/Read me first.txt').read(); lic = open(APP + '/Contents/Resources/Licences.txt').read()
    print(f'HARDSCOPE {version}, image {os.path.getsize(dmg) / 1e9:.2f} GB, needs macOS {plist["LSMinimumSystemVersion"]}')
    check(f'test build {version}' in readme and ' GB of free' in readme and 'SIZE' not in readme, 'Read me names this version and the size')
    check(len(re.findall(r'^    http', lic, re.M)) > 500 and 'Permission is hereby granted' in lic and 'SIL OPEN FONT LICENSE' in lic, 'licences and credits are inside')
    check(os.path.realpath(VOL + '/Applications') == '/Applications' and os.path.isfile(VOL + '/.background/background.tiff') and os.path.isfile(VOL + '/.DS_Store'), 'window: link to Applications, picture and layout are there')
    flag = sh('xattr', '-px', 'com.apple.FinderInfo', VOL); check(os.path.isfile(VOL + '/.VolumeIcon.icns') and flag[0] == 0 and int(flag[1].split()[8], 16) & 4, 'the disk has its icon')
    commit = APP + '/Contents/Resources/Data/StreamingAssets/commit.txt'; check('NSLocalNetworkUsageDescription' in plist, 'macOS can say why the game asks for the local network'); check('NSDesktopFolderUsageDescription' in plist and os.path.isfile(commit) and re.fullmatch(r'[0-9a-f]{7,40}', open(commit).read().strip()), 'test report: the game knows its commit and tells macOS what it wants on the desktop')
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import identity; main = open(APP + '/Contents/MacOS/HARDSCOPE', 'rb').read(); check(all(main[at + 6] >> 4 == 5 for _, at in identity.places(main)), 'the main program has a number of its own, so that macOS does not mix it up with other Unity games')
    check(sh('codesign', '--verify', '--deep', '--strict', APP)[0] == 0, 'signature is valid'); check(sh('shasum', HELPER)[1].startswith('f132a95a4c') or 'Authority=' in sh('codesign', '-dvv', HELPER)[1], 'the click helper is the one that was reviewed')
    print('  Gatekeeper on a downloaded copy:', 'opens it' if sh('spctl', '--assess', '--type', 'execute', APP)[0] == 0 else 'refuses it the first time, the Read me says what to click')

def fenced(d, exe, *args):
    """The game inside the fence, with a home folder of its own in d."""
    home = d + '/home'; [os.makedirs(f'{home}/Library/{x}', exist_ok=True) for x in ('Preferences', 'Application Support', 'Logs', 'Caches')]
    return subprocess.Popen(['/usr/bin/sandbox-exec', '-D', 'OUT=' + os.path.realpath(d), '-p', FENCE] + (['/usr/bin/arch', '-x86_64'] if intel else []) + [exe, '-batchmode', *args, '-logFile', d + '/player.log'],
        env=dict(os.environ, HOME=home, CFFIXED_USER_HOME=home), stdout=open(d + '/stdout.txt', 'w'), stderr=subprocess.STDOUT, start_new_session=True)
def helpers(): return [l for l in sh('/bin/ps', '-axo', 'pid=,comm=')[1].splitlines() if l.strip().endswith('hs_clickhelper')]

def guard():
    """The small program that gives the Mac's click back: starts, reads the switch (nothing is silenced), and leaves with the game. See docs/CLICKGUARD.md."""
    d = out + '/guard'; os.makedirs(d); p = fenced(d, APP + '/Contents/MacOS/HARDSCOPE', '-nographics', '-clickguardCheck')
    try: p.wait(300)
    except subprocess.TimeoutExpired: os.killpg(p.pid, signal.SIGKILL)
    time.sleep(3); said = re.search(r'click guard check: (.*)', open(d + '/player.log', errors='replace').read()); check(said and said[1].startswith('state 0') and not helpers(), f'click helper: {said[1] if said else "no answer"}, none left running')

def play(name, plan, app=APP):
    exe = app + '/Contents/MacOS/HARDSCOPE'; d = f'{out}/{name}'; os.makedirs(d); t = time.time()
    watch = subprocess.Popen(['/usr/bin/log', 'stream', '--style', 'compact', '--predicate', 'eventMessage CONTAINS "deny("'], stdout=open(d + '/fence.txt', 'w'), stderr=subprocess.DEVNULL); time.sleep(2)
    p = fenced(d, exe, '-scenario', 'Matrix', '-hsPlan', plan, '-hsOut', d, '-hsSeconds', '100000', '-hsFixed', '60'); sockets, children, peak = set(), set(), 0
    try:
        while p.poll() is None and time.time() - t < 3600:
            sockets |= {' '.join(l.split()[4:]) for l in sh('/usr/sbin/lsof', '-nP', '-a', '-p', str(p.pid), '-i', to=20)[1].splitlines()[1:]}
            for l in sh('/bin/ps', '-axo', 'pid=,ppid=,comm=')[1].splitlines(): c = l.split(None, 2); c[1:2] == [str(p.pid)] and children.add(c[2])
            m = re.search(r'Footprint: ([\d.]+) ([KMG])B', sh('/usr/bin/footprint', '-p', str(p.pid), to=20)[1]); peak = max(peak, float(m[1]) * dict(K=1e-6, M=1e-3, G=1)[m[2]] if m else 0); time.sleep(3)
    finally:
        if p.poll() is None: os.killpg(p.pid, signal.SIGKILL); p.wait()  # too long, or somebody pressed Ctrl-C
    time.sleep(2); watch.terminate(); log = open(d + '/player.log', errors='replace').read() if os.path.exists(d + '/player.log') else ''; rows = open(d + '/rows.txt').read().splitlines() if os.path.exists(d + '/rows.txt') else []
    beyond = sorted({f'{m[2]} {m[3]}' for m in re.finditer(r'Sandbox: (\S+?)\((\d+)\) deny\(\d+\) (.*)', open(d + '/fence.txt', errors='replace').read()) if m[2] == str(p.pid)}); beyond = [b.split(' ', 1)[1] for b in beyond if ' file-read' not in b and 'cfprefsd' not in b]
    print(f'  {name}: {time.time() - t:.0f} s, {peak:.1f} GB at most, {"Intel half through Rosetta" if intel else "Apple silicon"}'); [print('  ' + r) for r in rows]
    wrong = [(r.split('|') + [''] * 4)[3] for r in rows if not r.startswith('PASS')]; memory = r'\d+ MB more textures at the menu than at the start'; other = [w for w in wrong if re.sub(memory, '', w).strip('; ')]
    check(p.returncode in (0, 1) and len(rows) == len(plan.split(';')) and not other, f'{name}: played to the end and quit by itself (exit {p.returncode})'); check(not any(re.search(memory, w) for w in wrong), f'{name}: gives the memory of a match back at the menu')
    check(not re.search(r'Exception|Shader error|missing script', log), f'{name}: no errors in the log'); check(not sockets and not beyond, f'{name}: no network, nothing written outside its own folders' + ''.join('\n       ' + b for b in [*sorted(sockets), *beyond][:12]))
    left = helpers() + [l for l in sh('/bin/ps', '-axo', 'pid=,comm=')[1].splitlines() if l.split(None, 1)[1] == exe]; check(not left and not children, f'{name}: nothing left running, no helpers started' + ''.join('\n       ' + x for x in [*left, *children]))

if os.path.exists(VOL): sys.exit('a disk called HARDSCOPE is already there: eject it first')
flag = sh('xattr', '-p', 'com.apple.quarantine', dmg)
if flag[0] == 0: sys.exit('this DMG is marked as a download: macOS would put its question on the screen. Try a copy without the mark.')
shutil.rmtree(out, ignore_errors=True); os.makedirs(out)
signal.signal(signal.SIGTERM, lambda *_: sys.exit('stopped'))  # so that the image is let go in any case
if sh('hdiutil', 'attach', '-quiet', '-nobrowse', '-noautoopen', '-readonly', dmg)[0]: sys.exit('cannot open ' + dmg)
try:
    inside(); place = turn(); guard(); play('first', 'range@Practice_Range')
    if not quick:
        copy = out + '/Applications/HARDSCOPE.app'; t = time.time(); check(sh('ditto', APP, copy)[0] == 0, 'copied out of the image'); print(f'  in {time.time() - t:.0f} s')
        play('matches', ';'.join('tdm@' + m for m in menu()), copy); play('zombies', 'zm@ZM_Blackridge:6;quit@ZM_WhiteHouse', copy)
        check(sh('codesign', '--verify', '--deep', '--strict', copy)[0] == 0, 'the copy is unchanged after playing'); shutil.rmtree(out + '/Applications')
finally:
    for _ in range(5):
        if sh('hdiutil', 'detach', '-quiet', VOL)[0] == 0: break
        time.sleep(2)
print(f'RESULT {"PASS" if not bad else str(len(bad)) + " FAILURES"}. Pictures and logs: {out}'); sys.exit(1 if bad else 0)
