"""The things to do ashore: cairns and the stones that point at one of them, the store and its hatch, the fire, the crabs' heap."""
from models import *
from models import _w
def moundpaint(top, side):
    top, side = lin(top), lin(side)
    def f(n, e):
        p, z, nz = world(n); a = n.noise(p, (1.6,) * 3, 3); b = n.noise(p, (7,) * 3, 2); t = n.step(n.add(nz, n.mul(n.m('SUBTRACT', a, .5), .9)), .18, .46)
        g = n.ramp(n.add(n.mul(a, .6), n.mul(b, .4)), [(.35, mul(top, .72)), (.5, top), (.66, lin('#a3b848'))], True); s = n.ramp(a, [(.3, mul(side, .7)), (.55, side), (.75, mul(side, 1.3))], True)
        return dict(col=n.mix(n.mul(e.cav, .3), n.mix(t, s, g), mul(side, .3)), rough=.88, h=n.add(n.mul(b, .8), n.mul(t, .5)), dist=.03)
    return f
def dugpaint():
    def f(n, e):
        p, z, nz = world(n); a = n.noise(p, (3,) * 3, 3); b = n.noise(p, (13,) * 3, 2); col = n.ramp(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .22)), [(.0, lin('#4a2f22')), (.36, lin('#6e4630')), (.55, lin('#b98c58')), (1., lin('#e2bd80'))], True)
        return dict(col=n.mix(n.mul(b, .25), col, mul(lin('#6e4630'), .8)), rough=.95, h=n.add(n.mul(a, 1.), n.mul(b, .4)), dist=.02)
    return f
def ribbed(high, low):
    """f runs from rib to groove"""
    def f(n, e): p, z, nz = world(n); a = n.noise(p, (14,) * 3, 2); return dict(col=n.mix(n.mul(e.cav, .3), n.ramp(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .25)), [(.2, lin(high)), (.75, lin(low))], True), lin('#5a2c22')), rough=.40, h=n.mul(a, .3), dist=.002)
    return f
paint.MATS.update({'cairn_rock': [rock('#6d5650', '#c09a76', False, scale=.5)], 'pale_rock': [rock('#cdbd9c', '#f0e4c8', False, scale=.6)], 'store_rock': [rock('#7a5a4e', '#c09069', False, scale=1.1)], 'store_rock2': [rock('#6d4d48', '#a87a5f', False, scale=1.1)], 'turf': [moundpaint('#5c9440', '#8a5f43')], 'dug': [dugpaint()],
    'ash': [paint.plain('#3a302e', .95, .45, .8, 6, spots='#8a7a6c')], 'sandheap': [paint.plain('#dcb57a', .95, .16, .8, 4)], 'shellp': [ribbed('#f2b39c', '#cf6f62')], 'shellc': [ribbed('#f6e6c4', '#c99a68')], 'shello': [ribbed('#e39a5c', '#a84f2c')], 'lichen': [paint.plain('#c9b35a', .9, .2, .5, 8)]})
SLAB = [(0, 4, .95), (62, 0, .88), (118, 6, .95), (180, -3, .92), (238, 5, .90), (300, 0, .96), (0, 90, .96), (0, -90, .96), (40, 48, 1.04), (220, 50, 1.06)]
BLOCK = [(0, 0, 1.), (90, 0, 1.), (180, 0, 1.), (270, 0, 1.), (0, 90, 1.), (0, -90, 1.)]
def cairn(k):
    y = 0.
    for i, (w, h, x, z, a) in enumerate(((.62, .20, 0, 0, .3), (.50, .17, .03, -.02, 1.5), (.42, .15, -.03, .02, 2.6), (.31, .13, .02, .01, .9), (.22, .11, -.01, -.01, 2.0))): stone(k, (x, y + h * .46, z), (w, h * 1.12, w * .84), 'cairn_rock', SLAB, 3, 10, yaw=a, tint=(1., .90, 1.06, .95, 1.08)[i]); y += h * .90
    for x, z, s, a in ((.40, .16, .22, 0), (-.36, .24, .17, 1), (-.20, -.40, .20, 2)): stone(k, (x, .05, z), (s, s * .75, s * .85), 'cairn_rock', SLAB, 2, 8, yaw=a)
