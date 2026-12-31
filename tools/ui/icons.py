"""The twenty-six things worth saving (or not), and the faces of the crew."""
import numpy as np
from relief import *

BRASS = '#d39a3a'; OLDBRASS = '#b98a3e'; WOOD = '#a5642f'; DARKWOOD = '#6d3c1e'; IRON = '#4b525c'; ROPE = '#d3b07a'; CLOTH = '#ecdcb8'; SKIN = '#e8a878'


def rope_line(s, pts, w=5, color=ROPE, clip=None, twist=None, bevel=None):
    m = s.add(stroke=pts, width=w, color=color, bevel=bevel or w * .5, gloss=.08, clip=clip)
    pts = np.asarray(pts, float); L = np.r_[0, np.cumsum(np.hypot(*np.diff(pts, axis=0).T))]; step = twist or w * .75
    segs = []
    for d in np.arange(step * .5, L[-1], step):
        p = np.array([np.interp(d, L, pts[:, 0]), np.interp(d, L, pts[:, 1])]); q = np.array([np.interp(d + .4, L, pts[:, 0]), np.interp(d + .4, L, pts[:, 1])])
        t = q - p; t /= np.linalg.norm(t) + 1e-9; nrm = np.array([-t[1], t[0]])
        segs.append(smooth([p + nrm * w * .55 - t * w * .28, p, p - nrm * w * .55 + t * w * .28], closed=False, n=5))
    s.add(stroke=segs, width=max(.7, w * .13), color='#8a6334', bevel=.4, cast=0, edge=0, clip=m, alpha=.8, tex=0, shade=.3)
    return m


def barrel(s, cx=50, top=16, bot=88, r=27, bulge=6, wood=WOOD, hoop=IRON, metal_hoop=False, lid=True, staves=6):
    h = bot - top; e = r * .24
    body = np.concatenate([
        smooth([(cx - r, top + e * .4), (cx - r - bulge, (top + bot) / 2), (cx - r, bot - e * .4)], closed=False),
        ell(cx, bot - e * .4, r, e, a0=180, a1=0, n=40),
        smooth([(cx + r, bot - e * .4), (cx + r + bulge, (top + bot) / 2), (cx + r, top + e * .4)], closed=False),
        ell(cx, top + e * .4, r, e, a0=0, a1=-180, n=40)])
    m = s.add(body, wood, bevel=r * .95, grain=90, gloss=.16, tex=.05)
    # gaps between staves follow the bulge
    lines = []
    for i in range(1, staves):
        u = np.cos(np.pi * i / staves); lines.append(smooth([(cx + u * r, top + e * .5), (cx + u * (r + bulge), (top + bot) / 2 + abs(1 - abs(u)) * 2), (cx + u * r, bot + e * .2 * (1 - u * u))], closed=False))
    s.add(stroke=lines, width=.95, color='#3b1d0e', bevel=.4, cast=0, edge=0, clip=m, alpha=.75, tex=0, shade=.2)
    for f, w in ((.17, 7), (.80, 7)):
        y = top + h * f; rr = r + bulge * np.sin(np.pi * f) * 1.0
        arc = lambda yy, rr: ell(cx, yy, rr + .9, e * 1.02, a0=180, a1=0, n=50)
        band = np.concatenate([arc(y, rr), arc(y + w, rr + .3)[::-1]])
        s.add(band, hoop, bevel=2.2, metal=metal_hoop, gloss=.5, tex=.06)
        for u in (-.62, 0.0, .62): s.add(ell(cx + u * rr, y + w * .5 + e * np.sqrt(1 - u * u), 1.25), '#8d949c' if not metal_hoop else BRASS, bevel=1.2, cast=.3, gloss=.6)
    if lid:
        t = s.add(ell(cx, top + e * .4, r, e), wood, bevel=1.6, grain=0, gloss=.1)
        i = s.add(ell(cx, top + e * .55, r * .86, e * .76), '#8a5228', bevel=1, grain=0, inset=True, cast=0)
        s.shadow_inside(i, .55, 0, 1.8, 1.2)
    return m


def water():
    s = Sheet(); barrel(s, 50, 13, 90, 28, 6)
    # brass tap with one fat drop
    s.add(rrect(45.5, 57, 9, 9, 3), BRASS, bevel=3, metal=True); s.add(rrect(47, 63, 6, 9, 2.5), BRASS, bevel=2.6, metal=True)
    s.add(stroke=[(42, 56), (58, 56)], width=4, color=BRASS, bevel=2, metal=True)
    s.add(smooth([(50, 73, 1), (55.6, 82), (50, 87.6), (44.4, 82)]), '#4fc4dd', bevel=5, gloss=1.0)
    return s


def hardtack():
    s = Sheet()
    # biscuits poking out of a square tin
    for x, y, r, a in ((36, 30, 17, -8), (64, 29, 17, 9), (50, 25, 18, 0)):
        m = s.add(ell(x, y, r, r * .96), '#dba65c', bevel=6, gloss=.12, tex=.10)
        dots = [ell(x + r * .5 * np.cos(t), y + r * .5 * np.sin(t), 1.35) for t in np.radians(np.arange(a, 360 + a, 60))] + [ell(x, y, 1.35)]
        s.add(dots, '#8f5c28', bevel=.8, cast=0, inset=True, clip=m)
    body = smooth([(15, 44, 1), (85, 44, 1), (81, 88, 1), (19, 88, 1)])
    m = s.add(rrect(15, 43, 70, 46, 6), '#c0a468', bevel=6, metal=False, gloss=.55, tex=.08)
    s.add(rrect(12.5, 40, 75, 9, 4), '#d9c084', bevel=3.6, gloss=.7)
    s.add(rrect(15, 54, 70, 25, 1), '#b8402f', bevel=1.6, clip=m, gloss=.2)
    s.add(ell(50, 66.5, 10.5), '#e6b765', bevel=4, gloss=.15, tex=.08, cast=.2)
    s.add([ell(50 + 5.4 * np.cos(t), 66.5 + 5.4 * np.sin(t), 1.1) for t in np.radians(np.arange(0, 360, 60))], '#8f5c28', bevel=.7, cast=0)
    return s


def limes():
    s = Sheet()
    for x, y, r, c in ((37, 46, 17, '#7fae35'), (63, 45, 17, '#94c23f'), (29, 67, 17, '#8dbd3b'), (71, 67, 17, '#7aab33'), (50, 66, 19.5, '#a2d045')):
        s.add(ell(x, y, r, r * .95), c, bevel=r * .98, gloss=.5, tex=.07)
        s.add(ell(x + r * .22, y + r * .2, 1.6, 1.2), '#5d7f27', bevel=.8, cast=0)
    outer = smooth([(50, 24), (68, 30), (86, 58), (80, 82), (50, 90), (20, 82), (14, 58), (32, 30)])
    clip = s.mask(outer)
    net = []
    for i in range(-5, 6):
        u = i / 5.0
        net.append(smooth([(50 + u * 5, 24), (50 + u * 34 + 6, 50), (50 + u * 40 - 6, 70), (50 + u * 26, 90)], closed=False))
        net.append(smooth([(50 + u * 5, 24), (50 + u * 34 - 6, 50), (50 + u * 40 + 6, 70), (50 + u * 26, 90)], closed=False))
    s.add(stroke=net, width=1.7, color='#e2c48c', bevel=.8, clip=clip, cast=.35, edge=.2)
    rope_line(s, smooth([(42, 25), (50, 28), (58, 25)], closed=False), 5)
    rope_line(s, smooth([(47, 24), (39, 10), (50, 5), (61, 10), (53, 24)], closed=False), 4.6)
    return s


def hammer():
    s = Sheet()
    for a, x in ((38, 0), (24, 7), (52, -8)):   # nails
        p = lambda q: turn(q, a, 70, 74) + (x * .6, abs(x) * .3)
        s.add(p(smooth([(68.6, 56, 1), (71.4, 56, 1), (71.0, 88, 1), (70, 93, 1), (69, 88, 1)])), '#aeb6bf', bevel=1.3, gloss=.8)
        s.add(p(rrect(65.5, 53, 9, 3.6, 1.6)), '#c5ccd3', bevel=1.4, gloss=.8)
    p = lambda q: turn(q, -40, 46, 50)
    s.add(p(smooth([(42, 26, 1), (50, 26, 1), (49.4, 58), (51.6, 90), (46, 95), (40.4, 90), (42.6, 58)])), '#c1813f', bevel=4.4, grain=50, gloss=.3)
    s.add(p(rrect(40.6, 70, 11.2, 14, 3)), '#7d2f2a', bevel=2.6, gloss=.15)
    s.add(p(smooth([(37, 12, 1), (55, 12, 1), (55, 31, 1), (37, 31, 1)])), '#6d757f', bevel=4, gloss=.7)
    s.add(p(rrect(53, 9, 16, 25, 4)), '#87909b', bevel=4.6, gloss=.9)
    s.add(p(smooth([(38, 12, 1), (26, 13), (13, 24), (9, 33, 1), (15, 31), (25, 27), (38, 30, 1)])), '#7b848e', bevel=4.5, gloss=.8)
    return s


def lantern():
    s = Sheet()
    s.add(stroke=smooth([(36, 25), (38, 9), (50, 4), (62, 9), (64, 25)], closed=False), width=3.6, color=IRON, bevel=1.8, gloss=.6)
    g = s.add(smooth([(33, 38, 1), (67, 38, 1), (70, 78, 1), (30, 78, 1)]), '#ffb63d', bevel=2, gloss=.1, shade=.15, tex=.02)
    s.glow(50, 62, 17, '#fff2b0', 1.5, g); s.glow(50, 60, 30, '#ff8a1e', .5, g)
    s.add(smooth([(50, 45, 1), (56, 60), (50, 70), (44, 60)]), '#fffbe0', bevel=3, shade=0, cast=0, edge=0, tex=0)
    s.add(rrect(46, 69, 8, 9, 1.5), '#fff0cf', bevel=2, cast=0)
    for x0, x1 in ((33, 30), (50, 50), (67, 70)): s.add(stroke=[(x0, 37), (x1, 79)], width=3.2, color=IRON, bevel=1.6, gloss=.6, cast=.15)
    s.add(stroke=[(31.5, 57), (68.5, 57)], width=2.4, color=IRON, bevel=1.2, gloss=.6, cast=.15)
    s.add(smooth([(26, 40, 1), (34, 27), (43, 23, 1), (57, 23, 1), (66, 27), (74, 40, 1)]), '#5b636e', bevel=5, gloss=.7)
    s.add(rrect(42, 16.5, 16, 8.5, 3), '#5b636e', bevel=3, gloss=.7)
    s.add(rrect(24, 37, 52, 6, 2.6), BRASS, bevel=2.6, metal=True)
    s.add(rrect(24, 77, 52, 7, 2.6), BRASS, bevel=2.8, metal=True); s.add(rrect(28, 83, 44, 9, 3), '#4f5761', bevel=3.4, gloss=.6)
    return s


def rope():
    s = Sheet()
    for i, (y, r) in enumerate(((70, 37), (59, 36), (48, 35))):
        ring = ell(50, y, r, r * .46, n=200)
        rope_line(s, ring, 13, ['#c39c62', '#cda76c', '#d9b67d'][i], twist=6.5)
    inner = ell(50, 47, 27, 10); m = s.mask(inner)
    s.add(inner, '#4a2f1a', bevel=3, inset=True, cast=0, clip=None); s.shadow_inside(m, .7, 0, 3, 2)
    rope_line(s, ell(50, 48, 35, 16, a0=0, a1=180, n=120), 13, '#d9b67d', twist=6.5)
    rope_line(s, smooth([(77, 57), (91, 66), (90, 83), (76, 90), (66, 86)], closed=False), 10, '#dfbd85', twist=5.4)
    s.add(turn(rrect(61, 80, 8, 11, 3), 25, 65, 85), '#8a4a2a', bevel=3)
    return s


