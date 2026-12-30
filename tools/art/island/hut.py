"""The old hut at the cove. Somebody built it from what the sea brought: driftwood poles, planks from more than one ship, palm thatch. All parts share one origin: middle of the floor, on the ground, door towards +z."""
from models import *
from models import _w
import sites
def thatch(low, mid, high):
    """palm leaves laid in bundles: long soft streaks down the slope, dark where one course goes under the next. f = 0 at the upper edge, 1 at the tips"""
    low, mid, high = lin(low), lin(mid), lin(high)
    def f(n, e):
        a = n.noise(e.P, (1.6, 1.6, 1.6), 2); P = n.n('ShaderNodeSeparateXYZ', {0: e.P}); Q = n.n('ShaderNodeCombineXYZ', {0: n.mul(e.u, 1.1), 1: 0., 2: n.mul(e.v, 13.)}).outputs[0]; s = n.noise(Q, (1., 1., 1.), 3, .5); b = n.noise(n.n('ShaderNodeCombineXYZ', {0: n.mul(e.u, .5), 1: 3., 2: n.mul(e.v, 3.2)}).outputs[0], (1., 1., 1.), 1)
        col = n.ramp(n.add(n.add(n.mul(s, .55), n.mul(b, .35)), n.mul(e.f, .18)), [(.30, low), (.50, mid), (.70, high)], True); col = n.mix(n.mul(n.step(e.f, .45, .10), .75), col, low); return dict(col=n.mix(n.mul(e.cav, .4), col, low), rough=.88, h=n.add(n.mul(s, .8), n.mul(b, .4)), dist=.018)
    return f
paint.MATS.update({
    'thatch_old': [thatch('#5a3d25', '#a87c42', '#d0a95f')], 'thatch_new': [thatch('#5f5a26', '#b39a45', '#dfc873')], 'pole': [paint.wood('#a9713f', knots=True, seed=87)],
    'grey_teal': [paint.wood('#4f8c86', knots=False, seed=88)], 'grey_red': [paint.wood('#a4523c', knots=False, seed=89)], 'worn': [paint.wood('#a56d42', knots=True, seed=90)], 'worn2': [paint.wood('#8a5535', knots=True, seed=91)], 'fresh': [paint.wood('#cf9552', knots=True, seed=92)],
    'cloth_old': [paint.plain('#d9c39a', .85, .16, .5, 5)], 'blanket': [paint.plain('#8c3f38', .9, .18, .5, 6)], 'cup_tin': [paint.plain('#a9adad', .42, .16, .4, 6)], 'earth': [paint.plain('#3b271d', .95, .25, .6, 7)], 'score': [paint.plain('#3a2016', .9, .1, .3, 9)]})
RIDGE, EAVE, OUT = 2.84, 1.99, 2.36   # heights of the thatch's underside at x 0 and at the outer edge, and how far out that is
under = lambda x: RIDGE + (EAVE - RIDGE) * abs(x) / OUT
def poles(k, path, r0, r1, mat='pole', n=8, end='end'): p = curve([np.asarray(q, float) for q in path], 2); tube(k, p, np.linspace(r0, r1, len(p)), n, mat, end)
def lash(k, c, r, axis, n=3, mat='rope'):
    ax = unit(np.asarray(axis, float)); [k.torus(np.asarray(c, float) + ax * (i - (n - 1) / 2) * .021, r, .012, mat, ax, 10, 5) for i in range(n)]
