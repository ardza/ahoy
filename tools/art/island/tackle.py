"""Fishing: a crooked pole made of a branch, the branch, hooks and line on their winder, the float, and three fish. Lengths along z."""
from models import *
from shore import crag
def scales(back, side, belly, mark=None, bars=0., glint=.30, gill=None, mouth=None, size=1., low=.0):
    """dark back, bright side, pale belly: f runs from 0 at the belly to 1 at the back, u from the tail to the nose"""
    back, side, belly = lin(back), lin(side), lin(belly)
    def f(n, e):
        a = n.noise(e.P, (9, 9, 9), 3); g = n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .10)); c = n.ramp(g, [(.10 + low, belly), (.30 + low, side), (.50 + low, side), (.66 + low, back)], True)
        if bars: w = n.m('SINE', n.add(n.mul(e.u, bars), n.mul(a, 2.4))); c = n.mix(n.mul(n.mul(n.step(w, .15, .75), n.step(g, .46, .66)), .55), c, mul(back, .55))
        if mark: c = n.mix(n.mul(n.mul(n.step(g, .47, .50), n.step(g, .60, .57)), .8), c, lin(mark))
        w = n.m('ABSOLUTE', n.m('SINE', n.add(n.mul(e.u, 150. / size), n.mul(e.f, 34.)))); w2 = n.m('ABSOLUTE', n.m('SINE', n.add(n.mul(e.u, 150. / size), n.mul(e.f, -34.)))); body = 1.
        if gill: v = n.add(e.f, -.46); q = n.add(n.add(e.u, -gill), n.mul(n.mul(v, v), -.62 * size)); body = n.step(q, .004 * size, -.012 * size); g0 = n.m('ABSOLUTE', q); c = n.mix(n.mul(n.mul(n.step(g0, .0085 * size, .0025 * size), n.mul(n.step(e.f, .10, .20), n.step(e.f, .88, .78))), .85), c, mul(back, .30))   # the edge of the gill cover
        if mouth: v = n.m('ABSOLUTE', n.add(n.add(e.f, -.36), n.mul(n.add(e.u, -mouth), 1.1 / size))); c = n.mix(n.mul(n.mul(n.step(v, .055, .022), n.step(e.u, mouth - .026 * size, mouth - .018 * size)), .9), c, lin('#2c1514'))
        c = n.mix(n.mul(n.mul(n.step(n.mul(w, w2), .22, .05), body), .20), c, mul(back, .55))   # the net of the scales
        return dict(col=n.mix(n.mul(e.cav, .35), c, mul(back, .4)), rough=n.add(glint, n.mul(a, .14)), h=n.mul(a, .3), dist=.0015)
    return f
def rays(root, edge, per):
    """a fin: lighter skin between dark rays"""
    r, g = lin(root), lin(edge)
    def f(n, e): s = n.m('ABSOLUTE', n.m('SINE', n.mul(e.u, per))); c = n.mix(n.step(e.f, .1, .95), r, g); return dict(col=n.mix(n.mul(n.step(s, .55, .15), .4), c, mul(r, .5)), rough=.42, h=n.mul(s, .6), dist=.0015)
    return f
def barkp(light, dark, knots=.6):
    """long soft streaks and a few rings where twigs have been"""
    a_, b_ = lin(light), lin(dark)
    def f(n, e): p = n.n('ShaderNodeVectorMath', {0: e.P, 1: (3., 26., 26.)}, operation='MULTIPLY').outputs[0]; a = n.noise(p, (1, 1, 1), 3); b = n.noise(e.P, (5, 5, 5), 2, off=(3, 1, 4)); c = n.ramp(a, [(.34, b_), (.50, mul(a_, .82)), (.66, a_)], True); return dict(col=n.mix(n.mul(e.cav, .5), n.mix(n.mul(n.step(b, .58, .66), knots), c, mul(b_, .8)), mul(b_, .5)), rough=n.add(.62, n.mul(a, .2)), h=a, dist=.0025)
    return f
