"""python make.py [--geo] [names]   builds the island and flotsam models into Assets/Resources/Models. No names = all."""
import sys, os, time, models, sites, items, green, hut, shore, fire, tackle, spring, wreck, chart, handmade; import bpy, bmesh, numpy as np
from models import paint, Kit
def pack(ob, margin=.006):
    me = ob.data; me.uv_layers['pack'].name = 'UVMap'; me.uv_layers.active = me.uv_layers['UVMap']; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, merge_overlap=True, margin_method='FRACTION', margin=margin, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
def strip(ob, attr):
    bm = bmesh.new(); bm.from_mesh(ob.data); lay = bm.faces.layers.int[attr]; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay]], context='FACES'); bm.to_mesh(ob.data); bm.free()
def make(name, geo):
    t = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); paint.REG.clear(); fn, size = models.ALL[name]; k = Kit(name); fn(k); spares = getattr(k, 'spare', set()); g0 = list(k.grp); k.grp = [g + 10 * (i in spares) for i, g in enumerate(g0)]; ob = k.mesh(); q = np.empty(len(ob.data.polygons), np.int32); ob.data.attributes['grp'].data.foreach_get('value', q); at = ob.data.attributes.new('spare', 'INT', 'FACE'); at.data.foreach_set('value', q // 10); ob.data.attributes['grp'].data.foreach_set('value', q % 10); k.grp = g0; pack(ob); mats = [paint.build(paint.MATS[m][0], m, False) for m in k.names]
    if not geo:
        for i, m in enumerate(mats): ob.data.materials[i] = m
        b = ob; spare = getattr(k, 'spare', ())
        if spare: b = ob.copy(); b.data = ob.data.copy(); bpy.context.scene.collection.objects.link(b); strip(b, 'spare'); ob.hide_render = True; b.select_set(True)
        paint.bake(b, name, size, size, 16)
        if b is not ob: bpy.data.objects.remove(b); ob.hide_render = False
    obs = [ob]
    if 1 in k.grp:   # what can be picked is a child of its own, on the same paint
        o2 = ob.copy(); o2.data = ob.data.copy(); o2.name = getattr(k, 'child', 'fruit'); bpy.context.scene.collection.objects.link(o2); obs.append(o2)
        for o, keep in ((ob, 0), (o2, 1)): bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int['grp']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay] != keep], context='FACES'); bm.to_mesh(o.data); bm.free()
    [o.data.attributes.remove(o.data.attributes['spare']) for o in obs]; paint.export(obs, name, tint=False); print('  done', round(time.time() - t, 1), 's', flush=True)
if __name__ == '__main__':
    a = sys.argv[1:]
    for n in [x for x in a if x[:2] != '--'] or models.ALL: print(n, flush=True); make(n, '--geo' in a)
