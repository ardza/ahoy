"""Shapes and paint for the first island and the things afloat beside it. Metres, x right, y up, z forward; origin on the ground
(or at the waterline for sea_*). Shared helpers come from tools/art/ship: this folder only adds plants, rocks and water."""
import os, sys, math, numpy as np
sys.path.append(os.path.normpath(os.path.dirname(os.path.abspath(__file__)) + '/../ship'))
import paint
from kit import Kit, V, unit, curve, smooth, rect, ring, to_bl
from parts import cask
from paint import lin, mul
TAU = math.tau; X, Y, Z = V(1, 0, 0), V(0, 1, 0), V(0, 0, 1)
GOLD = 2.39996
# ------------------------------------------------------------------ paint
def world(n):
    g = n.n('ShaderNodeNewGeometry'); return g.outputs['Position'], n.n('ShaderNodeSeparateXYZ', {0: g.outputs['Position']}).outputs[2], n.n('ShaderNodeSeparateXYZ', {0: g.outputs['Normal']}).outputs[2]
def leafy(rib, deep, main, tip, ulen=1., veins=9., rough=.55, lean=1.1, dry=None):
    """broad painted leaf: pale rib, deep green beside it, warmer towards the rim and the point. f runs 0 at the rib to 1 at the rim"""
    rib, deep, main, tip = lin(rib), lin(deep), lin(main), lin(tip)
    def f(n, e):
        a = n.noise(e.P, (1.3, 1.3, 2.6), 2); along = n.mul(e.u, 1. / ulen); x = n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .30))
        col = n.ramp(x, [(.0, deep), (.40, main), (.78, mul(main, 1.16, .06)), (1., tip)], True)
        col = n.mix(n.mul(n.step(along, .62, 1.0), .55), col, tip); col = n.mix(n.mul(n.step(along, .25, .0), .45), col, deep)
        s = n.m('ABSOLUTE', n.m('SINE', n.mul(n.m('SUBTRACT', n.mul(along, veins), n.mul(e.f, lean)), math.pi))); vein = n.step(s, .20, .02)
        col = n.mix(n.mul(vein, .30), col, deep); r = n.step(e.f, .085, .05); col = n.mix(r, col, rib)
        if dry: col = n.mix(n.mul(n.step(n.noise(e.P, (3., 3., 7.), 3), .58, .66), n.step(e.f, .35, .9)), col, lin(dry))
        return dict(col=col, rough=n.add(rough, n.mul(a, .12)), h=n.add(n.mul(vein, -.45), n.mul(r, .5)), dist=.010)
    return f
def trunk(c, ringc, gap):
    c, d = lin(c), lin(ringc)
    def f(n, e):
        a = n.noise(e.P, (2.2, 2.2, 2.2), 3); b = n.noise(e.P, (3., 3., 16.), 2); q = n.m('FRACT', n.add(n.mul(e.u, 1. / gap), n.mul(n.m('SUBTRACT', n.noise(e.P, (1.7, 1.7, 2.6), 1), .5), .30)))
        col = n.ramp(n.add(n.mul(a, .65), n.mul(b, .35)), [(.32, mul(c, .70, .06)), (.5, c), (.68, mul(c, 1.30))], True)
        k = n.step(n.m('PINGPONG', n.add(q, .5), .5), .10, .02) if False else n.m('MAXIMUM', n.step(q, .88, 1.), n.step(q, .07, .0)); hi = n.mul(n.step(q, .62, .80), n.step(q, .92, .84))
        col = n.mix(n.mul(hi, .45), col, mul(c, 1.55)); col = n.mix(n.mul(k, .80), col, d); col = n.mix(n.mul(e.cav, .4), col, mul(d, .6))
        return dict(col=col, rough=.78, h=n.add(n.mul(k, -.9), n.mul(b, .35)), dist=.016)
    return f
def rock(low, high, moss=None, wet=False, scale=1.):
    """painted stone: broad warm patches in slanting beds, sun-bleached on the shoulders, darker where it meets the ground. f = how near an arris is"""
    low, high = lin(low), lin(high)
    def f(n, e):
        p, z, nz = world(n); s = 1 / scale; a = n.noise(p, (1.5 * s,) * 3, 3, .5); b = n.noise(p, (5 * s,) * 3, 2, .5); sep = n.n('ShaderNodeSeparateXYZ', {0: p})
        bed = n.m('SINE', n.mul(n.add(n.add(z, n.mul(sep.outputs[0], .22)), n.mul(a, .35 * scale)), 17. * s)); x = n.add(n.add(n.mul(a, .55), n.mul(b, .15)), n.add(n.mul(n.step(nz, -.2, .95), .30), n.mul(bed, .035)))
        col = n.ramp(x, [(.30, mul(low, .80)), (.46, n and tuple(np.array(low) * .45 + np.array(high) * .55)), (.62, high), (.80, mul(high, 1.32, .02))], True)
        col = n.mix(n.mul(n.step(e.f, .55, .95), .50), col, mul(high, 1.55)); crack = n.mul(0. if True else n.step(n.m('ABSOLUTE', n.m('SUBTRACT', n.noise(p, (1.9 * s, 1.9 * s, 1.1 * s), 1, off=(3, 1, 7)), .5)), .016, .004), .8); col = n.mix(n.mul(crack, .7), col, mul(low, .35))
        col = n.mix(n.mul(n.step(z, .16 * scale, -.02), .55), col, lin('#4a3230') if not wet else lin('#2f2a30'))
        if moss: m = n.mul(n.step(nz, .45, .80), n.step(n.noise(p, (2.6 * s,) * 3, 3, .55, (5, 5, 5)), .47, .53)); col = n.mix(m, col, n.mix(b, lin('#4f8a3a'), lin('#9cb544')))
        rough = n.add(.74, n.mul(b, .12)) if not wet else n.add(.30, n.mul(n.step(z, .05, .22), .42))
        return dict(col=n.mix(n.mul(e.cav, .35), col, mul(low, .3)), rough=rough, h=n.add(n.add(n.mul(b, .8), n.mul(crack, -.8)), n.mul(bed, .10)), dist=.018)
    return f
