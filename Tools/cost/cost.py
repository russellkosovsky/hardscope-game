#!/usr/bin/env python3
"""What the work of Claude Code in a project would have cost through the API, counted from the records Claude Code keeps on this Mac.

  python3 -I Tools/cost/cost.py                this project: the sum, by kind of token, the dearest agents, by hour, long waits
  python3 -I Tools/cost/cost.py --watch        the same as a calm live view, new every 20 seconds, with who is working now; Ctrl+C ends it
  ... --project FOLDER    another project          ... --session ID    one session only (the first characters are enough)
  ... --csv FILE          a table, one line per agent          ... --top N    how many agents to list (10)
  ... --fresh             read everything again instead of going on where the last run stopped

It reads numbers, times and the names of agents under ~/.claude/projects, changes nothing there and sends nothing anywhere.
Needs Python 3.9 or later and no packages. What the numbers mean: README.md beside this file."""
import argparse, calendar, collections, csv, datetime, glob, json, os, re, subprocess, sys, tempfile, time

# Dollars per million tokens as published on platform.claude.com/docs/en/about-claude/pricing. Look there and correct this table when prices change.
PRICED = '23 December 2026'
# models: input, cache write for 5 minutes, cache write for one hour, cache read, output, size of the memory (context window; 0: not looked up)
PRICES = {
    'claude-fable-5-2 claude-mythos-5-2': (8, 10, 16, 0.20, 40, 1_000_000),
    'claude-fable-5-1 claude-mythos-5-1': (10, 12.50, 20, 0.25, 50, 1_000_000),
    'claude-fable-5 claude-mythos-5': (10, 12.50, 20, 1, 50, 1_000_000),
    'claude-opus-5-6 claude-opus-5-5': (4, 5, 8, 0.20, 20, 1_000_000),
    'claude-opus-5 claude-opus-4-8 claude-opus-4-7 claude-opus-4-6': (5, 6.25, 10, 0.50, 25, 1_000_000),
    'claude-opus-4-5': (5, 6.25, 10, 0.50, 25, 0),
    'claude-opus-4-1 claude-opus-4': (15, 18.75, 30, 1.50, 75, 0),
    'claude-sonnet-5-6 claude-sonnet-5-5': (2, 2.50, 4, 0.10, 10, 1_000_000),
    'claude-sonnet-5': (2, 2.50, 4, 0.20, 10, 1_000_000),
    'claude-sonnet-4-6': (3, 3.75, 6, 0.30, 15, 1_000_000),
    'claude-sonnet-4-5 claude-sonnet-4': (3, 3.75, 6, 0.30, 15, 0),
    'claude-haiku-5-5': (0.10, 0.125, 0.20, 0.01, 0.50, 0),
    'claude-haiku-4-5': (1, 1.25, 2, 0.10, 5, 0),
}
LONG_PROMPT = {'claude-haiku-5-5': (100_000, 5)}  # a prompt longer than this costs so many times as much
FAST, US_ONLY = 2, 1.1  # fast mode, and requests that must stay in the United States
CACHE_LIFE = 300  # seconds after which the cache of an agent is gone

# One step is one answer of the model. heard: when the last tool result or message before it came in; first, last: when its first and last part were written.
HEARD, FIRST, LAST, MODEL, INPUT, WRITE5, WRITE1H, READ, OUTPUT, THINKING, TOOL, TIMES, KEY = range(13)
KINDS = ('input', 'cache write, 5 minutes', 'cache write, 1 hour', 'cache read', 'output')
_rows = {name: row for names, row in PRICES.items() for name in names.split()}
STAMP = re.compile(rb'"timestamp":"(\d{4})-(\d\d)-(\d\d)T(\d\d):(\d\d):(\d\d)(?:\.(\d{1,3}))?')


def plain(model):
    """claude-opus-5-6 out of us.anthropic.claude-opus-5-6-20261101-v1:0 or claude-opus-5-6[1m]."""
    return re.sub(r'(\[.*\]|@.*|-20\d{6}.*|-v\d+(:\d+)?)$', '', model[model.find('claude-'):] if 'claude-' in model else model)


def prices(model):
    """The six numbers of a model, or None when it is not in the table: then its tokens are listed, but no price is made up."""
    return _rows.get(plain(model))


def dollars(agent, step):
    """What one step costs, in the order of KINDS, or None for an unknown model."""
    name = plain(agent['models'][step[MODEL]]); row = _rows.get(name)
    if not row: return None
    times = step[TIMES]
    if name in LONG_PROMPT and prompt(step) > LONG_PROMPT[name][0]: times *= LONG_PROMPT[name][1]
    return tuple(step[INPUT + i] * row[i] * times / 1e6 for i in range(5))