def courses(k, sd, mat, key, bare=()):
    """five courses of leaves on one side of the roof, each hanging over the one below it"""
    rg = np.random.default_rng(5); n = 30; L = 3.96; tail = np.array([rg.uniform(.0, .16) if j % 2 else rg.uniform(-.13, -.02) for j in range(n + 1)]); drop = V(sd * OUT, EAVE - RIDGE, 0); S = np.linalg.norm(drop); d = drop / S; nr = V(sd * abs(d[1]), abs(d[0]), 0)
    for c in range(5):
        top = S * (1 - (c + 1) / 5) - .12 + (.12 if c == 4 else 0); fl = 1 if c % 2 else -1; P = []; U = []
        for j in range(n + 1):
            z = (j / n - .5) * L; a = top + .015 * math.sin(j * 1.3); b = top + S / 5 + .16 + tail[j]; lift = .030 + .017 * c; w = .018 * math.sin(j * 2.1 + c)
            for s_, h, f in ((a, lift, .0), (a, lift + .050, .02), (b * .45 + a * .55, lift + .085 + w, .45), (b, lift - .035 + .5 * w, 1.), (b, lift - .055 + .5 * w, 1.)): P.append(V(0, RIDGE, fl * z) + d * s_ + nr * h); U.append((s_ - top, j / n * L, f))
        F = []; m = 5
        for j in range(n):
            for q in range(m): q2 = (q + 1) % m; F.append((j*m+q, j*m+q2, j*m+m+q2, j*m+m+q))
        UV = [[U[q] for q in f] for f in F]
        for f in (tuple(range(m)), tuple(n*m+q for q in range(m))[::-1]): F.append(f); UV.append([(U[q][0], U[q][1] + (.0 if f[0] == 0 else 0) + 0.02 * (q % m), U[q][2]) for q in f])
        i0 = len(k.uv); k.add(P, F, UV, mat, tint=1.); share(k, i0, key)
def rafters(k, sd, mat, zs, short=()):
    for i, z in enumerate(zs):
        e = OUT - .06; x1 = sd * (short[i] if i < len(short) and short[i] else e); poles(k, [V(-sd * .10, under(0) + .0, z), V(sd * 1.1, under(1.1) - .055 + .012 * math.sin(i * 3), z + .02 * math.sin(i * 5)), V(x1, under(x1) - .05, z)], .050, .040, mat, 7)
def boards(k, org, al, y0, rows, span, mats, t=.05, h=.235, skip=(), out=1., jag=.05):
    """planks lying one over the other, up to where the roof cuts them. span(y) -> (from, to) along the wall, or None"""
    y = y0; nr = np.cross(al, Y) * out
    for i in range(rows):
        hh = h * k.r(.88, 1.12); sp = [span(y + hh * .5)] if not isinstance(span(y + hh * .5), list) else span(y + hh * .5)
        for j, ab in enumerate(sp):
            if ab is None or (i, j) in skip: continue
            a, b = ab; a += k.r(-jag, 0); b += k.r(0, jag); c = org + Y * (y + hh / 2) + nr * (.010 * (i % 2)); k.plank(c + al * a, c + al * b, hh - .012, t, mats[(i * 5 + j * 3) % len(mats)], up=nr, seg=max(1, int((b - a) / .9)), bev=.012, warp=.010, taper=.03)
            for x in (a + .11, b - .11): k.nail(c + al * x + nr * t / 2, nr, .015, h=.25)
        y += hh
