"""The raft with its edge in twelve pieces, and what the shark leaves of each: scratched, cracked, bitten out.
Everything is cut out of the finished raft.fbx, so wood, rope and paint run through without a seam.
python raftwear.py in.fbx outdir   (in.fbx is the raft in one piece, as tools/art/ship exports it: run this again whenever that is exported anew)"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'ship'))
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
CROWN = [-1.5, -1.065, -.709, -.371, .007, .356, .723, 1.065, 1.5]   # where one log ends and the next begins, along z
V = lambda *a: np.array(a, float)
def bl(p): return Vector((-p[0], -p[2], p[1]))
def un(p): return V(-p[0], p[2], -p[1])
def place(i):
    """edge (0 +Z, 1 +X, 2 -Z, 3 -X), centre along the edge, and the box the piece fills: lo, hi. Along the edge, left to right for somebody looking out"""
    e, s = divmod(i, 3); t = (s - 1) * .75
    if e in (0, 2):
        x = t if e == 0 else -t; a, b = (x - .36, x + .36) if s == 1 else ((.385, 1.125) if x > 0 else (-1.125, -.385)); return e, x, (V(a, -9, 1.0) if e == 0 else V(a, -9, -9)), (V(b, 9, 9) if e == 0 else V(b, 9, -1.0))
    z = -t if e == 1 else t; n = {-1: 1, 0: 3, 1: 5}[int(round(z / .75))]; c = (CROWN[n] + CROWN[n + 2]) / 2; return e, c, (V(1.47, -9, CROWN[n] - .02) if e == 1 else V(-9, -9, CROWN[n] - .02)), (V(9, 9, CROWN[n + 2] + .02) if e == 1 else V(-1.47, 9, CROWN[n + 2] + .02))
def loose(o):
    """the raft's parts: logs, beams, turns of rope and so on"""
    bm = bmesh.new(); bm.from_mesh(o.data); seen = {}; k = 0
    for f in bm.faces:
        if f.index in seen: continue
        st = [f]; seen[f.index] = k
        while st:
            for v in st.pop().verts:
                for g in v.link_faces:
                    if g.index not in seen: seen[g.index] = k; st.append(g)
        k += 1
    P = [[] for _ in range(k)]
    for f in bm.faces: P[seen[f.index]] += [un(v.co) for v in f.verts]
    bm.free(); return seen, [(np.min(p, 0), np.max(p, 0)) for p in P]
def belongs(i, lo, hi):
    """whether this part of the raft is cut at place i: logs' ends or sides, and the rope round them. Beams, mast step and coil stay whole"""
    e, c, a, b = place(i); m = (lo + hi) / 2; s = hi - lo
    if s[0] > 3: return (m[2] > 1.2 if e == 0 else m[2] < -1.2) if e in (0, 2) else a[2] < m[2] < b[2]   # a log
    if s[1] > .45 and s[0] < .06: return e in (0, 2) and a[0] < m[0] < b[0] and (m[2] > 0) == (e == 0)   # a full turn round an outer log
    if .1 < s[1] < .13 and s[2] < .12 and s[0] < .12 or .28 < s[0] < .32 and s[1] < .06: return e == 2 and a[0] < m[0] < b[0]   # cleats
    return .30 < s[0] < .40 and s[1] > .18 and e in (1, 3) and a[2] < m[2] < b[2] and (m[0] > 0) == (e == 1)   # loops over the cross beams
def raw_uv(p, n, seed=0., deep=False):
    """the raw wood picture has three bands: fresh along the grain, darker further in, broken ends"""
    if abs(n[0]) > .86: return ((p[2] * 1.1 + seed) % 1 * .5 + .02, .02 + min(.22, max(0., -p[1] * .45)))
    u = .02 + .96 * min(1., max(0., (p[0] - seed) / .95 + .5)); v = .13 + (.62 * p[1] + .42 * (p[2] if p[2] * n[2] <= 0 else -p[2])) * .42 % .13; return (u, (.30 if deep else .66) + v - .13 + .06)
