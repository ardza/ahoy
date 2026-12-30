#!/usr/bin/env python3
"""Paints every UI sprite, packs them into Assets/Resources/UI/atlas.png and writes Assets/Scripts/UI/UiAtlas.cs.

    PYTHONPATH=tools/ui python3 tools/ui/sprites.py [--only name,name] [--cache DIR]
    PYTHONPATH=tools/ui python3 tools/ui/sprites.py --second     only the second sheet, where new pictures go
Needs numpy, scipy, pillow, fonttools."""
import os, sys, math
import numpy as np
from PIL import Image, ImageFont, ImageDraw
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import DecomposingRecordingPen
from relief import *
from icons import ICONS, CREW, EMOTES, BRASS, LATER, KINDS, sign, rope_line, head_wren

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
FONTS = ROOT + '/Assets/Resources/UI/Fonts/'
CREAM = '#ffe9bd'; AMBER = '#ffbf3f'; NIGHT = '#1c1626'; TEAL = '#1a7f8c'

# ---------- glyph outlines
_f = {}


def glyph(ch, font='LilitaOne.ttf'):
    """Outline of a letter as polygons in units of 1 = cap height, y down, plus its advance."""
    if font not in _f: _f[font] = TTFont(FONTS + font)
    f = _f[font]; gs = f.getGlyphSet(); n = f.getBestCmap()[ord(ch)]; pen = DecomposingRecordingPen(gs); gs[n].draw(pen)
    cap = f['OS/2'].sCapHeight or 700; polys, cur = [], []
    for op, a in pen.value:
        if op == 'moveTo': cur = [a[0]]
        elif op == 'lineTo': cur.append(a[0])
        elif op == 'qCurveTo':
            pts = list(a)
            if pts[-1] is None:   # a contour with no on-curve point: start half way between two handles
                pts = pts[:-1]; m = ((pts[-1][0] + pts[0][0]) / 2, (pts[-1][1] + pts[0][1]) / 2); cur = [m]; pts.append(m)
            for i in range(len(pts) - 1):
                p0 = cur[-1]; c = pts[i]; e = pts[-1] if i == len(pts) - 2 else ((pts[i][0] + pts[i + 1][0]) / 2, (pts[i][1] + pts[i + 1][1]) / 2)
                cur += [((1 - t) ** 2 * p0[0] + 2 * t * (1 - t) * c[0] + t * t * e[0], (1 - t) ** 2 * p0[1] + 2 * t * (1 - t) * c[1] + t * t * e[1]) for t in np.linspace(.1, 1, 10)]
        elif op == 'curveTo':
            p0 = cur[-1]; c1, c2, e = a
            cur += [tuple((1 - t) ** 3 * p0[k] + 3 * t * (1 - t) ** 2 * c1[k] + 3 * t * t * (1 - t) * c2[k] + t ** 3 * e[k] for k in (0, 1)) for t in np.linspace(.08, 1, 12)]
        elif op in ('closePath', 'endPath'): polys.append(np.array(cur, float) / cap * [1, -1])
    area = [0.5 * np.sum(p[:, 0] * np.roll(p[:, 1], -1) - p[:, 1] * np.roll(p[:, 0], -1)) for p in polys]
    big = np.sign(area[int(np.argmax(np.abs(area)))])
    return [p for p, a in zip(polys, area) if a * big > 0], [p for p, a in zip(polys, area) if a * big < 0], gs[n].width / cap


def letters(s, text, cx, base, size, color, bevel=2, font='Nunito-ExtraBold.ttf', track=0, **kw):
    gl = [glyph(c, font) for c in text]; W = sum(g[2] for g in gl) * size + track * (len(gl) - 1); x = cx - W / 2
    for o, h, adv in gl:
        if o: s.add([p * size + (x, base) for p in o], color, hole=[p * size + (x, base) for p in h] or None, bevel=bevel, **kw)
        x += adv * size + track


rng_ = np.random.default_rng
FLAT = dict(flat=True, cast=0, edge=0, tex=0)


