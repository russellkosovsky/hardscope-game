#!/usr/bin/env python3
"""The overview site: films and pictures of the game to watch and to mark, and the pages around them. Everything stays on this Mac: it listens on 127.0.0.1 only and uses nothing from the network.
  python3 -I Tools/review/serve.py --start [--open]     starts it in the background, where it stays when the window is closed; --open shows it in the browser
  python3 -I Tools/review/serve.py --stop | --restart | --status
  python3 -I Tools/review/serve.py                      runs it in this window until Ctrl+C
  python3 -I Tools/review/serve.py --now "text"         writes on the page Now how it is going, for the owner (without a text: what stands there)
  python3 -I Tools/review/serve.py --notes [all]        prints what the owner wants fixed, for agents (all: every note)
  python3 -I Tools/review/serve.py --perks              prints what the owner chose on the page about the perks (/perks)
  python3 -I Tools/review/serve.py --export [path]      a copy to give away: one file with the pictures (path ends in .html, or none is named), or a folder with the films as well (any other path, or --films)
                                                        --only W,G03 and --without Z choose chapters and numbers, --with-marks takes the owner's marks along
  python3 -I Tools/review/serve.py --import-marks file  the marks that a friend sent back from a copy (- reads them from what is piped in, --name says from whom)
All of them take --port (8321) and the folder with the pictures: Review/ next to Tools, reels/<date>_<commit>/<number>.json with its pictures (docs/REVIEW_REEL.md). Notes go to Review/notes.json, the moments they are pinned to as pictures to Review/notes/.
How to use all of it: README.md, which is also the page /guide. /story shows docs/making-of/README.md, /session the numbers of the session (docs/making-of/session.html).
The page about the perks of the zombies mode is perks.html with its texts, numbers and signs in perks/; the choices go to Review/perks.json."""
import argparse, glob, http.client, json, os, re, shlex, shutil, signal, socket, socketserver, subprocess, sys, threading, time, urllib.parse, webbrowser, zlib
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
TITLE, SITE = 'HARDSCOPE Overview', 'the overview site'  # its name, only here: the pages and all answers take it from this line
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import now, share; from share import FONTS, HERE, REPO, much, read
STORY = f'{REPO}/docs/making-of'; SESSION = f'{STORY}/session.html'
WHAT = 'Tools/review/serve.py'; START = f'python3 -I {WHAT} --start'; OPEN = os.environ.get('HS_OPEN', '/usr/bin/open')  # WHAT is how one of ours is known, by its /health or by its command line
PAGES = {'/': ('Review', f'{HERE}/page.html'), '/now': ('Now', f'{HERE}/now.html'), '/perks': ('Perks', f'{HERE}/perks.html'), '/session': ('Session', SESSION), '/story': ('Story', f'{HERE}/story.html'), '/guide': ('Guide', f'{HERE}/story.html')}  # in the order of the bar
TYPES = {'.html': 'text/html; charset=utf-8', '.json': 'application/json', '.mp4': 'video/mp4', '.jpg': 'image/jpeg', '.ttf': 'font/ttf', '.png': 'image/png', '.gif': 'image/gif', '.jpeg': 'image/jpeg', '.md': 'text/markdown; charset=utf-8'}
NAME = r'[\w.+-]+'; ABOUT = 'The owner\'s marks and notes, newest first. mark: love, fine or fix (fix: change it, then shoot the number again). A pin is a remark on one spot of one moment: seconds and frame (counted from 0) in the clip, x and y from 0 (left, top) to 1 (right, bottom), picture: that moment with the spot circled.'
CHOICES = {'perks': ('keep', 'change', 'remove'), 'ideas': ('want', 'maybe', 'no'), 'wishes': ('yes', 'later', 'no'), 'carry': ('four', 'six', 'eight', 'all')}
CHOSEN = 'What the owner chose on the page about the perks (http://127.0.0.1:8321/perks). perks: mark keep, change or remove, name: the name and the brand line for the sign, own: a name the owner typed, it goes before the other. ideas: want, maybe or no. wishes: yes, later or no. carry: how many perks one may carry. note: the owner\'s own words.'
LOCK = threading.Lock()