def cairn_dug(k):
    """a dish of dark damp sand with a thrown-up rim: the ground itself is not cut, the rim gives the depth"""
    n = 18; prof = ((.0, .025, 0.), (.28, .03, .22), (.40, .10, .42), (.50, .19, .60), (.64, .13, .80), (.86, -.04, 1.)); P = [V(0, prof[0][1], 0)]; U = [(0, 0, 0.)]
    for r, y, f in prof[1:]:
        for a in np.arange(n) / n * TAU: q = r * (1 + .08 * math.sin(3 * a + 1) + .05 * math.sin(5 * a)); h = y * (1 + .25 * math.sin(2 * a + .6)) if y > .05 else y; P.append(V(math.sin(a) * q, h, math.cos(a) * q)); U.append((P[-1][0], P[-1][2], f))
    F = []
    for i in range(n): j = (i + 1) % n; F.append((0, 1 + i, 1 + j)); F += [(1 + m * n + i, 1 + m * n + n + i, 1 + m * n + n + j, 1 + m * n + j) for m in range(len(prof) - 2)]
    b = len(P); P.append(V(0, -.06, 0)); U.append((0, 0, 1)); o = 1 + (len(prof) - 2) * n; F += [(b, o + (i + 1) % n, o + i) for i in range(n)]; k.add(P, F, [[U[i] if m < len(F) - n else (U[i][0] * .05, U[i][1] * .05, 1.) for i in f] for m, f in enumerate(F)], 'dug', tint=1., isl=[0] * (len(F) - n) + [1] * n)
    for x, z, w, h, a, t in ((.78, .30, .56, .20, .3, 0), (-.74, .44, .46, .17, 1.5, 24), (-.55, -.68, .40, .15, 2.6, 0), (.42, -.80, .30, .13, .9, 30), (.98, -.24, .21, .11, 2., 0), (-.98, -.12, .20, .15, 1, 0), (.16, .98, .18, .13, .4, 0)): i = len(k.P); stone(k, (x, h * .42, z), (w, h * 1.12, w * .84), 'cairn_rock', SLAB, 3 if w > .25 else 2, 10, yaw=a); turn(k, i, Z, t, (x, 0, z))
def markstone(k):
    stone(k, (0, .035, 0), (.90, .19, .76), 'pale_rock', [(8, 2, .95), (66, 0, .90), (120, 3, .96), (176, 0, .90), (236, 2, .95), (300, 0, .90), (0, 90, 1.), (0, -90, 1.)], 5, 14, yaw=.3)
def chestparts(k, ang):
    """Small seaman's chest: sides lean in so it never tips, rope handles, one hasp. Nobody painted it for show; the lid is a different timber."""
    w, h, d = .64, .31, .42; tw = .045; c = lambda x, y, z: V(x * (1 - .10 * y / h), y + .012, z * (1 - .10 * y / h))
    for s in (-1, 1):
        for j in range(2): y0, y1 = j * h / 2, (j + 1) * h / 2; ym = (y0 + y1) / 2; k.plank(c(-w / 2, ym, s * d / 2), c(w / 2, ym, s * d / 2), h / 2 - .004, .032, 'plank', up=Z, seg=2, bev=.007, warp=.003); k.plank(c(s * (w / 2 - .02), ym, -d / 2 + .02), c(s * (w / 2 - .02), ym, d / 2 - .02), h / 2 - .004, .032, 'plank', up=X, seg=1, bev=.007, warp=.003)
        for t in (-1, 1): k.sweep([c(s * w / 2, 0, t * (d / 2 + .004)), c(s * w / 2, h, t * (d / 2 + .004))], rect(.058, .044, .010), 'iron', up=Z, end='iron')
        k.rope(curve([c(s * (w / 2 + .012), .215, -.075), c(s * (w / 2 + .045), .165, -.05), c(s * (w / 2 + .055), .145, 0), c(s * (w / 2 + .045), .165, .05), c(s * (w / 2 + .012), .215, .075)], 2), .014, 'rope', 6)
    k.box(V(0, .028, 0), (w - .02, .036, d - .02), 'beam', bev=.008); k.box(V(0, .055, 0), (w - .07, .014, d - .07), 'clothred', bev=.004, end='clothred')
    i = len(k.P); wl, dl = w * .925, d * .93
    for j, z in enumerate((-.135, 0, .135)): k.plank(V(-wl / 2 - .01, h + .040 + (.012 if j == 1 else 0), z), V(wl / 2 + .01, h + .040 + (.012 if j == 1 else 0), z), .142, .040, 'honey', up=Y, seg=2, bev=.011, bs=2, warp=.004)
    for x in (-.20, .20): k.sweep([V(x, h + .005, dl / 2 + .022), V(x, h + .058, dl / 2 + .006), V(x, h + .078, .06), V(x, h + .078, -.06), V(x, h + .058, -dl / 2 - .006), V(x, h + .005, -dl / 2 - .022)], rect(.046, .012, .003), 'iron', up=X, end='iron') if False else k.plank(V(x, h + .074, -dl / 2 + .005), V(x, h + .074, dl / 2 - .005), .050, .014, 'iron', up=Y, seg=1, bev=.004, end='iron')
    k.box(V(0, h - .010, dl / 2 + .030), (.066, .105, .014), 'brass', bev=.005, axis=1, end='brass')
    if ang: turn(k, i, X, ang, (0, h + .015, -dl / 2))
    k.box(V(0, .222, d / 2 * .935 + .020), (.085, .085, .016), 'brass', bev=.006, end='brass'); k.ball(V(0, .222, d / 2 * .935 + .034), .016, 'iron', 6, 4)