def water():
    """clear fresh pool: pale over the stones at the rim, blue-green in the middle, rings going out from where it falls. f = 0 middle, 1 rim"""
    def f(n, e):
        p, z, nz = world(n); sep = n.n('ShaderNodeSeparateXYZ', {0: p}); a = n.noise(p, (2.4, 2.4, 2.4), 2); dx = n.m('SUBTRACT', sep.outputs[0], 0.); dy = n.m('SUBTRACT', sep.outputs[1], .44)   # blender y = -z
        d = n.m('SQRT', n.add(n.mul(dx, dx), n.mul(dy, dy))); w = n.m('SINE', n.mul(n.add(d, n.mul(a, .05)), 42.)); rings = n.mul(n.step(w, .80, .97), n.step(d, .75, .18))
        col = n.ramp(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .25)), [(.0, lin('#0f8fa6')), (.45, lin('#1fb4bd')), (.80, lin('#6fd9cf')), (1., lin('#c4efdc'))], True)
        col = n.mix(n.mul(rings, .60), col, lin('#e6fbf3')); foam = n.step(n.add(d, n.mul(n.noise(p, (9, 9, 9), 2), .10)), .23, .17); col = n.mix(foam, col, lin('#f4fffa'))
        return dict(col=col, rough=n.add(.08, n.mul(foam, .5)), h=n.add(n.mul(w, .35), n.mul(n.noise(p, (3.5, 3.5, 3.5), 2), .8)), dist=.010)
    return f
def fall():
    def f(n, e):
        s = n.noise(n.n('ShaderNodeCombineXYZ', {0: n.mul(e.f, 9.), 1: 0., 2: n.mul(e.u, 1.6)}).outputs[0], (1, 1, 1), 2)
        return dict(col=n.ramp(s, [(.36, lin('#39bcc4')), (.5, lin('#9fe6e2')), (.62, lin('#f4fffb'))], True), rough=.14, h=n.mul(s, .8), dist=.012)
    return f
def fruit():
    """orange with a red shoulder. f = 0 at the stalk, 1 at the bottom"""
    def f(n, e):
        a = n.noise(e.P, (5, 5, 5), 2); x = n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .35))
        return dict(col=n.ramp(x, [(.05, lin('#c8301c')), (.38, lin('#f0641c')), (.72, lin('#ffa21f')), (1., lin('#ffc545'))], True), rough=.30, h=n.mul(a, .15), dist=.008)
    return f
def drift(c):
    """sea-worn timber: honey pale on top, warm brown in the splits"""
    c = lin(c)
    def f(n, e):
        P = n.n('ShaderNodeCombineXYZ', {0: n.mul(e.u, .8), 1: 0., 2: n.add(n.mul(e.f, 1.), n.mul(n.noise(e.P, (1.6, 1.6, 1.6), 2), .12))}).outputs[0]; a = n.noise(P, (1., 1., 9.), 3, .55); b = n.noise(P, (1.4, 1.4, 26.), 1, off=(2, 0, 3)); k = n.step(b, .42, .33); p, z, nz = world(n)
        col = n.ramp(a, [(.30, mul(c, .62, .08)), (.48, mul(c, .95, .02)), (.66, mul(c, 1.28))], True); col = n.mix(n.mul(k, .72), col, lin('#6b3d26')); col = n.mix(n.mul(n.step(nz, .1, .9), .30), col, mul(c, 1.45)); col = n.mix(n.mul(e.cav, .45), col, lin('#4a2a1c'))
        return dict(col=col, rough=.80, h=n.add(n.mul(a, .5), n.mul(k, -.7)), dist=.013)
    return f
_w = paint.wood
paint.MATS.update({
    'palm_a': [leafy('#cfd867', '#1f6a34', '#3f9a38', '#a9c43c', 3.)], 'palm_b': [leafy('#c6d25c', '#1b5f34', '#358c36', '#8fb83a', 3.)], 'palm_c': [leafy('#dcdc6c', '#2a7436', '#57a63a', '#d0c545', 3.)],
    'palm_dry': [leafy('#e0b66a', '#8a5526', '#bd8236', '#d8a951', 3., rough=.8)], 'palm_trunk': [trunk('#a9683f', '#4f2a1c', .44)], 'husk': [paint.plain('#7a4a26', .7, .3, .8, 6)], 'nut': [paint.plain('#7d5a2a', .42, .28, .4, 5, spots='#9aa23c')],
    'bush_leaf': [leafy('#b9d060', '#1d6a38', '#3c9a40', '#93c148', 1., 5., .5)], 'bush_leaf2': [leafy('#cddb6b', '#2b7a3a', '#58ab3f', '#b7cc4c', 1., 5., .5)], 'bush_core': [paint.plain('#1f5a33', .85, .3, .8, 5)],
    'fern_leaf': [leafy('#dbe277', '#2f8138', '#63b33e', '#b9d351', 1., 7., .6, .6)], 'fruit_leaf': [leafy('#a9c95e', '#134f34', '#23753d', '#5fa342', 1., 5., .42)], 'fruit': [fruit()], 'flesh': [paint.plain('#ffe2a0', .5, .16, .6, 14, spots='#f3b45c')], 'stem': [_w('#7a4526', knots=False, seed=81)],
    'isle_rock': [rock('#6b4a48', '#b97f58', True)], 'spring_rock': [rock('#6b4a48', '#b98560', True, True, .6)], 'spring_water': [water()], 'spring_fall': [fall()], 'drift': [drift('#d3a878')], 'drift_end': [paint.endg('#c99762')],
})
# ------------------------------------------------------------------ shapes
def share(k, i0, key):
    """give all faces since i0 one shared patch of the texture: every leaf cut from the same pattern is painted once"""
    seen = k.__dict__.setdefault('seen', set()); k.__dict__.setdefault('spare', set()); new = key not in seen; seen.add(key); once = set()
    for i in range(i0, len(k.uv)):
        k.uv[i] = [(u[0], u[1], u[2], 20000 + key) for u in k.uv[i]]; c = tuple(sorted((round(u[0], 4), round(u[1], 4)) for u in k.uv[i]))
        if not new or c in once: k.spare.add(i)   # same patch as a face already painted: left out of the bake
        once.add(c)