bark = barkp('#9a744c', '#4e3420', .7); pale = barkp('#c99b62', '#8a6038', .35)
paint.MATS.update({'pole_wood': [pale], 'branch_wood': [bark], 'branch_end': [paint.endg('#d2a86c')], 'thread': [paint.plain('#ddd2b2', .85, .25, .5, 60)], 'hook_iron': [paint.plain('#4b4a50', .42, .25, .5, 40)], 'hook_rust': [paint.plain('#8a4a28', .9, .5, .8, 40, spots='#4a2a1c')], 'winder': [paint.plain('#a87445', .65, .3, .5, 12)], 'cork': [paint.plain('#c89a63', .85, .35, .8, 26, spots='#7d5733')], 'cork_red': [paint.plain('#c8352a', .5, .2, .4, 14)], 'quill': [paint.plain('#efe4c8', .5, .15, .3, 14)],
    'silver_skin': [scales('#2f5a74', '#a9c0c8', '#eeeee2', None, 0., .26, .086, .140, .55, -.02)], 'silver_fin': [rays('#7e9aa2', '#c9d6d2', 420.)], 'snapper_skin': [scales('#7d1f20', '#cf4f3a', '#f0bf9f', None, 34., .34, .118, .216, 1., -.02)], 'snapper_fin': [rays('#a8322a', '#e88457', 260.)], 'tunny_skin': [scales('#10233a', '#4d6f88', '#c9d2cf', None, 0., .28, .345, .625, 2.2, .02)], 'tunny_fin': [rays('#1c3048', '#46607a', 60.)], 'tunny_yellow': [rays('#a8842c', '#dcb64a', 60.)], 'fish_eye': [paint.plain('#0c0f12', .12, .02, 0., 5)], 'eye_gold': [paint.plain('#d8b860', .25, .1, .2, 20)], 'eye_white': [paint.plain('#dfe3dc', .25, .1, .2, 20)], 'gill': [paint.plain('#5c2422', .5, .2, .4, 20)]})