def notes():
    try: return json.load(open(f'{ROOT}/notes.json', encoding='utf-8'))['notes']
    except FileNotFoundError: return {}
def chosen():
    try: return json.load(open(f'{ROOT}/perks.json', encoding='utf-8'))['choices']
    except FileNotFoundError: return {k: {} for k in CHOICES}
def friends():
    """name -> number -> mark, note and pins that this friend has sent back from a copy."""
    try: return json.load(open(f'{ROOT}/friends.json', encoding='utf-8'))['friends']
    except FileNotFoundError: return {}
def write(name, data):
    """All of it or nothing, whatever happens in between."""
    tmp = f'{ROOT}/.{name}.{os.getpid()}'
    with open(tmp, 'w', encoding='utf-8') as f: json.dump(data, f, indent=1, ensure_ascii=False); f.write('\n'); f.flush(); os.fsync(f.fileno())
    os.replace(tmp, f'{ROOT}/{name}.json')
def reels(plain=False):
    """number -> its versions, newest first. plain: with the names of the files instead of their addresses."""
    out = {}
    for p in glob.glob(f'{ROOT}/reels/*/*.json'):
        try: i = json.load(open(p, encoding='utf-8')); d = os.path.dirname(p); i['reel'] = os.path.basename(d); stamp = int(os.path.getmtime(f'{d}/{i["file"]}')); i.update({} if plain else {k: urllib.parse.quote(f'reels/{i["reel"]}/{i[k]}') + f'?v={stamp}' for k in ('file', 'small', 'poster')}); i['shot']
        except (OSError, ValueError, KeyError): continue  # still being written
        out.setdefault(i['number'], []).append(i)
    for v in out.values(): v.sort(key=lambda i: i['shot'], reverse=True)
    return out
def save(n):
    """One note from the page: {number, reel, title, file, mark, note, pins}. Replaces what was there for this number and reel."""
    if not (re.fullmatch(NAME, n['number']) and re.fullmatch(NAME, n['reel'])): raise ValueError('name')
    with LOCK:
        all_ = notes(); mine = [x for x in all_.get(n['number'], []) if x['reel'] != n['reel']]
        entry = {k: n[k] for k in ('reel', 'title', 'mark', 'note', 'pins')}; entry['file'] = f'reels/{n["reel"]}/{n["file"]}'; entry['changed'] = time.strftime('%Y-%m-%dT%H:%M:%S')
        if n['mark'] or n['note'] or n['pins']: mine.append(entry)
        all_[n['number']] = sorted(mine, key=lambda x: x['reel'], reverse=True); all_ = {k: all_[k] for k in sorted(all_) if all_[k]}
        write('notes', {'about': ABOUT, 'notes': all_})
def choose(c):
    """One choice from the page about the perks: {group, id, title, mark, name, line, own, note}. Replaces what was there for it."""
    words = {k: c[k] for k in ('title', 'mark', 'name', 'line', 'own', 'note')}
    if not (re.fullmatch(NAME, c['id']) and c['mark'] in ('', *CHOICES[c['group']]) and all(isinstance(v, str) for v in words.values())): raise ValueError('choice')
    with LOCK:
        all_ = {**{k: {} for k in CHOICES}, **chosen()}; all_[c['group']].pop(c['id'], None)
        if any(words[k] for k in ('mark', 'name', 'own', 'note')): all_[c['group']][c['id']] = {**words, 'changed': time.strftime('%Y-%m-%dT%H:%M:%S')}
        write('perks', {'about': CHOSEN, 'choices': all_})

