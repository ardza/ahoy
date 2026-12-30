"""Reads the exported crab back: python crabcheck.py            checks
python crabcheck.py out.jpg yaw w h spp clip:frame ... (clip:* = 8 frames)   pictures"""
import sys, os, math; import bpy, numpy as np, models, preview as pv; import io_scene_fbx.parse_fbx as pf
from models import paint
from crab import CLIPS, IDX, NAME, OUTN
FILE = f'{paint.OUT}/{OUTN}.fbx'
def bring():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30; pv.world('#3c93bd', '#bfe0e4', '#7fb0a6', .95); pv.light('SUN', (12, 13, 6), 4.6, (1, .84, .62), .03); pv.ground('#d9c39a')
    n = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=FILE, ignore_leaf_bones=False); new = [o for o in bpy.data.objects if o not in n]; arm = next(o for o in new if o.type == 'ARMATURE'); ob = next(o for o in new if o.type == 'MESH'); ob.data.materials.clear(); ob.data.materials.append(pv.material(OUTN)); return arm, ob
def use(arm, c):
    a = next(a for a in bpy.data.actions if a.name.split('|')[-1 if a.name.count('|') < 2 else 1].split('.')[0] == c); arm.animation_data.action = a
    if getattr(a, 'slots', None): arm.animation_data.action_slot = a.slots[0]
    return a
def pts(ob): dg = bpy.context.evaluated_depsgraph_get(); e = ob.evaluated_get(dg); m = e.to_mesh(); a = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', a); M = np.array(ob.matrix_world); e.to_mesh_clear(); p = a.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; return np.c_[-p[:, 0], p[:, 2], -p[:, 1]]
def check():
    bad = []; ok = lambda c, m: (print(('ok    ' if c else 'FAIL  ') + m), None if c else bad.append(m)); root, _ = pf.parse(FILE); d = {e.id: e for e in root.elems}; O = d[b'Objects'].elems
    st = sorted(e.props[1].split(b'\0')[0].decode() for e in O if e.id == b'AnimationStack'); ok(st == sorted(c[0] for c in CLIPS), f'takes {st}'); mt = [e for e in O if e.id == b'Material']; ok(len(mt) == 1, 'one material')
    for e in O:
        if e.id == b'Model' and e.props[1].split(b'\0')[0].decode() in (NAME, NAME + '_rig'): v = {p.props[0]: p.props[4:] for x in e.elems if x.id == b'Properties70' for p in x.elems if p.props[0].startswith(b'Lcl')}; ok(max(map(abs, v.get(b'Lcl Rotation', (0,)))) < .01 and max(abs(q - 1) for q in v.get(b'Lcl Scaling', (1,))) < 1e-4, e.props[1].split(b'\0')[0].decode() + ': no rotation, scale 1')
    arm, ob = bring(); me = ob.data; S = bpy.context.scene; nm = {b.name for b in arm.data.bones}; ok(nm == set(IDX), f'{len(nm)} bones, as built'); nw = [sum(g.weight > 1e-5 for g in v.groups) for v in me.vertices]; ok(min(nw) == max(nw) == 1, 'every point follows one bone'); ok(len(me.polygons) <= 4000, f'{len(me.polygons)} triangles')
    arm.data.pose_position = 'REST'; bpy.context.view_layer.update(); p = pts(ob); print('      rest x %.2f..%.2f y %.3f..%.2f z %.2f..%.2f' % tuple(x for a in range(3) for x in (p[:, a].min(), p[:, a].max()))); ok(abs(p[:, 1].min()) < .006, 'stands on the ground'); arm.data.pose_position = 'POSE'
    t = np.array([q.vertices[:] for q in me.polygons]); pr = np.arange(len(p))
    while True:
        m = pr[t].min(1); q = pr.copy(); np.minimum.at(q, t.ravel(), np.repeat(m, 3)); q = q[q]
        if (q == pr).all(): break
        pr = q
    bl = np.c_[-p[:, 0], -p[:, 2], p[:, 1]]; vol = {}
    for a in np.unique(pr): f = t[pr[t[:, 0]] == a]; c = bl[pr == a].mean(0); vol[a] = np.einsum('ij,ij->i', bl[f[:, 0]] - c, np.cross(bl[f[:, 1]] - c, bl[f[:, 2]] - c)).sum()
    ok(min(vol.values()) > 0, f'{len(vol)} closed parts, all right side out'); names = [ob.vertex_groups[v.groups[0].group].name for v in me.vertices]
    for c, N, loop, _ in CLIPS:
        a = use(arm, c); f0, f1 = map(int, a.frame_range); ok(f1 - f0 == N, f'{c}: {f1 - f0} frames'); H = []
        for f in range(f0, f1 + 1): S.frame_set(f); H.append(pts(ob))
        H = np.array(H); note = 'lowest %.0f mm, highest %.2f m' % (H[..., 1].min() * 1000, H[..., 1].max())
        if loop: g = abs(H[0] - H[-1]).max(); ok(g < .001, f'{c}: loop gap {g * 1000:.2f} mm'); ok(H[..., 1].min() > -.008, f'{c}: nothing under the sand')
        if c in ('run', 'carry_run'):
            v = []
            for l in range(4):
                for s in 'LR': ix = np.array([n == f'shin{l + 1}_{s}' for n in names]); tip = ix & (p[:, 1] < p[:, 1].min() + .004); y = H[:, tip, 1].min(1); x = H[:, tip, 0].mean(1); v += [(x[i] - x[i + 1]) * 30 for i in range(N) if y[i] < .003 and y[i + 1] < .003]
            want = {'run': 1.6, 'carry_run': 1.1}[c]; ok(len(v) > 8 and max(abs(np.array(v) - want)) < .05 * want, f'{c}: {len(v)} planted steps go back at {min(v):.2f} to {max(v):.2f} m/s, wanted {want}')
        if c == 'burrow': ok(H[-1][:, 1].max() < -.01, f'burrow ends {-H[-1][:, 1].max() * 100:.0f} cm under'); last = H[-1]
        if c == 'emerge': ok(H[0][:, 1].max() < -.01, 'emerge starts out of sight')
        print('     ', c, note)
    print('RESULT', 'all passed' if not bad else f'FAILED {len(bad)}')
def pictures(out, yaw, w, h, spp, items):
    arm, ob = bring(); S = bpy.context.scene; it = []; y = math.radians(float(yaw)); tz = float(os.environ.get('TY', .3)); ds = float(os.environ.get('DIST', 3.0)); el = float(os.environ.get('EL', .45)); os.environ.setdefault('EXP', '.25')
    for q in items: c, f = q.split(':'); n = next(x[1] for x in CLIPS if x[0] == c); it += [(c, n * i / 8) for i in range(8)] if f == '*' else [(c, float(f))]
    P = []
    for i, (c, f) in enumerate(it): a = use(arm, c); S.frame_set(int(round(a.frame_range[0] + f))); P.append(f'{out[:-4]}_{i:02d}.jpg'); pv.shoot(P[-1], (math.sin(y) * ds, tz + ds * el, math.cos(y) * ds), (0, tz, 0), 24, int(w), int(h), int(spp))
if __name__ == '__main__': check() if len(sys.argv) < 3 else pictures(*sys.argv[1:6], sys.argv[6:])
