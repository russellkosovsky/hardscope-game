"""CC0 / CC-BY recordings from Freesound, through the open LAION mirror on Hugging Face. It stores the licence and author of every clip and needs no account.
  search:  python3 -I freesound.py search "regex on title" ["regex on title or tags"] [--cc0] [--n 60]
  fetch:   python3 -I freesound.py get <id> [...]             -> $HS_RAW/freesound/<id>.flac (48 kHz mono)
Clips used by the game are listed in Tools/audio/sources.json, so 'get' works for those without the index.
The index (about 395,000 licensed titles) is built once:  <venv python> freesound.py index <folder with pyarrow>
Do not scrape freesound.org, opengameart.org, bigsoundbank.com or kenney.nl: their robots.txt files turn automated clients away."""
import sys, os, re, gzip, struct, io, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
SET = 'benjamin-paine/freesound-laion-640k'; API = 'https://datasets-server.huggingface.co'; DIR = RAW + '/freesound'; INDEX = DIR + '/index.json.gz'
USED = os.path.join(ROOT, 'Tools', 'audio', 'sources.json'); LIC = ['CC0 1.0', 'CC BY 4.0', 'CC BY 3.0']   # classes 0-2 of the data set; the rest are non-commercial and never indexed

def rows(): return json.load(gzip.open(INDEX))   # [row, id, title, tags, author, licence class]
def search(a, b='', cc0=False, n=60):
    a = re.compile(a, re.I); b = re.compile(b, re.I); r = [x for x in rows() if a.search(x[2]) and b.search(x[2] + ' ' + x[3]) and (not cc0 or x[5] == 0)]; print(len(r), 'matches')
    for x in r[:n]: print(x[1], '|', x[2][:80], '|', LIC[x[5]], '|', x[4], '|', x[3][:100])
def row(n):
    """One request every 2.5 s; waits a minute and longer when the server says it is busy."""
    for wait in (60, 120, 240, 480, 0):
        time.sleep(2.5); r = subprocess.run(['curl', '-sL', '--connect-timeout', '15', '-m', '60', '-A', UA, '-w', '\n%{http_code}', f'{API}/rows?dataset={SET}&config=default&split=train&offset={n}&length=1'], capture_output=True, text=True).stdout; body, code = r.rsplit('\n', 1)
        if code == '200': return json.loads(body)['rows'][0]['row']
        if code != '429' and not code.startswith('5'): return None
        time.sleep(wait)
def get(ids):
    used = json.load(open(USED)) if os.path.exists(USED) else {}; need = [i for i in ids if i not in used]
    if need: used.update({str(x[1]): dict(row=x[0], title=x[2].rstrip('.'), author=x[4], license=LIC[x[5]]) for x in rows() if str(x[1]) in need})
    os.makedirs(DIR, exist_ok=True); sure = set(open(DIR + '/verified.txt').read().split()) if os.path.exists(DIR + '/verified.txt') else set()
    for i in ids:
        m = used.get(i); out = f'{DIR}/{i}.flac'
        if not m: print('SKIP (licence/missing)', i); continue
        if i not in sure or not os.path.exists(out):
            w = row(m['row'])
            if not w or str(w['freesound_id']) != i or w['license'] > 2: print('FAILED (row does not match)', i, flush=True); continue
            if os.path.exists(out): os.remove(out)
            if not curl(w['audio'][0]['src'], out): continue
            open(DIR + '/verified.txt', 'a').write(i + '\n')   # the row's own id matched
        credit('freesound:' + i, title=m['title'], author=m['author'], url=f'https://freesound.org/s/{i}/', license=m['license'], source='Freesound (LAION mirror)')
    ok = [i for i in ids if os.path.exists(f'{DIR}/{i}.flac')]; print(len(ok), 'of', len(ids), 'clips ok'); return ok

class Sparse(io.RawIOBase):
    """A big remote file of which only a few byte ranges were downloaded."""
    def __init__(s, size): s.size = size; s.parts = []; s.pos = 0
    def seek(s, o, w=0): s.pos = o if w == 0 else s.pos + o if w == 1 else s.size + o; return s.pos
    def tell(s): return s.pos
    def readable(s): return True
    def seekable(s): return True
    def readinto(s, b):
        for o, d in s.parts:
            if o <= s.pos and s.pos + len(b) <= o + len(d): b[:] = d[s.pos - o:s.pos - o + len(b)]; s.pos += len(b); return len(b)
        raise IOError('range not downloaded')
    def read(s, n=-1): b = bytearray(s.size - s.pos if n < 0 else n); s.readinto(b); return bytes(b)
def index(pyarrow_dir):
    """Reads only the text columns of each parquet shard with range requests (tens of MB instead of 600 GB)."""
    sys.path.insert(0, pyarrow_dir); import pyarrow.parquet as pq
    tmp = DIR + '/tmp'; os.makedirs(tmp, exist_ok=True); shards = [(s['url'], s['size']) for s in curl_json(f'{API}/parquet?dataset={SET}')['parquet_files'] if s['split'] == 'train']; out = []; base = 0
    def batch(jobs):
        opts = 'silent\nlocation\nretry = 3\nconnect-timeout = 15\nmax-time = 120\nwrite-out = "%{filename_effective}\\t%{url_effective}\\n"\n'
        open(tmp + '/cfg', 'w').write('next\n'.join(f'url = "{u}"\nrange = "{r}"\noutput = "{o}"\n{opts}' for u, r, o in jobs))
        return dict(l.split('\t') for l in subprocess.run(['curl', '-Z', '--parallel-max', '10', '-K', tmp + '/cfg'], capture_output=True, text=True).stdout.splitlines())
    for i in range(0, len(shards), 48):
        grp = list(enumerate(shards[i:i + 48], i)); eff = batch([(u, '-65536', f'{tmp}/f{n}') for n, (u, z) in grp]); files = {}; jobs = []
        for n, (u, z) in grp:
            t = open(f'{tmp}/f{n}', 'rb').read(); f = Sparse(z); f.parts.append((z - len(t), t)); m = pq.read_metadata(f); files[n] = (m, f)
            for g in range(m.num_row_groups): c = m.row_group(g); a = c.column(1).dictionary_page_offset or c.column(1).data_page_offset; jobs.append((eff.get(f'{tmp}/f{n}', u), f'{a}-{min(c.column(c.num_columns - 1).data_page_offset + 4096, z - 1)}', f'{tmp}/c{n}_{g}', n, a))
        batch([j[:3] for j in jobs])
        for u, r, o, n, a in jobs: files[n][1].parts.append((a, open(o, 'rb').read()))
        for n, (m, f) in files.items():
            for k, r in enumerate(pq.ParquetFile(f, metadata=m).read(columns=['title', 'tags', 'username', 'freesound_id', 'license']).to_pylist()):
                if r['license'] <= 2: out.append([base + k, r['freesound_id'], r['title'] or '', ','.join(r['tags'] or []), r['username'] or '', r['license']])
            base += m.num_rows
        for x in os.listdir(tmp): os.remove(tmp + '/' + x)
        print(i, len(out), flush=True)
    json.dump(out, gzip.open(INDEX, 'wt'), ensure_ascii=False)
if __name__ == '__main__':
    a = [x for i, x in enumerate(sys.argv[1:], 1) if x not in ('--cc0', '--n') and sys.argv[i - 1] != '--n']
    if a[0] == 'search': search(a[1], a[2] if len(a) > 2 else '', '--cc0' in sys.argv, int(sys.argv[sys.argv.index('--n') + 1]) if '--n' in sys.argv else 60)
    elif a[0] == 'index': index(a[1])
    else: get(a[1:])