# The session in numbers can be counted anew from its page: Tools/making_of writes into Review/session, and of the two the one that was counted later is shown.
counting = dict(running=False, since=None, error=None)
def counted(file):
    try: return json.loads(read(f'{os.path.dirname(file)}/session.json')).get('counted', 0)
    except (OSError, ValueError): return 0
def session(): return max((f for f in (SESSION, f'{ROOT}/session/session.html') if os.path.exists(f)), key=counted, default=SESSION)
def count():
    try: r = subprocess.run([sys.executable, '-I', f'{REPO}/Tools/making_of/build.py', '--out', f'{ROOT}/session'], cwd=REPO, capture_output=True, text=True, timeout=180); error = ((r.stdout + r.stderr).strip().splitlines() or ['It ended without a word'])[-1] if r.returncode else None
    except (OSError, subprocess.TimeoutExpired) as e: error = 'It took longer than three minutes and was stopped' if isinstance(e, subprocess.TimeoutExpired) else str(e)
    counting.update(running=False, error=error)
def page(path):
    name, file = PAGES[path]; file = session() if path == '/session' else file; there = [(k, n) for k, (n, f) in PAGES.items() if os.path.exists({'/story': f'{STORY}/README.md', '/session': session()}.get(k, f))]
    return share.dress(file, TITLE if path == '/' else f'{name} | {TITLE}', dict(title=TITLE, site=SITE, pages=there, here=path, start=START, home=shlex.quote(REPO)))
def stamp():
    """Another number whenever a film or a picture comes or goes: the pages ask for it every few seconds, and for the rest only when it has changed."""
    seen = [os.stat(f).st_mtime_ns for f in glob.glob(f'{ROOT}/friends.json')]
    for d in sorted(glob.glob(f'{ROOT}/reels/*/')):
        with os.scandir(d) as files: seen += sorted((f.name, f.stat().st_mtime_ns) for f in files if f.name.endswith('.json'))
    return zlib.crc32(repr(seen).encode())
def health(all_):
    """What the server says about itself: for --stop and --status, for the bar on every page, and (all) for its menu."""
    return dict(what=WHAT, name=TITLE, pid=os.getpid(), port=PORT, folder=ROOT, version=VERSION, started=STARTED, stamp=stamp(), **(dict(size=much(now.weight(ROOT)), free=much(shutil.disk_usage(ROOT).free)) if all_ else {}))

def lines():
    """What the lead has written for the page Now, the newest first."""
    try: return json.load(open(f'{ROOT}/now.json', encoding='utf-8'))['lines']
    except FileNotFoundError: return []
def welcome(text, name=''):
    """Puts the marks of a friend beside the owner's. What the same friend has sent earlier is replaced."""
    said, marks = share.read_marks(text, {n: v[0]['kind'] for n, v in reels().items()}); name = (name or said or 'Friend').strip()[:40]
    if not marks: raise ValueError('There are no marks in this text. It is the one that “Send my marks back” gives in a copy')
    with LOCK: write('friends', {'about': 'Marks that friends made in a copy of the site and sent back. They stand beside the owner\'s and are never mixed into them.', 'friends': {**friends(), name: dict(came=time.strftime('%Y-%m-%dT%H:%M:%S'), marks=marks)}})
    return dict(name=name, numbers=len(marks))
copying = dict(running=False)  # the copy that is being made for the page, and how far it is
def export(path='', films=False, tell=None, **what):
    """Writes a copy to give away and says where it is."""
    path = os.path.abspath(path or f'{ROOT}/exports/{TITLE} {time.strftime("%Y-%m-%d")}' + ('' if films else '.html')); raw = reels(plain=True); marks = notes() if what.pop('marks', False) else None
    return share.make(ROOT, raw, path, TITLE, SITE, marks=marks, tell=tell or (lambda said: None), **what)
def copy_for_page(films):
    try: copying.update(export(films=films, tell=lambda said: copying.update(said=said)), said='')
    except Exception as e: copying.update(said=str(e), file='')
    copying.update(running=False)

