#!/usr/bin/env python3
"""The session in numbers, as a page: docs/making-of/session.html, one file that opens by double click.

  python3 -I Tools/making_of/build.py           counts again and writes docs/making-of/session.json (the numbers) and session.html (the page)
  python3 -I Tools/making_of/build.py --page    writes only the page, from session.json: works anywhere, also when the records of the session are gone
  python3 -I Tools/making_of/build.py --look    also photographs the page with Chrome, light and dark, wide and narrow, into .swarm/making_of
  ... --out FOLDER                              writes both files into another folder and touches nothing in the project: this is what the button "Count again" uses

Tokens and dollars come from Tools/cost/cost.py, landings from the reflog of the repository everybody lands in (else from the history),
code, art and tests from its commits, films and marks from Review/ of that repository. What is not there keeps the number of the last count.
The page itself is page.html beside this file. Setup and use: README.md beside this file."""
import collections, datetime, glob, importlib.util, json, os, re, subprocess, sys, tempfile, time
sys.dont_write_bytecode = True

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../..'); HOME = ROOT + '/docs/making-of'
OUT = os.path.abspath(os.path.expanduser(sys.argv[sys.argv.index('--out') + 1])) if '--out' in sys.argv[:-1] else HOME

# ---- What only a person can know. Write your own for another project. All times are those of the place where it was made. ----

# A pause of three hours or more, in which no agent answered, begins a new session. What each of them made, in their order; a session that has no line here gets a plain name.
PAUSE = 3 * 3600
SESSIONS = [
    ('From an empty folder to the first beta', 'Three maps for matches against bots, an asylum for the nights against the undead, guns that one feels in the trackpad, and a disk image to give away.'),
    ('Playing together, and the White House', 'Matches with friends on the same Wi-Fi, and a fifth place: the White House, built in an evening and in ruins by the morning.'),
    ('Out into the world', 'The game and its source become public, with a disk image that anybody can download.'),
    ('Bullets, blades and company', 'Shots go through gaps and thin walls, the replay after a death can be followed, the knife has weight, and friends come along into the nights against the undead.'),
    ('The second release', 'All of that goes public.'),
]
# What the agents worked on: name, one sentence for the page, and how the names of its agents begin. The first pattern that fits counts. An agent that fits none is put under "Other" and named when this runs.
AREAS = [
    ('Controls and movement', 'One finger looks, a second one aims, a press fires, and the pad kicks back like a gun. Running, sliding and climbing too.', r'trackpad|haptics|impact|click guard|feel-|recoil|player'),
    ('The first four places', 'A container port, a desert camp, a building site above a city and an abandoned asylum. They began as grey boxes.', r'map:|drydock|outpost|blackridge|highline|power-|zfight'),
    ('Soldiers', 'Their bodies, faces and clothes, how they walk, climb stairs, aim, and fall.', r'characters|body-|gait|stairs|arms|death|falls|cloth|teams|skin'),
    ('The undead', 'How they rise, walk, leap and die, the rounds they come in, their bosses, and the machines that help against them.', r'(?!zombies for several|undead over)(?:zombies|undead|zm-|legs-|hounds|drink|znuke|wind-|claws|places|forge|whbodies|whundead|whboss|payoff)'),
    ('Guns', 'Models, sights, attachments and camouflage, reloading by hand, and where one finds a better gun.', r'bullets|a melee|armory|gear-|camo|sights?-|hands-|guns-|pistol|wharms'),
    ('Effects', 'Explosions, smoke, blood, breaking glass, and the flash at the muzzle.', r'fx|flash-|boom|nuke-|glass|looks-'),
    ('Bots and modes', 'Computer players for five kinds of match: how they move and aim, where everybody starts, and that both sides have a chance.', r'bots|balance|still-|spawns|flag'),
    ('Menus and display', 'Everything one reads on the screen: menus, classes, the display in play, the replay after a death.', r'interface|hud|report|perks|killcam|slower, smoother kill|why:'),
    ('Sound', 'Shots, steps, voices, music, and another kind of silence for every wing of the White House.', r'sound|whsound'),
    ('Speed, memory, light', 'For a smooth picture a laptop has eight thousandths of a second. These agents looked for every one of them.', r'perf|look-|closeup|hang|leak|warmup|whperf|speed'),
    ('Testing and judging', 'Agents that play, film, look at pictures and read code, to find what is wrong before the owner does.', r'qa|newcomer|corners|review|fixes|critic|film|reel|whplay|whlook|proof|look|hunt'),
    ('How hard it is', 'Scripted players, careful and careless ones, play whole nights until every round is harder than the last and still fair.', r'whtune|tune'),
    ('The White House', 'The fifth place: the house, its garden and its bunker, built in an evening, then wrecked room by room.', r'shapes:|rooms:|whshell|whprops|props|whruin|whpaper|whscare|dhouse|dupper|dwest|deast|dgrounds|scene'),
    ('Easter eggs', 'What is hidden in the White House: a large secret and three small ones. This page gives nothing away.', r'whquest|secret'),
    ('Playing together', 'Several Macs on one Wi-Fi see the same match: finding each other, the lobby, every shot and every fall.', r'study: zombies|zombies for several|undead over|co-op|link|lobby|motion|fight|match|menu|play'),
    ('Release and documents', 'The disk image, the credits, the read-me files, the story, the overview site and this page.', r'rename:|a question of|claude code|release|dmg|clean|story|words|numbers|pages'),
]
LEAD = ('The lead', 'One agent talks with the owner, cuts every wish into tasks, hands them out, and puts the results together.')
RENAME = [(r'Blackridge', 'Blackstone'), (r'^blackridge-', 'blackstone-'),  # the asylum's name until 24 December 2026
          (r'the seven-step Easter egg', 'the secret of the map'), (r'three bosses with', 'bosses with'), (r"friend's Mac", "somebody else's Mac"), (r'for the friend', 'for the first tester'), (r'^the conversation itself$', 'The lead'), (r'^Claude Code with API credits$', 'A question of the owner')]