def chest(k): chestparts(k, 0)
def chest_open(k): chestparts(k, 108)
VAR = 5; SEEDS = (45, 22, 38, 36, 57)   # patterns whose faces come out flat, without a boss in the middle
def block(k, at, size, i, yaw=0., mats=('store_rock', 'store_rock2'), n=3, p=9):
    """walling stone. Five patterns are painted once and used all over the wall, turned and stretched"""
    v = (i * 7 + i // 3) % VAR; i0 = len(k.uv); rg = np.random.default_rng(SEEDS[v]); pl = [(a + rg.uniform(-9, 9), e + rg.uniform(-7, 7), h * rg.uniform(.94, 1.03)) for a, e, h in BLOCK]; stone(k, at, size, mats[v % len(mats)], pl, n, p, yaw=yaw)
    seen = k.__dict__.setdefault('seen', set()); spare = k.__dict__.setdefault('spare', set()); new = v not in seen; seen.add(v)
    m = 0
    for q in range(i0, len(k.uv)):
        isl = int(k.uv[q][0][3]) % 64; f, r = divmod(m, n * n); a, b = divmod(r, n); k.uv[q] = [(((u[0] / (max(size) * 1.5)) + .5) * .5, ((u[1] / (max(size) * 1.5)) + .5) * .5, u[2], 21000 + v * 8 + isl) for u in k.uv[q]]; m += 1
        if not new: spare.add(q)
def course(k, x0, x1, w, rng):
    n = max(1, round((x1 - x0) / w)); q = np.array([rng.uniform(.75, 1.25) for _ in range(n)]); q *= (x1 - x0) / q.sum(); e = x0 + np.concatenate([[0], np.cumsum(q)]); return list(zip(e[:-1], e[1:]))
def store(k):
    """Dry stone room under turf. x right, z out of the hill, floor at y 0, doorway centred on the origin."""
    j = 0; hs = [.36, .34, .37, .33, .36, .34]; rg = k.rng; top = lambda x, z: 0
    ys = np.concatenate([[0], np.cumsum(hs)])
    dark = lambda c, s: k.box(c, s, 'cave', bev=.004, warp=0, end='cave')
    for c, s in ((V(1.50, .85, -1.82), (.12, 2.5, 2.8)), (V(-1.50, .85, -1.82), (.12, 2.5, 2.8)), (V(0, 1.0, -3.24), (3.1, 2.9, .16)), (V(0, 2.46, -1.76), (2.7, .06, 3.0)), (V(1.21, .85, -.27), (1.08, 2.2, .10)), (V(-1.21, .85, -.27), (1.08, 2.2, .10)), (V(0, 2.12, -.27), (2.7, .34, .10))): dark(c, s)
    mx = lambda y: 2.28 * (.60 + .40 * (max(0, 2.68 - y) / 3.05) ** (1 / 1.9))   # half width of the turf at a height
    for y0, y1 in zip(ys[:-1], ys[1:]):
        for sd in (-1, 1):
            for a, b in course(k, -3.05, -.38, .52, rg): block(k, V(sd * (1.25 + .11), (y0 + y1) / 2, (a + b) / 2), (.25 + rg.uniform(0, .03), (y1 - y0) * .985, (b - a) * .985), j); j += 1
        for a, b in course(k, -1.28, 1.28, .56, rg): block(k, V((a + b) / 2, (y0 + y1) / 2, -2.95 - .11), ((b - a) * .985, (y1 - y0) * .985, .25), j); j += 1
        if y1 < 2.0:   # front: jambs, seen from both sides
            for sd in (-1, 1):
                far = mx((y0 + y1) / 2) - .03; lay = course(k, .66, far, .50, rg)
                for a, b in lay: block(k, V(sd * (a + b) / 2, (y0 + y1) / 2 - (.16 if y0 == 0 else 0), -.25), ((b - a) * .985, (y1 - y0) * .985 + (.32 if y0 == 0 else 0), .42), j); j += 1
    for sd in (-1, 1):
        for a, b in course(k, .66, mx(1.86) - .03, .40, rg): block(k, V(sd * (a + b) / 2, 1.862, -.25), ((b - a) * .985, .20, .42), j); j += 1
        block(k, V(sd * 1.33, 2.12, -.25), (.62, .32, .40), j); j += 1
        block(k, V(sd * 1.22, 2.36, -.25), (.50, .22, .36), j); j += 1
    k.plank(V(-1.06, 2.17, -.20), V(1.06, 2.17, -.20), .42, .42, 'beam', seg=3, bev=.05, bs=2, warp=.01)   # lintel: a ship's timber, one bolt still in it
    k.lathe([(.032, 0), (.030, .05), (.018, .06)], V(.86, 2.22, .005), 'iron', Z, 8)
    for x in (-.52, .52): k.box(V(x, 2.05, .035), (.10, .10, .09), 'iron', bev=.016, end='iron')   # hinge blocks
    for sd in (-1, 1):   # sloping cheeks that carry the hatch
        for a, (y0, y1) in enumerate(((-.25, .42), (.42, .84), (.84, 1.24), (1.24, 1.62))): zt = .60 * (1 - y1 / 2.02); zb = .60 * (1 - max(0, y0) / 2.02); block(k, V(sd * .80, (y0 + y1) / 2, (zt + zb) / 4 + .0), (.29, (y1 - y0) * .99, (zt + zb) / 2 + .02), j, n=3); j += 1
    fl = 0
    for a, b in course(k, -2.98, .02, .62, rg):
        for c, d in course(k, -1.27, 1.27, .74, rg):
            if a > -.55 and (c + d) / 2 != 0 and abs((c + d) / 2) > .75: continue
            block(k, V((c + d) / 2, -.075, (a + b) / 2), ((d - c) * .975, .20, (b - a) * .97), j, n=2, p=14); j += 1
    block(k, V(0, -.065, .30), (1.28, .18, .56), j, p=14)
    for z in (-.95, -1.85, -2.70): k.plank(V(-1.33, 2.22, z), V(1.33, 2.22, z), .24, .22, 'beam', seg=3, bev=.035, bs=2, warp=.01)
    for a, b in course(k, -3.0, -.4, .44, rg): k.plank(V(-1.34, 2.375, (a + b) / 2), V(1.34, 2.375, (a + b) / 2), (b - a) * .97, .07, 'plank', seg=2, bev=.012)
    gx, gz = np.linspace(-1, 1, 15), np.linspace(0, 1, 13); H = lambda x, z: 0; P = []; U = []   # turf over everything
    for w in gz:
        for u in gx:
            z = .03 - 3.80 * w; b = max(0, (w - .80) / .20); s = abs(u); x = u * (2.28 - .10 * b); side = max(0, (s - .60) / .40); y = 2.68 - .10 * math.sin(3 * x + z) * (1 - side) + .06 * math.sin(2.3 * z) - 3.05 * side ** 1.9 ; y = min(y, 2.68 - 3.05 * b ** 1.9 + .02); y -= .10 * max(0, 1 - w / .06); y = max(y, -.42); P.append(V(x + .05 * math.sin(4 * z + u * 3) * side, y, z - .05 * math.sin(5 * x) * b)); U.append((x * (1 + .5 * side), z, .5))
    n = len(gx); F = [(r * n + c, r * n + c + 1, r * n + n + c + 1, r * n + n + c) for r in range(len(gz) - 1) for c in range(n - 1)]; k.add(P, F, [[U[i] for i in f] for f in F], 'turf', tint=1., out=Y)
    edge = np.array(P[:n]); d = np.gradient(edge, axis=0); P = []; F = []; UV = []; L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(edge, axis=0), axis=1))])   # a thick rolled edge of turf, down to the ground on both sides
    for c in range(n):
        o = unit(V(-d[c][1], d[c][0], 0)); b = .02 * math.sin(c * 2.3); base = V(edge[c][0], edge[c][1], 0); P += [base + o * .05 + V(0, 0, -.06), base + o * (.035 + b) + V(0, 0, .10), base - o * .07 + V(0, 0, .15 + b), base - o * (.17 + b) + V(0, 0, .10), base - o * .14 + V(0, 0, -.06)]
    for c in range(n - 1):
        for q in range(5): q2 = (q + 1) % 5; F.append((c*5+q, c*5+q2, c*5+5+q2, c*5+5+q)); UV.append([(L[c], q * .12, .5), (L[c], (q + 1) * .12, .5), (L[c+1], (q + 1) * .12, .5), (L[c+1], q * .12, .5)])
    e = (n - 1) * 5; F += [(0, 1, 2, 3, 4), (e + 4, e + 3, e + 2, e + 1, e)]; UV += [[(.05 * math.cos(q), .05 * math.sin(q), .5) for q in range(5)]] * 2; k.add(P, F, UV, 'turf', tint=1.)
    for x, z, y in ((-1.35, -.22, 2.50), (1.62, -.5, 2.28), (.95, -3.1, 2.45), (-1.9, -2.4, 1.6)):
        for i in range(5): a = i * TAU / 5 + x; frond(k, V(x, y, z), a, 74 + k.r(-6, 6), -40 + k.r(-8, 8), .50 * k.r(.85, 1.1), .09, 'fern_leaf', 5, 900, web=.02, sweep=.12, thick=.010, stalk=.12, fold=(.1, .45), shape=(.55, .7), UL=1., UW=.2)
