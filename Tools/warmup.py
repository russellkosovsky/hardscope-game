#!/usr/bin/env python3
"""The lists of GPU programs that keep the first match on a new Mac smooth (Assets/Game/Rendering/ShaderWarmup.cs). No window, no sound, no editor.
  python3 -I Tools/warmup.py record [App] [--maps MP_Drydock,ZM_Blackridge] [--without ZM_WhiteHouse] [--jobs 2] [--keep]
        Plays every gun, effect, killstreak, body and page on every map with the finished game (default Build/HARDSCOPE.app), on all four quality tiers, and writes down which programs were used. The lists go into the project (Assets/StreamingAssets/States: commit them)
        AND into that very app, so nothing has to be built again. About ten minutes on a quiet Mac. Tools/make_dmg.sh does it by itself between building and signing.
  python3 -I Tools/warmup.py check [App]          are the lists older than the shaders, materials or tiers of this copy? Exit 1 when they are. With an app also: does it carry them?
  python3 -I Tools/warmup.py texts App            only the shader texts again (two minutes)
  python3 -I Tools/warmup.py put App              only puts the lists of this copy into an app
How: the finished game cannot record, only the engine's development library can. So a copy of the app gets that library from the Unity installation; the programs are the same, because they come from the game's own data."""
import glob, gzip, hashlib, json, os, plistlib, re, shutil, struct, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); os.chdir(ROOT)
LISTS = 'Assets/StreamingAssets/States'; WORK = '.swarm/warmup'; TIERS = ['Performance', 'Balanced', 'High', 'Ultra']; sys.path.insert(0, ROOT + '/Tools'); import where
IN_APP = 'Contents/Resources/Data/StreamingAssets/States'

def opt(a, k, d=None):
    if k in a: i = a.index(k); v = a[i + 1]; del a[i:i + 2]; return v
    return d
def run(*a): return subprocess.run(a, capture_output=True, text=True)

# ---- what the lists depend on
def fingerprint():
    """One line per thing that decides which programs exist: shaders, tiers, engine, and which keywords the materials switch on."""
    out = {}; sha = lambda b: hashlib.sha1(b).hexdigest()[:12]
    for f in glob.glob('Assets/**/*', recursive=True):
        if re.search(r'\.(shader|hlsl|cginc|compute|shadergraph|shadersubgraph)$', f): out[f] = sha(open(f, 'rb').read())
    for f in glob.glob('Assets/Game/Rendering/Pipeline/*.asset') + ['ProjectSettings/QualitySettings.asset', 'ProjectSettings/GraphicsSettings.asset', 'ProjectSettings/ProjectVersion.txt', 'Packages/packages-lock.json']:
        if os.path.exists(f): out[f] = sha(open(f, 'rb').read())
    kinds = set()
    for f in glob.glob('Assets/**/*.mat', recursive=True):
        t = open(f, errors='replace').read(); s = re.search(r'm_Shader: \{fileID: (-?\d+)(?:, guid: (\w+))?', t); k = re.search(r'm_ValidKeywords:((?:\n  - .*)*)', t)
        kinds.add((s.group(2) or s.group(1) if s else '?') + ' ' + ' '.join(sorted(re.findall(r'- (\S+)', k.group(1)) if k else [])))
    out['kinds of materials'] = sorted(sha(k.encode()) for k in kinds); return out

def check(app=None):
    f = f'{LISTS}/info.json'
    if not os.path.exists(f): print('NO LISTS: nothing has been recorded yet. python3 -I Tools/warmup.py record <App>'); return 1
    old = json.load(open(f)); new = fingerprint(); was = old['made of']; bad = []
    for k in sorted(set(was) | set(new)):
        if k == 'kinds of materials': n = set(new[k]) - set(was.get(k, [])); bad += [f'{len(n)} new kinds of materials (another shader or other keywords)'] if n else []
        elif was.get(k) != new.get(k): bad.append(('new: ' if k not in was else 'gone: ' if k not in new else 'changed: ') + k)
    print(f"lists of {old['when']}, game of {old['game']}: " + ', '.join(f'{t} {n}' for t, n in old['programs'].items()))
    if app:
        a = f'{app}/{IN_APP}/info.json'
        if not os.path.exists(a) or json.load(open(a)) != old: bad.append(f'{app} does not carry these lists: python3 -I Tools/warmup.py put {app}')
    if bad: print(f'OLDER THAN THE GAME, record again:'); print('\n'.join('  ' + b for b in bad[:25]) + (f'\n  ... {len(bad) - 25} more' if len(bad) > 25 else '')); return 1
    print('up to date'); return 0