class Page(BaseHTTPRequestHandler):
    protocol_version = 'HTTP/1.1'
    def log_message(self, *a): pass
    def end(self, code, body=b'', kind='application/json', **more):
        self.send_response(code); self.send_header('Content-Type', kind); self.send_header('Content-Length', str(len(body)))
        for k, v in more.items(): self.send_header(k.replace('_', '-'), v)
        self.end_headers(); self.wfile.write(body)
    def ours(self, sent=False):
        """Only the page itself may talk to us, not some other site that is open in the browser. What is sent to us has to name its page: browsers always do."""
        here = {f'127.0.0.1:{PORT}', f'localhost:{PORT}'}; ok = self.headers.get('Host') in here and self.headers.get('Origin', '' if sent else f'http://127.0.0.1:{PORT}')[7:] in here
        if not ok: self.close_connection = True; self.end(403)
        return ok
    def do_GET(self):
        if not self.ours(): return
        url = urllib.parse.urlsplit(self.path); path = urllib.parse.unquote(url.path)
        if path in PAGES: return self.end(200, page(path).encode(), TYPES['.html'], Cache_Control='no-store', Content_Security_Policy="default-src 'self' 'unsafe-inline' blob: data:; connect-src 'self'") if path != '/session' or os.path.exists(session()) else self.end(404)
        if path == '/export': return self.end(200, json.dumps(copying).encode(), Cache_Control='no-store')
        if path == '/now/state': return self.end(200, json.dumps(now.state(lines(), min(int(url.query) if url.query.isdigit() else 60, 1000))).encode(), Cache_Control='no-store')
        if path == '/now/landing': return self.end(200, json.dumps(now.landing(url.query)).encode(), Cache_Control='no-store')
        if path == '/session/state': return self.end(200, json.dumps(dict(counting, counted=counted(session()))).encode(), Cache_Control='no-store')
        if path == '/health': return self.end(200, json.dumps(health(url.query == 'all')).encode(), Cache_Control='no-store')
        if (m := re.fullmatch(rf'/story/((?:{NAME}/)?{NAME}\.(?:md|jpe?g|png|gif|mp4|html))', path)) and '..' not in path: return self.file(f'{STORY}/{m.group(1)}')
        if path in ('/guide/README.md', '/guide/readme.jpg'): return self.file(f'{HERE}/{path[7:]}')
        if path == '/perks/state': return self.end(200, json.dumps(dict(chosen=chosen(), **{k: json.load(open(f'{HERE}/perks/{k}.json', encoding='utf-8')) for k in ('data', 'places')})).encode(), Cache_Control='no-store')
        if path == '/state': return self.end(200, json.dumps(dict(stamp=stamp(), reels=reels(), notes=notes(), friends=friends())).encode(), Cache_Control='no-store')
        if (m := re.fullmatch(rf'/(perks/{NAME}\.jpg)', path)) and '..' not in path: return self.file(f'{HERE}/{m.group(1)}')
        m = re.fullmatch(rf'/(reels/{NAME}/{NAME}|notes/{NAME}|font/HS-\w+\.ttf)', path)
        if not m or '..' in path: return self.end(404)
        self.file(f'{FONTS}/{path[6:]}' if path.startswith('/font/') else f'{ROOT}/{m.group(1)}')
    def file(self, path):
        """With ranges: without them no browser can jump about in a film."""
        try: f = open(path, 'rb')
        except OSError: return self.end(404)
        with f:
            size = os.fstat(f.fileno()).st_size; a, b, part = 0, size - 1, re.fullmatch(r'bytes=(\d*)-(\d*)', self.headers.get('Range', ''))
            if part and any(part.groups()):
                if part.group(1): a = int(part.group(1)); b = min(b, int(part.group(2) or b))
                else: a = max(0, size - int(part.group(2)))
                if a > b: return self.end(416, Content_Range=f'bytes */{size}')
            self.send_response(206 if part else 200); self.send_header('Content-Type', TYPES.get(os.path.splitext(path)[1], 'application/octet-stream')); self.send_header('Content-Length', str(b - a + 1)); self.send_header('Accept-Ranges', 'bytes'); self.send_header('Cache-Control', 'no-store' if path.endswith('.md') else 'max-age=604800')
            if part: self.send_header('Content-Range', f'bytes {a}-{b}/{size}')
            self.end_headers(); f.seek(a); left = b - a + 1
            while left > 0 and (d := f.read(min(left, 1 << 18))): self.wfile.write(d); left -= len(d)
    def do_POST(self):
        if not self.ours(sent=True): return
        size = int(self.headers.get('Content-Length', 0)); body = self.rfile.read(size) if size < 8e6 else b''; self.close_connection |= size >= 8e6; path = self.path[1:]
        try:
            if path == 'note': save(json.loads(body))
            elif path == 'perks': choose(json.loads(body))
            elif path == 'session/count':
                if not counting['running']: counting.update(running=True, since=int(time.time()), error=None); threading.Thread(target=count).start()
                return self.end(200, json.dumps(dict(counting, counted=counted(session()))).encode())
            elif path == 'now/open': return self.end(200, json.dumps(now.play(json.loads(body)['name'], OPEN)).encode())
            elif path == 'friends': return self.end(200, json.dumps(welcome(json.loads(body)['text'])).encode())
            elif path == 'export':
                films = bool(json.loads(body)['films'])
                if not copying['running']: copying.update(running=True, said='Starting', file=''); threading.Thread(target=copy_for_page, args=(films,)).start()
            elif path == 'export/show' and copying.get('file'): run(OPEN, '-R', copying['file'])
            elif path == 'stop': self.close_connection = True; self.end(200, b'{}'); return self.server.shutdown()
            elif re.fullmatch(rf'notes/{NAME}\.jpg', path) and '..' not in path and body[:2] == b'\xff\xd8':
                os.makedirs(f'{ROOT}/notes', exist_ok=True)
                with open(f'{ROOT}/{path}', 'wb') as f: f.write(body)
            else: return self.end(400)
        except (ValueError, KeyError, TypeError) as e: return self.end(400, json.dumps(str(e)).encode())  # also when notes.json was damaged by hand: it is never overwritten then
        self.end(200, b'{}')
    def handle(self):
        try: super().handle()
        except (BrokenPipeError, ConnectionResetError, TimeoutError): pass  # the browser had enough of a film