paint.MATS['cave'] = [paint.plain('#2c201d', .95, .2, .3, 3)]
def hatch(k):
    """hangs from its top edge at the origin; the face towards +z is the weather side"""
    xs = course(k, -.75, .75, .30, k.rng)
    for i, (a, b) in enumerate(xs): k.plank(V((a + b) / 2, -2.05 + k.r(0, .03), .045), V((a + b) / 2, -.03, .045), (b - a) * .975, .075, 'plank', up=Z, seg=3, bev=.014, bs=2, warp=.006)
    for y in (-.32, -1.62): k.plank(V(-.73, y, .095), V(.73, y + k.r(-.02, .02), .095), .20, .055, 'beam', up=Z, seg=3, bev=.016, bs=2)
    k.plank(V(-.60, -1.50, .092), V(.60, -.44, .092), .17, .045, 'honey', up=Z, seg=3, bev=.014)   # newer brace, paler
    for x in (-.52, .52): k.plank(V(x, -.70, .128), V(x, .01, .128), .085, .014, 'iron', up=Z, seg=2, bev=.004, end='iron'); k.lathe([(.045, -.07), (.045, .07)], V(x, .0, .075), 'iron', X, 10); [k.nail(V(x, y, .135), Z, .018, 'iron', 6) for y in (-.16, -.40, -.62)]
    k.box(V(0, -1.85, .092), (.17, .17, .022), 'iron', bev=.006, end='iron'); k.torus(V(0, -1.90, .128), .070, .016, 'iron', unit(V(0, .25, 1)), 14, 6)
    [k.nail(V(x, y, .124), Z, .015, 'iron', 6) for y in (-.32, -1.62) for x in ((a + b) / 2 for a, b in xs)]
