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
def rosette(deep, main, tip, rib):
    """seven leaves round one twig, painted on a star. f = 0 along a leaf's rib, 1 in the gap to the next; u, v lie flat, 1 at the points"""
    deep, main, tip, rib = lin(deep), lin(main), lin(tip), lin(rib)
    def f(n, e):
        R = n.m('SQRT', n.add(n.mul(e.u, e.u), n.mul(e.v, e.v))); a = n.noise(e.P, (3., 3., 3.), 2); x = n.add(R, n.mul(n.m('SUBTRACT', a, .5), .35)); col = n.ramp(x, [(.08, deep), (.48, main), (.95, tip)], True)
        col = n.mix(n.mul(n.step(e.f, .52, .95), .85), col, deep); vein = n.step(n.m('ABSOLUTE', n.m('SINE', n.mul(n.m('SUBTRACT', n.mul(R, 7.), n.mul(e.f, 1.6)), math.pi))), .22, .04); col = n.mix(n.mul(vein, .22), col, deep); w = n.step(e.f, .10, .05); col = n.mix(n.mul(w, .75), col, rib)
        return dict(col=col, rough=.62, h=n.add(n.mul(n.step(e.f, .5, 1.), -.9), n.add(n.mul(vein, -.25), n.mul(w, .3))), dist=.014)
    return f
def tallp():
    root, mid, tip = lin('#2d5422'), lin('#5b8d2f'), lin('#b9bd4c')
    def f(n, e): a = n.noise(e.P, (6, 6, 6), 2); return dict(col=n.ramp(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .2)), [(0, root), (.45, mid), (1., tip)], True), rough=.75, h=n.mul(a, .2), dist=.002)
    return f
paint.MATS.update({
    'ros_a': [rosette('#184d2d', '#378a38', '#7fb843', '#a5c95a')], 'ros_b': [rosette('#236034', '#58a63c', '#b3ca4a', '#cfdd72')], 'ros_old': [rosette('#133f2c', '#28733a', '#62a243', '#8dba55')], 'tall_blade': [tallp()],
    'jungle_bark': [bark('#9a6844', '#4a2b20', .35)], 'old_bark': [bark('#8f6248', '#3f2620', .55, 1.6, .9)], 'log_bark': [bark('#8d5c3c', '#40261c', .9, .8, .1)], 'log_end': [paint.endg('#c08a55')],
    'tree_mass': [mass('#15442f', '#2a7638', '#6fae40')], 'old_mass': [mass('#123d33', '#23683a', '#5c9c42')],
    'big_leaf': [leafy('#d6e27c', '#1a6440', '#2f9448', '#86c24c', 1., 6., .62, .8)], 'big_stalk': [paint.plain('#7fae4a', .5, .2, .5, 5)], 'shelf': [paint.plain('#d98f45', .7, .25, .5, 8)],
})
def shrink(k, i0, s):
    """keep a long part inside its own patch of the paint"""
    for i in range(i0, len(k.uv)): k.uv[i] = [(u[0] * s, *u[1:]) for u in k.uv[i]]
def bough(k, path, r0, r1, n, mat, cuts=3): p = curve([np.asarray(q, float) for q in path], cuts); i0 = len(k.uv); tube(k, p, np.linspace(r0, r1, len(p)), n, mat); L = np.linalg.norm(np.diff(p, axis=0), axis=1).sum(); shrink(k, i0, min(1, 6 / L))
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
ALL.update({'isle_trunk': (fallen, 1024)})
