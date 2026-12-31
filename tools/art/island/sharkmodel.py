"""The shark as a game model: python sharkmodel.py [--geo]
Out: Characters/shark.fbx (skeleton; skinned meshes shark_body, shark_fin, shark_fin_torn), its three textures, and shark_marks.png.
shark_marks: R = which mark, (i + .5) / 8 with i 0 the slash and 1..6 the scrapes; G = how wide it shows; B = the line in its middle. Nothing outside the marks."""
import sys, os, math, models; import bpy, bmesh, numpy as np, preview as pv, shark as S, look_sea
from mathutils import Matrix, Vector
from paint import N, lin
import paint, make
BL = pv.BL; A = S.A; NAME = 'shark'; OUTN = 'Characters/shark'; FLIP = Matrix.Rotation(math.radians(90), 4, 'X'); SIZE = int(os.environ.get('SZ', 2048))
# name, parent, head, tail in the game's space (x right, y up, nose along +z). pec_L is on the left of an animal that looks along +z: x below 0
BONES = [('root', None, (0, 0, 0), (0, .3, 0)), ('body', 'root', (0, 0, -.45), (0, 0, .30)), ('neck', 'body', (0, 0, .30), (0, 0, .95)), ('head', 'neck', (0, 0, .95), (0, 0, 2.27)), ('jaw', 'head', S.HINGE, (0, -.33, 1.94)), ('jaw_up', 'head', (0, -.20, 1.40), (0, -.20, 1.94)), ('fin', 'body', (0, .45, .05), (0, 1.60, -.50)),
         ('pec_L', 'neck', (-.56, -.27, .60), (-1.46, -.60, .02)), ('pec_R', 'neck', (.56, -.27, .60), (1.46, -.60, .02)), ('spine1', 'body', (0, 0, -.45), (0, 0, -1.05)), ('spine2', 'spine1', (0, 0, -1.05), (0, .02, -1.60)), ('tail', 'spine2', (0, .02, -1.60), (0, .05, -2.0)), ('tail_fin', 'tail', (0, .05, -2.0), (0, .05, -2.42))]
def attr(o, part, bone=None):
    me = o.data; a = me.attributes.new('part', 'INT', 'FACE'); a.data.foreach_set('value', np.full(len(me.polygons), part)); b = me.attributes.new('bone', 'INT', 'POINT'); b.data.foreach_set('value', np.full(len(me.vertices), -1 if bone is None else [q[0] for q in BONES].index(bone))); return o
def thin(o, tris): o.data.calc_loop_triangles(); n = len(o.data.loop_triangles); S.apply(o, 'DECIMATE', ratio=min(1, tris / n), use_symmetry=False); S.apply(o, 'TRIANGULATE'); o.data.shade_smooth(); return o
def slot(o, i): o.data.materials.clear(); a = o.data.attributes.new('mat', 'INT', 'FACE'); a.data.foreach_set('value', np.full(len(o.data.polygons), i)); return o
def inside(o, up):
    """which faces belong to the mouth: its hollow, and the gums as far as the lips"""
    a = o.data.attributes['mat']
    for p in o.data.polygons:
        x, y, z = -p.center[0], p.center[2], -p.center[1]; l = S.lip(z)
        if z < .96 or z > S.ARCH[1] + S.ARCH[2]: continue
        rim = abs(x) < S.arch(z, .93) and abs(y - l) < .045 and z > 1.17; deep = abs(x) < S.arch(max(z, 1.2), .83) and (l - .035 < y < l + .22 if up else l - .23 < y < l + .035); down = p.normal[2] < .35 if up else p.normal[2] > -.35
        if (rim or deep) and (down or z < 1.12): a.data[p.index].value = 1
def curve_mesh(o):
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); q = S.link(bpy.data.objects.new(o.name, me)); bpy.data.objects.remove(o); return q
def dorsal(torn):
    """the fin with its root widened into the back, so that it grows out of it"""
    D = S.fin('dorsal', [((0, .30, .26), .66, .62, .20), ((0, .50, .18), .57, .50, .105), ((0, .80, .00), .43, .33, .074), ((0, 1.14, -.20), .31, .21, .056), ((0, 1.44, -.39), .19, .15, .038), ((0, 1.64, -.53), .07, .08, .016)], (1, 0, 0)); S.boole(D, S.ball('notch', (0, .88, -.40), (.3, .080, .17)))
    if torn: S.boole(D, S.loft('torn', [np.array([(x, y, z) for y, z in S.RAG]) for x in (-.3, .3)]))
    for v in D.data.vertices: v.co.x -= .085 * max(0, v.co.z - .5) ** 1.3
    S.soften(D, .012, 4); return D
