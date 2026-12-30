"""A fire on the beach and what is cooked on it: the ring of stones, the wood going in piece by piece, what is left, shells and stew."""
from models import *
from models import _w
import sites, shore, hut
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
rockp = paint.MATS['isle_rock'][0]; stick = hut.weathered('#a08c74', '#5b4a3b', seed=5.3, rust=False, wet=-9.); stick2 = hut.weathered('#8c765f', '#4b3a2e', seed=6.1, rust=False, wet=-9.)
def wetrock(n, e):
    """dark where the tide stands, slippery green above it"""
    d = rockp(n, e); p, h, nz = sites.world(n); a = n.noise(p, (3.2, 3.2, 3.2), 3); q = n.add(h, n.mul(n.m('SUBTRACT', a, .5), .25)); d['col'] = n.mix(n.mul(n.step(q, .42, .16), .62), d['col'], lin('#3a3130')); d['col'] = n.mix(n.mul(n.mul(n.step(q, .12, .24), n.step(q, .44, .30)), n.mul(n.step(a, .44, .58), .8)), d['col'], lin('#5d7431')); d['rough'] = n.add(.38, n.mul(n.step(q, .2, .5), .4)); return d
paint.MATS.update({'fire_stone': [sooty(rockp)], 'wet_rock': [wetrock], 'ashes': [ashes], 'stick': [stick], 'stick2': [stick2], 'stick_end': [paint.endg('#c49a66')], 'burnt': [charred(stick, .20, .27)], 'coal': [paint.plain('#241c1a', .9, .5, .6, 14, spots='#8d8279')], 'stew': [stew], 'stew_bit': [paint.plain('#d98a3c', .4, .2, .4, 20)], 'stew_bit2': [paint.plain('#b9a052', .45, .2, .4, 20)], 'stew_leaf': [paint.plain('#5f8a3a', .5, .2, .4, 20)], 'barnacle': [paint.plain('#cfc3ad', .8, .25, .5, 22)]})
def mound(k, r, h, mat, n=14, seed=0, y=0.):
    rg = np.random.default_rng(seed); w = rg.uniform(.9, 1.08, n); P = [V(0, y + h, 0)] + [V(math.sin(a) * r * f * w[j], y + h * g, math.cos(a) * r * f * w[j]) for f, g in ((.55, .72), (1., .02)) for j, a in enumerate(np.arange(n) / n * TAU)] + [V(0, y - .02, 0)]; b = 1 + n; F = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)] + [(1 + j, b + j, b + (j + 1) % n, 1 + (j + 1) % n) for j in range(n)] + [(2 * n + 1, b + (j + 1) % n, b + j) for j in range(n)]
    k.add(P, F, [[(P[i][0] + r, P[i][2], .5) for i in f] for f in F], mat, tint=1., isl=[0] * (2 * n) + [1] * n)
def fire_ring(k):
    """nine stones. The four at the ends of the axes have a flat top: food is laid on them"""
    for i, (x, z) in enumerate(((1, 0), (0, 1), (-1, 0), (0, -1))): crag(k, (x * .465, .05, z * .465), (.215, .22, .235), [(8 + 40 * i, 3, .94), (84 + 23 * i, -4, .97), (160 + 11 * i, 5, .92), (250 - 17 * i, -2, .96), (0, -90, 1.), (0, 90, 1.), (30 + 70 * i, 48, .97)], 'fire_stone', bev=.016, yaw=i * 1.9, floor=-.05)
    for i, (a, s, h) in enumerate(((45, 1., .22), (128, 1.12, .19), (152, .72, .15), (222, 1.06, .21), (318, .96, .18))): q = math.radians(a); crag(k, (math.sin(q) * .455, h * .32, math.cos(q) * .455), (.23 * s, h * 1.36, .20 * s), (B1, B2, B3)[i % 3], 'fire_stone', bev=.014, yaw=q * 1.3, tilt=(6 - 4 * i, 5), floor=-.05)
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
def oyster_clump(k, open_=False):
    for i, (x, y, z, w, t, r) in enumerate(SHUT):
        s = (.100, .106, .096, .078)[i]; g = V(math.sin(math.radians(w)), 0, math.cos(math.radians(w))); o = V(x, y, z) - g * s * .5; inn = 'nacre' if open_ else None
        valve(k, o, s, 1.08, .42, -1, 'oyster', inn, yaw=w, tilt=-t, roll=r, deep=.20, n=10, key=None if open_ else 452, rough=.12, seed=3); valve(k, o + Y * .004, s, 1.08, .42, 1, 'oyster', inn, yaw=w, tilt=t + (58 + 9 * i if open_ else 0), roll=r, deep=.17, n=10, key=None if open_ else 451, rough=.12, seed=3)
        if open_: k.ball(o + g * s * .56 - Y * .004, s * .29, 'oyster_meat', 9, 5, flat=.40, squash=.8)