def sailcloth():
    s = Sheet(); p = lambda q: turn(q, -22, 50, 52)
    s.add(p(smooth([(14, 37, 1), (82, 37, 1), (86, 52), (82, 70, 1), (14, 70, 1), (10, 53)])), '#eadbb8', bevel=15, gloss=.08, tex=.07)
    # hanging corner
    s.add(p(smooth([(40, 60, 1), (66, 60, 1), (70, 84, 1), (57, 78), (46, 86, 1)])), '#dccba4', bevel=4, gloss=.06, tex=.08)
    s.add(stroke=[p(smooth([(47, 65), (50, 82)], closed=False)), p(smooth([(58, 65), (60, 77)], closed=False))], width=1, color='#a8926a', bevel=.5, cast=0, edge=0, alpha=.7)
    # rolled end with spiral
    s.add(p(ell(82, 53.5, 8.6, 16.6)), '#f4e8cb', bevel=3.5, gloss=.08)
    sp = np.array([(82 + (1 - t) * 6.6 * np.cos(t * 15), 53.5 + (1 - t) * 13.6 * np.sin(t * 15)) for t in np.linspace(0, .93, 160)])
    s.add(stroke=p(sp), width=1.3, color='#9f875c', bevel=.6, cast=0, edge=0)
    for x in (28, 60):
        rope_line(s, p(ell(x, 53.5, 5.5, 18.4, a0=100, a1=262, n=60)), 5.6)
    s.add(p(smooth([(40, 44, 1), (52, 44, 1), (52, 56, 1), (40, 56, 1)])), '#c23b32', bevel=1.4, gloss=.05)
    s.add(stroke=[p([(41.6, 45.6), (50.4, 45.6), (50.4, 54.4), (41.6, 54.4), (41.6, 45.6)])], width=.8, color='#f0d9b0', bevel=.3, cast=0, edge=0)
    return s


def oar():
    s = Sheet(); p = lambda q: turn(q, 42, 50, 50)
    s.add(p(rrect(46.6, -6, 6.8, 78, 3)), '#c98d47', bevel=3.4, grain=132, gloss=.3)
    s.add(p(rrect(44.6, -11, 10.8, 17, 5)), '#8a4f28', bevel=4.4, gloss=.3)
    s.add(p(smooth([(46.4, 56), (40, 66), (38.4, 84), (41, 106), (50, 111), (59, 106), (61.6, 84), (60, 66), (53.6, 56)])), '#d89b52', bevel=7, grain=132, gloss=.3)
    s.add(p(smooth([(39.5, 92, 1), (60.5, 92, 1), (59, 106), (50, 111), (41, 106)])), '#c23b32', bevel=5, gloss=.3, cast=.1)
    s.add(stroke=p([(50, 58), (50, 90)]), width=1.7, color='#9b652f', bevel=.8, cast=0, edge=0)
    for y in (40, 43.6, 47.2): rope_line(s, p([(45, y), (55, y + 1)]), 3.6)
    return s


def keg():
    s = Sheet(); barrel(s, 50, 24, 92, 28, 6, wood='#7b4425', hoop=BRASS, metal_hoop=True)
    # skull-free warning: a painted flame
    s.add(smooth([(50, 40, 1), (59, 53), (60, 63), (50, 71), (40, 63), (43, 54), (46, 57)]), '#e4572b', bevel=3, gloss=.1, cast=.2, tex=.1)
    s.add(smooth([(50, 53, 1), (55, 62), (50, 68), (45, 62)]), '#ffc64a', bevel=2.5, gloss=.1, cast=0, tex=.08)
    rope_line(s, smooth([(50, 30), (46, 20), (55, 16), (61, 11)], closed=False), 4, '#e0cda4')
    s.add(star(63, 10, 9, 3.6, 8, 10), '#ffb52e', bevel=2, shade=.2, cast=0, edge=0); s.add(star(63, 10, 5.4, 2.2, 8, 30), '#fff6cc', bevel=2, shade=0, cast=0, edge=0)
    return s


def pillow():
    s = Sheet(); p = lambda q: turn(q, -10, 50, 52)
    sh = p(smooth([(11, 27, 1), (30, 29), (50, 26), (70, 29), (89, 27, 1), (87, 52), (89, 78, 1), (70, 75), (50, 79), (30, 75), (11, 78, 1), (13, 52)]))
    def stripes(X, Y, col):
        a = np.radians(10); x = (X - 50) * np.cos(a) - (Y - 52) * np.sin(a) * 1; u = np.abs(((x + 60) % 17) - 8.5)
        k = np.clip((u - 5.9) * 3, 0, 1)[..., None]
        return col * (1 - k) + s2l(hexc('#5b93b5')) * k
    s.add(sh, '#f7eedb', bevel=24, gloss=.08, tex=.05, paint=stripes)
    for x, y in ((11, 27), (89, 27), (89, 78), (11, 78)):
        q = p(np.array([(x, y)]))[0]; s.add(ell(q[0], q[1], 4.6), '#dcae4d', bevel=4, gloss=.2)
    # the dent of one sleepy head, and a stitched anchor patch
    s.add(p(rrect(61, 53, 15, 15, 3)), '#d8574a', bevel=1.4, gloss=.05)
    s.add(stroke=[p([(68.5, 56.6), (68.5, 64.6)]), p(ell(68.5, 60.4, 4.2, 4.2, a0=10, a1=170, n=20)), p([(66.2, 58.6), (70.8, 58.6)])], width=1.3, color='#fdf3dc', bevel=.6, cast=0, edge=0)
    return s


def head_wren(s, cx, cy, k, hat=True, frame=False):
    """Captain Wren, k = scale (1 = head about 60 units tall)."""
    P = lambda pts: [((p[0]) * k + cx, (p[1]) * k + cy) + tuple(p[2:]) for p in pts]
    E = lambda x, y, rx, ry=None, **kw: ell(x * k + cx, y * k + cy, rx * k, (ry if ry is not None else rx) * k, **kw)
    hair = '#5a2c1c'
    s.add(smooth(P([(-24, -14), (-31, 6), (-27, 22), (-32, 34, 1), (-20, 30), (-10, 34, 1), (10, 34, 1), (20, 30), (31, 35, 1), (27, 20), (31, 6), (24, -14)])), hair, bevel=7 * k, gloss=.3)
    s.add(smooth(P([(-19, -14), (-21, 6), (-15, 24), (0, 33), (15, 24), (21, 6), (19, -14)])), '#eda371', bevel=17 * k, gloss=.12, tex=.03)
    for x in (-9, 9):
        s.add(E(x, 0, 7.4, 7.8), '#fffaf0', bevel=5 * k, gloss=.4, tex=0, cast=.2); s.add(E(x + 1.6, 1, 4.1), '#1f8f86', bevel=2 * k, cast=0, tex=0, gloss=.2)
        s.add(E(x + 1.8, 1, 2.1), '#141018', bevel=1 * k, cast=0, tex=0); s.add(E(x + .4, -1, 1.1), '#ffffff', bevel=.5, cast=0, tex=0, shade=0, edge=0)
    s.add(stroke=[smooth(P([(-17, -8), (-10, -12), (-3, -8)]), closed=False), smooth(P([(4, -9), (11, -14), (18, -11)]), closed=False)], width=3.4 * k, color=hair, bevel=1.6 * k, cast=.2)
    s.add(E(1.5, 9, 5, 5.6), '#f0a06c', bevel=5 * k, gloss=.25, tex=0)
    m = s.add(smooth(P([(-9, 17, 1), (2, 20), (13, 15, 1), (8, 25), (0, 26)])), '#7c1f22', bevel=1 * k, cast=0)
    s.add(smooth(P([(-8, 17.4, 1), (2, 20.2), (12, 15.6, 1), (10, 20), (1, 23), (-6, 20.6)])), '#fffaf0', bevel=1.5 * k, cast=0, clip=m, tex=0)
    s.add(smooth(P([(14, -16), (22, -12), (27, 10), (31, 27, 1), (23, 16), (18, 0)])), '#e9d2a0', bevel=3 * k, gloss=.2)
    if hat:
        s.add(smooth(P([(17, -30), (13, -44), (20, -54), (27, -60), (33, -52), (30, -42), (24, -32)])), '#2fa893', bevel=5 * k, gloss=.3)
        s.add(smooth(P([(-22, -16), (-17, -36), (0, -44), (17, -36), (22, -16)])), '#262f45', bevel=12 * k, gloss=.15)
        brim = [(-47, -14), (-43, -36), (-30, -46), (-19, -30), (0, -17), (19, -28), (31, -44), (43, -35), (47, -14), (30, -10), (0, -5), (-30, -10)]
        s.add(smooth(P(brim)), '#2c3752', bevel=6 * k, gloss=.18)
        s.add(stroke=smooth(P([(-46, -12), (-44, -33), (-31, -45), (-19, -30), (0, -17), (19, -28), (31, -43), (43, -33), (46, -12)]), closed=False), width=3.6 * k, color=BRASS, bevel=1.8 * k, metal=True)
        s.add(star(cx - 1 * k, cy - 12 * k, 0.01, .01), BRASS)


def portrait():
    s = Sheet()
    s.add(rrect(13, 5, 74, 90, 5), '#d9a03a', bevel=6, metal=True)
    s.add(rrect(18, 10, 64, 80, 3), '#8d5c1e', bevel=2.4, inset=True, cast=0)
    c = s.add(rrect(22, 14, 56, 72, 2), '#4b8f95', bevel=1, cast=0, shade=.3, tex=.12, paint=lambda X, Y, col: col * (1.35 - ((X - 50) ** 2 + (Y - 48) ** 2)[..., None] / 1500))
    keep = s.rgb.copy(), s.a.copy()
    s.add(smooth([(24, 92, 1), (29, 74), (43, 68), (57, 68), (71, 74), (76, 92, 1)]), '#dc9b2a', bevel=6, clip=c); s.add(smooth([(42, 68, 1), (50, 82, 1), (58, 68, 1)]), '#7c2a22', bevel=2, clip=c)
    head_wren(s, 50, 53, .62)
    out = 1 - c
    fr = s.mask(rrect(13, 5, 74, 90, 5), hole=rrect(22, 14, 56, 72, 2))
    s.rgb = s.rgb * (1 - fr[..., None]) + keep[0] * fr[..., None]; s.a = np.maximum(s.a * s.mask(rrect(13, 5, 74, 90, 5)), 0)
    s.shadow_inside(c, .5, 1.2, 1.6, 1.4)
    for x, y in ((16.5, 8.5), (83.5, 8.5), (16.5, 91.5), (83.5, 91.5)): s.add(ell(x, y, 5.4), '#e7b04a', bevel=5, metal=True)
    s.add(rrect(36, 86, 28, 7, 2), '#e7b04a', bevel=2.4, metal=True)
    return s


def bell(size=240, glow=True):
    s = Sheet(size)
    G = '#5f9c86'
    s.add(stroke=smooth([(40, 20), (41, 8), (50, 4), (59, 8), (60, 20)], closed=False), width=6, color=G, bevel=3, gloss=.6)
    s.add(ell(50, 87, 8), '#3f5f55', bevel=7, gloss=.5)
    body = smooth([(38, 16), (50, 14), (62, 16), (69, 26), (72, 48), (77, 66), (89, 79, 1), (87, 85), (50, 90), (13, 85), (11, 79, 1), (23, 66), (28, 48), (31, 26)])
    def patina(X, Y, col):
        n1 = noise(*X.shape, 40, 5); n2 = noise(*X.shape, 14, 8)
        k = np.clip((n1 * .8 + n2 * .4) * 1.4 + .15 + (Y - 60) * .006, 0, 1)[..., None]
        run = np.clip(noise(1, X.shape[1], 18, 11)[0] * 1.2, 0, .5)[None, :, None]
        return col * (1 - k * .8) + s2l(hexc('#a87a35')) * k * .8 + run * .03
    m = s.add(body, G, bevel=24, gloss=.75, tex=.12, paint=patina)
    for y, w, h in ((30, 19.5, 3.4), (63, 26.8, 3.0), (69.5, 29.5, 2.4)):
        s.add(stroke=ell(50, y, w, 4.2, a0=0, a1=180, n=60), width=h, color='#7fb39c', bevel=h * .5, gloss=.7, clip=m, cast=.4)
    # engraved eye-like waves
    wv = [np.array([(x, y0 + 2.6 * np.sin((x + o) * .48) + 4.2 * np.sqrt(np.clip(1 - ((x - 50) / 26) ** 2, 0, 1))) for x in np.linspace(24, 76, 90)]) for y0, o in ((41, 0), (47.5, 6))]
    s.add(stroke=wv, width=2.0, color='#24443c', bevel=.8, cast=0, edge=0, clip=m, alpha=.9, inset=True)
    return s


def spyglass():
    s = Sheet(pad=7); p = lambda q: turn(q, 38, 50, 50)
    for y, h, w, c, wood in ((60, 38, 25, '#7b3b22', 1), (32, 30, 19.5, '#b98d4c', 0), (6, 28, 14.5, '#b98d4c', 0)):
        s.add(p(rrect(50 - w / 2, y, w, h, 2)), c, bevel=w * .48, gloss=.55, tex=.08, grain=128 if wood else None)
    for y, w, h in ((95, 31, 9), (58, 28, 6), (30, 22, 5), (1, 19, 7)): s.add(p(rrect(50 - w / 2, y, w, h, 2.4)), '#cfa055', bevel=3, gloss=.7, tex=.08)
    s.add(p(ell(50, 104, 13.4, 4.4)), '#9fd6dc', bevel=2, inset=True, gloss=.9, cast=0)
    for y in (70, 75, 80): rope_line(s, p([(38.4, y), (61.6, y + 1)]), 3.8)
    return s


