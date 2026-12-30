"""Broken rock, loose stones, tide pools and what lives in them."""
import bpy, bmesh
from mathutils import Vector
from models import *
from models import _w
import sites
def shell(out, band, edge, freq):
    """growth lines round the hinge. f = 0 at the hinge, 1 at the lip"""
    out, band, edge = lin(out), lin(band), lin(edge)
    def f(n, e): a = n.noise(e.P, (9, 9, 9), 3); w = n.m('SINE', n.mul(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .16)), freq * math.tau)); return dict(col=n.mix(n.step(e.f, .88, .99), n.mix(n.step(w, -.1, .7), out, band), edge), rough=.5, h=n.add(n.mul(w, .35), n.mul(a, .3)), dist=.003)
    return f
def poolp():
    def f(n, e): a = n.noise(e.P, (2.2, 2.2, 2.2), 3); c = n.ramp(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .3)), [(.0, lin('#1f8f93')), (.55, lin('#45bcae')), (.9, lin('#a9e6d2'))], True); return dict(col=c, rough=.08, h=n.mul(a, .3), dist=.01)
    return f
paint.MATS.update({
    'vine': [_w('#6f7a35', knots=False, seed=95)], 'vine_dry': [_w('#8b7440', knots=False, seed=96)], 'vine_leaf': [leafy('#b9d862', '#1d6a38', '#43a03c', '#93c84a', 1., 5., .55)], 'vine_leaf2': [leafy('#cfe07a', '#2c7d3c', '#66b540', '#bcd256', 1., 5., .55)],
    'pool_water': [poolp()], 'pool_weed': [leafy('#7d8f3a', '#39561f', '#5e7a2a', '#93a03c', 1., 3., .35)],
    'oyster': [shell('#7a6a58', '#b9a88c', '#e2d6bc', 5.)], 'nacre': [paint.plain('#e9e0d2', .22, .12, .2, 5)], 'oyster_meat': [paint.plain('#cbb693', .25, .25, .5, 16)], 'mussel': [shell('#20283f', '#39466a', '#6d6a78', 4.)], 'mussel_in': [paint.plain('#aeb6cf', .22, .2, .2, 5)], 'mussel_meat': [paint.plain('#e08a35', .3, .22, .5, 18)]})
def crag(k, at, size, planes, mat='isle_rock', bev=.022, yaw=0., tilt=(0, 0), floor=None, tint=1.):
    """a block broken along flat faces: what is left of a box after every plane (azimuth, elevation, distance as a share of the half size) has taken its cut. f = 1 on the worn arris"""
    size = np.asarray(size, float) / 2; at = np.asarray(at, float); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2.4)
    for a, e, h in planes:
        a, e = math.radians(a), math.radians(e); n = Vector((math.cos(e) * math.sin(a), math.sin(e), math.cos(e) * math.cos(a))); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=n * h, plane_no=n, clear_outer=True); ed = [x for x in bm.edges if x.is_boundary]
        if ed: bmesh.ops.holes_fill(bm, edges=ed, sides=0)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.02); bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges)
    for v in bm.verts: v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    n0 = len(bm.faces)
    for x in bm.faces: x.tag = True
    r = bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES', profile=.5, clamp_overlap=True); new = set(r['faces']); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.verts.index_update()
    cy, sy = math.cos(yaw), math.sin(yaw); tx, tz = np.radians(tilt); Rx = np.array([[1, 0, 0], [0, math.cos(tx), -math.sin(tx)], [0, math.sin(tx), math.cos(tx)]]); Rz = np.array([[math.cos(tz), -math.sin(tz), 0], [math.sin(tz), math.cos(tz), 0], [0, 0, 1]]); M = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ Rx @ Rz
    P = np.array([v.co[:] for v in bm.verts]) @ M.T + at
    if floor is not None: P[:, 1] = np.maximum(P[:, 1], floor)
    F = []; UV = []; isl = []
    for i, x in enumerate(bm.faces):
        f = [v.index for v in x.verts]; nn = M @ np.array(x.normal[:]); g = unit(np.cross(nn, Y if abs(nn[1]) < .9 else X)); h = np.cross(nn, g); worn = 1. if x in new else .15; F.append(tuple(f)); UV.append([(float(P[j] @ g) * .7, float(P[j] @ h) * .7, worn) for j in f]); isl.append(i % 60)
    c = min(min(u[0] for u in t) for t in UV); UV = [[(u[0] - c, u[1], u[2]) for u in t] for t in UV]; bm.free(); k.add(P, F, UV, mat, tint=tint, isl=isl)