# Marks on the time line. Look every time up (git reflog, logs, records), and quote nobody. The third text, when there is one, stands beside the mark in the first picture of the page: only the few that everybody should see.
MOMENTS = [
    ('2026-12-22 19:24', 'The foundation lands. The first twelve agents start'),
    ('2026-12-22 19:45', 'The laptop is closed for two hours', 'laptop closed'),
    ('2026-12-22 21:54', 'The first two maps one can walk through, all of it grey boxes'),
    ('2026-12-22 22:21', 'The first preview that can be played', 'first preview'),
    ('2026-12-23 00:16', 'The owner feels the guns in the trackpad for the first time, and loves it'),
    ('2026-12-23 01:30', 'No more departments: from now on every agent gets one small task'),
    ('2026-12-23 02:15', 'The owner plays the first complete build'),
    ('2026-12-23 02:51', 'A change to the code can be tried in the finished game within seconds'),
    ('2026-12-23 04:22', 'The film recorder, and the page on which the owner marks films'),
    ('2026-12-23 06:01', 'The laptop is shut, and everybody stops for a quarter of an hour'),
    ('2026-12-23 08:19', 'The owner begins to mark films and pictures: 178 of them by ten o\'clock', 'the owner marks films'),
    ('2026-12-23 10:47', 'The first explosions made of simulated gas'),
    ('2026-12-23 12:30', 'The owner has set up every menu to their liking. From now on that is how everybody starts'),
    ('2026-12-23 13:17', 'A small machine in the cloud begins to read the code'),
    ('2026-12-23 14:36', 'The last agent hands in its work'),
    ('2026-12-23 14:52', 'Beta 1: the disk image for the first tester', 'beta 1'),
    ('2026-12-23 15:40', 'Beta 1 once more, without the trap in the lorry in the desert camp'),
    ('2026-12-23 21:14', 'A new question: can friends in one room play together? Seven agents begin'),
    ('2026-12-23 21:36', 'The first whole match over the network, between three copies of the game on one Mac'),
    ('2026-12-23 21:43', 'Four copies agree on every kill, and eight agents begin with the White House'),
    ('2026-12-23 22:12', 'The first White House: grey, and every room can be reached', 'a grey White House'),
    ('2026-12-23 22:56', 'It stands furnished and lit, and the owner wants it in ruins. Everything is done again, with thirteen more agents'),
    ('2026-12-23 23:38', 'The Mac falls asleep, and everybody with it, until twenty-four minutes past midnight'),
    ('2026-12-23 23:58', 'The ruin: the first version of the wrecked house'),
    ('2026-12-24 00:53', 'The agent that makes the furniture has filled its memory and stops in the middle of its work'),
    ('2026-12-24 01:52', 'The disk is full. No editor and no test game may start any more', 'the disk is full'),
    ('2026-12-24 02:21', 'Playing together works with four players, in every mode on every map'),
    ('2026-12-24 03:44', 'Every wing is furnished and in ruins, and nobody can build the game'),
    ('2026-12-24 04:15', 'Room for test games again, but not for building the whole game'),
    ('2026-12-24 10:28', 'The last agent of the night hands in its work'),
    ('2026-12-24 12:04', 'Old copies are deleted, there is room on the disk, the game is built'),
    ('2026-12-24 12:08', 'Eleven agents begin to test the ruined house and to repair it'),
    ('2026-12-24 12:11', 'The ruined house opens on the owner\'s screen', 'the owner walks in'),
    ('2026-12-24 13:05', 'The next build, a smoother one: things in rooms nobody sees no longer throw shadows'),
    ('2026-12-24 13:45', 'These pages become one site with one look, light by default. It is called the overview site'),
    ('2026-12-24 13:59', 'The house is lit and baked for the seventh time. Every room now mirrors itself, and no longer the night sky'),
    ('2026-12-25 14:40', 'The game and its source are public', 'public'),
    ('2026-12-26 13:19', 'The knife and the rifle butt hit whoever stands before them'),
    ('2026-12-26 13:34', 'Bullets go through the gaps of stairs and railings', 'through the stairs'),
    ('2026-12-26 13:51', 'The replay after a death is slower and smoother, and one press skips it'),
    ('2026-12-26 16:02', 'The first stone for nights against the undead with friends'),
    ('2026-12-26 19:42', 'Two to four friends hold out together in the asylum', 'nights with friends'),
]
# What went wrong: when, what, a few sentences, and what it cost. {hours}, {agents} and so on are filled in from the count: hours and agents between the two moments of STOPPED, full: how many agents of the session stopped with a full memory.
WRONG = [
    ('2026-12-23 00:37', 'Six editors at once', 'Together they needed more memory than the Mac has, so it moved to the disk until almost nothing was free. Since then a small program decides how many may run.', '5.4 GB', 'left on the disk'),
    ('2026-12-23 00:39', 'Two agents ran out of memory', 'An agent can only remember so much. After hours of work on a whole department nothing more fitted in, and two of them stopped in the middle of their work. New ones took over with the notes. Since then tasks are small.', '{full} agents', 'stopped halfway'),
    ('2026-12-23 06:01', 'The laptop was shut', 'When the Mac sleeps, everybody sleeps.', '15 minutes', 'for everybody'),
    ('2026-12-23 23:38', 'The Mac slept again', 'With the lid down it dozed off eight times until 0:24. Around the same time one long job held the only editor for 37 minutes, with eleven others waiting behind it.', '46 minutes', 'for everybody'),
    ('2026-12-24 00:53', 'The furniture maker ran out of memory', 'It had made 270 pieces of furniture and rubble. What it had handed in was safe, the rest was dug out by somebody else the next day. It was not the last one: whoever hunts for bugs reads a lot.', '{full} agents', 'stopped halfway in this session'),
    ('2026-12-24 01:52', 'The disk was full', 'Every agent works in its own copy of the project, and every copy that opened an editor took in the whole new house, up to 2 GB each time. Below 8 GB no editor and no test game may start, a rule from the night before that was meant to protect the Mac. {agents} agents went on writing code they could not try, and waited.', '{hours} hours', 'of waiting between 1:52 and 4:15'),
    ('2026-12-24 04:15', 'Nobody could build the game', 'For that the disk needed even more room, and the lead did not want to delete old copies without the owner\'s word. The house was finished before four in the morning. The word came at noon, tidying up took two minutes, and building the game five.', '8 hours', 'until somebody could walk in'),
    ('2026-12-24 05:00', 'The Mac slept through the morning', 'Lid down, in 92 naps between five o\'clock and noon. The last two agents of the night worked in the minutes between.', '4 h 17 min', 'asleep'),
]
STOPPED = ('2026-12-24 01:52', '2026-12-24 04:15')
ASLEEP = ('2026-12-23 23:38', '2026-12-24 00:24')
# Free gigabytes on the disk in the second night, as our tools and agents wrote them into their logs. LIMIT: below it no editor and no test game may start.
LIMIT = 8
DISK = [('2026-12-23 ' + p[0] if p[0] > '20' else '2026-12-24 ' + p[0], float(p[1])) for p in (x.split() for x in '''21:43 104.7, 21:46 99.2, 21:48 98.5, 21:49 103.6, 21:55 101.4, 22:01 99.5, 22:05 97.6, 22:08 93.4, 22:09 96.1, 22:14 90.3,
    22:16 84.7, 22:19 90.9, 22:20 90.4, 22:49 77.9, 22:53 77.9, 23:04 54.5, 23:12 52.0, 23:34 30.7, 23:37 32.3, 23:56 32.3, 00:25 29.5, 00:28 27.7, 00:31 23.0, 00:48 23.8, 00:53 23.1, 01:01 20.1, 01:14 15.3, 01:21 12.0,
    01:30 12.8, 01:33 13.6, 01:38 12.0, 01:42 8.1, 01:53 4.8, 02:08 7.0, 02:15 6.3, 02:17 6.2, 02:22 6.5, 02:28 8.5, 02:31 8.2, 02:34 8.1, 02:37 5.7, 02:39 8.1, 02:42 8.9, 02:45 9.8, 02:46 9.5, 02:54 5.0, 02:56 4.9, 03:03 4.7,
    03:10 7.2, 03:28 7.8, 03:33 8.1, 03:41 6.0, 03:49 7.1, 04:16 10, 04:51 10, 12:00 10, 12:03 15.0, 12:04 67.9, 12:08 68.3, 12:20 69.0, 12:56 59.2'''.split(','))]

