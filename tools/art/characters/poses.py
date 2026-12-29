"""Contact sheets from the exported FBX, with the baked textures. poses.py <who> <out> <yaw> <w> <h> <spp> clip:frame clip:frame ...   (clip:* = 8 frames across the clip)"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *
def bring(who, tex=True):
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=MODELS + '/%s.fbx' % who, use_anim=True, ignore_leaf_bones=False); new = [o for o in bpy.data.objects if o not in before]; arm = next(o for o in new if o.type == 'ARMATURE'); ob = next(o for o in new if o.type == 'MESH')
    m = bpy.data.materials.new(who + '_view'); m.use_nodes = True; n = m.node_tree; b = n.nodes['Principled BSDF']; t = {}
    for k in ('albedo', 'normal', 'mask'):
        x = n.nodes.new('ShaderNodeTexImage'); x.image = bpy.data.images.load(MODELS + '/%s_%s.png' % (who, k)); x.image.colorspace_settings.name = 'sRGB' if k == 'albedo' else 'Non-Color'; x.image.alpha_mode = 'CHANNEL_PACKED'; t[k] = x
    n.links.new(t['albedo'].outputs[0], b.inputs['Base Color']); nm = n.nodes.new('ShaderNodeNormalMap'); n.links.new(t['normal'].outputs[0], nm.inputs['Color']); n.links.new(nm.outputs[0], b.inputs['Normal']); sp = n.nodes.new('ShaderNodeSeparateColor'); n.links.new(t['mask'].outputs[0], sp.inputs[0]); n.links.new(sp.outputs[0], b.inputs['Metallic'])
    iv = n.nodes.new('ShaderNodeMath'); iv.operation = 'SUBTRACT'; iv.inputs[0].default_value = 1; n.links.new(t['mask'].outputs[1], iv.inputs[1]); n.links.new(iv.outputs[0], b.inputs['Roughness']); ob.data.materials.clear(); ob.data.materials.append(m); return arm, ob
def take(name): return next(a for a in bpy.data.actions if a.name.split('|')[-1 if a.name.count('|') < 2 else 1].split('.')[0] == name)
def use(arm, name):
    a = take(name); arm.animation_data.action = a
    if getattr(a, 'slots', None): arm.animation_data.action_slot = a.slots[0]
    return a
def sheet(sc, arm, items, out, yaw, res, spp, cols, target=(0, 0, .9), dist=5.6, fov=23, pitch=5):
    P = []
    for i, (c, f) in enumerate(items): a = use(arm, c); sc.frame_set(int(round(a.frame_range[0] + f))); P.append(OUT + '/s%02d.png' % i); shot(sc, P[-1], yaw, target, dist, fov, pitch, res, spp)
    grid(P, cols, out)
if __name__ == '__main__':
    who, out, yaw, w, h, spp = sys.argv[1:7]; sc = reset(); arm, ob = bring(who); studio(sc); it = []
    for q in sys.argv[7:]:
        c, f = q.split(':'); r = take(c).frame_range; n = r[1] - r[0]; it += [(c, n * i / 8) for i in range(8)] if f == '*' else [(c, float(f))]
    sheet(sc, arm, it, out, float(yaw), (int(w), int(h)), int(spp), 8 if len(it) > 5 else len(it), dist=float(os.environ.get('DIST', 5.8)), target=(0, 0, float(os.environ.get('TZ', .95)))); print('done', len(it))