def closest(o):
    """answers with the raft's own smooth normal at a point"""
    me = o.data; me.calc_loop_triangles(); T = [(tuple(t.vertices), tuple(t.loops)) for t in me.loop_triangles]; co = [v.co.copy() for v in me.vertices]; tree = BVHTree.FromPolygons(co, [t[0] for t in T]); N = [Vector(c.vector) for c in me.corner_normals]
    from mathutils.interpolate import poly_3d_calc
    def f(p, n):
        best = None
        for q, m, i, d in tree.find_nearest_range(p, .004):
            s = d - .01 * abs(m.dot(n))
            if best is None or s < best[0]: best = (s, q, i)
        if best is None: return n
        v, l = T[best[2]]; w = poly_3d_calc([co[a] for a in v], best[1]); r = sum((N[a] * b for a, b in zip(l, w)), Vector()); return r.normalized() if r.length > .1 else n
    return f
def lump(rg, c, r, sub=2, rough=.14):
    """a rough closed ball, the shape one bite takes away"""
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.); a = rg.uniform(0, 6, 3)
    for v in bm.verts: q = un(v.co); s = 1 + rough * (math.sin(q[0] * 4 + a[0]) * math.sin(q[1] * 5 + a[1]) + .6 * math.sin(q[2] * 6 + a[2])); v.co = bl(np.asarray(c) + q * np.asarray(r) * s)
    return bm
def prism(P, up, h0, h1):
    """a closed wedge: outline P wide at height h1 along `up`, a thin line at h0"""
    bm = bmesh.new(); P = [np.asarray(q, float) for q in P]; m = len(P) // 2; mid = [(P[j] + P[-1 - j]) / 2 for j in range(m)]; top = [bm.verts.new(bl(q + up * h1)) for q in P]; low = [bm.verts.new(bl(q + up * h0)) for q in mid]; side = low + low[::-1]
    for j in range(len(P)):
        a, b, c, d = top[j], top[(j + 1) % len(P)], side[(j + 1) % len(P)], side[j]; f = [q for q in (a, b, c, d)]; f = [q for t, q in enumerate(f) if q not in f[:t]]
        if len(f) > 2: bm.faces.new(f)
    for j in range(m - 1): bm.faces.new((top[j], top[-1 - j], top[-2 - j], top[j + 1]))
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); return bm
def streak(rg, pts, w, up, depth, jag=.0, lift=.018):
    """a groove or a crack along pts: pointed at both ends, `w` wide at the surface, `depth` deep"""
    w = w * (depth + lift) / depth
    pts = [np.asarray(q, float) for q in pts]; n = len(pts); L, R = [], []
    for j, p in enumerate(pts):
        d = pts[min(j + 1, n - 1)] - pts[max(j - 1, 0)]; s = np.cross(up, d); s = s / (np.linalg.norm(s) + 1e-9); f = max(.10, math.sin(math.pi * (j + .3) / (n - .4)) ** .6); L.append(p + s * w / 2 * f + s * rg.uniform(-jag, jag)); R.append(p - s * w / 2 * f + s * rg.uniform(-jag, jag))
    return prism(L + R[::-1], up, -depth, lift)