B1 = [(8, 4, .92), (70, -6, .98), (118, 12, .86), (176, -3, .95), (236, 9, .90), (300, -4, .97), (0, -90, 1.), (20, 82, .86), (52, 44, .84), (205, 50, .80), (290, 38, .93)]
B2 = [(0, 14, .84), (62, 2, .95), (140, -8, .92), (188, 16, .88), (262, -2, .98), (318, 10, .90), (0, -90, 1.), (250, 74, .72), (96, 58, .90), (350, 52, .92)]
B3 = [(25, -4, .96), (88, 10, .88), (152, 3, .94), (222, -7, .96), (285, 14, .85), (0, -90, 1.), (120, 80, .80), (10, 48, .88), (200, 40, .90)]
def boulder(k):   # split down the middle, the two halves slid a little apart
    crag(k, (-.26, .36, .02), (1.10, 1.30, 1.16), B1, yaw=.2, tilt=(4, 7), floor=-.25); crag(k, (.46, .20, -.08), (.86, .98, .98), B2, yaw=1.1, tilt=(-3, -12), floor=-.25); crag(k, (.30, .02, .58), (.46, .40, .38), B3, yaw=.6, tilt=(8, 5), floor=-.25)
def boulder_b(k):   # a leaning slab with its broken-off foot
    crag(k, (.05, .42, -.10), (1.36, 1.42, .74), B2, yaw=.35, tilt=(-17, 5), floor=-.25); crag(k, (-.30, .12, .42), (.92, .66, .62), B3, yaw=-.3, tilt=(6, -5), floor=-.25); crag(k, (.62, .04, .34), (.42, .40, .46), B1, yaw=2., tilt=(-6, 9), floor=-.25)
def boulder_c(k):   # layers, the upper ones broken further back
    crag(k, (0, .10, 0), (1.66, .70, 1.34), B3, yaw=.1, tilt=(2, 5), floor=-.25); crag(k, (-.16, .48, -.12), (1.24, .56, 1.00), B1, yaw=1.9, tilt=(-3, 6), floor=-.25); crag(k, (.12, .80, -.20), (.72, .42, .62), B2, yaw=.8, tilt=(5, 4)); crag(k, (.76, .02, .52), (.40, .34, .36), B1, yaw=.4, tilt=(-9, 3), floor=-.25)
def stones(k):
    rg = np.random.default_rng(12); P = (B1, B2, B3)
    for i in range(17):
        ring = 0 if i < 9 else 1 if i < 15 else 2; a = i * GOLD + .4; r = (.46, .23, .05)[ring] * rg.uniform(.85, 1.1); s = rg.uniform(.20, .30) * (1.1 if ring < 2 else 1.); crag(k, (math.sin(a) * r, (.055, .175, .285)[ring], math.cos(a) * r * .88), (s * rg.uniform(1., 1.35), s * rg.uniform(.65, .95), s), P[i % 3], bev=.009, yaw=a * 2.3, tilt=(rg.uniform(-16, 16), rg.uniform(-16, 16)), floor=-.06, tint=rg.uniform(.90, 1.10))
