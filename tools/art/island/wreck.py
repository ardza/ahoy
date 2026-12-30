"""The bones of an old ship, half sunk in the sand: keel along z, stem in front. One walks in between the frames."""
from models import *
import hut
paint.MATS.update({'bone': [hut.weathered('#a5754d', '#5f3a26', seed=6.2, rust=False, wet=.55)], 'bone2': [hut.weathered('#8a5e3e', '#4a2d1f', seed=9.4, rust=False, wet=.75)], 'bone_end': [paint.endg('#a8794d')]})
LIST = math.radians(7)   # she lies a little on her side
def beam(k, path, w, d, side, mat, broken=(False, True), tint=1., seed=0):
    """squared timber with worn corners along a path. w across side, d through; a number or one per point. A broken end runs out into splinters"""
    rg = np.random.default_rng(seed); p = np.asarray(path, float); m = len(p); w = np.broadcast_to(w, m) / 2; d = np.broadcast_to(d, m) / 2; t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; P = []; c = .30; L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); R = [(-1, -1 + c), (-1, 1 - c), (-1 + c, 1), (1 - c, 1), (1, 1 - c), (1, -1 + c), (1 - c, -1), (-1 + c, -1)]
    for i in range(m):
        s = unit(np.asarray(side, float) - t[i] * np.dot(side, t[i])); n = np.cross(t[i], s); e = (i == 0 and broken[0]) or (i == m - 1 and broken[1])
        for a, b in R: P.append(p[i] + s * a * w[i] * (.86 if e else 1) + n * b * d[i] * (.86 if e else 1) + t[i] * ((rg.uniform(-.05, .24) if i else -rg.uniform(-.05, .24)) if e else 0))
    g = [0]; n = 8
    for j in range(n): x = math.hypot((R[(j+1) % n][0] - R[j][0]) * w.max(), (R[(j+1) % n][1] - R[j][1]) * d.max()); g.append(g[-1] + x)
    F = []; U = []; I = []; M = []
    for i in range(m - 1):
        for j in range(n): F.append((i*n+j, i*n+(j+1)%n, i*n+n+(j+1)%n, i*n+n+j)); f = 1. if j % 2 else 0.; U.append([(L[i], g[j], f), (L[i], g[j+1], f), (L[i+1], g[j+1], f), (L[i+1], g[j], f)]); I.append(0); M.append(mat)
    for e, i in ((1, 0), (2, m - 1)): js = list(range(n)); F.append(tuple(i*n+j for j in (js[::-1] if e == 1 else js))); U.append([(R[j][0] * w[i], R[j][1] * d[i], .5) for j in (js[::-1] if e == 1 else js)]); I.append(e); M.append('bone_end')
    k.add(P, F, U, M, tint=tint, isl=I)
def tilt(p): c, s = math.cos(LIST), math.sin(LIST); x, y, z = p; return V(x * c - (y + .3) * s, x * s + (y + .3) * c - .3, z)
#        z, half breadth, height left on the -x and +x side
FRAMES = ((-3.55, 1.45, 1.5, 2.3), (-2.15, 1.80, 2.5, 3.1), (-.75, 1.92, 2.9, 2.0), (.65, 1.88, 1.5, 3.25), (2.05, 1.62, 2.7, 2.9), (3.40, 1.12, 3.1, 2.2))
def side(z, b, sg, h):
    """the curve of one frame from the keel to where it broke off"""
    q = [V(0, -.42, z), V(sg * b * .52, -.36, z), V(sg * b * .90, .12, z), V(sg * b * 1.05, .95, z), V(sg * b * .97, 1.9, z), V(sg * b * .60, 3.4, z)]; c = curve(q, 4); y = c[:, 1]; j = int(np.argmax(y >= h)) if (y >= h).any() else len(c) - 1; c = c[:j + 1]; i = np.unique(np.linspace(0, len(c) - 1, 7).round().astype(int)); return [tilt(x) for x in c[i]]
def hull(z, y, sg):
    """outside of the frames at a height, between two frames"""
    b = np.interp(z, [f[0] for f in FRAMES], [f[1] for f in FRAMES]); s = np.interp(y, [-.3, .12, .95, 1.9, 3.5], [.6, .90, 1.05, .97, .58]); return tilt(V(sg * (b * s + .17), y, z))
def ribs(k):
    keel = [tilt(V(0, y, z)) for y, z in ((-.50, -4.35), (-.50, -2.5), (-.50, 0), (-.50, 2.4), (-.42, 3.5))]; beam(k, keel, .30, .34, X, 'bone2', (True, False), seed=1)
    stem = curve([V(0, -.46, 3.35), V(0, -.25, 3.95), V(0, .55, 4.38), V(0, 1.7, 4.55), V(0, 3.1, 4.72)], 3); beam(k, [tilt(p) for p in stem[[0, 2, 4, 6, 8, 10, len(stem) - 1]]], [.36, .36, .35, .34, .32, .30, .27], [.52, .52, .50, .46, .43, .39, .34], X, 'bone', (False, True), seed=2)
    beam(k, [tilt(V(0, -.45, -4.10)), tilt(V(.02, .30, -4.24)), tilt(V(.03, 1.25, -4.42))], [.28, .27, .24], [.36, .34, .28], X, 'bone2', (False, True), seed=3)
    for i, (z, b, l, r) in enumerate(FRAMES):
        for sg, h in ((-1, l), (1, r)): p = side(z, b, sg, h); m = len(p); beam(k, p, np.linspace(.29, .20, m), np.linspace(.33, .21, m), Z, 'bone' if (i + (sg > 0)) % 3 else 'bone2', (False, True), 1 + .05 * ((i * 2 + sg) % 3 - 1), 10 + i * 2 + (sg > 0))
    #     side, height, from, to, width
    for i, (sg, y, z0, z1, w) in enumerate(((1, .30, -3.75, 2.55, .27), (1, .62, -3.6, .85, .26), (1, 2.05, -2.45, -.1, .24), (-1, .28, -2.5, 3.65, .27), (-1, .60, .30, 3.6, .25), (-1, 2.35, 1.75, 3.75, .24))):
        n = max(3, int(round((z1 - z0) / 1.4)) + 1); zz = np.linspace(z0, z1, n); beam(k, [hull(z, y, sg) + V(0, .03 * math.sin(z * 2 + i), 0) for z in zz], .055, w, V(sg, .12, 0), 'bone2' if i % 2 else 'bone', (True, True), .95 + .05 * (i % 3), 40 + i)
    beam(k, [tilt(V(-1.90, 1.62, -.56)), tilt(V(-.55, 1.02, -.52)), tilt(V(.65, .42, -.42)), tilt(V(1.28, .06, -.36))], .20, .20, Z, 'bone', (True, True), .97, 60)   # a deck beam, down at one end
    beam(k, [V(-2.9, .02, 1.3), V(-2.5, .07, 2.3), V(-2.35, .05, 3.2)], .26, .06, V(1, .1, 0), 'bone2', (True, True), 1.05, 61); beam(k, [V(2.35, .03, -3.9), V(2.75, .08, -2.9), V(2.95, .02, -2.2)], .24, .06, V(1, -.12, 0), 'bone', (True, True), .95, 62)
ALL.update({'isle_wreck_ribs': (ribs, 1024)})