def cutters(i, stage):
    """what is taken away at place i, in raft metres"""
    e, c, lo, hi = place(i); rg = np.random.default_rng(100 * i + stage); O = {0: V(0, 0, 1), 1: V(1, 0, 0), 2: V(0, 0, -1), 3: V(-1, 0, 0)}[e]; A = V(1, 0, 0) if e in (0, 2) else V(0, 0, 1); E = 1.5 if e in (0, 2) else (1.78 if e == 1 else 1.70); Y = V(0, 1, 0); half = .29 if e in (0, 2) else .29; at = lambda a, y, out: A * (c + a) + Y * y + O * (E + out); B = []
    if stage < 2:   # rows of teeth: over the deck and down the outer face
        k = 7 if stage == 0 else 5; slant = rg.uniform(.10, .20) * rg.choice([-1, 1])
        for j in range(k):
            a = (j / (k - 1) - .5) * 2 * half * .86 + rg.uniform(-.02, .02); L = rg.uniform(.13, .24) * (1 if j % 3 else 1.2); top = 0.0 if e in (0, 2) else -.004
            B.append(streak(rg, [at(a + slant * t * L, top, -.045 - (.10 if e in (0, 2) else .05) - L * t * .75) for t in (0, .3, .65, 1)], rg.uniform(.024, .038), Y, .016, .003))
            if j % 2 == 0 and e in (0, 2): r = .222; B.append(streak(rg, [A * (c + a - slant * .15 * t) + V(0, -r, 0) + (Y * math.sin(q) + O * math.cos(q)) * r + O * (1.283) for t, q in ((0, 1.02), (.5, .72), (1, .42), (1.5, .12))], rg.uniform(.026, .038), (Y * .55 + O * .83), .020, .003))
        if e in (1, 3):
            for j in range(4): B.append(streak(rg, [at((j - 1.5) * .15 + .02 * t, -.07 - .06 * t, .0) for t in (0, 1, 2, 3)], .032, O, .05, .003, .03))
    if stage == 1:   # splits along the grain, broken edge
        if e in (0, 2):
            for j, (y, back) in enumerate(((0., .13), (0., .24))): x0 = rg.uniform(-.05, .05); L = (.60, .42)[j]; B.append(streak(rg, [at(x0 + L * (t - .5), y, -back + rg.uniform(-.016, .016)) for t in np.linspace(0, 1, 9)], (.040, .026)[j], Y, (.13, .09)[j], .006))
            B.append(streak(rg, [at(.54 * (t - .5), -.20 + rg.uniform(-.012, .012), .0) for t in np.linspace(0, 1, 8)], .034, O, .10, .005, .03))
            for j in range(4): B.append(lump(rg, at((j - 1.5) * .125 + rg.uniform(-.02, .02), -.045 - .03 * (j % 2) + rg.uniform(-.01, .01), -.045), (rg.uniform(.10, .15), rg.uniform(.034, .052), rg.uniform(.05, .075)), 2, .16))   # a strip along the edge has split off
            B.append(lump(rg, at(rg.choice([-1, 1]) * .24, -.13, -.006), (.045, .055, .05), 1, .2))
        else:
            for j in range(4): z = (j - 1.5) * .165; B.append(streak(rg, [at(z + rg.uniform(-.012, .012), 0., .02 - .29 * t) for t in np.linspace(0, 1, 7)], rg.uniform(.022, .040), Y, .17, .005))
            for j in range(3): B.append(lump(rg, at((j - 1) * .20 + rg.uniform(-.03, .03), -.05, -.01), (.07, .07, .085), 2))
    if stage == 2:
        d = .30 if e in (0, 2) else .27; n = 6
        for j in range(n):   # one scallop for each big tooth, set on an arc
            t = (j / (n - 1) - .5) * 2; q = math.sqrt(max(0, 1 - (t * .92) ** 2)); B.append(lump(rg, at(t * half * .86, -.03 - .03 * q, -d * (.30 + .52 * q)), (.092, .26 + .06 * q, .085 + .035 * q) if e in (0, 2) else (.10 + .03 * q, .25, .092), 2, .05))
        B.append(lump(rg, at(0, -.03, -d * .30), (half * .88, .30, d * .62) if e in (0, 2) else (d * .62, .29, half * .88), 3, .05))
    return B
def shards(i, stage):
    """splinters that stand out of the break, pointed, along the grain"""
    e, c, lo, hi = place(i); rg = np.random.default_rng(100 * i + 50 + stage); O = {0: V(0, 0, 1), 1: V(1, 0, 0), 2: V(0, 0, -1), 3: V(-1, 0, 0)}[e]; out = []
    def one(a, d, w, t):
        a, d = np.asarray(a, float), np.asarray(d, float); s = np.cross(d, V(0, 1, 0)); s = s / np.linalg.norm(s) * w / 2; u = np.cross(s, d); u = u / np.linalg.norm(u) * t / 2; bm = bmesh.new(); q = [bm.verts.new(bl(p)) for p in (a - s - u, a + s - u, a + s + u, a - s + u, a + d * .62 + s * .55 - u * .7, a + d * .62 + s * .5 + u * .7, a + d + u * .3)]
        for f in ((0, 3, 2, 1), (0, 1, 4), (1, 2, 5, 4), (2, 3, 5), (3, 0, 4, 5), ): pass
        bmesh.ops.convex_hull(bm, input=q); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); out.append(bm)
    if stage == 1:
        for j in range(5):
            if e in (0, 2): s = rg.choice([-1, 1]); one(V(c + rg.uniform(-.2, .2), -.012, 0) + O * (1.5 - rg.choice([.13, .24]) + rg.uniform(-.02, .02)), V(s * rg.uniform(.10, .17), rg.uniform(.025, .050), 0) + O * rg.uniform(-.02, .02), .024, .014)
            else: one(V(0, -.012, c + (j - 2) * .13) + O * (1.60 + rg.uniform(-.03, .03)), O * rg.uniform(.06, .12) + V(0, rg.uniform(.006, .028), rg.uniform(-.02, .02)), .024, .014)
    if stage == 2:
        for j in range(9):
            y = -.03 - .24 * rg.random(); t = rg.uniform(-.85, .85)
            if e in (0, 2): s = -1 if j % 2 else 1; one(V(c + s * (.255 - .03 * (j % 3)), y, 0) + O * (1.5 - .06 - .16 * rg.random()), V(-s * rg.uniform(.09, .17), rg.uniform(-.01, .02), 0), rg.uniform(.024, .042), .016)
            else: one(V(0, y, c + t * .24) + O * (1.74 - .27 * math.sqrt(1 - (t * .9) ** 2) - .06), O * rg.uniform(.10, .18) + V(0, rg.uniform(-.01, .02), 0), rg.uniform(.024, .042), .016)
    return out