# ---------- widgets. Every function returns a finished Sheet or image.
def digit(ch):
    s = Sheet(128, 160, units=100); o, h, adv = glyph(ch); k = 92
    al = np.concatenate(o); dx = 50 - (al[:, 0].min() + al[:, 0].max()) / 2 * k; base = 62.5 + 46
    m = [p * k + (dx, base) for p in o]; hh = [p * k + (dx, base) for p in h] or None
    s.add(m, '#fbe0a8', hole=hh, bevel=8, gloss=.35, tex=.035)
    s.outline(5.5).drop(1.2, 3.2, 2, .5); return s


def rim(s, face='#241d30', shade=.5, r=48):
    """The plain round frame everything round sits in: night-dark with one cream line, like the button badges."""
    s.add(ell(50, 50, r), '#2a2436', bevel=6, gloss=.2, tex=.02, cast=0, shade=.7); s.add(ell(50, 50, r - 1.2), CREAM, hole=ell(50, 50, r - 4.4), bevel=1.6, tex=.03, gloss=.05, cast=0, shade=.35)
    return s.add(ell(50, 50, r - 4.4), face, bevel=2, inset=True, cast=0, tex=.04, shade=shade)


def watch_ring():
    """The captain's own pocket watch. It has been dropped, trodden on, and mended with twine; it leaks."""
    s = Sheet(352, 416, units=100); cy = 64; r = rng_(12); th = np.radians(np.linspace(0, 360, 260)); 
    dent = 1 - .030 * np.exp(-((np.linspace(0, 360, 260) - 142) / 9) ** 2) - .012 * np.exp(-((np.linspace(0, 360, 260) - 28) / 14) ** 2) + .003 * np.sin(3 * th)
    out = np.stack([50 + 46 * dent * np.cos(th), cy + 46 * dent * np.sin(th)], 1)
    rope_line(s, [(50.6, -8), (50, 7)], 6)
    s.add(turn(ell(50, 9.5, 9.2, 8.4), 5, 50, 9.5), '#b98d4c', bevel=2.4, gloss=.35, tex=.10, hole=turn(ell(50, 9.5, 5.2, 4.4), 5, 50, 9.5)); s.add(rrect(43.4, 15, 13, 8, 2.4), '#a87c3e', bevel=3, gloss=.35, tex=.10)
    def worn(X, Y, col):
        a = noise(*X.shape, 46, 4); b = noise(*X.shape, 10, 8); g = np.clip(a * 1.1 + b * .6 - .55, 0, 1)[..., None]; k = np.clip(.8 - a * .5 + b * .35, .45, 1.2)[..., None]
        return col * k * (1 - g * .55) + s2l(hexc('#5f8f7c')) * g * .55
    s.add(out, '#bb8f4d', bevel=5.4, hole=ell(50, cy, 36.5), tex=.09, gloss=.45, paint=worn)
    s.add(ell(50, cy, 38.4), '#6b4a22', bevel=1.2, hole=ell(50, cy, 36), cast=.2, tex=.08, gloss=.2)
    sc = [np.array([(50 + q * math.cos(a), cy + q * math.sin(a)), (50 + (q + r.uniform(-2, 2)) * math.cos(a + w), cy + (q + r.uniform(-2, 2)) * math.sin(a + w))]) for q, a, w in zip(r.uniform(39.5, 44, 16), r.uniform(0, 6.3, 16), r.uniform(.03, .16, 16))]
    s.add(stroke=sc, width=.5, color='#f3d9a2', bevel=.3, cast=0, edge=0, tex=0, alpha=.6, shade=0)
    for k in range(4): rope_line(s, smooth([(42.4, 14.6 + k * 2.5), (50, 16.4 + k * 2.5), (57.6, 14.0 + k * 2.5)], closed=False), 2.6)
    rope_line(s, smooth([(57, 21), (62, 24), (61, 30), (65, 33)], closed=False), 2)
    s.outline(1.9).drop(.6, 1.8, 2.2, .5); return s