def strand(k, a, b, seed, r0=.022, n=5, wob=.09, leaves=8, tail=True, key=430, mat='vine'):
    rg = np.random.default_rng(seed); t = np.linspace(0, 1, n + 1)[:, None]; L = np.linalg.norm(b - a); ph = rg.uniform(0, 6); p = a + (b - a) * t + np.stack([np.sin(t[:, 0] * 5 + ph) * wob * t[:, 0] ** .5, 0 * t[:, 0], np.cos(t[:, 0] * 4 + ph) * wob * .8 * t[:, 0] ** .5], 1); i0 = len(k.uv); tube(k, p, np.linspace(r0, r0 * .45, n + 1), 4, mat)
    for i in range(leaves):
        q = (i + .6) / leaves; at = np.array([np.interp(q, t[:, 0], p[:, j]) for j in range(3)]); az = i * 2.2 + ph; d = V(math.sin(az), -.35, math.cos(az) * .8); two = (i + seed) % 3 == 0; leaf(k, at, d, Y + d * .3, rg.uniform(.17, .25), rg.uniform(.13, .17), 'vine_leaf2' if two else 'vine_leaf', key + two, droop=.45, thick=.010)
def pool(k):
    n = 26; rings = [(1.14, -.16), (1.10, .06), (1.00, .22), (.86, .305), (.72, .30), (.60, .19), (.42, .075), (.20, .055)]; P = []; w = lambda a, r: 1 + .07 * math.sin(2 * a + .6) + .05 * math.sin(5 * a + 2) + (.05 * math.sin(9 * a + 1) if r > .7 else 0)
    for q, (r, y) in enumerate(rings):
        for j in range(n): a = j / n * TAU; m = w(a, r); st = .035 * round(1.4 * math.sin(3 * a + 1.1)) if 1 < q < 5 else 0; P.append(V(math.sin(a) * r * m * .97, y + st, math.cos(a) * r * m * .86))
    P += [V(0, .05, 0), V(0, -.17, 0)]; F = []; c = len(rings) * n
    for q in range(len(rings) - 1):
        for j in range(n): F.append((q*n+j, q*n+(j+1)%n, q*n+n+(j+1)%n, q*n+n+j))
    l = (len(rings) - 1) * n
    for j in range(n): F += [(l+j, l+(j+1)%n, c), ((j+1)%n, j, c + 1)]
    cu = lambda f: [(P[i][0] * .9 + 1.2 + (1.1 if c + 1 in f else 0) * 2.3, P[i][2] * .9, .75 if n * 2 <= i < n * 5 else .1) for i in f]; k.add(P, F, [cu(f) for f in F], 'isle_rock', tint=1., isl=[0 if c + 1 not in f else 1 for f in F])
    for a, r, s, y in ((.5, .93, .42, .20), (1.75, .98, .34, .14), (2.9, .92, .46, .20), (4.1, .97, .36, .14), (5.3, .94, .40, .18)): crag(k, (math.sin(a) * r, y, math.cos(a) * r * .88), (s * 1.3, s * .85, s), (B1, B2, B3)[int(a) % 3], bev=.014, yaw=a, tilt=(5 * math.sin(a * 3), 6), floor=-.16)
    for a, r in ((.9, .30), (2.4, .36), (5.0, .22)): crag(k, (math.sin(a) * r, .09, math.cos(a) * r), (.15, .09, .12), B2, bev=.006, yaw=a * 3)
    for a in (3.5, 3.9, 1.3):
        for i in range(4): d = V(math.sin(a + i * 1.4), 1.1, math.cos(a + i * 1.4)); leaf(k, V(math.sin(a) * .50, .13, math.cos(a) * .44), d, V(math.sin(a), .2, math.cos(a)), .16, .05, 'pool_weed', 440, droop=.4, thick=.006)
    k.group = 1; k.child = 'water'; P = [V(0, .235, 0)] + [V(math.sin(a) * .69 * w(a, .5), .235, math.cos(a) * .69 * w(a, .5) * .86) for a in np.arange(n) / n * TAU]; P += [p - Y * .012 for p in P]; F = []
    for j in range(n): a, b = 1 + j, 1 + (j + 1) % n; F += [(0, a, b), (n + 1, n + 1 + b, n + 1 + a), (a, n + 1 + a, n + 1 + b, b)]
    k.add(P, F, [[(P[i][0] + 1, P[i][2] + (1.6 if min(f) > n else 0), 0. if i in (0, n + 1) else 1.) for i in f] for f in F], 'pool_water', tint=1.); k.group = 0