def noise(w, h, fx, fy, seed, oct=4):
    """soft noise that repeats left to right"""
    rg = np.random.default_rng(seed); out = np.zeros((h, w)); amp = 1.; tot = 0.
    for o in range(oct):
        nx, ny = max(1, int(fx * 2 ** o)), max(1, int(fy * 2 ** o)); g = rg.random((ny + 2, nx)); y = np.linspace(0, ny, h, endpoint=False); x = np.linspace(0, nx, w, endpoint=False); y0, x0 = y.astype(int), x.astype(int); s = lambda t: t * t * (3 - 2 * t); ty, tx = s(y - y0)[:, None], s(x - x0)[None]; a = g[y0][:, x0 % nx] * (1 - tx) + g[y0][:, (x0 + 1) % nx] * tx; b = g[y0 + 1][:, x0 % nx] * (1 - tx) + g[y0 + 1][:, (x0 + 1) % nx] * tx; out += amp * (a * (1 - ty) + b * ty); tot += amp; amp *= .55
    return out / tot
def picture(out, S=512):
    """broken wood: pale fresh, darker inside, and the ends of torn fibres"""
    from models import paint
    hexc = lambda h: np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float); ramp = lambda t, C: np.stack([np.interp(t, [c[0] for c in C], [hexc(c[1])[k] for c in C]) for k in range(3)], -1); v = 1 - (np.arange(S) + .5) / S
    fib = noise(S, S, 3, 46, 1, 3) * .65 + noise(S, S, 2, 14, 2, 3) * .35; fib = np.clip((fib - .5) * 2.1 + .5, 0, 1); pits = noise(S, S, 60, 60, 3, 2); fresh = ramp(fib, [(0, '#a8703c'), (.35, '#d29a5c'), (.7, '#ecc58a'), (1, '#f7dfb0')]); deep = ramp(fib, [(0, '#4a2817'), (.4, '#7d4c2a'), (.75, '#a87243'), (1, '#c08a55')]); ends = ramp(np.clip((pits - .5) * 2.4 + .5, 0, 1), [(0, '#7a4826'), (.4, '#b57c47'), (.8, '#dbaa6c'), (1, '#ecc68c')])
    w = v[:, None, None]; col = np.where(w > .60, fresh, np.where(w > .27, deep, ends)); h = np.where(v[:, None] > .27, fib, pits); gy, gx = np.gradient(h); k = 5.; n = np.stack([-gx * k, gy * k, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    paint.png(f'{out}/raft_wear_raw_albedo.png', np.clip(col, 0, 255).astype(np.uint8)); paint.png(f'{out}/raft_wear_raw_normal.png', np.clip(n * 127.5 + 127.5, 0, 255).astype(np.uint8)); m = np.zeros((S, S, 4), np.uint8); m[..., 1] = 255; m[..., 3] = (40 + 30 * h).astype(np.uint8); paint.png(f'{out}/raft_wear_raw_mask.png', m)
def obj(name, bm, mats, parent=None):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); [me.materials.append(m) for m in mats]; o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.parent = parent; return o
def clip(bm, lo, hi):
    """keeps what lies in the box. No lids: the faces in the cuts are never seen"""
    for k in range(3):
        for lim, s in ((lo[k], -1), (hi[k], 1)):
            if abs(lim) > 8: continue
            p = V(0, 0, 0); p[k] = lim; n = V(0, 0, 0); n[k] = s; bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=bl(p), plane_no=bl(n), clear_outer=True, dist=1e-6)