# ---- The counting ----

KINDS = ['The game itself', 'Builders of maps, models, menus', 'Tests and scripted runs', 'Shaders', 'Tools']
ART = [('Pictures and textures', '.png .jpg'), ('Sounds', '.wav .ogg'), ('Materials', '.mat'), ('Ready-made objects (prefabs)', '.prefab'), ('Models', '.fbx')]
CREDITS = 'Tools/assets/credits.json'
SLOT = 300  # seconds: how finely the picture of the agents is drawn


def kind(f):
    """What a file of code is for, or None when it is not code."""
    if f.startswith('Assets/') and f.endswith('.cs'): return 1 if '/Editor/' in f else 2 if re.search(r'/(Tests|Scenarios|Gallery|Review|Harness)/', f) else 0
    if f.startswith('Assets/') and f.endswith(('.shader', '.hlsl', '.compute')): return 3
    if f.startswith('Tools/') and f.endswith(('.py', '.sh', '.swift', '.m', '.mm', '.c', '.h', '.cs', '.html', '.js', '.css')): return 4


def git(*a, at=ROOT, raw=False, put=None):
    r = subprocess.run(['git', '-C', at, *a], capture_output=True, input=put).stdout; return r if raw else r.decode(errors='replace').strip()


def landing_repo():
    """The repository everybody lands in: the origin when that is a folder on this Mac, else this one."""
    o = re.sub('^file://', '', git('config', 'remote.origin.url')); return o if os.path.isdir(o) else ROOT


