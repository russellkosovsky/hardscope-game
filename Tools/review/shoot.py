#!/usr/bin/env python3
"""Films numbers again with a finished game and puts them on the review page (Tools/review/README.md). No editor, no window: the game plays the scenes by itself.
  python3 -I Tools/review/shoot.py G03 A01 F24           these numbers, with the newest HARDSCOPE*.app in Build/
  python3 -I Tools/review/shoot.py --app <HARDSCOPE.app> G      a whole reel (a letter: G guns, A soldiers, Z zombies, F effects, M maps, H screens, W the White House)
  python3 -I Tools/review/shoot.py all                   everything, about half an hour
The films go to Review/reels/<date>_<version>/. An older film of the same number stays, so that the page can show both."""
import glob, os, re, subprocess, sys, tempfile, time
REPO = os.path.abspath(os.path.dirname(os.path.abspath(__file__)) + '/../..'); a = sys.argv[1:]; REELS = 'GAZFMHW'
if not a or a[0] in ('-h', '--help'): sys.exit(__doc__)
app = os.path.abspath(a.pop(a.index('--app') + 1)) if '--app' in a else max(glob.glob(f'{REPO}/Build/HARDSCOPE*.app'), key=os.path.getmtime, default=''); a = [x for x in a if x != '--app']
if not os.path.isdir(app): sys.exit(f'There is no finished game in {REPO}/Build. Build one (README.md) or name one with --app.')
want = {}
for x in REELS if a == ['all'] else [y.upper() for w in a for y in w.split(',') if y]:
    if not re.fullmatch(rf'[{REELS}](\d\d)?', x): sys.exit(f'{x} is no number of a reel. Numbers and what they show: docs/REVIEW_REEL.md')
    want.setdefault(x[0], []).append(x)
made = subprocess.run([f'{REPO}/Tools/review/film'], capture_output=True, text=True)   # builds itself the first time
if 'error:' in made.stderr or 'swiftc' in made.stderr: sys.exit('The film tool did not build. It needs the Swift of the Xcode command line tools: xcode-select --install')
try: version = open(f'{app}/Contents/Resources/Data/StreamingAssets/commit.txt').read().split()[0]
except (OSError, IndexError): version = 'unknown'
to = f'{REPO}/Review/reels/{time.strftime("%Y-%m-%d")}_{version}'; os.makedirs(to, exist_ok=True); bad = 0
print(f'{os.path.basename(app)}, version {version}, films to {os.path.relpath(to, REPO)}', flush=True)
for letter, numbers in want.items():
    out = tempfile.mkdtemp(prefix='shoot_'); log = f'{out}/player.log'; only = [] if letter in numbers else ['-hsReelOnly', ','.join(sorted(set(numbers)))]; t = time.time()
    print(f'Reel {letter}: {"all of it" if not only else only[1]} ...', flush=True)
    p = subprocess.Popen([f'{app}/Contents/MacOS/HARDSCOPE', '-batchmode', '-scenario', f'Reel{letter}', '-hsOut', out, '-hsSeconds', '900', '-hsFixed', '60', '-logFile', log, '-hsFilm', f'{REPO}/Tools/review/film', '-hsCommit', version, '-hsBuild', version, '-hsReel', to] + only, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try: code = p.wait(3600)
    except KeyboardInterrupt: p.terminate(); sys.exit('\nStopped. What was finished is on the page.')
    except subprocess.TimeoutExpired: p.kill(); code = 'it took longer than an hour'
    said = [l.rstrip() for l in open(log, errors='replace')] if os.path.exists(log) else []; seen = list(dict.fromkeys(l[5:] for l in said if re.match(r'\[HS\] (clip|still|FAIL)', l)))
    print(*(f'  {l}' for l in seen), sep='\n'); print(f'  done in {time.time() - t:.0f} s' if code == 0 else f'  went wrong ({code}), see {log}', flush=True); bad += code != 0
print('Look at them: open "Overview site.command", or python3 -I Tools/review/serve.py --start --open'); sys.exit(bad)
