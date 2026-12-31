"""How a raft's logs grow old, seen: python raftage.py <Assets/Resources/Models> <out>
raft_age.fbx holds skin_0 .. skin_7, a thin skin over each of the eight logs of the ship's raft (of the first and the last only their ends, the rest of them are the pieces raft_edge_0-2 and 6-8), in the raft's own pictures, which the game darkens;
moss_0 .. moss_7, what grows on each of her eight logs, and moss_log for one of driftwood, lying along z with its top at y 0. raft_moss_albedo/normal/mask.png go with the moss. The game: Sea/Shown/RaftAge.cs."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh, numpy as np
from mathutils import Vector
import raftwear as rw
def tufts(rg, spots, name, mat):
    """low soft cushions, each a small dome with a ragged rim, lying on the wood. spots: (place, up), as Blender has them"""
    V, F, U = [], [], []
    for p, up in spots:
        p, up = Vector(p), Vector(up).normalized(); a = up.cross(Vector((1, .2, 0))).normalized(); c = up.cross(a); r = rg.uniform(.045, .105); h = r * rg.uniform(.22, .34); long = rg.uniform(1., 1.9); ph = rg.uniform(0, 6, 3); b = len(V); n = 14; at = rg.uniform(0, 1, 2)
        rings = (1., .82, .5, .2)
        for k, q in enumerate(rings):
            for i in range(n):
                t = 2 * math.pi * i / n; w = q * r * (1 + .16 * math.sin(3 * t + ph[0]) + .10 * math.sin(5 * t + ph[1])); x, y = math.cos(t) * w, math.sin(t) * w * long; hh = h * (1 - q ** 2.4) * (1 + .22 * math.sin(4 * t + ph[2] + 3 * q)) - (.012 if k == 0 else 0)
                V.append(p + a * x + c * y + up * hh); U.append((at[0] + x * 3, at[1] + y * 3))
        V.append(p + up * h); U.append((at[0], at[1]))
        for k in range(len(rings) - 1): F += [(b + k * n + i, b + k * n + (i + 1) % n, b + (k + 1) * n + (i + 1) % n, b + (k + 1) * n + i) for i in range(n)]
        F += [(b + (len(rings) - 1) * n + i, b + (len(rings) - 1) * n + (i + 1) % n, b + len(rings) * n) for i in range(n)]
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F); uv = me.uv_layers.new(name='UVMap')
    for f in me.polygons:
        for l in f.loop_indices: uv.data[l].uv = U[me.loops[l].vertex_index]
    me.materials.append(mat); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if sum(f.normal.z * f.calc_area() for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.to_mesh(me); bm.free(); me.shade_smooth(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def pictures(out, S=256):
    from models import paint
    n = rw.noise; fix = lambda a, k=2.2: np.clip((a - .5) * k + .5, 0, 1); big, fine = fix(n(S, S, 5, 5, 31)), fix(n(S, S, 46, 46, 32), 2.6); t = np.clip(.45 * big + .55 * fine, 0, 1)
    C = [(0, (22, 30, 14)), (.4, (47, 62, 26)), (.75, (84, 100, 41)), (1, (124, 132, 62))]; col = np.stack([np.interp(t, [c[0] for c in C], [c[1][k] for c in C]) for k in range(3)], -1)
    gy, gx = np.gradient(fine * .8 + big * .2); a = np.stack([-gx * 5, gy * 5, np.ones_like(fine)], -1); a /= np.linalg.norm(a, axis=-1, keepdims=True); m = np.zeros((S, S, 4)); m[..., 1] = 160 + 95 * fine; m[..., 3] = 40
    for k, x in (('albedo', col), ('normal', a * 127.5 + 127.5), ('mask', m)): paint.png(f'{out}/raft_moss_{k}.png', np.clip(x, 0, 255).astype(np.uint8))
def main(models, out):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=models + '/raft.fbx'); src = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}
    wood, moss = bpy.data.materials.new('raft'), bpy.data.materials.new('raft_moss'); wood = src['raft'].data.materials[0]; wood.name = 'raft'; rg = np.random.default_rng(12); made = []; tops = {}
    b = bmesh.new(); b.from_mesh(src['raft'].data); b.transform(src['raft'].matrix_world); b.verts.ensure_lookup_table(); at = {}
    for v in b.verts: at.setdefault(tuple(round(c, 4) for c in v.co), []).append(v)
    left, logs, ends = set(at), [], [set(), set()]
    while left:
        todo, got = [left.pop()], []
        while todo:
            k = todo.pop(); got.append(k)
            for v in at[k]:
                for e in v.link_edges:
                    o = tuple(round(c, 4) for c in e.other_vert(v).co)
                    if o in left: left.discard(o); todo.append(o)
        x = [k[0] for k in got]; y = [k[1] for k in got]
        if max(x) - min(x) > 2.5 and max(y) - min(y) < .6: logs.append((sum(y) / len(y), set(got)))
        elif min(abs(c) for c in y) > 1 and min(k[2] for k in got) < -.4: ends[min(y) > 0] |= set(got)
    logs.sort(key=lambda l: l[0]); assert len(logs) == 6, len(logs)          # Blender's y is the game's -z: from the bow to the stern
    for i, (_, keep) in enumerate([(0, ends[0])] + logs + [(0, ends[1])]):
        c = b.copy(); dead = [v for v in c.verts if tuple(round(q, 4) for q in v.co) not in keep]; bmesh.ops.delete(c, geom=dead, context='VERTS'); c.normal_update()
        tops[i] = [(f.calc_center_median().copy(), f.normal.copy(), f.calc_area()) for f in c.faces if f.normal.z > .55 and abs(f.calc_center_median().x) < 1.15]
        under = [f for f in c.faces if f.normal.z < -.35]; bmesh.ops.delete(c, geom=under, context='FACES'); nor = {}
        for v in c.verts: k = tuple(round(q, 4) for q in v.co); nor[k] = nor.get(k, Vector()) + v.normal
        for v in c.verts: v.co += nor[tuple(round(q, 4) for q in v.co)].normalized() * .006
        me = bpy.data.meshes.new(f'skin_{i}'); c.to_mesh(me); c.free(); me.materials.clear(); me.materials.append(wood); me.shade_smooth(); o = bpy.data.objects.new(f'skin_{i}', me); bpy.context.scene.collection.objects.link(o); made.append(o)
    for i, E in ((0, (0, 1, 2)), (7, (6, 7, 8))):
        tops[i] = []
        for e in E:
            s = src[f'raft_edge_{e}']; m = s.matrix_world; k = m.to_3x3(); tops[i] += [(q, u, f.area) for f in s.data.polygons for q, u in ((m @ f.center, (k @ f.normal).normalized()),) if u.z > .55 and q.z < .03 and abs(q.x) < 1.15]
    def some(T, n):
        p = np.array([t[2] for t in T]); got = []
        for j in rg.choice(len(T), size=400, p=p / p.sum()):
            q, u = T[j][0], T[j][1]; q = q + Vector((rg.uniform(-.05, .05), 0, 0))
            if all((q - g[0]).length > .13 for g in got): got.append((q, u))
            if len(got) >= n: break
        return got
    for i in range(8): made.append(tufts(rg, some(tops[i], 9), f'moss_{i}', moss))
    R = .245; spots = [((.235 * math.sin(a), y, -R + .235 * math.cos(a)), (math.sin(a), 0, math.cos(a))) for y, a in ((-.64, .35), (-.52, -.35), (-.36, .1), (-.18, .45), (-.06, -.3), (.14, .2), (.30, -.45), (.44, .4), (.58, -.1), (.68, .4))]; made.append(tufts(rg, spots, 'moss_log', moss))
    root = bpy.data.objects.new('raft_age', None); bpy.context.scene.collection.objects.link(root)
    for o in list(src.values()): bpy.data.objects.remove(o)
    for o in made: o.parent = root
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in made + [root]]; bpy.context.view_layer.objects.active = made[0]
    bpy.ops.export_scene.fbx(filepath=f'{out}/raft_age.fbx', use_selection=True, object_types={'MESH', 'EMPTY'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=False, mesh_smooth_type='OFF', bake_anim=False, add_leaf_bones=False, path_mode='STRIP', embed_textures=False)
    pictures(out); print('AGE', {o.name: len(o.data.polygons) for o in made})
if __name__ == '__main__': main(*sys.argv[1:3])