def rope_post(k):
    p = curve([V(.01, -.35, -.02), V(0, .3, 0), V(-.015, .9, .012), V(0, 1.60, 0)], 3); tube(k, p, np.interp(np.linspace(0, 1, len(p)), [0, .3, .8, 1], [.18, .155, .135, .125]), 10, 'drift_dark', 'drift_end', fl=lambda i, a: 1 + .06 * math.sin(2 * a + i * .1))
    for a, r, s in ((.4, .27, .30), (1.7, .28, .26), (2.8, .26, .32), (4.0, .28, .27), (5.2, .27, .31)): stone(k, (math.sin(a) * r, .04, math.cos(a) * r), (s, .26, s * .85), 'cairn_rock', SLAB, 3, 9, yaw=a)
    k.hoop(V(0, 1.30, 0), .143, .06, .012, 'iron', Y, 16); k.torus(V(0, 1.475, 0), .118, .030, 'iron', X, 16, 8)   # an iron ring worn smooth by rope
    k.lathe([(.022, 0), (.022, .34)], V(-.17, 1.475, 0), 'iron', X, 8)
    k.rope(curve([V(0, 1.48, -.125), V(0, 1.585, -.075), V(0, 1.625, .0), V(0, 1.585, .085), V(0, 1.47, .165), V(0, 1.22, .25), V(0, .95, .32)], 3), .026, 'ropebig', 8)
    k.ball(V(0, .93, .325), .062, 'ropebig', 9, 6); k.lathe([(.028, 0), (.036, .06), (.030, .17), (.036, .28), (.028, .34)], V(-.17, .985, .315), 'honey', X, 9)   # a bar to pull on
    k.rope(curve([V(0, .90, .33), V(.05, .62, .42), V(.10, .36, .56), V(.02, .30, .50), V(0, .25, .47)], 4), .020, 'rope', 6)
    for s in (-1, 1): k.plank(V(s * .42, .075, .40), V(s * .42, .075, 1.30), .12, .15, 'beam', seg=2, bev=.02, bs=2); k.plank(V(s * .505, .29, .44), V(s * .505, .29, 1.26), .15, .045, 'plank', up=X, seg=2, bev=.012); [k.box(V(s * .50, .20, z), (.06, .34, .075), 'beam', bev=.012) for z in (.50, 1.20)]
    for z in (.53, .69, .85, 1.01, 1.17): k.plank(V(-.50, .185, z), V(.50, .185, z), .145, .055, 'plank', seg=2, bev=.012, warp=.006)
    k.rope(curve([V(-.50, .34, .50), V(-.30, .31, .44), V(0, .27, .455), V(.30, .31, .44), V(.50, .34, .50)], 3), .018, 'rope', 6)
paint.MATS['drift_dark'] = [drift('#a87a50')]
def beacon(k):
    n = 11
    for i in range(n): a = i * TAU / n + k.r(-.06, .06); s = k.r(.88, 1.12); stone(k, (math.sin(a) * .83, .08, math.cos(a) * .83), (.47 * s, .50 * k.r(.8, 1.1), .36 * s), 'cairn_rock', SLAB, 3, 9, yaw=a + k.r(-.2, .2), tint=k.r(.86, 1.06))
    m = 16; P = [V(0, .045, 0)] + [V(math.sin(a) * r, y + .012 * math.sin(3 * a + r * 9), math.cos(a) * r) for r, y in ((.36, .04), (.72, .02)) for a in np.arange(m) / m * TAU] + [V(0, -.05, 0)]; U = [(p[0], p[2], .5) for p in P]; F = []
    for i in range(m): j = (i + 1) % m; F += [(0, 1 + i, 1 + j), (1 + i, 1 + m + i, 1 + m + j, 1 + j)]
    F += [(1 + 2 * m, 1 + m + (i + 1) % m, 1 + m + i) for i in range(m)]; k.add(P, F, [[U[i] if q < 2 * m else (U[i][0] * .05, U[i][1] * .05, .5) for i in f] for q, f in enumerate(F)], 'ash', tint=1., isl=[0] * (2 * m) + [1] * m)