def prompt(step):
    """Everything the model was sent in this step: the memory of the agent at that moment."""
    return step[INPUT] + step[WRITE5] + step[WRITE1H] + step[READ]


def no_cache(agent, step):
    """The same step if nothing could be read back from a cache: every token of the prompt at the price of new input."""
    row = _rows.get(plain(agent['models'][step[MODEL]]))
    return 0 if not row else (prompt(step) * row[0] + step[OUTPUT] * row[4]) * step[TIMES] / 1e6


def when(match):
    y, mo, d, h, mi, s = (int(x) for x in match.groups()[:6])
    return calendar.timegm((y, mo, d, h, mi, s)) + int((match.group(7) or b'0').ljust(3, b'0')) / 1000


def follow(path, old):
    """Goes on reading one record where the last run stopped. Gives back what is known of it now, and how many bytes were new."""
    st = os.stat(path); s = old
    if not s or s['file'] != st.st_ino or s['pos'] > st.st_size: s = {'file': st.st_ino, 'pos': 0, 'models': [], 'steps': [], 'heard': 0, 'full': 0}
    if s['pos'] == st.st_size: return s, 0
    start = s['pos']; steps = s['steps']; growing = {x[KEY]: x for x in steps[-20:]}  # one answer stands in several lines
    with open(path, 'rb') as f:
        f.seek(start)
        for line in f:
            if not line.endswith(b'\n'): break  # still being written
            s['pos'] += len(line)
            if b'"isApiErrorMessage":true' in line:
                if b'Prompt is too long' in line and not s['full'] and STAMP.search(line): s['full'] = when(STAMP.search(line))  # nothing more fits into its memory, it stops where it stands
            elif b'"type":"assistant"' in line:
                try: j = json.loads(line)
                except ValueError: continue
                m = j.get('message'); u = m.get('usage') if isinstance(m, dict) else None; stamp = STAMP.search(line)
                if j.get('type') != 'assistant' or not u or not stamp or m.get('model') == '<synthetic>': continue
                t = when(stamp); key = str(m.get('id') or j.get('uuid'))[-12:]; x = growing.get(key)
                if not x:
                    model = m.get('model') or '?'
                    if model not in s['models']: s['models'].append(model)
                    x = [s['heard'] or t, t, t, s['models'].index(model), 0, 0, 0, 0, 0, 0, 0, 1, key]; steps.append(x); growing[key] = x
                hour = (u.get('cache_creation') or {}).get('ephemeral_1h_input_tokens') or 0
                x[LAST] = max(x[LAST], t); x[INPUT] = u.get('input_tokens') or 0; x[WRITE1H] = hour; x[WRITE5] = (u.get('cache_creation_input_tokens') or 0) - hour
                x[READ] = u.get('cache_read_input_tokens') or 0; x[OUTPUT] = u.get('output_tokens') or 0; x[THINKING] = (u.get('output_tokens_details') or {}).get('thinking_tokens') or 0
                x[TIMES] = (FAST if u.get('speed') == 'fast' else 1) * (US_ONLY if u.get('inference_geo') == 'us' else 1)
                if any(isinstance(c, dict) and c.get('type') == 'tool_use' for c in m.get('content') or []): x[TOOL] = 1
            elif b'"type":"user"' in line:
                stamp = STAMP.search(line)
                if stamp: s['heard'] = when(stamp)
    return s, s['pos'] - start


def home(): return os.environ.get('CLAUDE_CONFIG_DIR') or os.path.join(os.path.expanduser('~'), '.claude')


def folder_of(project):
    """Where Claude Code keeps the records of a project: a folder named after its path. None when there are none."""
    path = os.path.realpath(os.path.expanduser(project)); base = os.path.join(home(), 'projects')
    for p in {path, os.path.abspath(os.path.expanduser(project))}:
        f = os.path.join(base, re.sub(r'[^A-Za-z0-9]', '-', p))
        if glob.glob(f + '/*.jsonl'): return f
    return None


def this_project():
    """The project this file lies in; for a working copy of it the folder it was cloned from; else the folder one stands in."""
    here = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
    origin = subprocess.run(['git', '-C', here, 'config', 'remote.origin.url'], capture_output=True, text=True).stdout.strip()
    for p in (here, re.sub('^file://', '', origin), os.getcwd()):
        if p and os.path.isdir(p) and folder_of(p): return p
    return here