def watch_face():
    s = Sheet(288, units=100, pad=0)
    m = s.add(ell(50, 50, 49.5), '#23303f', bevel=3, inset=True, tex=.05, cast=0, shade=.6, paint=lambda X, Y, c: c * (1.25 - ((X - 50) ** 2 + (Y - 40) ** 2)[..., None] / 4200))
    for i in range(60):
        a = math.radians(i * 6 - 90); big = i % 15 == 0; mid = i % 5 == 0; r0 = 37 if big else 40.5 if mid else 43
        p = lambda r: (50 + r * math.cos(a), 50 + r * math.sin(a))
        s.add(stroke=np.array([p(r0), p(46)]), width=2.6 if big else 1.8 if mid else .9, color=CREAM if mid else '#b9ab8c', alpha=1 if mid else .7, **FLAT)
    s.shadow_inside(m, .65, 1.4, 3, 2.4); return s


def watch_water():
    """Tileable sea with a lip of foam. Top 40% is the crest."""
    W, H = 512, 320; ss = 2; X, Y = np.meshgrid(np.arange(W * ss) / ss, np.arange(H * ss) / ss); t = 2 * np.pi * X / W
    top = 46 + 13 * np.sin(2 * t) + 6 * np.sin(5 * t + 1.1); back = 38 + 13 * np.sin(2 * t + 2.2) + 5 * np.sin(4 * t)
    def body(topline, c0, c1, foam):
        a = np.clip((Y - topline) * 1.0 + .5, 0, 1); d = Y - topline; k = np.clip(d / 210, 0, 1)[..., None]
        c = s2l(hexc(c0)) * (1 - k) + s2l(hexc(c1)) * k
        f = np.clip((foam + 3 * np.sin(9 * t + 2) - d) * .6, 0, 1)[..., None]; hl = np.exp(-((d - foam * 2.2 - 6) / 5) ** 2)[..., None] * .22
        return c * (1 - f) + s2l(hexc('#f2fbf4')) * f + hl, a
    r1, a1 = body(back, '#1d8fa0', '#0c4a63', 4); r2, a2 = body(top, '#35c0c4', '#0f6a83', 9)
    a = a2 + a1 * (1 - a2); rgb = (r2 * a2[..., None] + r1 * (a1 * (1 - a2))[..., None]) / np.maximum(a, 1e-4)[..., None]
    a = a.reshape(H, ss, W, ss).mean((1, 3)); rgb = rgb.reshape(H, ss, W, ss, 3).mean((1, 3))
    rgb[a < .02] = s2l(hexc('#f2fbf4'))
    return Image.fromarray((np.dstack([l2s(rgb), a]) * 255 + .5).astype('uint8'), 'RGBA')


def watch_glass():
    W = 288; Y, X = np.mgrid[0:W, 0:W] / W * 2 - 1; r = np.hypot(X, Y); inside = np.clip((1 - r) * W / 2, 0, 1)
    a = np.clip((.90 - np.hypot(X + .02, Y + .02)) * 14, 0, 1) * np.clip((np.hypot(X - .34, Y - .42) - .98) * 10, 0, 1) * .34
    a += np.exp(-(((X - .52) / .10) ** 2 + ((Y - .58) / .07) ** 2)) * .28
    a += np.clip((r - .72) / .28, 0, 1) ** 2 * .0
    return Image.fromarray(np.dstack([np.full((W, W, 3), 255), np.clip(a * inside, 0, 1) * 255]).astype('uint8'), 'RGBA')


def watch_hand():
    s = Sheet(64, 256, units=25, pad=0)
    s.add(smooth([(12.5, 2, 1), (15.4, 14), (13.9, 50, 1), (11.1, 50, 1), (9.6, 14)]), '#ff7a2e', bevel=1.6, gloss=.5)
    s.add(ell(12.5, 50, 7), BRASS, bevel=4, metal=True); s.outline(1.1); return s


def slot():
    s = Sheet(256); m = rim(s); s.shadow_inside(m, .5, 1.2, 2.2, 2); s.outline(1.4).drop(.6, 1.6, 2, .4); return s