def pot():
    s = Sheet()
    s.add(stroke=smooth([(17, 45), (20, 16), (50, 5), (80, 16), (83, 45)], closed=False), width=4.2, color='#6a727c', bevel=2, gloss=.6)
    for x in (32, 50, 68): s.add(smooth([(x - 5, 80), (x - 4, 95), (x + 4, 95), (x + 5, 80)]), '#2f343c', bevel=3, gloss=.4)
    s.add(smooth([(12, 42, 1), (9, 62), (24, 87), (50, 91), (76, 87), (91, 62), (88, 42, 1)]), '#3d434d', bevel=26, gloss=.5, tex=.12)
    s.add(ell(50, 41, 42, 11), '#565e69', bevel=3, gloss=.6); i = s.add(ell(50, 41.6, 36, 8), '#c26a2a', bevel=1.6, inset=True, cast=0, tex=.12); s.shadow_inside(i, .8, 0, 3, 2)
    for x, y, r, c in ((38, 42, 5, '#e9b55c'), (56, 44, 6, '#e07b34'), (66, 41, 4, '#8fae44'), (48, 40, 3.6, '#e9b55c')): s.add(ell(x, y, r, r * .6), c, bevel=2.4, gloss=.4, clip=i, cast=.3)
    s.add([ell(15, 44, 4.6), ell(85, 44, 4.6)], '#6a727c', bevel=4, gloss=.6); return s


def saw():
    s = Sheet(pad=8); p = lambda q: turn(q, -24, 50, 50); n = 17; top = [(30, 34, 1), (104, 47, 1), (104, 57, 1)]; teeth = []
    for k in range(n): x = 104 - k * 4.35; y = 57 + (104 - x) * .115; teeth += [(x - 3.2, y + 5.4, 1), (x - 4.35, y + .5, 1)]
    s.add(p(np.array([q[:2] for q in top + teeth + [(30, 66)]], float)), '#b9c2ca', bevel=1.8, gloss=.9, tex=.10)
    s.add(stroke=p([(36, 41), (100, 51)]), width=1.0, color='#7f8993', bevel=.5, cast=0, edge=0)
    grip = smooth([(34, 30), (22, 25), (6, 30), (-1, 48), (3, 68), (16, 77), (33, 72), (37, 60), (36, 44)]); hole = smooth([(24, 40), (13, 41), (9, 51), (13, 62), (24, 62), (27, 51)])
    s.add(p(grip), '#a85d2b', bevel=6, hole=p(hole), grain=66, gloss=.35)
    for x, y in ((31, 38), (31, 65)): s.add(p(ell(x, y, 2.6)), '#cfa055', bevel=2, gloss=.7)
    return s


def harpoon():
    s = Sheet(pad=11); p = lambda q: turn(q, 45, 50, 50)
    s.add(p(rrect(46.4, 16, 7.2, 96, 3)), '#b98044', bevel=3.5, grain=135, gloss=.25)
    s.add(p(rrect(47.4, -2, 5.2, 24, 1.5)), '#7b848e', bevel=2.4, gloss=.8); s.add(p(rrect(44.6, 14, 10.8, 13, 2.4)), '#5b636e', bevel=3, gloss=.7)
    s.add(p(smooth([(50, -25, 1), (57, -10), (65, 7, 1), (53.4, 2, 1), (53, 8, 1), (47, 8, 1), (46.6, 2, 1), (35, 7, 1), (43, -10)])), '#aeb7c0', bevel=4, gloss=.95)
    s.add(stroke=p([(50, -21), (50, 2)]), width=1.0, color='#6d757f', bevel=.5, cast=0, edge=0)
    for y in (29, 33, 37): rope_line(s, p([(44.4, y), (55.6, y + 1.2)]), 3.8)
    rope_line(s, p(smooth([(55, 38), (68, 46), (70, 62), (58, 70), (47, 78), (46, 90), (54, 99)], closed=False)), 4.2); return s


def cutlass():
    s = Sheet(pad=17); p = lambda q: turn(q, 46, 50, 50)
    s.add(p(smooth([(44, 66, 1), (42.5, 30), (38, 4), (30, -19, 1), (47, -8), (56, 14), (58.4, 40), (57, 66, 1)])), '#c3ccd3', bevel=5, gloss=.95, tex=.06)
    s.add(stroke=p(smooth([(47, 62), (46, 32), (42, 8), (36, -8)], closed=False)), width=1.7, color='#828c96', bevel=.8, cast=0, edge=0)
    for x, y in ((57.7, 26), (57.6, 33), (56.4, 13)): s.add(p(ell(x + 1.2, y, 2.1, 1.7)), '#5f6872', bevel=.6, cast=0, flat=True, clip=(s.a > .5).astype(float))
    s.add(p(rrect(46.2, 66, 8.6, 28, 3)), '#3b2a2a', bevel=4, gloss=.25)
    for y in (73, 79, 85): s.add(stroke=p([(45.8, y), (55.2, y + 2)]), width=1.3, color='#b98d4c', bevel=.6, gloss=.5)
    s.add(p(smooth([(38, 62), (50, 59), (66, 60), (74, 68), (74, 84), (64, 97), (52, 99), (52, 93), (62, 89), (67, 80), (66, 72), (56, 68), (40, 69)])), '#a87c3e', bevel=4, gloss=.6, tex=.10); s.add(p(ell(50, 96, 6)), '#b98d4c', bevel=5, gloss=.6, tex=.08); return s


def docbag():
    s = Sheet()
    s.add(stroke=smooth([(35, 32), (36, 14), (50, 8), (64, 14), (65, 32)], closed=False), width=6, color='#4a2a1c', bevel=3, gloss=.3)
    s.add(smooth([(20, 31, 1), (50, 25), (80, 31, 1), (89, 52), (93, 86, 1), (50, 92), (7, 86, 1), (11, 52)]), '#7a4527', bevel=12, gloss=.3, tex=.12)
    s.add(smooth([(19, 28, 1), (50, 22), (81, 28, 1), (83, 37, 1), (50, 33), (17, 37, 1)]), '#a87c3e', bevel=3, gloss=.6, tex=.08)
    s.add(rrect(43, 29, 14, 13, 3), '#c99a50', bevel=3, gloss=.7); s.add(ell(50, 35, 2), '#3a2415', bevel=1, cast=0, inset=True)
    s.add(stroke=[smooth([(14, 52), (12, 82)], closed=False), smooth([(86, 52), (88, 82)], closed=False)], width=1.1, color='#d8b27a', bevel=.5, cast=0, edge=0)
    s.add(ell(50, 64, 15.5), '#efe3c8', bevel=2, gloss=.08, tex=.08); s.add([rrect(46, 53.5, 8, 21, 1.4), rrect(39.5, 60, 21, 8, 1.4)], '#2f8f7c', bevel=1.4, cast=0, tex=.1)
    s.add([turn(rrect(76, 74, 12, 9, 2), 12, 82, 78)], '#5e3520', bevel=1.4, gloss=.2); return s


def concertina():
    s = Sheet(); p = lambda q: turn(q, -14, 50, 52)
    for i, x in enumerate(np.linspace(27, 67, 8)): h = 23 + 5 * np.sin(np.pi * (i + .5) / 8); s.add(p(smooth([(x, 52 - h, 1), (x + 5.6, 52 - h - 4), (x + 8, 52 - h, 1), (x + 8, 52 + h, 1), (x + 5.6, 52 + h + 4), (x, 52 + h, 1)])), '#a83a30' if i % 2 else '#7c2723', bevel=3.6, gloss=.2)
    for x0, flip in ((9, 1), (73, -1)):
        s.add(p(np.array([(x0, 32), (x0 + 5, 24), (x0 + 13, 24), (x0 + 18, 32), (x0 + 18, 72), (x0 + 13, 80), (x0 + 5, 80), (x0, 72)])), '#8b4d28', bevel=4, gloss=.45, grain=76)
        for y in (38, 47, 56, 65): s.add(p(ell(x0 + 9 + 3.4 * flip, y + 2 * flip, 2.6)), '#f3e6c8', bevel=2.4, gloss=.7)
        s.add(stroke=p(smooth([(x0 + 9 - 4 * flip, 32), (x0 + 9 - 13 * flip, 52), (x0 + 9 - 4 * flip, 72)], closed=False)), width=4.4, color='#4a2a1c', bevel=2, gloss=.25)
    return s


def candlestick():
    s = Sheet(pad=7); C = '#c4cdd4'
    s.add(rrect(44, 14, 12, 30, 3), '#f4e8cc', bevel=5.6, gloss=.3); s.add(smooth([(44, 22), (41.6, 30), (44.4, 38), (48, 31), (49, 22)]), '#fff4db', bevel=2.4, gloss=.4, cast=.2)
    s.add(stroke=[np.array([(50, 15), (50.5, 9)])], width=1.6, color='#2a2020', bevel=.6)
    s.add(smooth([(50.5, -3, 1), (55, 5), (50.6, 12), (46.4, 5)]), '#ffbe45', bevel=3, shade=0, cast=0, edge=0, tex=0); s.add(smooth([(50.5, 3, 1), (52.8, 7.4), (50.6, 11), (48.6, 7.4)]), '#fff7d6', bevel=2, shade=0, cast=0, edge=0, tex=0)
    s.add(smooth([(33, 40, 1), (67, 40, 1), (62, 48), (50, 51), (38, 48)]), C, bevel=4, gloss=.95); s.add(rrect(45.6, 49, 8.8, 26, 3), C, bevel=4, gloss=.9)
    s.add(ell(50, 60, 9, 6.4), C, bevel=6, gloss=1); s.add(smooth([(43, 73, 1), (57, 73, 1), (63, 82), (80, 87), (81, 93, 1), (19, 93, 1), (20, 87), (37, 82)]), C, bevel=6, gloss=.95)
    s.add([rrect(18, 90, 64, 4.6, 2)], '#9da7b0', bevel=2, gloss=.8); s.add([ell(27, 88, 3, 1.4), ell(70, 87.4, 4, 1.4)], '#6f7a84', bevel=.8, cast=0, edge=0, alpha=.7); return s


def hats():
    """Four hats, one on top of another."""
    s = Sheet(pad=8)
    def tricorn(x, y, k, c, trim, a): 
        P = lambda pts: turn([((q[0]) * k + x, (q[1]) * k + y) for q in pts], a, x, y); s.add(P(smooth([(-22, -8), (-17, -24), (0, -30), (17, -24), (22, -8)])), c, bevel=10 * k, gloss=.15); s.add(P(smooth([(-46, -6), (-42, -26), (-30, -35), (-19, -21), (0, -9), (19, -20), (31, -33), (42, -25), (46, -6), (30, 0), (0, 5), (-30, 0)])), c, bevel=6 * k, gloss=.18)
        s.add(stroke=P(smooth([(-45, -4), (-43, -24), (-31, -34), (-19, -21), (0, -9), (19, -20), (31, -32), (43, -24), (45, -4)], closed=False)), width=3.2 * k, color=trim, bevel=1.5 * k, gloss=.3)
    s.add(smooth([(7, 86), (24, 79), (50, 77), (76, 79), (93, 86), (74, 94), (50, 96), (26, 94)]), '#c99a50', bevel=4, gloss=.12, tex=.14); s.add(smooth([(29, 84), (32, 70), (50, 66), (68, 70), (71, 84), (50, 88)]), '#d8ac62', bevel=8, gloss=.12, tex=.14); s.add(smooth([(29, 85, 1), (30, 79, 1), (50, 83), (70, 79, 1), (71, 85, 1), (50, 89)]), '#2f7f86', bevel=2, gloss=.1)
    tricorn(51, 72, .86, '#6d2f2b', '#caa264', 5); tricorn(48, 52, .80, '#2c3752', '#efe0b8', -6)
    s.add(smooth([(29, 34), (30, 17), (42, 6), (60, 6), (71, 18), (72, 33), (50, 38)]), '#3f8a6b', bevel=13, gloss=.08, tex=.14); s.add(smooth([(27, 38, 1), (27, 29, 1), (50, 33), (74, 28, 1), (74, 37, 1), (50, 42)]), '#4f9f7d', bevel=3, gloss=.08, tex=.14); s.add(ell(52, 3, 7), '#efe0b8', bevel=6.5, gloss=.1, tex=.25); return s


