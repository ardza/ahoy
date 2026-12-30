"""What grows on the bigger island: broad trees, big leaves, tall grass, the old tree and a trunk that fell across the stream."""
from models import *
from models import _w
import sites
def bark(c, deep, moss=0., scale=1., root=.5):
    """painted bark: long soft plates with dark seams, warmer where light falls, moss on what looks up"""
    c, d = lin(c), lin(deep)
    def f(n, e):
        p, z, nz = world(n); s = 1 / scale; ang = n.mul(e.f, math.tau); R = n.n('ShaderNodeCombineXYZ', {0: n.m('COSINE', ang), 1: n.m('SINE', ang), 2: n.mul(e.u, .30 * s)}).outputs[0]   # round the trunk without a join
        a = n.noise(R, (2.6, 2.6, 2.6), 3, .5); b = n.noise(p, (1.3 * s,) * 3, 2); seam = n.step(n.m('ABSOLUTE', n.m('SUBTRACT', n.noise(R, (3.4, 3.4, 2.2), 2, off=(5, 2, 1)), .5)), .050, .012)
        col = n.ramp(n.add(n.mul(a, .6), n.mul(b, .4)), [(.32, mul(c, .66, .05)), (.5, c), (.68, mul(c, 1.34))], True); col = n.mix(n.mul(seam, .72), col, d); col = n.mix(n.mul(n.step(z, root, -.05), .5), col, d); col = n.mix(n.mul(e.cav, .5), col, mul(d, .7))
        if moss: m = n.mul(n.step(n.add(nz, n.mul(n.m('SUBTRACT', b, .5), 1.4)), .74 - .4 * moss, .92 - .4 * moss), .95); col = n.mix(m, col, n.ramp(n.noise(p, (4, 4, 4), 3), [(.3, lin('#33702f')), (.55, lin('#6d9c38')), (.75, lin('#a6bb4b'))], True))
        return dict(col=col, rough=.82, h=n.add(n.mul(seam, -.9), n.mul(a, .4)), dist=.022 * scale)
    return f
def mass(low, mid, high):
    """a billow of small leaves seen as one: dark under, sunlit on top. f = 0 below, 1 above"""
    low, mid, high = lin(low), lin(mid), lin(high)
    def f(n, e): a = n.noise(e.P, (2.6,) * 3, 3, .55); b = n.n('ShaderNodeTexVoronoi', {'Vector': e.P, 'Scale': 6.5}).outputs[0]; x = n.add(e.f, n.add(n.mul(n.m('SUBTRACT', a, .5), .5), n.mul(n.m('SUBTRACT', b, .35), -.42))); return dict(col=n.ramp(x, [(.12, low), (.50, mid), (.92, high)], True), rough=.72, h=n.mul(b, -.8), dist=.05)
    return f
paint.MATS.update({
    'jungle_bark': [bark('#9a6844', '#4a2b20', .35)], 'old_bark': [bark('#8f6248', '#3f2620', .55, 1.6, .9)], 'log_bark': [bark('#8d5c3c', '#40261c', .9, .8, .1)], 'log_end': [paint.endg('#c08a55')],
    'tree_mass': [mass('#15442f', '#2a7638', '#6fae40')], 'old_mass': [mass('#123d33', '#23683a', '#5c9c42')],
    'tree_leaf': [leafy('#a9cc5a', '#1b6236', '#3a943c', '#8dc046', 1., 5., .5)], 'tree_leaf2': [leafy('#c3d865', '#2a773a', '#5aac3f', '#b4cb4b', 1., 5., .5)], 'old_leaf': [leafy('#9cc25c', '#17553a', '#2d8040', '#6fae45', 1., 5., .5)],
    'big_leaf': [leafy('#d6e27c', '#1a6440', '#2f9448', '#86c24c', 1., 6., .42, .8)], 'big_stalk': [paint.plain('#7fae4a', .5, .2, .5, 5)], 'shelf': [paint.plain('#d98f45', .7, .25, .5, 8)],
})
def shrink(k, i0, s):
    """keep a long part inside its own patch of the paint"""
    for i in range(i0, len(k.uv)): k.uv[i] = [(u[0] * s, *u[1:]) for u in k.uv[i]]