def hand(flip):
    s = Sheet(160)
    q = lambda p: [(100 - a[0], *a[1:]) for a in p] if flip else p
    c = dict(color='#ffffff', **FLAT)
    s.add(smooth(q([(30, 52), (34, 44), (66, 42), (74, 54), (72, 76), (62, 92), (40, 92), (30, 76)])), **c)
    for x0, y0, x1, y1, w in ((36, 52, 31, 22, 11), (47, 50, 46, 12, 11.5), (58.5, 50, 61, 15, 11.5), (69, 54, 76, 25, 10.5)): s.add(stroke=np.array(q([(x0, y0), (x1, y1)])), width=w, **c)
    s.add(stroke=smooth(q([(36, 76), (23, 66), (14, 50)]), closed=False), width=12, **c); return s


def pocket_back():
    s = Sheet(224); m = s.add(smooth([(9, 26, 1), (91, 26, 1), (88, 84), (50, 97), (12, 84)]), '#5b3712', bevel=4, inset=True, cast=0); s.shadow_inside(m, .7, 0, 5, 4); s.outline(2.2).drop(.6, 1.6, 2, .4); return s


def pocket_front():
    s = Sheet(224); body = smooth([(9, 43, 1), (91, 43, 1), (88, 84), (76, 95), (50, 98), (24, 95), (12, 84)])
    m = s.add(body, '#e0a02c', bevel=7, gloss=.08, tex=.10)
    st = smooth([(16, 57), (18, 82), (28, 90), (50, 92.5), (72, 90), (82, 82), (84, 57)], closed=False); L = np.r_[0, np.cumsum(np.hypot(*np.diff(st, axis=0).T))]
    d = [np.array([[np.interp(a, L, st[:, 0]), np.interp(a, L, st[:, 1])], [np.interp(a + 3, L, st[:, 0]), np.interp(a + 3, L, st[:, 1])]]) for a in np.arange(1, L[-1] - 3, 5.4)]
    s.add(stroke=d, width=1.4, color='#fbe0a0', bevel=.7, cast=.5, tex=0)
    s.add(smooth([(6, 38, 1), (94, 38, 1), (92, 50), (72, 55), (50, 65), (28, 55), (8, 50)]), '#c98720', bevel=4.4, gloss=.08, tex=.10)
    s.add(ell(50, 53, 6), BRASS, bevel=4.6, metal=True); s.add([ell(48, 53, .9), ell(52, 53, .9)], '#5a3a10', **FLAT)
    s.outline(2.2); return s


def ps(kind):
    s = Sheet(112, ss=4); s.add(ell(50, 50, 46), '#2a2436', bevel=8, gloss=.25, tex=0, cast=0, shade=.7)
    s.add(ell(50, 50, 46.5), CREAM, hole=ell(50, 50, 41), bevel=2, tex=0, gloss=.1, cast=0, shade=.3)
    o = dict(width=8, tex=0, bevel=3, shade=.25, gloss=.05, cast=0, edge=0)
    if kind == 'cross': s.add(stroke=[np.array([(34, 34), (66, 66)]), np.array([(66, 34), (34, 66)])], color='#8fc2f5', **o)
    if kind == 'circle': s.add(ell(50, 50, 21.5), '#ff8a86', hole=ell(50, 50, 13.8), **{k: v for k, v in o.items() if k != 'width'})
    if kind == 'square': s.add(rrect(31, 31, 38, 38, 3), '#f3a3d6', hole=rrect(38.6, 38.6, 22.8, 22.8, 1), **{k: v for k, v in o.items() if k != 'width'})
    if kind == 'triangle':
        a = [(50, 26.5), (73, 65), (27, 65), (50, 26.5)]; s.add(stroke=np.array(a, float), color='#7fe0bb', **o)
    return s


def pad_face():
    s = Sheet(112, ss=4); s.add(ell(50, 50, 46), '#2a2436', bevel=8, gloss=.25, tex=0, cast=0, shade=.7); s.add(ell(50, 50, 46.5), CREAM, hole=ell(50, 50, 41), bevel=2, tex=0, gloss=.1, cast=0, shade=.3); return s


