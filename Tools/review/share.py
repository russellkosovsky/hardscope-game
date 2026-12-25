"""How the pages of the overview site are put together, and how a copy of them is made to give away (serve.py --export, or "Save a copy" in the menu Server).
A copy is page.html with everything inside: the newest version of every number, the colours, the typefaces. It opens with a double click, on any computer, without the server.
  one file     pictures and sounds, a film is a still with its length. The pictures get smaller until all of it fits into a mail (GOAL)
  a folder     with the small films, and the same once more as a .zip
Marks that somebody makes in a copy stay in their browser. "Send my marks back" there gives a text with one line for each; read_marks understands it, and serve.py --import-marks shows them beside the owner's."""
import base64, concurrent.futures, html, json, os, re, shutil, subprocess, tempfile, time, zipfile
HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.abspath(f'{HERE}/../..'); FONTS = f'{REPO}/Assets/Game/UI/Fonts'
GOAL = 20e6  # bytes of the one file: what almost every mailbox takes
SIZES = (1600, 60), (1440, 56), (1280, 54), (1280, 46), (1120, 46), (1120, 40), (960, 40), (960, 34), (800, 34), (640, 32), (480, 30)  # width and quality of the pictures: the first that fits is taken
KEYS = 'number', 'title', 'look', 'kind', 'seconds', 'pictures', 'width', 'height', 'scene', 'shot', 'reel', 'moments'  # what a copy says about a number

def read(path):
    with open(path, encoding='utf-8') as f: return f.read()
def much(n): return f'{n / 1e9:.1f} GB' if n >= 1e9 else f'{n / 1e6:.0f} MB'
def dress(file, title, hs):
    """One page with what all of them share: look.css and bar.js go into its head, hs says the name and what the bar shows."""
    shared = f'<head>\n<title>{html.escape(title)}</title>\n<style>\n{read(HERE + "/look.css")}</style>\n<script>\nconst HS = {json.dumps(hs, ensure_ascii=False).replace("</", "<" + chr(92) + "/")};\n{read(HERE + "/bar.js")}</script>'
    return re.sub(r'<title>.*?</title>\n', '', read(file), count=1).replace('<head>', shared, 1)
def data(path, kind):
    with open(path, 'rb') as f: return f'data:{kind};base64,{base64.b64encode(f.read()).decode()}'

