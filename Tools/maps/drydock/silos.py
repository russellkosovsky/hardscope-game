"""One picture for the silos of DRYDOCK, their tower, gallery and conveyor and for the numbers on the neighbours' sheds. Read by structures.py (RECTS) and by the painter below; the name is invented.
   $VENV/python Tools/maps/drydock/silos.py outdir"""
# x, y, width, height in a 2048 picture, pixels to the metre
RECTS = {**{f'S{i}': (i * 512, 0, 512, 960, 36.2) for i in range(4)}, 'Front': (0, 964, 224, 1064, 28), 'Side': (228, 964, 252, 1064, 28), 'Plain': (484, 964, 512, 700, 36.2), 'Clad': (1000, 964, 1044, 130, 29), 'Cone': (1000, 1100, 512, 256, 36.2), 'Steel': (1000, 1360, 512, 340, 36.2), 'Yellow': (1000, 1704, 256, 128, 36.2), 'Dark': (1260, 1704, 252, 128, 36.2)}
if __name__ == '__main__':
    import os, sys
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from weather import *
    S = 2048; out = np.zeros((S, S, 3), np.float32) + .1
    def lay(n, c): x, y, w, h, _ = RECTS[n]; out[y:y + h, x:x + w] = c[:h, :w]
    def concrete(h, w, ppm, seed, joint=2.36, ring=1.2, name=None, runs=1.0):
        """Slipform concrete: a ring for every pour, boards in between, rain and rust from the edge above."""
        r = np.random.default_rng(seed); p = Panel(h, w, ppm, (204, 198, 185), seed, .10, None, edge=False, streak=1.4, grime=.55)
        if name: im = text(name, 4.6 * ppm * 1.36, 'SairaCondensed-Bold.ttf', 14); p.stencil(im, (w - im.width) / 2, 2.2 * ppm, (36, 58, 82), .55)
        c = p.done()[0]; y, x = np.mgrid[0:h, 0:w]; k = (y / ppm / ring).astype(int); c *= (.90 + .16 * r.random(k.max() + 1)[k])[..., None]; b = ((x / ppm + (k % 2) * joint / 2) / joint).astype(int); c *= (.95 + .08 * r.random((k.max() + 1, b.max() + 1))[k, b])[..., None]
        line = np.maximum(((y / ppm) % ring < 1.3 / ppm) * .30, ((x / ppm + (k % 2) * joint / 2) % joint < 1.1 / ppm) * .16) * (.5 + .7 * fbm(h, w, 40, r, 3)); s = np.zeros((h, w), np.float32); s[:6] = ss(.42, .85, fbm(8, w, 22, r, 3))[4][None]; rain = smear(s, .9965, r, .75) * runs
        q = np.zeros((h, w), np.float32)
        for _ in range(9): cx, cy = r.integers(8, w - 8), r.integers(0, int(h * .8)); q[cy:cy + 3, cx:cx + r.integers(2, 6)] = 1
        rust = smear(q, .978, r, .3); c = c * (1 - line[..., None]); c = c * (1 - .62 * rain[..., None]) + .62 * rain[..., None] * rgb((58, 54, 47)); c = c * (1 - .75 * rust[..., None]) + .75 * rust[..., None] * rgb((112, 60, 30)); return np.clip(c * (1 - .30 * ss(.75, 1, y / h) * fbm(h, w, 60, r, 4))[..., None], 0, 1)
    for i, t in enumerate(('TR', 'EN', 'HO', 'LM')): x, y, w, h, m = RECTS[f'S{i}']; lay(f'S{i}', concrete(h, w, m, 20 + i, name=t))
    x, y, w, h, m = RECTS['Plain']; lay('Plain', concrete(h, w, m, 31))
    def panes(c, x, y, w, h, nx, ny, r):  # a steel window: dark glass, a few panes bright or gone
        c[y - 2:y + h + 2, x - 2:x + w + 2] *= .55; c[y + h + 2:y + h + 4, x - 3:x + w + 3] = np.minimum(1, c[y + h + 2:y + h + 4, x - 3:x + w + 3] * 1.25)
        for i in range(nx):
            for j in range(ny): v = r.random(); col = rgb((26, 32, 36)) if v < .72 else rgb((92, 108, 118)) if v < .92 else rgb((6, 6, 6)); c[y + j * h // ny:y + (j + 1) * h // ny - 1, x + i * w // nx:x + (i + 1) * w // nx - 1] = col
    for n, seed, at in (('Front', 41, (1.3, 5.2)), ('Side', 42, (1.2, 3.9, 6.6))):
        x, y, w, h, m = RECTS[n]; c = concrete(h, w, m, seed, 4.0, 4.2, runs=1.2); r = np.random.default_rng(seed)
        for k in range(9):
            Y = int((k * 4.2 + 1.5) * m); c[int(k * 4.2 * m):int(k * 4.2 * m) + 5] *= .72
            for a in at:
                if not (n == 'Front' and k in (0, 1)) and r.random() < .9: panes(c, int(a * m), Y, int(1.45 * m), int(1.5 * m), 3, 3, r)
        if n == 'Front': t = text('SILO 2', 60, 'SairaCondensed-Bold.ttf', 3); a = (np.asarray(t, np.float32) / 255 * (.65 + .35 * fbm(t.height, t.width, 14, r, 3)))[..., None]; Y, X = int(2.2 * m), (w - t.width) // 2; c[Y:Y + t.height, X:X + t.width] = c[Y:Y + t.height, X:X + t.width] * (1 - a) + rgb((36, 58, 82)) * a
        lay(n, c)
    x, y, w, h, m = RECTS['Clad']; g = np.repeat((np.sin(np.arange(w) / m / .3 * 2 * np.pi) * .5 + .5)[None].astype(np.float32), h, 0); r = np.random.default_rng(50); c = Panel(h, w, m, (96, 122, 128), 50, .30, g, edge=False, streak=1.0, grime=.45).done()[0] * (.80 + .28 * g)[..., None]
    for i in range(18): r.random() < .92 and panes(c, int((i * 2 + .35) * m), int(1.35 * m), int(1.35 * m), int(1.0 * m), 2, 2, r)
    c[:4] *= .5; c[-5:] *= .6; lay('Clad', c); x, y, w, h, m = RECTS['Cone']; lay('Cone', Panel(h, w, m, (150, 145, 134), 51, .22, None, edge=False, streak=1.6, grime=.9).done()[0]); x, y, w, h, m = RECTS['Steel']; lay('Steel', Panel(h, w, m, (92, 102, 106), 52, .46, None, edge=False, grime=.7).done()[0]); x, y, w, h, m = RECTS['Yellow']; lay('Yellow', Panel(h, w, m, (176, 128, 30), 53, .4, None, edge=False, grime=.7).done()[0]); x, y, w, h, m = RECTS['Dark']; lay('Dark', np.zeros((h, w, 3), np.float32) + rgb((17, 17, 18)))
    for i, t in enumerate(('SHED 11', 'SHED 13', 'SHED 14')):  # painted boards
        p = Panel(130, 528, 72, (30, 48, 66), 60 + i, .3, None, grime=.8); im = text(t, 128, 'SairaCondensed-Bold.ttf', 8); p.stencil(im, 34, (130 - im.height) / 2, (214, 210, 198), .3); im = Image.new('L', (70, 100), 0); d = ImageDraw.Draw(im); [d.polygon([(a, 100), (a + 14, 100), (a + 54, 0), (a + 40, 0)], fill=255) for a in (-20, 8, 36)]; p.stencil(im, 436, 15, (196, 146, 24), .3); y = 1360 + i * 134; out[y:y + 130, 1520:2048] = p.done()[0]
    Image.fromarray((np.clip(out, 0, 1) * 255 + .5).astype(np.uint8)).save(sys.argv[1] + '/T_Terminal_BC.jpg', quality=92, subsampling=0)
