#!/usr/bin/env python3
"""The AHOY logo: four hand-cut letters going down with the ship. Writes Assets/Resources/UI/logo.png.
    python3 tools/ui/logo.py [out.png] [width]"""
import sys, os
from icons import *

PAINT, BARE, WET = s2l(hexc('#f8e4b6')), s2l(hexc('#a5642f')), s2l(hexc('#b89a6b'))


def move(p, dx, dy, rot=0, cx=0, cy=0): return turn(np.asarray(p, float), rot, cx, cy) + (dx, dy)


def main(out, W):
    s = Sheet(W, W // 2, ss=2, units=206, pad=11)
    # letters in their own space: feet at y = 0, about 56 tall
    A = [smooth([(-26, 1, 1), (-15.5, 1.6, 1), (-11.6, -12.5, 1), (10.8, -13.4, 1), (15, 1, 1), (27.5, .2, 1), (9.4, -53, 1), (0, -55), (-8.4, -52.4, 1)])]; Ah = [smooth([(-7.9, -23, 1), (7.4, -23.6, 1), (.2, -43, 1)])]
    H = [smooth([(-20, 1, 1), (-7.6, 1.4, 1), (-7.9, -20.5, 1), (8, -21.5, 1), (8.4, 1.8, 1), (21, .8, 1), (19.6, -54.6, 1), (7.4, -53.6, 1), (7.8, -33.4, 1), (-7.8, -32.2, 1), (-8.4, -55, 1), (-21, -54, 1)])]
    Y = [smooth([(-6.6, 3, 1), (6.4, 3.4, 1), (6.8, -20, 1), (25, -54, 1), (11.4, -56.4, 1), (.6, -35, 1), (-10.4, -55.4, 1), (-24.6, -52.6, 1), (-6.4, -20, 1)])]
    place = [(A, Ah, 33, 71, -5), (H, None, 81, 74.5, 2.5), (Y, None, 171, 76.5, 9)]
    put = lambda polys, x, y, r: [move(p, x, y, r) for p in polys] if polys else None
    # ship's wheel for the O
    ox, oy, R = 126.5, 48, 21.5; wheel = []
    for i in range(8):
        a = np.radians(i * 45 + 9); u = np.array([np.cos(a), np.sin(a)]); n = np.array([-u[1], u[0]]); c = np.array([ox, oy])
        prof = [(R + 2, 1.7), (R + 5.6, 1.9), (R + 7, 3.1), (R + 10.6, 3.0), (R + 12.2, 1.6)]
        wheel.append(smooth([tuple(c + u * r + n * w) for r, w in prof] + [tuple(c + u * r - n * w) for r, w in prof[::-1]]))
    faces = [(put(p, x, y, r), put(h, x, y, r)) for p, h, x, y, r in place]
    O = ell(ox, oy, R + 4.4, n=200); Oh = ell(ox, oy, R - 8.6, n=160)
    # thick side of the letters, dropping down and right
    for k in np.linspace(5.6, .6, 9):
        c = '#4a1f12' if k > 3.2 else '#6a2f18'; o = (k * .55, k)
        for p, h in faces: s.add([q + o for q in p], c, hole=[q + o for q in h] if h else None, bevel=.6, cast=0, edge=0, tex=0, shade=.5)
        s.add([w + o for w in wheel] , c, bevel=.6, cast=0, edge=0, tex=0, shade=.5); s.add(O + o, c, hole=Oh + o, bevel=.6, cast=0, edge=0, tex=0, shade=.5)
    def fade(X, Yy, col):
        """Old whitewash over planks: thin and chipped, soaked dark towards the waterline."""
        n = noise(*X.shape, 60, 21) * .9 + noise(*X.shape, 13, 22) * .75 + noise(*X.shape, 5, 23) * .3; low = np.clip((Yy - 46) / 30, 0, 1)
        g = np.random.default_rng(5).standard_normal(400); grain = np.interp(X * 2.1 + .8 * np.sin(Yy * .12), np.arange(400), g)
        chip = np.clip((n + low * .42 + grain * .10 - .92) * 9, 0, 1)[..., None]; soak = (np.clip((Yy + n * 5 - 60) / 14, 0, 1) * .62)[..., None]
        c = PAINT * (1 + .045 * grain[..., None]); c = c * (1 - soak) + WET * soak; return c * (1 - chip) + BARE * (1 + .25 * grain[..., None]) * chip
    for p, h in faces: s.add(p, '#ffd27a', hole=h, bevel=3.6, tex=.035, gloss=.4, paint=fade, cast=.2, edge=.15)
    # knocks and nail holes: somebody cut these by hand
    r = np.random.default_rng(4)
    nails = [(17, 65), (52, 62), (33.5, 26), (69, 25), (92, 24), (67.5, 68), (93, 69), (153, 36), (189, 40), (170.5, 74)]
    for x, y in nails: s.add(ell(x, y, 1.25), '#8a4a20', bevel=1, inset=True, cast=0, tex=0)
    # wheel: handles, rim, brass band, spokes to the hub
    s.add(wheel, '#c1652c', bevel=2.6, gloss=.4, grain=20)
    sp = [np.array([(ox + 5 * np.cos(a), oy + 5 * np.sin(a)), (ox + (R - 7) * np.cos(a), oy + (R - 7) * np.sin(a))]) for a in np.radians(np.arange(8) * 45 + 9)]
    s.add(stroke=sp, width=3, color='#a8541f', bevel=1.5, gloss=.3)
    s.add(O, '#ffd27a', hole=Oh, bevel=4.2, tex=.035, gloss=.4, paint=fade, edge=.15)
    s.add(ell(ox, oy, R - .6), '#a87c3e', hole=ell(ox, oy, R - 3.4), bevel=1.4, gloss=.35, tex=.12, cast=.3)
    for a in np.radians(np.arange(8) * 45 + 9): s.add(ell(ox + (R + 1.6) * np.cos(a), oy + (R + 1.6) * np.sin(a), 1.15), '#8a4a20', bevel=.8, inset=True, cast=0, tex=0)
    s.add(ell(ox, oy, 6.2), '#b98d4c', bevel=4, gloss=.4, tex=.12); s.add(ell(ox, oy, 2.4), '#fff0c4', bevel=2, gloss=.6)
    # rope lashing round the H
    for k in range(3): x0 = 78.6 + k * 2.9; rope_line(s, smooth([(x0 - .5, 40.2), (x0 + 1, 48), (x0 - .4, 57.4)], closed=False), 3)
    rope_line(s, smooth([(81, 55), (84, 60), (80.5, 65), (83, 70)], closed=False), 2.3)
    # the captain's hat, tipped over the A
    k = .56; P = lambda pts: [tuple(q) + tuple(p[2:]) for p, q in zip(pts, move([(p[0] * k, p[1] * k) for p in pts], 32, 24.5, -13))]
    s.add(smooth(P([(17, -30), (14, -42), (22, -51), (33, -54), (41, -47), (33, -40), (24, -32)])), '#23a08c', bevel=2.8, gloss=.3)
    s.add(smooth(P([(-22, -10), (-19, -36), (0, -46), (19, -36), (22, -10)])), '#262f45', bevel=7, gloss=.2)
    s.add(smooth(P([(-49, -12), (-45, -36), (-31, -47), (-19, -30), (0, -17), (19, -28), (32, -45), (45, -35), (49, -12), (30, -8), (0, -3), (-30, -8)])), '#2c3752', bevel=3.6, gloss=.2)
    s.add(stroke=smooth(P([(-48, -10), (-46, -33), (-32, -46), (-19, -30), (0, -17), (19, -28), (32, -44), (45, -33), (48, -10)]), closed=False), width=2.2, color=BRASS, bevel=1.1, metal=True)
    s.outline(1.4)
    # the sea takes the bottom of every letter
    X = np.linspace(-6, 206, 400); crest = lambda ph, a, b: b + a * np.sin(X * .092 + ph) + a * .4 * np.sin(X * .21 + ph * 2) 
    env = 8.5 * (np.clip(np.abs(X - 100) / 100, 0, 1)) ** 3
    def sheet(ph, a, b, low):
        t = crest(ph, a, b) + env; bot = low - 15 * (np.abs(X - 100) / 104) ** 2.2 + 1.2 * np.sin(X * .16 + ph)
        g = np.where(bot - t > 1.0)[0]; g = slice(g[0], g[-1]); return np.concatenate([np.stack([X, t], 1)[g], np.stack([X, bot], 1)[g][::-1]]), np.stack([X, t], 1), bot - t
    base = s.a.copy()
    for ph, a, b, low, c0, c1, fw in ((1.9, 2.4, 73.5, 95, '#168594', '#0c5267', 1.5), (0.2, 2.8, 79, 98.5, '#2fc0c2', '#0d6c86', 2.3)):
        poly, line, thick = sheet(ph, a, b, low)
        def sea(XX, YY, col, b=b, c0=c0, c1=c1): q = np.clip((YY - b + 1) / 17, 0, 1)[..., None]; return s2l(hexc(c0)) * (1 - q) + s2l(hexc(c1)) * q
        s.add(poly, c0, bevel=3.4, tex=.03, gloss=.4, paint=sea, cast=.45)
        ok = thick > 1.2; L = line[ok]
        s.add(stroke=L + (0, .5), width=fw * 1.5, color='#ffffff', bevel=1.2, tex=.02, cast=.12, shade=.5, taper=[.1, .9, 1.2, .8, 1.25, .9, 1.2, .8, .1], edge=.1)
        s.add(stroke=L[20:-20] + (0, 5.2), width=.95, color='#a5ece4', bevel=.4, cast=0, edge=0, tex=0, alpha=.75, taper=[0, 1, .2, 1.2, 0, 1, .3, 1.1, 0])
    # foam where letters break the surface, plus thrown drops
    for cx, w in ((18, 8), (47, 8), (68, 6), (90, 6), (126, 12), (170, 7)):
        for i in range(int(w * 1.3)):
            x = cx + r.normal() * w * .55; y = 77.5 - abs(r.normal()) * 2.6 + env[int(np.clip((x + 4) / 208 * 399, 0, 399))]; s.add(ell(x, y, r.uniform(.5, 1.5)), '#ffffff', bevel=1.4, cast=.05, tex=0, edge=0, shade=.45)
    for x, y, q in ((6, 62, 1.4), (10, 55, .9), (109, 66, 1.2), (191, 70, 1.6), (195, 62, 1), (187, 63, .8), (152, 70, 1.1), (148.5, 64, .8), (3, 70, .8)): s.add(ell(x, y, q), '#ffffff', bevel=q, cast=0, tex=0, gloss=.3, shade=.45, edge=0)
    s.outline(.9).drop(.6, 1.8, 1.8, .4); s.image().save(out, optimize=True)


if __name__ == '__main__':
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); main(sys.argv[1] if len(sys.argv) > 1 else root + '/Assets/Resources/UI/logo.png', int(sys.argv[2]) if len(sys.argv) > 2 else 2048)