def shoulder(txt):
    s = Sheet(144, 104, ss=4, units=100, pad=2); H = 100 * 104 / 144; y = 5
    r = rrect(2, y, 96, H - 2 * y + 2, 18 if txt[1] == '1' else 26); s.add(r, '#2a2436', bevel=8, gloss=.25, tex=0, cast=0, shade=.7)
    s.add(r, CREAM, hole=rrect(6, y + 4, 88, H - 2 * y - 6, 14 if txt[1] == '1' else 22), bevel=2, tex=0, gloss=.1, cast=0, shade=.3)
    letters(s, txt, 50, H / 2 + 16.5, 31, CREAM, **FLAT); return s


def stick(txt=None):
    s = Sheet(112, ss=4); s.add(ell(50, 50, 46), CREAM, bevel=2, tex=0, gloss=.1, cast=0, shade=.3); s.add(ell(50, 50, 41), '#1a1524', bevel=6, inset=True, tex=0, cast=0)
    s.add(ell(50, 50, 30), '#4a4358', bevel=9, gloss=.35, tex=0); s.add(ell(50, 50, 21), '#3a3448', bevel=6, inset=True, tex=0, cast=0)
    if txt: letters(s, txt, 50, 61 if len(txt) == 1 else 59, 30 if len(txt) == 1 else 24, CREAM, **FLAT)
    return s


def dpad(down=False, by=None):
    """The cross, with one arm lit."""
    s = Sheet(112, ss=4); f = (lambda q: turn(q, by or 180, 50, 50)) if down or by else (lambda q: q); a = (rrect(35, 5, 30, 90, 8), rrect(5, 35, 90, 30, 8)); s.add(list(a), CREAM, bevel=3, tex=0, cast=0, shade=.3)
    s.add([rrect(39.5, 9.5, 21, 81, 5), rrect(9.5, 39.5, 81, 21, 5)], '#2a2436', bevel=5, tex=0, cast=0, shade=.5); s.add(f(rrect(39.5, 9.5, 21, 27, 5)), AMBER, bevel=4, tex=0, cast=0, gloss=.3)
    s.add(f(smooth([(50, 15, 1), (56.5, 25, 1), (43.5, 25, 1)])), NIGHT, **FLAT); return s


def options():
    s = Sheet(112, ss=4); s.add(rrect(22, 8, 56, 84, 28), '#2a2436', bevel=8, gloss=.25, tex=0, cast=0, shade=.7); s.add(rrect(22, 8, 56, 84, 28), CREAM, hole=rrect(27, 13, 46, 74, 23), bevel=2, tex=0, cast=0, shade=.3)
    s.add([rrect(37, y, 26, 5.4, 2.7) for y in (34, 47, 60)], CREAM, **FLAT); return s


def mouse(btn):
    s = Sheet(112, ss=4); b = rrect(22, 5, 56, 90, 28); m = s.add(b, '#2a2436', bevel=8, gloss=.25, tex=0, cast=0, shade=.7)
    half = s.mask(rrect(0, 0, 50, 45, 0) if btn == 'l' else rrect(50, 0, 50, 45, 0))
    if btn: s.add(b, AMBER, bevel=6, clip=half, tex=0, cast=0, gloss=.3)
    s.add(b, CREAM, hole=rrect(27, 10, 46, 80, 23), bevel=2, tex=0, cast=0, shade=.3)
    s.add(stroke=[np.array([(50, 9), (50, 45)]), np.array([(25, 45), (75, 45)])], width=4, color=CREAM, clip=m, **FLAT); return s


def keycap():
    # sliced: 34 px border
    s = Sheet(112, ss=4); s.add(rrect(6, 6, 88, 90, 18), '#b98f4d', bevel=6, tex=0, cast=0, gloss=.2); s.add(rrect(6, 4, 88, 82, 18), '#d9b77c', bevel=5, tex=0, cast=.2, gloss=.2)
    s.add(rrect(13, 9, 74, 68, 13), '#ffefcb', bevel=4, tex=0, cast=0, gloss=.1, shade=.4, edge=.1); s.outline(4.5); return s