def pieces():
    b = S.body(); jaw = S.link(b.copy()); jaw.data = b.data.copy(); S.boole(b, S.below(0)); S.boole(jaw, S.below(.010, 1.04), 'INTERSECT'); S.boole(jaw, S.bow(1., -1.3, .1, .9), 'INTERSECT'); S.boole(b, S.hollow(1)); S.boole(jaw, S.hollow(0)); S.boole(jaw, S.ball('tongue', (0, -.375, 1.40), (.27, .055, .30)), 'UNION')
    for s in (-1, 1):
        for g in range(5): z = 1.00 - .105 * g; S.boole(b, S.ball('gill', (s * (S.flank(z, .02) + .005), .03 - .010 * g, z), (.085, .25 - .018 * g, .017)))
        for g in range(3): S.boole(b, S.ball('fold', (s * (S.flank(1.13 - .06 * g, -.30) + .012), -.30 + .02 * g, 1.13 - .06 * g), (.045, .10 - .02 * g, .012)))
    for p in S.fins(): S.boole(b, p, 'UNION')
    S.soften(b, .013, 6); S.soften(jaw, .012, 5); thin(b, 9000); thin(jaw, 2200); [(slot(o, 0), inside(o, u)) for o, u in ((b, 1), (jaw, 0))]
    out = [attr(b, 0), attr(jaw, 1, 'jaw')]; line = lambda i: attr
    for t, up in S.teeth(): t.modifiers['s'].levels = 1; S.apply2(t); S.apply(t, 'TRIANGULATE'); out.append(attr(slot(t, 2), 4 if up else 1, 'jaw_up' if up else 'jaw'))
    g = S.gum(); S.apply(g, 'TRIANGULATE'); g.data.shade_smooth(); out.append(attr(slot(g, 1), 4, 'jaw_up'))
    for s in (-1, 1): out.append(attr(slot(thin(S.ball('eye', S.EYE(s), (.060, .060, .066)), 240), 3), 0, 'head'))
    for torn in (0, 1):
        k = 2 + torn; out.append(attr(slot(thin(dorsal(torn), 1300), 0), k, 'fin')); o = S.ball('barb', (-.02, .885, -.215), (.115, .022, .022)); out.append(attr(slot(thin(o, 120), 4), k, 'fin'))
        for q in range(3): c = S.cord('turn', [(-.045 + .026 * q + .11 * math.cos(i / 8 * S.TAU), .87 + .018 * q, -.255 + .085 * math.sin(i / 8 * S.TAU)) for i in range(8)], .014, bpy.data.materials.new('x'), True); c.data.bevel_resolution = 1; c.data.resolution_u = 3; o = curve_mesh(c); S.apply(o, 'TRIANGULATE'); o.data.shade_smooth(); out.append(attr(slot(o, 5), k, 'fin'))
    return out