def mussel_clump(k, open_=False):
    rg = np.random.default_rng(11)
    for i in range(8 if open_ else 9):
        a = i * GOLD; q = math.sqrt((i + .5) / 9); at = V(math.sin(a) * q * .072, .030 + .040 * (1 - q), math.cos(a) * q * .058); w = math.degrees(a) + rg.uniform(-30, 30); s = .072 * rg.uniform(.88, 1.12); t = 52 - 44 * q + rg.uniform(-8, 8); r = rg.uniform(-25, 25)
        for u in (1, -1): valve(k, at, s, 1.15, .31, u, 'mussel', 'mussel_in' if open_ else None, yaw=w, tilt=t + (u * 21 if open_ else 0), roll=r, deep=.25, n=8, key=None if open_ else 461, rough=.02, seed=1)
        if open_: d = V(math.sin(math.radians(w)) * math.cos(math.radians(t)), math.sin(math.radians(t)), math.cos(math.radians(w)) * math.cos(math.radians(t))); k.ball(at + d * s * .52, s * .24, 'mussel_meat', 8, 5, axis=unit(np.cross(d, V(math.cos(a), .1, -math.sin(a)))), flat=.5)
def barnacles(k, spots, seed):
    rg = np.random.default_rng(seed)
    for x, y, z, m in spots:
        for i in range(m): a = i * GOLD; r = .035 * math.sqrt(i); s = rg.uniform(.014, .024); k.lathe([(s, 0), (s * .62, s * .9), (s * .34, s * .55)], (x + math.sin(a) * r, y, z + math.cos(a) * r), 'barnacle', Y, 6)
def oyster_rock(k): crag(k, (-.18, .22, .02), (1.02, .86, .92), B3, 'wet_rock', bev=.026, yaw=.3, tilt=(3, 4), floor=-.15); crag(k, (.44, .12, .10), (.56, .60, .66), B1, 'wet_rock', bev=.022, yaw=1.4, tilt=(-4, -7), floor=-.15); crag(k, (.10, .03, -.40), (.52, .34, .34), B2, 'wet_rock', bev=.018, yaw=.7, tilt=(3, 5), floor=-.15)
def mussel_rock(k): crag(k, (.14, .26, -.04), (.92, .94, .84), B2, 'wet_rock', bev=.026, yaw=.9, tilt=(-5, 4), floor=-.15); crag(k, (-.42, .10, .08), (.62, .58, .72), B3, 'wet_rock', bev=.022, yaw=2.2, tilt=(4, 6), floor=-.15); crag(k, (.30, .02, .40), (.48, .32, .30), B1, 'wet_rock', bev=.018, yaw=.2, tilt=(4, -3), floor=-.15)
STEW = .13   # half as wide as the pot inside
def stew_disc(k):
    n = 18; R = STEW; P = [V(0, .004, 0)] + [V(math.sin(a) * R, y, math.cos(a) * R) for y in (0, -.012) for a in np.arange(n) / n * TAU] + [V(0, -.012, 0)]; F = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)] + [(1 + j, 1 + n + j, 1 + n + (j + 1) % n, 1 + (j + 1) % n) for j in range(n)] + [(2 * n + 1, 1 + n + (j + 1) % n, 1 + n + j) for j in range(n)]; k.add(P, F, [[(P[i][0] + 1, P[i][2] + (.5 if min(f) > n else 0), .5) for i in f] for f in F], 'stew', tint=1., isl=[0] * (2 * n) + [1] * n)
    for i, (x, z, s, m) in enumerate(((.3, .2, .17, 'stew_bit'), (-.4, .35, .14, 'stew_bit2'), (-.1, -.5, .18, 'stew_bit'), (.5, -.25, .13, 'stew_bit2'), (-.55, -.15, .15, 'stew_bit'), (.05, .62, .12, 'stew_bit2'))): crag(k, (x * R, .002, z * R), (s * R * 1.5, s * R * 1.1, s * R * 1.2), B2[:6], m, bev=.0025, yaw=i * 1.7, tilt=(9, 12))
    for i in range(5): a = i * GOLD + 1; c = V(math.sin(a) * R * .55, .006, math.cos(a) * R * .55); t = V(math.sin(a * 3), .1, math.cos(a * 3)); u = unit(np.cross(Y, t)); k.poly([c - t * .010, c + u * .004, c + t * .010, c - u * .004], Y, .002, 'stew_leaf')
ALL.update({'isle_fire_ring': (fire_ring, 512), 'isle_fire_wood_1': (wood1, 512), 'isle_fire_wood_2': (wood2, 512), 'isle_fire_wood_3': (wood3, 512), 'isle_fire_embers': (embers, 512), 'item_oysters': (oyster_clump, 512), 'item_oysters_open': (lambda k: oyster_clump(k, True), 512), 'item_mussels': (mussel_clump, 512), 'item_mussels_open': (lambda k: mussel_clump(k, True), 512), 'isle_oyster_rock': (oyster_rock, 512), 'isle_mussel_rock': (mussel_rock, 512), 'isle_stew': (stew_disc, 512)})
