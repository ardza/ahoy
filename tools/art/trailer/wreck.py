"""The real ship, torn into real pieces: two halves, the rail and the planks under a pair of boots, the cabin's front, and a belt of long chunks where her back breaks.
Every piece keeps its paint; every new edge gets teeth of pale wood that point along the planks."""
import bpy, bmesh, math, os
import numpy as np
from stage import *
from pieces import shard, paintwood
BACK = -3.      # z of the stump: here she breaks
def cut_by_z(me, spans):
    """slices the faces of a stretch of the ship crosswise, so that a tear has something to run through"""
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces[:])
    for z0, z1, step, test in spans:
        for z in np.arange(z0, z1 + 1e-6, step):
            fs = [f for f in b.faces if min(-v.co.y for v in f.verts) < z - .01 and max(-v.co.y for v in f.verts) > z + .01 and test(f)]
            if fs: g = set(fs); [g.update(f.edges) or g.update(f.verts) for f in fs]; bmesh.ops.bisect_plane(b, geom=list(g), plane_co=(0, -z, 0), plane_no=(0, 1, 0), dist=1e-5)
    bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 3]); out = bpy.data.meshes.new('cut'); b.to_mesh(out); b.free(); [out.materials.append(m) for m in me.materials]; return out
def planky(P, seed=0):
    """each plank tears at its own place: one number per strake, -1 to 1"""
    k = np.floor(P[:, 0] / .27) * 3 + np.floor(P[:, 1] / .31) * 17 + seed; return (np.sin(k * 12.9898) * 43758.5453) % 1 * 2 - 1
def cells(P, seeds, k=(1, 1, .33)):
    d = ((P[:, None] - seeds[None]) * np.array(k)) ** 2; return d.sum(-1).argmin(1)