def billow(k, at, size, mat, n=8, m=5, yaw=0.):
    """closed, uneven cushion of leaves; flat below, full above"""
    at = np.asarray(at, float); size = np.asarray(size, float) / 2; P = [at - Y * size[1] * .55]
    for i in range(1, m):
        t = math.pi * i / m; y = -math.cos(t); r = math.sin(t) ** .72
        for j in range(n): a = (j + .5 * (i % 2)) / n * TAU + yaw; w = r * (1 + .10 * math.sin(3 * a + 1.7 * i)); P.append(at + V(math.sin(a) * w * size[0], (y * .55 if y < 0 else y) * size[1], math.cos(a) * w * size[2]))
    P.append(at + Y * size[1]); F = []; UV = []; u = lambda i, j: (((j + .5 * (i % 2)) / n) * size[0] * 4 * .6, i / m * size[1] * 2.4 * .6, i / m); q = lambda i, j: 1 + (i - 1) * n + j % n
    for j in range(n): F += [(0, q(1, j), q(1, j + 1)), (len(P) - 1, q(m - 1, j + 1), q(m - 1, j))]; UV += [[(u(1, j + .5)[0], 0, 0), u(1, j), u(1, j + 1)], [(u(m - 1, j + .5)[0], size[1] * 2.4 * .6, 1), u(m - 1, j + 1), u(m - 1, j)]]
    for i in range(1, m - 1):
        o = i % 2; f = [((i, j), (i + 1, j + o), (i, j + 1)) for j in range(n)] + [((i, j + 1), (i + 1, j + o), (i + 1, j + 1 + o)) for j in range(n)]
        F += [tuple(q(*c) for c in t) for t in f]; UV += [[u(*c) for c in t] for t in f]
    k.add(P, F, UV, mat, tint=1.)
def sprays(k, blobs, count, L, W, mats, keys):
    """leaves standing out of the billows, most of them round the rims, where they break the outline"""
    big = sum(b[1][0] * b[1][2] for b in blobs); c0 = sum((np.asarray(b[0], float) for b in blobs)) / len(blobs)
    for at, size in blobs:
        for i in range(max(3, round(count * size[0] * size[2] / big))):
            a = i * GOLD + at[0]; el = math.radians((-6, 22, 8, 50, 14)[i % 5]); d = V(math.cos(el) * math.sin(a), math.sin(el), math.cos(el) * math.cos(a)); b = np.asarray(at, float) + d * np.asarray(size) / 2 * .80; o = b - c0
            if np.dot(V(o[0], 0, o[2]), V(d[0], 0, d[2])) < -.25 and el < .6: continue   # hidden inside the crown
            m = i % 3 == 0; leaf(k, b, d + Y * .18, Y + d * .2, L * k.r(.85, 1.15), W * k.r(.9, 1.1), mats[m], keys[m], droop=.38, thick=.03)
def bough(k, path, r0, r1, n, mat, cuts=3): p = curve([np.asarray(q, float) for q in path], cuts); i0 = len(k.uv); tube(k, p, np.linspace(r0, r1, len(p)), n, mat); L = np.linalg.norm(np.diff(p, axis=0), axis=1).sum(); shrink(k, i0, min(1, 6 / L))
def jungle_tree(k):
    hs = [-.35, .0, .28, .75, 1.6, 3.1, 4.7, 6.0]; path = [V(.10 * math.sin(h * .7), h, .12 * math.sin(h * .5 + .6) - .068) for h in hs]; foot = [1.4, 1.16, .76, .34, .11, .04, .02, .0]   # five roots, standing out like planks
    i0 = len(k.uv); tube(k, path, [.30, .29, .27, .26, .245, .23, .21, .15], 10, 'jungle_bark', fl=lambda i, a: 1 + foot[i] * max(0, math.cos(5 * a)) + .03 * math.sin(3 * a)); shrink(k, i0, .95)
    blobs = [((.15, 7.55, .10), (3.1, 1.9, 3.0)), ((1.35, 6.45, .55), (2.4, 1.45, 2.3)), ((-1.25, 6.75, .75), (2.5, 1.5, 2.3)), ((-.85, 6.15, -1.25), (2.4, 1.35, 2.2)), ((.95, 6.95, -1.20), (2.3, 1.45, 2.2)), ((.30, 5.75, 1.55), (1.9, 1.1, 1.7))]
    for i, (at, s) in enumerate(blobs): billow(k, at, s, 'tree_mass', 8, 5, i * .7)
    for b in (1, 2, 3, 5): at = np.asarray(blobs[b][0]); s = path[5] + Y * (.2 if b == 5 else .5 + .22 * b); bough(k, [s, (s + at) / 2 + V(at[0], 0, at[2]) * .10 - Y * .25, at - Y * .2], .115, .06, 5, 'jungle_bark', 1)
    sprays(k, blobs, 34, .86, .44, ('tree_leaf', 'tree_leaf2'), (301, 302))