def frond(k, at, az, e0, e1, L, W, mat, segs, key, twist=0., fold=(.35, .75), web=.34, sweep=.13, thick=.03, stalk=.10, side=0., shape=(.50, .62), UL=3., UW=.5):
    """One big feathered leaf along an arc from pitch e0 to e1 (degrees). Two skins that meet at the rim, so it is solid from below as well."""
    h = V(math.sin(az), 0, math.cos(az)); s = np.cross(Y, h); N = 24; ts = np.linspace(0, 1, N + 1); pit = np.radians(e0 + (e1 - e0) * ts ** 1.15); D = np.cos(pit)[:, None] * h + np.sin(pit)[:, None] * Y; C = np.concatenate([[np.zeros(3)], np.cumsum((D[1:] + D[:-1]) / 2 * (L / N), 0)]) + np.asarray(at, float) + s * (side * ts ** 2)[:, None] * L
    c = lambda t: np.array([np.interp(min(1., t), ts, C[:, i]) for i in range(3)])
    def fr(t): a = math.radians(np.interp(min(1., t), [0, 1], [0, 1])) * 0 + np.interp(min(1., t), ts, pit); n = -math.sin(a) * h + math.cos(a) * Y; r = twist * t; return s * math.cos(r) + n * math.sin(r), n * math.cos(r) - s * math.sin(r)
    wide = lambda t: W * (math.sin(math.pi * min(1, max(0, t)) ** shape[0]) ** shape[1] * .97 + .03)
    def off(t, x, q):   # x = -1..1 across; leaflets hang more towards the end of the leaf
        S, n = fr(t); a = (fold[0] + (fold[1] - fold[0]) * t) * (.55 + .45 * abs(x)); return c(t) + S * x * q * math.cos(a) - n * abs(x) * q * math.sin(a)
    P, F, UV = [], [], []; T0 = np.concatenate([[0.], stalk + (1 - stalk) * np.linspace(0, 1, segs + 1) ** .92]); rib = []; bot = []; nl = []; nr = []; ml = []; mr = []; uv = []
    def put(p, u, v, f): P.append(p); uv.append((u * UL, v * UW, f)); return len(P) - 1
    for j, t in enumerate(T0):
        S, n = fr(t); th = thick * (1 - .75 * t); q = wide(t) if j > 1 else (.030 if j == 0 else .040) * (L / 3.) ** .6; w_ = web if j > 1 else 1.
        last = j == len(T0) - 1; rib.append(put(c(t) + n * th, t, 0, 0.)); bot.append(put(c(t) - n * (0 if last or (web < .05 and j > 1) else th) + (n * th if last or (web < .05 and j > 1) else 0), t, 0, 0.))
        if last: [q_.append(x_) for q_, x_ in ((nl, rib[-1]), (nr, rib[-1]), (ml, bot[-1]), (mr, bot[-1]))]; continue
        
        if web < .05 and j > 0: [q_.append(x_) for q_, x_ in ((nl, rib[-1]), (nr, rib[-1]), (ml, bot[-1]), (mr, bot[-1]))]; continue
        a, b = (off(t + sweep * .35 * (j > 1), sg * w_, q) for sg in (-1, 1)); fv = w_ * .85 if j > 1 else .1; sv = fv if j > 1 else .05; e_ = n * (thick * .45 if j == 0 else 0); nl.append(put(a + e_, t, -sv, fv)); nr.append(put(b + e_, t, sv, fv)); ml.append(put(a - e_, t, -sv, fv)); mr.append(put(b - e_, t, sv, fv))
    tl, tr = {}, {}
    for j in range(1, len(T0) - 1):
        tm = (T0[j] * .45 + T0[j + 1] * .55); g = k.r(.90, 1.10); q = wide(tm) * g
        tl[j] = put(off(tm + sweep, -1, q), tm + sweep * .5, -1, 1.); tr[j] = put(off(tm + sweep, 1, q * k.r(.93, 1.07)), tm + sweep * .5, 1, 1.)
    def add(*f): F.append(f); UV.append([uv[i] for i in f])
    twin = lambda d: {j: (P.append(P[i]), uv.append(uv[i]), len(P) - 1)[2] for j, i in d.items()}; bl, br = twin(tl), twin(tr)   # each skin has a rim of its own, or its light would be averaged with the other's
    for R, o in ((rib, 1), (bot, -1)):
        for j in range(len(T0) - 1):
            for A, tp, sg in ((nl if o > 0 else ml, tl if o > 0 else bl, 1), (nr if o > 0 else mr, tr if o > 0 else br, -1)):
                if web < .05 and j in tp: t3 = [R[j], R[j + 1], tp[j]]; add(*(t3 if o * sg > 0 else t3[::-1])); continue
                quad = [R[j], R[j + 1], A[j + 1], A[j]]; quad = [x for i, x in enumerate(quad) if x != quad[i - 1]]; add(*(quad if o * sg > 0 else quad[::-1]))
                if j in tp: t3 = [A[j], A[j + 1], tp[j]]; add(*(t3 if o * sg > 0 else t3[::-1]))
    add(rib[0], nl[0], ml[0], bot[0], mr[0], nr[0]); i0 = len(k.uv); k.add(P, F, UV, mat, tint=1.); share(k, i0, key)