def valve(k, at, R, long, wide, up, mat, inner=None, yaw=0., tilt=0., roll=0., deep=.3, n=12, key=None, rough=.10, flat=False, seed=0):
    """one half of a shell, hollow side down when up is 1: hinge at `at`, growing along +z before it is turned"""
    rg = np.random.default_rng(seed); wob = rg.uniform(-rough, rough, n); P = []; U = []; from_ = V(0, 0, 0)
    for skin in (0, 1):
        for q in (.45, .78, 1.):
            for j in range(n): a = j / n * TAU; m = 1 + (wob[j] * q); x = math.sin(a) * wide * q * m; z = long * .5 - math.cos(a) * long * .5 * q * m; h = deep * R * (1 - q ** 2.2) + .012 * R + (-.020 * R * (j % 2) * (rough > .05) * q); y = h if skin == 0 else h - (.085 * R if q < 1 else .05 * R); P.append(V(x * R, up * y, z * R)); U.append((x * R * 3 + .5 + skin * .8, z * R * 3, min(1, z / long * .7 + .3 * q)))
    P += [V(0, up * (deep * R + .012 * R), long * R * .5), V(0, up * (deep * R + .012 * R - .085 * R), long * R * .5)]; U += [(.5, long * R * 1.5, .45), (1.3, long * R * 1.5, .45)]; F = []; mt = []
    for s in (0, 1):
        for q in range(2):
            for j in range(n): F.append((s*3*n+q*n+j, s*3*n+q*n+(j+1)%n, s*3*n+q*n+n+(j+1)%n, s*3*n+q*n+n+j)[::1 if s else -1]); mt.append(s)
        for j in range(n): F.append((s*3*n+j, s*3*n+(j+1)%n, 6*n+s)[::-1 if s else 1]); mt.append(s)
    for j in range(n): F.append((2*n+j, 2*n+(j+1)%n, 5*n+(j+1)%n, 5*n+j)[::-1]); mt.append(0)
    i0 = len(k.P); f0 = len(k.uv); k.add(P, F, [[U[i] for i in f] for f in F], [(inner or mat) if q else mat for q in mt], tint=1.)
    if key is not None: share(k, f0, key)
    turn(k, i0, X, -tilt); turn(k, i0, Z, roll); turn(k, i0, Y, yaw, move=at)
def oysters(k):
    crag(k, (0, .035, 0), (.46, .22, .40), B3, bev=.012, yaw=.4, tilt=(3, 4), floor=-.05)
    for i, (x, y, z, w, t, r) in enumerate(((.02, .125, .02, 20, 12, 0), (-.10, .12, .06, 300, 18, 8), (.12, .11, -.03, 95, 14, -6), (-.04, .125, -.10, 200, 16, 5), (.10, .10, .10, 55, 6, 10), (-.15, .085, -.05, 250, -4, 0), (.04, .16, -.02, 140, 24, -8), (-.02, .085, .15, 350, -8, 4))):
        for u in (1, -1): valve(k, V(x, y, z), .115, 1.05, .40, u, 'oyster', yaw=w, tilt=t, roll=r, deep=.22 if u > 0 else .14, n=10, key=451 + (u < 0), rough=.12, seed=3)
def oyster_open(k):
    valve(k, V(0, .028, -.055), .115, 1.05, .40, -1, 'oyster', 'nacre', deep=.20, n=16, rough=.12, seed=3); valve(k, V(0, .034, -.058), .115, 1.05, .40, 1, 'oyster', 'nacre', tilt=112, deep=.16, n=16, rough=.12, seed=3)
    k.ball(V(0, .0245, .008), .030, 'oyster_meat', 14, 7, flat=.36, squash=.78); k.ball(V(.004, .031, -.014), .013, 'nacre', 10, 6, flat=.5)
