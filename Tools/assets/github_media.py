"""Fetch files from Microsoft Rocketbox on GitHub.
  python3 -I github_media.py rocketbox <path-prefix> [...]   (MIT)                      -> $HS_RAW/rocketbox/<path>
A prefix matches every file under it."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
from concurrent.futures import ThreadPoolExecutor
from urllib.parse import quote
S = WORK + '/'
SRC = {'rocketbox': ('microsoft/Microsoft-Rocketbox', S + 'rocketbox_tree.json', dict(title='Microsoft Rocketbox Avatar Library', author='Microsoft', url='https://github.com/microsoft/Microsoft-Rocketbox', license='MIT'))}
def main(src, prefixes):
    repo, tree, cr = SRC[src]
    if not os.path.exists(tree): json.dump(curl_json(f'https://api.github.com/repos/{repo}/git/trees/master?recursive=1'), open(tree, 'w'))
    files = [e for e in json.load(open(tree))['tree'] if e['type'] == 'blob' and any(e['path'].startswith(p) for p in prefixes)]
    def one(e):
        p = e['path']
        return curl(f'https://raw.githubusercontent.com/{repo}/master/' + quote(p), f'{RAW}/{src}/{p}')
    with ThreadPoolExecutor(8) as ex: r = list(ex.map(one, files))
    credit(src, **cr); print(src, sum(r), 'of', len(files), 'files ok')
if __name__ == '__main__': main(sys.argv[1], sys.argv[2:])
