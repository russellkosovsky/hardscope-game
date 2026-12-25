"""Fetch styles of the 100STYLE motion capture (CC BY 4.0) without the whole 1.4 GB archive: reads its directory and then only the files asked for.
  python3 -I style100.py Swat Neutral:FW,FR [...]    -> $HS_RAW/style100/100STYLE/<Style>/<Style>_<Gait>.bvh   (gaits: FW FR BW BR SW SR ID TR1)"""
import sys, os, struct, zlib, subprocess
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
URL, SIZE = 'https://zenodo.org/records/8127870/files/100STYLE.zip', 1468515354
def part(lo, hi):
    r = subprocess.run(['curl', '-sfL', '--retry', '3', '--connect-timeout', '15', '-m', '300', '-A', UA, '-r', f'{lo}-{hi - 1}', URL], capture_output=True)
    if len(r.stdout) != hi - lo: sys.exit(f'FAILED bytes {lo}-{hi}')
    return r.stdout
def directory():
    d = part(SIZE - 400000, SIZE); e = d.rfind(b'PK\x05\x06'); off = struct.unpack('<I', d[e + 16:e + 20])[0]; p = off - (SIZE - len(d)); r = {}
    while d[p:p + 4] == b'PK\x01\x02': cs, us, nl, el, cl = struct.unpack('<IIHHH', d[p + 20:p + 34]); lo = struct.unpack('<I', d[p + 42:p + 46])[0]; r[d[p + 46:p + 46 + nl].decode()] = (lo, cs, us); p += 46 + nl + el + cl
    return r
def main(want):
    files = directory()
    for w in want:
        s, _, g = w.partition(':')
        for n, (lo, cs, us) in files.items():
            if not n.startswith(f'100STYLE/{s}/') or not n.endswith('.bvh') or g and n[:-4].split('_')[-1] not in g.split(','): continue
            out = f'{RAW}/style100/{n}'
            if os.path.exists(out) and os.path.getsize(out) == us: continue
            d = part(lo, lo + 30 + 400 + cs); a = 30 + sum(struct.unpack('<HH', d[26:30])); os.makedirs(os.path.dirname(out), exist_ok=True); open(out, 'wb').write(zlib.decompress(d[a:a + cs], -15)); print(out, us)
    credit('100style', title='100STYLE motion capture dataset', author='Ian Mason, Sebastian Starke, Taku Komura', url='https://www.ianxmason.com/100style/', license='CC BY 4.0')
if __name__ == '__main__': main(sys.argv[1:])
