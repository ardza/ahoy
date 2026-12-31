"""What the raft is mended with, one of each: python raftmend.py outdir
raft_mend.fbx holds tie (one log to the next, on a raft of driftwood), frayed, parted, knot_rough, knot_well (lashings), board_rough, board_well (logs), plug_rough, plug_well (leaks), each round its own middle, y = 0 at the deck,
with raft_mend_albedo/normal/mask.png in four strips: rope, wood, tar, cloth. The game lays them: Sea/Shown/RaftHarm.cs. A board's outer side is +z."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
import raftwear as rw
V = rw.V; bl = rw.bl; STRIP = {'rope': 0, 'wood': 1, 'tar': 2, 'cloth': 3}
class Piece:
    def __init__(s, name, seed): s.name, s.rg, s.v, s.f, s.uv = name, np.random.default_rng(seed), [], [], []
    def grid(s, P, strip, ru=1., rv=1., wrap=False, flip=False):
        """a sheet of points P[i][j]; u runs along i, v across j inside the strip"""
        P = np.asarray(P, float); n, m = P.shape[:2]; b = len(s.v); s.v += [p for r in P for p in r]; k = STRIP[strip]
        for i in range(n - 1):
            for j in range(m if wrap else m - 1):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; q = q[::-1] if flip else q; s.f.append([b + a * m + c % m for a, c in q]); s.uv.append([(a / (n - 1) * ru, (k + .04 + .92 * min(1, c / (m if wrap else m - 1)) * rv) / 4) for a, c in q])
    def tube(s, pts, r, strip='rope', sides=7, ru=None, taper=None):
        pts = np.asarray(pts, float); n = len(pts); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]; ring = []; up = V(0, 1, 0)
        for i, p in enumerate(pts):
            d = pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d) + 1e-9; a = np.cross(up, d); a = a / np.linalg.norm(a) if np.linalg.norm(a) > .05 else V(1, 0, 0); c = np.cross(d, a); up = c; q = r * (taper(L[i] / L[-1]) if taper else 1)
            ring.append([p + (a * math.cos(t) + c * math.sin(t)) * q for t in np.linspace(0, 2 * math.pi, sides, endpoint=False)])
        ends = [[np.mean(ring[0], 0)] * sides], [[np.mean(ring[-1], 0)] * sides]; s.grid(np.concatenate([ends[0], ring, ends[1]]), strip, ru or L[-1] * 3.2, wrap=True)
    def slab(s, half, strip, warp=0., jag=0., ru=1., top=None, n=12, at=(0, 0, 0), turn=0.):
        """a board or a flat lump with rounded edges; half = its half sizes"""
        rg = s.rg; hx, hy, hz = half; ang = np.linspace(0, 2 * math.pi, 16, endpoint=False); xs = np.linspace(-1, 1, n); ph = rg.uniform(0, 6, 4); R = []
        for i, x in enumerate(xs):
            k = 1 if 0 < i < n - 1 else .86; row = []
            for a in ang:
                c, d = math.cos(a), math.sin(a); sq = lambda t: math.copysign(abs(t) ** .45, t); z = sq(c) * hz * k * (1 + jag * math.sin(5 * x + ph[0] + 2 * c)); y = sq(d) * hy * k; px = x * hx + (jag * .35 * hx * math.sin(3 * a + ph[1]) if i in (0, n - 1) else 0)
                row.append(V(px, y + warp * math.sin(2.2 * x + ph[2]) + (top(x, z / hz) if top else 0), z))
            R.append(row)
        E = [[np.mean(R[0], 0)] * 16], [[np.mean(R[-1], 0)] * 16]; P = np.concatenate([E[0], R, E[1]]); c, d = math.cos(turn), math.sin(turn); P = np.stack([P[..., 0] * c + P[..., 2] * d, P[..., 1], -P[..., 0] * d + P[..., 2] * c], -1) + np.asarray(at); s.grid(P, strip, ru, wrap=True)
    def nail(s, x, z, y): s.grid([[V(x + r * math.cos(t), y + h, z + r * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 8, endpoint=False)] for r, h in ((.0165, -.012), (.0165, .004), (.010, .009), (0, .010))], 'tar', .2, wrap=True, flip=True)
    def make(s, mat):
        me = bpy.data.meshes.new(s.name); me.from_pydata([bl(p) for p in s.v], [], s.f); uv = me.uv_layers.new(name='UVMap'); [setattr(uv.data[l], 'uv', q) for f, U in zip(me.polygons, s.uv) for l, q in zip(f.loop_indices, U)]
        me.materials.append(mat); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5); bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges[:]); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free(); me.shade_smooth()
        o = bpy.data.objects.new(s.name, me); bpy.context.scene.collection.objects.link(o); return o
# the cross beam runs along z at x 0, its top at y .10; the logs run along x. Loops go over the beam from log to log
def loop(p, z, r, lean=0., high=.128, half=.158, a0=-.10, a1=1.10, wob=0.): p.tube([(-half * math.cos(t) * (1.04), -.03 + (high + .03) * max(0, math.sin(t)) ** .72 + p.rg.uniform(-wob, wob), z + lean * math.cos(t) + p.rg.uniform(-wob, wob)) for t in np.linspace(a0 * math.pi, a1 * math.pi, 17)], r)
def whiskers(p, at, d, n, L):
    """fibres that stand out of a worn turn or a broken end"""
    for _ in range(n):
        e = np.asarray(d, float) + p.rg.normal(0, .55, 3); e[1] = abs(e[1]) * .8; e /= np.linalg.norm(e); l = L * p.rg.uniform(.5, 1.2); b = np.asarray(at, float) + p.rg.normal(0, .008, 3); p.tube([b, b + e * l * .5 + V(0, .004, 0), b + e * l + V(0, -.25 * l, 0)], .0034, sides=4, taper=lambda t: 1.05 - .75 * t)
def pieces():
    R = []; p = Piece('frayed', 1); R.append(p)   # the old turns have worked loose and stand off, hairy where they rub
    for z, l in ((-.055, .05), (.045, -.045)): loop(p, z, .020, l, high=.158, half=.172, wob=.004); [whiskers(p, (x, .150 - abs(x) * .22, z + l * -x / .17), (0, 1, 0), 9, .055) for x in (-.09, 0., .10)]
    p = Piece('parted', 2); R.append(p)            # snapped: two ends lying over the boards, one strand still hanging on
    for s in (-1, 1):
        w = [(s * .05, .118, s * .02), (s * .12, .135, s * .03), (s * .19, .060, s * .05), (s * .27, .024, s * .10), (s * .36, .020, s * .11 + .02), (s * .42, .021, s * .04), (s * .47, .022, s * -.03)]; p.tube(np.array([np.array([np.interp(t, range(7), [q[k] for q in w]) for k in range(3)]) for t in np.linspace(0, 6, 25)]), .0215); whiskers(p, w[0], (-s, .5, 0), 22, .075); whiskers(p, w[-1], (s, .1, -s), 16, .07)
    p.tube([(-.13, .12, .055), (-.04, .128, .06), (.05, .121, .052), (.14, .10, .058)], .006, sides=5)
    p = Piece('knot_rough', 3); R.append(p)        # new rope wound round anyhow, and a big knot
    for z, l in ((-.09, .07), (-.02, -.05), (.05, .06), (.09, -.07)): loop(p, z, .021, l, high=.150, half=.176, wob=.006)
    p.tube([(.045 * math.cos(t * 1.9) * (1 + .3 * math.sin(3 * t)), .185 + .026 * math.sin(2.7 * t), .048 * math.sin(t * 1.9)) for t in np.linspace(0, 6.6, 44)], .0185); p.tube([(.03, .19, .03), (.11, .168, .09), (.19, .055, .13), (.26, .022, .12)], .0185); whiskers(p, (.26, .022, .12), (1, .1, 0), 12, .05); p.tube([(-.03, .19, -.03), (-.10, .17, -.09), (-.17, .070, -.12), (-.21, .022, -.14)], .0185); whiskers(p, (-.21, .022, -.14), (-1, .1, -.3), 12, .05)
    p = Piece('knot_well', 4); R.append(p)         # even turns laid close, and frapped across
    for j in range(6): loop(p, (j - 2.5) * .042, .0200, .0, high=.148, half=.172)
    for j in range(3): x = (j - 1) * .040; p.tube([(x, .150 + .030 * math.sin(math.pi * t) ** .5 if 0 < t < 1 else .125, -.150 + .30 * t) for t in np.linspace(0, 1, 15)], .0190)
    p = Piece('board_rough', 5); R.append(p)       # a grey branch, laid over the hurt place and tied down
    pt = [(-.42 + .84 * t, .040 + .012 * math.sin(5 * t), .015 * math.sin(6 * t + 1)) for t in np.linspace(0, 1, 15)]; p.tube(pt, .058, 'wood', 10, 1.6, lambda t: .72 + .30 * math.sin(math.pi * (.1 + .8 * t)) + .05 * math.sin(17 * t)); p.tube([(-.36 + .66 * t, .030 + .010 * math.sin(4 * t), .105 - .02 * math.sin(5 * t)) for t in np.linspace(0, 1, 11)], .036, 'wood', 8, 1.3, lambda t: .7 + .3 * math.sin(math.pi * (.1 + .8 * t))); p.tube([(.10, .075, -.02), (.15, .115, -.07), (.17, .135, -.12)], .017, 'wood', 6, .3, lambda t: 1.1 - .5 * t)
    for x in (-.25, -.215, .20, .235): p.tube([(x + .012 * math.sin(3 * t), -.05 + .160 * math.sin(math.pi * t) ** .55 if 0 < t < 1 else -.06, -.095 + .27 * t) for t in np.linspace(0, 1, 15)], .0165)
    p = Piece('board_well', 6); R.append(p)        # a sawn plank and a short one beside it, nailed
    p.slab((.42, .021, .110), 'wood', .003, .012, 1.4, at=(0, .022, .070)); p.slab((.38, .019, .085), 'wood', .003, .014, 1.2, at=(-.02, .020, -.135), turn=.02)
    for x in (-.36, .36): [p.nail(x, z, .044) for z in (.02, .125)]
    for x in (-.34, .30): [p.nail(x, z, .040) for z in (-.165, -.10)]
    p = Piece('plug_rough', 7); R.append(p)        # rag and tar pushed into the seam with a thumb
    p.slab((.20, .026, .060), 'tar', .004, .20, 1., lambda x, z: .014 * math.sin(9 * x + 2 * z) + .010 * math.cos(6 * z + 4 * x), 22, (0, .004, 0)); p.slab((.075, .020, .045), 'tar', 0, .25, .5, None, 10, (.17, .004, .045), .5); p.slab((.12, .018, .030), 'cloth', .008, .20, .5, lambda x, z: .012 * math.sin(11 * x + z), 14, (-.06, .024, .012), .18)
    p = Piece('plug_well', 8); R.append(p)         # a square of sailcloth, tarred down all round and nailed
    n = 15; H = lambda x, z: .024 + .007 * math.sin(4 * x + 1) * math.cos(3 * z) + .006 * math.sin(9 * x + 5 * z); p.slab((.265, .014, .185), 'tar', .002, .09, 1., None, 20, (0, .004, 0)); g = np.linspace(-1, 1, n); p.grid([[V(x * .232 * (1 + .03 * math.sin(5 * z)), H(x, z) if max(abs(x), abs(z)) < .99 else .008, z * .152 * (1 + .04 * math.sin(4 * x + 1))) for z in g] for x in g], 'cloth', 1., flip=True)
    for x in (-.20, -.07, .07, .20): [p.nail(x, z, .030) for z in (-.125, .125)]
    for x in (-.20, .20): p.nail(x, 0, .030)
    p = Piece('tie', 9); R.append(p)               # rope from one log over to the next: the logs run along z, the joint is at x 0
    over = lambda x: max(-.115, .018 - .252 + math.sqrt(max(0, .252 ** 2 - min(.25, abs(abs(x) - .25)) ** 2)))   # over the round of both logs, across the gap between them, and down the far sides
    for j, z in enumerate((-.075, -.030, .015, .060)): l = .030 * (-1) ** j; p.tube([(x, over(x) + p.rg.uniform(-.003, .003), z + l * x / .3) for x in np.linspace(-.475, .475, 41)], .0170)
    for j in range(3): x = (j - 1) * .036; p.tube([(x, -.100 + .042 * math.sin(math.pi * t) ** .5 if 0 < t < 1 else -.16, -.125 + .235 * t) for t in np.linspace(0, 1, 13)], .0165)
    p.tube([(.02, -.06, .07), (.07, -.045, .12), (.15, over(.15) + .004, .17), (.24, over(.24) + .004, .19)], .0160); whiskers(p, (.24, over(.24) + .006, .19), (1, .2, .3), 7, .045)
    return R
def picture(out, S=1024):
    from models import paint
    q = S // 4; hexc = lambda h: np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float); ramp = lambda t, C: np.stack([np.interp(t, [c[0] for c in C], [hexc(c[1])[k] for c in C]) for k in range(3)], -1); n = rw.noise; fix = lambda a, k=2.2: np.clip((a - .5) * k + .5, 0, 1); u = np.arange(S) / S; v = np.arange(q) / q; U, W = np.meshgrid(u, v)
    lay = .5 + .5 * np.sin(2 * math.pi * (U * 12 + W * 3)); rope = np.clip(lay ** .6 * .8 + .35 * fix(n(S, q, 40, 40, 5)) - .1, 0, 1); C0 = ramp(rope, [(0, '#5a4128'), (.4, '#9c7a4e'), (.75, '#c5a471'), (1, '#dcc496')])
    wood = fix(n(S, q, 3, 40, 6) * .7 + n(S, q, 2, 9, 7) * .3); C1 = ramp(wood, [(0, '#5b4630'), (.4, '#93775a'), (.75, '#b79b78'), (1, '#cdb693')])
    tar = fix(n(S, q, 14, 8, 8)); C2 = ramp(tar, [(0, '#0d0b0a'), (.6, '#1b1714'), (1, '#322b25')]); weave = (.5 + .5 * np.sin(2 * math.pi * U * 128)) * .5 + (.5 + .5 * np.sin(2 * math.pi * W * 32)) * .5; dirt = fix(n(S, q, 5, 4, 9)); C3 = ramp(np.clip(.25 * weave + .75 * dirt, 0, 1), [(0, '#6f6047'), (.45, '#a8987a'), (1, '#cfc2a4')])
    strips = [(C0, rope, 5., 45), (C1, wood, 4., 50), (C2, tar, 6., 190), (C3, .5 * weave + .5 * dirt, 3., 35)]; col = np.concatenate([s[0] for s in strips[::-1]])[::1]; N = []; M = []
    for c, h, k, sm in strips[::-1]: gy, gx = np.gradient(h); a = np.stack([-gx * k, gy * k, np.ones_like(h)], -1); N.append(a / np.linalg.norm(a, axis=-1, keepdims=True)); m = np.zeros((q, S, 4)); m[..., 1] = 255; m[..., 3] = sm + 20 * h; M.append(m)
    paint.png(f'{out}/raft_mend_albedo.png', np.clip(col, 0, 255).astype(np.uint8)); paint.png(f'{out}/raft_mend_normal.png', np.clip(np.concatenate(N) * 127.5 + 127.5, 0, 255).astype(np.uint8)); paint.png(f'{out}/raft_mend_mask.png', np.clip(np.concatenate(M), 0, 255).astype(np.uint8))
def main():
    out = sys.argv[1]; bpy.ops.wm.read_factory_settings(use_empty=True); mat = bpy.data.materials.new('raft_mend'); R = [p.make(mat) for p in pieces()]; root = bpy.data.objects.new('raft_mend', None); bpy.context.scene.collection.objects.link(root)
    for o in R: o.parent = root
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in R + [root]]; bpy.context.view_layer.objects.active = R[0]
    bpy.ops.export_scene.fbx(filepath=f'{out}/raft_mend.fbx', use_selection=True, object_types={'MESH', 'EMPTY'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=False, mesh_smooth_type='OFF', bake_anim=False, add_leaf_bones=False, path_mode='STRIP', embed_textures=False)
    picture(out); print('MEND', {o.name: len(o.data.polygons) for o in R})
if __name__ == '__main__': main()