def leaf(k, at, d, up, L, W, mat, key, cup=.22, droop=.25, thick=.016):
    """single pointed leaf, 12 triangles, closed"""
    d = unit(d); s = unit(np.cross(up, d)); n = np.cross(d, s); at = np.asarray(at, float); q = lambda t, x, z: at + d * L * t + s * x * W + n * (z - droop * L * t * t)
    P = [q(0, 0, 0), q(.36, -.50, cup * W), q(.72, -.36, cup * W * .7), q(1, 0, 0), q(.72, .36, cup * W * .7), q(.36, .50, cup * W), q(.50, 0, thick), q(.50, 0, -thick)]; U = [(0, 0, .0), (.36, -.5, 1), (.72, -.36, 1), (1, 0, .9), (.72, .36, 1), (.36, .5, 1), (.5, 0, 0), (.5, 0, 0)]; F = []; o = 6
    P += P[1:6]; U += U[1:6]; lo = [0, 8, 9, 10, 11, 12]   # a rim for each skin, as in frond
    for i in range(6): F += [(lo[i], lo[(i + 1) % 6], 7), ((i + 1) % 6, i, 6)]
    i0 = len(k.uv); k.add(P, F, [[U[i] for i in f] for f in F], mat, tint=1.); share(k, i0, key)
def tube(k, path, rad, n, mat, end=None, u0=0., fl=None):
    """round timber along a path with its own radius at every point; u is true length so painted rings land on modelled ones"""
    path = np.asarray(path, float); t = np.gradient(path, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; u = k._ropeup(path); s = np.cross(u, t); a = np.arange(n) / n * TAU; m = len(path); P = [path[i] + rad[i] * ((1 if fl is None else fl(i, a[j])) * (math.cos(a[j]) * s[i] + math.sin(a[j]) * u[i])) for i in range(m) for j in range(n)]
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]) + u0; F = []; UV = []; isl = []; R = max(rad); mats = []
    for i in range(m - 1):
        for j in range(n): j2 = (j + 1) % n; F.append((i*n+j, i*n+j2, (i+1)*n+j2, (i+1)*n+j)); v = lambda q, x: ((q / n - .5) * TAU * R, q / n); UV.append([(L[i], *v(j, i)), (L[i], *v(j+1, i)), (L[i+1], *v(j+1, i)), (L[i+1], *v(j, i))]); isl.append(0); mats.append(mat)
    for e, i in ((1, 0), (2, m - 1)): js = list(range(n)); js = js[::-1] if e == 1 else js; F.append(tuple(i*n+j for j in js)); UV.append([(math.cos(a[j]) * rad[i], math.sin(a[j]) * rad[i], .5 + .45 * math.sin(a[j])) for j in js]); isl.append(e); mats.append(end or mat)
    k.add(P, F, UV, mats, tint=1., isl=isl)
def stone(k, at, size, mat, planes, n=5, p=12, yaw=0., floor=None, seed=0, tint=1.):
    """a block worn round: the soft meeting of a few flat faces. f carries how close to an arris each point is, for the paint"""
    rg = np.random.default_rng(seed); N_ = []; H = []
    for a, e, h in planes: a, e = math.radians(a), math.radians(e); N_.append((math.cos(e) * math.sin(a), math.sin(e), math.cos(e) * math.cos(a))); H.append(h)
    N_, H = np.array(N_), np.array(H); size = np.asarray(size, float) / 2; ca, sa = math.cos(yaw), math.sin(yaw); at = np.asarray(at, float); P = []; I = {}; F = []; UV = []; isl = []
    def pt(d):
        d = unit(d); key = tuple(np.round(d, 5))
        if key in I: return I[key]
        q = np.sort(np.maximum(0, N_ @ d) / H); r = (q ** p).sum() ** (-1 / p); v = d * r * size; v = V(ca * v[0] + sa * v[2], v[1], -sa * v[0] + ca * v[2]) + at
        if floor is not None: v[1] = max(v[1], floor)
        P.append(v); I[key] = (len(P) - 1, (q[-2] / q[-1]) ** 2); return I[key]
    g = np.tan(np.linspace(-1, 1, n + 1) * math.pi / 4)
    for f, (a, b, c) in enumerate(((X, Y, Z), (-X, Y, Z), (Y, Z, X), (Z, X, Y), (-Z, X, Y))):   # five sides: nobody sees the bottom
        b, c = (b, c) if np.dot(np.cross(b, c), a) > 0 else (c, b)
        for i in range(n):
            for j in range(n): q = [pt(a + b * g[x] + c * g[y]) + ((g[x] * .5 * size.max() * 1.5, g[y] * .5 * size.max() * 1.5),) for x, y in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]; F.append(tuple(w[0] for w in q)); UV.append([(w[2][0], w[2][1], w[1]) for w in q]); isl.append(f)
    rim = [i for i in range(n)]; k.add(P, F, UV, mat, tint=tint, isl=isl, out=None)
