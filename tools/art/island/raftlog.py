"""raft_log.fbx: the driftwood of isle_driftwood.fbx as it lies in a raft. The same trunk with its bend taken out and its stubs broken off, half a metre across, 1.6 m long along z, its top at y 0. It wears the driftwood's own pictures.
    python3 -B raftlog.py <Assets/Resources/Models> <out>"""
import bpy, bmesh, math, sys
from mathutils import Vector
R, LONG = .245, 1.6
def main(models, out):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=models + '/isle_driftwood.fbx'); src = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    b = bmesh.new(); b.from_mesh(src.data); b.transform(src.matrix_world); b.verts.ensure_lookup_table()
    # The trunk is the piece that is longest; everything not joined to it goes. Found by place, since the seams of its picture split it.
    at = {}
    for v in b.verts: at.setdefault(tuple(round(c, 4) for c in v.co), []).append(v)
    left, best = set(at), []
    while left:
        todo, got = [left.pop()], []
        while todo:
            k = todo.pop(); got.append(k)
            for v in at[k]:
                for e in v.link_edges:
                    o = tuple(round(c, 4) for c in e.other_vert(v).co)
                    if o in left: left.discard(o); todo.append(o)
        span = max(k[0] for k in got) - min(k[0] for k in got)
        if not best or span > best[0]: best = (span, set(got))
    bmesh.ops.delete(b, geom=[v for k, l in at.items() if k not in best[1] for v in l], context='VERTS')
    lo, hi = min(v.co.x for v in b.verts), max(v.co.x for v in b.verts); bmesh.ops.subdivide_edges(b, edges=b.edges[:], cuts=1, use_grid_fill=True, smooth=.6)
    pts = [(v, v.co.copy()) for v in b.verts]
    def middle(x):
        s = Vector(); w = 0
        for _, p in pts: k = math.exp(-((p.x - x) / .10) ** 2); s += p * k; w += k
        return s / w
    for v, p in pts:
        m = middle(p.x); y, z = p.y - m.y, p.z - m.z; r = math.hypot(y, z); a = math.atan2(z, y); t = (p.x - lo) / (hi - lo); end = 1 - .22 * max(0, abs(t - .5) * 2 - .55) / .45 if t < .5 else 1 - .12 * max(0, abs(t - .5) * 2 - .55) / .45
        full = sum(math.hypot(q.y - m.y, q.z - m.z) * math.exp(-((q.x - p.x) / .06) ** 2) for _, q in pts) / sum(math.exp(-((q.x - p.x) / .06) ** 2) for _, q in pts); k = 1 if r < full * .5 else .45 + .55 * min(1.25, r / full)   # its own bumps, half as deep
        rr = (R * end * k) if r >= full * .5 else r / full * R * end
        v.co = Vector(((t - .5) * LONG, math.cos(a) * rr, -R + min(math.sin(a) * rr, R - .004)))
    b.normal_update(); me = bpy.data.meshes.new('raft_log'); b.to_mesh(me); me.materials.append(bpy.data.materials.new('raft_log')); me.shade_smooth()
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    o = bpy.data.objects.new('raft_log', me); bpy.context.scene.collection.objects.link(o); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.transform_apply()
    bpy.ops.export_scene.fbx(filepath=out + '/raft_log.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=False, mesh_smooth_type='OFF', bake_anim=False, add_leaf_bones=False, path_mode='STRIP', embed_textures=False)
    print('LOG', len(me.polygons), 'faces')
main(*sys.argv[1:3])