def bigleaf(k):
    for i in range(7):
        inner = i < 2; a = i * GOLD * 1.02 + .3; d = V(math.sin(a), 0, math.cos(a)); s = np.cross(Y, d); h = 1.02 if inner else .60 + .10 * (i % 3); r = .10 if inner else .30; L = .62 if inner else .60; W = .50 if inner else .54; el = math.radians(34 if inner else 12)
        b = d * r + Y * h; g = d * .035 - Y * .06; mid = g * .45 + b * .55 + Y * .05 - d * .05; P = []; F = []; U = []
        for q, w in ((g, .022), (mid, .018), (b + d * .06, .010)): P += [q + s * w, q - s * w * .5 + d * w, q - s * w * .5 - d * w]
        for j in range(2):
            for m in range(3): F.append((j*3+m, j*3+(m+1)%3, j*3+3+(m+1)%3, j*3+3+m)); U.append([(j*.3, m*.03, .5), (j*.3, m*.03+.03, .5), (j*.3+.3, m*.03+.03, .5), (j*.3+.3, m*.03, .5)])
        F += [(2, 1, 0), (6, 7, 8)]; U += [[(0, .1, .5), (0, .13, .5), (.03, .1, .5)]] * 2; i0 = len(k.uv); k.add(P, F, U, 'big_stalk', tint=1.); share(k, i0, 312)
        t = d * math.cos(el) + Y * math.sin(el); up = np.cross(t, s); up = up if up[1] > 0 else -up; dr = .42 if inner else .62; pt = lambda u, x, z: b + t * L * u + s * x * W + up * (z - dr * L * max(0, u) ** 2)
        rim = [(-.10, .20), (.10, .47), (.42, .50), (.76, .27)]; R = [pt(0, 0, 0)] + [pt(u, -x, .16 * x) for u, x in rim] + [pt(1.02, 0, 0)] + [pt(u, x, .16 * x) for u, x in rim[::-1]]; Ur = [(.1, 0, 0)] + [(u + .1, -x, 1) for u, x in rim] + [(1.1, 0, .9)] + [(u + .1, x, 1) for u, x in rim[::-1]]   # heart shaped
        P = R + R[1:] + [pt(.42, 0, .010), pt(.42, 0, -.010)]; U0 = Ur + Ur[1:] + [(.52, 0, 0)] * 2; F = []; lo = lambda q: q + 9 if q else 0
        for j in range(10): j2 = (j + 1) % 10; F += [(j, j2, 19), (lo(j2), lo(j), 20)]
        i0 = len(k.uv); k.add(P, F, [[U0[q] for q in f] for f in F], 'big_leaf', tint=1.); share(k, i0, 311)
def tallgrass(k):
    for i in range(10):
        inner = i < 4; a = i * TAU / 4 + .5 if inner else (i - 4) * TAU / 6 + k.r(-.2, .2); d = V(math.sin(a), 0, math.cos(a)); s = np.cross(Y, d); r0 = .04 if inner else .11; r1 = (.15 if inner else .37) * k.r(.92, 1.08); h = .90 * (k.r(.90, 1.) if inner else k.r(.66, .86)); w = .060; sw = k.r(-.08, .08)
        A_ = d * r0 - Y * .10; M_ = d * (r0 + (r1 - r0) * .30) + Y * h * .60; T_ = d * r1 + Y * h + s * sw; P = [A_ - s * w * .8, A_ + s * w * .8]; F = []; U = [(0, -w * .8, 0), (0, w * .8, 0)]
        for q in (1, -1): b = len(P); P += [M_ + s * w + d * .005 * q, M_ - s * w + d * .005 * q, T_]; U += [(.55, w, .62), (.55, -w, .62), (.92, 0, 1.)]; f = [(0, 1, b, b + 1), (b + 1, b, b + 2)]; F += f if q > 0 else [x[::-1] for x in f]
        i0 = len(k.uv); k.add(P, F, [[U[j] for j in f] for f in F], 'grass_blade', tint=1., out=None); share(k, i0, 920 + i % 2)