def metas():
    """What Unity would write beside new files in StreamingAssets, so that nobody has to open the editor for them."""
    for f in ['Assets/StreamingAssets', LISTS] + sorted(f for f in glob.glob(LISTS + '/*') if not f.endswith('.meta')):
        if not os.path.exists(f + '.meta'): open(f + '.meta', 'w').write('fileFormatVersion: 2\nguid: ' + hashlib.md5(('hardscope ' + f).encode()).hexdigest() + '\n' + ('folderAsset: yes\n' if os.path.isdir(f) else '') + 'DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')

def put(app, sign=True):
    """Lists into a finished app. Its outer signature covers them, so that one is made again (ad hoc); make_dmg.sh signs everything afterwards anyway."""
    to = f'{app}/{IN_APP}'; shutil.rmtree(to, ignore_errors=True); os.makedirs(to)
    for f in glob.glob(f'{LISTS}/*'):
        if not f.endswith('.meta'): shutil.copyfile(f, f'{to}/{os.path.basename(f)}')
    if not sign: return
    r = run('codesign', '--force', '--sign', '-', app); print(f'lists are in {app}' + ('' if r.returncode == 0 else ', but it could not be signed: ' + r.stderr.strip()[:200]))

# ---- recording
def recorder(app):
    """A copy of the app with the engine's development library, under a name of its own so that nothing of the real game is touched."""
    to = f'{WORK}/HARDSCOPE.app'; src = f'{app}/Contents/Frameworks/UnityPlayer.dylib'; 
    archs = run('lipo', '-archs', src).stdout.split(); kind = 'macos_x64arm64' if len(archs) > 1 else 'macos_arm64' if archs == ['arm64'] else 'macos_x64'; v = f'{os.path.dirname(where.UNITY)}/PlaybackEngines/MacStandaloneSupport/Variations/{kind}_player_development_mono'
    lib = f'{v}/UnityPlayer.app/Contents/Frameworks/UnityPlayer.dylib'
    if not os.path.exists(lib): sys.exit('The development library of the engine is not there: ' + lib)
    os.makedirs(WORK, exist_ok=True); shutil.rmtree(to, ignore_errors=True); subprocess.run(['/bin/cp', '-cR', app, to], check=True); shutil.rmtree(f'{to}/{IN_APP}', ignore_errors=True)
    shutil.copyfile(lib, f'{to}/Contents/Frameworks/UnityPlayer.dylib'); info = f'{to}/Contents/Info.plist'; p = plistlib.load(open(info, 'rb')); p['CFBundleIdentifier'] = 'game.hardscope.record'; p['LSUIElement'] = True; plistlib.dump(p, open(info, 'wb')); run('xattr', '-cr', to)
    # Where the engine takes recorded programs into the list, see StandInScreen.cs
    here = run('uname', '-m').stdout.strip(); names = subprocess.run(f'nm -arch {here} "{v}/UnityPlayer.dSYM/Contents/Resources/DWARF/UnityPlayer.dylib" 2>/dev/null || nm -arch {here} "{lib}"', shell=True, capture_output=True, text=True, errors='replace').stdout
    m = re.search(r'^([0-9a-f]+) \w __ZN23GraphicsStateCollection10OnEndFrame', names, re.M)
    if not m: sys.exit('This engine has no GraphicsStateCollection::OnEndFrame: look at StandInScreen.cs again.')
    return to, '0x' + m.group(1).lstrip('0')

def merge(files):
    """Several recordings into one list. The parts are kept by their hash, so the same part twice is one part."""
    out = None; key = lambda x: json.dumps(x['first'])
    for f in files:
        d = json.load(open(f))
        if not d['m_VariantInfoMap']: continue
        if out is None: out = d; continue
        for k in ('m_VertexLayoutInfoMap', 'm_RenderPassInfoMap', 'm_RenderStateMap'): have = {key(x) for x in out[k]}; out[k] += [x for x in d[k] if key(x) not in have]
        have = {key(x): x for x in out['m_VariantInfoMap']}
        for x in d['m_VariantInfoMap']:
            old = have.get(key(x))
            if old is None: out['m_VariantInfoMap'].append(x); continue
            seen = {json.dumps(g) for g in old['second']['graphicsStateInfoSet']}; old['second']['graphicsStateInfoSet'] += [g for g in x['second']['graphicsStateInfoSet'] if json.dumps(g) not in seen]
    return out