def module(path):
    s = importlib.util.spec_from_file_location(os.path.basename(path)[:-3], path); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m


def seconds(text): return datetime.datetime.strptime(text, '%Y-%m-%d %H:%M').timestamp()


def landings(main):
    """(time, commit) of everything that reached main."""
    log = [re.match(r'(\w+) .*@\{(\d+) ', l + ' ') for l in git('reflog', 'show', '--date=raw', '--format=%H %gd', 'refs/heads/main', at=main).splitlines()]
    if sum(1 for m in log if m) < 20: log = [re.match(r'(\w+) (\d+)', l) for l in git('log', '--format=%H %ct', at=main).splitlines()]
    return sorted((int(m.group(2)), m.group(1)) for m in log if m)


def states(main, commits):
    """What the project held at each of these commits: lines of code that are not empty by kind, tests (unit tests, scripted runs, expectations in them), art by type, works and authors of other people."""
    trees = {c: [(l[12:52], l[53:]) for l in git('ls-tree', '-r', c, at=main).splitlines() if l[7:11] == 'blob'] for c in dict.fromkeys(commits)}; files = {f for t in trees.values() for _, f in t}
    what = {f: k for f in files for k in [kind(f)] if k is not None}; made = {f: i for f in files if f.startswith('Assets/') for i, (_, e) in enumerate(ART) if os.path.splitext(f)[1].lower() in e.split()}
    codes = {c: [(b, what[f]) for b, f in t if f in what] for c, t in trees.items()}; credit = {c: next((b for b, f in t if f == CREDITS), None) for c, t in trees.items()}
    want = list(dict.fromkeys([b for t in codes.values() for b, _ in t] + [b for b in credit.values() if b])); data = git('cat-file', '--batch', at=main, raw=True, put='\n'.join(want).encode() + b'\n'); blob = {}; p = 0
    while p < len(data):
        e = data.index(b'\n', p); head = data[p:e].split()
        if len(head) < 3: p = e + 1; continue
        n = int(head[2]); text = data[e + 1:e + 1 + n]; p = e + n + 2; name = head[0].decode()
        blob[name] = text if name in credit.values() else (sum(1 for l in text.split(b'\n') if l.strip()), len(re.findall(rb'\[(?:Test|TestCase|UnityTest)\b', text)), len(re.findall(rb'class \w+ : Scenario\b', text)), len(re.findall(rb'\bt\.Expect\(', text)))
    out = {}
    for c, t in trees.items():
        lines = [0] * len(KINDS); tests = [0, 0, 0]
        for b, k in codes[c]:
            lines[k] += blob[b][0]
            if k < 3: tests = [x + y for x, y in zip(tests, blob[b][1:])]
        art = collections.Counter(made[f] for _, f in t if f in made); works = json.loads(blob[credit[c]]) if credit[c] else {}
        out[c] = {'lines': lines, 'tests': tests, 'art': [art[i] for i in range(len(ART))], 'works': len(works), 'authors': len({w['author'] for w in works.values()}), 'files': len(t)}
    return out


