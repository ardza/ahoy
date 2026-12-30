"""A fire on the beach and what is cooked on it: the ring of stones, the wood going in piece by piece, what is left, shells and stew."""
from models import *
from models import _w
import sites, shore
from tackle import barkp
from shore import crag, valve, B1, B2, B3
def sooty(base, at=.34, far=.50):
    """stone blackened on the side that looks at the fire"""
    def f(n, e): d = base(n, e); p, h, nz = sites.world(n); q = n.n('ShaderNodeSeparateXYZ', {0: p}); r = n.m('SQRT', n.add(n.mul(q.outputs[0], q.outputs[0]), n.mul(q.outputs[1], q.outputs[1]))); a = n.noise(p, (9, 9, 9), 3); d['col'] = n.mix(n.mul(n.step(n.add(r, n.mul(n.m('SUBTRACT', a, .5), .16)), far, at), .86), d['col'], lin('#211a18')); return d
    return f
def charred(base, r0, r1):
    """burnt black near the middle of the fire, with grey ash along the cracks"""
    def f(n, e):
        d = base(n, e); p, h, nz = sites.world(n); q = n.n('ShaderNodeSeparateXYZ', {0: p}); r = n.m('SQRT', n.add(n.mul(q.outputs[0], q.outputs[0]), n.mul(q.outputs[1], q.outputs[1]))); a = n.noise(p, (12, 12, 12), 3); c = n.noise(e.P, (6, 6, 15), 2); coal = n.mix(n.step(c, .56, .66), lin('#1c1615'), lin('#8d8279')); d['col'] = n.mix(n.step(n.add(r, n.mul(n.m('SUBTRACT', a, .5), .14)), r1, r0), d['col'], coal); return d
    return f
def ashes(n, e): a = n.noise(e.P, (7, 7, 7), 3); b = n.noise(e.P, (30, 30, 30), 2); c = n.ramp(a, [(.32, lin('#3a3230')), (.48, lin('#7d736b')), (.66, lin('#aaa095'))], True); return dict(col=n.mix(n.step(b, .60, .68), c, lin('#1f1917')), rough=.97, h=n.add(n.mul(a, .5), n.mul(b, .3)), dist=.008)
def stew(n, e): a = n.noise(e.P, (11, 11, 11), 3); b = n.noise(e.P, (26, 26, 26), 1); c = n.ramp(a, [(.32, lin('#7a3d1a')), (.5, lin('#a9602a')), (.68, lin('#c98a42'))], True); return dict(col=n.mix(n.step(b, .64, .70), c, lin('#e6b35c')), rough=.28, h=n.mul(a, .5), dist=.004)
rockp = paint.MATS['loose_rock'][0]; stick = barkp('#b7a084', '#6d5945', .35); stick2 = barkp('#9b8266', '#57452f', .5)
def wetrock(n, e):
    """dark where the tide stands, slippery green above it"""
    d = rockp(n, e); p, h, nz = sites.world(n); a = n.noise(p, (3.2, 3.2, 3.2), 3); q = n.add(h, n.mul(n.m('SUBTRACT', a, .5), .25)); d['col'] = n.mix(n.mul(n.step(q, .42, .16), .62), d['col'], lin('#3a3130')); d['col'] = n.mix(n.mul(n.mul(n.step(q, .12, .24), n.step(q, .44, .30)), n.mul(n.step(a, .44, .58), .8)), d['col'], lin('#5d7431')); d['rough'] = n.add(.38, n.mul(n.step(q, .2, .5), .4)); return d
paint.MATS.update({'fire_stone': [sooty(rockp)], 'wet_rock': [wetrock], 'ashes': [ashes], 'stick': [stick], 'stick2': [stick2], 'stick_end': [paint.endg('#c49a66')], 'burnt': [charred(stick, .20, .27)], 'coal': [paint.plain('#241c1a', .9, .5, .6, 14, spots='#8d8279')], 'stew': [stew], 'stew_bit': [paint.plain('#d98a3c', .4, .2, .4, 20)], 'stew_bit2': [paint.plain('#b9a052', .45, .2, .4, 20)], 'stew_leaf': [paint.plain('#5f8a3a', .5, .2, .4, 20)], 'barnacle': [paint.plain('#cfc3ad', .8, .25, .5, 22)]})
def mound(k, r, h, mat, n=14, seed=0, y=0.):
    rg = np.random.default_rng(seed); w = rg.uniform(.9, 1.08, n); P = [V(0, y + h, 0)] + [V(math.sin(a) * r * f * w[j], y + h * g, math.cos(a) * r * f * w[j]) for f, g in ((.55, .72), (1., .02)) for j, a in enumerate(np.arange(n) / n * TAU)] + [V(0, y - .02, 0)]; b = 1 + n; F = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)] + [(1 + j, b + j, b + (j + 1) % n, 1 + (j + 1) % n) for j in range(n)] + [(2 * n + 1, b + (j + 1) % n, b + j) for j in range(n)]
    k.add(P, F, [[(P[i][0] + r, P[i][2], .5) for i in f] for f in F], mat, tint=1., isl=[0] * (2 * n) + [1] * n)
