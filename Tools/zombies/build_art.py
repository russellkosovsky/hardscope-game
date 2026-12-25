"""Models and bakes everything the zombies mode puts in a map. Run through Tools/zombies/art.sh:
  Blender -b --factory-startup --disable-autoexec -P Tools/zombies/build_art.py -- [name ...]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from zmlib import *; from shapes import SHAPES, RECTS, ORDER
def materials(main, dark=srgb(38, 38, 36), cream=srgb(196, 184, 150)):
    paint('main', main, .5, .6); paint('dark', dark, .55, .6, .4); paint('cream', cream, .35, .5, .35); metal('chrome', srgb(196, 194, 188), .16, .28, .3, .5); metal('steel', srgb(126, 124, 118), .38, .45); metal('brass', srgb(176, 132, 62), .3, .1, .4, .7); plain('black', srgb(24, 22, 21), .55); plain('paper', srgb(206, 190, 150), .8)
    for f in ('Sign', 'Glow', 'Glass', 'Bottles', 'Hot'): flat(f)
def bottle(x, y, z, h, tint='Bottles'):
    r = h * .19; lathe([(0, 0), (r * .92, 0), (r, h * .04), (r, h * .52), (r * .42, h * .7), (r * .36, h * .9)], (x, y, z), tint, n=12, g='Bottles'); cyl((x, y, z + h * .94), r * .46, h * .1, 'black', n=10); lathe([(r * 1.03, h * .14), (r * 1.03, h * .42)], (x, y, z), 'paper', n=12)
def bulbs(pts, r=.017):
    for p in pts: lathe([(r * .6, 0), (r, r * .8), (r * .8, r * 1.5), (0, r * 1.9)], p, 'Glow', 'y', 10, 'Glow'); lathe([(r * 1.15, -.004), (r * 1.15, r * .5), (r * .7, r * .5)], p, 'chrome', 'y', 10)
def along(pts, step):
    out = []; carry = 0; P = pts + pts[:1]
    for a, b in zip(P, P[1:]):
        L = math.dist(a, b); d = carry
        while d < L: out.append((a[0] + (b[0] - a[0]) * d / L, a[1] + (b[1] - a[1]) * d / L)); d += step
        carry = d - L
    return out
LOOK = dict(ironhide=dict(c=srgb(112, 20, 15), w=.92, h=1.56, r=.03), quickhands=dict(c=srgb(22, 84, 58), w=.86, h=1.6, r=.3), hairtrigger=dict(c=srgb(178, 78, 18), w=.94, h=1.56, r=.1), secondwind=dict(c=srgb(176, 194, 190), w=.8, h=1.6, r=.22), fleetfoot=dict(c=srgb(206, 152, 26), w=.88, h=1.58, r=.16), deadeye=dict(c=srgb(34, 32, 32), w=.78, h=1.6, r=.06))
def perk(k):
    q = LOOK[k]; W, H, R, D = q['w'], q['h'], q['r'], .72; reset(); materials(q['c'], cream=srgb(120, 34, 26) if k == 'secondwind' else srgb(196, 184, 150)); F = -D; pl = .11
    box((0, -D / 2, pl / 2), (W - .07, D - .06, pl), 'dark', .006)
    ww, wz, wh = W - .3, 1.12, .52; round_win = k == 'deadeye'; win = [(.27 * math.cos(math.tau * i / 40), wz + .27 * math.sin(math.tau * i / 40)) for i in range(40)] if round_win else rrect(0, wz, ww, wh, .22 if k == 'quickhands' else .05, 8)
    if round_win: ww = wh = .54
    slot = rrect(.12, .5, .3, .24, .025)
    prism(rrect(0, pl + (H - pl) / 2, W, H - pl, R, 12, True), -.0, F, 'main', .014, 3, holes=[(win, .24), (slot, .2)])
    # window: liner, shelves, bottles, tube light
    if round_win: frame(0, wz, .5, .5, .249, .05, F + .012, F - .03, 'chrome', .008); prism([(.332 * math.cos(math.tau * i / 40), wz + .332 * math.sin(math.tau * i / 40)) for i in range(40)], F + .004, F - .014, 'cream', .004, holes=[(win, 1)])
    else: frame(0, wz, ww - .012, wh - .012, .21 if k == 'quickhands' else .045, .032, F + .012, F - .022, 'chrome', .007)
    iw = ww - .04; box((0, F + .232, wz), (ww - .01, .01, wh - .01), 'cream', 0)
    for sz in (wz - wh / 2 + .035, wz + .005):
        half = iw / 2 if not round_win else math.sqrt(max(.01, .255 ** 2 - (sz - wz) ** 2)) - .01
        box((0, F + .14, sz), (half * 2, .15, .012), 'chrome', .003); n = max(2, int(half * 2 / .098))
        for i in range(n): bottle(-half + (i + .5) * half * 2 / n, F + .13 + .012 * math.sin(i * 7 + sz * 9), sz + .006, .185 if sz < wz else .175)
    cyl((0, F + .1, wz + wh / 2 - (.045 if not round_win else .05)), .013, (ww if not round_win else .3) * .8, 'Glow', 'x', 10, g='Glow')
    v = [(x * .985, wz + (z - wz) * .985) for x, z in win]; bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x, F + .02, z)) for x, z in v]); f.normal_update(); (f.normal.y > 0) and f.normal_flip(); me = bpy.data.meshes.new('g'); bm.to_mesh(me); bm.free(); from zmlib import _add; _add(me, 'Glass', 'Glass', smooth=False)
    # lower front: poster, dispensing slot with flap, coin box, lever
    quad(-W / 2 + .2, .52, .23, .46, F - .006, RECTS['label_' + k], 'Sign', 'Sign'); frame(-W / 2 + .2, .52, .225, .455, .006, .014, F + .004, F - .012, 'chrome', .003)
    frame(.12, .5, .29, .23, .02, .024, F + .01, F - .016, 'chrome', .006); box((.12, F + .1, .5), (.29, .19, .23), 'dark', 0); box((.12, F + .07, .392), (.27, .14, .012), 'steel', .003); box((.12, F + .012, .575), (.27, .012, .09), 'steel', .004, r=rot(-18))
    cx = W / 2 - .085; box((cx, F - .018, .63), (.11, .05, .3), 'chrome', .014, 3); box((cx, F - .045, .72), (.012, .012, .045), 'black', .002); cyl((cx, F - .046, .655), .014, .014, 'steel', 'y', 14); box((cx, F - .045, .55), (.06, .01, .05), 'black', .004)
    lathe([(.026, 0), (.026, .02), (.012, .024), (.012, .075), (.02, .08), (.03, .1), (.026, .125), (0, .135)], (cx, F - .036, .44), 'chrome', 'y', 18); quad(.12, .275, .34, .139, F - .004, RECTS['rules'], 'Sign', 'Sign'); rivets([(.12 + a * .16, F - .004, .275 + b * .06) for a in (-1, 1) for b in (-1, 1)], 'brass', .006)
    # trim
    for z in (pl + .035, .81): box((0, F - .006, z), (W - .02, .018, .022), 'chrome', .006)
    for x in (-1, 1): box((x * (W / 2 - .012), F - .004, .8 - (.8 - pl) / 2), (.02, .016, .8 - pl - .06), 'chrome', .005); [box((x * (W / 2 + .001), -D * .5, .3 + i * .05), (.008, .34, .014), 'dark', .002) for i in range(7)]
    # marquee
    mw, mh = (.98, .49); mz = H + mh / 2 - .02; o = [(x / 2 * mw, mz + z * mh) for x, z in SHAPES[k]]; my = F + .2; prism(o, my + .1, my - .06, 'main', .008, 2); big = [(x * 1.03, mz + (z - mz) * 1.05) for x, z in o]; prism(big, my - .02, my - .075, 'chrome', .006, holes=[([(x * .965, mz + (z - mz) * .945) for x, z in o], 1)]); prism([(x * .97, mz + (z - mz) * .95) for x, z in o], my - .05, my - .06, 'black', 0)
    quad(0, mz, mw * .97, mh * .95, my - .064, RECTS[k], 'Sign', 'Sign', pts=SHAPES[k]); bulbs([(x * 1.0, my - .074, z) for x, z in along([(x * .998, mz + (z - mz) * .998) for x, z in o], .085)], .011)
    for x in (-.22, .22): cyl((x, my + .02, H - .01), .02, .1, 'chrome', n=14)
    if k == 'ironhide':
        for x in (-1, 1): rivets([(x * (W / 2 - .042), F - .001, z) for z in [.16 + i * .1 for i in range(14)]], 'steel', .012); box((x * (W / 2 + .004), -D / 2, 1.2), (.02, D * .9, .07), 'dark', .005); box((x * (W / 2 + .004), -D / 2, .55), (.02, D * .9, .07), 'dark', .005)
        rivets([(x * .1, F - .001, H - .04) for x in range(-4, 5)], 'steel', .012); tube(bend([(-W / 2 - .03, -.2, .0), (-W / 2 - .03, -.2, 1.3), (-W / 2 + .05, -.2, 1.3)]), .02, 'steel')
    if k == 'quickhands':
        for i in range(3): frame(0, pl + (H - pl) / 2, W - .06 - i * .05, H - pl - .06 - i * .05, R - .03 - i * .025, .006, F + .003, F - .006, 'brass', .002) if i == 0 else None
        lathe([(.055, 0), (.055, .018), (.048, .024), (0, .024)], (0, F, .72), 'brass', 'y', 24)
    if k == 'hairtrigger':
        for x in (-1, 1): lathe([(0, 0), (.05, 0), (.055, .02), (.055, 1.34), (.06, 1.36), (.05, 1.4), (.02, 1.44), (0, 1.45)], (x * (W / 2 + .03), F + .12, pl - .04), 'brass', n=18); [lathe([(.061, 0), (.061, .02), (.055, .022)], (x * (W / 2 + .03), F + .12, z), 'dark', n=18) for z in (.35, .8, 1.25)]
    if k == 'secondwind':
        for x in (-1, 1): lathe([(0, 0), (.055, 0), (.062, .012), (.062, .82), (.05, .88), (.02, .92), (.02, .96), (0, .96)], (x * (W / 2 + .075), F + .2, .02), 'cream', n=20); [lathe([(.066, 0), (.066, .03), (.06, .031)], (x * (W / 2 + .075), F + .2, z), 'steel', n=20) for z in (.25, .7)]; lathe([(.03, 0), (.035, .012), (.03, .024), (0, .024)], (x * (W / 2 + .075), F + .2, .98), 'brass', n=14); tube(bend([(x * (W / 2 + .075), F + .2, .95), (x * (W / 2 + .075), F + .2, 1.14), (x * (W / 2 - .02), F + .2, 1.14)], .05), .009, 'brass')
        lathe([(.05, 0), (.05, .014), (.043, .02), (0, .02)], (0, F, .72), 'brass', 'y', 24)
    if k == 'fleetfoot':
        for x in (-1, 1): [prism([(0, 0), (.0, .16 + i * .05), (.05, .1)], -.12 - i * .16, -.128 - i * .16, 'chrome', .002, xf=Matrix.Translation((x * W / 2, 0, 1.15)) @ Matrix.Diagonal((x, 1, 1, 1))) for i in range(3)]
        for i in range(4): box((0, F - .003, .85 + i * .0), (W * .9, .012, .008), 'chrome', .002) if i == 0 else None
    if k == 'deadeye':
        for a in range(4): t = math.tau * a / 4; box((math.cos(t) * .345, F - .02, wz + math.sin(t) * .345), (.05 if a % 2 == 0 else .012, .012, .012 if a % 2 == 0 else .05), 'chrome', .003)
        for x in (-1, 1): box((x * (W / 2 - .03), F - .003, 1.2), (.012, .01, .62), 'brass', .002)
    n = 'Perk_' + k; bake(n, ['Body']); export(n)
def forge():
    reset(); materials(srgb(52, 66, 58), dark=srgb(34, 33, 31)); paint('red', srgb(128, 26, 18), .6, .5); metal('iron', srgb(66, 62, 58), .55, .7, .4, .7); W, D = 2.2, 1.05
    # bed and pedestals
    for x in (-.78, .78): prism([(x - .22, .0), (x + .22, .0), (x + .2, .1), (x + .15, .16), (x + .15, .62), (x + .2, .72), (x - .2, .72), (x - .15, .62), (x - .15, .16), (x - .2, .1)], -.12, -.95, 'main', .016, 3)
    box((0, -.53, .79), (2.0, .86, .16), 'main', .02, 3); box((0, -.55, .885), (1.9, .78, .04), 'steel', .006); [box((0, -.55 + y, .9), (1.88, .03, .025), 'iron', .003) for y in (-.25, 0, .25)]
    box((0, -.5, .4), (1.1, .06, .5), 'dark', .006); [box((-.4 + i * .16, -.54, .4), (.1, .02, .38), 'dark', .004) for i in range(6)]
    # press frame
    for x in (-.52, .52): lathe([(0, 0), (.1, 0), (.1, .05), (.075, .07), (.06, .09), (.06, .82), (.085, .84), (.085, .88), (0, .88)], (x, -.5, .9), 'steel', n=22); lathe([(.095, 0), (.095, .06), (.05, .062), (.05, .1), (0, .1)], (x, -.5, 1.98), 'brass', n=6)
    prism([(-.72, 1.72), (.72, 1.72), (.72, 1.86), (.5, 1.99), (-.5, 1.99), (-.72, 1.86)], -.2, -.8, 'main', .02, 3); quad(0, 1.855, 1.16, .20, -.806, RECTS['forge'], 'Sign', 'Sign', pts=None); rivets([(x, -.8, z) for x in (-.62, .62) for z in (1.78, 1.86)], 'steel', .018)
    # anvil block and glowing mouth of the furnace behind it
    prism([(-.34, .9), (.34, .9), (.3, .98), (.24, 1.02), (.3, 1.06), (.3, 1.1), (-.3, 1.1), (-.3, 1.06), (-.24, 1.02), (-.3, .98)], -.3, -.72, 'iron', .01, 3)
    prism(rrect(0, 1.3, 1.0, .82, .06), -.02, -.2, 'dark', .012, 2, holes=[(rrect(0, 1.24, .62, .3, .1, 8), .1)]); box((0, -.11, 1.24), (.62, .01, .3), 'Hot', 0, g='Hot'); [tube([(-.24 + i * .12, -.19, 1.08), (-.24 + i * .12, -.19, 1.4)], .011, 'iron', 8) for i in range(5)]
    # ram: the mover
    lathe([(0, 0), (.2, 0), (.215, .02), (.215, .07), (.12, .1), (.075, .12), (.075, .34), (0, .34)], (0, -.5, 1.42), 'steel', n=28, g='Mover'); box((0, -.5, 1.56), (1.2, .16, .07), 'iron', .012, g='Mover'); [lathe([(.085, 0), (.085, .11), (.062, .111)], (x, -.5, 1.5), 'brass', n=20, g='Mover') for x in (-.52, .52)]
    lathe([(0, 0), (.15, 0), (.16, .02), (.16, .2), (.12, .24), (.05, .27), (0, .27)], (0, -.5, 1.98), 'red', n=28)
    # flywheel, motor and belt on the right; furnace stack and gauges on the left
    r = .34; c = (1.0, -.5, 1.28); lathe([(r - .05, -.045), (r, -.04), (r, .04), (r - .05, .045), (r - .05, -.045)], c, 'red', 'x', 40); lathe([(0, -.07), (.06, -.07), (.06, .07), (0, .07)], c, 'steel', 'x', 20)
    for i in range(5): a = math.tau * i / 5; p = (c[0], c[1] + math.cos(a) * r * .88, c[2] + math.sin(a) * r * .88); tube([(c[0], c[1] + math.cos(a) * .04, c[2] + math.sin(a) * .04), p], .018, 'red', 8)
    box((.86, -.5, 1.28), (.1, .14, .14), 'main', .012); box((.86, -.5, 1.05), (.09, .3, .32), 'main', .014)
    lathe([(0, 0), (.13, 0), (.14, .02), (.14, .3), (.13, .32), (0, .32)], (.86, -.5, .5), 'dark', 'x', 26); [box((1.02 , -.5 + math.cos(a) * .142, .5 + math.sin(a) * .142), (.26, .012, .012), 'dark', .002) for a in [math.tau * i / 14 for i in range(14)]]
    lathe([(.12, 0), (.12, .03), (.05, .03), (0, .03)], (.8, -.5, .5), 'steel', 'x', 20)
    lathe([(0, 0), (.24, 0), (.24, .04), (.21, .06), (.21, .62), (.23, .64), (.23, .68), (.12, .8), (.09, .84), (.09, 1.2), (0, 1.2)], (-.92, -.5, .87), 'dark', n=26); [lathe([(.217, 0), (.217, .035), (.21, .036)], (-.92, -.5, z), 'steel', n=26) for z in (1.05, 1.35)]; cyl((-.92, -.72, 1.2), .085, .04, 'iron', 'y', 20); cyl((-.92, -.745, 1.2), .05, .014, 'Hot', 'y', 18, g='Hot')
    tube(bend([(-.92, -.5, 2.02), (-.92, -.5, 2.1), (-.92, .0, 2.1)], .06), .07, 'dark', 16)
    for i, (x, z) in enumerate(((-.62, 1.56), (-.62, 1.34))): lathe([(.06, 0), (.068, .01), (.068, .035), (.058, .04)], (x, -.66, z), 'brass', 'y', 22); lathe([(.058, .03), (0, .03)], (x, -.66, z), 'paper', 'y', 22); box((x + .012, -.694, z + .012), (.05, .003, .006), 'black', 0, r=rot(0, -40 - i * 60)); tube(bend([(x, -.66, z), (x, -.5, z), (x + .1, -.5, z)], .03), .01, 'brass', 8)
    tube(bend([(-.7, -.5, 1.0), (-.6, -.24, 1.0), (-.6, -.24, 1.9), (-.3, -.24, 1.9)], .06), .022, 'brass', 12); tube(bend([(.6, -.2, .9), (.6, -.2, 1.78)], .05), .018, 'steel', 10)
    [bolt((x, -.955, z), 'steel', .02) for x in (-.93, -.63, .63, .93) for z in (.06, .68)]
    # caged lamp over the work
    tube(bend([(.66, -.8, 1.74), (.66, -1.0, 1.74), (.6, -1.0, 1.66)], .05), .014, 'steel', 8); lathe([(.02, .09), (.03, .08), (.11, .0), (.115, -.008), (.105, 0), (.025, .075)], (.6, -1.0, 1.57), 'main', n=22); lathe([(0, -.03), (.03, -.02), (.034, .01), (.02, .04)], (.6, -1.0, 1.57), 'Glow', n=12, g='Glow')
    bake('Forge', ['Body', 'Mover']); export('Forge')
def crate():
    reset(); materials(srgb(60, 62, 40)); W, D, H = 1.4, .66, .5; st = [(TMP + '/st_crate.png', (-.52, .52, .1, .46), 'front')]
    wood('olive', srgb(134, 104, 70), srgb(86, 60, 36), (1, 9, 9), st, srgb(206, 196, 160), .7, srgb(62, 66, 40)); wood('raw', srgb(150, 118, 78), srgb(98, 68, 40), (1, 9, 9)); wood('batten', srgb(140, 108, 72), srgb(92, 64, 38), (9, 9, 1), (), None, .7, srgb(56, 60, 36)); wood('straw', srgb(172, 140, 74), srgb(112, 82, 36), (3, 3, 3)); metal('strap', srgb(92, 88, 80), .5, .7)
    y0 = D / 2
    for s, y in ((1, -y0 + .012), (-1, y0 - .012)):
        for i in range(3): box((0, y, .1 + i * .157), (W - .02, .024, .15), 'olive', .004)
    for x in (-1, 1): [box((x * (W / 2 - .014), 0, .1 + i * .157), (.024, D - .05, .15), 'olive', .004) for i in range(3)]; [box((x * (W / 2 + .004), y, H / 2 + .01), (.03, .07, H - .02), 'batten', .005) for y in (-.24, .24)]
    box((0, 0, .035), (W - .04, D - .04, .03), 'raw', .003); [box((x, 0, .014), (.09, D, .028), 'raw', .004) for x in (-.5, 0, .5)]
    random.seed(2); [tube([(x, y, .3 + random.uniform(-.01, .04)), (x + random.uniform(-.12, .12), y + random.uniform(-.1, .1), .3 + random.uniform(.0, .07)), (x + random.uniform(-.2, .2), y + random.uniform(-.14, .14), .29)], .0035, 'straw', 4) for x, y in [(random.uniform(-.6, .6), random.uniform(-.24, .24)) for _ in range(48)]]; box((0, 0, .29), (W - .06, D - .06, .02), 'straw', 0)
    for x in (-1, 1):
        for y in (-1, 1): box((x * (W / 2 - .02), y * (y0 + .002), H / 2), (.07, .006, H * .96), 'strap', .001); [bolt((x * (W / 2 - .02), -y0 - .004, z), 'strap', .008) for z in (.08, .25, .42)] if y < 0 else None
        tube(bend([(x * (W / 2 + .02), -.12, .36), (x * (W / 2 + .06), -.11, .28), (x * (W / 2 + .06), .11, .28), (x * (W / 2 + .02), .12, .36)], .04), .012, 'straw', 8)
        box((x * .42, -y0 - .008, H - .03), (.05, .016, .07), 'strap', .004); tube([(x * .42 - .02, -y0 - .022, H - .02), (x * .42 + .02, -y0 - .022, H - .02)], .006, 'strap', 8)
    hz = H + .004; [box((0, -y0 + .11 + i * .22, hz + .013), (W, .212, .026), 'olive', .004, g='Mover') for i in range(3)]; [box((x, 0, hz + .036), (.09, D, .022), 'batten', .005, g='Mover') for x in (-.5, .5)]; [box((x, -y0 - .004, hz + .01), (.05, .008, .06), 'strap', .002, g='Mover') for x in (-.42, .42)]; [bolt((x, y, hz + .046), 'strap', .008, 'z', 'Mover') for x in (-.5, .5) for y in (-.25, -.08, .08, .25)]
    box((0, 0, .305), (W - .16, D - .16, .004), 'Hot', 0, g='Glow'); [cyl((x, y0 + .006, hz - .004), .012, .12, 'strap', 'x', 10) for x in (-.4, .4)]
    bake('Crate', ['Body', 'Mover']); export('Crate', {'Mover': (0, y0, hz)})
def cratespot():
    reset(); wood('raw', srgb(132, 104, 70), srgb(84, 60, 38), (1, 9, 9), (), None, .9); metal('strap', srgb(92, 88, 80), .55, .9)
    random.seed(5); [box((0, 0 + y, .1), (1.5 + random.uniform(-.05, .04), .1, .022), 'raw', .004, r=rot(0, 0, random.uniform(-.8, .8))) for y in (-.35, -.21, -.07, .08, .22, .36)]; [box((x, 0, .045), (.1, .82, .088), 'raw', .006) for x in (-.66, 0, .66)]; [bolt((x, y, .108), 'strap', .007, 'z') for x in (-.66, 0, .66) for y in (-.35, -.21, -.07, .08, .22, .36)]
    bake('CrateSpot', ['Body'], 1024); export('CrateSpot')
def power():
    reset(); materials(srgb(74, 88, 78)); paint('red', srgb(136, 24, 16), .6, .5); plain('slate', srgb(44, 46, 48), .5, 0, .2); plain('china', srgb(196, 188, 168), .22, 0, .04, .7); metal('copper', srgb(170, 98, 60), .34, .1, .5, .8); W, H, z0 = .96, 1.5, .4; cz = z0 + H / 2
    prism(rrect(0, cz, W, H, .02), 0, -.2, 'main', .008, 2, holes=[(rrect(0, cz - .06, W - .1, H - .22, .01), .16)]); box((0, -.045, cz - .06), (W - .1, .012, H - .22), 'slate', 0); box((0, -.21, z0 + H + .012), (W + .05, .44, .024), 'main', .006, r=rot(6)); quad(0, z0 + H - .085, .5, .14, -.206, RECTS['breaker'], 'Sign', 'Sign'); rivets([(x, -.205, z0 + H - .085) for x in (-.29, .29)], 'brass', .009)
    for x in (-.24, 0, .24):   # knife switch: jaws and fuses
        for z in (1.5, 1.0): lathe([(.045, 0), (.05, .012), (.04, .03), (.045, .045), (0, .045)], (x, -.05, z), 'china', 'y', 18); [box((x + s * .013, -.115, z), (.006, .05, .06), 'copper', .002) for s in (-1, 1)]
        box((x, -.115, 1.25), (.014, .034, .5), 'copper', .004) if False else None
        [lathe([(.022, -.07), (.026, -.066), (.026, -.045), (.02, -.043), (.02, .043), (.026, .045), (.026, .066), (.022, .07)], (x + dx, -.085, .72), 'china' if dx else 'copper', n=14) for dx in (-.05, .05)]; tube(bend([(x, -.06, .95), (x, -.07, .82), (x, -.07, .8)], .03), .009, 'copper', 8)
    # lever: three blades and a yoke with a wooden grip, turning about the lower jaws
    for x in (-.24, 0, .24): box((x, -.115, 1.25), (.014, .034, .53), 'copper', .004, g='Mover')
    box((0, -.13, 1.44), (.56, .03, .05), 'black', .008, g='Mover'); tube([(0, -.13, 1.44), (0, -.13, 1.62)], .013, 'steel', 10, 'Mover'); lathe([(0, 0), (.02, 0), (.027, .02), (.03, .07), (.024, .13), (.028, .16), (.018, .18), (0, .182)], (0, -.13, 1.6), 'red', n=18, g='Mover')
    for i, x in enumerate((-.3, 0, .3)): lathe([(.03, 0), (.036, .008), (.036, .02), (.026, .022)], (x, -.2, z0 + .075), 'brass', 'y', 18); lathe([(.026, .018), (.024, .032), (.012, .042), (0, .044)], (x, -.2, z0 + .075), 'Glow', 'y', 14, 'Glow')
    for x in (-.3, -.1, .1, .3): cyl((x, -.09, .2), .024, .42, 'steel', n=14); lathe([(.034, 0), (.034, .03), (.024, .03)], (x, -.09, z0 - .035), 'steel', n=14)
    for z in (.7, 1.5): cyl((W / 2 + .006, -.19, z), .012, .12, 'steel', n=10)
    box((.0, -.02, .06), (W, .04, .05), 'steel', .004); bake('Power', ['Body', 'Mover']); export('Power', {'Mover': (0, -.115, 1.0)})
def trapswitch():
    reset(); materials(srgb(150, 116, 24)); paint('red', srgb(136, 24, 16), .6, .5); prism(rrect(0, 0, .3, .44, .03), 0, -.13, 'main', .01, 3); frame(0, 0, .24, .38, .02, .008, -.125, -.138, 'dark', .002); lathe([(.05, 0), (.055, .01), (.05, .02), (0, .02)], (0, -.13, -.04), 'steel', 'y', 20)
    tube([(0, -.15, -.04), (0, -.2, .07)], .011, 'steel', 10, 'Mover'); lathe([(0, 0), (.022, .006), (.028, .026), (.022, .046), (0, .052)], (0, -.195, .06), 'red', n=16, g='Mover'); lathe([(.022, 0), (.026, .008), (.026, .018)], (.075, -.13, .15), 'brass', 'y', 16); lathe([(.021, .014), (.018, .03), (0, .036)], (.075, -.13, .15), 'Glow', 'y', 14, 'Glow')
    cyl((0, -.06, .42), .02, .42, 'steel', n=12); cyl((0, -.06, .225), .03, .03, 'steel', n=6); [bolt((x, -.13, z), 'steel', .01) for x in (-.125, .125) for z in (-.19, .19)]; bake('TrapSwitch', ['Body', 'Mover'], 512); export('TrapSwitch', {'Mover': (0, -.14, -.04)})
def trappole():
    reset(); materials(srgb(78, 80, 78)); plain('china', srgb(150, 92, 66), .18, 0, .03, .6); metal('copper', srgb(170, 98, 60), .3, .1, .5, .7); box((0, -.02, 1.15), (.16, .04, 2.3), 'main', .006); box((0, -.05, .06), (.24, .1, .12), 'dark', .01)
    for z in (.35, .85, 1.35, 1.85, 2.2): lathe([(.05, 0), (.05, .02), (.034, .024), (.05, .036), (.05, .046), (.032, .05), (.046, .062), (.046, .072), (.024, .078), (.024, .1), (0, .1)], (0, -.04, z), 'china', 'y', 18); lathe([(0, 0), (.03, .004), (.036, .024), (.024, .044), (0, .05)], (0, -.13, z), 'copper', 'y', 16)
    tube([(.05, -.06, .1), (.05, -.06, 2.25)], .008, 'copper', 8); tube([(-.05, -.06, .1), (-.05, -.06, 2.25)], .008, 'copper', 8); [tube([(x, -.06, z), (0, -.1, z)], .005, 'copper', 6) for z in (.35, .85, 1.35, 1.85, 2.2) for x in (-.05, .05)]; [bolt((x, -.04, z), 'steel', .011) for x in (-.06, .06) for z in (.6, 1.6)]; bake('TrapPole', ['Body'], 1024); export('TrapPole')
def planks():
    reset(); wood('p', srgb(140, 116, 88), srgb(88, 66, 46), (1, 9, 9), (), None, .8); metal('nail', srgb(96, 86, 76), .55, .9); random.seed(11)
    for k in range(4):
        L, w, t = 1.7, .16, .028; g = f'Plank{k}'; n = 17; oy = k * .5   # laid out side by side for baking, exported at the origin
        def end(s): return [(s * (L / 2 - random.uniform(0, .05)), -w / 2 + w * i / 5) for i in range(6)]
        r, l = end(1), end(-1); top = [(-L / 2 + L * i / n, w / 2 + random.uniform(-.006, .004)) for i in range(n - 1, 1, -1)]; bot = [(-L / 2 + L * i / n, -w / 2 + random.uniform(-.004, .006)) for i in range(2, n)]; pts = r + top + l[::-1] + bot
        prism(pts, t / 2, -t / 2, 'p', .0035, 1, g, xf=Matrix.Translation((0, oy, 0)), angle=50)
        for x in (-1, 1): [bolt((x * (L / 2 - .1) + random.uniform(-.02, .02), oy - t / 2, z + random.uniform(-.01, .01)), 'nail', .006, g=g) for z in (-.04, .045)]
    bake('Planks', [f'Plank{k}' for k in range(4)], 2048)
    for k in range(4): PARTS[f'Plank{k}'][0].data.transform(Matrix.Translation((0, -k * .5, 0)))
    export('Planks')
def powerups():
    # The Deathblow skull is not made here: it is a CC BY model by egelsky, fetched with Tools/assets/prop.py (see credits.json).
    # ammo can
    reset(); materials(srgb(70, 74, 44)); paint('can', srgb(112, 120, 68), .5, .3, .4, [(TMP + '/st_ammo.png', (-.12, .12, -.09, .09), 'xz')], srgb(224, 190, 90)); prism(rrect(0, 0, .32, .22, .02), .075, -.075, 'can', .008, 3); box((0, 0, .118), (.335, .165, .028), 'can', .007); tube(bend([(-.09, 0, .13), (-.08, 0, .175), (.08, 0, .175), (.09, 0, .13)], .03), .008, 'steel', 8); box((.172, 0, .06), (.014, .06, .1), 'steel', .004); [lathe([(0, 0), (.011, 0), (.012, .004), (.012, .06), (.007, .072), (.007, .08), (.004, .1), (0, .108)], (-.12 + i * .034, -.095, -.105), 'brass', n=10) for i in range(8)]; bake('PowerUp_Resupply', ['Body'], 1024); export('PowerUp_Resupply')
    # coins
    reset(); s = [(TMP + '/st_coin.png', (-.15, .15, -.15, .15), 'xz')]; metal('brass', srgb(196, 146, 62), .26, .0, .4, .7); paint('stamp', srgb(204, 152, 64), 0, 0, .3, s, srgb(70, 40, 14)); paint('back', srgb(204, 152, 64), 0, 0, .3, [(TMP + '/st_coin.png', (-.06, .24, -.21, .09), 'xz')], srgb(70, 40, 14)); lathe([(0, 0), (.165, 0), (.175, .008), (.175, .03), (.165, .038), (.15, .038), (.146, .03), (0, .03)], (0, 0, 0), 'stamp', 'y', 40); lathe([(0, 0), (.165, 0), (.175, .008), (.175, .03), (.165, .038), (.15, .038), (.146, .03), (0, .03)], (.09, .05, -.06), 'back', 'y', 40, r=rot(0, 0, 194)); [box((math.cos(a) * .175, -.019, math.sin(a) * .175), (.008, .036, .008), 'brass', 0, r=rot(0, -math.degrees(a))) for a in [math.tau * i / 48 for i in range(48)]]; bake('PowerUp_DoublePay', ['Body'], 1024); export('PowerUp_DoublePay')
    # bomb
    reset(); materials(srgb(104, 114, 78)); paint('band', srgb(212, 158, 30), .5, .3); lathe([(0, 0), (.05, .012), (.095, .05), (.115, .11), (.115, .2), (.1, .27), (.06, .35), (.045, .38), (0, .385)], (0, 0, -.2), 'main', n=28); lathe([(.1165, .13), (.1175, .135), (.1175, .165), (.1165, .17)], (0, 0, -.2), 'band', n=28); [box((math.cos(a) * .075, math.sin(a) * .075, .165), (.09, .006, .1), 'main', .002, r=rot(0, 0, math.degrees(a))) for a in [math.tau * (i + .5) / 4 for i in range(4)]]; frame(0, 0, .17, .17, .02, .008, .05, -.05, 'main', .002).data.transform(Matrix.Translation((0, 0, .17)) @ rot(90)); lathe([(0, -.02), (.018, -.012), (.02, .01), (.03, .014)], (0, 0, -.2), 'brass', n=14); bake('PowerUp_Nuke', ['Body'], 1024); export('PowerUp_Nuke')
    # hammer over a board
    reset(); materials(srgb(120, 30, 20)); wood('board', srgb(160, 124, 80), srgb(104, 72, 42), (1, 9, 9)); wood('ash', srgb(178, 140, 90), srgb(126, 86, 48), (9, 9, 1)); box((0, .03, -.02), (.42, .026, .11), 'board', .004, r=rot(0, 24)); R = rot(0, -32); M = lambda x, z: tuple(R @ Vector((x, -.02, z))); o = lathe([(0, -.2), (.017, -.2), (.02, -.17), (.016, -.08), (.013, .06), (.012, .13), (0, .13)], (0, -.02, 0), 'ash', n=14, r=R); o = lathe([(0, -.07), (.026, -.07), (.028, -.06), (.028, -.035), (.018, -.025), (.022, .02), (0, .02)], M(0, .14), 'steel', 'x', 18, r=R); box(M(.045, .147), (.075, .03, .016), 'steel', .004, r=R @ rot(0, 14)); [bolt(tuple(rot(0, 24) @ Vector((x, .018, -.02 + z))), 'steel', .009) for x in (-.17, .17) for z in (-.025, .025)]; bake('PowerUp_Barricade', ['Body'], 1024); export('PowerUp_Barricade')
    # price tag
    reset(); materials(srgb(160, 30, 20)); paint('tag', srgb(186, 34, 22), .4, .1, .4, [(TMP + '/st_tag.png', (-.13, .13, -.17, .09), 'xz')], srgb(240, 222, 176)); hole = [(.018 * math.cos(math.tau * i / 16), .155 + .018 * math.sin(math.tau * i / 16)) for i in range(16)]; prism([(-.15, -.2), (.15, -.2), (.15, .12), (.07, .2), (-.07, .2), (-.15, .12)], .008, -.008, 'tag', .003, holes=[(hole, 1)]); lathe([(.018, 0), (.03, .001), (.03, .004), (.018, .006)], (0, -.008, .155), 'brass', 'y', 18); tube(bend([(0, .0, .155), (.02, -.03, .22), (.09, 0, .25), (.05, .04, .2), (0, .01, .155)], .04), .004, 'paper', 6); bake('PowerUp_CrateSale', ['Body'], 1024); export('PowerUp_CrateSale')
JOBS = {**{'Perk_' + k: (lambda k=k: perk(k)) for k in ORDER}, 'Forge': forge, 'Crate': crate, 'CrateSpot': cratespot, 'Power': power, 'TrapSwitch': trapswitch, 'TrapPole': trappole, 'Planks': planks, 'PowerUps': powerups}
want = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
for n in want or JOBS: JOBS[n]()