def turn(k, i, axis, ang, at=(0, 0, 0), move=(0, 0, 0)):
    """rotate the parts added since i about a point, then move them (degrees)"""
    from mathutils import Matrix, Vector
    M = np.array(Matrix.Rotation(math.radians(ang), 3, Vector(to_bl(V(*axis))))); c = to_bl(V(*at)); m = to_bl(V(*move))
    for j in range(i, len(k.P)): k.P[j] = (k.P[j] - c) @ M.T + c + m
# ------------------------------------------------------------------ palms
def crown(k, top, n, lean, az0=0., L=3.05):
    """fronds in three storeys: a few reaching up, a ring carrying the outline, the oldest hanging. lean pushes the whole crown downwind"""
    k.ball(top - Y * .05, .24, 'husk', 7, 4, flat=1.25)
    plan = [(68, -38, .88, 'palm_c'), (62, -48, .92, 'palm_a'), (55, -45, .86, 'palm_c')] + [(34, -62, 1.04, 'palm_a'), (24, -58, 1.0, 'palm_b'), (38, -66, 1.08, 'palm_a'), (20, -66, .98, 'palm_b'), (30, -56, 1.02, 'palm_a')] + [(-2, -78, .84, 'palm_b'), (4, -80, .80, 'palm_b')]
    up = [0, 2.2, 4.1]; ringa = np.arange(5) / 5 * TAU + .35; low = [1.0, 3.9]; az = up + list(ringa) + low
    for i, ((e0, e1, l, m), a) in enumerate(zip(plan[:n], az)):
        a = a + az0 + k.r(-.16, .16); to = math.cos(a); key = {'palm_a': 1, 'palm_b': 2, 'palm_c': 3}[m]
        frond(k, top + V(math.sin(a), 0, math.cos(a)) * .10 + Y * (.10 if i < 3 else 0.), a, e0 - 10 * to * lean + k.r(-5, 5), e1 + 8 * to * lean + k.r(-6, 6), L * l * (1 + .06 * to * lean), .74 * (l ** .5), m, 7, key, twist=k.r(-.35, .35), side=.10 * math.sin(-a) * lean + k.r(-.06, .06), fold=(.16, .50))
    for a, l in ((az0 + 2.7, .50), (az0 + 5.4, .42)): frond(k, top + V(math.sin(a), 0, math.cos(a)) * .16 - Y * .12, a, -52, -92, L * l, .30, 'palm_dry', 5, 4, twist=k.r(-.5, .5), fold=(.6, 1.1))
    for i, a in enumerate((az0 + .3, az0 + 1.35, az0 + 4.6)): k.ball(top + V(math.sin(a) * .25, -.27 - .05 * (i % 2), math.cos(a) * .25), .145, 'nut', 6, 4, tint=1 + .08 * i, flat=1.1)
def stem(k, path, r0, r1, n=7, gap=.44):
    """trunk with a modelled shoulder at every other leaf scar and a flared foot"""
    p = curve(path, 8); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); tot = L[-1]; at = [0.]; i = 1
    while i * gap * 2 < tot - .3: at += [i * gap * 2 - .06, i * gap * 2 + .02]; i += 1
    at += [tot]; q = np.array([[np.interp(x, L, p[:, j]) for j in range(3)] for x in at]); rad = []
    for i, x in enumerate(at): t = x / tot; r = r0 + (r1 - r0) * t ** .75; r *= 1 + .75 * math.exp(-x / .28); rad.append(r * (1.10 if i % 2 == 1 and i < len(at) - 1 else .95 if i else 1.))
    tube(k, q, rad, n, 'palm_trunk')
def palm(k):
    top = V(.10, 5.08, .42); stem(k, [V(-.03, -.35, -.05), V(0, .4, 0), V(.05, 1.7, .02), V(.13, 3.2, .10), V(.12, 4.3, .26), top], .19, .125); crown(k, top, 10, .5)
def palm_bent(k):
    """leans out to sea (+z), then looks up for the light"""
    top = V(-.05, 4.55, 2.35); stem(k, [V(0, -.35, -.10), V(0, .35, .0), V(.03, 1.5, .20), V(.04, 2.7, .82), V(0, 3.75, 1.62), top], .20, .125); crown(k, top, 10, .9, .5, 2.95)
# ------------------------------------------------------------------ rocks and low plants
def boulder(k):
    stone(k, (0, .44, 0), (1.42, 1.24, 1.22), 'isle_rock', [(12, 8, .97), (75, -4, .95), (128, 14, .92), (190, 4, .98), (250, 18, .90), (312, 2, .96), (35, 48, .93), (155, 55, .98), (280, 50, .88), (0, 90, 1.0), (0, -90, 1.1)], 6, 13)
    stone(k, (.56, .13, .44), (.50, .46, .42), 'isle_rock', [(30, 10, .95), (110, 5, .9), (200, 10, .95), (290, 5, 1.), (60, 50, .9), (230, 55, .95), (0, -90, 1.)], 3, 9, yaw=.5, tint=.94)
def bush(k):
    stone(k, (0, .22, 0), (.80, .84, .76), 'bush_core', [(a, e, 1.) for a, e in ((0, 0), (60, 10), (120, -5), (180, 10), (240, 0), (300, 8), (30, 50), (150, 50), (270, 50), (0, 90), (0, -90))], 3, 5)
    for i in range(27):
        q = (i + .5) / 27; el = math.radians(82 - 88 * q ** .85); a = i * GOLD; d = V(math.cos(el) * math.sin(a), math.sin(el), math.cos(el) * math.cos(a)); b = V(d[0] * .25, .24 + d[1] * .22, d[2] * .25); L = k.r(.37, .45) * (1 - .10 * math.sin(el))
        leaf(k, b, d + Y * .22, Y + d * .3 if d[1] < .8 else V(math.sin(a), .2, math.cos(a)), L, k.r(.25, .31), 'bush_leaf2' if i % 5 in (0, 3) else 'bush_leaf', 2 if i % 5 in (0, 3) else 1, droop=.30 + .25 * q)