def split(bm, lo, hi):
    """cuts along the box without taking anything away, then drops the inside"""
    for k in range(3):
        for lim in (lo[k], hi[k]):
            if abs(lim) > 8: continue
            p = V(0, 0, 0); p[k] = lim; n = V(0, 0, 0); n[k] = 1; near = [f for f in bm.faces if f.tag]; g = set(near) | {e for f in near for e in f.edges} | {v for f in near for v in f.verts}; r = bmesh.ops.bisect_plane(bm, geom=list(g), plane_co=bl(p), plane_no=bl(n), dist=1e-6)
            for f in r['geom']:
                if isinstance(f, bmesh.types.BMFace): f.tag = True
    gone = [f for f in bm.faces if f.tag and all(lo[k] - 1e-5 < un(f.calc_center_median())[k] < hi[k] + 1e-5 for k in range(3))]; bmesh.ops.delete(bm, geom=gone, context='FACES')
def finish(o, answer):
    """raft faces take the raft's own normals, raw faces a soft one of their own; raw faces get their place in the raw picture"""
    me = o.data; me.validate(); n = len(me.loops); me.shade_smooth(); fn = [f.normal.copy() for f in me.polygons]; at = {}
    for f in me.polygons:
        if f.material_index: [at.setdefault(tuple(round(c, 5) for c in me.vertices[v].co), []).append(f.index) for v in f.vertices]
    N = [None] * n; uv = me.uv_layers[0].data; col = me.color_attributes[0].data; c = un(sum((Vector(v.co) for v in me.vertices), Vector()) / max(1, len(me.vertices)))
    for f in me.polygons:
        for l in f.loop_indices:
            p = me.vertices[me.loops[l].vertex_index].co
            if f.material_index: N[l] = sum((fn[j] * me.polygons[j].area for j in at[tuple(round(c_, 5) for c_ in p)] if fn[j].dot(fn[f.index]) > .45), fn[f.index] * 1e-6).normalized(); uv[l].uv = raw_uv(un(p), un(fn[f.index]), c[0], un(f.center)[1] < -.20); col[l].color = (.5, .5, .5, 1.)
            else: N[l] = answer(p, fn[f.index])
    me.normals_split_custom_set(N)
def volume(me): bm = bmesh.new(); bm.from_mesh(me); v = bm.calc_volume(signed=True); bm.free(); return v
def take(bm, cut, mats):
    """one closed part less all the cutters. Each step is checked by its volume, because a solver can fail without a word"""
    o = obj('part', bm, mats); lo = np.min([un(v.co) for v in o.data.vertices], 0); hi = np.max([un(v.co) for v in o.data.vertices], 0)
    for c in cut:
        P = [un(v.co) for v in c.data.vertices]
        if (np.min(P, 0) > hi).any() or (np.max(P, 0) < lo).any() or not len(o.data.polygons): continue
        v0, vc = volume(o.data), volume(c.data); keep = o.data.copy(); ok = False
        for solver in ('MANIFOLD', 'EXACT'):
            m = o.modifiers.new('b', 'BOOLEAN'); m.object = c; m.operation = 'DIFFERENCE'; m.solver = solver; m.material_mode = 'INDEX'; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='b'); v1 = volume(o.data); ok = max(-1e-7, v0 - vc * 1.02 - 1e-7) <= v1 <= v0 + 1e-7 and len(o.data.polygons) > 0
            if ok: break
            o.data = keep.copy()
        if not ok and (np.min(P, 0) < lo + .03).all() and (np.max(P, 0) > hi - .03).all(): bpy.data.objects.remove(o); return bpy.data.meshes.new('gone')   # bitten off whole
        if not ok: print('NOT CUT', lo.round(2), hi.round(2), v0, vc, v1)
    me = o.data; bpy.data.objects.remove(o); return me if volume(me) > 3e-6 else bpy.data.meshes.new('gone')