def spoon():
    s = Sheet(pad=7); p = lambda q: turn(q, 42, 50, 50); C = '#b9a27a'
    s.add(p(smooth([(47, 34, 1), (53, 34, 1), (52.4, 70), (55.6, 92), (54, 107), (50, 110), (46, 107), (44.4, 92), (47.6, 70)])), C, bevel=3, gloss=.8, tex=.08)
    b = s.add(p(ell(50, 14, 17, 24)), C, bevel=5, gloss=.8, tex=.08); i = s.add(p(ell(50, 13, 13.4, 19.6)), '#9d8862', bevel=9, inset=True, gloss=.7, cast=0, tex=.08); s.shadow_inside(i, .4, 1, 2, 2)
    s.add(p(ell(56.4, 27, 3.4, 2.4, 30)), '#6f5e40', bevel=.8, cast=0, edge=0, alpha=.6); return s


def blanket():
    s = Sheet()
    def wool(X, Y, col): k = ((np.abs(X - 26) < 4.6) | (np.abs(X - 74) < 4.6))[..., None]; return np.where(k, s2l(hexc('#e9d9b2')), col)
    for y, c in ((70, '#8f3a32'), (54, '#a54439'), (38, '#b84d40')):
        s.add(smooth([(10, y - 9), (50, y - 11), (90, y - 9), (95, y), (90, y + 10), (50, y + 12), (10, y + 10), (5, y)]), c, bevel=9, gloss=.04, tex=.16, paint=wool)
    s.add(smooth([(12, 30, 1), (48, 26), (88, 30, 1), (92, 38), (88, 44), (50, 42), (12, 45), (8, 38)]), '#c4574a', bevel=5, gloss=.04, tex=.16, paint=wool)
    s.add(stroke=[np.array([(x, 77 + abs(x - 50) * -.05), (x + r, 84)]) for x, r in zip(range(14, 90, 5), [1, -1, 0, 1, 1, -1, 0, 1, -1, 1, 0, -1, 1, 0, 1, -1])], width=1.8, color='#e9d9b2', bevel=.8, cast=.2)
    s.add(turn(rrect(43, 48, 14, 12, 2), 7, 50, 54), '#5b7f8c', bevel=1.4, gloss=.05, tex=.16); s.add(stroke=[np.array([(44 + 3 * k, 47.6), (44.4 + 3 * k, 50)]) for k in range(5)], width=1, color='#f0e4c6', bevel=.4, cast=0, edge=0); return s


def rum():
    """A stone jug."""
    s = Sheet()
    s.add(stroke=smooth([(60, 24), (82, 22), (85, 42), (72, 52)], closed=False), width=7, color='#a4683a', bevel=3.4, gloss=.45)
    def glaze(X, Y, col): k = np.clip((Y - 45 - 3 * np.sin(X * .23)) * .7, 0, 1)[..., None]; return s2l(hexc('#8a4d28')) * (1 - k) + col * k
    s.add(smooth([(41, 18, 1), (59, 18, 1), (60, 30), (77, 46), (81, 68), (73, 90, 1), (50, 93), (27, 90, 1), (19, 68), (23, 46), (40, 30)]), '#d9c49a', bevel=26, gloss=.55, tex=.10, paint=glaze)
    s.add(rrect(38, 14, 24, 7, 3), '#a4683a', bevel=3, gloss=.5); s.add(rrect(43.5, 4, 13, 13, 3), '#c99c62', bevel=4, gloss=.08, tex=.25)
    s.add(stroke=[np.array([(41 + 9 * k, 59), (47 + 9 * k, 77)]) for k in range(2)] + [np.array([(47 + 9 * k, 59), (41 + 9 * k, 77)]) for k in range(2)], width=2.8, color='#5d3420', bevel=1, cast=0, tex=.2); return s


def tar():
    s = Sheet()
    s.add(stroke=smooth([(17, 40), (24, 12), (50, 3), (76, 12), (83, 40)], closed=False), width=3.6, color='#6a727c', bevel=1.8, gloss=.6)
    s.add(turn(rrect(63, -2, 6.4, 46, 3), 24, 66, 30), '#b98044', bevel=3, grain=110, gloss=.25)
    m = s.add(smooth([(12, 38, 1), (88, 38, 1), (77, 89, 1), (50, 93), (23, 89, 1)]), '#8d5730', bevel=20, grain=90, gloss=.14)
    s.add(stroke=[np.array([(12 + 15.2 * k, 40), (23 + 10.8 * k, 92)]) for k in range(1, 5)], width=1, color='#3b1d0e', bevel=.4, cast=0, edge=0, clip=m, alpha=.75, tex=0, shade=.2)
    for y, w in ((50, 35.6), (76, 30)): s.add(stroke=ell(50, y, w, 5, a0=172, a1=8, n=50), width=6, color=IRON, bevel=2.4, gloss=.5, clip=m)
    s.add(ell(50, 38, 38.6, 10), '#9d6237', bevel=2.4, gloss=.15); i = s.add(ell(50, 38.6, 33, 7.6), '#15131a', bevel=3, gloss=1.0, cast=0)
    s.add(smooth([(24, 41, 1), (42, 43, 1), (40, 60), (37, 72), (33.6, 62), (31, 55), (28, 63), (25, 54)]), '#19161f', bevel=4, gloss=1.0); s.add(turn(rrect(61, 26, 11, 14, 2), 24, 66, 32), '#1b1820', bevel=3, gloss=.8, clip=s.mask(rrect(40, 0, 60, 42, 0))); return s


def empty_barrel():
    """Empty, so it lies on its side with the lid off."""
    s = Sheet(); p = lambda q: turn(q, -12, 50, 52)
    s.add(p(smooth([(20, 27, 1), (50, 21), (80, 28, 1), (87, 52), (80, 77, 1), (50, 84), (20, 78, 1)])), WOOD, bevel=28, grain=-12, gloss=.16)
    m = s.mask(p(smooth([(20, 27, 1), (50, 21), (80, 28, 1), (87, 52), (80, 77, 1), (50, 84), (20, 78, 1)])))
    s.add(stroke=[p(smooth([(20, 52 + k * 8.6), (50, 52 + k * 10.6), (82, 52 + k * 8.4)], closed=False)) for k in (-2, -1, 0, 1, 2)], width=1, color='#3b1d0e', bevel=.4, cast=0, edge=0, clip=m, alpha=.75, tex=0, shade=.2)
    for x, h in ((40, 31), (66, 30)): s.add(stroke=p(ell(x, 52.4, 9, h, a0=-90, a1=90, n=60)), width=6, color=IRON, bevel=2.4, gloss=.5, clip=m)
    s.add(p(ell(22, 52.4, 13, 26)), '#b87238', bevel=2.4, gloss=.2); i = s.add(p(ell(22.6, 52.4, 9.8, 21.6)), '#5a321a', bevel=8, inset=True, cast=0, grain=-12); s.shadow_inside(i, .85, 3, 3, 4); return s


def face_base(s, bg):
    """The crew sit in the same plain round frame as the button badges."""
    s.add(ell(50, 50, 48), '#2a2436', bevel=6, gloss=.2, tex=.02, cast=0, shade=.7); s.add(ell(50, 50, 46.8), '#ffe9bd', hole=ell(50, 50, 43.6), bevel=1.6, tex=.03, gloss=.05, cast=0, shade=.35)
    c = s.add(ell(50, 50, 43.6), bg, bevel=2, inset=True, cast=0, shade=.4, tex=.1, paint=lambda X, Y, col: col * (1.3 - ((X - 42) ** 2 + (Y - 40) ** 2)[..., None] / 2600))
    s.shadow_inside(c, .5, 1.2, 1.8, 1.6)
    return c


def eyes(s, xs, y, r, iris, look=1.2, lid=None, lidamt=.45):
    for x in xs:
        s.add(ell(x, y, r, r * 1.06), '#fffaf0', bevel=r * .7, gloss=.4, tex=0, cast=.25); s.add(ell(x + look, y + .4, r * .56), iris, bevel=2, cast=0, tex=0, gloss=.2)
        s.add(ell(x + look, y + .4, r * .3), '#141018', bevel=1, cast=0, tex=0); s.add(ell(x + look - r * .22, y - r * .22, r * .15), '#ffffff', bevel=.5, cast=0, tex=0, shade=0, edge=0)
        if lid: s.add(ell(x, y, r * 1.08, r * 1.14), lid, bevel=r * .8, gloss=.1, tex=0, cast=.2, clip=s.mask(rrect(x - r * 2, y - r * 2, r * 4, r * 2 - r * (1 - 2 * lidamt), 0)))


def grin(s, x, y, w, h, teeth='#fffaf0', gap=False):
    m = s.add(smooth([(x - w, y - h * .35, 1), (x, y), (x + w, y - h * .5, 1), (x + w * .62, y + h * .7), (x, y + h), (x - w * .62, y + h * .7)]), '#6d1a1f', bevel=1, cast=0)
    s.add(smooth([(x - w * .94, y - h * .30, 1), (x, y + .3), (x + w * .94, y - h * .45, 1), (x + w * .8, y + h * .1), (x, y + h * .42), (x - w * .8, y + h * .1)]), teeth, bevel=1.4, cast=0, clip=m, tex=0)
    if gap: s.add(rrect(x - 1, y, 2.2, h * .5, .5), '#6d1a1f', bevel=.3, cast=0, clip=m, flat=True)


def crew_wren():
    s = Sheet(); c = face_base(s, '#3f9aa0')
    s.add(smooth([(14, 104, 1), (22, 84), (40, 77), (60, 77), (78, 84), (86, 104, 1)]), '#e0a02c', bevel=6, clip=c); s.add(smooth([(40, 77, 1), (50, 93, 1), (60, 77, 1)]), '#7c2a22', bevel=2, clip=c)
    head_wren(s, 50, 53, .84); return s


def crew_pip():
    s = Sheet(); c = face_base(s, '#e2b25a')
    def st(X, Y, col): k = (np.sin(Y * .9) > 0)[..., None]; return np.where(k, s2l(hexc('#4f7f9d')), col)
    s.add(smooth([(18, 104, 1), (26, 86), (42, 80), (58, 80), (74, 86), (82, 104, 1)]), '#f4ecd8', bevel=6, clip=c, paint=st); s.add(smooth([(38, 80), (50, 90), (62, 80), (58, 78), (42, 78)]), '#2fa893', bevel=3, clip=c)
    H = '#e8501f'
    s.add([ell(25, 58, 5, 7), ell(75, 58, 5, 7)], '#f0b083', bevel=4)
    s.add(smooth([(26, 44), (10, 38), (3, 24, 1), (20, 25), (24, 6, 1), (36, 17), (46, -1, 1), (56, 15), (72, 2, 1), (74, 20), (95, 20, 1), (88, 38), (74, 44)]), H, bevel=9, gloss=.35)
    s.add(smooth([(26, 40), (25, 58), (32, 74), (50, 85), (68, 74), (75, 58), (74, 40), (50, 30)]), '#f4b78a', bevel=20, gloss=.12, tex=.03)
    s.add(smooth([(24, 50), (24, 34), (50, 26), (76, 34), (76, 50), (70, 41), (60, 44, 1), (52, 38), (42, 44, 1), (32, 40)]), H, bevel=5, gloss=.35)
    s.add(stroke=smooth([(23, 34), (50, 27), (77, 34)], closed=False), width=5, color='#5a3420', bevel=2.4)
    for x in (39, 61): s.add(ell(x, 28, 9.5, 8.6), BRASS, bevel=3.2, metal=True); s.add(ell(x, 28, 6, 5.3), '#5fb8b0', bevel=3, inset=True, gloss=.9, cast=0)
    eyes(s, (39, 61), 53, 9, '#4a9a35', 1)
    s.add(stroke=[smooth([(30, 42), (38, 39), (45, 42)], closed=False), smooth([(55, 42), (62, 38), (70, 41)], closed=False)], width=2.6, color='#b83c16', bevel=1.2, cast=.2)
    s.add(ell(50, 62, 4.2, 4), '#f2a478', bevel=4, gloss=.3, tex=0)
    for x, y in ((31, 65), (35, 67), (32.6, 69.5), (68, 65), (65, 68), (69, 69)): s.add(ell(x, y, .9), '#c9764a', bevel=.5, cast=0, edge=0)
    grin(s, 50, 69, 12, 10, gap=True); return s