def pill(col=NIGHT, rim=None, size=184, r=46, alpha=.93):
    s = Sheet(size, ss=3, pad=2)
    if rim: s.add(rrect(2, 2, 96, 96, r + 2), rim, bevel=3, metal=True, tex=.03); s.add(rrect(5.6, 5.6, 88.8, 88.8, r - 2), col, bevel=5, tex=0, cast=0, shade=.35, gloss=.05, edge=.2)
    else: s.add(rrect(2, 2, 96, 96, r + 2), col, bevel=10, tex=0, cast=0, shade=.35, gloss=.05, edge=0, alpha=alpha)
    return s


def select():
    s = Sheet(200, ss=3, pad=6); s.add(rrect(2, 2, 96, 96, 46), '#ffb52c', bevel=16, tex=.02, cast=0, gloss=.3, shade=.8, edge=.1); s.outline(3.6).drop(.5, 2.2, 2, .4); return s


def panel():
    s = Sheet(256, ss=3, pad=4); s.add(rrect(2, 2, 96, 96, 16), NIGHT, bevel=5, tex=.02, cast=0, shade=.4, gloss=.05, edge=0, alpha=.96); s.drop(.4, 1.4, 1.6, .45); return s


def tag():
    # parchment luggage label, hole on the left. Sliced.
    s = Sheet(256, 112, ss=3, units=100, pad=2.5); H = 100 * 112 / 256
    b = smooth([(2, H * .5 - 8, 1), (14, 2.5, 1), (98, 2, 1), (98.6, H * .5), (98, H - 7, 1), (14, H - 7.4, 1), (2, H * .5 + 4, 1)])
    s.add(b, '#f3dcab', bevel=2.4, tex=.06, gloss=.05, hole=ell(12.5, H * .5 - 2, 2.6), shade=.7)
    s.add(ell(12.5, H * .5 - 2, 5), '#c2562f', hole=ell(12.5, H * .5 - 2, 2.6), bevel=1.4, tex=0, cast=.2)
    s.outline(1.3).drop(.4, 1.4, 1.4, .45); return s


def track():
    s = Sheet(64, ss=4, pad=4); m = s.add(rrect(2, 2, 96, 96, 48), '#0e0c18', bevel=14, inset=True, tex=0, cast=0, gloss=0, edge=0); return s


def fill():
    s = Sheet(64, ss=4, pad=4); s.add(rrect(2, 2, 96, 96, 48), '#2fb3b8', bevel=26, tex=0, cast=0, gloss=.3, edge=0); return s


def knob():
    s = Sheet(96, ss=4, pad=6); s.add(ell(50, 50, 46), '#f3dcab', bevel=26, gloss=.25, tex=.05); s.outline(5).drop(.5, 3, 3, .5); return s


def ring(color, w=11):
    s = Sheet(224, pad=2); s.add(ell(50, 50, 49), color, hole=ell(50, 50, 49 - w), bevel=w / 2, tex=0, cast=0, gloss=.25, shade=.5, edge=0); return s


def raft_badge():
    s = Sheet(192); m = rim(s, '#1b8f99', .6); s.shadow_inside(m, .4, 1, 2, 2)
    s.add(smooth([(12, 74), (24, 69), (36, 74), (50, 69), (64, 74), (76, 69), (88, 74), (88, 100, 1), (12, 100, 1)]), '#0f5d72', bevel=3, clip=m, tex=.03)
    s.add(rrect(46.6, 18, 4.4, 46, 2), '#8a4f28', bevel=2); s.add(smooth([(52.5, 21, 1), (76, 24, 1), (73, 40), (77, 54, 1), (52.5, 54, 1)]), '#f3e3c0', bevel=4, gloss=.08); s.add(rrect(65, 27, 9, 9, 1), '#cf3f33', bevel=1, cast=0)
    s.add([rrect(20 + i * 2, 60 + i * 5.4, 60 - i * 4 + i * 0, 6.4, 3.2) for i in range(1)], '#b06a35', bevel=3); s.add(rrect(17, 63, 66, 8, 4), '#c07a3f', bevel=4, grain=0); s.add(rrect(21, 69.5, 58, 7, 3.5), '#8d5128', bevel=3.5, grain=0)
    for x in (31, 67): s.add(rrect(x, 61.5, 4.4, 16, 2), '#e4c590', bevel=2)
    s.outline(2.2).drop(.6, 1.8, 2, .45); return s


