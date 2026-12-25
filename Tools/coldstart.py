#!/usr/bin/env python3
"""The first match on a Mac that has never seen the game: plays a newcomer's first minutes with the finished game and an empty shader cache, and lists every picture that came late, with its cause. No window, no sound.
  python3 -I Tools/coldstart.py <map> [--app Build/HARDSCOPE.app] [--seconds 115] [--warm] [--no-lists] [--out .swarm/cold/<map>]
        --warm: leave the cache of the last run, as for the second start. --no-lists: without the warm-up (ShaderWarmup.cs), for a comparison.
  python3 -I Tools/coldstart.py read <dir>       the table of a run again
The test copy has a bundle identifier of its own (game.hardscope.coldstart), and macOS keeps compiled programs per identifier, so the cache it empties is never that of the real game.
Times only mean something on a quiet Mac; causes always. The game draws 3456 x 2234 pictures into a texture instead of a window (StandInScreen.cs), the watcher inside it is Tools/native/shaderwatch."""
import bisect, collections, glob, os, plistlib, re, shutil, subprocess, sys
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); os.chdir(ROOT); sys.path.insert(0, ROOT + '/Tools'); import where; WORK = '.swarm/cold'; ID = 'game.hardscope.coldstart'; LATE = 30.0

def opt(a, k, d=None):
    if k in a: i = a.index(k); v = a[i + 1]; del a[i:i + 2]; return v
    return d

def prepare(app):
    to = f'{WORK}/HARDSCOPE.app'; os.makedirs(WORK, exist_ok=True); info = f'{to}/Contents/Info.plist'
    # Always the same copy, brought up to date file by file: macOS examines a new app for a minute before it lets it run.
    boot = 'Contents/Resources/Data/boot.config'
    if os.path.isdir(to) and open(f'{to}/{boot}').read() != open(f'{app}/{boot}').read(): shutil.rmtree(to)  # another build
    if not os.path.isdir(to): subprocess.run(['/bin/cp', '-cR', app, to], check=True)
    subprocess.run(['rsync', '-a', '--delete', '--exclude', 'Info.plist', '--exclude', '_CodeSignature', f'{app}/Contents/Resources/Data/StreamingAssets/', f'{to}/Contents/Resources/Data/StreamingAssets/'], check=False)
    for f in glob.glob(f'{app}/Contents/Resources/Data/Managed/*.dll') + [f'{app}/Contents/Resources/Data/RuntimeInitializeOnLoads.json', f'{app}/Contents/Resources/Data/globalgamemanagers']:
        t = to + f[len(app):]
        if os.path.exists(f) and (not os.path.exists(t) or os.path.getsize(f) != os.path.getsize(t) or os.path.getmtime(f) > os.path.getmtime(t)): subprocess.run(['/bin/cp', '-c', '-f', f, t], check=True)
    p = plistlib.load(open(info, 'rb'))
    if p.get('CFBundleIdentifier') != ID or not p.get('LSUIElement'): p['CFBundleIdentifier'] = ID; p['LSUIElement'] = True; plistlib.dump(p, open(info, 'wb'))
    lib = f'{WORK}/libhsshaderwatch.dylib'; src = 'Tools/native/shaderwatch/hs_shaderwatch.m'
    if not os.path.exists(lib) or os.path.getmtime(lib) < os.path.getmtime(src): subprocess.run(['clang', '-arch', 'arm64', '-dynamiclib', '-O2', '-fobjc-arc', '-fvisibility=hidden', '-framework', 'Metal', '-framework', 'Foundation', src, '-o', lib], check=True)
    return f'{ROOT}/{to}', f'{ROOT}/{lib}'