def crew_oda():
    s = Sheet(); c = face_base(s, '#c9803f')
    s.add(smooth([(10, 104, 1), (20, 85), (40, 80), (60, 80), (80, 85), (90, 104, 1)]), '#e8cf92', bevel=6, clip=c); s.add(rrect(36, 88, 28, 20, 3), '#8a3b22', bevel=3, clip=c)
    s.add(ell(50, 9, 12, 11), '#2b211f', bevel=11, gloss=.3)
    s.add(smooth([(22, 52), (22, 30), (36, 18), (50, 15), (64, 18), (78, 30), (78, 52)]), '#2b211f', bevel=12, gloss=.3)
    s.add([ell(23, 56, 5, 7), ell(77, 56, 5, 7)], '#8a4a2c', bevel=4)
    s.add(smooth([(25, 38), (24, 58), (30, 76), (42, 86), (58, 86), (70, 76), (76, 58), (75, 38), (62, 27), (38, 27)]), '#96512f', bevel=22, gloss=.18, tex=.03)
    eyes(s, (38.5, 61.5), 51, 7.6, '#6b3d1c', 1, lid='#8a4a2c', lidamt=.34)
    s.add(stroke=[np.array([(28, 42), (45, 40.5)]), np.array([(55, 40.5), (72, 42)])], width=4.4, color='#231a18', bevel=2, cast=.25)
    s.add(ell(50, 62, 7.4, 6.2), '#a35a35', bevel=6, gloss=.3, tex=0)
    s.add(stroke=smooth([(39, 74), (50, 76.5), (63, 72)], closed=False), width=2.8, color='#3f1a12', bevel=1.2, cast=0)
    for x in (22, 78): s.add(ell(x, 66, 3.8), BRASS, bevel=3, metal=True)
    return s


def crew_doc():
    s = Sheet(); c = face_base(s, '#7d8fa0')
    s.add(smooth([(14, 104, 1), (24, 86), (42, 80), (58, 80), (76, 86), (86, 104, 1)]), '#2c3646', bevel=6, clip=c)
    s.add([ell(23, 52, 7, 10), ell(77, 52, 7, 10)], '#eceae4', bevel=6)
    s.add(smooth([(27, 36), (26, 58), (34, 74), (50, 80), (66, 74), (74, 58), (73, 36)]), '#f0bd98', bevel=20, gloss=.1, tex=.03)
    s.add(smooth([(34, 66), (32, 82), (40, 94), (50, 100), (60, 94), (68, 82), (66, 66)]), '#f7f4ee', bevel=8, gloss=.1, tex=.09)
    eyes(s, (38, 62), 48, 6.6, '#66798c', .8, lid='#e3ab85', lidamt=.42)
    s.add([ell(38, 48.5, 11), ell(62, 48.5, 11)], BRASS, bevel=1.6, metal=True, hole=[ell(38, 48.5, 8.4), ell(62, 48.5, 8.4)]); s.add(stroke=smooth([(48, 48), (50, 46), (52, 48)], closed=False), width=2.2, color=BRASS, bevel=1, metal=True)
    s.add(stroke=[smooth([(27, 37), (36, 34), (46, 39)], closed=False), smooth([(54, 39), (64, 34), (73, 37)], closed=False)], width=5, color='#f7f4ee', bevel=2.2, tex=.1, cast=.3)
    s.add(smooth([(50, 66), (40, 63), (26, 70), (20, 83, 1), (34, 78), (50, 73), (66, 78), (80, 83, 1), (74, 70), (60, 63)]), '#ffffff', bevel=5, gloss=.1, tex=.1)
    s.add(ell(50, 60, 7, 8), '#f0a283', bevel=7, gloss=.3, tex=0)
    s.add(smooth([(29, 27, 1), (25, 1, 1), (50, -1), (75, 1, 1), (71, 27, 1), (50, 30)]), '#252733', bevel=7, gloss=.35)
    s.add(smooth([(29.6, 28, 1), (28.2, 17, 1), (50, 20), (71.8, 17, 1), (70.4, 28, 1), (50, 31)]), '#b4313a', bevel=2.4, gloss=.2)
    s.add(smooth([(10, 27), (26, 25), (50, 29), (74, 25), (90, 27), (76, 35), (50, 38), (24, 35)]), '#252733', bevel=4, gloss=.35); return s


def crew_biscuit():
    s = Sheet(); c = face_base(s, '#56a5b8')
    s.add(smooth([(26, 104, 1), (24, 74), (32, 60), (68, 60), (76, 74), (74, 104, 1)]), '#d8342c', bevel=10, clip=c, tex=.1)
    s.add([smooth([(24, 104, 1), (17, 84), (25, 68), (33, 80), (34, 104, 1)]), smooth([(76, 104, 1), (83, 84), (75, 68), (67, 80), (66, 104, 1)])], '#2f86c9', bevel=6, clip=c, tex=.1)
    for x, a, col in ((50, 0, '#ef4a35'), (40, -20, '#d8342c'), (61, 18, '#f4b52f')): s.add(turn(smooth([(x, 26), (x - 6, 12), (x + 1, -1, 1), (x + 7, 12)]), a, x, 26), col, bevel=4, gloss=.3)
    s.add(smooth([(50, 14), (70, 20), (79, 40), (75, 62), (62, 74), (38, 74), (25, 62), (21, 40), (30, 20)]), '#e23c31', bevel=24, gloss=.3, tex=.08)
    for x in (34, 66): s.add(ell(x, 45, 13.5, 14), '#fdf3e4', bevel=5, tex=.06, cast=.2)
    eyes(s, (35, 65), 44, 8, '#f0b429', 1.5)
    s.add(stroke=[np.array([(24, 31), (43, 36)]), np.array([(76, 29), (57, 35)])], width=3.6, color='#8e1d1b', bevel=1.6)
    s.add(smooth([(42, 72), (50, 88), (58, 72), (50, 66)]), '#26242c', bevel=4, gloss=.4); s.add(smooth([(45, 70), (50, 77), (56, 70)]), '#7b2024', bevel=1, cast=0)
    s.add(smooth([(37, 58), (43, 48), (50, 46), (58, 48), (64, 58), (60, 69), (52, 80, 1), (50, 71), (42, 70)]), '#f1ddb2', bevel=9, gloss=.6, tex=.04)
    s.add([ell(45, 53, 1.3), ell(55.5, 53, 1.3)], '#7a5a34', bevel=.6, cast=0); return s


CREW = dict(wren=crew_wren, pip=crew_pip, oda=crew_oda, doc=crew_doc, biscuit=crew_biscuit)
ICONS = dict(water=water, hardtack=hardtack, limes=limes, hammer=hammer, lantern=lantern, rope=rope, sailcloth=sailcloth, oar=oar, keg=keg, pillow=pillow, portrait=portrait, bell=bell,
             spyglass=spyglass, pot=pot, saw=saw, harpoon=harpoon, cutlass=cutlass, docbag=docbag, concertina=concertina, candlestick=candlestick, hats=hats, spoon=spoon, blanket=blanket, rum=rum, tar=tar, barrel=empty_barrel)


# ---------- what comes aboard from the sea and the shore (drawn for the look at the raft's cargo; not in the atlas yet)
def driftwood():
    s = Sheet(); p = lambda q: turn(q, -24, 50, 52)
    s.add(p(smooth([(60, 46), (70, 30), (80, 21), (85, 24), (78, 36), (72, 52)])), '#a8947a', bevel=4, grain=60, gloss=.06)
    body = s.add(p(smooth([(3, 52), (10, 42), (30, 41), (52, 43), (74, 40), (96, 47), (98, 54), (90, 62), (66, 62), (40, 66), (14, 64)])), '#b9a68a', bevel=9, grain=4, gloss=.06)
    s.add(stroke=[p([(14, 50), (34, 48), (56, 51)]), p([(24, 58), (50, 57), (70, 54), (86, 55)])], width=1.5, color='#6f5d48', bevel=.6, cast=0, edge=0, clip=body)
    s.add(p(ell(9, 53, 5, 9)), '#8b765b', bevel=2, gloss=.05); s.add(p(ell(9, 53, 2.4, 4.6)), '#6a563f', bevel=1, cast=0, inset=True); s.add(p(ell(46, 52, 4.4, 3)), '#7d6850', bevel=1, cast=0, inset=True)
    return s


def plank():
    s = Sheet()
    for a, dy, c in ((-31, 9, '#a8743f'), (-22, -6, '#c08a50')):
        p = lambda q: turn((np.asarray(q, float) - 50) * .9 + (50, 50 + dy), a, 50, 50)
        s.add(p([(0, 41), (97, 40), (101, 46), (97, 50), (102, 57), (98, 61), (1, 60), (-3, 54), (1, 49)]), c, bevel=3, grain=3, gloss=.16)
        s.add(stroke=[p([(8, 47), (40, 46), (70, 48)]), p([(30, 55), (64, 54), (90, 55)])], width=1.1, color='#6f4522', bevel=.4, cast=0, edge=0)
        for x in (8, 91): s.add(p(ell(x, 50.5, 2, 2)), '#4a4d52', bevel=1.2, gloss=.6, cast=.2)
    return s


def crate():
    s = Sheet(); s.add([(12, 30), (88, 30), (88, 90), (12, 90)], '#8d5c30', bevel=2)
    for y in (31, 50.5, 70): s.add(rrect(13, y, 74, 18.6, 1.5), '#b27a43', bevel=2.4, grain=0, gloss=.14)
    s.add([(20, 82), (76, 34), (84, 40), (28, 88)], '#c08a50', bevel=2.6, grain=140, gloss=.16)
    for x in (9, 80): s.add(rrect(x, 27, 12, 66, 2), '#cb9558', bevel=3, grain=90, gloss=.16)
    s.add(rrect(7, 21, 86, 13, 2.5), '#d3a065', bevel=3.4, grain=0, gloss=.2)
    for x in (15, 86):
        for y in (27.5, 86): s.add(ell(x, y, 1.9, 1.9), '#4a4d52', bevel=1.2, gloss=.6, cast=.2)
    return s


def shovel():
    """As the model is: honey shaft and crosspiece, the ship's teal band, a dark blade with one corner turned up and sand dried on it."""
    s = Sheet(); p = lambda q: turn((np.asarray(q, float) - 50) * .9 + 50, 40, 50, 50)
    s.add(p(rrect(46.2, -4, 7.6, 66, 3)), '#c98d4c', bevel=3.4, grain=130, gloss=.3)
    s.add(p(rrect(37, -10, 26, 8.6, 4.2)), '#c98d4c', bevel=4, gloss=.3, grain=40)
    s.add(p(rrect(44.6, -2.4, 10.8, 6.4, 2)), '#3b3f4d', bevel=2.4, gloss=.5, metal=True)
    s.add(p(rrect(45, 28, 10, 7.4, 1.8)), '#1a8d9a', bevel=2, gloss=.3)
    blade = [(34, 71, 1), (66, 71, 1), (67.6, 88), (65.5, 98), (57, 107), (46, 108.5), (36, 103), (32.4, 88)]
    s.add(p(smooth(blade)), '#6c7079', bevel=5, gloss=.6, metal=True)
    s.add(p(smooth([(36.4, 97), (43, 100.5), (48, 98.6), (53, 102), (57.4, 98), (61, 91.5), (64.6, 90), (64.3, 97), (56.6, 105.4), (46.4, 106.8), (38, 102.6)])), '#d8ab66', bevel=1.6, gloss=.05, grain=30, cast=.15)
    s.add(p(smooth([(57.4, 105.6, 1), (59.4, 98.6), (66.6, 94.4, 1), (67.4, 99.6), (62.8, 105)])), '#a9adb4', bevel=2.4, gloss=.7, metal=True)
    s.add(p([(44.4, 53), (55.6, 53), (55.6, 72), (51.8, 91), (48.2, 91), (44.4, 72)]), '#3b3f4d', bevel=3, gloss=.55, metal=True)
    for x in (33.6, 57): s.add(p(rrect(x, 67.6, 9.4, 5, 1.6)), '#3b3f4d', bevel=1.8, gloss=.5, metal=True)
    for y in (57.5, 65): s.add(p(ell(50, y, 1.7, 1.7)), '#e0a83a', bevel=1, cast=.2)
    return s


def fish(back, belly, tall=1.0, long=1.0, fork=1.0, stripes=None):
    """On its side, nose to the upper left. tall and long: the shape of the body."""
    s = Sheet(pad=6); p = lambda q: turn((np.asarray(q, float) - 50) * (long, tall) + 50, 28, 50, 50)
    s.add(p(smooth([(80, 50, 1), (100, 50 - 21 * fork, 1), (96, 50), (100, 50 + 21 * fork, 1)])), back, bevel=3, gloss=.3)
    s.add(p(smooth([(36, 33), (48, 20), (66, 27, 1), (70, 38)])), back, bevel=2.6, gloss=.25); s.add(p(smooth([(46, 66), (52, 79, 1), (62, 66)])), back, bevel=2.4, gloss=.25)
    body = s.add(p(smooth([(4, 51), (18, 38), (42, 31), (66, 38), (85, 48), (85, 52), (66, 62), (42, 69), (18, 63)])), back, bevel=13, gloss=.75, tex=.05)
    s.add(p(smooth([(4, 53), (24, 55), (52, 55), (84, 51), (66, 61), (42, 68), (18, 62)])), belly, bevel=6, gloss=.5, cast=0, edge=0, clip=body, alpha=.9)
    if stripes: s.add(stroke=[p([(x, 33), (x + 5, 47)]) for x in range(36, 76, 7)], width=2.2, color=stripes, bevel=.6, cast=0, edge=0, clip=body, tex=0)
    s.add(stroke=[p(smooth([(25, 38), (30, 50), (25, 62)], closed=False))], width=1.8, color=INK, bevel=.6, cast=0, edge=0, clip=body, alpha=.55, tex=0)
    s.add(p(smooth([(33, 51), (47, 53, 1), (42, 61), (34, 58)])), back, bevel=2, gloss=.3); e = p([(15, 47)])[0]; s.add(ell(e[0], e[1], 4.2), '#f3ead2', bevel=2, gloss=.6, cast=.2); s.add(ell(e[0], e[1], 2.2), '#17151c', bevel=1, gloss=.9, cast=0)
    return s