OLD = ('worn', 'worn2', 'worn', 'grey_teal', 'worn2', 'worn', 'grey_red'); W = OLD
def corner(k, x, z, top, lean=0.): poles(k, [V(x, -.35, z), V(x + lean * .4, 1.0, z - lean * .2), V(x + lean, top, z)], .085, .068)
def oldhut(k):
    # floor: one plank is loose and has a model of its own; it lies over x .35 to 1.45 in the row at z .425
    for x in (-1.80, -.05, 1.75): k.plank(V(x, .045, -1.70), V(x, .045, 1.70), .13, .11, 'worn2', seg=2, bev=.014)
    rows = 12; w = 3.4 / rows
    for i in range(rows):
        z = -1.7 + w * (i + .5); cut = [(-2.0, 2.0)]
        if i == 7: cut = [(-2.0, .35), (1.45, 2.0)]
        elif i in (2, 10): cut = [(-2., -.38), (-.37, 2.)]
        elif i == 5: cut = [(-2., .72), (.73, 1.62)]   # rotted off at the open side
        elif i == 8: cut = [(-2., 1.22)]; 
        elif i == 9: cut = [(-2., -.9), (-.89, 1.34)]
        for a, b in cut: k.plank(V(a + .004, .122, z), V(b - .004, .122, z), w - .012, .055, ('worn', 'worn2', 'worn', 'worn')[(i * 3 + int(a > 0)) % 4], seg=max(1, int((b - a) / 1.1)), bev=.011, warp=.004, taper=.01); [k.nail((x, .149, z + q), Y, .013, h=.2) for x in (a + .07, b - .07) for q in (-.06, .06)]
    # posts, ridge, the plates the rafters lie on
    for x, z, l in ((-1.93, -1.63, .02), (-1.93, 1.63, -.02), (1.93, -1.63, .05), (1.93, 1.63, -.03)): corner(k, x, z, under(1.93) - .10, l)
    corner(k, 0, -1.72, 2.70); poles(k, [V(.02, 2.735, -1.98), V(-.01, 2.755, 0), V(0, 2.725, 1.98)], .070, .058); poles(k, [V(-1.95, 2.045, -1.95), V(-1.93, 2.06, 0), V(-1.95, 2.05, 1.95)], .064, .054)
    for z in (-1.66, 1.64): lash(k, (0, 2.74, z), .078, Z); lash(k, (-1.94, 2.05, z), .073, Z)
    for x in (-.68, .68): k.box(V(x, .98, 1.64), (.145, 2.26, .15), 'worn2', bev=.018, axis=1, seg=2)   # door posts: a ship's timber sawn in two
    k.plank(V(-2.02, 2.13, 1.64), V(2.02, 2.13, 1.64), .15, .13, 'worn2', bev=.018, seg=3); poles(k, [V(0, 2.16, 1.64), V(.02, 2.74, 1.64)], .055, .05); lash(k, (0, 2.70, 1.64), .062, Y, 2)
    for x in (-1.30, 1.30): k.lathe([(.020, 0), (.020, .02), (.012, .028)], (x * .52, 2.13, 1.705), 'iron', Z, 8)
    # tally marks on the post by the door, where one comes in and also inside the doorway: he counted, then stopped in the middle of a five
    for (o, ax, nr, g) in ((V(-.655, 0, 1.7155), X, Z, 5), (V(-.6070, 0, 1.655), -Z, X, 8)):
        for q in range(g):
            y = 1.62 - q * .115; m = 5 if q < g - 1 else 2
            for i in range(min(m, 4)): x = -.045 + i * .023; b = o + ax * (x + k.r(-.003, .003)) + Y * y; k.poly([b - ax * .0032 + Y * .032, b + ax * .0032 + Y * .035, b + ax * (.0032 + k.r(-.005, .005)) - Y * .034, b - ax * .0032 - Y * .031], nr, .004, 'score')
            if m == 5: b = o + Y * y - ax * .008; k.poly([b - ax * .052 - Y * .020, b - ax * .050 - Y * .027, b + ax * .050 + Y * .020, b + ax * .048 + Y * .027], nr, .0055, 'score')
    # walls
    gable = lambda half, lo=0.: (lambda y: None if y > 2.66 else (-min(half, (RIDGE - .06 - y) / (RIDGE - EAVE) * OUT), min(half, (RIDGE - .06 - y) / (RIDGE - EAVE) * OUT)))
    boards(k, V(0, 0, -1.64), X, .15, 11, gable(1.98), W, out=1., skip=((7, 0),)); boards(k, V(-1.94, 0, 0), Z, .15, 8, lambda y: [(-1.68, 1.68)] if not 1.42 < y < 1.68 else [(-1.68, -.62), (.12, 1.68)], W, out=-1.)
    for sd in (-1, 1): boards(k, V(0, 0, 1.66), X, .15, 8, (lambda y: (-1.99, -.70)) if sd < 0 else (lambda y: (.70, 1.99) if y < 1.2 or y > 1.65 else (.70, 1.42)), W, out=-1., skip=((5, 0),) if sd > 0 else (), jag=.03)
    k.plank(V(-1.55, 2.30, 1.66), V(-.06, 2.30, 1.66), .20, .045, 'worn', up=Z, seg=1, bev=.012); k.plank(V(-.95, 2.51, 1.66), V(-.06, 2.51, 1.66), .19, .045, 'grey_teal', up=Z, seg=1, bev=.012)
    # half a roof; on the other side what the last storm left
    rafters(k, -1, 'pole', (-1.80, -.62, .60, 1.82)); [poles(k, [V(-1.0 - i * .02, under(1.0) - .01, -1.94), V(-1.0, under(1.0) - .005, 1.94)], .03, .026, 'pole', 6) for i in range(1)]; courses(k, -1, 'thatch_old', 401)
    poles(k, [V(-.10, 2.83, -1.80), V(.62, 2.60, -1.80)], .05, .046); poles(k, [V(-.10, 2.83, .60), V(.30, 2.71, .60)], .05, .047); poles(k, [V(-.10, 2.83, 1.82), V(1.1, 2.42, 1.82), V(2.2, 1.99, 1.80)], .05, .04)
    b0, b1 = V(1.28, .215, .02), V(1.42, .72, -1.62); poles(k, [b0, (b0 + b1) / 2 - Y * .02, b1], .082, .070); lash(k, b0 * .82 + b1 * .18, .090, b1 - b0, 2)   # the plate of the lost side, down on the floor at one end
    # the bed
    for x in (-1.60, .20):
        for z in (-1.50, -.80): k.box(V(x, .33, z), (.09, .38 if x > 0 else .62, .09), 'worn2', bev=.012, axis=1)
    k.plank(V(-1.62, .42, -.78), V(.22, .42, -.78), .16, .05, 'worn', up=Z, seg=2, bev=.012); k.plank(V(-1.62, .42, -1.53), V(.22, .42, -1.53), .16, .05, 'worn2', up=Z, seg=2, bev=.012); k.plank(V(-1.62, .52, -1.52), V(-1.62, .52, -.80), .18, .045, 'grey_teal', up=X, seg=1, bev=.012); k.plank(V(.21, .42, -1.52), V(.21, .42, -.80), .15, .045, 'worn', up=X, seg=1, bev=.012)
    sag = lambda u, v: V(-1.58 + 1.76 * u, .505 - .060 * math.sin(math.pi * v) ** .7 * (.5 + .5 * math.sin(math.pi * u) ** .5) + .008 * math.sin(9 * u + 4 * v), -1.50 + .70 * v); k.surf(sag, 10, 6, 'cloth_old', .035, ulen=1.7, vlen=.7)   # an old sail laced over the frame
    [k.torus(V(-1.40 + i * .24, .455, -.775), .040, .0085, 'rope', X, 8, 4) for i in range(7)]; k.ball(V(-1.33, .535, -1.15), .19, 'cloth_old', 10, 6, axis=Y, flat=.40, squash=.72)
    k.surf(lambda u, v: sag(.62 + .36 * u, .04 + .92 * v) + Y * (.026 + .016 * math.sin(6 * v + 5 * u) + .010 * math.sin(11 * u)), 7, 7, 'blanket', .030, ulen=.6, vlen=.7)
    # what has come up through the floor
    for (x, z, s, key) in ((1.66, .86, .86, 0), (1.52, 1.18, .62, 1)):
        i0 = len(k.P)
        for i in range(6): a = i * TAU / 6 + .4 * key; frond(k, V(math.sin(a) * .03, -.02, math.cos(a) * .03), a, 72 if i % 2 else 56, -30 if i % 2 else -48, .80 * s * k.r(.9, 1.1), .145 * s, 'fern_leaf', 6, 410 + key, web=.02, sweep=.12, thick=.012, stalk=.12, fold=(.1, .45), shape=(.55, .7), UL=1., UW=.2)
        turn(k, i0, Y, 0, move=(x, .04, z))