def old_tree(k):
    hs = [-.4, 0, .5, 1.1, 1.9, 2.9, 4.0, 5.1, 6.0]; path = [V(.16 * math.sin(h * .6), h, .14 * math.sin(h * .45 + 1) - .118) for h in hs]; flare = [.62, .55, .30, .14, .06, .03, .02, .05, .10]
    i0 = len(k.uv); tube(k, path, [1.05, 1.03, .98, .93, .88, .84, .80, .74, .55], 22, 'old_bark', fl=lambda i, a: 1 + flare[i] * max(0, math.cos(7 * a + .5)) + .07 * math.sin(5 * a + i * .5) + .05 * math.sin(3 * a - i * .35)); shrink(k, i0, .95)
    for a, L, w in ((.2, 3.1, .5), (1.15, 2.5, -.5), (2.0, 3.3, .35), (3.0, 2.6, .5), (3.85, 3.2, -.4), (4.75, 2.5, .4), (5.6, 2.9, -.45)):
        d = V(math.sin(a), 0, math.cos(a)); s = V(d[2], 0, -d[0]); bough(k, [d * .55 + Y * 1.35, d * 1.02 + Y * .55, d * 1.6 + s * w * .3 + Y * .24, d * L * .8 + s * w + Y * .10, d * L + s * w * 1.5 - Y * .22], .34, .10, 7, 'old_bark', 1)
    blobs = [((.2, 10.7, .1), (5.2, 2.7, 5.0)), ((2.6, 8.7, .9), (3.9, 2.2, 3.6)), ((-2.5, 9.2, 1.2), (4.0, 2.3, 3.8)), ((-1.7, 8.2, -2.5), (3.8, 2.1, 3.6)), ((1.7, 9.4, -2.4), (3.9, 2.3, 3.7)), ((.5, 7.6, 3.0), (3.4, 1.8, 3.0)), ((3.1, 7.2, -1.4), (2.6, 1.4, 2.4)), ((-3.3, 7.0, -.4), (2.4, 1.4, 2.4))]
    for i, (at, s) in enumerate(blobs): billow(k, at, s, 'old_mass', 11, 6, i * .9)
    for i in range(1, 8): at = np.asarray(blobs[i][0]); s = path[7] + V(at[0], 0, at[2]) * .12 - Y * (.1 + .12 * (i % 3)); bough(k, [s, s * .55 + at * .45 - Y * .55 + V(at[2], 0, -at[0]) * .08, at - Y * .35], .34 if i < 6 else .24, .13, 7, 'old_bark', 2)
    bough(k, [path[7], path[8] + Y * 1.2, V(.2, 9.6, .1)], .52, .25, 8, 'old_bark', 1); sprays(k, blobs, 96, 1.02, .50, ('old_leaf', 'tree_leaf'), (321, 322))
    for x, z, y in ((1.9, 1.5, 7.0), (-1.7, 2.0, 7.4), (-2.5, -1.4, 6.6), (2.7, -.6, 6.8), (.7, -2.6, 7.2)):   # roots that hang down from the boughs, not yet at the ground
        e = 3.0 + .9 * abs(math.sin(x * 9)); bough(k, [V(x, y, z), V(x * 1.03 + .06, (y + e) / 2, z * 1.02), V(x * 1.02, e, z * 1.04)], .055, .022, 4, 'old_bark', 1)
def fallen(k):
    xs = [-4.0, -3.86, -3.3, -2.2, -1.0, .2, 1.4, 2.6, 3.5, 3.92, 4.0]; path = [V(x, .37 + .012 * math.sin(x * 1.3), .06 * math.sin(x * .8)) for x in xs]; rad = [.36, .42, .41, .405, .40, .395, .39, .385, .38, .37, .31]; i0 = len(k.uv)
    fl = lambda i, a: (1 + .035 * math.sin(4 * a + i * .7)) * (.86 + .14 * abs(math.cos(a)) if math.sin(a) > 0 else .93)   # worn flat along the top
    tube(k, path, rad, 14, 'log_bark', 'log_end', fl=fl); shrink(k, i0, .8)
    for x, a, L in ((-1.7, 1.15, .42), (1.9, -1.25, .50), (2.9, 1.5, .22)):   # what is left of its boughs, all below the walking line
        d = unit(V(.35, math.cos(a) * .45, math.sin(a))); b = V(x, .36, .20 * np.sign(a)); tube(k, [b, b + d * (L * .6 + .15), b + d * (L + .15)], [.13, .10, .085], 7, 'log_bark', 'log_end')
    for x, y, s, r in ((-.6, .42, 1, .13), (-.38, .30, 1, .10), (-.75, .24, 1, .08), (.9, .40, -1, .12), (1.12, .29, -1, .09)):   # bracket fungus, in the shade under the edge
        n = 7; a = np.linspace(0, math.pi, n); z0 = s * .33; P = [V(x, y, z0)] + [V(x + r * math.cos(q), y + .012, z0 + s * r * 1.15 * math.sin(q)) for q in a] + [V(x, y - .055, z0)]; F = []
        for j in range(1, n): F += [(0, j, j + 1), (n + 1, j + 1, j)]
        F += [(0, n + 1, 1), (0, n, n + 1)]; k.add(P, F, [[(P[q][0] - x, P[q][2] - z0, min(1, np.hypot(P[q][0] - x, P[q][2] - z0) / r)) for q in f] for f in F], 'shelf', tint=1.)
ALL.update({'isle_jungle_tree': (jungle_tree, 1024), 'isle_bigleaf': (bigleaf, 512), 'isle_tallgrass': (tallgrass, 512), 'isle_old_tree': (old_tree, 2048), 'isle_trunk': (fallen, 1024)})