def fern(k):
    for i in range(8):
        a = i * TAU / 8 + k.r(-.2, .2); inner = i % 3 == 0; frond(k, V(math.sin(a) * .04, -.03, math.cos(a) * .04), a, 80 if inner else 62 + k.r(-6, 6), -8 if inner else -42 + k.r(-8, 8), (.92 if inner else .84) * k.r(.93, 1.05), .150, 'fern_leaf', 7, 1, web=0. + .02, sweep=.12, thick=.012, stalk=.12, twist=k.r(-.4, .4), fold=(.1, .45), shape=(.55, .7), UL=1., UW=.2)
def fruit_bush(k):
    for x, z, dx, dz in ((.02, 0, -.26, .10), (.05, .04, .24, .20), (0, -.05, .06, -.28)): tube(k, curve([V(x, -.2, z), V(x + dx * .3, .22, z + dz * .3), V(x + dx, .62, z + dz)], 2), [.055, .05, .045, .04, .035], 5, 'stem')
    heads = ((0, .93, 0, .46), (-.27, .72, .20, .36), (.28, .70, .18, .37), (.05, .66, -.30, .37)); j = 0
    for hx, hy, hz, r in heads: stone(k, (hx, hy, hz), (r * 1.25, r * 1.15, r * 1.25), 'bush_core', [(a, e, 1.) for a, e in ((0, 0), (90, 0), (180, 0), (270, 0), (45, 45), (225, 45), (0, 90), (0, -90))], 2, 4)
    c = V(0, .70, 0)
    for i in range(38):
        q = (i + .5) / 38; el = math.radians(85 - 122 * q ** .92); a = i * GOLD + .4; d = V(math.cos(el) * math.sin(a), math.sin(el), math.cos(el) * math.cos(a)); b = c + V(d[0] * .33, d[1] * .36, d[2] * .33)
        leaf(k, b, d + Y * .25, Y + d * .3 if d[1] < .8 else V(math.sin(a), .2, math.cos(a)), k.r(.34, .42), k.r(.20, .25), 'fruit_leaf', 1, droop=.45)
    for i in range(18):   # a second, closer layer over what the first leaves bare
        el = math.radians(48 - 62 * (i + .5) / 18); a = i * GOLD + 1.55; d = V(math.cos(el) * math.sin(a), math.sin(el), math.cos(el) * math.cos(a)); leaf(k, c + V(d[0] * .40, d[1] * .34 + .06, d[2] * .40), d * .62 + Y * .55, Y * .5 + d * .8, .30, .22, 'fruit_leaf', 1, droop=.75)
def fruit_one(k, bite=False):
    """one fruit, hanging from its stalk at the origin. Whole all round, since it is held and eaten"""
    n = 34 if bite else 14; pr = curve([V(0, 0, 0), V(.030, .010, 0), V(.062, .026, 0), V(.097, .075, 0), V(.101, .120, 0), V(.082, .165, 0), V(.040, .196, 0), V(0, .203, 0)], 5 if bite else 2); pr[0][0] = pr[-1][0] = 0; pr = [(max(0, x), h) for x, h, _ in pr]; P = [V(0, -pr[0][1], 0)]; F = []; UV = []
    for x, h in pr[1:-1]: P += [V(math.sin(a) * x * (1 + .022 * math.cos(3 * a)), -h, math.cos(a) * x * (1 + .022 * math.cos(3 * a))) for a in np.arange(n) / n * TAU]
    P.append(V(0, -pr[-1][1], 0)); m = len(pr) - 2; pi = lambda i, j: 1 + i * n + j % n; H = pr[-1][1]; u = lambda i, j: (j / n * TAU * .1, pr[i + 1][1] * 1.4, pr[i + 1][1] / H); P = np.array(P); eaten = np.zeros(len(P), bool)
    if bite:   # toothmarks side by side, cut back to the pale flesh
        for c, r in ((V(.004, -.078, .108), .056), (V(.056, -.092, .084), .046), (V(-.050, -.094, .088), .048), (V(.006, -.118, .098), .046)):
            w = unit(V(0, -.098, 0) - c); d = P - c; q = d @ w; h = r * r - (d * d).sum(1) + q * q; inside = (d * d).sum(1) < r * r; eaten |= inside; P[inside] += (np.sqrt(np.maximum(h, 0)) - q)[inside][:, None] * w
    mt = []; IS = []
    def face(v, uv): F.append(v); e = sum(eaten[i] for i in v) >= len(v) - 1 and any(eaten[i] for i in v); mt.append('flesh' if e else 'fruit'); IS.append(1 if e else 0); UV.append([(P[i][0], P[i][1], .5) for i in v] if e else uv)
    for j in range(n):
        face((0, pi(0, j), pi(0, j + 1)), [((j + .5) / n * TAU * .1, 0, 0), u(0, j), u(0, j + 1)]); face((len(P) - 1, pi(m - 1, j + 1), pi(m - 1, j)), [((j + .5) / n * TAU * .1, H * 1.4, 1), u(m - 1, j + 1), u(m - 1, j)])
        for i in range(m - 1): face((pi(i, j), pi(i + 1, j), pi(i + 1, j + 1), pi(i, j + 1)), [u(i, j), u(i + 1, j), u(i + 1, j + 1), u(i, j + 1)])
    k.add(P, F, UV, mt, tint=1., isl=IS); tube(k, [V(0, -.012, 0), V(.003, .006, .002), V(.010, .022, .004)], [.009, .007, .009], 6, 'stem')
    for a, l in ((.6, .085), (2.9, .070), (4.7, .060)): leaf(k, V(math.sin(a) * .004, .001, math.cos(a) * .004), V(math.sin(a), .10, math.cos(a)), Y, l, l * .62, 'fruit_leaf', 1, cup=.10, droop=.55, thick=.004)