def fire_ring(k):
    """nine stones. The four at the ends of the axes have a flat top: food is laid on them"""
    for i, (x, z) in enumerate(((1, 0), (0, 1), (-1, 0), (0, -1))): stone(k, (x * .465, .05, z * .465), (.235, .22, .25), 'fire_stone', [(8 + 40 * i + 72 * q, (3, -4, 5, -2, 4)[q], (.96, 1., .95, .98, 1.)[q]) for q in range(5)] + [(0, -90, 1.), (0, 90, 1.)], 3, 4.5, yaw=i * 1.9, floor=-.05)
    for i, (a, s, h) in enumerate(((45, 1.05, .22), (128, 1.15, .19), (152, .72, .15), (222, 1.10, .21), (318, 1., .18))): q = math.radians(a); stone(k, (math.sin(q) * .455, h * .32, math.cos(q) * .455), (.25 * s, h * 1.36, .215 * s), 'fire_stone', [(20 + 50 * i, 6, .95), (106 + 54 * i, 0, 1.), (205 + 47 * i, 8, .93), (290 + 52 * i, 4, 1.), (60 + 80 * i, 50, .94), (230, 52, .97), (0, 90, 1.), (0, -90, 1.)], 3, 6, yaw=q * 1.3, floor=-.05, tint=(.92, 1.06, 1., .97, 1.05)[i])
    mound(k, .345, .022, 'ashes', 14, 2)
def log(k, a, b, r0, r1, mat, bend=(0, 0, 0), stub=None, n=7):
    a, b, g = (np.asarray(q, float) for q in (a, b, bend)); tube(k, [a, a * .75 + b * .25 + g * .75, (a + b) / 2 + g, a * .25 + b * .75 + g * .7, b], [r0, r0 * 1.06, (r0 + r1) * .5, r1 * 1.08, r1], n, mat, 'stick_end' if mat != 'burnt' else 'coal')
    if stub: t, d, L = stub; p = a + (b - a) * t + g * (1 - abs(2 * t - 1)); d = unit(V(*d)); tube(k, [p, p + d * (r0 * .8 + L)], [r1 * .75, r1 * .5], 6, mat, 'stick_end')
def wood1(k): log(k, (-.30, .055, .05), (.31, .070, -.06), .050, .040, 'stick', (0, .012, .03), (.62, (.3, .9, .5), .03))
def wood2(k): wood1(k); log(k, (.06, .058, -.31), (-.10, .165, .27), .042, .034, 'stick2', (.03, .02, 0), (.35, (1, .5, .2), .03)); log(k, (-.27, .040, -.17), (.10, .210, .14), .030, .023, 'stick', (0, .02, -.02))
def wood3(k): wood2(k); log(k, (.27, .035, .19), (-.06, .315, -.05), .036, .026, 'stick2', (.01, .02, .02), (.6, (.6, .6, .5), .025)); log(k, (.22, .035, -.24), (-.02, .335, .06), .030, .020, 'stick', (.02, .01, -.02))
def embers(k):
    mound(k, .31, .045, 'ashes', 14, 5)
    for a, L, r in ((.6, .17, .036), (2.3, .13, .040), (3.9, .19, .030), (5.2, .12, .034)): d = V(math.sin(a), 0, math.cos(a)); log(k, d * (.32 - L) + Y * .050, d * .32 + Y * (r * .9), r * .55, r, 'burnt', n=6)
    for i in range(7): a = i * GOLD + .3; r = .05 + .025 * i; crag(k, (math.sin(a) * r, .046 - r * .10, math.cos(a) * r), (.055, .036, .045), B3[:5], 'coal', bev=.004, yaw=a * 2, tilt=(10 * math.sin(i), 8))
SHUT = ((-.052, .030, .0, 15, 6, 4), (.050, .030, .012, 160, 8, -5), (.004, .074, -.006, 78, 10, 6), (.012, .030, .062, 262, 4, 3))
def settle(k, i=0):
    lo = min(float(np.min(np.reshape(q, (-1, 3))[:, 2])) for q in k.P[i:])
    for q in k.P[i:]: q += np.array([0, 0, .002 - lo])
