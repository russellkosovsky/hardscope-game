"""Which textures may be smaller in the app than TextureDiet's rule allows, and by how much: Tools/assets/diet.tsv (longest side, path, "solid"), read by TextureDiet.Limit.
  1. python3 -I Tools/u.py method Hardscope.EditorTools.TextureNeed.Write -- -hsOut <need.tsv>       texels against pixels, from the nearest place where somebody can stand
  2. S/venv/bin/python Tools/assets/diet.py <need.tsv>
Rules, from pictures of every map before and after (24 December 2026, 1 = one texel for a pixel of tier High at one metre):
  colour maps keep at least 0.9 of what the screen shows, and so do the normal maps of ground, walls and floors: at 0.5 plaster, brick, concrete, asphalt and bark lost their grain in the sun. Normal maps of props 0.35; masks (metal, occlusion, smoothness) 0.25, surfaces 0.3, in the dark White House one step more, down to 0.14.
  SEEN: what looked softer in those pictures all the same keeps its size, and so does what no picture shows in its map.
  "solid": the picture is stored with transparency and has none; it takes the format with half the bytes.
  Never touched: guns, hands, people, machines, effects, menus, and what a shader lays out in a way TextureNeed does not know.
Files that are the same byte for byte get the same limit, so that SharedTextures can make one of them."""
import collections, glob, hashlib, os, sys
from PIL import Image
R = os.path.abspath(os.path.dirname(os.path.abspath(__file__)) + '/../..'); os.chdir(R); LEAST = dict(BC=.9, E=.9, N=.35, MAS=.25); TILED = dict(BC=.9, E=.9, N=.9, MAS=.3)
SEEN = tuple(f'/T_{n}' for n in 'CarpetRed_ Fur_ WoodBurnt_ SilkBlue_ SilkBlueGold_ LinenWhite_ LeatherBlack_ CreamPaint_ SteelGrey_ BunkerPaint_ MarbleChecker_ MarbleBlack_ RubbleFloor_ OakOld_ BarkWood_ BrickBare_ BarrelRust_ PlankRaw_ BrickShed_ ChequerPlate_ TreadPlate_ ConcreteYard_ AirconUnit_ VaseBrass_ BustMarble_ StonesA_ SatDish_1_ Ivy_0_MAS Lantern_1_MAS BookSpill_ MudPlaster_ ClockDial_ WatchDial_ GeneratorOld_ PortaToilet_ Extinguisher_1_ Extinguisher_2_ BTR_ XmasTree_1_MAS'.split())
KEEP = ('Assets/Game/Weapons/', 'Assets/Game/Characters/', 'Assets/Game/Vfx/', 'Assets/Game/UI/', 'Assets/Game/Zombies/Art/')
need = {}
for l in open(sys.argv[1]): s, w, h, u, p, by = l.rstrip('\n').split('\t'); need[p] = (float(s), max(int(w), int(h)))
kind = lambda p: os.path.splitext(p)[0].rsplit('_', 1)[-1]
same = collections.defaultdict(list); size = collections.defaultdict(list)
for p in glob.glob('Assets/Game/**/T_*.*', recursive=True):
    if p.endswith(('.png', '.jpg')): size[os.path.getsize(p)].append(p)
for l in size.values():
    for p in l: same[hashlib.md5(open(p, 'rb').read()).hexdigest() if len(l) > 1 else p].append(p)
def limit(p):
    """The smallest side this one file can live with; None = leave it alone."""
    if p.startswith(KEEP) or p not in need or any(x in p for x in SEEN): return None
    s, n = need[p]; k = kind(p); least = TILED if '/Surfaces/' in p else LEAST; m = n
    if k not in LEAST or s <= 0: return None
    while s / (n / m) / 2 >= least[k] and m > max(128, n // 4): m //= 2
    if m == n and k == 'MAS' and 'Maps/WhiteHouse/' in p and s / 2 >= .14 and m > 256: m //= 2
    return m if m < n else None
out = {}
for l in same.values():
    L = [limit(p) for p in l]
    if None in L: continue
    for p in l: out[p] = max(L)
def solid(p):
    if not p.endswith('_BC.png') or not p.startswith(('Assets/Game/Maps/', 'Assets/Game/Environment/')) or '/Dev/' in p: return False
    im = Image.open(p); return im.mode == 'RGBA' and im.getextrema()[3][0] >= 250
full = {p for l in same.values() if solid(l[0]) for p in l}; [out.setdefault(p, 2048) for p in full]
open('Tools/assets/diet.tsv', 'w').write(''.join(f'{n}\t{p}' + ('\tsolid' if p in full else '') + '\n' for p, n in sorted(out.items()))); print(len(out), 'textures,', len(full), 'solid,', dict(collections.Counter(f'{kind(p)} {n}' for p, n in out.items())))
