"""Fetch CC0 / CC-BY Sketchfab models (GLB) through the open Objaverse mirror, with attribution.
  search:  python3 -I objaverse.py search "jersey barrier" [--anim] [--n 25]
  fetch:   python3 -I objaverse.py get <uid> [<uid> ...]      -> $HS_RAW/objaverse/<uid>/model.glb + info.json
Only 'by' and 'cc0' licences are ever returned. Skip anything that is clearly ripped from another game or uses its brand."""
import sys, os, gzip, json, glob, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
from concurrent.futures import ThreadPoolExecutor
from multiprocessing import Pool
DL = WORK + '/dl'
META = DL + '/objaverse_meta'
def _scan(a):
    p, rx, anim = a; out = []
    for uid, m in json.load(gzip.open(p)).items():
        if m.get('license') not in ('by', 'cc0'): continue
        if anim and not (m.get('animationCount') or 0): continue
        s = (m.get('name') or '') + ' | ' + ' '.join(t.get('name', '') for t in (m.get('tags') or []))
        if re.search(rx, s, re.I):
            g = (m.get('archives') or {}).get('glb') or {}
            out.append((m.get('likeCount') or 0, uid, m.get('name'), m['license'], (m.get('user') or {}).get('username'), m.get('faceCount'), m.get('animationCount'), round((g.get('size') or 0) / 1048576, 1), g.get('textureMaxResolution'), re.sub(r'\s+', ' ', m.get('description') or '')[:120]))
    return out
def search(rx, anim=False, n=25):
    with Pool(8) as p: r = [x for l in p.map(_scan, [(f, rx, anim) for f in sorted(glob.glob(META + '/*.gz'))]) for x in l]
    r.sort(reverse=True); print(len(r), 'matches')
    for l, uid, name, lic, user, f, a, mb, t, d in r[:n]: print(f'{uid} | {name} | {lic} | {user} | faces {f} | anim {a} | {mb}MB | tex {t} | likes {l} | {d}')
def _meta(want):
    want = set(want); out = {}
    for p in glob.glob(META + '/*.gz'):
        if not want: break
        d = json.load(gzip.open(p))
        for u in list(want):
            if u in d: out[u] = d[u]; want.discard(u)
    return out
def get(uids):
    paths = json.load(gzip.open(DL + '/object-paths.json.gz')); meta = _meta(uids)
    def one(u):
        m = meta.get(u)
        if not m or m.get('license') not in ('by', 'cc0') or u not in paths: print('SKIP (licence/missing)', u); return
        d = f'{RAW}/objaverse/{u}'
        if curl('https://huggingface.co/datasets/allenai/objaverse/resolve/main/' + paths[u], d + '/model.glb'):
            user = m.get('user') or {}
            info = dict(title=m.get('name'), author=user.get('displayName') or user.get('username'), author_url=user.get('profileUrl'), url=m.get('viewerUrl') or 'https://sketchfab.com/3d-models/' + u, license='CC0 1.0' if m['license'] == 'cc0' else 'CC BY 4.0', source='Sketchfab via Objaverse', description=(m.get('description') or '')[:600])
            json.dump(info, open(d + '/info.json', 'w'), indent=1, ensure_ascii=False)
            credit('sketchfab:' + u, **{k: v for k, v in info.items() if k != 'description'}); print('ok', u, m.get('name'))
    with ThreadPoolExecutor(6) as ex: list(ex.map(one, uids))
if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'search':
        n = int(a[a.index('--n') + 1]) if '--n' in a else 25; search(a[1], '--anim' in a, n)
    else: get(a[1:])
