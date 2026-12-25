"""Builds every game sound from Tools/audio/*.py into Assets/Game/Audio/Clips/<cue id>/NN.wav|ogg.
  <venv python> Tools/audio/build.py [regex on cue path] [--jobs 8]      only sounds whose path matches; stale files of those cues are removed
Then: python3 -I Tools/u.py method Hardscope.EditorTools.SoundBankBuilder.Build      and check with Tools/audio/check.py
Sources: The Free Firearm Sound Library and the Freesound clips in sources.json (fetch with Tools/assets/freesound.py get <ids>)."""
import sys, os, re, importlib, traceback
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from multiprocessing import Pool
MODULES = ['guns', 'feedback', 'foley', 'world', 'glass', 'undead', 'ambience', 'music', 'whitehouse', 'whplaces', 'whruin']
LOOP = re.compile(r'loop|music/(menu|zombies)|amb/(drydock|outpost|blackridge|highline)(_in)?/|amb/(fire|steam)/|perk_idle|power_hum|music/wh_(house|butler|gardener|general|finale)/|amb/wh_(state|snow|west|west_on|east|bunker|bunker_on|tunnel|upstairs|1814|1814_in|morning)/|quest/(clock_tick|canvas_burn|lantern_low|phone_ring|phone_static|brazier_burn|brazier_low|valve_gurgle)/|wh/(chandelier_winch|burster_hiss|burster_gas|tray_fly|gardener_drag|general_fire|pane_wind|curtain|drip|barrel_fire|lamp_swing)/|quest/(box_[123]|boy_pant)/')
OUT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Audio', 'Clips'))
def jobs(rx=''):
    J = []
    for m in MODULES:
        if os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), m + '.py')): J += [(p, m, f.__name__, a) for p, f, a in importlib.import_module(m).build(OUT) if re.search(rx, p)]
    return J
def run(j):
    from dsp import np, write, db, n_, fade, hp, touched
    p, m, f, a = j; touched.clear()
    try:
        x = getattr(importlib.import_module(m), f)(*a)
        if x is None: return p, 'skipped (source missing)', []
        loop = bool(LOOP.search(p)); x = x - x.mean(0) if loop else hp(x, 22) if len(x) > n_(.05) else x
        if not p.endswith('.ogg') and not loop and len(x) > n_(.05):   # drop inaudible ends
            e = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); k = np.nonzero(e > np.abs(x).max() * db(-62))[0]; x = fade(x[:min(len(x), k[-1] + n_(.02))], 0, .012)
        write(os.path.join(OUT, p), x); return p, None, sorted(touched)
    except Exception: return p, traceback.format_exc(limit=3), []
def credits(R):
    """used.json: which recording went into which sound. credits.json lists exactly those people, no more and no less."""
    import json, fcntl; here = os.path.dirname(os.path.abspath(__file__)); U = os.path.join(here, 'used.json'); C = os.path.join(here, '..', 'assets', 'credits.json'); used = json.load(open(U)) if os.path.exists(U) else {}
    used.update({p: ids for p, e, ids in R if not e}); used = {p: i for p, i in used.items() if i and os.path.exists(os.path.join(OUT, p))}; json.dump(used, open(U, 'w'), indent=0, sort_keys=True); src = json.load(open(os.path.join(here, 'sources.json'))); ids = {i for v in used.values() for i in v}
    with open(C + '.lock', 'w') as lk:
        fcntl.flock(lk, fcntl.LOCK_EX); d = {k: v for k, v in json.load(open(C)).items() if not k.startswith('freesound:')}
        for i in ids: m = src[i]; d['freesound:' + i] = dict(title=m['title'], author=m['author'], url=f'https://freesound.org/s/{i}/', license=m['license'], source='Freesound (LAION mirror)')
        json.dump(d, open(C, 'w'), indent=1, sort_keys=True, ensure_ascii=False)
    print(len(ids), 'recordings credited')
if __name__ == '__main__':
    a = sys.argv[1:]; n = int(a[a.index('--jobs') + 1]) if '--jobs' in a else 8; rx = a[0] if a and not a[0].startswith('--') else ''; J = jobs(rx); made = {j[0] for j in J}
    with Pool(n) as pool: R = pool.map(run, J, chunksize=1)
    bad = [(p, e) for p, e, _ in R if e]
    for d in sorted({os.path.dirname(p) for p, _ in bad}): e = [e for p, e in bad if os.path.dirname(p) == d]; print('PROBLEM', d, len(e), e[0])
    for d in {os.path.dirname(p) for p in made}:
        for f in (os.listdir(os.path.join(OUT, d)) if os.path.isdir(os.path.join(OUT, d)) else []):
            q = f'{d}/{f}'
            if not f.endswith('.meta') and os.path.isfile(os.path.join(OUT, q)) and q not in made: os.remove(os.path.join(OUT, q)); print('removed', q)
    credits(R); print(len(J) - len(bad), 'sounds built,', len(bad), 'problems')