def still(folder, v, tool, to):
    """The picture that stands for a number, and its width: of a film the middle one, as sharp as the film is, if the film tool is there; else its small still."""
    if v['kind'] == 'still': return f'{folder}/{v["file"]}', v['width']
    if v['kind'] == 'clip' and tool and not subprocess.run([tool, 'picture', f'{folder}/{v["file"]}', to, str(v['pictures'] // 2)], capture_output=True).returncode: return to, v['width']
    return f'{folder}/{v["poster"]}', 640 if v['kind'] == 'clip' else v['width']
def do(*command):
    r = subprocess.run(command, capture_output=True, text=True)
    if r.returncode: raise ValueError(f'{os.path.basename(command[0])} could not do it: {(r.stderr or r.stdout).strip()[-300:]}')
def smaller_sound(path, to): do('/usr/bin/afconvert', '-f', 'm4af', '-d', 'aac', '-b', '80000', path, to); return to
def shrink(picture, to, size):
    path, width = picture; do('/usr/bin/sips', '-s', 'format', 'jpeg', '-s', 'formatOptions', str(size[1]), '--resampleWidth', str(min(size[0], width)), path, '--out', to); return os.path.getsize(to)

def make(root, reels, to, title, site, only=(), without=(), marks=None, tell=lambda what: None):
    """Writes a copy to the path: one file if it ends in .html, else a folder with films. reels: number -> its versions as they stand in the json files, newest first. marks: the owner's notes, if they are to go along."""
    films = not to.endswith('.html'); among = lambda n, words: n in words or n[0] in words; news = {n: reels[n][0] for n in sorted(reels) if (not only or among(n, only)) and not among(n, without) and os.path.exists(f'{root}/reels/{reels[n][0]["reel"]}/{reels[n][0]["poster"]}')}; date = time.strftime('%Y-%m-%d')
    if not news: raise ValueError('There is no picture left to put into the copy')
    if films and os.path.exists(to) and not (os.path.exists(f'{to}/index.html') and 'const HS' in read(f'{to}/index.html')): raise ValueError(f'{to} is there already and is no copy of the site. Name another folder')
    tool = f'{HERE}/film'; tool = tool if 'film.swift' in subprocess.run([tool], capture_output=True, text=True).stderr else ''  # builds itself; without Xcode it cannot
    with tempfile.TemporaryDirectory() as work, concurrent.futures.ThreadPoolExecutor(max(2, (os.cpu_count() or 4) // 2)) as many:
        def each(what, act, numbers=tuple(news)):
            out = []
            for r in many.map(act, numbers): out.append(r); what and tell(f'{what}: {len(out)} of {len(numbers)}')
            return out
        big = dict(zip(news, each('Looking for the pictures', lambda n: still(f'{root}/reels/{news[n]["reel"]}', news[n], tool, f'{work}/{n}_big.jpg'))))
        sounds = {} if films else {n: smaller_sound(f'{root}/reels/{v["reel"]}/{v["file"]}', f'{work}/{n}.m4a') for n, v in news.items() if v['kind'] == 'sound'}
        room = 1e12 if films else (GOAL - 4e5) * 3 / 4 - sum(map(os.path.getsize, sounds.values())); k = 2 if films else 0; some = list(news)[::max(1, len(news) // 24)]  # written into a page, a picture is a third larger
        while k < len(SIZES) - 1 and sum(each('', lambda n: shrink(big[n], f'{work}/{n}.jpg', SIZES[k]), some)) / len(some) * len(news) > room: k += 1
        while sum(each('Making them smaller', lambda n: shrink(big[n], f'{work}/{n}.jpg', SIZES[k]))) > room and k < len(SIZES) - 1: k += 1
        tell('Writing'); page, plain = {}, []
        for n, v in news.items():
            p = f'pictures/{n}.jpg'; film = f'films/{n}{os.path.splitext(v["file"])[1]}'; f = film if n in sounds or films and v['kind'] != 'still' else p; page[n] = [{**{x: v[x] for x in KEYS if x in v}, 'poster': p, 'small': f, 'file': f, **({'kind': 'still', 'was': 'clip'} if v['kind'] == 'clip' and not films else {})}]
            plain.append(f'<figure><img id="{p}" src="{p if films else data(work + "/" + n + ".jpg", "image/jpeg")}" alt="" loading="lazy"><figcaption><b>{n}</b> {html.escape(v["title"])}</figcaption>' + (f'<audio id="{film}" src="{data(sounds[n], "audio/mp4")}" controls preload="none"></audio>' if n in sounds else '') + '</figure>\n')
        said = {n: x for n, v in news.items() for x in (marks or {}).get(n, []) if x['reel'] == v['reel']}
        t = dress(f'{HERE}/page.html', title, dict(title=title, site=site, copy=dict(id=time.strftime('%Y-%m-%d %H:%M:%S'), date=date, reels=page, friends={'The maker': dict(marks=said)} if said else {})))
        t = re.sub(r'url\(/font/([\w-]+\.ttf)\)', lambda m: f'url({data(FONTS + "/" + m.group(1), "font/ttf")})', t)
        # the same pictures as plain HTML: the page takes them from here, and where no script may run (a preview in a mail) they are simply shown
        t = t.replace('</main>', f'</main>\n<noscript><style>body {{ display: block }} #index {{ display: none }} #plain {{ display: grid }}</style></noscript>\n<section id="plain"><h1>{html.escape(title)}, {date}</h1>\n<p>Open this in a browser to search, to enlarge and to mark.</p>\n{"".join(plain)}</section>', 1)
        os.makedirs(os.path.dirname(to), exist_ok=True); out = dict(file=to, numbers=len(news), wide=SIZES[k][0])
        if not films:
            with open(f'{to}.new', 'w', encoding='utf-8') as f: f.write(t)
            os.replace(f'{to}.new', to); return dict(out, size=much(os.path.getsize(to)))
        new = f'{to}.new'  # it gets its name when it is whole, so a copy that was stopped half way is in nobody's way
        if os.path.exists(new): shutil.rmtree(new)
        for d in ('pictures', 'films'): os.makedirs(f'{new}/{d}')
        for n, v in news.items():
            shutil.move(f'{work}/{n}.jpg', f'{new}/pictures/{n}.jpg')
            if v['kind'] != 'still': do('/bin/cp', '-c', f'{root}/reels/{v["reel"]}/{v["small"]}', f'{new}/{page[n][0]["file"]}')  # a clone: it takes no room on this disk
        with open(f'{new}/index.html', 'w', encoding='utf-8') as f: f.write(t)
        if os.path.exists(to): shutil.rmtree(to)
        os.rename(new, to); tell('Packing the .zip'); all_ = sorted(f'{d}/{f}' for d, _, files in os.walk(to) for f in files)
        with zipfile.ZipFile(f'{to}.zip.new', 'w', zipfile.ZIP_STORED) as z:
            for f in all_: z.write(f, os.path.relpath(f, os.path.dirname(to)))
        os.replace(f'{to}.zip.new', f'{to}.zip'); return dict(out, size=much(sum(map(os.path.getsize, all_))), zip=f'{to}.zip')

def read_marks(text, kinds):
    """The text of "Send my marks back": (name, number -> mark, note and pins). A mail may have put > before the lines. kinds: number -> clip, still or sound."""
    name, marks = '', {}; mine = lambda n: marks.setdefault(n, dict(mark='', note='', pins=[]))
    for l in text.splitlines():
        l = l.strip().lstrip('> ').strip()
        if m := re.match(r'My marks for .*, from (.+)$', l): name = m.group(1).strip()
        elif m := re.match(r'([A-Z]\w{1,9}) (love|fine|fix|note)(?::\s*(.*))?$', l): mine(m.group(1)).update(mark=m.group(2).replace('note', ''), note=m.group(3) or '')
        elif m := re.match(r'([A-Z]\w{1,9}) at (\d+),(\d+)(?: ([\d.]+)s)?:\s*(.*)$', l): s = float(m.group(4) or 0); mine(m.group(1))['pins'].append(dict(seconds=s, frame=int(s * (10 if kinds.get(m.group(1)) == 'sound' else 60) + .5), x=int(m.group(2)) / 100, y=int(m.group(3)) / 100, text=m.group(5)))
    return name, marks