def oldhut_wall(k):
    boards(k, V(1.94, 0, 0), Z, .15, 8, lambda y: (-1.62, 1.62), ('fresh', 'fresh', 'worn', 'fresh', 'grey_red', 'fresh'), out=1., jag=.04); poles(k, [V(1.90, .1, -.02), V(1.89, 1.1, 0), V(1.90, 2.0, .01)], .055, .048, 'fresh'); lash(k, (1.90, 1.93, 0), .056, Y)
def oldhut_roof(k):
    poles(k, [V(1.95, 2.045, -1.95), V(1.93, 2.06, 0), V(1.95, 2.05, 1.95)], .064, .054, 'fresh'); [lash(k, (1.94, 2.05, z), .073, Z) for z in (-1.66, 1.64)]; rafters(k, 1, 'fresh', (-1.76, -.60, .64, 1.86)); poles(k, [V(1.0, under(1.0) - .01, -1.94), V(1.0, under(1.0) - .005, 1.94)], .03, .026, 'fresh', 6); courses(k, 1, 'thatch_new', 402)
    n = 14   # leaves folded over the ridge
    for i in range(n): z = -1.96 + 3.92 * i / (n - 1); k.sweep([V(-.40, under(.40) + .135, z + .03), V(-.15, under(.15) + .175, z), V(.15, under(.15) + .175, z), V(.40, under(.40) + .135, z - .03 * (i % 3))], rect(.33, .035, .010), 'thatch_new', up=Y, end='thatch_new')