class Server(ThreadingHTTPServer):
    daemon_threads = True
    def server_bind(self): socketserver.TCPServer.server_bind(self); self.server_name, self.server_port = '127.0.0.1', PORT  # the original asks the network for a name first, which can take half a minute

def show(all_):
    have, n = reels(), 0
    for number, versions in notes().items():
        newest = have.get(number, [{}])[0].get('reel', versions[0]['reel']); v = next((x for x in versions if x['reel'] == newest), versions[0])  # several reels of one day do not stand in the order in which they were shot
        if not all_ and (v['mark'] != 'fix' or v['reel'] != newest): continue
        n += 1; print(f'{number}  {v["mark"] or "no mark"}  {v["title"]}\n    {ROOT}/{v["file"]}' + (f'\n    "{v["note"]}"' if v['note'] else ''))
        for p in v['pins']: print(f'    at {p["seconds"]:.1f} s: "{p["text"]}"' if number[0] == 'S' else f'    at {p["seconds"]:.2f} s (picture {p["frame"]}), {p["x"]:.0%} from the left, {p["y"]:.0%} from the top: "{p["text"]}"' + (f'\n      {ROOT}/{p["picture"]}' if os.path.exists(f'{ROOT}/{p["picture"]}') else ''))
    print(f'{n} notes' if all_ else f'{n} to fix')