def play(a):
    warm, bare = '--warm' in a, '--no-lists' in a; a = [x for x in a if x not in ('--warm', '--no-lists')]; app = opt(a, '--app') or ('.swarm/app/HARDSCOPE.app' if os.path.isdir('.swarm/app/HARDSCOPE.app') else 'Build/HARDSCOPE.app'); sec = opt(a, '--seconds', '115'); out = opt(a, '--out'); m = a[0]; out = os.path.abspath(out or f'{WORK}/{m}'); game, lib = prepare(app); os.makedirs(out, exist_ok=True)
    for f in ('watch.tsv', 'player.log', 'report.txt'):
        if os.path.exists(f'{out}/{f}'): os.remove(f'{out}/{f}')
    cache = subprocess.run(['getconf', 'DARWIN_USER_CACHE_DIR'], capture_output=True, text=True).stdout.strip() + '/' + ID
    if not warm: shutil.rmtree(cache, ignore_errors=True)
    load = os.getloadavg()[0]; cmd = [f'{game}/Contents/MacOS/HARDSCOPE', '-batchmode', '-force-gfx-jobs', 'native', '-scenario', 'Matrix', '-hsPlan', f'first@{m}', '-hsPlay', sec, '-hsScreen', '3456x2234', '-hsFixed', '0', '-hsOut', out, '-hsSeconds', '400', '-logFile', out + '/player.log'] + (['-hsNoWarmup'] if bare else [])
    try: subprocess.run(cmd, env={**os.environ, 'DYLD_INSERT_LIBRARIES': lib, 'HS_SHADERWATCH': out + '/watch.tsv'}, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=600)
    except subprocess.TimeoutExpired: print('took too long')
    size = sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(cache) for f in fs) / 1e6; print(f'{m}, {"cache of the last run" if warm else "empty cache"}{", without lists" if bare else ""}, load {load:.0f} to {os.getloadavg()[0]:.0f}, cache now {size:.0f} MB'); read(out)