def mid(k, i): q = np.concatenate(k.P[i:]).mean(0); return V(-q[0], q[2], -q[1])
def shell(k, c, s, wide, mat, inn, w, t, r, deep, gape, meat, n, keys, seed):
    """a whole shell whose middle lies at c: two halves on one hinge, and what lives in it when it stands open"""
    i0 = len(k.P); rough = .12 if mat == 'oyster' else .02; kw = dict(yaw=w, roll=r, deep=deep, n=n, rough=rough, seed=seed); valve(k, O_, s, 1.1, wide, -1, mat, inn, tilt=t, key=None if gape else keys[0], **kw); low = mid(k, i0); i1 = len(k.P); valve(k, O_, s, 1.1, wide, 1, mat, inn, tilt=t + gape, key=None if gape else keys[1], **kw); hi = mid(k, i1)
    if gape: u = unit(hi - low); k.ball(low + u * s * .10, s * (.30 if mat == 'oyster' else .24), meat, 9, 5, axis=u, flat=.45)
    d = np.asarray(c, float) - low
    for q in k.P[i0:]: q += to_bl(d[None])[0]
O_ = V(0, 0, 0)
def oyster_clump(k, open_=False):
    for i, (x, y, z, w, t, r, s) in enumerate(((-.060, .026, -.010, 15, 5, 4, .112), (.056, .026, .012, 160, 7, -5, .116), (.002, .066, -.004, 78, 9, 6, .106), (.010, .024, .066, 262, 4, 3, .084))): shell(k, (x, y, z), s, .43, 'oyster', 'nacre' if open_ else None, w, t, r, .19, (52 + 7 * i) if open_ else 0, 'oyster_meat', 10, (452, 451), 3)
    settle(k)
def mussel_clump(k, open_=False):
    rg = np.random.default_rng(11)
    for i in range(5 if open_ else 7):   # packed side by side, hinges down, lips up and outwards
        a = i * GOLD; q = math.sqrt((i + .4) / 7); shell(k, (math.sin(a) * q * .085, .036 + .030 * (1 - q), math.cos(a) * q * .062), .098 * rg.uniform(.9, 1.08), .30, 'mussel', 'mussel_in' if open_ else None, math.degrees(a) + rg.uniform(-25, 25), 58 - 40 * q, rg.uniform(-20, 20), .25, 44 if open_ else 0, 'mussel_meat', 8, (460, 461), 1)
    settle(k)
def barnacles(k, spots, seed):
    rg = np.random.default_rng(seed)
    for x, y, z, m in spots:
        for i in range(m): a = i * GOLD; r = .035 * math.sqrt(i); s = rg.uniform(.014, .024); k.lathe([(s, 0), (s * .62, s * .9), (s * .34, s * .55)], (x + math.sin(a) * r, y, z + math.cos(a) * r), 'barnacle', Y, 6)
def low_rock(k, seed, planes):
    """a low wet hump. The clumps sit in a ring .30 from its middle, .36 above the ground, leaning out"""
    rg = np.random.default_rng(seed); crag(k, (0, .02, 0), (1.12, .84, 1.02), [(a + rg.uniform(-9, 9), t, d) for a, t, d in ((0, 14, .97), (62, 20, .93), (118, 11, .98), (176, 19, .95), (238, 13, .96), (300, 21, .92), (30, 52, .84), (100, 56, .86), (170, 50, .84), (245, 57, .87), (318, 53, .85), (0, 90, .92), (0, -90, 1.))], 'wet_rock', bev=.026, yaw=seed, floor=-.15)
    for a, r, s in ((seed, .50, .40), (seed + 2.3, .54, .32), (seed + 4.1, .47, .36)): crag(k, (math.sin(a) * r, .02, math.cos(a) * r), (s * 1.3, s * .82, s), planes, 'wet_rock', bev=.016, yaw=a, tilt=(8, -6), floor=-.15)
    barnacles(k, [(math.sin(a) * .40, .245, math.cos(a) * .40, 5) for a in (seed + 1.2, seed + 3.2)], seed)