def arrow():
    s = Sheet(80, ss=4, pad=8); s.add(smooth([(50, 8, 1), (92, 80, 1), (50, 64), (8, 80, 1)]), AMBER, bevel=14, tex=0, gloss=.3); s.outline(7); return s


def chevron():
    s = Sheet(64, ss=4); s.add(stroke=np.array([(66, 18), (34, 50), (66, 82)], float), width=20, color='#ffffff', **FLAT); return s


def soft(power=2.0, W=128):
    Y, X = np.mgrid[0:W, 0:W] / (W - 1) * 2 - 1; a = np.clip(1 - np.hypot(X, Y), 0, 1); a = (a * a * (3 - 2 * a)) ** power
    return Image.fromarray(np.dstack([np.full((W, W, 3), 255), a * 255]).astype('uint8'), 'RGBA')


def vignette(W=256):
    Y, X = np.mgrid[0:W, 0:W] / (W - 1) * 2 - 1; d = (np.abs(X) ** 3 + np.abs(Y) ** 3) ** (1 / 3); a = np.clip((d - .55) / .6, 0, 1) ** 1.6
    return Image.fromarray(np.dstack([np.full((W, W, 3), 255), a * 255]).astype('uint8'), 'RGBA')


SPR = {**{'item_' + k: (lambda f=f: f().outline(2.0).drop(.5, 1.6, 1.6, .4)) for k, f in ICONS.items()}, **{'crew_' + k: (lambda f=f: f().outline(2.0).drop(.5, 1.6, 1.6, .4)) for k, f in CREW.items()},
       **{'digit_%d' % i: (lambda i=i: digit(str(i))) for i in range(10)},
       'watch_ring': watch_ring, 'watch_face': watch_face, 'watch_water': watch_water, 'watch_glass': watch_glass, 'watch_hand': watch_hand,
       'slot': slot, 'hand_l': lambda: hand(False), 'hand_r': lambda: hand(True), 'pocket_back': pocket_back, 'pocket_front': pocket_front,
       'ps_cross': lambda: ps('cross'), 'ps_circle': lambda: ps('circle'), 'ps_square': lambda: ps('square'), 'ps_triangle': lambda: ps('triangle'),
       **{'pad_' + t.lower(): (lambda t=t: shoulder(t)) for t in ('L1', 'R1', 'L2', 'R2')}, 'pad_l3': lambda: stick('L3'), 'pad_ls': lambda: stick('L'), 'pad_rs': lambda: stick('R'), 'pad_face': pad_face, 'pad_stick': stick, 'pad_options': options,
       'mouse': lambda: mouse(''), 'mouse_l': lambda: mouse('l'), 'mouse_r': lambda: mouse('r'), 'key': keycap, 'pill': pill, 'select': select, 'panel': panel, 'tag': tag, 'track': track, 'fill': fill, 'knob': knob,
       'ring_track': lambda: ring('#2a2436'), 'ring_fill': lambda: ring(AMBER), 'raft': raft_badge, 'arrow': arrow, 'chevron': chevron, 'soft': soft, 'vignette': vignette,
       **{'emote_' + k: (lambda f=f: f().outline(2.4).drop(.5, 1.6, 1.6, .4)) for k, f in EMOTES.items()}, 'pad_up': dpad}
# The second sheet: the first is full. New pictures go here.
MORE = {**{'item_' + k: (lambda f=f: f().outline(2.0).drop(.5, 1.6, 1.6, .4)) for k, f in LATER.items()}, **{'kind_' + k: (lambda n=n: sign(n)) for k, n in KINDS.items()}, 'pad_down': lambda: dpad(True), 'pad_right': lambda: dpad(by=90)}
# 9-slice borders in sprite pixels: left, bottom, right, top
SLICE = dict(key=(40, 40, 40, 40), pill=(90, 90, 90, 90), select=(98, 98, 98, 98), panel=(52, 52, 52, 52), tag=(64, 40, 28, 40), track=(30, 30, 30, 30), fill=(30, 30, 30, 30))


