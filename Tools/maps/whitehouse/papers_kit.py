"""P_Paper<Name>: the readable sheets of papers.json as things to hang up or lay down. Origin: middle of the sheet, on the wall, front +Z; laid flat: Quaternion.Euler(-90, yaw, 0).   Blender ... -P Tools/maps/whitehouse/papers_kit.py [-- PaperGate ...]"""
import os, random, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
COLS, SPAN = 5, 1.03
def sheet(i, p):
    k = Kit('Paper' + p['name'], 'Fabric', collider='none', lods=1, sharp=80); r = random.Random(40 + i); w, h = p['w'], p['h']; m = max(w, h) * SPAN; n = 9; stiff = p['kind'] in ('card', 'soot'); flat = p['fix'] == 'none'
    cell = lambda q, a, b: ((q % COLS + .5 + a / m) / COLS, 1 - (q // COLS + .5 - b / m) / COLS); lift = [r.uniform(.002, .010 if stiff else .024) for _ in range(4)]; torn = r.randrange(4) if not stiff else r.randrange(8); wave = r.uniform(0, 6)
    P = {}
    for a in range(n + 1):
        for b in range(n + 1):
            u, v = a / n, b / n; X, Z = (u - .5) * w, (v - .5) * h; e = a in (0, n) or b in (0, n)
            if e: d = r.uniform(0, .0028 if not stiff else .0012) + (.010 * r.random() if r.random() < .06 else 0); X -= d * (1 if u == 1 else -1 if u == 0 else 0); Z -= d * (1 if v == 1 else -1 if v == 0 else 0)
            c = [(0, 0), (1, 0), (1, 1), (0, 1)]; near = [max(0, 1 - (abs(u - cu) + abs(v - cv)) / .62) for cu, cv in c]
            if torn < 4 and near[torn] > .80: X *= .955; Z *= .945
            top = 1 if flat or v < .5 else (.25 if p['fix'] == 'tape' else .6); y = .0022 + sum(lift[j] * near[j] ** 2 for j in range(4)) * top + (.0016 * math.sin(u * 7 + wave) * math.sin(v * 5 + wave) + .0016 if not stiff else 0); P[a, b] = Vector((X, -y, Z))
    for a in range(n):
        for b in range(n):
            q = [(a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1)]; k.m.quad([P[t] for t in q], [cell(i, P[t].x, P[t].z) for t in q], 'Papers', True); k.m.quad([P[t] + Vector((0, .0009, 0)) for t in q[::-1]], [cell(24, P[t].x * .8, P[t].z * .8) for t in q[::-1]], 'Papers', True)
    if p['fix'] == 'nail': k.m.lathe([(0, 0), (.0016, 0), (.0016, .010), (.0062, .0105), (.0058, .0125), (0, .0135)], 'Iron', 8, M=T((r.uniform(-.02, .02), -.002, h / 2 - .022)) @ R(90 + r.uniform(-14, 14), 'X'))
    if p['fix'] == 'tape':
        for s in (-1, 1): g = Mesh(); g.quad([(-.030, 0, -.0105), (.030, 0, -.0095), (.031, 0, .0100), (-.029, 0, .0105)], [(0, 0), (.06, 0), (.06, .02), (0, .02)], 'PaperOld'); k.m.add(g, T((s * (w / 2 - .012), -.0072, h / 2 - .010)) @ R(s * 42 + r.uniform(-9, 9), 'Y') @ R(-4, 'X'))
    k.save()
for i, p in enumerate(json.load(open(HERE + '/papers.json'))['papers']): ALL['Paper' + p['name']] = (lambda a: lambda: sheet(*a))((i, p))
if __name__ == '__main__': main()
