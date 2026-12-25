"""State rooms: fireplaces, chandeliers, curtains, the gala table, chairs, candelabra, doors, carpets, dust sheets.   Blender ... -P Tools/maps/whitehouse/rooms.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
import random
G, BR, WP, MA, FL = 'GoldLeaf', 'Brass', 'WhitePaint', 'Mahogany', 'MahoganyFlame'
def crystal(s, p, r, h, m='CrystalBright'): s.lathe([(0, -h), (r, 0), (0, h * .6)], m, 4, p, smooth=False)
def _tube(p, r, m, n=6): g = Mesh(); g.tube(p, r, m, n); return g
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))
# ---------------------------------------------------------------- fireplaces
def _bracket(st, orn):
    g = Mesh(); g.box((0, -.02, .42), (.21, .045, .78), st, .006); g.lathe([(0, 0), (.055, 0), (.060, .20)], st, 16, M=T((-.10, -.055, .80)) @ R(90, 'Y')); g.tube([(0, -.045, .30 + .05 * i) for i in range(10)], [.012 + .0035 * i for i in range(10)], st, 10)
    for i in range(3): feather(g, T((0, -.055 - .002 * i, .66 - .11 * i)), .16, .13 - .015 * i, st, .5, False, 4)
    g.lathe([(0, 0), (.022, 0), (.022, .212), (0, .212)], orn, 12, M=T((-.106, -.055, .80)) @ R(90, 'Y')); return g
def _log(L, r, seed): g = Mesh(); q = random.Random(seed); n = 6; g.tube([(L * (i / n - .5), q.uniform(-.008, .008), q.uniform(-.008, .008)) for i in range(n + 1)], [r * q.uniform(.86, 1.1) for i in range(n + 1)], 'Bark', 9); return g
def _lump(q): g = Mesh(); s = q.uniform(.02, .05); g.box((0, 0, 0), (s, s * .8, s * .7), 'Charcoal', .006); return g
def fireplace(name, stone, field, orn, style):
    """1.96 wide, 1.35 high, 0.46 deep, flat back; opening 1.2 x 1.0, brick black inside, with fire dogs, grate and logs. Origin: floor, back edge on the wall. The hearth stone reaches 45 cm into the room."""
    k = Kit(name, 'Tile', lods=3); m = k.m; W, H, D, ow, oh = 1.80, 1.22, .40, 1.2, 1.0; f = -D; random.seed(name)
    m.box((0, -.435, .012), (2.05, .83, .024), 'MarbleBlack' if stone == 'MarbleWhite' else 'MarbleWhite', .006)
    for s in (-1, 1):
        x = s * (ow / 2 + .15); m.box((x, -D / 2, H / 2), (.30, D, H), stone, .006); m.box((x, f - .012, .075), (.33, .055, .15), stone, .006)
        if style == 'columns':
            m.lathe([(.058, 0), (.066, .012), (.058, .03), (.050, .045), (.048, .40), (.042, .76), (.050, .775), (.056, .80), (.066, .815), (.066, .84)], field, 18, (x, f - .062, .15)); m.box((x, f - .055, .078), (.17, .13, .144), stone, .005); m.box((x, f - .055, 1.015), (.17, .13, .05), stone, .004)
        elif style == 'panels': panel(m, (x, f - .001, .56), .20, .70, stone, frame=orn, face=field)
        else: m.add(_bracket(stone, orn), T((x, f, .15)))
        for i in range(4): feather(m, T((x, f - .008, 1.17)) @ R(-45 + 30 * i, 'Y') @ T((0, 0, -.004)), .055, .030, orn, .1, False, 3)
    m.box((0, -D / 2, (oh + H) / 2), (ow, D, H - oh), stone, .006); m.box((0, f - .004, (oh + H) / 2 + .004), (.52, .02, .15), field, .003); seal(m, (0, f - .015, (oh + H) / 2 + .004), .062, rim=orn)
    for s in (-1, 1):  # garlands beside the tablet
        for i in range(9): t = i / 9; p = Vector((s * (.30 + .27 * t), f - .012, 1.145 - .065 * math.sin(math.pi * t))); [feather(m, T(p) @ R(s * (-90 + 40 * q + (i - 4.5) * 9), 'Y'), .040, .017, orn, .2, False, 2) for q in (-1, 1)]; m.ball(p + Vector((0, -.008, 0)), .010, orn, 6, 4)
    around(m, W, D, H, grow(CORNICE, 1.15), stone); m.box((0, -D / 2 - .035, H + .085), (W + .16, D + .09, .044), stone, .009); m.add(moulding(ow, oh, [(0, 0), (.028, 0), (.028, .010), (.010, .018), (0, .010)], orn), T((0, f, oh / 2 + .002)))
    for q in ([(-.6, f, oh), (-.6, f, 0), (-.42, -.03, 0), (-.42, -.03, oh)], [(.6, f, 0), (.6, f, oh), (.42, -.03, oh), (.42, -.03, 0)], [(-.42, -.03, 0), (.42, -.03, 0), (.42, -.03, oh), (-.42, -.03, oh)], [(-.6, f, oh), (-.42, -.03, oh), (.42, -.03, oh), (.6, f, oh)]): m.quad(q, [(p[0] + p[1], p[2]) for p in q], 'Brick1814')
    m.box((0, -.20, .030), (1.0, .34, .012), 'Ash', .003); m.box((0, -.045, .42), (.66, .016, .62), 'Iron', .006); m.add(moulding(.60, .56, [(0, 0), (.02, 0), (.02, .012), (0, .012)], 'Iron'), T((0, -.053, .42))); disc(m, (0, -.056, .44), .15, 'Seal')
    for s in (-1, 1):  # dogs
        x = s * .34; m.lathe([(.030, 0), (.012, .03), (.018, .08), (.010, .12), (.022, .20), (.010, .25), (.030, .29), (.034, .32), (.018, .355), (.008, .365), (.014, .385), (0, .41)], BR, 14, (x, f + .06, .045)); m.tube([(x, f + .06, .14), (x, -.08, .14), (x, -.08, .03)], .010, 'Iron', 6); [m.tube(bez([(x, f + .06, .08), (x + q * .07, f + .05, .10), (x + q * .07, f + .05, .036)], 5), .009, BR, 6) for q in (-1, 1)]
    for i in range(4): m.box((0, -.12 - .055 * i, .150), (.74, .014, .014), 'Iron', .002)
    for i in range(6): m.add(_log(random.uniform(.46, .66), random.uniform(.034, .048), i), T((random.uniform(-.04, .04), -.11 - .075 * (i % 3) - .03 * (i // 3), .20 + .085 * (i // 3))) @ R(random.uniform(-12, 12)) @ R(random.uniform(-7, 7), 'Y'))
    for i in range(20): m.add(_lump(random), T((random.uniform(-.30, .30), random.uniform(-.30, -.10), random.uniform(.045, .06))) @ R(random.uniform(0, 360)))
    for s in (-1, 1): k.col((s * .75, -D / 2, .66), (.32, D + .03, 1.32))
    k.col((0, -D / 2, 1.17), (W + .1, D + .06, .36)); k.col((0, -.05, .5), (1.3, .08, 1.0)); k.col((0, -.42, .012), (2.05, .83, .024)); k.save()
@prop
def FireplaceRed(): fireplace('FireplaceRed', 'MarbleWhite', 'MarbleBlack', G, 'panels')
@prop
def FireplaceGreen(): fireplace('FireplaceGreen', 'MarbleWhite', 'MarbleWhite', 'MarbleWhite', 'brackets')
@prop
def FireplaceBlue(): fireplace('FireplaceBlue', 'MarbleWhite', 'MarbleBlack', G, 'columns')
@prop
def FireplaceGold(): fireplace('FireplaceGold', 'MarbleBlack', 'MarbleWhite', G, 'columns')
# ---------------------------------------------------------------- light
def _cup(lit=True):
    g = Mesh(); g.lathe([(0, -.012), (.016, -.008), (.042, 0), (.044, .006), (.014, .008), (.014, .032), (.017, .036), (.012, .037)], G, 10); g.lathe([(.0105, .030), (.0105, .115), (0, .118)], 'Wax', 7); g.lathe([(.004, .116), (.0095, .130), (.0085, .145), (0, .170)], 'GlowBulb' if lit else 'BulbOff', 6); return g
def chandelier(m, lit=True, arms=(12, 6), rad=(.72, .44), strands=20):
    """Hangs from the origin: chain, crown, two rings of arms, strings of cut glass, a basket and a ball below. 2.1 m high."""
    m.lathe([(0, -.07), (.02, -.07), (.06, -.05), (.10, -.015), (.09, 0), (0, 0)], G, 20); chain(m, (0, 0, -.07), (0, 0, -.50), BR, .06, .006)
    m.lathe([(0, -1.98), (.03, -1.97), (.045, -1.93), (.02, -1.89), (.03, -1.82), (.10, -1.72), (.11, -1.66), (.05, -1.58), (.035, -1.45), (.06, -1.36), (.075, -1.28), (.04, -1.20), (.025, -1.0), (.05, -.92), (.055, -.86), (.02, -.78), (.02, -.62), (.05, -.58), (.03, -.52), (0, -.50)], G, 16); crown = -.62; m.lathe([(.15, 0), (.165, .004), (.175, .05), (.165, .054), (.15, 0)], G, 24, (0, 0, crown))
    for i in range(12): feather(m, R(30 * i) @ T((0, -.168, crown + .045)) @ R(180, 'Y') @ R(-14, 'X'), .09, .055, G, -.2, True, 3)
    ring = -1.42; r0 = rad[0] * .80; m.lathe([(r0 - .012, 0), (r0 + .012, 0), (r0 + .016, .02), (r0 + .008, .034), (r0 - .012, .034), (r0 - .012, 0)], G, 40, (0, 0, ring))
    for n, r, z0, z1, z2 in ((arms[0], rad[0], -1.66, -1.78, -1.30), (arms[1], rad[1], -1.24, -1.34, -.98)):
        for i in range(n):
            a = R(360 * (i + .5) / n); m.add(_tube(bez([(0, -.05, z0), (0, -r * .45, z1 - .10), (0, -r * 1.12, z1 + .02), (0, -r, z2 - .03)], 9), [.013, .012, .011, .010, .010, .009, .009, .009, .009, .010], G, 6), a); m.add(_cup(lit), a @ T((0, -r, z2 - .035)))
            for q in (0, 120, 240): crystal(m, tuple(a @ T((0, -r, z2 - .035)) @ R(q) @ Vector((0, -.042, -.045))), .009, .030)
    for i in range(strands):
        a = R(360 * i / strands); h = crown - ring
        for j in range(13): t = (j + .5) / 13; crystal(m, tuple(a @ Vector((0, -(.165 + (r0 - .165) * t ** 1.7), crown - h * t))), .0085, .026)
        for j in range(9): t = (j + .5) / 9; crystal(m, tuple(a @ Vector((0, -(r0 * math.cos(t * 1.45) ** .8 + .02), ring - .56 * math.sin(t * 1.45)))), .0085 + .003 * t, .027)
    crystal(m, (0, 0, -2.06), .040, .07)
@prop
def ChandelierState(): k = Kit('ChandelierState', 'Metal', collider='none'); chandelier(k.m); k.save()
@prop
def ChandelierStateDark(): k = Kit('ChandelierStateDark', 'Metal', collider='none'); chandelier(k.m, False); k.save()
@prop
def TrapChandelier():
    """The one of the ball room that falls (ZmTrap loads it by name): 1.7 m wide, moves, one small lamp."""
    k = Kit('TrapChandelier', 'Metal', prefab='Resources/Zm/TrapChandelier.prefab', still=False, collider='none'); g = Mesh(); chandelier(g); k.m.add(g, S(1.14)); k.lamp = [0, -1.5, 0, 1, .72, .42, 3.0, 7.0]; k.save()
@prop
def ChandelierSmall(): k = Kit('ChandelierSmall', 'Metal', collider='none'); g = Mesh(); chandelier(g, True, (8, 0), (.62, .3), 14); k.m.add(g, S(.62)); k.save()
@prop
def ChandelierCrashed():
    """On the floor, on its side, the lower arms flattened, glass all around. Origin: floor."""
    k = Kit('ChandelierCrashed', 'Metal'); g = Mesh(); chandelier(g, False); r = random.Random(6); M = R(22) @ R(36, 'X') @ T((0, 0, 1.5)); out = []
    for v in g.v:
        p = M @ Vector(v); z = p.z + .16
        if z < .02: q = .02 - z; p.x *= 1 + .5 * q; p.y *= 1 + .5 * q; z = .012 + .03 * math.exp(-q * 6) + .02 * abs(math.sin(p.x * 21 + p.y * 17))
        out.append((p.x + .03 * math.sin(p.z * 5), p.y, z))
    g.v = out; m = k.m; m.add(g); P = [(.38, -.82, 1.28), (.42, -.90, .80), (.40, -.95, .35), (.30, -.98, .03), (.25, 1.15, .02), (.05, 1.32, .02), (-.22, 1.18, .02), (-.05, 1.02, .05)]
    for a, b in zip(P, P[1:]): chain(m, a, b, BR, .06, .006)
    for i in range(130): a, q = r.uniform(0, TAU), .5 + abs(r.gauss(0, .36)); c = Mesh(); crystal(c, (0, 0, 0), .0085, .026); m.add(c, T((q * math.cos(a), q * math.sin(a) - .1, .010)) @ R(r.uniform(0, 360)) @ R(88, 'X'))
    for i in range(6): a = r.uniform(0, TAU); q = r.uniform(.8, 1.4); c = Mesh(); c.lathe([(0, 0), (.0105, 0), (.0105, .08), (0, .082)], 'Wax', 7); m.add(c, T((q * math.cos(a), q * math.sin(a), .012)) @ R(r.uniform(0, 360)) @ R(90, 'X'))
    k.col((0, 0, .35), (1.3, 1.3, .7)); k.save()
@prop
def SconceState():
    """Three candles on the wall. Origin: middle of its plate, on the wall."""
    k = Kit('SconceState', 'Metal', collider='none'); m = k.m; m.lathe([(0, 0), (.055, 0), (.062, .008), (.050, .016), (.024, .020), (.018, .035), (0, .036)][1:], G, 20, M=S(1, 1, 1.7) @ R(90, 'X')); [feather(m, T((0, -.012, .07 * s)) @ R(0 if s < 0 else 180, 'Y') @ R(a, 'Y'), .13, .05, G, .2, False, 4) for s in (-1, 1) for a in (-28, 0, 28)]
    for s in (-1, 0, 1): r = .15; y = -.12 - .06 * (s == 0); m.tube(bez([(0, -.03, 0), (s * r * .5, -.05 - .05 * (s == 0), -.09), (s * r * 1.1, y, -.08), (s * r, y, .03)], 9), .0085, G, 7); m.add(_cup(), T((s * r, y, .035))); [crystal(m, (s * r + .040 * math.cos(q), y + .040 * math.sin(q), .0), .008, .024) for q in (0, 1.57, 3.14, 4.71)]
    k.save()
@prop
def LanternPortico():
    """The great lantern over the door: eight panes in black iron and gold, 1.6 m with its chain. Origin: ceiling."""
    k = Kit('LanternPortico', 'Metal', collider='none'); m = k.m; I = 'Iron'; oc = lambda r: [(r * math.cos(math.radians(45 * i + 22.5)), r * math.sin(math.radians(45 * i + 22.5))) for i in range(8)]; o8 = dict(sides=8, a0=22.5, a1=382.5, smooth=False)
    m.lathe([(0, -.06), (.03, -.05), (.10, -.015), (.10, 0), (0, 0)], I, 20); chain(m, (0, 0, -.05), (0, 0, -.44), I, .075, .008); m.lathe([(0, -.46), (.05, -.46), (.09, -.49)][::-1], G, 16); m.lathe([(.29, -.70), (.31, -.70), (.30, -.66), (.20, -.58), (.12, -.52), (.09, -.47), (0, -.45)], I, **o8)
    m.lathe([(.265, -.75), (.30, -.75), (.315, -.72), (.30, -.70), (.27, -.70)], G, **o8); m.lathe([(0, -1.46), (.02, -1.45), (.05, -1.40), (.03, -1.37), (.10, -1.33), (.20, -1.30), (.265, -1.26), (.285, -1.24), (.285, -1.20), (.26, -1.20)], G, **o8); m.lathe([(0, -1.60), (.035, -1.56), (.02, -1.50), (.03, -1.46)], G, 12)
    for x, y in oc(.268): m.tube([(x, y, -1.21), (x, y, -.74)], .012, I, 6); m.lathe([(0, 0), (.014, .01), (.022, .04), (.010, .07), (0, .11)], G, 8, (x * 1.12, y * 1.12, -.69))
    P = oc(.262)
    for i in range(8): a, b = P[i], P[(i + 1) % 8]; w = math.dist(a, b); m.quad([(*a, -1.205), (*b, -1.205), (*b, -.745), (*a, -.745)], [(0, 0), (w, 0), (w, .46), (0, .46)], 'GlassClear')
    m.cyl((0, 0, -1.28), (0, 0, -1.12), .012, G, 8); [m.add(_cup(), R(90 * i) @ T((0, -.075, -1.14))) for i in range(4)]; [m.tube([(0, 0, -1.13), (.075 * math.sin(a), .075 * math.cos(a), -1.145)], .007, G, 6) for a in (0, 1.571, 3.142, 4.712)]; k.save()
@prop
def TubeCaged():
    """Bunker lamp 1.3 m long under the ceiling: steel tray, one tube, wire guard. Origin: ceiling."""
    k = Kit('TubeCaged', 'Metal', collider='none'); m = k.m; m.box((0, 0, -.030), (1.30, .16, .058), 'SteelGrey', .006); m.box((0, 0, -.062), (1.22, .10, .008), 'Enamel', .002); m.lathe([(0, 0), (.013, 0), (.013, 1.16), (0, 1.16)], 'GlowTube', 10, M=T((-.58, 0, -.092)) @ R(90, 'Y')); [m.box((s * .60, 0, -.085), (.035, .045, .045), 'PlasticGrey', .004) for s in (-1, 1)]
    for i in range(9): x = -.56 + .14 * i; m.tube([(x, -.078, -.055), (x, -.062, -.115), (x, 0, -.135), (x, .062, -.115), (x, .078, -.055)], .0030, 'SteelDark', 5)
    for y, z in ((-.062, -.115), (0, -.135), (.062, -.115)): m.tube([(-.58, y, z), (.58, y, z)], .0030, 'SteelDark', 5)
    k.save()
def candelabra(m, h, arms, r, lit=True, base=.09, mat=G):
    m.lathe([(0, 0), (base, 0), (base * 1.05, .01), (base * .8, .025), (base * .35, .04), (base * .28, .07), (base * .55, .10), (base * .25, .14), (base * .2, h * .45), (base * .42, h * .5), (base * .2, h * .55), (base * .2, h * .74), (base * .36, h * .78), (base * .16, h * .82), (base * .16, h)], mat, 16); m.add(_cup(lit), T((0, 0, h)))
    for i in range(arms): a = R(360 * i / arms); m.add(_tube(bez([(0, -.01, h * .78), (0, -r * .5, h * .60), (0, -r * 1.15, h * .66), (0, -r, h * .90)], 9), base * .10, mat, 6), a); m.add(_cup(lit), a @ T((0, -r, h * .90)))
@prop
def CandelabraTable(): k = Kit('CandelabraTable', 'Metal', collider='none'); candelabra(k.m, .42, 5, .15); k.save()
@prop
def CandelabraFloor():
    k = Kit('CandelabraFloor', 'Metal'); m = k.m; candelabra(m, 1.62, 6, .26, base=.15); [m.add(_tube(bez([(0, -.10, .06), (0, -.19, .07), (0, -.22, .0)], 5), [.022, .024, .022, .02, .02, .016], G, 8), R(120 * i)) for i in range(3)]; k.col((0, 0, .8), (.3, .3, 1.6)); k.save()
# ---------------------------------------------------------------- cloth
def curtains(name, cloth, trim, H, W=1.4, swag=True):
    """For a window 1.4 m wide: two halves tied back, swags under a gilt pelmet. 2.2 wide, origin on the floor at the wall, middle of the window."""
    k = Kit(name, 'Fabric', collider='none', sharp=80); m = k.m; o = W / 2 + .36; ht = 1.15
    for s in (-1, 1):
        def f(u, v, s=s):
            z = .012 + v * (H - .16); t = (z - ht) / (H - ht) if z > ht else (ht - z) / ht; wide = (.24 + (o - .02 - .24) * max(0, t) ** .62) if z > ht else .24 + .16 * t ** .8; pl = math.sin(u * TAU * 7 + .6 * math.sin(v * 5)); return (s * (o - wide * (u if s < 0 else 1 - u)), -.115 - .030 * pl * (.45 + .55 * abs(2 * v - .6)) - .03 * math.exp(-((z - ht) / .10) ** 2), z)
        m.cloth(f, 42, 15, cloth, (1.3, H), True, .006); m.tube([(s * (o - .27), -.11, ht + .06), (s * (o - .13), -.175, ht - .02), (s * (o + .005), -.12, ht + .03), (s * (o + .01), -.02, ht + .08)], .014, trim, 7); m.lathe([(0, -.17), (.026, -.17), (.022, -.06), (.014, -.045), (.020, -.02), (.010, 0)], trim, 10, (s * (o - .12), -.19, ht - .03))
    if swag:
        w = 2 * o / 3
        for i in range(3):
            def g(u, v, i=i): d = .30 * math.sin(math.pi * u) ** .75 + .05; return (-o + w * (i + u), -.165 - .035 * math.sin(math.pi * u) - .012 * math.sin(v * TAU * 4) * math.sin(math.pi * u), H - .10 - d * (1 - v))
            m.cloth(g, 12, 9, cloth, (.8, .45), False); m.tube([Vector(g(u / 12, 0)) + Vector((0, -.006, -.006)) for u in range(13)], .010, trim, 5)
        for s in (-1, 1):
            for j in range(3):
                def h(u, v, j=j, s=s): q = u if s < 0 else 1 - u; return (s * (o - .02 - .20 * q + .02 * j), -.175 - .022 * math.sin(q * TAU * 2.5) - .008 * j, H - .08 - (.92 - .20 * j - .34 * q) * (1 - v))
                m.cloth(h, 10, 4, cloth, (.3, .8), False)
    p = [(0, 0), (.012, 0), (.018, .02), (.012, .045), (.026, .06), (.03, .10), (.05, .125), (.05, .15), (0, .15)]; m.box((0, -.10, H - .01), (2 * o + .02, .19, .12), G, .003); around(m, 2 * o + .02, .195, H - .07, p, G, -.002); k.save()
@prop
def CurtainRed(): curtains('CurtainRed', 'VelvetRed', 'VelvetGold', 4.05)
@prop
def CurtainBlue(): curtains('CurtainBlue', 'SilkBlueGold', 'VelvetGold', 4.35)
@prop
def CurtainGreen(): curtains('CurtainGreen', 'SilkGreen', 'VelvetGold', 4.05)
@prop
def CurtainGold(): curtains('CurtainGold', 'SilkGold', 'VelvetRed', 4.05)
@prop
def CurtainLow(): curtains('CurtainLow', 'SilkGold', 'VelvetGold', 3.45, swag=False)
@prop
def CurtainLowBlue(): curtains('CurtainLowBlue', 'VelvetBlue', 'VelvetGold', 3.45)
# ---------------------------------------------------------------- the gala
def setting(m, M, q):
    """One place: charger, plate, napkin, two glasses, knife and fork. Some glasses are tipped over."""
    a = Mesh(); a.lathe([(.10, 0), (.150, .010), (.150, .012), (.10, .0065), (0, .0065)], G, 16); a.lathe([(.07, .008), (.118, .021), (.118, .023), (.07, .012), (0, .012)], 'Porcelain', 16)
    if q.random() < .75: a.lathe([(.046, .012), (.030, .050), (.0, .125)], 'LinenWhite', 7)
    for x in (-.175, .170, .190): a.box((x, 0, .003), (.013, .20, .003), 'Silver', .001)
    for x, y, h, r in ((.16, .155, .17, .034), (.10, .185, .21, .028)):
        g = Mesh(); g.lathe([(r * .95, 0), (r * .25, .004), (.004, .012), (.0035, h * .5), (r * .6, h * .56), (r, h * .74), (r * .86, h)], 'GlassClear', 9); tip = q.random() < .22; a.add(g, T((x, y, r * .9)) @ R(q.uniform(0, 360)) @ R(90, 'X') if tip else T((x, y, .001)))
    m.add(a, M)
def tablecloth(m, L, W, H, ends):
    if ends: o = [(-L / 2, -W / 2)] + [(L / 2 + W / 2 * math.cos(math.radians(a)), W / 2 * math.sin(math.radians(a))) for a in range(-90, 91, 12)] + [(-L / 2, W / 2)]; m.plate(o, H - .022, H - .002, 'LinenWhite')
    else: o = [(-L / 2, -W / 2), (L / 2, -W / 2), (L / 2, W / 2), (-L / 2, W / 2)]; m.box((0, 0, H - .012), (L - .002, W - .01, .02), 'LinenWhite', 0)
    def side(P):
        S_ = [0]; [S_.append(S_[-1] + math.dist(a, b)) for a, b in zip(P, P[1:])]; tot = S_[-1]; n = int(tot / .055)
        def at(s): i = next((i for i in range(len(S_) - 1) if S_[i + 1] >= s - 1e-6), len(S_) - 2); t = (s - S_[i]) / (S_[i + 1] - S_[i]); a, b = Vector(P[i]), Vector(P[i + 1]); d = (b - a).normalized(); return a.lerp(b, t), Vector((d.y, -d.x))
        def f(u, v): p, nn = at(u * tot); d = 1 - v; p = p + nn * (d ** .8 * (.030 + .036 * math.sin(u * tot * TAU / .30) + .012 * math.sin(u * tot * TAU / .17)) + .004); return (p.x, p.y, H - .001 - d * (H - .05 + .03 * math.sin(u * tot * TAU / .8)))
        m.cloth(f, n, 5, 'LinenWhite', (tot, H), True, .003)
    if ends: side(o)
    else: side(o[:2]); side(o[2:])
def garland(m, x0, x1, z, q):
    for i in range(int((x1 - x0) / .028)): feather(m, T((x0 + i * .028 + q.uniform(-.01, .01), q.uniform(-.05, .05), z + q.uniform(.008, .03))) @ R(q.uniform(0, 360)) @ R(q.uniform(60, 100), 'X'), q.uniform(.06, .10), .032, 'EnamelGreen' if q.random() < .7 else 'WalnutDark', .4, True, 2)
    for i in range(int((x1 - x0) / .16)): c = Vector((x0 + .08 + i * .16, q.uniform(-.05, .05), z + .045)); [feather(m, T(c) @ R(a * 72 + 36 * l) @ R(150 - 30 * l, 'X'), .036, .040, 'VelvetRed' if i % 3 else 'Charcoal', -.5, True, 2) for l in range(2) for a in range(5)]
@prop
def GalaTable():
    """Middle piece, 2.4 m long along X, 1.5 deep: put them in a row, ends with GalaTableEnd. Eight places."""
    k = Kit('GalaTable'); m = k.m; q = random.Random(12); tablecloth(m, 2.4, 1.5, .77, False); [setting(m, T((-.9 + .6 * i, s * -.55, .77)) @ R(0 if s > 0 else 180) @ R(q.uniform(-7, 7)), q) for i in range(4) for s in (1, -1)]; garland(m, -1.1, 1.1, .772, q); g = Mesh(); candelabra(g, .46, 5, .16); m.add(g, T((0, 0, .771))); k.col((0, 0, .385), (2.4, 1.5, .77)); k.save()
@prop
def GalaTableEnd():
    """Rounded end: in Unity the straight side is at +X (x = 0.5), the round one towards -X."""
    k = Kit('GalaTableEnd'); m = k.m; q = random.Random(15); tablecloth(m, 1.0, 1.5, .77, True); [setting(m, T((x, y, .77)) @ R(a), q) for x, y, a in ((-.15, -.55, 0), (-.15, .55, 180), (.62, -.38, 48), (.98, .02, 90), (.60, .40, 132))]; garland(m, -.45, .45, .772, q); k.col((0, 0, .385), (1.0, 1.5, .77)); k.col((.70, 0, .385), (.6, 1.1, .77)); k.save()
@prop
def GalaTableWreck():
    """The middle piece after they came: one leg given way, places scattered."""
    k = Kit('GalaTableWreck'); m = k.m; q = random.Random(5); t = Mesh(); tablecloth(t, 2.4, 1.5, .77, False); [setting(t, T((-.9 + .6 * i + q.uniform(-.12, .12), s * -.5 + q.uniform(-.1, .1), .772)) @ R(q.uniform(0, 360)), q) for i in range(4) for s in (1, -1) if q.random() < .7]; garland(t, -.8, .5, .772, q); m.add(t, T((-1.2, 0, 0)) @ R(12, 'Y') @ T((1.2, 0, 0))); m.v = [(x, y, max(z, .006 + .01 * abs(math.sin(x * 30)))) for x, y, z in m.v]; k.col((0, 0, .27), (2.3, 1.45, .54)); k.save()
def ballchair(m, wood=G, cloth='VelvetRed'):
    for x, y in ((-.185, -.19), (.185, -.19)): m.leg((x, y, 0), .43, wood, .017, 'turned', 8)
    for s in (-1, 1): m.tube([(s * .17, .20, 0), (s * .175, .185, .22), (s * .175, .18, .44), (s * .17, .215, .72), (s * .165, .245, .92)], [.013, .015, .017, .014, .012], wood, 8); m.lathe([(.012, 0), (.018, .01), (0, .035)], wood, 8, (s * .165, .246, .915))
    m.box((0, 0, .435), (.41, .41, .035), wood, .008); m.cushion((0, -.004, .472), (.39, .385, .07), cloth, .4, 6, flat=True)
    for z, y in ((.90, .240), (.70, .212)): m.tube([(-.168, y, z), (0, y + .018, z + .012), (.168, y, z)], .010, wood, 7)
    for i in range(5): x = -.10 + .05 * i; m.tube([(x, .222, .705), (x, .252, .905)], .006, wood, 6)
    for a, b in (((-.185, -.19), (.185, -.19)), ((-.185, -.19), (-.173, .19)), ((.185, -.19), (.173, .19))): m.tube([(*a, .17), (*b, .17)], .008, wood, 6)
@prop
def ChairGala(): k = Kit('ChairGala'); ballchair(k.m); k.col((0, 0, .24), (.42, .42, .48)); k.col((0, .22, .70), (.40, .06, .46)); k.save()
@prop
def ChairGalaFallen():
    k = Kit('ChairGalaFallen'); g = Mesh(); ballchair(g); M = R(35) @ R(-97, 'X'); g.v = [tuple(M @ Vector(v)) for v in g.v]; n = len(g.v); c = [sum(v[i] for v in g.v) / n for i in range(2)]; k.m.add(g, T((-c[0], -c[1], -min(v[2] for v in g.v)))); k.col((0, 0, .2), (.7, .8, .4)); k.save()
@prop
def Pedestal():
    """For busts and vases: 1.12 high, 0.36 square."""
    k = Kit('Pedestal', 'Tile'); m = k.m; W = 'MarbleWhite'; m.box((0, 0, .05), (.36, .36, .10), 'MarbleBlack', .006); ring4(m, .31, .31, .10, grow(BASE, .8), W); m.box((0, 0, .54), (.28, .28, .90), W, .004); [panel(m, tuple(R(a) @ Vector((0, -.140, .55))), .19, .70, W, R(a), .014, .004) for a in (0, 90, 180, 270)]; ring4(m, .28, .28, .988, grow(CORNICE, .8), W); m.box((0, 0, 1.075), (.36, .36, .09), W, .008); k.col((0, 0, .56), (.34, .34, 1.12)); k.save()
@prop
def BannerStand():
    """Our own flag on a pole of 2.6 m: blue silk with gold, fringe."""
    k = Kit('BannerStand', 'Fabric', sharp=70); m = k.m; m.lathe([(0, 0), (.17, 0), (.17, .02), (.10, .05), (.05, .07), (.035, .12), (0, .12)], BR, 20); m.tube([(0, 0, .10), (0, 0, 2.40)], .014, FL, 8); m.lathe([(.014, 0), (.03, .02), (.012, .045), (.04, .09), (.03, .13), (0, .24)], BR, 12, (0, 0, 2.38))
    def f(u, v): a = u * TAU * 1.9; w = .42 * u * (1 - v * .72); return (.012 + w + .03 * math.sin(a * 2.4) * (1 - v), -.02 - .05 * math.sin(a * 1.7 + v) * (1 - v) ** .5 - .02 * u, 2.36 - (1 - v) * (1.52 - .18 * u) - .42 * u * v)
    m.cloth(f, 26, 12, 'SilkBlueGold', (1.2, 1.6), True, .004); m.tube([Vector(f(i / 26, 0)) - Vector((0, 0, .012)) for i in range(27)], .013, 'VelvetGold', 5); m.tube([Vector(f(1, i / 12)) for i in range(13)], .011, 'VelvetGold', 5); m.tube([(0, -.02, 2.38), (.06, -.07, 2.0), (.05, -.08, 1.75)], .006, 'VelvetGold', 5); m.lathe([(0, -.14), (.018, -.13), (.012, -.01), (0, 0)], 'VelvetGold', 8, (.05, -.08, 1.75)); k.col((0, 0, 1.2), (.24, .24, 2.4)); k.save()
@prop
def RopeStand():
    """Brass post with a red rope reaching 1.5 m to -X (in Unity), to the next post."""
    k = Kit('RopeStand', 'Metal'); m = k.m; m.lathe([(0, 0), (.16, 0), (.16, .012), (.06, .035), (.02, .06), (.018, .84), (.03, .86), (.018, .885), (.034, .92), (.030, .96), (0, .985)], BR, 20); m.tube(bez([(.02, 0, .87), (.35, 0, .45), (1.15, 0, .45), (1.48, 0, .87)], 18), .020, 'VelvetRed', 8); k.col((0, 0, .5), (.2, .2, 1)); k.save()
# ---------------------------------------------------------------- joinery of the house
def knobs(m, x, z, y, mat=BR):
    for s in (0, 180): q = R(s); m.lathe([(.028, 0), (.028, .004), (.010, .008), (.009, .035), (.024, .045), (.030, .062), (.022, .076), (0, .080)], mat, 16, M=T((x, -y if s == 0 else y, z)) @ q @ R(90, 'X')); m.box((x, (-y if s == 0 else y) * 1.06, z - .11), (.034, .004, .09), mat, .001)
@prop
def DoorLeafMahogany():
    """1.0 x 2.6 x 0.05, six fields on both sides, knobs at the left edge seen from the front (Unity +X). Origin: bottom, middle."""
    k = Kit('DoorLeafMahogany', 'Wood'); m = k.m; m.box((0, 0, 1.3), (1.0, .050, 2.6), MA, .003)
    for s in (0, 180):
        for z, h in ((.44, .58), (1.31, .92), (2.17, .56)):
            for x in (-.22, .22): panel(m, (x, -.025 if s == 0 else .025, z), .33, h, MA, R(s), .035, .008, face=FL)
    knobs(m, -.435, 1.02, .025); k.col((0, 0, 1.3), (1.0, .05, 2.6)); k.save()
@prop
def DoorLeafWhite():
    """Closed French window: 3 x 5 panes over a panel. 1.0 x 2.6, origin bottom, middle."""
    k = Kit('DoorLeafWhite', 'Wood'); m = k.m; W, y = WP, .05
    for x in (-.45, .45): m.box((x, 0, 1.3), (.10, y, 2.6), W, .003)
    for z, h in ((.11, .22), (.69, .10), (2.545, .11)): m.box((0, 0, z), (.80, y, h), W, .003)
    m.box((0, 0, .43), (.80, .022, .43), W, 0); [panel(m, (0, -.011 if s == 0 else .011, .43), .74, .36, W, R(s), .04, .008) for s in (0, 180)]
    for i in (1, 2): m.box((-.40 + .80 * i / 3, 0, 1.615), (.022, .034, 1.75), W, .004)
    for i in range(1, 5): m.box((0, 0, .74 + 1.75 * i / 5), (.80, .034, .022), W, .004)
    m.box((0, 0, 1.615), (.80, .004, 1.75), 'GlassClear', 0); knobs(m, -.452, 1.02, .025); k.col((0, 0, 1.3), (1.0, .05, 2.6)); k.save()
@prop
def DoorLeafSteel():
    """Bunker: 1.1 x 2.4, ribbed, two long hinges, a wheel on the front and a lever behind. Origin bottom, middle."""
    k = Kit('DoorLeafSteel', 'Metal'); m = k.m; P = 'SteelGrey'; m.box((0, 0, 1.2), (1.1, .07, 2.4), P, .006)
    for s in (-1, 1):
        for z in (.10, .85, 1.55, 2.30): m.box((0, s * .045, z), (1.0, .022, .075), P, .006)
        for x in (-.50, .50): m.box((x, s * .044, 1.2), (.075, .020, 2.26), P, .006)
        for x in (-.50, .50): [screw(m, (x, s * .054, .22 + .245 * i), .012, 'SteelDark', R(0 if s < 0 else 180)) for i in range(9)]
    for z in (.40, 1.20, 2.0): m.lathe([(0, 0), (.030, 0), (.030, .22), (0, .22)], 'SteelDark', 12, (.565, 0, z - .11)); m.box((.42, -.062, z), (.30, .014, .07), 'SteelDark', .004)
    w = T((-.18, -.10, 1.20)) @ R(90, 'X'); r = .17; m.add(_tube([(r * math.cos(a), r * math.sin(a), .03) for a in [TAU * i / 24 for i in range(25)]], .013, 'EnamelRed', 8), w); [m.add(_tube([(0, 0, .02), (r * math.cos(a), r * math.sin(a), .03)], .010, 'EnamelRed', 6), w) for a in (0, 1.571, 3.142, 4.712)]; m.lathe([(.07, -.06), (.07, -.045), (.035, -.03), (.03, .03), (0, .035)], 'SteelDark', 16, M=w); m.box((-.30, .075, 1.2), (.26, .03, .045), 'EnamelRed', .008); m.box((0, -.0372, 2.0), (.50, .004, .16), 'PaintYellow', .001); k.col((0, 0, 1.2), (1.1, .10, 2.4)); k.save()
@prop
def CapitalIonic():
    """For a shaft of 0.32 m radius: necking, egg and dart, four corner scrolls, slab 0.94 square. 0.45 high, origin bottom, middle."""
    k = Kit('CapitalIonic', 'Concrete', collider='none'); m = k.m; W = 'WhiteStone'; m.lathe([(.320, 0), (.345, .015), (.345, .035), (.322, .05), (.322, .13), (.345, .145), (.40, .20), (.42, .25), (.36, .26)], W, 32)
    for i in range(24): a = R(15 * i); m.add(_egg(W), a @ T((0, -.395, .205)))
    m.box((0, 0, .305), (.74, .74, .10), W, .010); m.box((0, 0, .400), (.86, .86, .06), W, .012); m.box((0, 0, .437), (.94, .94, .026), W, .006)
    for s in range(4):
        q = R(90 * s)
        for x in (-1, 1):
            P = [Vector(p) for p in scroll((x * .335, -.40, .215), .118, 90, 2.1, 34, .10, -x)]; m.add(_tube([P[0] + Vector((-x * .30, 0, .003)), P[0] + Vector((-x * .12, 0, .004))] + P, [.020, .020] + [.021 - .011 * i / 34 for i in range(35)], W, 6), q); c = Mesh(); c.lathe([(0, 0), (.108, 0), (.112, .05), (.112, .72), (0, .72)], W, 18);
            if s % 2 == 0: m.add(c, q @ T((x * .335, .36, .215)) @ R(90, 'X'))
            e = Mesh(); e.ball((x * .335, -.408, .215), .026, W, 10, 6); m.add(e, q)
    k.save()
def _egg(m): g = Mesh(); g.ball((0, 0, 0), .034, m, 7, 5, (.75, .7, 1.25)); return g
@prop
def DadoPanel():
    """1.2 m of white panelling, 0.95 high, 4 cm deep: skirting, field, chair rail. Origin: floor, on the wall."""
    k = Kit('DadoPanel', 'Wood', collider='none'); m = k.m; m.box((0, -.008, .475), (1.2, .016, .95), WP, 0); m.sweep([(-.6, -.016, 0), (.6, -.016, 0)], [(-.016, 0), (0, 0), (0, .16), (-.004, .16), (-.008, .135), (-.016, .12)], WP); m.sweep([(-.6, -.016, .90), (.6, -.016, .90)], [(0, 0), (0, .05), (-.012, .05), (-.026, .042), (-.026, .026), (-.012, .015), (-.006, 0)], WP); panel(m, (0, -.016, .53), 1.02, .58, WP, edge=.05, rise=.008); k.save()
@prop
def WallFrameTall():
    """1.12 x 3.0 m: a gilt moulding around an empty field, over silk or paint, above the dado. Origin: lower edge, middle, on the wall."""
    k = Kit('WallFrameTall', 'Wood', collider='none'); m = k.m; m.add(moulding(1.04, 2.84, [(0, 0), (.040, 0), (.040, .008), (.026, .020), (.014, .014), (0, .008)], G), T((0, 0, 1.5))); [feather(m, T((sx * .54, -.016, 1.5 + sz * 1.44)) @ R(math.degrees(math.atan2(-sx, -sz)) + a, 'Y') @ T((0, 0, .03)), .15, .05, G, .15, False, 3) for sx in (-1, 1) for sz in (-1, 1) for a in (-42, 0, 42)]; k.save()
# ---------------------------------------------------------------- on the floor
def runner(k, y0, y1, fringe=False):
    m = k.m; h = .014; L = y1 - y0; c = (y0 + y1) / 2; no = ((1, 1), (1, -1), (2, -1)); m.box((0, c, h / 2), (1.64, L, h), 'CarpetRed', 0, skip=no)
    for s in (-1, 1): m.box((s * .855, c, h / 2 + .0006), (.07, L, h + .001), 'VelvetGold', 0, skip=no); m.box((s * .945, c, h / 2), (.11, L, h), 'CarpetRed', 0, skip=no)
@prop
def RunnerRed():
    """Long carpet of the halls: 4 m along Z, 2 m wide, gold border. Put pieces end to end, RunnerRedEnd at both ends."""
    k = Kit('RunnerRed', 'Fabric', collider='none'); runner(k, -2, 2); k.save()
@prop
def RunnerRedEnd():
    """1 m with a border across and a fringe at the end that looks to +Z."""
    k = Kit('RunnerRedEnd', 'Fabric', collider='none'); runner(k, -.44, .5); m = k.m; m.box((0, -.475, .0076), (2.0, .07, .015), 'VelvetGold', 0, skip=((2, -1),)); m.box((0, -.565, .007), (2.0, .11, .014), 'CarpetRed', 0, skip=((2, -1),))
    for i in range(66): m.box((-.985 + .0303 * i, -.645, .004), (.010, .05, .006), 'VelvetGold', 0, skip=((2, -1),))
    k.save()
def rug(name, pic, w, d, oval, edge):
    k = Kit(name, 'Fabric', collider='none'); m = k.m; h = .014; n = 72 if oval else 4; P = [(w / 2 * math.cos(TAU * i / n), d / 2 * math.sin(TAU * i / n)) for i in range(n)] if oval else [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]; uv = lambda p: (.5 + p[0] / w, .5 + p[1] / d)
    for i in range(n): a, b = P[i], P[(i + 1) % n]; m.quad([(0, 0, h), (*a, h), (*b, h)], [(.5, .5), uv(a), uv(b)], pic); m.quad([(a[0] * 1.003, a[1] * 1.003, 0), (b[0] * 1.003, b[1] * 1.003, 0), (*b, h), (*a, h)], [(0, 0), (.1, 0), (.1, .02), (0, .02)], edge)
    k.save()
@prop
def CarpetOval(): rug('CarpetOval', 'CarpetOvalPic', 6.4, 5.2, True, 'VelvetGold')
@prop
def CarpetState(): rug('CarpetState', 'CarpetStatePic', 6.0, 4.0, False, 'VelvetRed')
# ---------------------------------------------------------------- under dust sheets
def sheet(name, hull, w, d, col):
    """A linen sheet over something: hull(x, y) = height of the thing."""
    k = Kit(name, 'Fabric', sharp=70); m = k.m; W, D = w / 2 + .22, d / 2 + .22
    def f(u, v):
        x, y = (u * 2 - 1) * W, (v * 2 - 1) * D; ix, iy = max(-w / 2, min(w / 2, x)), max(-d / 2, min(d / 2, y)); out = math.hypot(x - ix, y - iy); h = hull(ix, iy); a = math.atan2(y - iy, x - ix) if out else 0; t = min(1, out / .20); fold = math.sin((ix * (abs(y) > d / 2) + iy * (abs(x) > w / 2)) * 26 + a * 3) * .035 * t; q = (.42 + .35 * t) * .8
        return (ix + (x - ix) * q + fold * math.cos(a) * (out > 0), iy + (y - iy) * q + fold * math.sin(a) * (out > 0), max(.008, h * (1 - t) + .008 + .012 * math.sin(x * 9 + y * 7) * (1 - t)))
    m.cloth(f, 44, 34, 'LinenWhite', (w + 1.2, d + 1.2), False); [k.col(*c) for c in col]; k.save()
@prop
def SheetedSofa(): sheet('SheetedSofa', lambda x, y: .47 + .45 * smooth(.02, .20, y) + .20 * smooth(.72, .86, abs(x)) * (1 - smooth(.02, .2, y)), 1.9, .85, [((0, 0, .25), (1.95, .9, .5)), ((0, .28, .6), (1.95, .3, .7))])
@prop
def SheetedChair(): sheet('SheetedChair', lambda x, y: .46 + .58 * smooth(.02, .22, y) * (1 - .25 * (x / .35) ** 2) + .18 * smooth(.22, .30, abs(x)) * (1 - smooth(.02, .22, y)), .70, .72, [((0, 0, .3), (.8, .8, .6)), ((0, .25, .7), (.7, .25, .7))])
@prop
def SheetedTable(): sheet('SheetedTable', lambda x, y: .78 + .30 * math.exp(-((x - .3) ** 2 + y * y) / .02) + .16 * math.exp(-((x + .35) ** 2 + (y - .1) ** 2) / .03), 1.5, .8, [((0, 0, .4), (1.55, .85, .8))])
if __name__ == '__main__': main()