def pack(ims, W, pad=6):
    """Shelves, tallest first. What is left under a shorter sprite takes smaller ones side by side."""
    order = sorted(ims, key=lambda n: (-ims[n].height, -ims[n].width)); shelves = []; holes = []; pos = {}; y = pad
    for n in order:
        w, h = ims[n].size
        gap = next((g for g in holes if w <= g[2] and h <= g[3]), None)
        if gap: pos[n] = (gap[0], gap[1]); gap[0] += w + pad; gap[2] -= w + pad; continue
        sh = next((sh for sh in shelves if h <= sh[1] and sh[2] + w + pad <= W), None)
        if not sh: sh = [y, h, pad]; shelves.append(sh); y += h + pad
        pos[n] = (sh[2], sh[0]); sh[2] += w + pad
        if sh[1] - h - pad > 60:
            last = holes[-1] if holes else None
            if last and last[1] == sh[0] + h + pad and last[0] + last[2] + pad == pos[n][0]: last[2] += w + pad   # carries on under its neighbour
            else: holes.append([pos[n][0], sh[0] + h + pad, w, sh[1] - h - pad])
    return pos, y


def second(only=None):
    """atlas2.png and UiAtlasMore.cs, leaving the first sheet as it is."""
    ims = {n: (lambda r: r.image() if isinstance(r, Sheet) else r)(f()) for n, f in MORE.items()}; W = 1024; pos, h = pack(ims, W); write(ims, pos, W, 1 << math.ceil(math.log2(h)), 'atlas2.png', 'UiAtlasMore', MORE); print('used', h)


def write(ims, pos, W, H, png, cs, names):
    atlas = np.zeros((H, W, 4), 'uint8')
    for n, (x, y) in pos.items():
        a = np.asarray(ims[n]); hh, ww = a.shape[:2]; atlas[y:y + hh, x:x + ww] = a
        for k in range(1, 3):  # stretch the edge so mip levels don't bleed
            atlas[y - k, x:x + ww] = a[0]; atlas[y + hh - 1 + k, x:x + ww] = a[-1]; atlas[y:y + hh, x - k] = a[:, 0]; atlas[y:y + hh, x + ww - 1 + k] = a[:, -1]
    out = ROOT + '/Assets/Resources/UI/'; os.makedirs(out, exist_ok=True); Image.fromarray(atlas, 'RGBA').save(out + png, optimize=True)
    L = ['// Written by tools/ui/sprites.py. Do not edit by hand.', 'using System.Collections.Generic;', '', 'namespace Ahoy.UI', '{', f'    /// Where each sprite sits in Resources/UI/{png}: x, y (from the top), width, height, then slice borders left, bottom, right, top.',
         f'    public static class {cs}', '    {', f'        public const int Width = {W}, Height = {H};', '        public static readonly Dictionary<string, int[]> Rects = new Dictionary<string, int[]>', '        {']
    for n in names: x, y = pos[n]; L.append('            ["%s"] = new[] { %s },' % (n, ', '.join(map(str, (x, y, *ims[n].size, *SLICE.get(n, (0, 0, 0, 0)))))))
    L += ['        };', '    }', '}', '']; open(f'{ROOT}/Assets/Scripts/UI/{cs}.cs', 'w').write('\n'.join(L)); print(png, W, H, len(ims), 'sprites')


def main():
    if '--second' in sys.argv: return second()
    cache = sys.argv[sys.argv.index('--cache') + 1] if '--cache' in sys.argv else None; only = sys.argv[sys.argv.index('--only') + 1].split(',') if '--only' in sys.argv else None
    ims = {}
    for n, f in SPR.items():
        p = f'{cache}/{n}.png' if cache else None
        if p and os.path.exists(p) and not (only and any(n.startswith(o) for o in only)): ims[n] = Image.open(p).convert('RGBA'); continue
        r = f(); ims[n] = r.image() if isinstance(r, Sheet) else r
        if p: ims[n].save(p)
    W = 2048; pos, h = pack(ims, W); write(ims, pos, W, 1 << math.ceil(math.log2(h)), 'atlas.png', 'UiAtlas', SPR); print('used', h); second()


if __name__ == '__main__': main()