def films(main, cut):
    """The films and pictures on the page of the owner, and the owner's marks on them, for each session. cut: when each session after the first began."""
    R = main + '/Review'; shots = [json.load(open(p, encoding='utf-8')) for p in glob.glob(R + '/reels/*/*.json')]
    if not shots or not os.path.exists(R + '/notes.json'): return None
    which = lambda t: sum(datetime.datetime.strptime(t[:16].replace('T', ' '), '%Y-%m-%d %H:%M').timestamp() >= c for c in cut); marks = json.load(open(R + '/notes.json', encoding='utf-8'))['notes']; last = {}
    for s in shots: last[s['number']] = max(last.get(s['number'], ''), s['shot'])
    out = [{'clips': 0, 'stills': 0, 'seconds': 0, 'love': 0, 'fine': 0, 'fix': 0, 'again': 0} for _ in range(len(cut) + 1)]
    for s in shots:
        o = out[which(s['shot'])]; o['clips' if s['kind'] == 'clip' else 'stills'] += 1; o['seconds'] += s.get('seconds') or 0
    for number, m in marks.items():
        one = m[0] if isinstance(m, list) else m
        if one.get('mark') in ('love', 'fine', 'fix'):
            o = out[which(one['changed'])]; o[one['mark']] += 1; o['again'] += one['mark'] == 'fix' and last.get(number, '') > one['changed']
    for o in out: o['seconds'] = round(o['seconds'])
    return out


def lead_notes(book, cost):
    """When the owner wrote to the lead, and when the lead's memory was summarised. Times only, no text is kept."""
    wrote = []; short = []
    for sid in {a['session'] for a in book.agents}:
        try:
            for l in open(f'{book.folder}/{sid}.jsonl', 'rb'):
                if b'"subtype":"compact_boundary"' in l and cost.STAMP.search(l): short.append(cost.when(cost.STAMP.search(l)))
                if b'"kind":"human"' not in l: continue
                j = json.loads(l); a = j.get('attachment') if j.get('type') == 'attachment' else j
                if isinstance(a, dict) and isinstance(a.get('origin'), dict) and a['origin'].get('kind') == 'human' and cost.STAMP.search(l): wrote.append(cost.when(cost.STAMP.search(l)))
        except OSError: pass
    return wrote, short