def oyster_rock(k): low_rock(k, 3, B1)
def mussel_rock(k): low_rock(k, 5, B2)
STEW = .15   # half as wide as the pot inside
def stew_disc(k):
    n = 18; R = STEW; P = [V(0, .004, 0)] + [V(math.sin(a) * R, y, math.cos(a) * R) for y in (0, -.012) for a in np.arange(n) / n * TAU] + [V(0, -.012, 0)]; F = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)] + [(1 + j, 1 + n + j, 1 + n + (j + 1) % n, 1 + (j + 1) % n) for j in range(n)] + [(2 * n + 1, 1 + n + (j + 1) % n, 1 + n + j) for j in range(n)]; k.add(P, F, [[(P[i][0] + 1, P[i][2] + (.5 if min(f) > n else 0), .5) for i in f] for f in F], 'stew', tint=1., isl=[0] * (2 * n) + [1] * n)
    for i, (x, z, s, m) in enumerate(((.3, .2, .17, 'stew_bit'), (-.4, .35, .14, 'stew_bit2'), (-.1, -.5, .18, 'stew_bit'), (.5, -.25, .13, 'stew_bit2'), (-.55, -.15, .15, 'stew_bit'), (.05, .62, .12, 'stew_bit2'))): crag(k, (x * R, .002, z * R), (s * R * 1.5, s * R * 1.1, s * R * 1.2), B2[:6], m, bev=.0025, yaw=i * 1.7, tilt=(9, 12))
    for i in range(5): a = i * GOLD + 1; c = V(math.sin(a) * R * .55, .006, math.cos(a) * R * .55); t = V(math.sin(a * 3), .1, math.cos(a * 3)); u = unit(np.cross(Y, t)); k.poly([c - t * .010, c + u * .004, c + t * .010, c - u * .004], Y, .002, 'stew_leaf')
def crab_item(cooked):
    """the shore crab of crab.py, caught: legs folded under it, a third of the size it has in crab.py"""
    def make_(k):
        import crab as C; done_mats()
        keep = dict(C.FT), dict(C.KN), dict(C.EL), dict(C.WR), dict(C.CD); C.world = lambda n: (lambda p, z, w: (n.n('ShaderNodeVectorMath', {0: p, 1: (1 / CRAB,) * 3}, operation='MULTIPLY').outputs[0], n.mul(z, 1 / CRAB), w))(*sites.world(n))
        for (s, i), h in C.HP.items():
            q = 1 if s == 'R' else -1; C.KN[s, i] = V(q * (.40 - .02 * i), .215 - .012 * i, h[2] * 1.5 + .02); C.FT[s, i] = V(q * (.17 + .02 * i), .045, h[2] * 1.2 + .015)
        for s, q in (('L', -1), ('R', 1)): C.EL[s] = V(.335 * q, .175, .205); C.WR[s] = V(.235 * q, .150, .285); C.CD[s] = unit(V(-.92 * q, .02, .30))
        C.crab(k); C.FT.update(keep[0]); C.KN.update(keep[1]); C.EL.update(keep[2]); C.WR.update(keep[3]); C.CD.update(keep[4]); low = min(q[:, 2].min() for q in k.P); z = (max(q[:, 1].max() for q in k.P) + min(q[:, 1].min() for q in k.P)) / 2
        for q in k.P: q[:, 2] -= low; q[:, 1] -= z; q *= CRAB
        k.uv = [[(u[0] * CRAB, u[1] * CRAB, u[2], u[3]) for u in f] for f in k.uv]; k.grp = [0] * len(k.grp)
        if cooked: k.mat = [{'crab_shell': 'done_shell', 'crab_belly': 'done_belly', 'crab_leg': 'done_leg', 'crab_claw': 'done_claw', 'crab_tip': 'done_tip'}.get(m, m) for m in k.mat]
    return make_
def done_mats():
    import crab as C; paint.MATS.update({'done_shell': [C.shellp('#ee4a1c', '#c22a16', '#ff9a4c')], 'done_belly': [paint.plain('#ffcf8e', .45, .12, .3, 6)], 'done_leg': [C.along([(0, '#dc3416'), (.5, '#f3602a'), (.8, '#ff9850'), (1, '#c8331a')])], 'done_claw': [C.along([(0, '#dc3416'), (.6, '#f1551f'), (1, '#ff9a52')])], 'done_tip': [C.along([(0, '#f1551f'), (1, '#7a2414')])]})
CRAB = .345
ALL.update({'item_crab': (crab_item(False), 512), 'item_crab_cooked': (crab_item(True), 512), 'isle_fire_ring': (fire_ring, 512), 'isle_fire_wood_1': (wood1, 512), 'isle_fire_wood_2': (wood2, 512), 'isle_fire_wood_3': (wood3, 512), 'isle_fire_embers': (embers, 512), 'item_oysters': (oyster_clump, 512), 'item_oysters_open': (lambda k: oyster_clump(k, True), 512), 'item_mussels': (mussel_clump, 512), 'item_mussels_open': (lambda k: mussel_clump(k, True), 512), 'isle_oyster_rock': (oyster_rock, 512), 'isle_mussel_rock': (mussel_rock, 512), 'isle_stew': (stew_disc, 512)})
