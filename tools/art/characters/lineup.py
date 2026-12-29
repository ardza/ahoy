"""All four together, from the exported FBX. lineup.py <out> [far]   far: the same four at 30 m through the game's lens, to judge the silhouettes"""
import poses; from poses import *
from mathutils import Matrix, Vector
sc = reset(); studio(sc); far = 'far' in sys.argv
for who, c, f, x, y, yaw in (('oda', 'cheer', 54, 1.32, .05, -10), ('captain', 'idle', 20, .42, -.12, 0), ('pip', 'wave', 44, -.42, .0, 6), ('doc', 'cheer', 30, -1.30, .05, 14)):
    arm, ob = bring(who); mine = [a for a in bpy.data.actions if a.name.startswith(who + '_') or a.name.split('|')[0].startswith(who) or not a.get('seen')]
    a = next(a for a in mine if a.name.split('|')[-1 if a.name.count('|') < 2 else 1].split('.')[0] == c); arm.animation_data.action = a
    if getattr(a, 'slots', None): arm.animation_data.action_slot = a.slots[0]
    for q in bpy.data.actions: q['seen'] = 1
    sc.frame_set(int(a.frame_range[0] + f)); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); m = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); W = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ ob.matrix_world.copy(); n = bpy.data.objects.new(who + '_still', m); sc.collection.objects.link(n); n.matrix_world = W
    for o in (ob, arm): bpy.data.objects.remove(o)
if far: shot(sc, sys.argv[1], 25, (0, 0, .9), 30, 12, 6, (900, 420), 32)
else: shot(sc, sys.argv[1], 0, (0, 0, 1.02), 7.6, 22, 3, (1800, 1000), 96)