def beacon_wood(k):
    for i, (y, z, r, l, o, b) in enumerate(((.075, -.16, .078, 1.12, .02, .02), (.070, .02, .072, 1.02, -.05, -.02), (.080, .20, .082, 1.16, .03, .02), (.205, -.08, .070, 1.06, -.04, .02), (.205, .11, .074, .98, .06, -.015))):
        p = curve([V(o - l / 2, y, z), V(o - l * .15, y + b * .5, z + b), V(o + l * .2, y, z - b), V(o + l / 2, y + .01, z + b * .5)], 2); tube(k, p, r * np.interp(np.linspace(0, 1, len(p)), [0, .4, 1], [1.0, 1.05, .72] if i % 2 else [.75, 1.02, 1.0]), 7, 'drift' if i % 3 else 'drift_dark', 'drift_end', fl=lambda q, a, i=i: 1 + .08 * math.sin(2 * a + i))
        if i in (1, 3): tube(k, curve([V(.15 * (i - 2), y + .02, z), V(.20 * (i - 2), y + .06, z + (.07 if i == 3 else -.05)), V(.27 * (i - 2), y + .085, z + (.12 if i == 3 else -.02))], 2), [.036, .032, .028, .024, .020], 5, 'drift', 'drift_end')
def scallop(k, at, nrm, dirn, s, mat):
    nrm = unit(nrm); d = unit(np.asarray(dirn, float) - nrm * np.dot(nrm, dirn)); x = np.cross(nrm, d); m = 11; at = np.asarray(at, float); P = [at - d * s * .5, at - d * s * .5 - nrm * .01]
    rim = [(a, 1 + (.05 if i % 2 else -.03)) for i, a in enumerate(np.linspace(-1.25, 1.25, m))]
    for q, h in ((.62, .26), (1., .02)): P += [at - d * s * .5 + (d * math.cos(a) + x * math.sin(a)) * s * q * r * (1 - .10 * abs(a)) + nrm * s * (h * (1 - .25 * abs(a)) + (.11 if i % 2 else 0) * (q < 1)) for i, (a, r) in enumerate(rim)]
    F = []
    P += P[2 + m:2 + 2 * m]; w = 2 + 2 * m
    for i in range(m - 1): F += [(0, 2 + i, 3 + i), (2 + i, 2 + m + i, 3 + m + i, 3 + i), (1, w + 1 + i, w + i)]
    F += [(0, 1, 2 + m, 2), (0, 2 + m - 1, 2 + 2 * m - 1, 1)]; U = [(np.dot(p - at, d), np.dot(p - at, x), .5 if i < 2 else 1. - ((i - 2) % m) % 2) for i, p in enumerate(P)]; k.add(P, F, [[U[i] for i in f] for f in F], mat, isl=[1 if 1 in f else 0 for f in F])
def whelk(k, at, axis, s, mat):
    i = len(k.P); prof = []; r = .30
    for t in range(5): prof += [(r * .72, t * .19 * (1 - t * .06)), (r, t * .19 * (1 - t * .06) + .07)]; r *= .70
    k.lathe([(0, -.14), (.15, -.10)] + prof + [(0, .98)], V(0, 0, 0), mat, Y, 9); a = unit(axis); ang = math.degrees(math.acos(max(-1, min(1, a[1])))); ax = np.cross(Y, a); k.P[-1] = k.P[-1] * s; turn(k, i, ax if np.linalg.norm(ax) > 1e-3 else X, ang); turn(k, i, Y, 0, move=at)