def shells(draw):
    s = Sheet()
    for q in draw: q(s)
    return s


def oyster(s, cx, cy, a, k, open_=False):
    p = lambda q: turn((np.asarray(q, float) - 50) * k + (cx, cy), a, cx, cy); edge = [(50, 18), (66, 24), (72, 33), (84, 46), (79, 62), (82, 73), (66, 85), (52, 82), (36, 88), (24, 74), (19, 58), (26, 44), (28, 30), (40, 25)]
    m = s.add(p(smooth(edge)), '#8b8478', bevel=8, gloss=.15, tex=.16)
    if open_: i = s.add(p(smooth([(50, 28), (68, 38), (74, 55), (64, 74), (48, 76), (32, 70), (28, 52), (36, 34)])), '#e9e4d8', bevel=4, inset=True, gloss=.8, cast=0); s.add(p(smooth([(48, 42), (63, 48), (62, 64), (48, 69), (37, 60), (38, 47)])), '#b9b39c', bevel=7, gloss=.95, clip=i); return
    s.add(stroke=[p(smooth([(50 - r, 24 + r * .4), (50 - r * 1.1, 56), (50, 44 + r * 1.35), (50 + r * 1.1, 56), (50 + r, 24 + r * .4)], closed=False)) for r in (9, 17, 25)], width=2, color='#544f49', bevel=.8, cast=0, edge=0, clip=m, tex=0, alpha=.8)


def oysters(): return shells([lambda s: oyster(s, 34, 36, -30, .62), lambda s: oyster(s, 69, 40, 28, .62), lambda s: oyster(s, 50, 67, 8, .74, True)])


def mussel(s, cx, cy, a, k):
    p = lambda q: turn((np.asarray(q, float) - 50) * k + (cx, cy), a, cx, cy); m = s.add(p(smooth([(50, 2, 1), (66, 22), (73, 56), (66, 86), (50, 97), (34, 88), (30, 58), (38, 22)])), '#2c3a66', bevel=15, gloss=.9, tex=.05)
    s.add(stroke=[p(smooth([(50 - r, 20 + r), (50 - r * 1.2, 60), (50, 62 + r * 1.6), (50 + r * 1.2, 60), (50 + r, 20 + r)], closed=False)) for r in (7, 13)], width=1.7, color='#6d7fb5', bevel=.6, cast=0, edge=0, clip=m, tex=0, alpha=.7)


def mussels(): return shells([lambda s: mussel(s, 27, 51, -34, .72), lambda s: mussel(s, 73, 51, 34, .72), lambda s: mussel(s, 50, 54, 2, .84)])


def crab():
    s = Sheet(pad=5); c = '#c2603a'
    for m in (1, -1):
        f = lambda q: np.stack([50 + m * (np.asarray(q, float)[:, 0] - 50), np.asarray(q, float)[:, 1]], 1)
        for k, (x, y) in enumerate(((94, 58), (95, 72), (86, 85))): s.add(stroke=f(smooth([(66, 58 + k * 5), ((66 + x) / 2 + 4, y - 14 + k * 3), (x, y)], closed=False)), width=5.6 - k * .5, color='#a94f30', bevel=2.4, gloss=.3)
        s.add(stroke=f(smooth([(68, 50), (84, 44), (82, 30)], closed=False)), width=8, color='#a94f30', bevel=3.6, gloss=.3)
        s.add(f(smooth([(74, 32), (72, 18), (80, 7, 1), (80, 18, 1), (86, 6, 1), (94, 18), (90, 31), (82, 36)])), '#d4714a', bevel=6, gloss=.45)
        s.add(stroke=f([(57, 44), (59, 33)]), width=3, color='#a94f30', bevel=1.4); s.add(ell(50 + m * 9.4, 32, 3.8), '#17151c', bevel=3, gloss=.95)
    s.add(smooth([(50, 40), (68, 42), (80, 55), (73, 71), (59, 78), (41, 78), (27, 71), (20, 55), (32, 42)]), c, bevel=15, gloss=.5, tex=.08)
    for x, y in ((40, 53), (60, 53), (50, 60)): s.add(ell(x, y, 2.6, 2), '#e59a6c', bevel=1, cast=0, gloss=.3)
    return s


def branch():
    s = Sheet(pad=6); p = lambda q: turn(q, 48, 50, 50)
    s.add(p(smooth([(50, 40), (61, 27), (70, 20), (71, 24), (63, 33), (54, 48)])), '#8a6038', bevel=2.6, grain=70, gloss=.1); s.add(p(smooth([(45.5, -12, 1), (52, -13, 1), (54, 25), (55, 70), (54, 112, 1), (44, 113, 1), (45, 66), (43.6, 24)])), '#8a6038', bevel=4.4, grain=92, gloss=.12)
    s.add(p(ell(49, 112, 5, 2.4)), '#d8b684', bevel=1, cast=0); s.add(p(ell(49, 58, 2, 3.2)), '#5a3c20', bevel=1, cast=0, inset=True); return s


def pole():
    s = Sheet(pad=6); p = lambda q: turn(q, 46, 50, 50)
    s.add(p(smooth([(48.6, -18, 1), (51.4, -18, 1), (54, 50), (55, 112, 1), (45, 112, 1), (46, 50)])), '#a97443', bevel=3.6, grain=92, gloss=.2)
    for y in (2, 40, 78, 83, 88): rope_line(s, p([(44.8, y), (55.2, y + 1)]), 3.4)
    s.add(stroke=p(smooth([(50, -16), (70, 14), (74, 46), (70, 66)], closed=False)), width=1.5, color='#f0e6cc', bevel=.6, cast=.3, edge=.3); a = p([(70, 66)])[0]
    s.add(stroke=smooth([a, a + (0, 9), a + (-5, 13), a + (-9, 8), a + (-8, 4)], closed=False), width=2.6, color='#aeb7c0', bevel=1.2, gloss=.9); return s


def hooks():
    s = Sheet()
    s.add(rrect(18, 17, 42, 9, 3), '#b27a43', bevel=3, gloss=.2); s.add(rrect(18, 63, 42, 9, 3), '#b27a43', bevel=3, gloss=.2); s.add(rrect(22, 24, 34, 42, 3), '#e2cfa2', bevel=10, gloss=.12)
    s.add(stroke=[[(22, y), (56, y + 3)] for y in range(27, 63, 5)], width=1.2, color='#9d8250', bevel=.4, cast=0, edge=0, tex=0); s.add(stroke=smooth([(56, 46), (68, 40), (76, 24)], closed=False), width=1.8, color='#e2cfa2', bevel=.8)
    for x, y, k in ((76, 24, 1.15), (62, 58, .95)):
        s.add(stroke=smooth([(x, y), (x + 1, y + 24 * k), (x - 5 * k, y + 34 * k), (x - 15 * k, y + 31 * k), (x - 17 * k, y + 21 * k)], closed=False), width=4, color='#aeb7c0', bevel=2, gloss=.95); s.add([(x - 20.5 * k, y + 24 * k), (x - 17 * k, y + 13 * k), (x - 12 * k, y + 25 * k)], '#aeb7c0', bevel=1.4, gloss=.9); s.add(ell(x, y, 4), '#aeb7c0', bevel=1.4, hole=ell(x, y, 1.8), gloss=.9)
    return s


def charcoal():
    s = Sheet(pad=6)
    for a, x, y, c in ((38, 40, 56, '#34302f'), (58, 58, 58, '#2b2827'), (22, 52, 42, '#3b3735')):
        p = lambda q: turn(q, a, x, y); m = s.add(p(smooth([(x - 6, y - 40), (x + 1, y - 42), (x + 7, y - 38), (x + 8, y), (x + 6, y + 38), (x, y + 41), (x - 7, y + 38), (x - 8, y - 2)])), c, bevel=6, gloss=.35, tex=.2)
        s.add(stroke=[p([(x - 7, y + d), (x + 6, y + d + 4)]) for d in (-24, -8, 11, 25)], width=1.6, color='#141212', bevel=.5, cast=0, edge=0, clip=m, tex=0, alpha=.8); s.add(p(ell(x, y - 38, 5.5, 3)), '#6b645e', bevel=1.2, cast=0)
    return s


def bark():
    s = Sheet(pad=6); m = s.add(smooth([(12, 30), (24, 22), (40, 26), (58, 21), (77, 25), (90, 32), (86, 50), (91, 70), (76, 78), (57, 74), (41, 79), (23, 75), (9, 68), (14, 49)]), '#c89a66', bevel=6, grain=4, gloss=.1, tex=.12)
    s.add(stroke=[smooth([(16, y), (38, y + 3), (62, y - 2), (86, y + 2)], closed=False) for y in (35, 45, 56, 66)], width=1.5, color='#8a5f38', bevel=.4, cast=0, edge=0, clip=m, tex=0, alpha=.7)
    s.add(smooth([(12, 30), (20, 24), (25, 36), (22, 50), (25, 64), (21, 75), (9, 68), (14, 49)]), '#7d6148', bevel=5, gloss=.1, tex=.2); s.add(smooth([(90, 32), (81, 26), (77, 38), (80, 52), (76, 66), (80, 77), (91, 70), (86, 50)]), '#7d6148', bevel=5, gloss=.1, tex=.2); return s


def chart():
    s = Sheet(pad=6); INK = '#2a2523'; m = s.add(smooth([(12, 18), (36, 22), (62, 17), (88, 21), (85, 48), (89, 80), (63, 84), (38, 79), (11, 83), (15, 50)]), CLOTH, bevel=5, gloss=.08, tex=.1)
    s.add(stroke=smooth([(30, 38), (42, 32), (50, 44), (58, 32), (72, 36), (76, 52), (68, 66), (50, 70), (32, 65), (25, 51)]), width=3.2, color=INK, bevel=.6, cast=0, edge=0, clip=m, tex=.3)
    s.add(stroke=[[(56, 47), (53, 53)], [(61, 46), (61, 53)], [(66, 48), (69, 54)], [(33, 60), (37, 57)], [(41, 56), (45, 54)], [(49, 53), (51, 58)], [(52, 62), (52, 66)]], width=2, color=INK, bevel=.4, cast=0, edge=0, clip=m, tex=.2); return s


# ------------------------------------------------------------ made by hand: what can be carried, and what stands on the raft

GREEN = ['#4d6a2c', '#5f7f36', '#739345']


def vine():
    s = Sheet()
    for i, (y, r) in enumerate(((68, 36), (57, 35), (47, 33))): rope_line(s, ell(50, y, r, r * .47, n=200), 9, GREEN[i], twist=11)
    for x, y, a, k in ((18, 60, 200, 1.), (80, 72, 30, 1.1), (30, 82, 150, .9), (66, 36, -60, 1.), (88, 50, -10, .85), (44, 32, -110, .8)):
        q = turn(np.asarray(smooth([(0, 0, 1), (9 * k, -7 * k), (21 * k, 0, 1), (9 * k, 7 * k)])) + (x, y), a, x, y); s.add(q, '#86a84c', bevel=2.4, gloss=.12)
        s.add(stroke=[turn([(x + 2, y), (x + 17 * k, y)], a, x, y)], width=1.1, color='#4d6a2c', bevel=.4, cast=0, edge=0)
    return s


def spear():
    s = Sheet(pad=6); p = lambda q: turn(q, 46, 50, 50)
    s.add(p(smooth([(46.6, 4, 1), (53.4, 4, 1), (54.4, 60), (54, 112, 1), (46, 112, 1), (45.6, 60)])), '#8d6239', bevel=3.4, grain=92, gloss=.12)
    s.add(p([(50, -20), (54.6, 6), (53.8, 14), (46.2, 14), (45.4, 6)]), '#e0c08c', bevel=2.6, gloss=.16)
    s.add(stroke=[p([(50, -14), (50.6, 12)])], width=1.2, color='#a8834e', bevel=.4, cast=0, edge=0)
    for y in (62, 67, 72): rope_line(s, p([(44.6, y), (55.4, y + 1)]), 4)
    return s