def spread(spans, size):
    """How many seconds of these times fall into each slot of so many seconds."""
    out = collections.Counter()
    for b, e in spans:
        while b < e: k = int(b // size); to = min(e, (k + 1) * size); out[k] += to - b; b = to
    return out


def collect(old):
    cost = module(ROOT + '/Tools/cost/cost.py'); main = landing_repo(); book = cost.Book(main).look(); book.save(); A = book.agents; FIRST, LAST = cost.FIRST, cost.LAST; clock = lambda t, f='%-d %b %H:%M': datetime.datetime.fromtimestamp(t).strftime(f)
    # The sessions: from the first answer after a long pause to the last one before the next
    times = sorted((x[FIRST], x[LAST]) for a in A for x in a['steps']); spans = [[times[0][0], times[0][1]]]
    for b, e in times:
        if b - spans[-1][1] >= PAUSE: spans.append([b, e])
        spans[-1][1] = max(spans[-1][1], e)
    cut = [b for b, _ in spans[1:]]; which = lambda t: sum(t >= c for c in cut); P = []
    for a in A:
        for s in range(len(spans)):
            steps = [x for x in a['steps'] if which(x[LAST]) == s]
            if steps: P.append(dict(a, steps=steps, s=s))  # who worked in several sessions, as the lead did, has a part in each
    land = [l for l in landings(main) if l[0] >= spans[0][0] - 3600]; wrote, short = lead_notes(book, cost)
    # Only hours in which something happened; three or more empty ones in a row are cut out
    alive = {int(x[LAST] // 3600) for a in A for x in a['steps']} | {int(x[FIRST] // 3600) for a in A for x in a['steps']} | {t // 3600 for t, _ in land}; hours = []; breaks = []; h = min(alive)
    while h <= max(alive):
        nxt = next(k for k in range(h, max(alive) + 1) if k in alive)
        if nxt - h >= 3: breaks.append([len(hours), nxt - h]); h = nxt
        hours.append(h); h += 1
    at = {h: i for i, h in enumerate(hours)}; place = lambda t: round(at[int(t // 3600)] + t % 3600 / 3600, 3) if int(t // 3600) in at else None
    by_hour = lambda items: [round(sum(v for t, v in items if int(t // 3600) == h), 2) for h in hours]
    busy = {id(a): cost.busy(a) for a in P}; waits = {id(a): cost.long_waits(a) for a in P}; again = lambda p: [w for a in p for w in waits[id(a)]]
    # How many of the others were thinking and how many were waiting for a program, every ten minutes
    crowd = [spread([(b, e) for a in P if not a['lead'] for b, e, t in busy[id(a)] if t == tool], 600) for tool in (False, True)]
    work = [[round(c[h * 6 + s] / 600, 2) if h * 3600 + s * 600 < spans[-1][1] else None for h in hours for s in range(6)] for c in crowd]
    before = [([c for t, c in land if t < (h + 1) * 3600] or [None])[-1] for h in hours]; state = states(main, [c for c in before if c]); nothing = {'lines': [0] * len(KINDS), 'tests': [0] * 3, 'art': [0] * len(ART), 'works': 0, 'authors': 0, 'files': 0}
    shown = films(main, cut) or [s.get('films') for s in old.get('sessions', [])]

    def count(p, b, e, s):
        """The sums of these agents between two moments: of a session, or (s is None) of all."""
        t = cost.total(p); w = again(p); subs = [a for a in p if not a['lead']]; minutes = collections.Counter()
        for a in subs: minutes.update({k for x, y, _ in busy[id(a)] for k in range(int(x // 60), int(y // 60) + 1)})
        return {'from': clock(b, '%-d %B, %H:%M'), 'to': clock(e, '%-d %B, %H:%M'), 'seconds': round(sum(y - x for x, y in spans) if s is None else e - b), 'sum': round(t['sum'], 2), 'no_cache': round(t['no_cache'], 2), 'tokens': t['tokens'], 'dollars': [round(v, 2) for v in t['dollars']], 'thinking': t['thinking'], 'steps': t['steps'],
                'waits': {'count': len(w), 'tokens': sum(x[1] for x in w), 'dollars': round(sum(x[2] for x in w), 2), 'read': round(sum(x[3] for x in w), 2)}, 'work': [round(sum(y - x for a in p for x, y, t in busy[id(a)] if t == tool) / 3600, 1) for tool in (False, True)],
                'subs': len({a['id'] for a in subs}), 'most': max(minutes.values() or [0]), 'landings': sum(b - 3600 <= t <= e + 3600 for t, _ in land), 'messages': sum(b - 600 <= t <= e + 600 for t in wrote), 'short': sum(b <= t <= e for t in short), 'full': len({a['id'] for a in subs if b <= a['full'] <= e})}
    whole = count(P, spans[0][0], spans[-1][1], None); sessions = []
    for s, (b, e) in enumerate(spans):
        first = next(i for i, h in enumerate(hours) if (h + 1) * 3600 > b); last = max(i for i, h in enumerate(hours) if h * 3600 <= e) + 1; end = state.get(before[last - 1], nothing); start = state.get(before[first - 1], nothing) if s else nothing
        sessions.append({**dict(zip(('title', 'made'), SESSIONS[s] if s < len(SESSIONS) else ('Later work', ''))), **count([a for a in P if a['s'] == s], b, e, s), 'hours': [first, last], 'start': start, 'end': end, 'films': shown[s] if s < len(shown) else None})

    def name(n):
        for a, b in RENAME: n = re.sub(a, b, n)
        return n
    names = [a for a, _, _ in AREAS] + [LEAD[0], 'Other']; area = lambda a: names.index(LEAD[0]) if a['lead'] else next((i for i, (_, _, p) in enumerate(AREAS) if re.match(p, a['name'], re.I)), len(names) - 1)
    lost = [a['name'] for a in A if names[area(a)] == 'Other']; print('Under "Other", add the beginning of their names to AREAS:', lost) if lost else None
    agents = []; seen = collections.Counter()
    for a in P:
        t = cost.total([a]); st = a['steps']; w = waits[id(a)]; think, wait = (spread([(b, e) for b, e, x in busy[id(a)] if x == tool], SLOT) for tool in (False, True)); slots = [k for k in set(think) | set(wait) if think[k] + wait[k] >= 15] or [int(st[0][FIRST] // SLOT)]
        if not a['lead']: seen[a['name']] += 1
        agents.append({'name': name(a['name']) + (f' (agent {seen[a["name"]]})' if seen[a['name']] > 1 else ''), 'area': area(a), 's': a['s'], **({'lead': 1} if a['lead'] else {}), 'at': place(st[0][FIRST]), 'start': clock(st[0][FIRST]), 'end': clock(st[-1][LAST], '%H:%M'), 'steps': t['steps'], 'hours': round((sum(think.values()) + sum(wait.values())) / 3600, 2), 'think': round(sum(think.values()) / 3600, 2),
                       'tokens': sum(t['tokens']), 'memory': max(cost.prompt(x) for x in st), 'waits': len(w), 'lost': round(sum(x[2] for x in w), 2), 'dollars': round(t['sum'], 2), **({'full': clock(a['full'])} if a['full'] and not a['lead'] else {}),
                       # one sign for five minutes: how much of them it was thinking and writing (0 to 9; 0 is nothing but waiting for a program), - when it was silent
                       'slot': round(place(min(slots) * SLOT) * 3600 / SLOT), 'track': ''.join('-' if think[k] + wait[k] < 15 else str(min(9, round(think[k] / SLOT * 9))) for k in range(min(slots), max(slots) + 1))})
    b, e = map(seconds, STOPPED); inside = [(min(y, e) - max(x, b), t, a['id']) for a in P for x, y, t in busy[id(a)] if y > b and x < e and not a['lead']]; stop = {'agents': len({i for _, _, i in inside}), 'waiting': round(sum(d for d, t, _ in inside if t) / 3600, 1), 'thinking': round(sum(d for d, t, _ in inside if not t) / 3600, 1), 'dollars': round(sum(w[2] for w in again(P) if b <= w[0][FIRST] < e), 2)}
    fill = {'hours': round(stop['waiting']), 'agents': stop['agents']}; marks = [dict(zip(('text', 'short'), m[1:]), t=seconds(m[0])) for m in MOMENTS]; repo = [f for f in git('ls-files').split('\n') if f and os.path.isfile(ROOT + '/' + f)]
    licences = collections.Counter(re.sub(r'^(SIL.*)', 'SIL Open Font License 1.1', w['license']) for w in json.load(open(ROOT + '/' + CREDITS, encoding='utf-8')).values()) if os.path.exists(ROOT + '/' + CREDITS) else {}
    return {'counted': int(time.time()), 'running': time.time() - spans[-1][1] < 1200, 'price_date': cost.PRICED, 'model': 'Claude Opus 5.6', 'models': sorted({cost.plain(m) for a in A for m in a['models']}), 'prices': dict(zip(('input', 'write5', 'write1h', 'read', 'output'), cost.prices('claude-opus-5-6')[:5])),
            'all': whole, 'sessions': sessions, 'hours': [{'clock': clock(h * 3600, '%H:%M'), 'day': clock(h * 3600, '%-d %b')} for h in hours], 'breaks': breaks, 'work': work,
            'dollars_by_hour': by_hour([(x[LAST], sum(cost.dollars(a, x) or ())) for a in P for x in a['steps']]), 'lost_by_hour': by_hour([(w[0][LAST], w[2]) for w in again(P)]), 'landings_by_hour': [int(v) for v in by_hour([(t, 1) for t, _ in land])], 'lines_by_hour': [state.get(c, nothing)['lines'] for c in before],
            'moments': [{'at': place(m['t']), 'when': clock(m['t']), 's': which(m['t'] + 600), **{k: v for k, v in m.items() if k != 't'}} for m in marks if place(m['t']) is not None and m['t'] <= spans[-1][1]],
            'wrong': [{'when': clock(seconds(t)), 's': which(seconds(t) + 600), 'title': a, 'text': b.format(**fill), 'cost': c.format(**fill, full=sessions[which(seconds(t) + 600)]['full']), 'unit': d} for t, a, b, c, d in WRONG if seconds(t) <= spans[-1][1]],
            'night': {'limit': LIMIT, 'disk': [[place(seconds(t)), v] for t, v in DISK if place(seconds(t)) is not None], 'stopped': [place(seconds(t)) for t in STOPPED], 'asleep': [place(seconds(t)) for t in ASLEEP], **stop},
            'areas': [[a, b] for a, b, _ in AREAS] + [list(LEAD), ['Other', 'Not sorted yet.']], 'kinds': KINDS, 'art': [a for a, _ in ART], 'agents': agents, 'files': len(repo), 'bytes': sum(os.path.getsize(ROOT + '/' + f) for f in repo), 'licences': sorted(licences.items(), key=lambda x: -x[1])}


def write(name, text):
    """All of it or nothing: the server may be reading the old one."""
    f, tmp = tempfile.mkstemp(dir=OUT, prefix='.' + name)
    with os.fdopen(f, 'w', encoding='utf-8') as o: o.write(text)
    os.chmod(tmp, 0o644); os.replace(tmp, OUT + '/' + name); print(os.path.join(OUT, name), 'written')


def lines(d):
    """The numbers as JSON with one line for each agent and each mark, so that git shows what has changed."""
    one = lambda v: json.dumps(v, ensure_ascii=False); many = lambda v: isinstance(v, list) and v and isinstance(v[0], (dict, list))
    return '{\n' + ',\n'.join(f' {one(k)}: ' + ('[\n  ' + ',\n  '.join(map(one, v)) + '\n ]' if many(v) else one(v)) for k, v in d.items()) + '\n}\n'


def page(d):
    t = open(HERE + '/page.html', encoding='utf-8').read(); data = json.dumps(d, ensure_ascii=False, separators=(',', ':')).replace('</', '<\\/')
    assert t.count('/*DATA*/') == 1; write('session.html', t.replace('/*DATA*/', data))


def look():
    """Photographs of the page, to be looked at before it lands."""
    chrome = next((c for c in ('/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', '/Applications/Chromium.app/Contents/MacOS/Chromium') if os.path.exists(c)), None); to = ROOT + '/.swarm/making_of'; os.makedirs(to, exist_ok=True)
    if not chrome: return print('No Chrome here, no photographs')
    for w, h in ((1440, 11200), (1024, 11600), (390, 16200)):
        for mode in ('light', 'dark'):
            # Chrome's own window is never narrower than 500, so the page is shown in a frame.
            p = f'{to}/{w}_{mode}.png'; f = f'{to}/frame.html'; open(f, 'w').write(f'<body style="margin:0"><iframe src="file://{OUT}/session.html?theme={mode}" width="{w}" height="{h}" style="border:0;display:block"></iframe>')
            subprocess.run([chrome, '--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run', f'--user-data-dir={to}/chrome', f'--window-size={max(w, 500)},{h}', f'--screenshot={p}', f'file://{f}'], capture_output=True, timeout=120); print(p)


if __name__ == '__main__':
    if OUT != HOME and OUT.startswith(ROOT + os.sep) and subprocess.run(['git', '-C', ROOT, 'check-ignore', '-q', OUT + '/session.html']).returncode: sys.exit('Not counted: ' + OUT + ' belongs to the files of the project. Take a folder that git ignores, such as Review/session.')
    os.makedirs(OUT, exist_ok=True); store = next((p for p in (OUT + '/session.json', HOME + '/session.json') if os.path.exists(p)), None); old = json.load(open(store, encoding='utf-8')) if store else {}
    if '--page' not in sys.argv:
        old = collect(old); write('session.json', lines(old))
        print(f'{old["all"]["sum"]:,.0f} dollars, {old["all"]["subs"]} agents and the lead, {old["all"]["landings"]} landings in {len(old["sessions"])} sessions')
    page(old)
    if '--look' in sys.argv: look()
