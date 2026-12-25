"""The things of the three small secrets, as quest.py: music box, dog's collar, bowl, kennel. Origin = back edge on what they stand on, front to -Y.
  Blender -b --factory-startup --disable-autoexec -P Tools/maps/whitehouse/quest_small.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
import random
def Q(name, surface='Wood', **k): return Kit(name, surface, prefab=f'Resources/Zm/{name}.prefab', still=False, collider='none', **k)
BR, MA, FL = 'Brass', 'Mahogany', 'MahoganyFlame'
@prop
def Quest_MusicBox():
    """22 x 15 cm, 9 high. Lid: hinge along the back edge. Crank: on its right side, turns about X. Dancer: turns about the upright."""
    k = Q('Quest_MusicBox', sharp=32); m = k.m; W, D, H = .20, .135, .078; c = -D / 2 - .006
    for x in (-1, 1):
        for y in (-1, 1): m.lathe([(0, 0), (.006, 0), (.009, .004), (.007, .010), (.010, .013), (0, .013)], BR, 10, (x * (W / 2 - .012), c + y * (D / 2 - .012), 0))
    z = .012; m.box((0, c, z + .005), (W + .010, D + .010, .010), MA, .003); ring4(m, W, D, z + .010, grow(OGEE, .28), MA, (0, c))
    for y in (-1, 1): m.box((0, c + y * (D / 2 - .004), z + H / 2 + .004), (W, .008, H - .008), FL, .001)
    for x in (-1, 1): m.box((x * (W / 2 - .004), c, z + H / 2 + .004), (.008, D - .016, H - .008), FL, .001)
    m.add(moulding(.150, .042, [(0, 0), (.004, 0), (.004, .002), (0, .003)], BR), T((0, c - D / 2 - .0002, z + .042))); m.lathe([(0, 0), (.0085, 0), (.007, .0025), (0, .003)], BR, 14, M=T((0, c - D / 2, z + .064)) @ R(90, 'X')); m.box((0, c - D / 2 - .0030, z + .063), (.0016, .0010, .006), 'Charcoal', 0, None)
    for x in (-1, 1): feather(m, T((x * .034, c - D / 2 - .001, z + .042)) @ R(x * 90, 'Y') @ T((0, 0, .0)), .030, .012, BR, .1, False, 3)
    # the works: a brass plate, the comb and the pinned cylinder; and a red velvet stage for the dancer
    top = z + H - .012; m.box((0, c, top - .004), (W - .016, D - .016, .004), 'VelvetRed', 0); m.box((-.052, c, top), (.072, D - .034, .004), BR, .001); m.cyl((-.052, c - .040, top + .010), (-.052, c + .040, top + .010), .0095, BR, 20); random.seed(3)
    for i in range(70): a = random.uniform(0, TAU); y = c + random.uniform(-.036, .036); m.box((-.052 + .0098 * math.cos(a), y, top + .010 + .0098 * math.sin(a)), (.0011, .0008, .0011), 'Silver', 0, None)
    for i in range(18): m.box((-.030, c - .036 + i * .0042, top + .0078), (.024, .0032, .0010), 'Silver', 0, None)
    m.box((-.021, c, top + .0055), (.010, .080, .005), 'SteelGrey', .001); m.lathe([(0, 0), (.030, 0), (.030, .003), (.027, .005), (0, .005)], BR, 28, (.045, c, top - .002)); m.cyl((W / 2 - .002, c, z + .040), (W / 2 + .004, c, z + .040), .0065, BR, 12)
    lid = Mesh(); y = -D / 2 - .001; lid.box((0, y, .006), (W + .006, D + .006, .010), MA, .003); lid.box((0, y, .013), (W - .026, D - .026, .006), FL, .002); lid.add(moulding(W - .062, D - .062, [(0, 0), (.0035, 0), (.0035, .0018), (0, .0022)], BR), T((0, y, .0160)) @ R(-90, 'X')); lid.box((0, y, .0008), (W - .020, D - .020, .001), 'SilkRed', 0); lid.box((0, y, .0001), (W - .060, D - .050, .0012), 'MirrorOld', 0); [lid.cyl((x * .06, .002, .001), (x * .06 + x * .018, .002, .001), .0028, BR, 8) for x in (-1, 1)]
    k.part('Lid', lid, (0, -.005, z + H))
    cr = Mesh(); cr.cyl((0, 0, 0), (.012, 0, 0), .0026, BR, 8); cr.tube([(.012, 0, 0), (.0135, 0, .010), (.0135, 0, .026)], .0022, BR, 7); cr.cyl((.0135, 0, .026), (.032, 0, .026), .0018, BR, 7); cr.lathe([(0, 0), (.0038, .001), (.0048, .007), (.0036, .013), (0, .014)], 'Ivory', 10, M=T((.0175, 0, .026)) @ R(90, 'Y')); k.part('Crank', cr, (W / 2 + .003, c, z + .040))
    # a dancer in a red dress, one arm up
    d = Mesh(); P = 'Porcelain'; V = 'EnamelRed'; d.cyl((0, 0, 0), (0, 0, .012), .0012, BR, 6); d.lathe([(0, .012), (.021, .010), (.022, .012), (.014, .020), (.006, .030), (.0042, .034), (.0055, .041), (.0062, .046), (.003, .049), (0, .049)], V, 18, flutes=9, flute=.003); d.cyl((0, 0, .047), (0, 0, .053), .0018, P, 8); d.ball((0, 0, .0575), .0052, P, 12, 8); d.ball((0, .0012, .0590), .0055, 'Charcoal', 10, 6); d.ball((0, .004, .063), .0028, 'Charcoal', 8, 5)
    for s in (-1, 1): d.tube([(s * .005, 0, .045), (s * .013, -.002, .050 if s > 0 else .040), (s * .006 if s > 0 else s * .012, -.002, .068 if s > 0 else .030)], [.0015, .0012, .0008], P, 6)
    k.part('Dancer', d, (.045, c, top + .003)); k.save()
@prop
def Quest_Collar():
    """A dog's collar lying on its edge: oxblood leather, seven studs, a buckle, a brass tag before it."""
    k = Q('Quest_Collar', 'Fabric', sharp=40); m = k.m; r = .072; c = -r - .006; L = 'LeatherOxblood'; sq = .88
    m.lathe([(r - .0040, .001), (r - .0036, .0), (r - .0002, 0), (r, .001), (r, .025), (r - .0002, .026), (r - .0036, .026), (r - .0040, .025), (r - .0040, .001)], L, 48, (0, c, 0), squash=sq); m.lathe([(r + .0002, .003), (r + .0008, .0034), (r + .0002, .0040)], 'LinenWhite', 48, (0, c, 0), squash=sq); m.lathe([(r + .0002, .0220), (r + .0008, .0225), (r + .0002, .0232)], 'LinenWhite', 48, (0, c, 0), squash=sq)
    for i in range(7): a = 35 + i * 110 / 6; m.lathe([(.0052, 0), (.0040, .0028), (0, .0040)], BR, 10, M=T((0, c, .013)) @ S(1, sq, 1) @ R(a) @ T((r, 0, 0)) @ R(90, 'Y'))
    # the end that hangs over the buckle, and the ring with the tag in front
    a = -128; M = T((0, c, .013)) @ S(1, sq, 1) @ R(a) @ T((r + .002, 0, 0)) @ R(90); m.tube([tuple(M @ Vector(p)) for p in ((-.012, 0, -.016), (.012, 0, -.016), (.012, 0, .016), (-.012, 0, .016))], .0019, 'Silver', 7, closed=True); m.cyl(tuple(M @ Vector((0, 0, -.016))), tuple(M @ Vector((0, 0, .016))), .0014, 'Silver', 7); m.cyl(tuple(M @ Vector((0, -.001, 0))), tuple(M @ Vector((.014, -.003, 0))), .0012, 'Silver', 6)
    y = c - r * sq; m.tube([(.0075 * math.cos(t), y - .004 - .002 * math.sin(t), .009 + .0075 * math.sin(t)) for t in [TAU * i / 16 for i in range(16)]], .0011, 'Silver', 6, closed=True); g = Mesh(); g.lathe([(0, 0), (.0160, 0), (.0168, .0008), (.0160, .0018), (.0145, .0014), (0, .0014)], BR, 28); g.tube([(.0032 * math.cos(t), .0195 + .0032 * math.sin(t), .0008) for t in [TAU * i / 12 for i in range(12)]], .0011, BR, 6, closed=True); m.add(g, T((0, y - .024, .0025)) @ R(12, 'X')); k.save()