def split(tier, runs):
    """The lists of one tier: what the menu uses, what several maps use, and for each map what only it uses. So a map that was chosen waits only for its own."""
    key = lambda x: json.dumps(x['first']); every = {m: merge(glob.glob(f'{WORK}/run_{m}/states/{tier}.graphicsstate')) for m in runs}; every = {m: d for m, d in every.items() if d}; uses = {}; n = {}
    for d in every.values():
        for x in d['m_VariantInfoMap']: uses[key(x)] = uses.get(key(x), 0) + 1
    def save(part, d, keep):
        if d is None: return
        d = {**d, 'm_VariantInfoMap': [x for x in d['m_VariantInfoMap'] if keep(x)]}; used = {k: {g[k] for x in d['m_VariantInfoMap'] for g in x['second']['graphicsStateInfoSet']} for k in ('vertexLayout', 'renderPass', 'renderState')}
        for k, m in (('vertexLayout', 'm_VertexLayoutInfoMap'), ('renderPass', 'm_RenderPassInfoMap'), ('renderState', 'm_RenderStateMap')):
            slim = [x for x in d[m] if x['first'] in used[k]]
            if {x['first'] for x in slim} >= used[k]: d[m] = slim
        n[part] = sum(len(x['second']['graphicsStateInfoSet']) for x in d['m_VariantInfoMap'])
        if n[part]: json.dump(d, open(f'{LISTS}/{tier}_{part}.graphicsstate', 'w'), separators=(',', ':'))
    save('menu', merge(sorted(glob.glob(f'{WORK}/run_*/states/{tier}_menu.graphicsstate'))), lambda x: True); save('shared', merge(sorted(glob.glob(f'{WORK}/run_*/states/{tier}.graphicsstate'))), lambda x: uses[key(x)] > 1)
    for m, d in every.items(): save(SCENE.get(m, m), d, lambda x: uses[key(x)] == 1)
    return n
SCENE = {'range': 'Practice_Range'}

def texts(app, jobs):
    """The shader texts behind the lists of every tier, in the order the engine asks for them (ShaderTexts.cs). The finished app starts once per tier with the watcher inside, up to a menu that has everything ready."""
    lib = f'{ROOT}/{WORK}/watch.dylib'; subprocess.run(['clang', '-arch', 'arm64', '-dynamiclib', '-O2', '-fobjc-arc', '-fvisibility=hidden', '-framework', 'Metal', '-framework', 'Foundation', 'Tools/native/shaderwatch/hs_shaderwatch.m', '-o', lib], check=True)
    for t in TIERS:
        if os.path.exists(f'{LISTS}/{t}.texts'): os.remove(f'{LISTS}/{t}.texts')  # those of an older recording would be taken for the engine's
    game = f'{WORK}/HARDSCOPE.app'; shutil.copyfile(f'{app}/Contents/Frameworks/UnityPlayer.dylib', f'{game}/Contents/Frameworks/UnityPlayer.dylib'); put(game, False); done = {}
    for t, name in enumerate(TIERS):
        out = f'{ROOT}/{WORK}/texts_{name}_{os.getpid()}'; os.makedirs(out)
        subprocess.run([f'{game}/Contents/MacOS/HARDSCOPE', '-batchmode', '-force-gfx-jobs', 'native', '-scenario', 'WarmupOnly', '-hsTier', str(t), '-hsScreen', '1152x744', '-hsOut', out, '-hsSeconds', '240', '-logFile', out + '/player.log'], env={**os.environ, 'DYLD_INSERT_LIBRARIES': lib, 'HS_SHADERWATCH': out + '/watch.tsv', 'HS_SHADERTEXT': out}, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=1200)
        seen = {}
        ends = sorted((os.path.getmtime(f), os.path.basename(f)[:-5]) for f in glob.glob(out + '/*.done')); parts = {n: [] for _, n in ends}
        for f in sorted(glob.glob(out + '/*.metal')):
            b = open(f, 'rb').read()
            if b in seen: continue
            seen[b] = 1; at = os.path.getmtime(f); part = next((n for t, n in ends if at <= t), None)
            if part: parts[part].append(b)
        pack = struct.pack('<i', len(parts)) + b''.join(struct.pack('<i', len(n.encode())) + n.encode() + struct.pack('<i', len(l)) for n, l in parts.items())
        for l in parts.values():
            for b in l: head, _, body = b.partition(b'\n'); pack += struct.pack('<ii', len(body), len(head)) + head + body
        if len(seen) < 50: sys.exit(f'STOPPED: only {len(seen)} shader texts on {name}, look at {out}')
        open(f'{LISTS}/{name}.texts', 'wb').write(gzip.compress(pack, 9, mtime=0)); done[name] = ' '.join(f'{n} {len(l)}' for n, l in parts.items()); odd = [l for l in open(out + '/watch.tsv', errors='replace') if 'other options' in l]
        if odd: print('CARE: the engine compiles with other options now, ShaderTexts.cs has to follow:', odd[0][:300])
    print(f'shader texts on High: {done["High"]}; ' + ', '.join(f'{t} {os.path.getsize(f"{LISTS}/{t}.texts") / 1e6:.1f} MB' for t in done))

def again(a):
    """Only the shader texts, for the lists that are there."""
    app = a[0].rstrip('/'); recorder(app); texts(app, 1); metas(); put(app)