SKIP = re.compile(r'^(start|main|_|mach_|kevent|thread_|semaphore|pthread|dispatch|objc_|CF|NS|os_|PlayerMain|PlayerLoop|ExecutePlayerLoop|InvokeMethod|scripting|mono_|MonoBehaviour::|ScriptingInvocation|\?|C#\(wrapper|C#UnityEngine\.SetupCoroutine|C# *Hardscope\.(Matrix|ScenarioRunner|StandInScreen))')
def read(out):
    frames, pics, progs, stacks = {}, {}, [], []
    for l in open(f'{out}/watch.tsv', errors='replace'):
        p = l.rstrip('\n').split('\t')
        if len(p) < 5: continue
        t, d, th, kind, what = float(p[0]), float(p[1]), p[2], p[3], p[4]
        if kind == 'frame': n, w = what.split(' ', 1); frames[int(n)] = (t, w)
        elif kind == 'picture': pics[int(what)] = (t, t + d)
        elif kind == 'stack': stacks.append((t, th, what.split(';')))
        elif kind not in ('start', 'missing'): progs.append((t, t + d, th, kind, what))
    if not pics: print('nothing was drawn'); return
    names = symbols(out, stacks); progs.sort(); starts = [p[0] for p in progs]; st = [s[0] for s in stacks]; t0 = min(p[0] for p in pics.values()); late = []; phase = collections.OrderedDict(); ids = sorted(pics)
    for a, b in zip(ids, ids[1:]):
        gap = pics[b][1] - pics[a][1]; w = frames.get(b, (0, '? '))[1]; ph, _, doing = w.partition(' '); e = phase.setdefault(ph, [0, 0, 0, 0.0]); e[0] += 1
        if gap <= LATE: continue
        lo, hi = pics[a][1] - 25, pics[b][1]; ps = [p for p in progs[max(0, bisect.bisect_left(starts, lo - 600)):bisect.bisect_right(starts, hi)] if p[1] > lo and p[2] != '-']; e[1] += 1; e[2] += gap > 100; e[3] = max(e[3], gap)
        here = [p for p in ps if 'async' not in p[3]]; busy = sum(min(p[1], hi) - max(p[0], lo) for p in here if p[2] in ('main', 'UnityGfxDeviceWorker') or 'Gfx' in p[2]); cause = ''
        if here: labels = collections.Counter(re.sub(r'\|.*', '', p[4]) if p[3] in ('render', 'compute') else p[3] for p in here); cause = f'{len(here)} programs compiled, {sum(p[1] - p[0] for p in here):.0f} ms of work: ' + ', '.join(k for k, _ in labels.most_common(3))
        if busy < 0.5 * (gap - 12):
            told = collections.Counter()
            for s in stacks[bisect.bisect_left(st, lo):bisect.bisect_right(st, hi)]:
                if s[1] != 'main': continue
                good = [names.get(x, x) for x in s[2] if x]; own = next((g for g in good if g.startswith('C#') and 'Hardscope' in g and not SKIP.match(g)), ''); top = next((g for g in good if not SKIP.match(g) and not g.startswith('C#')), ''); jit = 'compiles C# ' if any('mini_method_compile' in g or 'mono_jit' in g for g in good) else ''; gc = 'collects garbage ' if any('GC_' in g or 'GarbageCollect' in g for g in good) else ''
                told[(gc or jit) + ' < '.join(x for x in (top[:60], own[:80]) if x)] += 1
            if told: cause += ('; ' if cause else '') + 'main thread: ' + ', '.join(f'{k} ({n}x)' for k, n in told.most_common(3))
        late.append((pics[b][1], gap, ph, doing, cause or '?'))
    n = sum(1 for p in progs if p[3].startswith(('render', 'compute'))); print(f'{len(pics)} pictures in {(max(p[1] for p in pics.values()) - t0) / 1000:.0f} s, {n} programs and {sum(1 for p in progs if "library" in p[3])} libraries compiled, {sum(p[1] - p[0] for p in progs) / 1000:.1f} s of work')
    print(f'\n| phase | pictures | later than {LATE:.0f} ms | later than 100 ms | worst |\n|---|---|---|---|---|'); [print(f'| {k} | {v[0]} | {v[1]} | {v[2]} | {v[3]:.0f} ms |') for k, v in phase.items()]
    with open(f'{out}/late.txt', 'w') as f:
        for t, g, ph, doing, c in late: f.write(f'{(t - t0) / 1000:7.2f} s  {g:5.0f} ms  {ph:8} {doing}: {c}\n')
    print(f'\nThe worst of {len(late)} (all in {out}/late.txt):'); [print(f'  {(t - t0) / 1000:6.1f} s  {g:5.0f} ms  {ph} {doing}: {c[:230]}') for t, g, ph, doing, c in sorted(late, key=lambda x: -x[1])[:12]]

def symbols(out, stacks):
    """Names for the engine's own functions, from the symbols that come with Unity."""
    at = {x for _, _, s in stacks for x in s if x.startswith('UnityPlayer.dylib+')}; d = f'{os.path.dirname(where.UNITY)}/PlaybackEngines/MacStandaloneSupport/Variations/macos_arm64_player_nondevelopment_mono/UnityPlayer.dSYM/Contents/Resources/DWARF/UnityPlayer.dylib'; names = {}
    for x in {x for _, _, s in stacks for x in s}: m = re.search(r'\((.+)\)$', x) if not x.startswith(('C#', 'UnityPlayer')) else None; names[x] = m.group(1) if m else x
    at = sorted(at); off = [re.search(r'\+0x([0-9a-f]+)', x).group(1) for x in at]
    if at and os.path.exists(d):
        open(f'{out}/at.txt', 'w').write('\n'.join('0x' + o for o in off)); r = subprocess.run(['atos', '-o', d, '-arch', 'arm64', '-f', f'{out}/at.txt'], capture_output=True, text=True).stdout.splitlines()
        for x, n in zip(at, r): names[x] = re.sub(r' \(in .*', '', n)
    return names

if __name__ == '__main__':
    a = sys.argv[1:]
    if not a: sys.exit(__doc__)
    read(a[1]) if a[0] == 'read' else play(a)