@prop
def Quest_Bowl():
    """Enamel, chipped, 26 cm, licked clean."""
    k = Q('Quest_Bowl', 'Metal', sharp=50); m = k.m; c = -.135; E = 'Enamel'
    m.lathe([(.112, 0), (.130, .001), (.131, .006), (.118, .062), (.121, .066)], E, 40, (0, c, 0)); m.lathe([(.121, .0655), (.1225, .069), (.119, .0715), (.1145, .070)], 'EnamelRed', 40, (0, c, 0)); m.lathe([(.1145, .070), (.106, .030), (.092, .015), (.070, .012), (0, .012)][::1], E, 40, (0, c, 0)); m.lathe([(0, .004), (.112, .004), (.112, 0)], 'Charcoal', 40, (0, c, 0)); random.seed(8)
    for i in range(9):      # where the enamel has jumped off
        a = random.uniform(200, 340); z = random.uniform(.010, .055); r = .1315 - (z - .006) * .235; s = random.uniform(.004, .010); m.lathe([(0, .0006), (s, 0)], 'Iron', 7, M=T((r * math.cos(math.radians(a)), c + r * math.sin(math.radians(a)), z)) @ R(a) @ R(90 - 13, 'Y') @ S(1, random.uniform(.5, 1), 1))
    k.save()