class Wreck:
    """N[name] = an empty at the middle of a piece, unmoved = the whole ship. C[name] = that middle"""
    def __init__(s, root, foot=(-4., 5.6)):
        """sawing takes a minute, so the pieces are kept beside the stock"""
        s.root = root; s.N, s.C = {}, {}; keep = os.path.join(os.path.dirname(os.environ.get('TRAILER_STOCK', '/tmp/x')), 'wreck.blend')
        if not os.path.exists(keep):
            old = set(bpy.data.objects); s.saw(root, foot)
            for n, e in s.N.items(): e.name = 'wreck:' + n; e['c'] = s.C[n].tolist()
            bpy.data.libraries.write(keep, {o for o in bpy.data.objects if o not in old}, fake_user=True); return
        with bpy.data.libraries.load(keep) as (a, b): b.objects = a.objects
        for o in list(b.objects):
            if o.type == 'EMPTY' and not o.name.startswith('wreck:'): b.objects.remove(o); bpy.data.objects.remove(o)
        for o in b.objects:
            bpy.context.scene.collection.objects.link(o)      # with its parent, which link() would take away
            if o.type == 'EMPTY': n = o.name.split(':')[1].split('.')[0]; s.N[n] = o; s.C[n] = np.array(o['c'][:]); o.parent = root; o.matrix_parent_inverse = Matrix()
            else:
                for i, m in enumerate(o.data.materials):
                    k = m.name.split('.')[0]
                    if k != m.name and k in bpy.data.materials: o.data.materials[i] = bpy.data.materials[k]
    def saw(s, root, foot):
        R = np.random.default_rng(12); fx, fz = foot; parts = {}
        mid = np.stack([R.uniform(-4.3, 4.3, 46), R.uniform(-4., 1.4, 46), BACK + R.uniform(-1.5, 1.5, 46)], 1); rail = np.stack([np.full(9, -3.9), np.tile([.15, .7, 1.2], 3), fz + np.repeat([-1.7, 0., 1.7], 3)], 1) + R.normal(size=(9, 3)) * .15; deck = np.stack([R.uniform(-3.5, 1.2, 16), np.zeros(16), R.uniform(2.6, 6.9, 16)], 1); front = np.stack([np.linspace(-3.7, 3.7, 12), np.tile([.5, 1.9], 6), np.full(12, -9.)], 1)
        def label(P):
            L = np.where(P[:, 2] < BACK + .9 * planky(P), 0, 1); j = planky(P, 5)
            m = abs(P[:, 2] - BACK - .5 * j) < 1.25; L = np.where(m, 100 + cells(P, mid), L)
            m = (P[:, 0] < -3.25) & (P[:, 1] > -.12) & (abs(P[:, 2] - fz - .3 * j) < 2.5) & (P[:, 1] < 2.); L = np.where(m, 200 + cells(P, rail, (1, 1, .5)), L)
            m = (P[:, 0] >= -3.25) & (P[:, 0] < 1.3) & (P[:, 1] > -.42) & (P[:, 1] < .12) & (P[:, 2] > 2.5 + .5 * j) & (P[:, 2] < 6.75); L = np.where(m, 300 + cells(P, deck, (1, 1, .28)), L)
            m = (abs(P[:, 2] + 9.05) < .75) & (P[:, 1] > -.05) & (P[:, 1] < 2.75); L = np.where(m, 400 + cells(P, front, (1, 1, 1)), L); return L
        near = lambda f: True
        for src in ('ship_hull/ship_hull', 'ship_deck/ship_deck', 'ship_cabin/ship_cabin', 'ship_galley/ship_galley', 'ship_hold/ship_hold', 'ship_stairs_stern/ship_stairs_stern', 'ship_stairs_hold/ship_stairs_hold', 'ship_store/ship_store', 'ship_berth/ship_berth', 'ship_stairs_aft/ship_stairs_aft'):
            me = cut_by_z(bpy.data.objects[src].data, [(BACK - 2.4, BACK + 2.4, .30, near), (2.6, fz + 3., .34, lambda f: f.calc_center_median().z > -.6), (-9.9, -8.3, .4, lambda f: f.calc_center_median().z > -.1)]); nv, nf = len(me.vertices), len(me.polygons)
            V = np.zeros(nv * 3, np.float32); me.vertices.foreach_get('co', V); V = V.reshape(-1, 3); F = np.zeros(nf * 3, np.int32); me.loops.foreach_get('vertex_index', F); F = F.reshape(-1, 3); uv = np.zeros(nf * 6, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2); no = np.zeros(nf * 9, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3, 3); col = None
            if me.color_attributes: col = np.zeros(nf * 12, np.float32); me.color_attributes[0].data.foreach_get('color', col); col = col.reshape(-1, 3, 4)
            G = V @ C3; L = label(G[F].mean(1)); E = np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1); fe = np.tile(np.arange(nf), 3); o = np.lexsort((E[:, 1], E[:, 0])); E, fe = E[o], fe[o]; same = (E[1:] == E[:-1]).all(1); a, b = fe[:-1][same], fe[1:][same]; ed = E[1:][same]; d = L[a] != L[b]; a, b, ed = a[d], b[d], ed[d]
            for l in np.unique(L):
                q = L == l; u, inv = np.unique(F[q], return_inverse=True); e = np.r_[ed[L[a] == l], ed[L[b] == l]]; parts.setdefault(int(l), []).append((src, G[u], inv.reshape(-1, 3), uv[q], no[q], None if col is None else col[q], me.materials[0], G[e].mean(1) if len(e) else np.zeros((0, 3))))
        raw = paintwood('torn', True)
        for l, ps in parts.items():
            A = np.concatenate([p[1] for p in ps]); c = (A.min(0) + A.max(0)) / 2; n = 'aft' if l == 0 else 'fore' if l == 1 else {1: 'mid', 2: 'rail', 3: 'deck', 4: 'front'}[l // 100] + str(l % 100); e = empty(root); e.matrix_local = mat(tuple(c)); s.N[n], s.C[n] = e, c; T = []
            for src, G, F, uv, no, col, m, ed in ps:
                me = bpy.data.meshes.new(n); me.from_pydata(((G - c) @ C3.T).tolist(), [], F.tolist()); me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv.ravel())
                if col is not None: me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color', col.ravel())
                me.materials.append(m); me.shade_smooth(); me.normals_split_custom_set(no.reshape(-1, 3).tolist()); link(bpy.data.objects.new(n, me), e)
                if len(ed): T += list(ed[R.permutation(len(ed))[:(320 if l < 2 else 15)]])
            if T:
                L_ = []; up_ = []
                for p in T:
                    p = p - c; to = (1 if l == 0 else -1) if l < 2 else (np.sign(p[2]) or 1); L_.append(shard(p - [0, 0, .10 * to], (R.normal() * .16, R.normal() * .16, to), R.uniform(.15, .75) * (1. if l < 2 else .7), R.uniform(.02, .06), R, .07)); up_.append(l < 2 and (p + c)[2] > 2 and (p + c)[0] < -3.2)
                for nm, z in (('teeth', False), ('gums', True)):      # gums: the wound the rail leaves
                    Q, H = [], []
                    for (v, f), k in zip(L_, up_):
                        if k == z: H += [tuple(x + len(Q) for x in y) for y in f]; Q += list(v)
                    if Q: mesh(nm, Q, H, raw, e, False)
    def bite(s, n, on, what='teeth'):
        """the torn edges are there only once there is a tear"""
        for o in s.N[n].children:
            if o.name.startswith(what): o.hide_render = not on
    def rest(s, n): s.N[n].matrix_local = mat(tuple(s.C[n]))
    def turn(s, n, rot, move=(0, 0, 0), about=None):
        """a big piece turns about a point of the ship"""
        c = s.C[n]; o = c if about is None else np.asarray(about, float); s.N[n].matrix_local = mat(tuple(o + np.asarray(move, float)), rot) @ mat(tuple(c - o))
    def fly(s, n, t, v, spin, g=9.8, base=None):
        """a small one is thrown: t = seconds since it came loose"""
        if t <= 0: return s.rest(n) if base is None else None
        p = np.asarray(v, float) * t; p[1] -= .5 * g * t * t; s.N[n].matrix_local = mat(tuple(s.C[n] + p), tuple(np.asarray(spin, float) * t))
def beam(par, L, w, h, seed, col=None):
    """a balk or a board, sawn once on four sides and broken at both ends"""
    R = np.random.default_rng(seed); e = empty(par); q = [(-w, -h), (w, -h), (w, h), (-w, h)]; n = 7; V = [(x, y, L * (i / n - .5) * (1 + .1 * math.sin(3 * x / w + i) * (i in (0, n)))) for i in range(n + 1) for x, y in q]; F = [(4 * i + j, 4 * i + (j + 1) % 4, 4 * i + 4 + (j + 1) % 4, 4 * i + 4 + j) for i in range(n) for j in range(4)] + [(3, 2, 1, 0), (4 * n, 4 * n + 1, 4 * n + 2, 4 * n + 3)]; mesh('balk', V, F, paintwood('balk'), e, False); Q, H = [], []
    for z in (-1, 1):
        for _ in range(26):
            v, f = shard(np.array([R.uniform(-w, w) * .85, R.uniform(-h, h) * .85, z * (L / 2 - .12)]), (R.normal() * .10, R.normal() * .10, z), R.uniform(.15, .60), R.uniform(.35, .8) * min(w, h, .05), R, .06); H += [tuple(x + len(Q) for x in y) for y in f]; Q += list(v)
    mesh('teeth', Q, H, paintwood('torn2', True), e, False); return e