def crab_pile(k):
    """what crabs think is worth having. The middle of the top is kept clear for things from the raft"""
    n = 20; prof = ((.0, .50, 0), (.36, .49, .2), (.50, .40, .4), (.66, .22, .7), (.84, .04, .9), (.92, -.08, 1.)); P = [V(0, .50, 0)]
    for r, y, f in prof[1:]: P += [V(math.sin(a) * r * (1 + .07 * math.sin(3 * a) + .05 * math.sin(5 * a + 1)), y + (.03 * math.sin(4 * a + r * 9) if r < .8 else 0), math.cos(a) * r * (1 + .06 * math.sin(2 * a + 2))) for a in np.arange(n) / n * TAU]
    U = [(p[0] * 1.2, p[2] * 1.2, .5) for p in P]; F = []
    for i in range(n): j = (i + 1) % n; F.append((0, 1 + i, 1 + j)); F += [(1 + m * n + i, 1 + m * n + n + i, 1 + m * n + n + j, 1 + m * n + j) for m in range(len(prof) - 2)]
    P.append(V(0, -.1, 0)); U.append((0, 0, .5)); o = 1 + (len(prof) - 2) * n; m0 = len(F); F += [(len(P) - 1, o + (i + 1) % n, o + i) for i in range(n)]; k.add(P, F, [[U[i] if q < m0 else (U[i][0] * .05, U[i][1] * .05, .5) for i in f] for q, f in enumerate(F)], 'sandheap', tint=1., isl=[0] * m0 + [1] * n)
    on = lambda a, r: V(math.sin(a) * r, float(np.interp(r, [p[0] for p in prof], [p[1] for p in prof])), math.cos(a) * r); out = lambda a, u=1.1: unit(V(math.sin(a), u, math.cos(a)))
    for i, (a, r, s) in enumerate(((.2, .58, .30), (.95, .70, .24), (1.5, .52, .26), (2.3, .66, .32), (3.1, .74, .22), (3.6, .54, .27), (4.35, .70, .30), (5.0, .55, .24), (5.65, .72, .27))): scallop(k, on(a, r) + out(a) * .02, out(a, .9 + .5 * (i % 2)), V(math.sin(a + i), .6, math.cos(a + i)), s, ('shellp', 'shellc', 'shello')[i % 3])
    whelk(k, on(.6, .52) + V(0, .05, 0), V(.9, .35, .3), .36, 'shello'); whelk(k, on(2.75, .56) + V(0, .05, 0), V(-.2, .5, -.9), .42, 'shellc'); whelk(k, on(4.7, .74) + V(0, .06, 0), V(-.6, .2, .8), .30, 'shellp')
    i = len(k.P); k.lathe([(0, 0), (.052, .004), (.055, .16), (.045, .20), (.018, .24), (.017, .30), (.022, .31), (.020, .33), (0, .33)], V(0, 0, 0), 'bottle', Y, 10); turn(k, i, V(1, 0, -.6), 62, move=on(1.9, .72) + V(0, .02, 0))
    k.plank(on(5.35, .92) + V(0, -.05, 0), on(5.25, .42) + V(-.05, .22, .02), .16, .035, 'teal', up=out(5.3), seg=2, bev=.01); k.plank(on(3.95, .95) + V(0, -.04, .05), on(4.0, .46) + V(-.1, .16, 0), .12, .04, 'trim', up=out(4.), seg=2, bev=.01)
    k.torus(on(.05, .70) + V(.03, .06, 0), .20, .014, 'iron', unit(V(.2, .9, .6)), 16, 5); k.ball(on(1.2, .60) + V(0, .06, 0), .105, 'husk', 8, 6, flat=1.15); k.rope(curve([on(3.3, .92) + Y * .03, on(3.0, .64) + Y * .05, on(3.35, .50) + Y * .05, on(3.75, .60) + Y * .05, on(3.6, .86) + Y * .02], 4), .018, 'rope', 5)
def coconut(k):
    """still in its green husk, turning brown at the foot, with the stub it was torn from. Origin at its centre"""
    k.lathe([(0, -.110), (.045, -.102), (.082, -.068), (.099, -.015), (.098, .035), (.078, .075), (.042, .100), (.0, .106)], V(0, 0, 0), 'greennut', Y, 12)
    for i in range(3): a = i * TAU / 3; leaf(k, V(math.sin(a) * .008, .100, math.cos(a) * .008), V(math.sin(a), .10, math.cos(a)), Y, .075, .07, 'palm_dry', 77, cup=.1, droop=.9, thick=.010)
    k.lathe([(.017, .095), (.014, .125), (.017, .135), (0, .137)], V(0, 0, 0), 'drift_end', Y, 6)
def greennut():
    def f(n, e):
        p, z, nz = world(n); a = n.noise(p, (9,) * 3, 3); t = n.add(n.mul(n.add(z, .11), 4.5), n.mul(n.m('SUBTRACT', a, .5), .45)); col = n.ramp(t, [(.05, lin('#7a4a26')), (.26, lin('#a8742f')), (.46, lin('#a9b23a')), (.85, lin('#7fa62f'))], True)
        return dict(col=col, rough=.42, h=n.noise(p, (30, 30, 6), 2), dist=.002)
    return f
paint.MATS['greennut'] = [greennut()]
def ledge(k, h=2.9):
    """Two beds of one rock standing clear of the hill. The upper one is the wider, so it overhangs and plainly can't be walked or stepped up; its top is flat"""
    low = [(4, 5, .93), (47, 3, 1.08), (93, 7, .92), (138, 4, 1.10), (183, 6, .94), (226, 3, 1.07), (272, 5, .92), (317, 4, 1.10), (0, 90, .97), (0, -90, .95)]
    top = [(-5, -2, .97), (40, -1, 1.18), (86, -3, .98), (131, -1, 1.15), (178, -2, .97), (224, -2, 1.18), (267, -2, .97), (311, -1, 1.17), (0, 90, .95), (0, -90, .95)]
    stone(k, (0, .60, 0), (3.70, 2.50, 3.66), 'ledge_rock', low, 9, 16, tint=.93); i = len(k.P); stone(k, (.02, 1.75, .0), (3.66, 2.50, 3.62), 'ledge_rock', top, 9, 20)
    for j in (i,): k.P[j] = k.P[j] + np.array([0, 0, h - k.P[j][:, 2].max()])
    for x, z, c in ((1.12, -1.10, 6), (-1.15, -1.0, 5), (-1.15, 1.08, 4)):
        for i in range(c): a = i * TAU / c + x; frond(k, V(x, h - .02, z), a, 72 + k.r(-6, 6), -45 + k.r(-8, 8), .55 * k.r(.85, 1.1), .10, 'fern_leaf', 5, 900, web=.02, sweep=.12, thick=.010, stalk=.12, fold=(.1, .45), shape=(.55, .7), UL=1., UW=.2)