def fruit_bitten(k): fruit_one(k, True)
def spring(k):
    """a cut in the rock, water over a lip into a pool ringed with stones, spilling out in front"""
    B = [(0, 5, .95), (55, 8, .9), (120, 0, .95), (180, 6, .95), (240, 4, .9), (300, 8, .95), (30, 52, .92), (150, 50, .95), (270, 55, .88), (0, 90, .92), (0, -90, 1.)]
    for i, (a, r, sx, sy, sz) in enumerate(((38, .82, .44, .40, .36), (74, .86, .42, .34, .40), (112, .84, .50, .46, .38), (248, .85, .48, .42, .40), (287, .87, .40, .32, .42), (322, .82, .46, .42, .36))):
        t = math.radians(a); stone(k, (math.sin(t) * r, .02 + sy * .12, math.cos(t) * r), (sx * 1.15, sy, sz), 'spring_rock', B, 3, 9, yaw=t + i * .2, tint=.95 + .05 * (i % 3))
    stone(k, (-.40, .16, -.80), (.78, .84, .58), 'spring_rock', B, 4, 11, yaw=.25); stone(k, (.42, .12, -.80), (.74, .66, .56), 'spring_rock', B, 4, 11, yaw=2.8, tint=.96); stone(k, (.02, .16, -.88), (.46, .50, .46), 'spring_rock', [(q[0], q[1], .9) for q in B], 3, 9, tint=.8)
    stone(k, (.02, -.03, .90), (.62, .16, .34), 'spring_rock', B, 3, 8, tint=1.02)
    n = 14; P = [V(0, .075, 0)]; rings = (.38, .74, .94); F = []; 
    for r in rings: P += [V(math.sin(a) * r, .075 if r < .9 else -.04, math.cos(a) * r * .98) for a in np.arange(n) / n * TAU]
    U = [(p[0], p[2], min(1., np.hypot(p[0], p[2]) / .80)) for p in P]
    for i in range(n): j = (i + 1) % n; F.append((0, 1 + i, 1 + j)); [F.append((1 + q * n + i, 1 + q * n + n + i, 1 + q * n + n + j, 1 + q * n + j)) for q in (0, 1)]
    # a shallow bowl under it closes the shape
    b = len(P); P.append(V(0, -.05, 0)); U.append((0, 0, 1)); [F.append((b, 1 + 2 * n + (i + 1) % n, 1 + 2 * n + i)) for i in range(n)]
    k.add(P, F, [[U[i] if m < 3 * n else (U[i][0] * .05, U[i][1] * .05, 1.) for i in f] for m, f in enumerate(F)], 'spring_water', tint=1., isl=[0] * (3 * n) + [1] * n)
    sec = [V(0, .37, -.80), V(0, .385, -.68), V(0, .33, -.56), V(0, .19, -.49), V(0, .06, -.46)]; W = (.085, .095, .10, .115, .14)   # the fall
    A = []; [A.extend([p + X * (.02 - w), p + X * .02 + V(0, .03, .035), p + X * (.02 + w), p + X * .02 - V(0, .03, .03)]) for p, w in zip(sec, W)]; F = []; UV = []
    for i in range(4):
        for j in range(4): j2 = (j + 1) % 4; F.append((i*4+j, i*4+j2, i*4+4+j2, i*4+4+j)); UV.append([(q * .15, (z / 4) * .4, z / 4) for q, z in ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))])
    F += [(0, 1, 2, 3), (16, 17, 18, 19)]; UV += [[(0, 0, .5), (.02, 0, .5), (.02, .02, .5), (0, .02, .5)]] * 2; k.add(A, F, UV, 'spring_fall', tint=1.)
    for x, z in ((-1.0, -.42), (.98, -.50), (.98, .42)):   # green where there is fresh water
        for i in range(5): a = i * TAU / 5 + x * 2 + z; frond(k, V(x, -.02, z), a, 74 + k.r(-6, 6), -30 + k.r(-8, 8), .56 * k.r(.85, 1.1), .10, 'fern_leaf', 5, 5, web=.02, sweep=.12, thick=.010, stalk=.12, fold=(.1, .45), shape=(.55, .7), UL=1., UW=.2)
def driftwood(k):
    p = curve([V(-.80, .17, -.05), V(-.45, .15, .05), V(0, .14, .02), V(.40, .16, -.06), V(.74, .21, -.02)], 3); r = np.interp(np.linspace(0, 1, len(p)), [0, .10, .3, .75, 1], [.125, .155, .150, .115, .070]); tube(k, p, r, 9, 'drift', 'drift_end', fl=lambda i, a: 1 + .09 * math.sin(2 * a + 1 + i * .15) + .05 * math.sin(5 * a))
    tube(k, curve([V(.22, .17, 0), V(.36, .30, .09), V(.44, .42, .20)], 3), np.linspace(.070, .035, 7), 7, 'drift', 'drift_end'); tube(k, curve([V(-.22, .16, 0), V(-.32, .25, -.12), V(-.36, .27, -.24)], 3), np.linspace(.065, .042, 7), 7, 'drift', 'drift_end')
    tube(k, curve([V(-.42, .035, .26), V(.05, .045, .20), V(.52, .04, .27)], 3), np.linspace(.040, .026, 7), 6, 'drift', 'drift_end')   # a lighter stick washed up against it
    for a, l in ((-.6, .15), (.7, .13), (2.1, .16), (3.5, .12)): d = V(-.75, math.sin(a) * .8, math.cos(a) * .8); q = V(-.76, .17, -.05); tube(k, [q + d * .06, q + d * (l * .8), q + d * l * 1.25 + Y * .01], [.055, .035, .016], 5, 'drift', 'drift_end')   # stumps of the root