def oldhut_door(k):
    x = .012
    for i, w in enumerate((.29, .25, .30, .238)): k.plank(V(x + w / 2, .0 + .012 * (i % 2), 0), V(x + w / 2, 1.90 - .018 * ((i * 2) % 3), 0), w - .010, .045, ('fresh', 'worn', 'fresh', 'grey_teal')[i], up=Z, seg=2, bev=.012, warp=.004); x += w
    for y in (.32, 1.55): k.plank(V(.04, y, -.042), V(1.06, y, -.042), .13, .040, 'worn2', up=-Z, seg=1, bev=.010); [k.nail((q, y + (.02 if j % 2 else -.02), .0225), Z, .014, h=.25) for j, q in enumerate((.15, .42, .70, .95))]; k.torus(V(.0, y, -.03), .055, .014, 'rope', Y, 10, 5); k.torus(V(.0, y + .03, -.03), .055, .014, 'rope', Y, 10, 5)
    k.plank(V(.10, .40, -.042), V(1.0, 1.47, -.042), .11, .036, 'worn', up=-Z, seg=1, bev=.010); k.rope([V(.97, 1.08, .0), V(.97, 1.07, .05), V(.975, 1.00, .075), V(.97, .93, .05), V(.97, .92, .0)], .014, 'rope', 7)
def oldhut_shelf(k):
    k.plank(V(-.5, -.018, .125), V(.5, -.018, .125), .25, .036, 'worn', seg=2, bev=.010, warp=.003)
    for x in (-.34, .34): k.poly([V(x, -.036, .004), V(x, -.036, .215), V(x, -.075, .20), V(x, -.20, .035), V(x, -.20, .004)], X, .040, 'worn2', grain=Z, bev=.006)
    for x, z, y0, tip in ((-.385, .115, .0, 0), (-.255, .150, .0, 1)):   # two cups; the second one has a dent and hardly any wear
        i0 = len(k.P); k.lathe([(0, 0), (.036, 0), (.038, .004), (.041, .074), (.0435, .078), (.041, .080), (.0375, .074), (.035, .008), (0, .007)], (x, y0, z), 'cup_tin', n=14); k.sweep([V(x + .038, y0 + .062, z), V(x + .066, y0 + .060, z), V(x + .070, y0 + .036, z), V(x + .037, y0 + .020, z)], rect(.013, .005, .001), 'cup_tin', up=Z, end='cup_tin'); turn(k, i0, Y, 40 if tip else 150, at=(x, 0, z))
def oldhut_board(k):
    k.plank(V(-.545, .0275, 0), V(.545, .0275, 0), .268, .055, 'worn', seg=2, bev=.011, warp=.003, taper=.01); [k.lathe([(.012, 0), (.012, .003), (.006, .0045)], (x, .0545, z), 'score', n=7) for x in (-.47, .47) for z in (-.06, .06)]   # holes where the nails were
def oldhut_hollow(k):
    a, b, d = .45, .12, .20; o = .035   # a trough of dug earth, seen from inside
    P = [V(x, y, z) for x, y, z in ((-a, 0, -b), (a, 0, -b), (a, 0, b), (-a, 0, b), (-a + .05, -d, -b + .025), (a - .04, -d + .02, -b + .02), (a - .05, -d, b - .025), (-a + .06, -d + .015, b - .02))]; q = [p + V(np.sign(p[0]) * o, 0 if p[1] > -.01 else -o, np.sign(p[2]) * o) for p in P]; P += q
    ins = [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]; F = ins + [tuple(i + 8 for i in f[::-1]) for f in ins] + [(i, i + 8, (i + 1) % 4 + 8, (i + 1) % 4) for i in range(4)]
    k.add(P, F, [[(P[i][0], P[i][1] + P[i][2], .5) for i in f] for f in F], 'earth', tint=1., isl=list(range(len(F))))
ALL.update({'isle_oldhut': (oldhut, 2048), 'isle_oldhut_wall': (oldhut_wall, 1024), 'isle_oldhut_roof': (oldhut_roof, 1024), 'isle_oldhut_door': (oldhut_door, 512), 'isle_oldhut_shelf': (oldhut_shelf, 512), 'isle_oldhut_board': (oldhut_board, 512), 'isle_oldhut_hollow': (oldhut_hollow, 512)})