paint.MATS['ledge_rock'] = [rock('#6f4d40', '#b9825c', True, scale=1.5)]
new = {'isle_cairn': (cairn, 512), 'isle_cairn_dug': (cairn_dug, 512), 'isle_markstone': (markstone, 512), 'isle_chest': (chest, 512), 'isle_chest_open': (chest_open, 512), 'isle_coconut': (coconut, 512), 'isle_ledge': (ledge, 1024), 'isle_store': (store, 1024), 'isle_hatch': (hatch, 1024), 'isle_rope_post': (rope_post, 1024), 'isle_beacon': (beacon, 512), 'isle_beacon_wood': (beacon_wood, 512), 'isle_crab_pile': (crab_pile, 1024)}
ALL.update(new)
LOW = V(0, 3.45, .50); NUTS = (V(.02, 2.95, 1.06), V(.44, 2.96, .86), V(-.42, 2.95, .84))
def palm_low(k):
    """A young palm, in reach of someone on a friend's shoulders. Its nuts hang from bowed stalks on the open side, clear of the trunk; the nuts themselves are separate"""
    top = LOW; stem(k, [V(0, -.35, -.06), V(0, .35, 0), V(.02, 1.3, .10), V(.02, 2.2, .24), V(0, 2.9, .38), top], .185, .125, gap=.38); k.ball(top - Y * .05, .22, 'husk', 7, 4, flat=1.25)
    for i, (e0, e1, l, m, a) in enumerate(((70, -30, .84, 'palm_c', .3), (64, -40, .90, 'palm_a', 2.5), (60, -36, .84, 'palm_c', 4.4), (40, -46, 1.04, 'palm_a', .55), (34, -44, 1.0, 'palm_b', 1.75), (30, -54, 1.02, 'palm_a', 2.75), (28, -56, 1.0, 'palm_b', 3.75), (36, -44, 1.02, 'palm_a', 4.85), (38, -46, 1.0, 'palm_b', 5.85))):
        frond(k, top + V(math.sin(a), 0, math.cos(a)) * .09 + Y * (.09 if i < 3 else 0.), a, e0 + k.r(-3, 3), e1 + k.r(-4, 4), 2.45 * l, .66 * l ** .5, m, 7, {'palm_a': 1, 'palm_b': 2, 'palm_c': 3}[m], twist=k.r(-.25, .25), side=k.r(-.06, .06), fold=(.14, .42))
    frond(k, top + V(0, -.12, -.15), 3.3, -48, -90, 1.15, .27, 'palm_dry', 5, 4, twist=.3, fold=(.6, 1.1))
    for p in NUTS:
        d = unit(V(p[0] - top[0], 0, p[2] - top[2])); r = math.hypot(p[0] - top[0], p[2] - top[2]); q = curve([top + d * .10 - Y * .02, top + d * r * .55 + Y * .07, top + d * r * .94 - Y * .10, p + Y * .150], 3); tube(k, q, np.interp(np.linspace(0, 1, len(q)), [0, .8, 1], [.036, .018, .024]), 5, 'drift', 'drift_end')
ALL['isle_palm_low'] = (palm_low, 1024)
def grassp():
    root, mid, tip = lin('#3a4f1c'), lin('#647a27'), lin('#a2a13c')
    def f(n, e): p, z, nz = world(n); a = n.noise(p, (9, 9, 3), 2); return dict(col=n.ramp(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .2)), [(0, root), (.45, mid), (1., tip)], True), rough=.85, h=n.mul(a, .2), dist=.002)
    return f
paint.MATS['grass_blade'] = [grassp()]
def grass(k):
    """a tuft of tall meadow grass: few broad blades, close at the root, open at the top so one can look down between tufts"""
    n = 13
    for i in range(n):
        inner = i < 4; a = i * TAU / 4 + .4 if inner else (i - 4) * TAU / 9 + k.r(-.12, .12); d = V(math.sin(a), 0, math.cos(a)); s = np.cross(Y, d); r0 = .05 if inner else .13; r1 = (.13 if inner else .355) * k.r(.92, 1.05); h = (.50 if inner else .41) * (k.r(.94, 1.0) if inner else k.r(.86, 1.08)); w = .072 if inner else .078; sw = k.r(-.05, .05)
        A_ = d * r0 - Y * .10; M_ = d * (r0 + (r1 - r0) * .34) + Y * h * .62; T_ = d * r1 + Y * h + s * sw; P = [A_ - s * w * .8, A_ + s * w * .8]; F = []; U = [(0, -w * .8, 0), (0, w * .8, 0)]   # the two sides of a blade meet only under the ground
        for q in (1, -1):
            b = len(P); P += [M_ + s * w + d * .005 * q, M_ - s * w + d * .005 * q, T_]; U += [(.33, w, .62), (.33, -w, .62), (.56, 0, 1.)]; f = [(0, 1, b, b + 1), (b + 1, b, b + 2)]; F += f if q > 0 else [x[::-1] for x in f]
        i0 = len(k.uv); k.add(P, F, [[U[j] for j in f] for f in F], 'grass_blade', tint=1., out=None); share(k, i0, 910 + i % 2)
ALL['isle_grass'] = (grass, 512)