# ------------------------------------------------------------------ afloat: y = 0 is the waterline
def sea_cask(k):
    cask(k, V(0, -.42, 0), .30, .84, 10, 'honey', 'iron', 'plank', hoops=(.08, .30, .70, .92), stripe=((.5, 'paintblue'),), bung=False, fine=False, tint=None)
    c = V(0, 0, .30); k.lathe([(.05, -.02), (.046, .025), (.034, .032)], c, 'end', Z, 9)   # bung, uppermost once it is on its side
    k.rope([V(.05, .20, .285), V(.20, .23, .235), V(.33, .20, .05), V(.42, .10, -.12), V(.44, .02, -.16), V(.62, -.07, -.16)], .017, 'rope', 5)
    turn(k, 0, X, -90); turn(k, 0, X, 6); turn(k, 0, Z, 9, move=(0, .045, 0))
def sea_crate(k):
    w, h, d = .70, .58, .84; b = .03
    for y in (-.20, 0, .20):
        for s in (-1, 1): k.plank(V(-w / 2 + .02, y, s * (d / 2 - b)), V(w / 2 - .02, y, s * (d / 2 - b)), .172, .034, 'honey', up=Z, seg=1, bev=.010); k.plank(V(s * (w / 2 - b), y, -d / 2 + .05), V(s * (w / 2 - b), y, d / 2 - .05), .172, .034, 'honey', up=X, seg=1, bev=.010)
    for sx in (-1, 1):
        for sz in (-1, 1): k.plank(V(sx * (w / 2 - .035), -h / 2, sz * (d / 2 - .03)), V(sx * (w / 2 - .035), h / 2 + .012, sz * (d / 2 - .03)), .088, .078, 'plank', up=Z, seg=1, bev=.014)
    k.box(V(0, -h / 2 + .03, 0), (w - .08, .04, d - .08), 'plank', bev=.006); k.box(V(0, .10, 0), (w - .10, .05, d - .10), 'sack', bev=.02, axis=2, end='sack')
    for i, (x, z) in enumerate(((-.20, -.28), (.0, -.30), (.20, -.26), (-.21, -.08), (.01, -.09), (.21, -.05), (-.19, .13), (.03, .12), (.22, .15), (-.18, .31), (.05, .32), (.2, .33), (-.09, -.18), (.11, .02), (-.06, .22))): k.ball(V(x, .185 if i < 12 else .30, z), .098 + .008 * (i % 3), 'lime' if i % 4 != 1 else 'fruit_plain', 7, 4)
    k.plank(V(-.40, .325, -.20), V(.36, .318, -.30), .15, .032, 'honey', up=Y, seg=2, bev=.010)   # what is left of the lid
    [k.nail(V(x, y, d / 2 - .004), Z, .013, 'iron', 5) for x in (-.27, .27) for y in (-.0, .20)]
    turn(k, 0, X, -7); turn(k, 0, Z, 10, move=(0, .06, 0))
def sea_plank(k):
    """a piece of the ship's own side: two teal strakes and the gold rail, still on their rib"""
    k.plank(V(-.86, .025, -.17), V(.70, .03, -.19), .225, .05, 'teal', seg=4, bev=.014, bs=2, warp=.03); k.plank(V(-.62, .02, .065), V(.90, .025, .055), .225, .05, 'teal', seg=4, bev=.014, bs=2, warp=.03); k.plank(V(-.74, .035, .245), V(.50, .04, .235), .115, .085, 'trim', seg=3, bev=.022, bs=2, warp=.02)
    k.plank(V(-.18, -.035, -.33), V(-.14, -.035, .33), .12, .075, 'beam', seg=1, bev=.016, bs=2)
    [k.nail(V(-.17 + dx, y, z), Y, .017, 'iron', 6) for dx in (-.035, .035) for y, z in ((.053, -.18), (.050, .06), (.080, .24))]
    for x, z, s in ((-.86, -.22, -1), (-.86, -.13, -1), (.70, -.24, 1), (.70, -.16, 1), (.90, .02, 1), (.90, .11, 1), (-.62, .02, -1)): L = k.r(.08, .17); k.poly([V(x - s * .02, .027, z - .045), V(x - s * .02, .027, z + .045), V(x + s * L, .027, z + k.r(-.03, .03))], Y, .034, 'honey')   # torn ends
paint.MATS['fruit_plain'] = [paint.plain('#f07a1e', .34, .22, .4, 8)]
# name -> (shape, texture, longest strip before a cut)
ALL = {'isle_palm': (palm, 1024), 'isle_palm_bent': (palm_bent, 1024), 'isle_boulder': (boulder, 512), 'isle_bush': (bush, 512), 'isle_fern': (fern, 512), 'isle_fruit_bush': (fruit_bush, 512), 'isle_spring': (spring, 1024), 'isle_driftwood': (driftwood, 512), 'sea_cask': (sea_cask, 512), 'sea_crate': (sea_crate, 512), 'sea_plank': (sea_plank, 512), 'isle_fruit': (fruit_one, 512), 'isle_fruit_bitten': (fruit_bitten, 512)}