def main():
    src, out = sys.argv[1:3]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src, colors_type='LINEAR'); every = [o for o in bpy.data.objects if o.type == 'MESH']; assert len(every) == 1, 'this raft is already cut'; src = every[0]
    src.data.transform(src.matrix_world); src.matrix_world = Matrix(); mr = src.data.materials[0]; mr.name = 'raft'; mw = bpy.data.materials.new('raw'); seen, box = loose(src); own = {i: [k for k, (a, b) in enumerate(box) if belongs(i, a, b)] for i in range(12)}; answer = closest(src); before = len(src.data.polygons); print('PARTS', own)
    def parts(i): bm = bmesh.new(); bm.from_mesh(src.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if seen[f.index] not in own[i]], context='FACES'); return bm
    def one(k): bm = bmesh.new(); bm.from_mesh(src.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if seen[f.index] != k], context='FACES'); return bm
    body = bmesh.new(); body.from_mesh(src.data); part = body.faces.layers.int.new('part'); body.faces.ensure_lookup_table()
    for f in body.faces: f[part] = seen[f.index]
    edges, wear = [], []
    for i in range(12):
        lo, hi = place(i)[2:]
        for f in body.faces: f.tag = f[part] in own[i]
        split(body, lo, hi); bm = parts(i); clip(bm, lo, hi); edges.append(obj(f'raft_edge_{i}', bm, [mr]))
        for s, name in enumerate(('scratch', 'crack', 'chunk')):
            C = cutters(i, s)
            if s == 1 and i in (0, 2, 6, 8):   # the shark has bitten through two of the turns of rope
                q = 1 if place(i)[1] > 0 else -1; w = 1 if i < 3 else -1; C += [lump(np.random.default_rng(i * 9 + k), V(q * x, y, w * z), (.030, .040, .045), 1, .1) for k, (x, y, z) in enumerate(((.955, .010, 1.23), (1.01, .012, 1.32), (.955, -.10, 1.485)))]
            cut = []
            for c in C:
                if c.calc_volume(signed=True) < 0: bmesh.ops.reverse_faces(c, faces=c.faces[:])
                for f in c.faces: f.material_index = 1
                cut.append(obj('cut', c, [mr, mw]))
            o = obj(f'raft_wear_{name}_{i}', bmesh.new(), [mr, mw]); bm = bmesh.new()
            for part_ in own[i]: t = take(one(part_), cut, [mr, mw]); bm.from_mesh(t); bpy.data.meshes.remove(t)
            bm.to_mesh(o.data); bm.free(); [bpy.data.objects.remove(c) for c in cut]
            bm = bmesh.new(); bm.from_mesh(o.data); clip(bm, lo, hi)
            for d in shards(i, s):
                for f in d.faces: f.material_index = 1
                t = bpy.data.meshes.new('t'); d.to_mesh(t); d.free(); bm.from_mesh(t)
            bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.dissolve_degenerate(bm, dist=2e-4, edges=bm.edges[:]); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(o.data); bm.free(); wear.append(o)
    raft = obj('raft_', body, [mr]); bpy.data.objects.remove(src); raft.name = 'raft'
    for o in edges + [raft]: bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(o.data); bm.free()
    if 'part' in raft.data.attributes: raft.data.attributes.remove(raft.data.attributes['part'])
    for o in edges + [raft] + wear: finish(o, answer)
    for o in edges: o.parent = raft
    opts = dict(use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=False, mesh_smooth_type='OFF', use_triangles=False, colors_type='LINEAR', prioritize_active_color=False, bake_anim=False, add_leaf_bones=False, path_mode='STRIP', embed_textures=False)
    for name, group in (('raft', [raft] + edges), ('raft_wear', wear)):
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in group]; bpy.context.view_layer.objects.active = group[0]; bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', **opts)
    picture(out); print('TRIS before', before, 'body', len(raft.data.polygons), 'edges', [len(o.data.polygons) for o in edges]); print('WEAR', {o.name[10:]: len(o.data.polygons) for o in wear}, 'sum', sum(len(o.data.polygons) for o in wear))
if __name__ == '__main__': main()