def torch():
    s = Sheet(pad=4); p = lambda q: turn(q, 24, 50, 60)
    s.add(p(smooth([(46.5, 44, 1), (53.5, 44, 1), (53, 104, 1), (47, 104, 1)])), '#8d6239', bevel=3.2, grain=92, gloss=.12)
    up = lambda q: np.asarray(q) + (-6, 3)
    s.add(up(smooth([(63, 2), (72, 18), (82, 25), (82, 42), (68, 50), (54, 44), (50, 30), (58, 20)])), '#e8772a', bevel=7, gloss=.1, shade=.3); s.add(up(smooth([(65, 14), (71, 26), (76, 33), (74, 43), (65, 46), (57, 40), (58, 30)])), '#ffd163', bevel=5, cast=0, edge=0, shade=.2)
    s.add(p(smooth([(41, 34), (59, 34), (60, 46), (57, 58), (43, 58), (40, 46)])), '#d9c59b', bevel=5, gloss=.06)
    for y in (40, 46, 52): s.add(stroke=[p([(40.5, y + 2), (59.5, y - 2)])], width=1.6, color='#8d7650', bevel=.5, cast=0, edge=0)
    return s


def rain_catcher():
    s = Sheet(); s.add(stroke=[[(27, 66), (14, 26)], [(73, 66), (86, 26)]], width=4.4, color='#8d6239', bevel=2)
    barrel(s, 50, 54, 95, 20, 4, staves=5)
    s.add(smooth([(6, 26, 1), (50, 18), (94, 26, 1), (72, 44), (60, 60, 1), (40, 60, 1), (28, 44)]), '#eadbb8', bevel=9, gloss=.08, tex=.07); s.add(smooth([(13, 28, 1), (50, 22), (87, 28, 1), (62, 40), (50, 43), (38, 40)]), '#c9b68c', bevel=4, inset=True, cast=0, edge=.3)
    s.add(ell(50, 36, 14, 4.4), '#5f97a6', bevel=1.6, cast=0, edge=.3, gloss=.8)
    for x, y in ((30, 2), (52, -2), (70, 4)): s.add(smooth([(x, y, 1), (x + 3.6, y + 9), (x, y + 13), (x - 3.6, y + 9)]), '#7fb4c4', bevel=2, gloss=.9)
    return s


def raft_float():
    s = Sheet(); s.add(rrect(50, 22, 50, 12, 3), '#c08a50', bevel=3, grain=3, gloss=.16); s.add(rrect(46, 36, 54, 12, 3), '#a8743f', bevel=3, grain=3, gloss=.16)
    b = Sheet(); s.add(ell(36, 62, 34, 25), '#a4683a', bevel=12, grain=3, gloss=.2); s.add(stroke=[smooth([(16, 42), (11, 62), (16, 82)], closed=False), smooth([(56, 42), (61, 62), (56, 82)], closed=False)], width=4.6, color='#5b6169', bevel=1.8, gloss=.6)
    rope_line(s, smooth([(26, 88), (21, 62), (28, 36), (58, 24)], closed=False), 6); rope_line(s, smooth([(46, 88), (51, 62), (48, 38), (74, 24)], closed=False), 6)
    s.add(smooth([(-2, 78), (14, 73), (30, 79), (48, 73), (66, 79), (84, 73), (102, 78), (102, 98, 1), (-2, 98, 1)]), '#4c8796', bevel=4, gloss=.6, alpha=.92); return s


def raft_sail():
    s = Sheet(); s.add(stroke=[[(48, 2), (48, 96)]], width=5, color='#a97443', bevel=2.4, grain=90, gloss=.2); s.add(smooth([(43, 78), (53, 78), (54, 96), (48, 100), (42, 96)]), '#b98350', bevel=2.4, gloss=.2)
    s.add(smooth([(14, 14, 1), (82, 14, 1), (93, 40), (84, 68, 1), (50, 74), (12, 68, 1), (22, 40)]), '#eadbb8', bevel=14, gloss=.08, tex=.07); s.add(stroke=[smooth([(37, 15), (45, 40), (37, 71)], closed=False), smooth([(60, 15), (69, 40), (61, 72)], closed=False)], width=1.1, color='#a8926a', bevel=.4, cast=0, edge=0)
    s.add(stroke=[[(9, 13), (87, 13)]], width=4.6, color='#8d6239', bevel=2); rope_line(s, [(13, 68), (4, 96)], 3); rope_line(s, [(84, 68), (94, 96)], 3); return s


def shark_lure():
    f = fish('#8fa3b4', '#dfe6ea', .74); rope_line(f, smooth([(4, 4), (18, 10), (30, 26), (26, 44)], closed=False), 6); return f


def tarred_patch():
    s = plank(); s.add(smooth([(26, 34, 1), (70, 26, 1), (78, 62, 1), (34, 74, 1)]), '#3b342f', bevel=4, gloss=.55, tex=.1); s.add(smooth([(33, 40, 1), (65, 34, 1), (71, 57, 1), (39, 66, 1)]), '#57504a', bevel=3, gloss=.4, tex=.08)
    for x, y in ((30, 38), (68, 31), (73, 59), (38, 69)): s.add(ell(x, y, 2.6, 2.6), '#aeb7c0', bevel=1.2, gloss=.9)
    return s


def campfire():
    s = Sheet()
    s.add(smooth([(50, 0), (62, 20), (77, 34), (76, 60), (60, 74), (38, 74), (24, 60), (25, 40), (36, 28), (40, 38), (46, 24)]), '#e8772a', bevel=10, gloss=.1, shade=.3); s.add(smooth([(51, 26), (59, 42), (66, 52), (61, 68), (50, 72), (38, 66), (37, 52), (44, 46)]), '#ffd163', bevel=7, cast=0, edge=0, shade=.2)
    for a, b in (((10, 72), (88, 90)), ((90, 70), (12, 92))): s.add(stroke=[[a, b]], width=12, color='#8b6a49', bevel=5, grain=4, gloss=.06)
    return s


# ---------- only in the notebook: the raft's logs, seen from above, and what is done to them
def log_(s, y, h=17, x0=4, x1=96, color='#b8956a', p=lambda q: q, dark=False):
    """One log lying across, its sawn end at the left."""
    c = '#6d5a43' if dark else color; m = s.add(p(smooth([(x0 + 4, y - h / 2, 1), (x1 - 3, y - h / 2, 1), (x1, y), (x1 - 3, y + h / 2, 1), (x0 + 4, y + h / 2, 1)])), c, bevel=h * .42, grain=3, gloss=.08)
    s.add(stroke=[p([(x0 + 16, y - 2), (x0 + 38, y - 3), (x0 + 60, y - 1)]), p([(x0 + 34, y + 4), (x0 + 74, y + 3)])], width=1.2, color='#5d452c', bevel=.5, cast=0, edge=0, clip=m)
    s.add(p(ell(x0 + 4, y, 4.4, h * .49)), '#e0c69a' if not dark else '#7d6a50', bevel=1.8, gloss=.05); s.add(stroke=p(ell(x0 + 4, y, 2.2, h * .25)), width=1, color='#6f5636', bevel=.4, cast=0, edge=0); return m
def turns(s, x, y, half=17, n=3, w=4.6):
    """Rope wound over the joint between two logs."""
    for k in range(n): rope_line(s, smooth([(x + (k - (n - 1) / 2) * w * 1.15 - 2, y - half), (x + (k - (n - 1) / 2) * w * 1.15 + 1.5, y), (x + (k - (n - 1) / 2) * w * 1.15 + 3, y + half)], closed=False), w)
def nails(s, at):
    for x, y in at: s.add(ell(x, y, 2.6, 2.6), '#aeb7c0', bevel=1.2, gloss=.9)
def drops(s, at):
    for x, y, k in at: s.add(smooth([(x, y, 1), (x + 3.6 * k, y + 9 * k), (x, y + 13 * k), (x - 3.6 * k, y + 9 * k)]), '#7fb4c4', bevel=2, gloss=.9)
def sea_(s, y=78): s.add(smooth([(4, y), (17, y - 5), (32, y + 1), (48, y - 5), (64, y + 1), (80, y - 5), (96, y), (90, y + 14), (50, y + 17), (10, y + 14)]), '#4c8796', bevel=4, gloss=.6, alpha=.92)
def lashing():
    s = Sheet(); log_(s, 34, 26); log_(s, 64, 26); turns(s, 52, 49, 29, 4, 6.4); s.add(ell(54, 49, 11, 9), '#d9b67d', bevel=5, gloss=.1); rope_line(s, smooth([(60, 52), (74, 56), (80, 70), (72, 84)], closed=False), 5.4); return s
def lashed_log():
    s = Sheet(); log_(s, 60, 34); s.add(turn(smooth([(20, 36), (32, 31), (80, 33), (86, 40), (78, 47), (30, 47)]), -6, 52, 40), '#d6c4a4', bevel=7, grain=4, gloss=.06); turns(s, 34, 55, 27, 3, 5); turns(s, 72, 53, 27, 3, 5); return s
def board_(planks):
    s = Sheet(); log_(s, 32, 30); log_(s, 68, 30)
    for y, c in planks: s.add(turn(rrect(16, y, 70, 17, 2), -4, 50, 50), c, bevel=2.6, grain=3, gloss=.16); nails(s, [tuple(turn(np.array([(x, y + 8.5)]), -4, 50, 50)[0]) for x in (23, 79)])
    return s
def nailed_board(): return board_([(40, '#d6b27c')])
def nailed_plank(): return board_([(28, '#d6b27c'), (52, '#c99f63')])
def tarred_seam():
    s = Sheet(); log_(s, 28, 32); log_(s, 72, 32); s.add(smooth([(10, 46), (26, 43), (44, 47), (62, 43), (80, 46), (92, 50), (80, 56), (60, 54), (48, 60), (42, 72), (37, 60), (24, 56)]), '#1b1820', bevel=5, gloss=1.0); s.add(turn(rrect(66, 4, 7, 38, 3), 28, 70, 40), '#b98044', bevel=3, grain=110, gloss=.25); s.add(turn(rrect(62, 34, 15, 11, 3), 28, 70, 40), '#2a2530', bevel=3, gloss=.8); return s
def stuffed_leak():
    s = Sheet(); log_(s, 26, 34); log_(s, 74, 34); s.add(smooth([(22, 50), (34, 38), (50, 44), (64, 36), (80, 48), (70, 58), (76, 72, 1), (60, 63), (48, 66), (36, 60), (28, 66, 1)]), '#eadbb8', bevel=8, gloss=.08, tex=.1); s.add(stroke=[smooth([(36, 46), (46, 52), (44, 60)], closed=False), smooth([(60, 43), (58, 52), (66, 58)], closed=False)], width=1.4, color='#8f784f', bevel=.5, cast=0, edge=0); drops(s, [(16, 40, .8), (88, 42, .8)]); return s
def pillow_leak():
    s = Sheet(); log_(s, 22, 32); log_(s, 80, 32); p = lambda q: (np.asarray(q, float) - 50) * (.74, .62) + (50, 50); s.add(p(smooth([(11, 27, 1), (30, 31), (50, 27), (70, 31), (89, 27, 1), (84, 52), (89, 78, 1), (70, 73), (50, 78), (30, 73), (11, 78, 1), (16, 52)])), '#f7eedb', bevel=14, gloss=.08, tex=.05)
    s.add(stroke=[p([(x, 32), (x, 72)]) for x in (30, 43, 57, 70)], width=2.2, color='#5b93b5', bevel=.6, cast=0, edge=0); drops(s, [(12, 40, .8), (90, 42, .8)]); return s
def fresh_log():
    s = Sheet(); log_(s, 16, 23, dark=True); log_(s, 85, 23, dark=True); s.add([ell(30, 13, 6, 4), ell(66, 18, 8, 4.4), ell(44, 85, 8, 4.4), ell(80, 81, 5, 3.4)], '#5f7a34', bevel=3, gloss=.05, tex=.2); log_(s, 50, 30, 0, 100, '#e3cda3'); return s
def laid_log():
    s = Sheet(); log_(s, 60, 22); log_(s, 85, 22); log_(s, 20, 22, 2, 94, '#e3cda3', lambda q: turn(q, -7, 50, 20)); s.add(stroke=[smooth([(50, 34), (51, 45)], closed=False)], width=3.4, color='#4a3322', bevel=1, cast=0); s.add([(44, 40), (57, 40), (50.6, 49)], '#4a3322', bevel=1, cast=0); return s