def store(folder):
    """What the last run knew: outside the project, never in git."""
    base = os.environ.get('XDG_CACHE_HOME') or os.path.join(os.path.expanduser('~'), 'Library/Caches' if sys.platform == 'darwin' else '.cache')
    return os.path.join(base, 'claude-cost', os.path.basename(folder) + '.json')


class Book:
    """All agents of a project. look() reads what is new; agents then holds a dictionary for each: name, session, lead, models, steps, heard, finished, full (when it first stopped with a full memory, else 0)."""
    VERSION = 2

    def __init__(self, project=None, session=None, fresh=False):
        self.project = project or this_project(); self.folder = folder_of(self.project); self.session = session; self.agents = []; self.known = {}; self.unsaved = 0
        if not self.folder: sys.exit(f'Claude Code has no records of {self.project} on this Mac (looked under {home()}/projects).')
        try: d = json.load(open(store(self.folder))) if not fresh else {}
        except (OSError, ValueError): d = {}
        if d.get('version') == self.VERSION: self.known = d['files']

    def look(self):
        ids = {os.path.basename(p)[:-6] for p in glob.glob(self.folder + '/*.jsonl')} | {p.split('/')[-2] for p in glob.glob(self.folder + '/*/subagents')}
        self.agents = []
        for sid in ids:
            if self.session and not sid.startswith(self.session): continue
            main = f'{self.folder}/{sid}.jsonl'
            for p in [main] * os.path.exists(main) + sorted(glob.glob(f'{self.folder}/{sid}/subagents/**/*.jsonl', recursive=True)):
                key = os.path.relpath(p, self.folder)
                try: s, new = follow(p, self.known.get(key))
                except OSError: continue
                self.known[key] = s; self.unsaved += new; meta = {}
                if p != main:
                    try: meta = json.load(open(p[:-6] + '.meta.json'))
                    except (OSError, ValueError): pass
                name = 'the conversation itself' if p == main else meta.get('description') or meta.get('agentType') or os.path.basename(p)[:-6]
                self.agents.append(dict(s, name=name, session=sid, lead=p == main, id='main' if p == main else re.sub(r'^agent-', '', os.path.basename(p)[:-6]), finished=bool(meta.get('finished'))))
        # A session that is taken up again can carry over old answers: each counts once, where it stood first.
        self.agents = sorted((a for a in self.agents if a['steps']), key=lambda a: a['steps'][0][FIRST]); seen = set()
        for a in self.agents:
            a['steps'] = [x for x in a['steps'] if x[KEY] not in seen]; seen.update(x[KEY] for x in a['steps'])
        self.agents = [a for a in self.agents if a['steps']]
        if not self.agents: sys.exit('No answers of a model in these records' + (f' (session {self.session})' if self.session else '') + '.')
        return self

    def save(self):
        if not self.unsaved: return
        path = store(self.folder); os.makedirs(os.path.dirname(path), exist_ok=True); fd, tmp = tempfile.mkstemp(dir=os.path.dirname(path))
        with os.fdopen(fd, 'w') as f: json.dump({'version': self.VERSION, 'files': self.known}, f, separators=(',', ':'))
        os.replace(tmp, path); self.unsaved = 0


def long_waits(agent):
    """Steps after a pause in which the cache ran out: (step, tokens written again, their price, the price of reading them back in time)."""
    out = []; before = None
    for x in agent['steps']:
        written = x[WRITE5] + x[WRITE1H]
        if before and prompt(before) > 20_000 and written > prompt(before) / 2 and x[FIRST] - before[LAST] > CACHE_LIFE - 10:
            row = prices(agent['models'][x[MODEL]])
            if row: out.append((x, written, (x[WRITE5] * row[1] + x[WRITE1H] * row[2]) * x[TIMES] / 1e6, written * row[3] * x[TIMES] / 1e6))
        before = x
    return out


def busy(agent, longest=900):
    """When the agent was at work: (from, to, tool), tool being true while it waited for a program. A silence of more than a quarter of an hour counts as a rest."""
    out = []; before = None
    for x in agent['steps']:
        if before and before[TOOL] and 0 < x[HEARD] - before[LAST] <= longest: out.append((before[LAST], x[HEARD], True))
        if 0 < x[LAST] - x[HEARD] <= longest: out.append((x[HEARD], x[LAST], False))
        before = x
    return out