def loft(k, S, C, mat, n=16, bow=0.):
    """closed body from rings along z: S = (z, half width, top, bottom, height of the middle)"""
    z = np.array([s[0] for s in S]); q = np.array([s[1:] for s in S], float); a = np.arange(n) / n * TAU; m = len(S); P = []; f = (1 + np.sin(a)) / 2
    for i in range(m): w, t, b, y = q[i]; P += [V(math.copysign(abs(math.cos(t_)) ** .9, math.cos(t_)) * w, y + (math.sin(t_) * (t if math.sin(t_) > 0 else b)), z[i]) for t_ in a]
    F = []; U = []; R = q[:, 1:3].max(); fv = lambda j: (1 + math.sin(j % n / n * TAU)) / 2; uv = lambda i, j: (z[i], (j / n - .5) * TAU * R, fv(j))
    for i in range(m - 1):
        for j in range(n): F.append((i*n+j, i*n+(j+1)%n, (i+1)*n+(j+1)%n, (i+1)*n+j)); U.append([uv(i, j + n // 4 * 0), uv(i, j + 1), uv(i + 1, j + 1), uv(i + 1, j)])
    for i in (0, m - 1): js = list(range(n)); F.append(tuple(i*n+j for j in js)); U.append([(z[i] + math.cos(a[j]) * .002, math.sin(a[j]) * .002, fv(j)) for j in js])
    k.add(P, F, U, mat, tint=1.)
def fin(k, pts, thick, mat, n=2, off=(0, 0, 0), X_=X, Y_=Y, Z_=Z):
    """a thin blade: outline pts (z, y), root first and last; the edge is thinner than the root. X_, Y_, Z_ turn it"""
    pts = np.array(pts, float); m = len(pts); ex = lambda s: [np.asarray(off) + Z_ * z + Y_ * y + X_ * (s * thick * (1. if i in (0, m - 1) else .30)) for i, (z, y) in enumerate(pts)]; P = ex(1) + ex(-1); F = [tuple(range(m)), tuple(range(2 * m - 1, m - 1, -1))]; root = (pts[0] + pts[-1]) / 2; far = max(np.linalg.norm(pts - root, axis=1)); g = [min(1., np.linalg.norm(q - root) / far) if 0 < i < m - 1 else 0. for i, q in enumerate(pts)]
    U = [[(pts[i][0], pts[i][1], g[i]) for i in F[0]], [(pts[i - m][0], pts[i - m][1], g[i - m]) for i in F[1]]]; mid = [np.asarray(off) + Z_ * root[0] + Y_ * root[1]]
    for i in range(m): j = (i + 1) % m; F.append((i, m + i, m + j, j)); U.append([(pts[i][0], pts[i][1], g[i]), (pts[i][0] + .001, pts[i][1], g[i]), (pts[j][0] + .001, pts[j][1], g[j]), (pts[j][0], pts[j][1], g[j])])
    k.add(P, F, U, mat, tint=1., isl=[0, 1] + [2] * m)
def eyes(k, at, r, iris):
    for s in (-1, 1): c = V(at[0] * s, at[1], at[2]); d = unit(V(s, .10, .30)); k.ball(c, r, iris, 12, 6, axis=d, flat=.40); k.ball(c + d * (r * .13), r * .74, 'fish_eye', 10, 6, axis=d, flat=.40)
def silver(k):
    """slim and quick, forked tail"""
    loft(k, [(-.118, .003, .009, .009, .002), (-.095, .006, .011, .011, .001), (-.055, .015, .023, .024, 0), (-.01, .023, .032, .036, 0), (.040, .026, .035, .041, 0), (.085, .025, .031, .036, 0), (.115, .019, .023, .025, .001), (.136, .011, .013, .013, .001), (.146, .004, .005, .005, 0)], None, 'silver_skin', 14)
    fin(k, [(-.112, .008), (-.150, .052), (-.158, .046), (-.137, .004), (-.158, -.040), (-.150, -.047), (-.112, -.006)], .0035, 'silver_fin'); fin(k, [(.030, .032), (.012, .057), (-.004, .050), (-.020, .029)], .003, 'silver_fin'); fin(k, [(-.030, -.030), (-.045, -.048), (-.066, -.030), (-.070, -.017)], .003, 'silver_fin')
    for s in (-1, 1): fin(k, [(0, .008), (-.040, .012), (-.046, .002), (0, -.007)], .0025, 'silver_fin', off=(s * .024, -.012, .078), X_=unit(V(.45 * s, 0, 1)) * 1., Z_=unit(V(-.45 * s, .25, 1)))
    eyes(k, (.0150, .006, .119), .0085, 'eye_gold')
def snapper(k):
    """broad and high-backed, a spiny fin along the whole back"""
    loft(k, [(-.190, .006, .024, .022, .010), (-.155, .012, .028, .027, .008), (-.105, .026, .055, .050, .004), (-.040, .042, .088, .076, 0), (.030, .052, .104, .088, 0), (.095, .053, .094, .086, 0), (.145, .046, .068, .070, 0), (.185, .034, .040, .048, -.004), (.214, .019, .020, .026, -.010), (.226, .006, .007, .010, -.012)], None, 'snapper_skin', 16)
    fin(k, [(-.180, .030), (-.222, .098), (-.246, .096), (-.226, .008), (-.246, -.078), (-.222, -.082), (-.180, -.014)], .007, 'snapper_fin')
    fin(k, [(.105, .086), (.092, .118), (.075, .108), (.058, .136), (.038, .120), (.016, .144), (-.004, .124), (-.028, .136), (-.050, .110), (-.082, .118), (-.112, .096), (-.120, .046)], .005, 'snapper_fin'); fin(k, [(-.035, -.076), (-.055, -.112), (-.095, -.098), (-.112, -.046)], .005, 'snapper_fin')
    for s in (-1, 1): fin(k, [(0, .016), (-.075, .020), (-.092, .000), (-.060, -.014), (0, -.014)], .004, 'snapper_fin', off=(s * .050, -.020, .108), X_=unit(V(.5 * s, 0, 1)), Z_=unit(V(-.5 * s, .12, 1))); fin(k, [(.012, 0), (-.030, -.052), (-.050, -.044), (-.028, 0)], .004, 'snapper_fin', off=(s * .022, -.078, .070), X_=unit(V(1, .5 * s, 0)), Y_=unit(V(-.4 * s, 1, 0)))
    eyes(k, (.0355, .020, .166), .0165, 'eye_gold')
def tunny(k):
    """long, dark, hard as a barrel; a thin root to a tail like a new moon"""
    loft(k, [(-.545, .012, .014, .014, 0), (-.500, .018, .020, .020, 0), (-.420, .036, .044, .044, 0), (-.290, .078, .100, .100, 0), (-.130, .118, .150, .152, 0), (.050, .138, .170, .174, 0), (.220, .138, .164, .168, 0), (.370, .118, .134, .138, 0), (.490, .084, .094, .098, 0), (.580, .048, .054, .056, -.004), (.635, .020, .022, .024, -.008), (.650, .007, .008, .009, -.010)], None, 'tunny_skin', 18)
    fin(k, [(-.525, .014), (-.590, .110), (-.648, .200), (-.664, .196), (-.622, .090), (-.592, 0), (-.622, -.090), (-.664, -.196), (-.648, -.200), (-.590, -.110), (-.525, -.014)], .014, 'tunny_fin')
    fin(k, [(.215, .150), (.150, .236), (.128, .228), (.105, .180), (.040, .162)], .010, 'tunny_fin'); fin(k, [(-.030, .150), (-.120, .262), (-.140, .258), (-.128, .170), (-.150, .134)], .011, 'tunny_yellow'); fin(k, [(-.060, -.156), (-.150, -.258), (-.170, -.254), (-.158, -.170), (-.180, -.128)], .011, 'tunny_yellow')
    for i in range(6): z = -.200 - .052 * i; h = float(np.interp(z, [-.50, -.42, -.29, -.13], [.020, .044, .100, .150])); [fin(k, [(z + .012, s * (h - .008)), (z - .020, s * (h + .022)), (z - .020, s * (h - .012))], .006, 'tunny_yellow') for s in (1, -1)]
    for s in (-1, 1): fin(k, [(0, .022), (-.150, .030), (-.205, .010), (-.120, -.008), (0, -.022)], .009, 'tunny_fin', off=(s * .124, .010, .330), X_=unit(V(.35 * s, 0, 1)), Z_=unit(V(-.35 * s, .06, 1))); k.ball(V(s * .020, 0, -.505), .030, 'tunny_fin', 8, 5, axis=X * s, flat=.55)
    eyes(k, (.062, .022, .527), .022, 'eye_white')
def lying(fn, flip=1):
    """the same fish on its side, resting on the ground"""
    def f(k):
        fn(k); [q.__setitem__(slice(None), np.stack([q[:, 2] * flip, q[:, 1], -q[:, 0] * flip], 1)) for q in k.P]; low = min(q[:, 2].min() for q in k.P); hi = max(q[:, 0].max() for q in k.P); lo = min(q[:, 0].min() for q in k.P)
        for q in k.P: q[:, 2] -= low; q[:, 0] -= (hi + lo) / 2
    return f
def crook(L, n, a, seed):
    rg = np.random.default_rng(seed); t = np.linspace(0, 1, n); p1, p2, p3 = rg.uniform(0, 6, 3); x = a * (np.sin(t * 5.2 + p1) + .5 * np.sin(t * 11 + p2)); y = a * .7 * np.sin(t * 6.4 + p3); x -= x[0] + (x[-1] - x[0]) * t; y -= y[0] + (y[-1] - y[0]) * t; return np.stack([x, y, t * L], 1), t
def rod(k, L, z0, y0, n=26):
    """a branch with the bark off, cord round the grip, the line wound along it; origin and tip lie on the axis"""
    P, t = crook(L, n, .013, 5); P += V(0, y0, z0); r = np.interp(t, [0, .03, .30, .7, 1], [.017, .0195, .0165, .0105, .0048]); r *= 1 + .05 * np.sin(t * 40); tube(k, P, r, 8, 'pole_wood', 'branch_end'); at = lambda s: np.array([np.interp(s, t, P[:, c]) for c in range(3)])
    for s, w in ((.115, 7), (.215, 6)): k.rope([at(s + j / 8 * .0026 * 1.) + (X * math.cos(j / 8 * TAU) + Y * math.sin(j / 8 * TAU)) * .0205 for j in range(w * 8 + 1)], .0032, 'thread', 4)
    for s, a, m in ((.36, .8, .016), (.57, 2.6, .013), (.74, 4.4, .011)): d = unit(V(math.cos(a), math.sin(a), .5)); tube(k, [at(s), at(s) + d * (np.interp(s, t, r) + m)], [.0065, .0045], 6, 'pole_wood', 'branch_end')
    k.rope([at(s) + (X * math.cos(s * 46) + Y * math.sin(s * 46)) * (np.interp(s, t, r) + .0014) for s in np.linspace(.26, .985, 70)], .0013, 'thread', 3); k.rope([at(.985 + .0016 * j / 8) + (X * math.cos(j / 8 * TAU) + Y * math.sin(j / 8 * TAU)) * .0062 for j in range(33)], .0016, 'thread', 4)
def pole_item(k): rod(k, 2.1, -1.05, .024)
def pole_hand(k): rod(k, 2.3, 0., 0.)
def branch(k):
    P, t = crook(1.9, 20, .030, 9); P += V(0, .030, -.95); r = np.interp(t, [0, .04, .5, 1], [.024, .027, .019, .009]) * (1 + .07 * np.sin(t * 33)); tube(k, P, r, 8, 'branch_wood', 'branch_end'); at = lambda s: np.array([np.interp(s, t, P[:, c]) for c in range(3)])
    for s, a, L in ((.24, .5, .05), (.41, 2.7, .10), (.60, .9, .16), (.75, 3.0, .12), (.88, .2, .10)): d = unit(V(math.cos(a), .15 + .25 * abs(math.sin(a)), .95)); q = np.interp(s, t, r); tube(k, [at(s), at(s) + d * L * .55 + Y * .006, at(s) + d * L], [q * .55, q * .42, q * .22], 6, 'branch_wood', 'branch_end')
def hook(k, c, s, mat, turn=0., tilt=0.):
    """shank, bend, point with a barb, eye"""
    e1 = V(math.sin(turn), 0, math.cos(turn)); e2 = V(math.cos(turn), math.sin(tilt), -math.sin(turn)); a = np.linspace(0, math.radians(205), 11); path = [e1 * .034 + e2 * 0] + [e1 * (-.010 * 0 - .012 * math.sin(q)) + e2 * (.012 - .012 * math.cos(q)) for q in a]; path += [path[-1] + e1 * .009 + e2 * .0005]; path = [np.asarray(c) + p * s for p in path]; m = len(path); k.sweep(curve(path, 1), ring(.0021 * s, 6), mat, scale=lambda f: 1. if f < .8 else max(.10, 1 - (f - .8) * 4.5)) if False else tube(k, path, [.0021 * s] * (m - 2) + [.0017 * s, .0004 * s], 6, mat)
    k.torus(np.asarray(c) + e1 * .0375 * s, .0036 * s, .0014 * s, mat, unit(np.cross(e1, e2)), 9, 5); p = path[-2]; tube(k, [p, p - e1 * .0045 * s - e2 * .0042 * s], [.0014 * s, .0003 * s], 5, mat)
def hooks(mat, line='thread'):
    """a flat wooden winder with the line round its waist, three hooks stuck in it"""
    def f(k):
        y = .011; k.poly([(-.046, y, -.074), (-.020, y, -.054), (.020, y, -.054), (.046, y, -.074), (.044, y, -.036), (.026, y, -.022), (.026, y, .022), (.044, y, .036), (.046, y, .074), (.020, y, .054), (-.020, y, .054), (-.046, y, .074), (-.044, y, .036), (-.026, y, .022), (-.026, y, -.022), (-.044, y, -.036)], Y, .012, 'winder', bev=.002, grain=Z)
        L = []; rg = np.random.default_rng(3)
        for i in range(13 * 8 + 1): a = i / 8 * TAU; z = .019 * math.sin(i / 8 * .9) + rg.uniform(-.0006, .0006); g = .0305 + .0012 * (i / 104); L.append(V(math.copysign(abs(math.cos(a)) ** .5, math.cos(a)) * g, y + math.copysign(abs(math.sin(a)) ** .7, math.sin(a)) * .0098, z))
        k.rope(L + [V(.034, .006, .030), V(.050, .003, .052), V(.066, .003, .050), V(.070, .003, .030)], .0021, line, 5)
        hook(k, V(.066, .0035, -.008), 1.25, mat, .15); hook(k, V(-.026, y + .0085, -.052), .95, mat, .5, .1); hook(k, V(-.014, y + .0085, .044), .95, mat, 2.4, .1)
    return f
def bob(k):
    """cork with a red cap on a quill; the water stands at its middle"""
    O = V(0, 0, 0); k.lathe([(0, -.030), (.016, -.029), (.031, -.018), (.037, 0), (.036, .010)], O, 'cork', Y, 16); k.lathe([(.0362, .009), (.034, .020), (.023, .032), (.010, .037), (0, .038)], O, 'cork_red', Y, 16); k.lathe([(.0045, -.056), (.006, -.030), (.006, .036), (.0045, .062), (.0015, .066)], O, 'quill', Y, 8); k.torus(V(0, -.050, 0), .0062, .0022, 'thread', Y, 10, 5); k.torus(V(0, .012, 0), .0368, .0016, 'thread', Y, 18, 4)
ALL.update({'item_pole': (pole_item, 512), 'fish_pole': (pole_hand, 512), 'item_branch': (branch, 512), 'item_hooks': (hooks('hook_iron'), 512), 'item_hooks_rusty': (hooks('hook_rust'), 512), 'fish_float': (bob, 512), 'fish_silver': (silver, 512), 'fish_snapper': (snapper, 512), 'fish_tunny': (tunny, 1024), 'item_fish_silver': (lying(silver), 512), 'item_fish_snapper': (lying(snapper), 512), 'item_fish_tunny': (lying(tunny), 1024)})