def tied_logs():
    s = Sheet(); [log_(s, y, 25) for y in (21, 50, 79)]
    for x in (28, 76): turns(s, x, 35.5, 18, 3, 5); turns(s, x, 64.5, 18, 3, 5)
    return s
def bailing():
    s = Sheet(); p = lambda q: turn((np.asarray(q, float) - 50) * .62 + (64, 34), -62, 64, 34); s.add(p(smooth([(12, 42, 1), (9, 62), (24, 87), (50, 91), (76, 87), (91, 62), (88, 42, 1)])), '#4a515c', bevel=14, gloss=.5, tex=.1); s.add(p(ell(50, 41, 40, 11)), '#6d757f', bevel=3, gloss=.6)
    s.add(smooth([(44, 26), (30, 24), (17, 36), (10, 56), (8, 74, 1), (20, 72, 1), (24, 56), (32, 46), (44, 46)]), '#7fb4c4', bevel=6, gloss=.9); drops(s, [(34, 56, .9), (4, 44, .8), (40, 4, .7)]); sea_(s, 80); return s
def bailing_hands():
    s = Sheet()
    for k in (-1, 1):
        q = lambda a: (np.asarray(a, float) - (50, 0)) * (k, 1) + (50, 0)
        for x0, y0, x1, y1 in ((24, 42, 47, 56), (20, 50, 46, 63), (22, 59, 46, 69)): s.add(stroke=q([(x0, y0), (x1, y1)]), width=9, color=SKIN, bevel=4.4, gloss=.2, tex=.02)
        s.add(q(smooth([(11, 46), (20, 37), (31, 46), (42, 62), (44, 74), (29, 74), (15, 63)])), SKIN, bevel=8, gloss=.15, tex=.02); s.add(q(turn(rrect(5, 41, 9, 21, 3), -28, 9, 51)), '#f7eedb', bevel=4, tex=.05)
    s.add(smooth([(26, 40), (38, 36), (50, 39), (62, 36), (74, 40), (64, 54), (50, 60), (36, 54)]), '#7fb4c4', bevel=6, gloss=.9); drops(s, [(38, 14, .9), (56, 6, 1.), (66, 20, .7), (46, 76, .9), (56, 82, .7)]); return s
MENDS = dict(lashing=lashing, lashed_log=lashed_log, nailed_board=nailed_board, nailed_plank=nailed_plank, tarred_seam=tarred_seam, stuffed_leak=stuffed_leak, pillow_leak=pillow_leak, fresh_log=fresh_log, laid_log=laid_log, tied_logs=tied_logs, bailing=bailing, bailing_hands=bailing_hands)


ABOARD = dict(shovel=shovel, driftwood=driftwood, plank=plank, crate=crate)
LATER = dict(shovel=shovel, driftwood=driftwood, oysters=oysters, mussels=mussels, crab=crab, hooks=hooks, branch=branch, pole=pole, vine=vine, spear=spear, torch=torch, rain_catcher=rain_catcher, float=raft_float, blanket_sail=raft_sail, shark_lure=shark_lure, tarred_patch=tarred_patch, fire=campfire, charcoal=charcoal, bark=bark, map=chart,
             fish_silver=lambda: fish('#8fa3b4', '#dfe6ea', .74), fish_snapper=lambda: fish('#c2453a', '#eeb39c', 1.04, .93), fish_tunny=lambda: fish('#2d4668', '#c9d3da', .86, .97, 1.15, '#1a2a44'))
KINDS = dict(tools='hammer', weapons='cutlass', keepsakes='portrait', food='hardtack', building='driftwood')


def sign(n, w=160):
    """A kind's own sign: the shape of one of its things in plain cream, so it isn't taken for the thing itself."""
    from PIL import Image
    from scipy import ndimage as ndi
    a = np.asarray({**ICONS, **ABOARD}[n]().outline(2.0).image(), float); lum = a[..., :3].mean(-1) / 255; solid = ndi.gaussian_filter(a[..., 3] / 255 * (lum > .16), .8)
    v = np.clip((lum - .12) / .5, 0, 1) * .42 + .58; o = np.dstack([np.array((255, 233, 189))[None, None] * v[..., None], np.clip(solid, 0, 1) * 255]); im = Image.fromarray(o.clip(0, 255).astype('uint8'), 'RGBA')
    p = np.asarray(im, np.float32); q = [np.asarray(Image.fromarray(c).resize((w, w), Image.LANCZOS)) for c in (*(p[..., i] * p[..., 3] / 255 for i in range(3)), p[..., 3])]; al = np.clip(q[3], 0, 255)
    return Image.fromarray(np.dstack([*(np.clip(c * 255 / np.maximum(al, 1), 0, 255) for c in q[:3]), al]).astype('uint8'), 'RGBA')


# ---------- the emotes: the captain's own hands, boots and hat
COAT = '#e6a226'; CUFF = '#f7eedb'; NAVY = '#2c4f86'


def fist(s, p, fingers, thumb=None, w=11.5, palm=((33, 52), (40, 45), (60, 45), (68, 53), (66, 70), (58, 78), (42, 78), (34, 70)), skin=SKIN):
    """A hand: fingers as (x0, y0, x1, y1), a thumb the same, p puts it where it goes."""
    for x0, y0, x1, y1 in fingers: s.add(stroke=p(np.array([(x0, y0), (x1, y1)], float)), width=w, color=skin, bevel=w * .5, gloss=.2, tex=.02)
    s.add(p(smooth(list(palm))), skin, bevel=9, gloss=.15, tex=.02)
    if thumb: s.add(stroke=p(smooth(thumb, closed=False)), width=w + 1, color=skin, bevel=w * .5, gloss=.2, tex=.02, cast=.4)


def sleeve(s, p, y=76, w=30):
    s.add(p(rrect(50 - w / 2, y + 6, w, 14, 4)), COAT, bevel=7, gloss=.1, tex=.06); s.add(p(rrect(50 - w / 2 - 3, y, w + 6, 10, 4)), CUFF, bevel=3.4, gloss=.1, tex=.05)


def dashes(s, lines, w=4.2, color='#ffbf3f'): s.add(stroke=[np.asarray(q, float) for q in lines], width=w, color=color, bevel=w * .45, tex=0, gloss=.2)


OPEN = ((39, 52, 33, 27), (47.5, 48, 45, 18), (56, 48, 57.5, 19), (64, 53, 69, 29))


def emote_wave():
    s = Sheet(160); p = lambda q: turn(q, 14, 50, 62) + (0, -3); sleeve(s, p); fist(s, p, OPEN, [(38, 72), (26, 64), (19, 53)])
    dashes(s, [smooth([(9, 20), (5, 30), (6, 41)], closed=False), smooth([(90, 22), (95, 32), (95, 43)], closed=False), smooth([(82, 14), (84, 17), (86, 20)], closed=False)]); return s


def face(s):
    s.add(smooth([(17, 40), (13, 66), (18, 88, 1), (34, 92), (66, 92), (82, 88, 1), (87, 66), (83, 40)]), '#5a2c1c', bevel=7, gloss=.3)
    s.add(smooth([(24, 36), (20, 58), (28, 80), (50, 93), (72, 80), (80, 58), (76, 36)]), '#eda371', bevel=20, gloss=.12, tex=.03)


def hat(s, p=lambda q: q, dy=0):
    s.add(p(smooth([(8, 36 + dy, 1), (16, 16 + dy), (34, 13 + dy), (50, 3 + dy), (66, 13 + dy), (84, 16 + dy), (92, 36 + dy, 1), (70, 31 + dy), (50, 29 + dy), (30, 31 + dy)])), NAVY, bevel=8, gloss=.2, tex=.06)
    s.add(stroke=p(smooth([(10, 34 + dy), (30, 29 + dy), (50, 27 + dy), (70, 29 + dy), (90, 34 + dy)], closed=False)), width=4, color='#d39a3a', bevel=2, gloss=.5)


def boot(s, p):
    s.add(p(smooth([(38, 20, 1), (62, 20, 1), (61, 52), (66, 60), (84, 66), (88, 76, 1), (40, 76, 1), (37, 50)])), '#7a4527', bevel=8, gloss=.4, tex=.08)
    s.add(p(rrect(36, 75, 53, 6.5, 2)), '#3b2116', bevel=2.4, gloss=.3); s.add(p(rrect(37, 80, 15, 7, 1.5)), '#3b2116', bevel=2.4, gloss=.3)
    s.add(p(rrect(34, 14, 32, 12, 4)), '#97592f', bevel=4, gloss=.35); s.add(p(rrect(56, 55, 11, 10, 2)), BRASS, bevel=2.4, hole=p(rrect(59, 58, 5, 4, 1)), metal=True)


def emote_jig():
    s = Sheet(160); K = lambda q, k, dx, dy: (np.asarray(q, float)[:, :2] - 50) * k + (dx, dy)
    boot(s, lambda q: K(turn(q, 20, 50, 50), .74, 28, 60)); boot(s, lambda q: K(turn(q, -26, 50, 50), .74, 64, 39))
    dashes(s, [[(56, 80), (52, 90)], [(70, 80), (71, 91)], [(83, 76), (90, 85)], [(8, 26), (12, 34)], [(20, 18), (22, 27)]]); return s


def note(s, x, y, k, c):
    s.add(stroke=np.array([(x + 5 * k, y), (x + 5 * k, y - 26 * k)]), width=4 * k, color=c, bevel=2 * k, tex=0); s.add(turn(ell(x, y, 7 * k, 5.4 * k), -20, x, y), c, bevel=4 * k, gloss=.4, tex=0)
    s.add(smooth([(x + 3.4 * k, y - 28 * k, 1), (x + 14 * k, y - 21 * k), (x + 15 * k, y - 11 * k, 1), (x + 11 * k, y - 16 * k), (x + 3.4 * k, y - 18 * k, 1)]), c, bevel=2.6 * k, tex=0)


def emote_smooth():
    s = Sheet(160); face(s)
    s.add([smooth([(23, 48, 1), (47, 48, 1), (46, 60), (36, 65), (25, 60)]), smooth([(53, 48, 1), (77, 48, 1), (75, 60), (64, 65), (54, 60)])], '#1c1626', bevel=4, gloss=1, tex=0); s.add(stroke=np.array([(20, 48.6), (80, 48.6)]), width=4, color='#1c1626', bevel=2, tex=0)
    s.add(stroke=[np.array([(29, 58), (36, 51)]), np.array([(59, 58), (66, 51)])], width=2.4, color='#8fc2f5', bevel=1, cast=0, edge=0, tex=0)
    dashes(s, [smooth([(38, 76), (50, 79), (62, 72)], closed=False)], 4.4, '#7c1f22'); hat(s, dy=5); note(s, 10, 88, .8, '#5fd3cf'); note(s, 84, 92, .62, '#ffbf3f'); return s


def emote_clap():
    s = Sheet(160)
    q1 = lambda q: turn((np.asarray(q, float)[:, :2] - (50, 62)) * (.8, .8) + (39, 58), 34, 39, 58); q2 = lambda q: turn((np.asarray(q, float)[:, :2] - (50, 62)) * (-.8, .8) + (61, 62), -22, 61, 62)
    s.add(q2(rrect(36, 80, 28, 19, 4)), COAT, bevel=6, gloss=.1, tex=.06); s.add(q2(rrect(33, 75, 34, 10, 4)), CUFF, bevel=3, gloss=.1); fist(s, q2, [(41, 52, 39, 24), (49, 50, 49, 19), (57, 51, 59, 22), (64, 54, 68, 31)], None, 9.4)
    s.add(q1(rrect(36, 80, 28, 17, 4)), COAT, bevel=6, gloss=.1, tex=.06); s.add(q1(rrect(33, 75, 34, 10, 4)), CUFF, bevel=3, gloss=.1); fist(s, q1, [(41, 52, 40, 24), (49, 50, 49, 19), (57, 51, 58, 22), (64, 54, 66, 30)], [(60, 72), (71, 66), (74, 55)], 9.4)
    dashes(s, [[(34, 12), (30, 4)], [(50, 9), (50, 1)], [(17, 20), (10, 15)]]); return s


EMOTES = dict(wave=emote_wave, jig=emote_jig, clap=emote_clap, smooth=emote_smooth)


if __name__ == '__main__':
    import sys
    ALL = {**ICONS, **ABOARD, **CREW, **EMOTES}; names = sys.argv[2:] or list(ALL); ims = []
    for n in names: ims.append(ALL[n]().outline(2.0).image()); print(n)
    W = 6; o = Image.new('RGB', (W * 256, 256 * ((len(ims) + W - 1) // W)), (70, 104, 118))
    for i, im in enumerate(ims): o.paste(im, (i % W * 256, i // W * 256), im)
    o.save(sys.argv[1])
