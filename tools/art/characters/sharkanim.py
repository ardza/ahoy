"""Puts the clips of sharkclips.py into the finished shark. python sharkanim.py in.fbx out.fbx  (needs bpy). Mesh, weights, uvs and bones stay as they come."""
import bpy, sys, os; import numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import sharkclips as sc
src, dst = sys.argv[-2:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src); bpy.context.scene.render.fps = sc.FPS
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; mw = np.array(arm.matrix_world); wi = np.linalg.inv(mw); G = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0.]])      # game -> tool
rest = {b.name: np.array(b.matrix_local) for b in arm.data.bones}; par = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}; head = {b: G.T @ (mw @ rest[b])[:3, 3] for b in rest}
for o in [o for o in bpy.data.objects if o.type == 'MESH' and 'jaw' in o.vertex_groups]:   # a model from before the root of the jaw went with the neck
    J, N = o.vertex_groups['jaw'], o.vertex_groups.get('neck') or o.vertex_groups.new(name='neck'); g = np.array(G.T @ np.array(o.matrix_world)[:3, :3]); t = G.T @ np.array(o.matrix_world)[:3, 3]; k = 0
    for v in o.data.vertices:
        if len(v.groups) != 1 or v.groups[0].group != J.index: continue
        h = min(1, max(0, ((g @ np.array(v.co) + t)[2] - .70) / .48)); h = h * h * (3 - 2 * h)
        if h < .98: k += 1; J.add([v.index], h, 'REPLACE'); N.add([v.index], 1 - h, 'REPLACE')
    print('JAW', o.name, k)
order = [b.name for b in arm.data.bones]; rel = {b: np.linalg.inv(rest[b]) @ (rest[par[b]] if par[b] else np.eye(4)) for b in rest}; ad = arm.animation_data_create(); last = {}
def quat(M):
    from mathutils import Matrix
    return np.array(Matrix(M[:3, :3].tolist()).to_quaternion())
for name, n, loop, f, note in sc.clips():
    K = {b: [] for b in order}
    for i in range(n + 1):
        P = sc.solve(f(i), head); D = {}
        for b in order:
            R, t = P[b]; M = np.eye(4); M[:3, :3] = G @ R @ G.T; M[:3, 3] = G @ (t - R @ head[b]); D[b] = wi @ M @ mw @ rest[b]
        for b in order:
            B = rel[b] @ (np.linalg.inv(D[par[b]]) if par[b] else np.eye(4)) @ D[b]; q = quat(B); q = -q if K[b] and q @ K[b][-1][3:] < 0 else q; K[b].append(np.r_[B[:3, 3], q])
    act = bpy.data.actions.new(name); act.use_fake_user = True; ad.action = act; X = np.arange(n + 1, dtype=float)
    for b in order:
        A_ = np.array(K[b]); arm.pose.bones[b].rotation_mode = 'QUATERNION'
        for path, k0, w in (('location', 0, 3), ('rotation_quaternion', 3, 4)):
            for k in range(w): c = act.fcurves.new('pose.bones["%s"].%s' % (b, path), index=k, action_group=b); c.keyframe_points.add(n + 1); c.keyframe_points.foreach_set('co', np.stack([X, A_[:, k0 + k]], 1).ravel()); c.keyframe_points.foreach_set('interpolation', np.ones(n + 1, int)); c.update()
bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1., bake_anim_simplify_factor=0., mesh_smooth_type='OFF', use_tspace=False, path_mode='RELATIVE', embed_textures=False)