def total(agents):
    """Tokens and dollars of these agents by kind, thinking, steps, tokens of unknown models, and the price without a cache."""
    r = {'tokens': [0] * 5, 'dollars': [0.0] * 5, 'thinking': 0, 'steps': 0, 'unknown': collections.Counter(), 'no_cache': 0.0}
    for a in agents:
        for x in a['steps']:
            r['steps'] += 1; r['thinking'] += x[THINKING]; d = dollars(a, x); r['no_cache'] += no_cache(a, x)
            for i in range(5): r['tokens'][i] += x[INPUT + i]; r['dollars'][i] += d[i] if d else 0
            if not d: r['unknown'][a['models'][x[MODEL]]] += prompt(x) + x[OUTPUT]
    r['sum'] = sum(r['dollars']); return r


def since(agents, t):
    return sum(sum(dollars(a, x) or ()) for a in agents for x in a['steps'] if x[LAST] >= t)


def at_work(agent, now):
    """What an agent is doing: None when it is done or silent for a quarter of an hour, else ('tool' or 'thinking', since when)."""
    x = agent['steps'][-1]
    if agent['finished'] or now - max(x[LAST], agent['heard']) > 900: return None
    if agent['heard'] > x[LAST]: return 'thinking', agent['heard']
    return ('tool', x[LAST]) if x[TOOL] else None


def money(v): return f'{v:,.0f}' if v >= 100 else f'{v:,.2f}'
def millions(v): return f'{v / 1e6:,.1f}' if v >= 5e4 else f'{v / 1e6:,.3f}'
def clock(t): return datetime.datetime.fromtimestamp(t).strftime('%d %b %H:%M').lstrip('0')
def short(s, n): return s if len(s) <= n else s[:n - 1] + '…'
def bold(s): return f'\033[1m{s}\033[0m' if sys.stdout.isatty() else s
def commits(project, t0, t1):
    r = subprocess.run(['git', '-C', project, 'rev-list', '--count', f'--since={int(t0)}', f'--until={int(t1)}', 'HEAD'], capture_output=True, text=True); return int(r.stdout) if r.stdout.strip().isdigit() else 0