def show_perks():
    n = 0
    for group, all_ in chosen().items():
        for k, c in all_.items():
            n += 1; print(f'{group}  {c["title"]}  {c["mark"].upper() or "no choice yet"}' + (f'\n    own name: {c["own"]}' if c['own'] else '') + (f'\n    name: {c["name"]}  ({c["line"]})' if c['name'] else '') + (f'\n    "{c["note"]}"' if c['note'] else ''))
    print(f'{n} choices')

def call(path):
    """What listens on our port answers to a GET, '' when nobody does or it speaks something else."""
    c = http.client.HTTPConnection('127.0.0.1', PORT, timeout=3)
    try: c.request('GET', path); return c.getresponse().read().decode(errors='replace')
    except (OSError, http.client.HTTPException): return ''
    finally: c.close()
def run(*command):
    try: return subprocess.run(command, capture_output=True, text=True).stdout.strip()
    except OSError: return ''
def who():
    """Who sits on our port: None, or its pid and what it says about itself. ours: surely one of our servers. Those from before 24 December 2026 know no /health, their command line and their page give them away."""
    for wait in (0, .5):  # asked twice: one that is just starting has the port before it answers
        time.sleep(wait)
        try: h = json.loads(call('/health'))
        except ValueError: h = None
        if isinstance(h, dict) and h.get('what') == WHAT: return dict(h, ours=True)
        pid = run('/usr/sbin/lsof', '-nPt', f'-iTCP@127.0.0.1:{PORT}', '-sTCP:LISTEN').split()
        if not pid: return None
    line = run('/bin/ps', '-ww', '-o', 'command=', '-p', pid[0]); return dict(pid=int(pid[0]), line=line, ours=WHAT in line and '<title>Hardscope review</title>' in call('/'))
def about(w, already=''):
    if not w['ours']: return f'Port {PORT} belongs to another program, I leave it alone: {w["line"]} (process {w["pid"]}). With --port 8322 {SITE} can live next door.'
    if 'line' in w: return f'{SITE.capitalize()} is running at {URL}, an older one that knows neither --status nor its button: {w["line"]} (process {w["pid"]}). --restart brings the new one.'
    day = '' if w['started'][:10] == time.strftime('%Y-%m-%d') else time.strftime('%A ', time.strptime(w['started'][:10], '%Y-%m-%d')); return f'{SITE.capitalize()} is {already}running at {URL}, since {day}{w["started"][11:16]}' + (f', with the folder {w["folder"]}' if w['folder'] != f'{REPO}/Review' else '') + f' (process {w["pid"]}).'
def start():
    if w := who(): return about(w, 'already '), w['ours']
    os.makedirs(f'{ROOT}/reels', exist_ok=True); said = f'{ROOT}/server.log'
    with open(said, 'w') as log: p = subprocess.Popen([sys.executable, '-I', f'{HERE}/serve.py', '--port', str(PORT), ROOT], cwd=REPO, stdin=subprocess.DEVNULL, stdout=log, stderr=log, start_new_session=True)  # a session of its own: closing the window does not end it
    for _ in range(100):
        time.sleep(.1)
        if (w := who()) or p.poll() is not None: break
    return (about(w), True) if w else (f'{SITE.capitalize()} did not start. {said} says why: {read(said).strip()[-600:] or "nothing"}', False)
def stop():
    w = who()
    if not w: return f'{SITE.capitalize()} is not running, there is nothing to stop.', True
    if not w['ours']: return about(w), False
    os.kill(w['pid'], signal.SIGTERM)
    for _ in range(60):
        time.sleep(.1)
        with socket.socket() as s:
            if s.connect_ex(('127.0.0.1', PORT)): return f'{SITE.capitalize()} has stopped' + (f'. It was an older one: {w["line"]} (process {w["pid"]}).' if 'line' in w else f' (process {w["pid"]}).'), True
    return f'Process {w["pid"]} was asked to stop and is still there after six seconds. By force: kill -9 {w["pid"]}', False

