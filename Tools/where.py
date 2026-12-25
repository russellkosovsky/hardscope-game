#!/usr/bin/env python3
"""Where things are on this computer. The tools ask here, so nothing in them is tied to one Mac. Each answer can be set by an environment variable, or by a line HS_NAME=value in the file where.txt of the work folder (not in git).
  HS_WORK      downloads, helper programs, locks    without it: the folder X for a copy that lies in X/wt/<name>; else .work in the project (not in git), which may also be a text file that names the folder
  HS_RAW       raw models, scans and recordings      without it: raw in the work folder
  HS_BLENDER   the Blender program                   without it: tools/Blender.app in the work folder, then the one in /Applications
  HS_PYTHON    a Python with Pillow, numpy, scipy    without it: venv in the work folder, then the one that is running
  HS_PYLIB     more packages for it (fonttools)      without it: ui_work/pylib in the work folder
  HS_UNITY     Unity.app                             without it: the version this project names, in the folder of Unity Hub
  HS_MAIN      the repository that copies land in    without it: this copy's "origin"
  HS_TRAILER   a line under every commit message     without it: none
From a shell script:  python3 -I Tools/where.py work | raw | blender | python | pylib | unity | main"""
import os, re, subprocess, sys
ROOT = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); _around, _wt = os.path.split(os.path.dirname(ROOT))
def _work():
    if os.environ.get('HS_WORK'): return os.path.abspath(os.path.expanduser(os.environ['HS_WORK']))
    if _wt == 'wt': return _around
    note = ROOT + '/.work'; return os.path.expanduser(open(note).readline().strip()) if os.path.isfile(note) else note
WORK = _work(); _set = dict(l.strip().split('=', 1) for l in open(WORK + '/where.txt') if '=' in l and l[0] != '#') if os.path.exists(WORK + '/where.txt') else {}
def ask(name, *places):
    """The variable, the line in where.txt, or the first of these places that exists (none does: the first)."""
    said = os.environ.get(name) or _set.get(name); return os.path.expanduser(said) if said else next((p for p in places if os.path.exists(p)), places[0] if places else '')
RAW = ask('HS_RAW', WORK + '/raw'); FONTS = RAW + '/fonts/'; PYLIB = ask('HS_PYLIB', WORK + '/ui_work/pylib'); PYTHON = ask('HS_PYTHON', WORK + '/venv/bin/python', sys.executable)
BLENDER = ask('HS_BLENDER', WORK + '/tools/Blender.app/Contents/MacOS/Blender', '/Applications/Blender.app/Contents/MacOS/Blender')
UNITY = ask('HS_UNITY', '/Applications/Unity/Hub/Editor/' + re.search(r'm_EditorVersion: (\S+)', open(ROOT + '/ProjectSettings/ProjectVersion.txt').read())[1] + '/Unity.app')
def main_repo(): return ask('HS_MAIN') or subprocess.run(['git', '-C', ROOT, 'remote', 'get-url', 'origin'], capture_output=True, text=True).stdout.strip().removeprefix('file://') or ROOT
def folder(name): os.makedirs(f'{WORK}/{name}', exist_ok=True); return f'{WORK}/{name}'
if __name__ == '__main__':
    if len(sys.argv) < 2: sys.exit(__doc__)
    print({'work': WORK, 'raw': RAW, 'blender': BLENDER, 'python': PYTHON, 'pylib': PYLIB, 'unity': UNITY}.get(sys.argv[1]) or main_repo())