def lists(a):
    """Lists and texts from the recordings of the last run (record --keep)."""
    app = a[0].rstrip('/'); recorder(app); finish(app, [os.path.basename(d)[4:] for d in sorted(glob.glob(f'{WORK}/run_*')) if not d.endswith('run_range')])

def record(a):
    keep = '--keep' in a; a = [x for x in a if x != '--keep']; jobs = int(opt(a, '--jobs', '2')); cat = open(glob.glob('Assets/Game/*/Resources/MapCatalog.asset')[0]).read(); maps = (opt(a, '--maps') or ','.join(re.findall(r'scene: (\w+)', cat))).split(','); without = (opt(a, '--without') or '').split(','); maps = [m for m in maps if m not in without]
    app = a[0].rstrip('/') if a else 'Build/HARDSCOPE.app'
    if not os.path.isdir(app): sys.exit(f'No app at {app}')
    began = time.time(); game, at = recorder(app); todo = [(m, f'tour@{m}') for m in maps] + [('range', 'range@Practice_Range')]; busy = {}; failed = []
    for f in glob.glob(f'{WORK}/run_*'): shutil.rmtree(f, ignore_errors=True)
    def hush():
        try: return float(open(f'{where.WORK}/quiet').read().split()[1]) > time.time()  # somebody measures, or the owner plays
        except (OSError, ValueError, IndexError): return False
    while todo or busy:
        while todo and len(busy) < jobs and (os.environ.get('HS_ALONE') or not hush()):
            m, plan = todo.pop(0); out = f'{ROOT}/{WORK}/run_{m}'; os.makedirs(out)
            busy[m] = (subprocess.Popen([f'{game}/Contents/MacOS/HARDSCOPE', '-batchmode', '-scenario', 'Matrix', '-hsPlan', plan, '-hsScreen', '1152x744', '-hsTurn', '24', '-hsFixed', '60', '-hsTrace', out + '/states', '-hsFlush', at, '-hsOut', out, '-hsSeconds', '600', '-logFile', out + '/player.log'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True), time.time(), out)
        for m, (p, t, out) in list(busy.items()):
            if p.poll() is None and time.time() - t < 1800: continue
            if p.poll() is None: p.kill()
            del busy[m]; log = open(out + '/player.log', errors='replace').read() if os.path.exists(out + '/player.log') else ''; n = re.findall(r'shader states (\w+): (\d+) variants, (\d+) states', log)
            print(f'{m}: {time.time() - t:.0f} s, ' + (', '.join(f'{k} {s}' for k, _, s in n) or 'NOTHING RECORDED') + ''.join('\n   ' + l[:200] for l in sorted(set(re.findall(r'^\[HS\] FAIL (?!.*MB more textures).*', log, re.M)))[:4]), flush=True)
            if not n or all(int(s) == 0 for _, _, s in n): failed.append(m)
        time.sleep(1)
    if failed: sys.exit(f'STOPPED: nothing recorded on {", ".join(failed)}. Logs in {WORK}/run_*/player.log. The old lists stay.')
    finish(app, maps); print(f'{(time.time() - began) / 60:.0f} min')
    if not keep: shutil.rmtree(WORK, ignore_errors=True); shutil.rmtree(run('getconf', 'DARWIN_USER_CACHE_DIR').stdout.strip() + '/game.hardscope.record', ignore_errors=True)

def finish(app, maps):
    """From the recordings to the lists, the texts and the app."""
    os.makedirs(LISTS, exist_ok=True); commit = f'{app}/Contents/Resources/Data/StreamingAssets/commit.txt'
    for f in glob.glob(f'{LISTS}/*.graphicsstate'): os.remove(f)
    count = {t: split(t, maps + ['range']) for t in TIERS}
    json.dump({'when': time.strftime('%Y-%m-%d %H:%M'), 'game': open(commit).read().strip() if os.path.exists(commit) else '?', 'maps': maps, 'programs': {t: sum(n.values()) for t, n in count.items()}, 'made of': fingerprint()}, open(f'{LISTS}/info.json', 'w'), indent=1)
    print('programs on High: ' + ', '.join(f'{k} {v}' for k, v in count['High'].items())); texts(app, 1)
    for f in glob.glob(f'{LISTS}/*.meta'):
        if not os.path.exists(f[:-5]): os.remove(f)
    metas(); put(app)

if __name__ == '__main__':
    a = sys.argv[1:]
    if not a or a[0] not in ('record', 'check', 'put', 'texts', 'lists'): sys.exit(__doc__)
    if a[0] == 'record': record(a[1:])
    elif a[0] == 'texts': again(a[1:])
    elif a[0] == 'lists': lists(a[1:])
    elif a[0] == 'put': put(a[1].rstrip('/'))
    else: sys.exit(check(a[1].rstrip('/') if len(a) > 1 else None))
