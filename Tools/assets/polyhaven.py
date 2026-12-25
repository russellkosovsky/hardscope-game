"""Fetch CC0 assets from Poly Haven.
  search:  python3 -I polyhaven.py search textures|models|hdris "concrete wall"
  texture: python3 -I polyhaven.py tex <id> [--res 2k]    -> $HS_RAW/polyhaven/tex/<id>/{diff,nor,arm,disp}.*  (nor is OpenGL / Y+)
  model:   python3 -I polyhaven.py model <id> [--res 2k]  -> $HS_RAW/polyhaven/model/<id>/<id>.gltf + bin + textures
  hdri:    python3 -I polyhaven.py hdri <id> [--res 4k]   -> $HS_RAW/polyhaven/hdri/<id>.exr"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
from concurrent.futures import ThreadPoolExecutor
API = 'https://api.polyhaven.com'
def _credit(i, kind): credit(f'polyhaven:{i}', title=i, author='Poly Haven', url=f'https://polyhaven.com/a/{i}', license='CC0 1.0', source='Poly Haven ' + kind)
def search(kind, words):
    d = curl_json(f'{API}/assets?type={kind}'); w = words.lower().split(); r = []
    for k, v in d.items():
        s = ' '.join([k, v.get('name', '')] + v.get('tags', []) + v.get('categories', [])).lower()
        if all(x in s for x in w): r.append((v.get('download_count', 0), k, v.get('name'), v.get('categories')))
    for c, k, n, cat in sorted(r, reverse=True)[:40]: print(k, '|', n, '|', ', '.join(cat[:6]))
    print(len(r), 'matches')
def _pick(node, res, exts):
    r = node.get(res) or node.get('2k') or node.get('1k') or next(iter(node.values()))
    for e in exts:
        if e in r: return r[e]['url'], e
    e = next(iter(r)); return r[e]['url'], e
def tex(i, res='2k'):
    f = curl_json(f'{API}/files/{i}'); d = f'{RAW}/polyhaven/tex/{i}'; jobs = []
    for key, name, ex in (('Diffuse', 'diff', ['jpg', 'png']), ('nor_gl', 'nor', ['png', 'jpg']), ('arm', 'arm', ['jpg', 'png']), ('Displacement', 'disp', ['png', 'jpg']), ('Rough', 'rough', ['jpg', 'png']), ('AO', 'ao', ['jpg', 'png'])):
        if key in f and not (name in ('rough', 'ao') and 'arm' in f):
            u, e = _pick(f[key], res, ex); jobs.append((u, f'{d}/{name}.{e}'))
    with ThreadPoolExecutor(6) as ex: ok = all(ex.map(lambda j: curl(*j), jobs))
    _credit(i, 'texture'); print('ok' if ok else 'PARTIAL', d)
def model(i, res='2k'):
    f = curl_json(f'{API}/files/{i}'); n = f['gltf'].get(res) or f['gltf'].get('2k') or f['gltf']['1k']; g = n['gltf']; d = f'{RAW}/polyhaven/model/{i}'
    jobs = [(g['url'], f'{d}/{i}.gltf')] + [(v['url'], f'{d}/{k}') for k, v in g.get('include', {}).items()]
    with ThreadPoolExecutor(6) as ex: ok = all(ex.map(lambda j: curl(*j), jobs))
    _credit(i, 'model'); print('ok' if ok else 'PARTIAL', d)
def hdri(i, res='4k'):
    f = curl_json(f'{API}/files/{i}')['hdri']; n = f.get(res) or f['2k']; e = 'exr' if 'exr' in n else 'hdr'
    ok = curl(n[e]['url'], f'{RAW}/polyhaven/hdri/{i}.{e}'); _credit(i, 'HDRI'); print('ok' if ok else 'FAILED', i)
if __name__ == '__main__':
    a = sys.argv[1:]; res = a[a.index('--res') + 1] if '--res' in a else None
    ids = [x for j, x in enumerate(a[1:], 1) if x != '--res' and a[j - 1] != '--res']
    if a[0] == 'search': search(a[1], ' '.join(a[2:]))
    else:
        fn = {'tex': tex, 'model': model, 'hdri': hdri}[a[0]]
        for i in ids: fn(i, res) if res else fn(i)