def report(book, top=10, live=False):
    """The whole report as lines of text."""
    A = book.agents; T = total(A); now = time.time(); first = min(a['steps'][0][FIRST] for a in A); last = max(a['steps'][-1][LAST] for a in A); L = []; say = L.append
    waits = [w for a in A for w in long_waits(a)]; waited = sum(w[2] for w in waits); works = sum(e - b for a in A for b, e, _ in busy(a)) / 3600; subs = [a for a in A if not a['lead']]; leads = len(A) - len(subs)
    say(f'{os.path.basename(os.path.realpath(book.project))}: {leads} session{"s" * (leads != 1)} with {len(subs)} sub-agents, {clock(first)} to {clock(last)}, {works:,.0f} hours of agents at work'); say('')
    say(bold(f'What this would have cost through the API     {money(T["sum"])} dollars')); say(f'  at list prices of {PRICED}; a subscription is not billed like this'); say('')
    hour = since(A, now - 3600); ten = since(A, now - 600)
    say(f'  the last hour {money(hour)}' + (f', the last ten minutes {money(ten)} (that would be {money(ten * 6)} an hour)' if ten else '') if hour else f'  nothing in the last hour, the last answer came {clock(last)}'); say('')
    say(f'  {"by kind of token":34}{"million tokens":>16}{"dollars":>12}{"share":>8}')
    for name, i in (('output', (4,)), ('input that was new', (0,)), ('cache read (memory read back)', (3,)), ('cache write (memory written)', (1, 2))):
        t = sum(T['tokens'][k] for k in i); d = sum(T['dollars'][k] for k in i); say(f'  {name:34}{millions(t):>16}{money(d):>12}{d / (T["sum"] or 1):>8.0%}')
        if i == (4,) and T['thinking']: say(f'  {"  of it thinking":34}{millions(T["thinking"]):>16}{money(d * T["thinking"] / (t or 1)):>12}')
        if i == (1, 2) and waits: say(f'  {"  of it after waits over 5 minutes":34}{millions(sum(w[1] for w in waits)):>16}{money(waited):>12}')
    for m, n in T['unknown'].most_common(): say(f'  no price known for {m}: {millions(n)} million tokens are not in the sum')
    say(''); n = commits(book.project, first, last)
    say('  to get a feeling for it:')
    say(f'  {money(T["no_cache"])} dollars without the prompt cache, {T["no_cache"] / (T["sum"] or 1):.1f} times as much')
    if subs: say(f'  {money(sum(sum(dollars(a, x) or ()) for a in subs for x in a["steps"]) / len(subs))} dollars for one sub-agent on average')
    if n: say(f'  {money(T["sum"] / n)} dollars for each of the {n} commits of this time')
    if waits: say(f'  {len(waits)} waits of more than five minutes cost {money(waited)}; read back in time it would have been {money(sum(w[3] for w in waits))}')
    say('')
    if live:
        W = sorted(((s, a) for a in A for s in [at_work(a, now)] if s), key=lambda w: -since([w[1]], now - 3600)); say(f'  {f"working now: {len(W)}":42}{"memory":>8}{"last hour":>11}{"so far":>9}   doing')
        for (what, t), a in W:
            x = a['steps'][-1]; m = prompt(x) + x[OUTPUT]; size = (prices(a['models'][x[MODEL]]) or (0,) * 6)[5]; full = f'{m / 1000:,.0f}k'; wait = max(0, now - t)
            say(f'  {short(a["name"], 41):42}{full:>8}{money(since([a], now - 3600)):>11}{money(total([a])["sum"]):>9}   {"waits for a program" if what == "tool" else "thinks"} {int(wait // 60)}:{int(wait % 60):02}' + (', its cache is gone' if what == 'tool' and wait > CACHE_LIFE and not a['lead'] else '') + (f', memory {m / size:.0%} full' if size and m > size * .7 else ''))
        for a in A:
            if a['full'] > now - 3600: say(f'  stopped {clock(a["full"])[-5:]}, its memory is full: {short(a["name"], 60)}')
        say('')
    say(f'  {"the dearest agents":56}{"steps":>8}{"dollars":>12}')
    for d, a in sorted(((total([a])['sum'], a) for a in A), key=lambda x: -x[0])[:top]: say(f'  {short(a["name"], 55):56}{len(a["steps"]):>8,}{money(d):>12}')
    if not live:
        H = collections.Counter()
        for a in A:
            for x in a['steps']: H[int(x[LAST] // 3600)] += sum(dollars(a, x) or ())
        hours = sorted(H)[-24:]; most = max(H.values()) or 1; say(''); say(f'  dollars by the hour{" (the last 24 with work in them)" * (len(H) > 24)}')
        for h in hours: say(f'  {clock(h * 3600):14}{money(H[h]):>8}  {"█" * round(H[h] / most * 40)}')
    return L


def table(book, path):
    with open(path, 'w', newline='') as f:
        w = csv.writer(f); w.writerow('session agent name models first last steps input cache_write_5m cache_write_1h cache_read output thinking dollars long_waits long_waits_dollars largest_memory hours_at_work'.split())
        for a in book.agents:
            t = total([a]); l = long_waits(a); iso = lambda s: datetime.datetime.fromtimestamp(s).isoformat(' ', 'seconds')
            w.writerow([a['session'][:8], a['id'], a['name'], ' '.join(a['models']), iso(a['steps'][0][FIRST]), iso(a['steps'][-1][LAST]), t['steps'], *t['tokens'], t['thinking'], round(t['sum'], 2), len(l), round(sum(x[2] for x in l), 2), max(prompt(x) for x in a['steps']), round(sum(e - b for b, e, _ in busy(a)) / 3600, 2)])
    print(f'{len(book.agents)} agents written to {path}')


def watch(book, every, top):
    screen = sys.stdout.isatty()
    if screen: print('\033[?1049h\033[?25l', end='')  # a page of its own, without the cursor; the terminal is as before afterwards
    try:
        while True:
            text = report(book.look(), top, live=True); cols, rows = os.get_terminal_size() if screen else (999, 999)
            if book.unsaved > 50e6: book.save()
            foot = f'{datetime.datetime.now():%H:%M:%S}, new every {every:.0f} seconds, Ctrl+C ends it'
            print(('\033[H\033[J' if screen else '') + '\n'.join(l if l.startswith('\033') else l[:cols] for l in text[:rows - 2]) + '\n' + foot, end='' if screen else '\n\n', flush=True); time.sleep(every)
    except KeyboardInterrupt: pass
    finally:
        if screen: print('\033[?25h\033[?1049l', end='')
        book.save()
    print('\n'.join(report(book, top)[:4]))


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('--project', metavar='FOLDER'); p.add_argument('--session', metavar='ID'); p.add_argument('--watch', action='store_true'); p.add_argument('--csv', metavar='FILE'); p.add_argument('--top', type=int, default=10); p.add_argument('--every', type=float, default=20, help=argparse.SUPPRESS); p.add_argument('--fresh', action='store_true')
    o = p.parse_args(); book = Book(o.project, o.session, o.fresh)
    if o.watch: return watch(book, o.every, o.top)
    book.look(); book.save()
    if o.csv: return table(book, o.csv)
    print('\n'.join(report(book, o.top)))


if __name__ == '__main__':
    try: main()
    except BrokenPipeError: os._exit(0)
