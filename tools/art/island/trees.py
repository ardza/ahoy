"""Trees with leafy crowns: python trees.py [--geo] [names]. Wood is modelled and painted as everything else; the leaves are sprays painted on cards, cut out by the texture's alpha.
Texture 2048 x 1024: left half four pictures (dark, middle, light spray, hanging vine), right half the wood."""
import sys, os, math, time, models, green; import bpy, bmesh, numpy as np
from models import paint, Kit, V, unit, X, Y, Z, TAU, GOLD, curve, tube, to_bl
import make as mk, shore
W, H, Q = 2048, 1024, 512
def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) / 255
# ------------------------------------------------------------------ the pictures
class Sheet:
    def __init__(s, n): s.n = n; s.c = np.zeros((n, n, 3)); s.a = np.zeros((n, n)); s.nr = np.zeros((n, n, 3)); s.nr[..., 2] = 1; s.o = np.ones((n, n)); s.y, s.x = (np.mgrid[0:n, 0:n] + .5) / n; s.y = 1 - s.y
    def leaf(s, at, ang, L, wd, cols, lit, bend=0.):
        """pointed oval, folded along a pale rib. What is drawn later lies on top and throws a little shade on what is under it"""
        deep, main, tip, rib = cols; d = np.array([math.cos(ang), math.sin(ang)]); r = int(L * s.n * .75) + 4; cx, cy = int((at[0] + d[0] * L / 2) * s.n), int((1 - at[1] - d[1] * L / 2) * s.n); y0, y1, x0, x1 = max(0, cy - r), min(s.n, cy + r), max(0, cx - r), min(s.n, cx + r)
        if y1 <= y0 or x1 <= x0: return
        w = np.s_[y0:y1, x0:x1]; px, py = s.x[w] - at[0], s.y[w] - at[1]; t = (px * d[0] + py * d[1]) / L; q = (-px * d[1] + py * d[0]) / L - bend * t * (1 - t); tt = np.clip(t, 0, 1); hw = wd * (np.sin(math.pi * tt ** .82) ** .85) * (1 - .25 * tt) + 1e-6; e = 1 / (L * s.n); m = np.clip((hw - abs(q)) / e * .7 + .5, 0, 1) * (t > 0) * (t < 1)
        sm = np.clip((hw + .10 - abs(q + .05)) / .16, 0, 1) * np.clip(t * 6 + .6, 0, 1) * np.clip((1.12 - t) * 6, 0, 1); s.c[w] *= (1 - .34 * sm)[..., None]; s.o[w] *= 1 - .25 * sm
        g = np.clip(tt * 1.15 - .05 + .25 * np.minimum(1, abs(q) / hw), 0, 1)[..., None]; col = np.where(g < .5, deep + (main - deep) * g * 2, main + (tip - main) * (g * 2 - 1)); col = col * (1 + .13 * np.sign(q))[..., None] * lit; rb = np.clip((.034 - .014 * tt - abs(q)) / .014, 0, 1)[..., None]; vein = np.clip(1 - abs(((tt * 6.5 - abs(q) * 4) % 1) - .5) * 7, 0, 1)[..., None] * .10; col = col * (1 - vein); col = col * (1 - .7 * rb) + rib * lit * .7 * rb
        up = np.sign(q) * .42 * (1 - rb[..., 0]); al = (tt - .45) * .5; k = np.clip(m, 0, 1)[..., None]; s.c[w] = s.c[w] * (1 - k) + np.clip(col, 0, 1) * k; nx, ny = -d[1] * up + d[0] * al, d[0] * up + d[1] * al; n = np.stack([nx, ny, np.ones_like(nx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); s.nr[w] = s.nr[w] * (1 - k) + n * k; s.o[w] = s.o[w] * (1 - k[..., 0]) + (.80 + .20 * tt) * k[..., 0]; s.a[w] = np.maximum(s.a[w], k[..., 0])
    def twig(s, a, b, r, col):
        a, b = np.array(a), np.array(b); d = b - a; L = np.linalg.norm(d); d /= L; t = np.clip((s.x - a[0]) * d[0] + (s.y - a[1]) * d[1], 0, L); q = np.hypot(s.x - a[0] - d[0] * t, s.y - a[1] - d[1] * t); m = np.clip((r * (1 - .6 * t / L) - q) * s.n * .7 + .5, 0, 1); k = m[..., None]; s.c = s.c * (1 - k) + rgb(col) * k; s.o = s.o * (1 - m) + .8 * m; s.a = np.maximum(s.a, m)
    def small(s, f=2):
        """down to size; colour runs on past the edge, so that no rim shows when it gets small"""
        n = s.n // f; b = lambda a: a.reshape(n, f, n, f, -1).mean((1, 3)); al = b(s.a); c = b(s.c * s.a[..., None]) / np.maximum(al, 1e-4); nr = b(s.nr); o = b(s.o)[..., 0]; al = al[..., 0]; k = al > .3; c = np.where(k[..., None], c, 0); D = ((1, 0), (-1, 0), (1, 1), (-1, 1))
        for _ in range(40):
            if k.all(): break
            P = [np.roll(k, q, ax) for q, ax in D]; C = sum(np.roll(c, q, ax) * p[..., None] for (q, ax), p in zip(D, P)); w = sum(p.astype(float) for p in P); new = ~k & (w > 0); c[new] = C[new] / w[new][:, None]; k = k | new
        c[~k] = c[k].mean(0); return c, al, nr, o
def spray(seed, cols, lit, n=Q * 2):
    """a branch end as one sees it lying flat: stem from the middle of the lower edge, twigs left and right, each with its leaves; the outline is uneven and has holes"""
    rg = np.random.default_rng(seed); s = Sheet(n); tw = [((.5, .0), (.5 + rg.uniform(-.03, .03), .80))]; y = .07; side = 1
    while y < .78: L = .43 * math.sin(math.pi * (y * .72 + .20)) ** .7 * rg.uniform(.82, 1.08); a = math.radians(90 - side * rg.uniform(46, 64)); tw.append(((.5, y), (min(.93, max(.07, .5 + math.cos(a) * L)), min(.94, y + math.sin(a) * L)))); y += rg.uniform(.055, .088); side = -side
    for a, b in tw: s.twig(a, b, .0085 if a[1] == 0 else .005, '#6a4a2c')
    lv = []
    for i, (a, b) in enumerate(tw):
        a, b = np.array(a), np.array(b); L = np.linalg.norm(b - a); ang = math.atan2(b[1] - a[1], b[0] - a[0]); m = max(3, int(L / .052))
        for j in range(m + 1):
            q = (j + .7) / (m + .7)
            if i == 0 and q < .12: continue
            o = 0 if j == m else (1 if j % 2 else -1) * rg.uniform(.65, 1.05); lv.append((a + (b - a) * min(1, q), ang + o, rg.uniform(.145, .195) * (.90 if j == m else 1), rg.uniform(.215, .265), rg.uniform(.80, 1.12) * lit, rg.uniform(-.25, .25)))
    for i in rg.permutation(len(lv)):
        at, an, L, w, l, bd = lv[i]; e = at + np.array([math.cos(an), math.sin(an)]) * L
        if min(e.min(), 1 - e.max()) < .012: continue
        h = rg.uniform(-.03, .03); s.leaf(at, an, L, w, [np.clip(c + (h, 0, -h * .5), 0, 1) for c in cols], l, bd)
    return s.small()
def creeper(seed, cols, n=Q * 2):
    """hanging stem with leaves, three side by side; hangs from the upper edge"""
    rg = np.random.default_rng(seed); s = Sheet(n)
    for i, x in enumerate((.17, .50, .83)):
        L = (.96, .80, .90)[i]; pt = lambda q: np.array([x + .035 * math.sin(q * 7 + i * 2), 1 - q * L]); [s.twig(pt(j / 12), pt((j + 1) / 12), .006, '#66703a') for j in range(12)]
        for j in range(24): q = (j + .5) / 24; an = -math.pi / 2 + (1 if j % 2 else -1) * rg.uniform(.45, 1.05); s.leaf(pt(q), an, rg.uniform(.095, .135) * (1.1 - .35 * q), .28, cols, rg.uniform(.85, 1.12), rg.uniform(-.2, .2))
    return s.small()
G = lambda *h: [rgb(q) for q in h]
TONES = {'a': (G('#1a5230', '#2f7d36', '#62a53e', '#8dba55'), G('#1f6334', '#3f9a3b', '#8cc146', '#b4d264'), G('#2f7a38', '#62b040', '#b9d04e', '#d8e07c')), 'b': (G('#1b4f36', '#2b7540', '#569b48', '#83b362'), G('#1c5e3c', '#358f45', '#77b550', '#a5c96c'), G('#2a7443', '#52a549', '#a2c757', '#c8d984')), 'c': (G('#2a5428', '#47802f', '#83a53a', '#a6b852'), G('#306a2c', '#5c9a34', '#a4be43', '#c6cf62'), G('#467e2f', '#82b03a', '#cbd04e', '#e2dd80')), 'old': (G('#143f2e', '#235f36', '#4b8a40', '#79a356'), G('#184f33', '#2d7a3c', '#66a245', '#96bb5f'), G('#256438', '#45943f', '#94ba4b', '#bfd074'))}
# ------------------------------------------------------------------ cards
MORE = 1.55   # sprays per clump, against the counts below
class Cards:
    def __init__(s, seed): s.P = []; s.N = []; s.U = []; s.F = []; s.rg = np.random.default_rng(seed)
    def add(s, root, along, face, size, pic, mid, wide=.92, droop=.30, cup=.16, na=2, nb=3, part=(0., 1.)):
        """one card, grown from root towards along and seen from face. Its light comes as if it were part of the whole clump round mid"""
        along = unit(along); face = unit(face - along * np.dot(face, along)); side = np.cross(face, along); x0, y0 = ((0, 1), (1, 1), (0, 0), (1, 0))[pic]; b = len(s.P); m = .006
        for j in range(nb + 1):
            t = j / nb
            for i in range(na + 1):
                q = i / na - .5; p = root + size * (along * t * (1 - .12 * t) + side * q * wide - face * (droop * t * t + cup * (2 * q) ** 2 * .5)); s.P.append(p); s.N.append(unit(unit(p - mid) + Y * .35 + face * .25)); u = part[0] + (part[1] - part[0]) * (q + .5); v = t if pic != 3 else 1 - t; s.U.append(((x0 + m + (1 - 2 * m) * u) * .25, (y0 + m + (1 - 2 * m) * v) * .5))
        for j in range(nb):
            for i in range(na): a = b + j * (na + 1) + i; s.F += [(a, a + 1, a + na + 2), (a, a + na + 2, a + na + 1)]
    def clump(s, c, r, n, size, sun=0.):
        """a cloud of sprays round the end of a bough: shingles that hang over its sides and top, and some that stick out and break the outline"""
        c = np.asarray(c, float); r = np.asarray(r, float); rg = s.rg; n = int(n * MORE); r = r * 1.08
        for i in range(n):
            y = 1 - 1.72 * (i + .5) / n; q = math.sqrt(max(0, 1 - y * y)); a = i * GOLD + c[0] * 5 + rg.uniform(-.25, .25); d = V(q * math.sin(a), y, q * math.cos(a)); inner = i % 6 == 5; sz = size * rg.uniform(.84, 1.16)
            if i % 4 == 1: along = d * (1, .30 if y > 0 else 1, 1) + V(math.sin(a), .12, math.cos(a)) * .35 + V(*rg.uniform(-.25, .25, 3)); face = Y + d * .4 + V(*rg.uniform(-.4, .4, 3)); at = c + d * r * .42
            else: along = V(math.sin(a), 0, math.cos(a)) * (.25 + .75 * max(0, y)) - Y * (.35 + .5 * q) + V(*rg.uniform(-.40, .40, 3)); face = d + V(*rg.uniform(-.28, .28, 3)); at = c + d * r * (.30 if inner else .80) - unit(along) * sz * .42
            tone = 0 if inner or y < -.25 else (2 if y + rg.uniform(-.35, .35) + sun > .48 else 1); s.add(at, along, face, sz, tone, c - Y * r[1] * .5, droop=rg.uniform(.18, .36))
    def vine(s, at, L, mid, i=0): a = s.rg.uniform(0, 3); s.add(np.asarray(at, float), V(.03, -1, .02), V(math.sin(a), 0, math.cos(a)), L, 3, mid, wide=.17, droop=.02, cup=0., na=1, nb=3, part=(i % 3 / 3 + .02, i % 3 / 3 + .31))
def trunk(k, path, rad, foot, roots=5, n=10, mat='jungle_bark'): i0 = len(k.uv); tube(k, path, rad, n, mat, fl=lambda i, a: 1 + foot[i] * max(0, math.cos(roots * a)) + .035 * math.sin(3 * a + i)); green.shrink(k, i0, .85 if path[-1][1] < 7 else .7)
def limb(k, pts, r0, r1, mat='jungle_bark', n=6, cuts=2): green.bough(k, pts, r0, r1, n, mat, cuts)
def tree_a(k, c):
    """broad: three storeys of foliage on a straight trunk"""
    hs = [-.35, 0, .28, .75, 1.6, 3.0, 4.3, 5.6]; path = [V(.12 * math.sin(h * .7), h, .14 * math.sin(h * .5 + .6) - .079) for h in hs]; trunk(k, path, [.30, .29, .27, .26, .245, .225, .19, .13], [1.4, 1.16, .76, .34, .11, .04, .02, 0]); t = path[5]; u = path[6]; w = path[7]
    cl = [((.15, 7.55, -.05), (1.25, .85, 1.2), 17), ((1.75, 6.25, .55), (1.05, .62, 1.0), 13), ((-1.70, 6.65, .85), (1.10, .68, 1.0), 14), ((-1.05, 5.45, -1.60), (.95, .55, .95), 11), ((1.10, 6.90, -1.55), (.95, .60, .95), 11), ((.35, 5.20, 1.85), (.85, .50, .80), 10)]
    for p, r, n in cl: c.clump(p, r, n, 1.42, .1 if p[1] > 6.8 else 0)
    limb(k, [w, w + V(.03, .8, .02), V(.15, 7.2, -.05)], .13, .05); limb(k, [t + Y * .5, V(.95, 4.9, .25), V(1.75, 6.05, .55)], .12, .045); limb(k, [u, V(-.95, 5.35, .45), V(-1.70, 6.45, .85)], .115, .045); limb(k, [t + Y * .2, V(-.55, 4.2, -.85), V(-1.05, 5.25, -1.60)], .105, .04); limb(k, [w - Y * .3, V(.65, 5.9, -.80), V(1.10, 6.70, -1.55)], .10, .04); limb(k, [t, V(.25, 3.95, .95), V(.35, 5.0, 1.85)], .10, .04)
    for i, (x, y, z, L) in enumerate(((1.95, 5.75, .95, 1.5), (-1.95, 6.05, 1.35, 1.9), (-1.35, 5.0, -1.9, 1.3))): c.vine((x, y, z), L, V(x * .5, y - .5, z * .5), i)
def tree_b(k, c):
    """tall, leaning towards +z, foliage in separate storeys up the stem with sky between them"""
    hs = [-.35, 0, .3, .8, 1.8, 3.6, 5.4, 7.2, 8.6]; path = [V(.10 * math.sin(h * .8), h, .0276 * max(0, h) ** 1.95) for h in hs]; trunk(k, path, [.30, .285, .26, .245, .23, .205, .18, .145, .10], [1.3, 1.05, .66, .28, .08, .04, .02, 0, 0]); at = lambda y: np.array([np.interp(y, hs, [p[j] for p in path]) for j in range(3)])
    cl = [(at(8.6) + V(.05, 1.15, .45), (1.15, .75, 1.15), 16), (at(7.2) + V(1.55, .75, -.10), (.95, .52, .95), 11), (at(6.6) + V(-1.55, .55, .55), (1.0, .55, .95), 12), (at(5.6) + V(.55, .55, -1.55), (.85, .48, .80), 10), (at(8.0) + V(-.55, .75, -1.25), (.85, .5, .8), 10)]
    for i, (p, r, n) in enumerate(cl): c.clump(p, r, n, 1.36, .12 if i == 0 else 0)
    for i, (y, m) in enumerate(((8.55, .2), (6.3, .5), (5.5, .5), (4.7, .5), (7.0, .4))): a = at(y); b = cl[i][0] - Y * .15; limb(k, [a, a * .5 + b * .5 - Y * .18 * m, b], .105 if i else .10, .04)
    for i, (p, L) in enumerate(((cl[2][0] + V(-.4, -.35, .4), 2.1), (cl[3][0] + V(.2, -.3, -.4), 1.6), (cl[1][0] + V(.5, -.35, .1), 1.4))): c.vine(p, L, p * (.5, 1, .5) - Y, i)
def tree_c(k, c):
    """forked low, wide and flat on top, its two halves of different height"""
    hs = [-.35, 0, .28, .75, 1.5, 2.3, 2.62]; path = [V(.05 * math.sin(h * 1.2), h, .06 * math.sin(h)) for h in hs]; trunk(k, path, [.31, .30, .28, .27, .27, .25, .10], [1.35, 1.1, .7, .3, .1, .06, .0]); f = path[5]
    cl = [((2.05, 6.15, .35), (1.25, .60, 1.15), 15), ((.55, 6.95, -.75), (1.15, .60, 1.05), 14), ((-1.95, 5.15, .45), (1.20, .58, 1.10), 14), ((-1.15, 5.75, -1.75), (.95, .50, .90), 11), ((1.15, 5.15, 1.95), (.95, .50, .90), 11), ((-.55, 4.75, 1.85), (.75, .42, .75), 8)]
    for p, r, n in cl: c.clump(p, r, n, 1.40)
    a, b = V(.95, 4.35, .10), V(-.90, 3.85, -.10); limb(k, [f - Y * .25, f + V(.42, .75, .03), a, V(2.05, 5.95, .35)], .205, .05, n=7); limb(k, [f - Y * .30, f + V(-.42, .55, -.03), b, V(-1.95, 4.95, .45)], .19, .05, n=7)
    limb(k, [a - V(.25, .45, 0), V(.85, 5.5, -.40), V(.55, 6.75, -.75)], .10, .04); limb(k, [b, V(-1.05, 4.8, -.95), V(-1.15, 5.55, -1.75)], .09, .04); limb(k, [a - V(.1, .2, 0), V(1.05, 4.55, 1.05), V(1.15, 4.95, 1.95)], .085, .035); limb(k, [f + V(-.15, .35, .05), V(-.45, 3.75, .95), V(-.55, 4.6, 1.85)], .08, .035)
    for i, (x, y, z, L) in enumerate(((2.55, 5.75, .85, 1.7), (-2.35, 4.75, .85, 1.5), (-1.35, 5.4, -2.2, 1.9), (1.4, 4.85, 2.4, 1.2))): c.vine((x, y, z), L, V(x * .5, y - .5, z * .5), i)
def old_tree(k, c):
    """the landmark: trunk and roots as they were, heavy clumps of foliage on bare boughs"""
    hs = [-.4, 0, .5, 1.1, 1.9, 2.9, 4.0, 5.1, 6.0]; path = [V(.16 * math.sin(h * .6), h, .14 * math.sin(h * .45 + 1) - .118) for h in hs]; flare = [.62, .55, .30, .14, .06, .03, .02, .05, .10]; i0 = len(k.uv)
    tube(k, path, [1.05, 1.03, .98, .93, .88, .84, .80, .74, .55], 22, 'old_bark', fl=lambda i, a: 1 + flare[i] * max(0, math.cos(7 * a + .5)) + .07 * math.sin(5 * a + i * .5) + .05 * math.sin(3 * a - i * .35)); green.shrink(k, i0, .95)
    for a, L, w in ((.2, 3.1, .5), (1.15, 2.5, -.5), (2.0, 3.3, .35), (3.0, 2.6, .5), (3.85, 3.2, -.4), (4.75, 2.5, .4), (5.6, 2.9, -.45)): d = V(math.sin(a), 0, math.cos(a)); s = V(d[2], 0, -d[0]); green.bough(k, [d * .55 + Y * 1.35, d * 1.02 + Y * .55, d * 1.6 + s * w * .3 + Y * .24, d * L * .8 + s * w + Y * .10, d * L + s * w * 1.5 - Y * .22], .34, .10, 7, 'old_bark', 1)
    cl = [((.25, 11.0, .15), (1.95, 1.05, 1.85), 34), ((3.05, 8.95, 1.05), (1.60, .85, 1.50), 27), ((-2.95, 9.55, 1.35), (1.65, .90, 1.55), 28), ((-1.95, 8.15, -3.0), (1.50, .80, 1.45), 25), ((2.0, 9.75, -2.75), (1.50, .85, 1.45), 25), ((.55, 7.55, 3.45), (1.35, .70, 1.25), 21), ((3.55, 7.05, -1.55), (1.05, .60, 1.00), 15), ((-3.65, 6.95, -.55), (1.05, .60, 1.00), 15)]
    for i, (p, r, n) in enumerate(cl): c.clump(p, r, n, 1.85 if i < 6 else 1.6, .12 if i == 0 else 0)
    for i in range(1, 8): at = np.asarray(cl[i][0]); s = path[7] + V(at[0], 0, at[2]) * .12 - Y * (.1 + .12 * (i % 3)); m = s * .5 + at * .5; limb(k, [s, m - Y * .55 + V(at[2], 0, -at[0]) * .08, at - Y * .2], .34 if i < 6 else .24, .11, 'old_bark', 7); e = unit(V(at[2], .8, -at[0])); limb(k, [m - Y * .45, m + e * .7 + (at - m) * .35, at + e * .9], .13, .05, 'old_bark', 5, 1)
    limb(k, [path[7], path[8] + Y * 1.2, V(.2, 9.4, .1), V(.25, 10.8, .15)], .52, .14, 'old_bark', 8, 1)
    for i, (j, x, z, L) in enumerate(((1, .9, .5, 3.2), (2, -.7, .8, 3.8), (3, -.5, -.9, 2.6), (4, .6, -.7, 3.4), (5, .3, .8, 2.2), (6, .5, -.3, 2.0), (7, -.6, .2, 2.4), (2, .4, 1.0, 2.6))): p = np.asarray(cl[j][0]) + V(x, -.45, z); c.vine(p, L, p * (.5, 1, .5) - Y, i)
def vines(k, c):
    """a curtain for the mouth of the cave: stems that creep over the edge of the rock, strings of uneven length, a dark layer behind, gaps between"""
    rg = c.rg; m = V(0, -.6, -.6)
    for i, (x, w) in enumerate(((-.62, .12), (-.30, -.10), (.08, .08), (.40, -.12), (.66, .06))): limb(k, [V(x - w, .02, .02), V(x, .055, .10), V(x + w, .02, .17), V(x + w * 1.3, -.30, .19), V(x + w * .8, -.75, .17)], .024, .008, 'vine', 5, 1)
    for i, (x, L) in enumerate(((-.70, 1.35), (-.60, 1.78), (-.47, 1.50), (-.34, .95), (-.12, 1.42), (.0, 1.75), (.11, 1.10), (.38, 1.60), (.49, 1.30), (.62, 1.80), (.72, 1.05))):
        for j in range(2): a = rg.uniform(-.5, .5) + j * 1.45; z = .21 - .10 * (i % 2) - .02 * j; c.add(V(x, .05, z), V(rg.uniform(-.03, .03), -1, 0), V(math.sin(a), 0, math.cos(a)), L * 1.13 * (1 - .06 * j), 3, m, wide=.24 / L, droop=.02, cup=0., na=1, nb=4, part=((i + j) % 3 / 3 + .02, (i + j) % 3 / 3 + .31))
    for i in range(9): x = -.62 + 1.24 * i / 8; c.add(V(x, .03, .10), V(rg.uniform(-.5, .5), -.55 - .3 * (i % 2), .30), V(0, .55, 1), rg.uniform(.36, .50), (1, 2, 1, 0)[i % 4], m, droop=.25, na=2, nb=2)
TREES = {'isle_jungle_tree': (tree_a, 'a', 1), 'isle_jungle_tree_b': (tree_b, 'b', 2), 'isle_jungle_tree_c': (tree_c, 'c', 3), 'isle_old_tree': (old_tree, 'old', 4), 'isle_vines': (vines, 'a', 5)}
def load(p): i = bpy.data.images.load(p); i.colorspace_settings.name = 'Non-Color'; a = np.empty(W * H * 4, np.float32); i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_get(a); a = (a.reshape(H, W, 4)[::-1] * 255 + .5).astype(np.uint8); return a if p.endswith('_mask.png') else a[..., :3]
def build(name, geo):
    fn, tone, seed = TREES[name]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); paint.REG.clear(); k = Kit(name); c = Cards(seed); fn(k, c); ob = k.mesh(); mk.pack(ob); uv = ob.data.uv_layers['UVMap'].data; q = np.empty(len(uv) * 2, np.float32); uv.foreach_get('uv', q); q[::2] = .5 + q[::2] * .5; uv.foreach_set('uv', q); mats = [paint.build(paint.MATS[m][0], m, False) for m in k.names]
    if not geo:
        for i, m in enumerate(mats): ob.data.materials[i] = m
        paint.bake(ob, name, W, H, 16); f = lambda s: f'{paint.OUT}/{name}_{s}.png'; A, N, M = [load(f(s)) for s in ('albedo', 'normal', 'mask')]; A = np.dstack([A, np.full((H, W), 255, np.uint8)]); d, m, l = TONES[tone]; b = lambda v: (np.clip(v, 0, 1) * 255 + .5).astype(np.uint8)
        for i, (col, al, nr, oc) in enumerate((spray(seed * 10 + 1, d, .86), spray(seed * 10 + 2, m, 1.), spray(seed * 10 + 3, l, 1.05), creeper(seed * 10 + 4, m))): w = np.s_[i // 2 * Q:i // 2 * Q + Q, i % 2 * Q:i % 2 * Q + Q]; A[w] = b(np.dstack([col, al])); N[w] = b(nr * .5 + .5); M[w] = b(np.dstack([0 * al, oc, 0 * al, 0 * al + .20]))
        for s, a in (('albedo', A), ('normal', N), ('mask', M)): paint.png(f(s), a.copy())
    me = ob.data; wood = len(me.polygons); S = bpy.context.scene.collection.objects
    cm = bpy.data.meshes.new('cards'); cm.from_pydata(to_bl(np.array(c.P)).tolist(), [], c.F); cm.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([c.U[i] for f in c.F for i in f], np.float32).ravel()); cm.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); co = bpy.data.objects.new('cards', cm); S.link(co)
    nw = np.array([l.vector[:] for l in me.corner_normals]); nl = to_bl(np.array(c.N)); nc = np.array([nl[i] for f in c.F for i in f]); [me.uv_layers.remove(me.uv_layers[l]) for l in ('uvm', 'pack') if l in me.uv_layers]
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); co.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.join(); me = ob.data; me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); g = np.array([p.normal[:] for p in me.polygons])[wood:]; print('  cards facing their light', round(float(((g * nc[::3]).sum(1) > 0).mean()), 2)); me.normals_split_custom_set(np.concatenate([nw, nc]).tolist()); paint.export([ob], name, tint=False, ao=False)
    P = np.array([v.co[:] for v in me.vertices]); print(f'  {name}: wood {wood}, cards {len(c.F)} tris; x {-P[:,0].max():.2f}..{-P[:,0].min():.2f} y {P[:,2].min():.2f}..{P[:,2].max():.2f} z {-P[:,1].max():.2f}..{-P[:,1].min():.2f}; {time.time()-t0:.0f} s', flush=True)
if __name__ == '__main__': [build(n, '--geo' in sys.argv) for n in ([a for a in sys.argv[1:] if a in TREES] or TREES)]
