"""python build.py [--geo] [--fast] name ...   builds models and textures into Assets/Resources/Models. No names = everything."""
import sys, os, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np, paint, ship
from kit import Kit
try: import props
except ImportError: props = None
A = {}   # name -> (atlas spec, size, [(object name, fn)])
for n, spec, size, fns in (('ship_hull', ship.HULL, 2048, [('ship_hull', ship.hull)]), ('ship_deck', ship.DECK, 2048, [('ship_deck', ship.deck)]), ('ship_cabin', ship.CABIN, 2048, [('ship_cabin', ship.cabin), ('lamp', ship.lamp)]), ('ship_galley', ship.GALLEY, 2048, [('ship_galley', ship.galley)]), ('ship_hold', ship.HOLD, 2048, [('ship_hold', ship.hold)]), ('ship_store', ship.HOLD, 2048, [('ship_store', ship.store)]), ('ship_berth', ship.BERTH, 2048, [('ship_berth', ship.berth)]), ('ship_stairs_aft', ship.STAIR, 1024, [('ship_stairs_aft', ship.stairs_aft)]),
                           ('ship_stairs_stern', ship.STAIR, 1024, [('ship_stairs_stern', ship.stairs_stern)]), ('ship_stairs_hold', ship.STAIR, 1024, [('ship_stairs_hold', ship.stairs_hold)]), ('ship_net', {'rope': (1, 60), 'beam': (1, 160), 'end': (1, 36)}, 512, [('ship_net', ship.net)]),
                           ('ship_mast', ship.MAST, 2048, [('ship_mast', ship.mast), ('shrouds', ship.shrouds), ('nest', ship.nest)]), ('ship_mast_stump', {'honey': (3, 170), 'end': (1, 80), 'iron': (1, 70), 'ropebig': (1, 70)}, 1024, [('ship_mast_stump', ship.stump)])): A[n] = (spec, size, fns)
U = {}   # name -> (fn, texture size, uv cut length)
if props: A.update(props.ATLAS); U.update(props.UNIQUE)
def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True); paint.REG.clear()
def tilem(size): return paint.TILE   # one atlas width is always 3 m
def geometry(name):
    """returns (objects, kits)"""
    fresh(); obs = []
    if name in A:
        spec, size, fns = A[name]
        for on, fn in fns: k = Kit(on); k.bands = paint.bands(spec, size); fn(k); ob = k.mesh(); paint.atlas_uv(ob, k.names, spec, size); obs.append((ob, k))
    else: fn, size, cut = U[name]; k = Kit(name, cut); fn(k); ob = k.mesh(); obs.append((ob, k))
    return obs
def make(name, geo=False, fast=False):
    t = time.time(); print(name, flush=True); obs = geometry(name) if '--tex' not in sys.argv else fresh()
    if name in A:
        spec, size, _ = A[name]
        if not geo: paint.atlas_bake(name, spec, size)
        if '--tex' in sys.argv: return
        paint.export([o for o, _ in obs], name, ao='--noao' not in sys.argv)
    else:
        size = U[name][1]; ob, k = obs[0]; paint.pack_uv(ob); mats = [paint.build(paint.MATS[m][0], m, False) for m in k.names]
        if not geo:
            for i, m in enumerate(mats): ob.data.materials[i] = m
            for l in ob.data.materials: assert l
            paint.bake(ob, name, size // (2 if fast else 1), size // (2 if fast else 1), 4 if fast else 16)
        obs = [ob]
        if 1 in k.grp:   # group 1 becomes a child object with its origin on its own axle
            import bmesh; g = np.array([d.value for d in ob.data.attributes['grp'].data]); o2 = ob.copy(); o2.data = ob.data.copy(); o2.name = 'spokes'; bpy.context.scene.collection.objects.link(o2)
            for o, keep in ((ob, 0), (o2, 1)):
                bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int['grp']; bmesh.ops.delete(bm, geom=[f_ for f_ in bm.faces if f_[lay] != keep], context='FACES'); bm.to_mesh(o.data); bm.free()
            from mathutils import Matrix, Vector; from kit import to_bl, V; c = Vector(to_bl(V(*k.pivot))); o2.data.transform(Matrix.Translation(-c)); o2.location = c; obs.append(o2)
        paint.export(obs, name, tint=False)
    print('  done', round(time.time() - t, 1), 's', flush=True)
if __name__ == '__main__':
    a = sys.argv[1:]; f = [x for x in a if x.startswith('--')]; names = [x for x in a if not x.startswith('--')] or list(A) + list(U)
    for n in names: make(n, '--geo' in f, '--fast' in f)