def mussels(k):
    crag(k, (0, .02, 0), (.40, .16, .34), B1, bev=.010, yaw=.2, tilt=(2, -3), floor=-.05); rg = np.random.default_rng(8)
    for i in range(19):
        q = (i + .5) / 19; r = .215 * math.sqrt(q); a = i * GOLD; at = V(math.sin(a) * r, .092 - .10 * q ** 2, math.cos(a) * r * .88); w = math.degrees(a) + rg.uniform(-25, 25)
        for u in (1, -1): valve(k, at, .078 * rg.uniform(.85, 1.15), 1.15, .30, u, 'mussel', yaw=w, tilt=62 - 38 * q + rg.uniform(-8, 8), roll=rg.uniform(-70, 70) * .5, deep=.24, n=8, key=461, rough=.02, seed=1)
def mussel(k): [valve(k, V(0, .021, -.045), .078, 1.15, .30, u, 'mussel', deep=.25, n=14, rough=.02, seed=1) for u in (1, -1)]
def mussel_open(k):
    valve(k, V(0, .021, -.045), .078, 1.15, .30, -1, 'mussel', 'mussel_in', deep=.25, n=14, rough=.02, seed=1); valve(k, V(0, .024, -.046), .078, 1.15, .30, 1, 'mussel', 'mussel_in', tilt=74, deep=.25, n=14, rough=.02, seed=1); k.ball(V(0, .0175, .003), .021, 'mussel_meat', 12, 7, flat=.42, squash=.62)
def raft_crack(k):
    """a split across the raft's deck: a dark jagged gap with the wood standing up along it. Lies on the logs, length along x"""
    xs = np.linspace(-.45, .45, 13); w = [.002, .010, .016, .013, .022, .019, .026, .020, .023, .013, .015, .008, .002]; c = [.0, .012, -.008, .010, -.012, .004, .018, -.006, .010, -.012, .004, -.004, .0]; P = []; F = []
    for x, a, m in zip(xs, w, c): P += [V(x, .010, m - a), V(x, .010, m + a), V(x, .001, m + a), V(x, .001, m - a)]
    for i in range(12):
        for q in range(4): F.append((i*4+q, i*4+(q+1)%4, i*4+4+(q+1)%4, i*4+4+q))
    F += [(3, 2, 1, 0), (48, 49, 50, 51)]; k.add(P, F, [[(P[i][0] + .5, P[i][2] + P[i][1] * 2, .5) for i in f] for f in F], 'score', tint=1.)
    for i, (x, s, L, h) in enumerate(((-.30, 1, .16, .030), (-.20, -1, .20, .038), (-.05, 1, .22, .050), (.06, -1, .15, .034), (.17, 1, .19, .044), (.28, -1, .17, .028), (.36, 1, .10, .020))): m = float(np.interp(x, xs, c)); z = m + s * .016; k.poly([V(x - L / 2, .006, z + s * .034), V(x - L * .15, h * .6, z + s * .008), V(x + L * .42, h, z - s * .006), V(x + L * .20, h * .5, z + s * .026), V(x + L * .5, .008, z + s * .040)], unit(V(-.1, 1, -s * .5)), .009, 'fresh', end='fresh', grain=X)
import hut
ALL.update({'isle_boulder': (boulder, 512), 'isle_boulder_b': (boulder_b, 512), 'isle_boulder_c': (boulder_c, 512), 'isle_stones': (stones, 512), 'isle_pool': (pool, 1024), 'isle_oysters': (oysters, 512), 'isle_oyster_open': (oyster_open, 512), 'isle_mussels': (mussels, 512), 'isle_mussel': (mussel, 512), 'isle_mussel_open': (mussel_open, 512), 'raft_crack': (raft_crack, 512)})