def smooth(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
def weights(P, fixed):
    """how much each bone moves each point: the spine blends from joint to joint, the paired fins loosen from the flank outwards, and the root of the jaw goes with the neck as far as the skin over it does"""
    I = {b[0]: i for i, b in enumerate(BONES)}; W = np.zeros((len(P), len(BONES))); z = P[:, 2]; H = smooth(.70, 1.18, z); K = smooth(.02, .62, z); a, b, c, d = smooth(-.80, -.10, z), smooth(-1.35, -.78, z), smooth(-1.82, -1.38, z), smooth(-2.10, -1.90, z)
    for n, w in (('head', H), ('neck', K * (1 - H)), ('body', a * (1 - K)), ('spine1', (1 - a) * b), ('spine2', (1 - a) * (1 - b) * c), ('tail', (1 - a) * (1 - b) * (1 - c) * d), ('tail_fin', (1 - a) * (1 - b) * (1 - c) * (1 - d))): W[:, I[n]] = w
    q = S.smooth(np.clip(z, -2.01, 2.27), S.ST[:, 0], S.ST[:, 1:]); r = (P[:, 0] / q[:, 0]) ** 2 + (P[:, 1] / np.where(P[:, 1] > 0, q[:, 1], q[:, 2])) ** 2; f = smooth(1.12, 1.75, r) * ((P[:, 1] < -.12) & (z > -.55) & (z < 1.1) & (abs(P[:, 0]) > .4))
    W *= (1 - f)[:, None]; W[:, I['pec_L']] = f * (P[:, 0] < 0); W[:, I['pec_R']] = f * (P[:, 0] > 0); on = fixed >= 0; lipb = .55 * np.clip(1 - abs(P[:, 1] - np.array([S.lip(v) for v in z])) / .07, 0, 1) * smooth(1.22, 1.42, z) * (z < 2.0) * (abs(P[:, 0]) > np.array([S.arch(v, .9) for v in z])); W[:, I['jaw_up']] = W[:, I['head']] * lipb; W[:, I['head']] *= 1 - lipb; W[on] = 0; W[on, fixed[on]] = 1; j = fixed == I['jaw']; h = smooth(.70, 1.18, z[j]); W[j, I['jaw']] = h; W[j, I['neck']] = 1 - h; W[W < .02] = 0; return W / W.sum(1)[:, None]
def coat(name, fn):
    def f(n, e): return fn(n, n.n('ShaderNodeAttribute', attribute_name='rest').outputs['Vector'], n.n('ShaderNodeTexCoord').outputs['Normal'], e)
    m = paint.build(f, name, False); m.name = name; return m
def eye(n, p, nrm, e):
    """black, with a dull amber rim and one spot of light"""
    q = n.n('ShaderNodeSeparateXYZ', {0: p}); c = S.EYE(1); f = np.array([.86, .16, .48]); L = [n.add(n.m('ABSOLUTE', q.outputs[0]), -c[0]), n.add(q.outputs[2], -c[1]), n.add(n.mul(q.outputs[1], -1.), -c[2])]
    def off(v): v = v / np.linalg.norm(v); d = n.add(n.add(n.mul(L[0], v[0]), n.mul(L[1], v[1])), n.mul(L[2], v[2])); return n.mul(d, 1 / .060)
    a = off(f); g = off(f + np.array([-.10, .42, .22])); col = n.mix(n.step(a, .80, .74), lin('#07090c'), lin('#8f7440')); col = n.mix(n.step(a, .50, .38), col, lin('#2a2320')); return dict(col=n.mix(n.step(g, .974, .986), col, lin('#f4f6f2')), rough=.10, h=0., dist=.001)
def hide(n, p, nrm, e):
    c, r, b = S.hide(n, p, nrm); q = n.n('ShaderNodeSeparateXYZ', {0: p}); z = n.mul(q.outputs[1], -1.); w = n.noise(p, (4.6, 4.6, 4.6), 3, off=(3, 5, 9)); c = n.mix(n.mul(n.mul(n.step(w, .53, .62), n.step(z, .45, 1.0)), n.mul(n.step(q.outputs[2], .10, .24), .55)), c, lin('#1b2a35'))
    return dict(col=n.mix(n.mul(e.cav, .75), c, lin('#23191f')), rough=n.add(r, -.12), h=b, dist=.02)
def mouth(n, p, nrm, e):
    """gums at the edge, flesh inside, dark at the back; low ridges across the roof"""
    q = n.n('ShaderNodeSeparateXYZ', {0: p}); x, z = q.outputs[0], n.mul(q.outputs[1], -1.); u = n.mul(x, 1 / S.ARCH[0]); v = n.mul(n.m('MAXIMUM', n.add(z, -S.ARCH[1]), 0.), 1 / S.ARCH[2]); R = n.m('SQRT', n.add(n.mul(u, u), n.mul(v, v))); a = n.noise(p, (9, 9, 9), 3); R = n.add(R, n.mul(n.m('SUBTRACT', a, .5), .10))
    c = n.ramp(R, [(.30, lin('#a8484a')), (.62, lin('#8e3338')), (.70, lin('#8f3a3c')), (.86, lin('#9a4344')), (.97, lin('#8a4a48'))], True); rib = n.m('SINE', n.mul(n.add(z, n.mul(a, .05)), 74.)); c = n.mix(n.mul(n.mul(n.step(rib, .2, .9), n.step(R, .62, .5)), .28), c, lin('#5c1c24')); c = n.mix(n.step(z, 1.34, 1.06), c, lin('#1d080c')); return dict(col=c, rough=.30, h=n.add(n.mul(a, .3), n.mul(rib, .15)), dist=.006)
def plain(col, rough, metal=0., var=.18): return lambda n, p, nrm, e: (lambda a: dict(col=n.mix(n.mul(n.m('SUBTRACT', a, .3), var * 2), lin(col), paint.mul(lin(col), .55)), rough=rough, metal=metal, h=n.mul(a, .3), dist=.004))(n.noise(p, (14, 14, 14), 3))
def marks(n, p, nrm, e):
    """three numbers instead of a colour, see the top"""
    jit = n.mul(n.m('SUBTRACT', n.noise(p, (7, 7, 7), 3), .5), .060); wide = n.ramp(n.noise(p, (4.2, 4.2, 4.2), 2, off=(1, 8, 3)), [(.34, (2.4,) * 3 + (1,)), (.5, (1.1,) * 3 + (1,)), (.64, (.6,) * 3 + (1,))]); worn = n.ramp(n.noise(p, (5, 5, 5), 2, off=(7, 2, 5)), [(.35, (.35,) * 3 + (1,)), (.6, (1, 1, 1, 1))])
    G = B = 0.; near = 9.; who = 0.
    for i, group in enumerate([S.SLASH] + S.SCRAPES):
        for a, b, w in group:
            d, w = S.stroke(n, p, a, b, w); l = n.mul(n.add(d, jit), wide); big = w > .012; G = n.m('MAXIMUM', G, n.mul(n.mul(n.step(l, w + .016, w * .6 + .006), worn), 1. if big else .8)); B = n.m('MAXIMUM', B, n.mul(n.step(l, w * .4 + .007, w * .1 + .002), 1. if big else .85))
            c = n.m('LESS_THAN', d, near); who = n.add(n.mul(c, (i + .5) / 8), n.mul(n.m('SUBTRACT', 1., c), who)); near = n.m('MINIMUM', d, near)
    back = lambda v: n.m('POWER', n.add(n.mul(n.add(v, .055), 1 / 1.055), 0.), 2.4)   # the bake writes sRGB; this undoes it
    on = n.m('LESS_THAN', near, .16); R = n.mul(who, on); return dict(col=n.n('ShaderNodeCombineColor', {0: back(R), 1: back(n.mul(G, on)), 2: back(n.mul(B, on))}).outputs[0], rough=.5, h=0., dist=.001)
def main(geo):
    bpy.ops.wm.read_factory_settings(use_empty=True); obs = pieces()
    for o in obs:
        me = o.data; c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); c.data.foreach_set('color', np.ones(len(me.loops) * 4, np.float32))
        while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
        me.uv_layers.new(name='UVMap')
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; ob = obs[0]; bpy.context.view_layer.objects.active = ob; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); bpy.ops.object.join(); me = ob.data; ob.name = NAME
    part = np.empty(len(me.polygons), np.int32); me.attributes['part'].data.foreach_get('value', part); mat = np.empty(len(me.polygons), np.int32); me.attributes['mat'].data.foreach_get('value', mat); P = np.empty((len(me.vertices), 3)); me.vertices.foreach_get('co', P.ravel()) if False else None
    P = np.array([v.co[:] for v in me.vertices]); r = me.attributes.new('rest', 'FLOAT_VECTOR', 'POINT'); r.data.foreach_set('vector', P.ravel().astype(np.float32)); vp = np.zeros(len(P), int)
    for p in me.polygons: vp[list(p.vertices)] = part[p.index]
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.002, area_weight=.4); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, margin=.004, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
    if not geo:   # opened up for the painting: jaw down, the torn fin beside the whole one, so that nothing shades what it won't touch
        Q = P.copy(); h = np.array(BL(S.HINGE)); R = np.array(Matrix.Rotation(math.radians(40), 3, 'X')); Q[vp == 1] = (P[vp == 1] - h) @ R.T + h; Q[vp == 3] += (6, 0, 0); Q[vp == 4] += (0, 0, 4.); me.vertices.foreach_set('co', Q.ravel()); me.update()
        def dress(fs): paint.REG.clear(); me.materials.clear(); [me.materials.append(coat(f'm{i}', f)) for i, f in enumerate(fs)]; me.polygons.foreach_set('material_index', mat)
        os.makedirs(paint.OUT + '/Characters', exist_ok=True); dress((hide, mouth, plain('#efe2c2', .30), eye, plain('#5a3527', .75, .5), plain('#b59a66', .9))); paint.bake(ob, OUTN, SIZE, SIZE, 16)
        none = lambda n, p, nrm, e: dict(col=(0, 0, 0, 1), rough=.5, h=0., dist=.001); dress((marks,) + (none,) * 5); tmp = OUTN + '_tmp'; paint.bake(ob, tmp, 1024, 1024, 4); os.replace(f'{paint.OUT}/{tmp}_albedo.png', f'{paint.OUT}/{OUTN}_marks.png'); [os.remove(f'{paint.OUT}/{tmp}_{q}.png') for q in ('normal', 'mask')]
        me.vertices.foreach_set('co', P.ravel()); me.update()
    fixed = np.empty(len(P), np.int32); me.attributes['bone'].data.foreach_get('value', fixed); G = np.stack([-P[:, 0], P[:, 2], -P[:, 1]], 1); W = weights(G, fixed)
    me.materials.clear(); mt = bpy.data.materials.new(NAME); mt.use_nodes = True; me.materials.append(mt); me.polygons.foreach_set('material_index', np.zeros(len(part), np.int32))
    for i, b in enumerate(BONES):
        g = ob.vertex_groups.new(name=b[0]); [g.add([int(v)], float(W[v, i]), 'REPLACE') for v in np.where(W[:, i] > 0)[0]]
    me.color_attributes.remove(me.color_attributes['Col']); [me.attributes.remove(me.attributes[a]) for a in ('rest', 'bone', 'mat')]; me.transform(FLIP.inverted()); L = lambda p: Vector((-p[0], p[1], p[2]))
    ad = bpy.data.armatures.new(NAME + '_rig'); arm = S.link(bpy.data.objects.new(NAME + '_rig', ad)); arm.matrix_world = FLIP; bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for n, p, h, t in BONES: b = ad.edit_bones.new(n); b.head = L(h); b.tail = L(t); b.align_roll(Vector((0, 1, 0)) if abs((Vector(t) - Vector(h)).normalized()[1]) < .9 else Vector((0, 0, 1))); b.parent = ad.edit_bones[p] if p else None
    bpy.ops.object.mode_set(mode='OBJECT'); out = []
    for name, ps in (('shark_body', (0, 1, 4)), ('shark_fin', (2,)), ('shark_fin_torn', (3,))):
        o = ob.copy(); o.data = me.copy(); o.name = name; o.data.name = name; S.link(o); bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int['part']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay] not in ps], context='FACES'); bm.to_mesh(o.data); bm.free(); o.data.attributes.remove(o.data.attributes['part']); out.append(o)
        o.parent = arm; o.matrix_parent_inverse.identity(); o.matrix_basis.identity(); md = o.modifiers.new('rig', 'ARMATURE'); md.object = arm; q = np.array([v.co[:] for v in o.data.vertices]); print('  ', name, len(o.data.polygons), 'tris', 'x', (-q[:, 0]).min().round(2), (-q[:, 0]).max().round(2), 'y', q[:, 1].min().round(2), q[:, 1].max().round(2), 'z', q[:, 2].min().round(2), q[:, 2].max().round(2), flush=True)
    bpy.data.objects.remove(ob); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in out + [arm]]; bpy.context.view_layer.objects.active = arm; path = f'{paint.OUT}/{OUTN}.fbx'; os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=False); print('  shark.fbx', round(os.path.getsize(path) / 1e6, 2), 'MB', flush=True)
if __name__ == '__main__': main('--geo' in sys.argv)