@prop
def Quest_Kennel():
    """A white dog house against the wall, 1.0 wide, 1.25 deep, 1.1 high, with shingles, old snow and a red blanket. Mouth = the middle of the opening. The board over the door is empty: the game writes the name."""
    k = Q('Quest_Kennel', sharp=30); m = k.m; W, D, E, G = .92, 1.10, .62, 1.02; P = 'WhitePaintRuin'; t = .022; y1 = -D; random.seed(12)
    m.box((0, -D / 2, .035), (W + .04, D + .02, .07), 'WalnutDark', .006); m.box((0, -D / 2, .075), (W - .04, D - .04, .012), 'WalnutDark', 0)
    top = lambda x: G - (G - E) * abs(x) / (W / 2); hw, hs = .205, .36      # the opening: half width, height of its straight sides over the floor
    def arch(x): return 0 if abs(x) >= hw else .07 + hs + math.sqrt(max(0, hw * hw - x * x))
    def wall(y, hole):
        n = 9; w = W / n
        for i in range(n):
            a, b = -W / 2 + i * w + .0018, -W / 2 + (i + 1) * w - .0018; q = 6; j = random.uniform(-.003, .003); xs = sorted({a + (b - a) * s / q for s in range(q + 1)} | {x for x in (-hw, hw) if hole and a < x < b} | {0} & ({0} if a < 0 < b else set()))
            for x0, x1 in zip(xs, xs[1:]):
                mid = (x0 + x1) / 2; f = (lambda x: max(.07, arch(max(-hw + 1e-5, min(hw - 1e-5, x))))) if hole and abs(mid) < hw else (lambda x: .07); z0, z1, u0, u1 = f(x0), f(x1), top(x0) - .012, top(x1) - .012; F, B = y - t / 2 + j, y + t / 2 + j; uv = lambda x, z: (z + i * .37, x + i * .11)
                m.quad([(x0, F, z0), (x1, F, z1), (x1, F, u1), (x0, F, u0)], [uv(x0, z0), uv(x1, z1), uv(x1, u1), uv(x0, u0)], P); m.quad([(x1, B, z1), (x0, B, z0), (x0, B, u0), (x1, B, u1)], [uv(x1, z1), uv(x0, z0), uv(x0, u0), uv(x1, u1)], 'WalnutDark')
                if hole and abs(mid) < hw: m.quad([(x0, B, z0), (x1, B, z1), (x1, F, z1), (x0, F, z0)], [(0, x0), (0, x1), (t, x1), (t, x0)], P)
    wall(y1 + t, True); wall(-t, False)
    for s in (-1, 1): m.box((s * (hw + .001), y1 + t, .07 + hs / 2), (.002, t, hs), P, 0, None)
    for s in (-1, 1):
        n = 5; h = (E - .07) / n
        for i in range(n): m.box((s * (W / 2 - .004), -D / 2, .07 + h * (i + .5)), (.018, D - .012, h + .012), P, .002, R(s * -4, 'Y') if False else None)
        m.box((s * (W / 2 + .004), y1 + .006, .07 + (E - .07) / 2), (.050, .050, E - .07), 'WhitePaint', .004)
        m.box((s * (W / 2 - .018), -D / 2, .34), (.004, D - .06, .50), 'WalnutDark', 0)
    arc_ = [(-hw - .018, y1 - .004, .07)] + [(-hw - .018, y1 - .004, .07 + hs)] + [((hw + .018) * math.cos(math.radians(a)), y1 - .004, .07 + hs + (hw + .018) * math.sin(math.radians(a))) for a in range(165, 14, -15)] + [(hw + .018, y1 - .004, .07 + hs), (hw + .018, y1 - .004, .07)]; m.sweep(arc_, [(-.020, -.012), (.020, -.012), (.020, .010), (.012, .014), (-.012, .014), (-.020, .010)], 'WhitePaint', up=(0, -1, 0))
    # the board for his name
    m.box((0, y1 - .016, .775), (.36, .018, .085), 'WalnutDark', .004); m.box((0, y1 - .026, .775), (.335, .004, .062), 'PaperOld', .001)
    # roof: shingles in rows on boards, a ridge, the snow that is left
    slope = math.atan2(G - E, W / 2); L = math.hypot(G - E, W / 2) + .10; DR = D + .15; deg = math.degrees(slope)
    for s in (-1, 1):
        M = T((0, -D / 2 - .025, G + .004)) @ (R(deg, 'Y') if s > 0 else R(180) @ R(deg, 'Y')); m.box((L / 2 - .004, 0, -.004), (L, DR, .016), 'WalnutDark', .002, M); rows = 6
        for r in range(rows):
            x = L - (r + .5) * L / rows; y = -DR / 2
            while y < DR / 2 - .02:
                w = min(random.uniform(.075, .125), DR / 2 - y)
                if not (random.random() < .07): m.box((x + .012 + random.uniform(-.006, .006), y + w / 2, .010 + random.uniform(0, .003)), (L / rows + .045, w - .004, .008), 'WalnutDark' if random.random() < .35 else 'SteelGrey', .001, M @ T((x, 0, 0)) @ R(-4, 'Y') @ T((-x, 0, 0)))
                y += w
        def snow(u, v, M=M, s=s):
            e = min(u / .10, (1 - u) / .10, v / .06, (1 - v) / .06, 1); edge = .80 + .10 * math.sin(v * 17 + s) + .05 * math.sin(v * 41); x = u * L * edge; h = .020 + .046 * max(0, e) ** .5 * (.8 + .3 * math.sin(v * 9 + u * 5 + s)) if u < .999 else .012; return M @ Vector((x, (v - .5) * (DR - .02), h))
        m.cloth((lambda u, v: snow(u, v)) , 9, 22, 'Snow', (L, DR))
    m.box((0, -D / 2 - .025, G + .022), (.07, DR + .01, .020), 'WalnutDark', .004)
    m.cushion((.0, -.62, .115), (.72, .80, .075), 'VelvetRed', .3, 8, flat=True); m.cushion((-.10, -.98, .098), (.30, .26, .030), 'VelvetRed', .3, 5, R(18), flat=True)
    for s, w in ((-1, .20), (1, .26)): m.lathe([(0, .055), (w * .35, .050), (w * .7, .030), (w, 0)], 'Snow', 14, (s * (W / 2 - .02), -.35 - .3 * (s > 0), 0), squash=1.9)
    k.part('Mouth', None, (0, y1 - .01, .33)); k.save()
if __name__ == '__main__': main()