p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter); p.add_argument('folder', nargs='?'); p.add_argument('--port', type=int, default=8321); p.add_argument('--notes', nargs='?', const='fix'); p.add_argument('--export', nargs='?', const=''); p.add_argument('--import-marks'); p.add_argument('--now', nargs='?', const='')
for x in ('only', 'without', 'name'): p.add_argument('--' + x, default='')
for x in ('start', 'stop', 'restart', 'status', 'open', 'perks', 'films', 'with-marks'): p.add_argument('--' + x, action='store_true')
o = p.parse_args(); o.folder = o.folder or (o.notes if o.notes not in (None, 'fix', 'all') else None); PORT = o.port; URL = f'http://127.0.0.1:{PORT}'; ROOT = os.path.abspath(o.folder or f'{REPO}/Review')
if o.notes: sys.exit(show(o.notes == 'all'))
if o.perks: sys.exit(show_perks())
if o.now is not None:
    if o.now.strip(): os.makedirs(ROOT, exist_ok=True); write('now', {'about': 'What the lead writes for the owner on the page Now (serve.py --now), the newest first.', 'lines': [dict(time=time.strftime('%Y-%m-%dT%H:%M:%S'), text=o.now.strip()), *lines()][:60]})
    sys.exit(print(*(f'{l["time"][5:16].replace("T", " ")}  {l["text"]}' for l in lines()[:3]), sep='\n') if lines() else print('Nothing is written there yet'))
if o.export is not None:
    try: done = export(o.export, o.films, (lambda said: print(f'\r{said:60}', end='', file=sys.stderr, flush=True)) if sys.stderr.isatty() else None, only=o.only.upper().split(',') if o.only else (), without=o.without.upper().split(',') if o.without else (), marks=o.with_marks)
    except (OSError, ValueError) as e: sys.exit(str(e))
    sys.exit(print(('\r' + ' ' * 60 + '\r' if sys.stderr.isatty() else '') + f'{done["file"]}\n{done["numbers"]} numbers, {done["size"]}, pictures up to {done["wide"]} wide' + (f'\n{done["zip"]}' if 'zip' in done else '')))
if o.import_marks:
    try: got = welcome(sys.stdin.read() if o.import_marks == '-' else read(o.import_marks), o.name); sys.exit(print(f'{got["numbers"]} numbers from {got["name"]}. They stand on the page beside your own'))
    except (OSError, ValueError) as e: sys.exit(str(e))
if o.restart and not o.folder and (w := who()): ROOT = w.get('folder', ROOT)
if o.status: said, good = (about(w), w['ours']) if (w := who()) else (f'{SITE.capitalize()} is not running. Start it: {START}', False)
elif o.stop: said, good = stop()
elif o.restart: said, good = stop(); said, good = start() if good else (said, good)
elif o.start or who(): said, good = start()
else: said = ''
if said:
    print(said)
    if o.open and good: webbrowser.open(URL)
    sys.exit(not good)
os.makedirs(f'{ROOT}/reels', exist_ok=True); STARTED = time.strftime('%Y-%m-%dT%H:%M:%S'); VERSION = run('git', '-C', REPO, 'log', '-1', '--format=%h')
try: server = Server(('127.0.0.1', PORT), Page)
except OSError as e: sys.exit(f'Port {PORT} is not free ({e.strerror}). Try another: --port 8322')
signal.signal(signal.SIGTERM, lambda *_: threading.Thread(target=server.shutdown).start())
print(f'{SITE.capitalize()} is running at {URL} (Ctrl+C stops it)', flush=True)
if o.open: webbrowser.open(URL)
try: server.serve_forever()
except KeyboardInterrupt: print()
LOCK.acquire()  # a note that is being written gets finished
