"""The film stage for the trailer: the game's own models, a storm sea and sky, rain, lightning, a camera with weight.
Space as in the game: x right, y up, z towards the bow, metres. Everything that belongs to the ship hangs on one empty,
so the ship can roll under the sea and carry the crew, the lamps and the camera with it.
Every shot in shots.py builds its scene once and hands back at(t), which sets the whole scene for a moment in seconds."""
import sys, os, math; H = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [H, H + '/../ship']
import bpy, numpy as np
import preview as pv
from paint import N, lin
from mathutils import Vector, Matrix, Quaternion
MODELS = os.path.abspath(H + '/../../../Assets/Resources/Models'); pv.OUT = MODELS; BL = pv.BL
STOCK = os.environ.get('TRAILER_STOCK', '/tmp/ahoy_trailer_stock.blend')
SHIP = pv.SHIP + ['ship_mast', 'ship_mast_stump', 'ship_door']
PROPS = 'prop_barrel prop_cannon prop_chest prop_crate prop_lantern prop_wheel prop_pump_handle loose_book loose_bottle loose_chart loose_plate item_spoon item_bell item_barrel item_blanket raft sea_plank'.split()
CREW = ('captain', 'pip', 'oda', 'doc'); C3 = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float); W, H_ = 1280, 536
smooth = lambda x, a, b: (lambda u: u * u * (3 - 2 * u))(np.clip((x - a) / (b - a), 0, 1))

# ---------------------------------------------------------------- the stock: every model imported once, with its paint
def stock():
    bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
    def keep(o, tag): o.name = tag; o.use_fake_user = True; [c.objects.unlink(o) for c in list(o.users_collection)]
    for n in SHIP + PROPS:
        pv.spawn(n, (0, 0, 0))
        for o in list(S.collection.all_objects):
            if o in pv.CACHE[n]: keep(o, f'{n}/{o.name.split(".")[0]}'); o.hide_render = False
            else: bpy.data.objects.remove(o)
    for n in CREW + ('shark',):
        q = set(bpy.data.objects); act = set(bpy.data.actions); bpy.ops.import_scene.fbx(filepath=f'{MODELS}/Characters/{n}.fbx'); m = pv.material('Characters/' + n); m.name = 'm_' + n
        for a in set(bpy.data.actions) - act: a.name = f'{n}|{a.name.split("|")[-1]}'; a.use_fake_user = True
        for o in [o for o in bpy.data.objects if o not in q]:
            if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(m)
            keep(o, f'{n}/{o.name.split(".")[0]}')
    S.render.engine = 'CYCLES'; bpy.ops.wm.save_as_mainfile(filepath=STOCK); print('stock', STOCK)
def open_stock(): bpy.ops.wm.open_mainfile(filepath=STOCK)

# ---------------------------------------------------------------- placing things
def link(o, par=None): bpy.context.scene.collection.objects.link(o); o.parent = par; return o
def empty(par=None): return link(bpy.data.objects.new('e', None), par)
def euler(x=0., y=0., z=0.):
    """x leans forward, y turns, z tips; degrees, in the game's axes"""
    x, y, z = np.radians([x, y, z]); c, s = np.cos, np.sin
    return np.array([[c(y), 0, s(y)], [0, 1, 0], [-s(y), 0, c(y)]]) @ np.array([[1, 0, 0], [0, c(x), -s(x)], [0, s(x), c(x)]]) @ np.array([[c(z), -s(z), 0], [s(z), c(z), 0], [0, 0, 1]])
def mat(at=(0, 0, 0), rot=(0, 0, 0), k=1.): M = Matrix((C3 @ euler(*rot) @ C3.T * k).tolist()).to_4x4(); M.translation = BL(at); return M
def put(name, at=(0, 0, 0), rot=(0, 0, 0), par=None, k=1., hide=()):
    e = empty(par); e.matrix_local = mat(at, rot, k)
    for o in [o for o in bpy.data.objects if o.name.startswith(name + '/') and o.name.count('/') == 1]:
        if o.name.split('/')[1] in hide: continue
        c = bpy.data.objects.new(name + '/' + o.name.split('/')[1] + '/x', o.data); c.matrix_world = Matrix(); link(c, e)
    return e
def mesh(name, P, F, m, par=None, smooth=True, bl=False):
    me = bpy.data.meshes.new(name); me.from_pydata((np.asarray(P, float) if bl else np.asarray(P, float) @ C3.T).tolist(), [], [list(map(int, f)) for f in F]); me.materials.append(m)
    if smooth: me.shade_smooth()
    return link(bpy.data.objects.new(name, me), par)
def plain(name, col, rough=.6, glow=0., alpha=1., metal=0.):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = N(m); s = n.n('ShaderNodeEmission', {0: lin(col), 1: glow}).outputs[0] if glow else n.n('ShaderNodeBsdfPrincipled', {'Base Color': lin(col), 'Roughness': rough, 'Metallic': metal}).outputs[0]
    if alpha < 1: s = n.n('ShaderNodeMixShader', {0: alpha, 1: n.n('ShaderNodeBsdfTransparent').outputs[0], 2: s}).outputs[0]
    n.n('ShaderNodeOutputMaterial', {0: s}); return m
def light(kind, at, e, col, size=.1, to=None, par=None): o = pv.light(kind, at, e, col, size, to); o.parent = par; return o
def open_bow(root):
    """the deck without the foredeck above it, for a camera that stands where the galley is"""
    import bmesh
    for n, cut in (('ship_deck/ship_deck', lambda v: -v.co.y > 5.6 and v.co.z > .25 and not (abs(v.co.x) > 3.2 and -v.co.y < 6.9)), ('ship_hull/ship_hull', lambda v: -v.co.y > 6.6 and v.co.z > 1.05)):
        me = bpy.data.objects[n].data.copy(); b = bmesh.new(); b.from_mesh(me); bmesh.ops.delete(b, geom=[v for v in b.verts if cut(v)], context='VERTS'); b.to_mesh(me); b.free(); link(bpy.data.objects.new('open', me), root)
def ship(root, mast=True, lamps=1., stump=False, hide=(), door=-105):
    """the whole ship on its own empty, with the lamps that burn on her"""
    for s in pv.SHIP:
        if s not in hide: put(s, par=root)
    if mast: put('ship_mast', (0, 0, -3), par=root)
    if stump: put('ship_mast_stump', (0, 0, -3), par=root)
    put('prop_wheel', (0, 2.8, -11.4), par=root); put('ship_door', (-.75, 0, -9.1), (0, door, 0), root)
    for p in ((-1.12, 1.95, -8.82), (1.12, 1.95, -8.82), (0, 2.55, -10.4), (0, 2.25, 9.2)): put('prop_lantern', p, par=root)
    warm = (1, .50, .17)
    if lamps:
        for p, e in (((-1.12, 1.62, -8.5), 38), ((1.12, 1.62, -8.5), 38), ((0, 1.9, 9.2), 150), ((0, 2.1, -12.05), 260)): light('POINT', p, e * lamps, warm, .07, par=root)
def wet(k=.4, tone=.8):
    """rain on wood and cloth: smoother and a little darker"""
    for m in bpy.data.materials:
        if m.name.startswith('m_') and not m.get('wet'):
            b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]; t = m.node_tree; r = b.inputs['Roughness']; m['wet'] = 1; kk = k if 'ship' in m.name or 'prop' in m.name else .72
            if r.links: q = t.nodes.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; t.links.new(r.links[0].from_socket, q.inputs[0]); q.inputs[1].default_value = kk; t.links.new(q.outputs[0], r)
            c = b.inputs['Base Color']
            if c.links: q = t.nodes.new('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = 'MULTIPLY'; q.inputs[0].default_value = 1.; t.links.new(c.links[0].from_socket, q.inputs[6]); q.inputs[7].default_value = (tone, tone, tone * 1.02, 1); t.links.new(q.outputs[2], c)

# ---------------------------------------------------------------- the crew
class Fig:
    """One of the crew: a clip at a frame, then a hand on top of it. Angles are in the figure's own frame."""
    def __init__(s, who, at=(0, 0, 0), yaw=0., par=None):
        s.who = who; s.root = empty(par); s.at = at; s.yaw = yaw; s.arm = bpy.data.objects[f'{who}/{who}_rig'].copy(); link(s.arm); s.base = bpy.data.objects[f'{who}/{who}_rig'].matrix_world.copy(); s.arm.parent = s.root; s.arm.matrix_parent_inverse = Matrix(); s.arm.matrix_basis = s.base; s.arm.animation_data_clear(); s.m = []
        for o in [o for o in bpy.data.objects if o.name.startswith(who + '/') and o.type == 'MESH' and o.name.count('/') == 1]:
            c = o.copy(); link(c); c.name = o.name + '/x'; c.parent = s.arm; c.matrix_parent_inverse = o.matrix_parent_inverse
            for md in c.modifiers:
                if md.type == 'ARMATURE': md.object = s.arm
            s.m.append(c)
        s.place(at, yaw)
    def place(s, at, yaw=None, rot=None): s.at = at; s.yaw = s.yaw if yaw is None else yaw; s.root.matrix_local = mat(at, rot or (0, s.yaw, 0)); return s
    def _clip(s, clip, f):
        a = bpy.data.actions[f'{s.who}|{clip}']; ad = s.arm.animation_data_create(); ad.action = a
        if hasattr(ad, 'action_slot') and a.slots: ad.action_slot = a.slots[0]
        bpy.context.scene.frame_set(int(f), subframe=f - int(f)); return {b.name: b.matrix_basis.copy() for b in s.arm.pose.bones}
    def pose(s, clip, f, clip2=None, f2=0, k=0., fingers=None):
        """clip at frame f; clip2 mixes in by k; fingers=(clip, frame) borrows only the hands' grip"""
        B = s._clip(clip, f)
        if clip2: Q = s._clip(clip2, f2); B = {b: m.lerp(Q[b], k) for b, m in B.items()}
        if fingers: Q = s._clip(*fingers); B.update({b: m for b, m in Q.items() if any(x in b for x in ('index', 'middle', 'ring', 'pinky', 'thumb'))})
        s.arm.animation_data_clear()
        for b, m in B.items(): s.arm.pose.bones[b].matrix_basis = m
        s.up(); return s
    def up(s): bpy.context.view_layer.update()
    def R(s): return (s.root.matrix_world.to_3x3()).normalized()
    def W(s, b): return s.arm.matrix_world @ s.arm.pose.bones[b].matrix
    def head(s, b): return s.W(b).translation.copy()
    def rot(s, b, q, move=None):
        """turn a bone by a world rotation about its own joint"""
        w = s.W(b); p = w.translation.copy(); M = Matrix.Translation(p + (move or Vector())) @ q.to_4x4() @ Matrix.Translation(-p); s.arm.pose.bones[b].matrix = s.arm.matrix_world.inverted() @ M @ w; s.up()
    def turn(s, **k):
        """turn(head=(x, y, z)): x forward and down, y to one side, z tipping"""
        for b, v in k.items(): r = s.frame(b); s.rot(b, r @ Matrix((C3 @ euler(*v) @ C3.T).tolist()) @ r.inverted())
        return s
    def shift(s, **k):
        for b, v in k.items(): s.rot(b, Matrix.Identity(3), s.frame(b) @ BL(v))
        return s
    def frame(s, b):
        """the figure's own frame; for the parts of a face, the head's, however the head lies"""
        r = s.R()
        if not any(x in b for x in ('lid', 'brow', 'mouth', 'jaw', 'eye')): return r
        rest = (s.arm.matrix_world.to_3x3() @ s.arm.data.bones['head'].matrix_local.to_3x3()).normalized(); return (s.W('head').to_3x3().normalized() @ rest.inverted() @ r).normalized()
    def face(s, jaw=0., brow=0., browa=0., lids=0., wide=0., smile=0., look=None):
        """brow in up/down, browa > 0 worried; lids 0..1 shut; wide pulls them open"""
        if smile:      # the clip's own smile goes first
            for i in 'LR': s.arm.pose.bones['mouth_' + i].matrix_basis = Matrix()
            s.up()
        if jaw: s.turn(jaw=(jaw, 0, 0))
        for i, d in (('L', 1), ('R', -1)):
            s.shift(**{'brow_' + i: (0, .022 * brow, 0), 'mouth_' + i: (0, .016 * smile, 0)}); s.turn(**{'brow_' + i: (0, 0, d * browa * SIDE), 'lid_up_' + i: (lids * 62 - wide * 14, 0, 0), 'lid_lo_' + i: (-lids * 22 + wide * 8, 0, 0)})
        return s
    def look(s, p, neck=.35, head=.55, lim=70):
        """turn neck, head and eyes to a point in the world"""
        q = Vector(p) if isinstance(p, Vector) else BL(p); r = s.R()
        for b, k in (('neck', neck), ('head', head / (1 - neck + 1e-6)), ('eye_L', 1), ('eye_R', 1)):
            d = (q - (s.head('eye_L') + s.head('eye_R')) / 2).normalized(); f = s.fwd(b, r); a = f.rotation_difference(d); an = min(a.angle, math.radians(lim if b[0] != 'e' else 24)); s.rot(b, Quaternion(a.axis, an * min(k, 1)).to_matrix())
        return s
    def fwd(s, b, r):
        w = s.W(b).to_3x3().normalized(); rest = (s.arm.matrix_world.to_3x3() @ s.arm.data.bones[b].matrix_local.to_3x3()).normalized(); return (w @ rest.inverted() @ r @ BL((0, 0, 1))).normalized()
    def reach(s, side, p, pole=(0, -1, -.4), hand=None):
        """arm to a point: two bones, elbow towards pole (figure's frame). hand=(x, y, z) turns the hand after"""
        q = Vector(p) if isinstance(p, Vector) else BL(p); u, f, h = ('%s_%s' % (n, side) for n in ('upper_arm', 'forearm', 'hand')); a, e, w = s.head(u), s.head(f), s.head(h); l1, l2 = (e - a).length, (w - e).length; v = q - a; D = min(v.length, (l1 + l2) * .995); ax = v.normalized(); po = s.R() @ BL(pole); po = (po - ax * po.dot(ax)).normalized(); c = np.clip((l1 * l1 + D * D - l2 * l2) / (2 * l1 * D), -1, 1); m = a + (ax * c + po * math.sqrt(1 - c * c)) * l1
        s.rot(u, (e - a).rotation_difference(m - a).to_matrix()); s.rot(f, (s.head(h) - s.head(f)).rotation_difference(a + ax * D - s.head(f)).to_matrix())
        if hand: s.turn(**{h: hand})
        return s
    def leg(s, side, p, pole=(0, .3, 1), foot=None):
        q = Vector(p) if isinstance(p, Vector) else BL(p); names = [n + '_' + side for n in ('thigh', 'shin', 'foot')]; a, e, w = map(s.head, names); l1, l2 = (e - a).length, (w - e).length; v = q - a; D = min(v.length, (l1 + l2) * .995); ax = v.normalized(); po = s.R() @ BL(pole); po = (po - ax * po.dot(ax)).normalized(); c = np.clip((l1 * l1 + D * D - l2 * l2) / (2 * l1 * D), -1, 1); m = a + (ax * c + po * math.sqrt(1 - c * c)) * l1
        s.rot(names[0], (e - a).rotation_difference(m - a).to_matrix()); s.rot(names[1], (s.head(names[2]) - s.head(names[1])).rotation_difference(a + ax * D - s.head(names[1])).to_matrix())
        if foot: s.turn(**{names[2]: foot})
        return s
    def hold(s, name, bone, off=(0, 0, 0), rot=(0, 0, 0), k=1.):
        """a prop in the hand; off and rot in the figure's frame"""
        e = put(name); r = s.R(); M = mat((0, 0, 0), rot, k); e.matrix_world = Matrix.Translation(s.head(bone) + r @ BL(off)) @ r.to_4x4() @ M; return e
SIDE = 1

# ---------------------------------------------------------------- weather
def sky(base=.02, flash=0., at=(0, .3, 1), wide=5., low='#0b1218', high='#05080c', lit='#a9c4da', seed=0., scale=1.):
    """a lid of cloud; a flash lights it from inside around one direction"""
    w = bpy.data.worlds.new('storm'); bpy.context.scene.world = w; w.use_nodes = True; n = N(w); d = n.n('ShaderNodeTexCoord').outputs['Generated']; z = n.n('ShaderNodeSeparateXYZ', {0: d}).outputs[2]
    v = n.n('ShaderNodeVectorMath', {0: d, 1: n.n('ShaderNodeCombineXYZ', {0: 1., 1: 1., 2: 2.2}).outputs[0]}, operation='MULTIPLY').outputs[0]; c = n.noise(v, (2.3 * scale,) * 3, 7, .55, (seed, 3, 1)); f = n.noise(v, (6.5 * scale, 6.5 * scale, 11 * scale), 5, .6, (seed, 1, 7)); c = n.add(n.mul(c, .72), n.mul(f, .28)); cl = n.step(c, .40, .70)
    g = n.n('ShaderNodeVectorMath', {0: d, 1: tuple(BL(at).normalized())}, operation='DOT_PRODUCT').outputs['Value']; g = n.m('POWER', n.m('MAXIMUM', g, 0.), wide * 2.2)
    dark = n.mix(n.step(z, -.05, .5), lin(low), lin(high)); col = n.mix(n.mul(cl, .8), dark, lin('#1a252e')); L = n.mul(n.mul(g, n.add(.05, n.mul(cl, 1.1))), flash * .5); out = n.mix(1., n.mix(1., (0, 0, 0, 1), col, 'ADD'), n.mix(1., lin(lit), n.n('ShaderNodeCombineColor', {0: L, 1: L, 2: L}).outputs[0], 'MULTIPLY'), 'ADD')
    m = [x for x in w.node_tree.nodes if x.type == 'MIX']; [setattr(x, 'clamp_result', False) for x in m]
    n.n('ShaderNodeOutputWorld', {0: n.n('ShaderNodeBackground', {0: out, 1: 1.}).outputs[0]}); s = n; return w
def swell(x, z, t=0., k=1.):
    """a steep sea: long rollers with sharpened backs, crossed by shorter ones"""
    h = 0.
    for a, L, c, s, sp, p in ((1.15, 27., .35, .94, 5.2, .3), (.62, 13.5, -.55, .84, 4.1, 1.9), (.30, 7.3, .9, .42, 3.1, .7), (.15, 4.1, -.2, -.98, 2.4, 2.2), (.07, 2.2, .7, -.7, 1.8, 4.)):
        q = 2 * np.pi * ((x * c + z * s) - sp * t) / L + p + .5 * np.sin(x * .07 * c + z * .05 + p); h = h + a * (2 * (1 - abs(np.sin(q / 2))) ** 1.25 - .9)
    return h * k
def sea(level=-2.7, t=0., k=1., mid=(0, 0), extra=None, size=260., n=460, hull=True, col='#0a1c24', foam=1., gather=2.1, par=None):
    r = np.linspace(-1, 1, n); r = np.sign(r) * abs(r) ** gather * size; x, z = np.meshgrid(r + mid[0], r + mid[1]); y = swell(x, z, t, k); y0 = y.copy()
    lit = np.zeros_like(y); fx = 0.; xx = x
    if extra: y = extra(x, z, y)
    if type(y) is tuple: xx, y, lit, fx = y
    gz, gx = np.gradient(y, z[:, 0], x[0]); st = np.hypot(gx, gz); f = smooth(y - (0 if not extra else .3 * (y - y0)), .45 * k, 1.6 * k) * .8 + smooth(st, .55, 1.3) * .5
    if hull: half = np.interp(z, [-18, -14, 6, 11, 14.5], [2.6, 3.5, 3.6, 2.2, .1]); ins = (abs(x) < half) & (z > -17.6) & (z < 14.3); y = np.where(ins, np.minimum(y, -3.2 - level), y); ed = np.exp(-np.maximum(abs(x) - half, 0) * 1.1) * ((z > -19) & (z < 16)); f = f + ed * .9
    f = f + fx; P = np.stack([xx, y + level, z], -1).reshape(-1, 3); i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1].ravel(); m = water(col, foam); o = mesh('sea', P, np.stack([i, i + 1, i + n + 1, i + n], 1), m, par); a = o.data.attributes.new('foam', 'FLOAT', 'POINT'); a.data.foreach_set('value', f.ravel().astype(np.float32)); a = o.data.attributes.new('lit', 'FLOAT', 'POINT'); a.data.foreach_set('value', lit.ravel().astype(np.float32)); return o
def water(col, foam=1., calm=False):
    m = bpy.data.materials.new('water'); m.use_nodes = True; n = N(m); p = n.n('ShaderNodeNewGeometry').outputs[0]; a = n.n('ShaderNodeAttribute', attribute_name='foam').outputs['Fac']
    w = n.n('ShaderNodeVectorMath', {0: p, 1: n.n('ShaderNodeVectorMath', {0: n.n('ShaderNodeTexNoise', {'Vector': p, 'Scale': .35, 'Detail': 2.}).outputs['Color'], 3: 2.6}, operation='SCALE').outputs[0]}, operation='ADD').outputs[0]
    lace = n.m('ABSOLUTE', n.m('SUBTRACT', n.noise(w, (.85, .85, .85), 5, .62), .5)); lace = n.m('SUBTRACT', 1., n.step(lace, .0, .075)); fine = n.noise(p, (5, 5, 5), 4, .6); big = n.noise(p, (.22, .22, .22), 2)
    f = n.m('MULTIPLY', n.step(n.add(n.add(a, n.mul(n.m('SUBTRACT', big, .5), .9)), n.mul(n.m('SUBTRACT', fine, .5), .7)), .35, 1.15), foam); f = n.m('MAXIMUM', n.mul(f, .85), n.mul(n.mul(lace, n.step(n.add(a, n.mul(big, .8)), .25, .8)), .55 * foam), clamp=True)
    c = n.mix(f, lin(col), lin('#b9c8cf')); b = n.n('ShaderNodeBsdfPrincipled', {'Base Color': c, 'Roughness': n.add(.09, n.mul(f, .65)), 'IOR': 1.33, 'Emission Color': n.mix(f, lin('#1f6a78'), lin('#a8c6d0')), 'Emission Strength': n.n('ShaderNodeAttribute', attribute_name='lit').outputs['Fac'], 'Normal': n.n('ShaderNodeBump', {'Height': n.add(n.noise(p, (1.6, 1.6, 1.6), 5, .6), n.mul(f, .25)), 'Distance': .04 if calm else .28}).outputs[0]}); n.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); return m
def bolt(a, b, seed=1, r=.05, glow=60., forks=3, wob=.13, par=None):
    """lightning from a to b with forks"""
    R = np.random.default_rng(seed); m = plain('bolt', '#dcebff', glow=glow)
    def path(a, b, n, wb):
        P = [np.array(a, float), np.array(b, float)]
        for i in range(n): Q = [P[0]]; [Q.extend([(p + q) / 2 + R.normal(size=3) * np.linalg.norm(q - p) * wb, q]) for p, q in zip(P, P[1:])]; P = Q
        return np.array(P)
    def tube(P, r0, r1):
        k = 5; T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; u = np.cross(T, (0, 0, 1.)); u /= np.linalg.norm(u, axis=1)[:, None] + 1e-9; v = np.cross(T, u); an = np.linspace(0, 2 * np.pi, k, endpoint=False); rr = np.linspace(r0, r1, len(P))[:, None, None]; V = P[:, None] + rr * (np.cos(an)[None, :, None] * u[:, None] + np.sin(an)[None, :, None] * v[:, None]); F = [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(P) - 1) for j in range(k)]; o = mesh('bolt', V.reshape(-1, 3), F, m, par); o.visible_shadow = False
    P = path(a, b, 6, wob); tube(P, r, r * .7); L = np.linalg.norm(P[-1] - P[0])
    for i in range(forks): q = P[int(R.uniform(.15, .75) * len(P))]; d = (P[-1] - P[0]) / L + R.normal(size=3) * .55; tube(path(q, q + d * L * R.uniform(.15, .38), 5, wob), r * .45, r * .06)
def rain(cam, n=2600, slant=(.20, 0), near=.7, far=26., seed=3, glow=.30, col='#aebfcc', length=1., t=0., thick=1., fov=1.):
    """streaks in the camera's own space, so that every depth has its share"""
    R = np.random.default_rng(seed); S = cam.data; hw = S.sensor_width / 2 / S.lens * fov; d = near * (far / near) ** R.uniform(size=n); x = R.uniform(-1.25, 1.25, n) * hw * d; y = R.uniform(-1.4, 1.4, n) * hw * .56 * d; L = R.uniform(.22, .5, n) * length; dv = np.array([slant[0], -1, slant[1]]); w = (.0011 + .00042 * d) * thick * R.uniform(.6, 1.4, n); y = (y - 14 * t + 1.4 * hw * d) % (2.8 * hw * d) - 1.4 * hw * d
    a = np.stack([x, y, -d], -1); b = a + dv * L[:, None]; o = np.stack([w, w * 0, w * 0], -1); P = np.stack([a - o * .2, a + o * .2, b + o, b - o], 1).reshape(-1, 3); m = plain('rain', col, glow=glow * .62, alpha=.30); q = mesh('rain', P, np.arange(4 * n).reshape(-1, 4), m, cam, False, True); q.visible_shadow = q.visible_diffuse = q.visible_glossy = False; return q
def water_drop():
    m = bpy.data.materials.new('drop'); m.use_nodes = True; n = N(m); f = n.n('ShaderNodeLayerWeight', {0: .35}).outputs['Facing']; n.n('ShaderNodeOutputMaterial', {0: n.n('ShaderNodeMixShader', {0: n.add(.16, n.mul(f, .6)), 1: n.n('ShaderNodeBsdfTransparent').outputs[0], 2: n.n('ShaderNodeBsdfPrincipled', {'Base Color': lin('#dfeaf0'), 'Roughness': .12, 'Specular IOR Level': 1.}).outputs[0]}).outputs[0]}); return m
def spray(at, n=300, r=1., up=2., seed=5, size=.012, par=None, dir=(0, 0, 0), glow=0.):
    """drops thrown from a point, frozen"""
    n = int(n * 3.2); R = np.random.default_rng(seed); v = R.normal(size=(n, 3)) * r * np.array([1, .35, 1]); v[:, 1] += up * R.uniform(0, 1, n) ** 1.6; k = R.uniform(.2, 1, n)[:, None]; P = np.array(at) + v * k + np.array(dir) * k; s = size * .36 * R.lognormal(0, .55, n); import bmesh; b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=1, radius=1); base = np.array([q.co[:] for q in b.verts]); f = np.array([[q.index for q in g.verts] for g in b.faces]); b.free(); d = v / (np.linalg.norm(v, axis=1)[:, None] + 1e-6); V = base[None] * s[:, None, None]; V = (P[:, None] + V + d[:, None] * (V * d[:, None]).sum(-1, keepdims=True) * 1.6).reshape(-1, 3)      # stretched along their flight
    k = len(base); m = bpy.data.materials.get('drop') or water_drop(); return mesh('spray', V, (f[None] + k * np.arange(n)[:, None, None]).reshape(-1, 3), m, par)
def puffs(P, size, col='#9fb0bb', alpha=.35, seed=1, cam=None, glow=.0, par=None):
    """soft clouds of spray, smoke or dust: cards that face the camera"""
    R = np.random.default_rng(seed); m = bpy.data.materials.new('puff'); m.use_nodes = True; n = N(m); uv = n.n('ShaderNodeUVMap').outputs[0]; c = n.n('ShaderNodeVectorMath', {0: uv, 1: (.5, .5, 0)}, operation='DISTANCE').outputs['Value']; p = n.n('ShaderNodeNewGeometry').outputs[0]; q = max(np.mean(size), .02); f = n.mul(n.step(c, .5, .05), n.step(n.noise(p, (1.8 / q,) * 3, 5, .62), .38, .68)); s = n.n('ShaderNodeEmission', {0: lin(col), 1: glow}).outputs[0] if glow else n.n('ShaderNodeBsdfTranslucent', {0: lin(col)}).outputs[0]
    if not glow: s = n.n('ShaderNodeMixShader', {0: .5, 1: s, 2: n.n('ShaderNodeBsdfDiffuse', {0: lin(col)}).outputs[0]}).outputs[0]
    n.n('ShaderNodeOutputMaterial', {0: n.n('ShaderNodeMixShader', {0: n.mul(f, alpha), 1: n.n('ShaderNodeBsdfTransparent').outputs[0], 2: s}).outputs[0]}); P = np.asarray(P, float); P = P @ C3.T; M = cam.matrix_world.to_3x3(); u, v = np.array(M.col[0]), np.array(M.col[1]); sz = np.broadcast_to(size, len(P)) * R.uniform(.7, 1.3, len(P)); an = R.uniform(0, 6.28, len(P)); V = []
    for q_, s_, a in zip(P, sz, an): uu, vv = np.cos(a) * u + np.sin(a) * v, -np.sin(a) * u + np.cos(a) * v; V += [q_ - uu * s_ - vv * s_, q_ + uu * s_ - vv * s_, q_ + uu * s_ + vv * s_, q_ - uu * s_ + vv * s_]
    o = mesh('puff', V, np.arange(len(V)).reshape(-1, 4), m, par, False, True); l = o.data.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', np.tile([0, 0, 1, 0, 1, 1, 0, 1], len(P)).astype(np.float32)); o.visible_shadow = False; return o

# ---------------------------------------------------------------- the camera and the printed frame
def camera(par=None): c = bpy.data.cameras.new('cam'); c.sensor_fit = 'HORIZONTAL'; c.sensor_width = 52.; c.clip_start = .02; c.clip_end = 2500; o = link(bpy.data.objects.new('cam', c), par); bpy.context.scene.camera = o; return o
def aim(o, eye, to, mm=50., roll=0., focus=None, f=2.8):
    """mm on a 52 mm wide negative; focus is a point or a distance; f is the stop"""
    o.location = BL(eye); q = (BL(to) - BL(eye)).to_track_quat('-Z', 'Y'); o.rotation_euler = (q @ Quaternion((0, 0, 1), math.radians(roll))).to_euler(); c = o.data; c.lens = mm; c.dof.use_dof = focus is not None
    if focus is not None: c.dof.focus_distance = focus if np.isscalar(focus) else (BL(focus) - BL(eye)).length; c.dof.aperture_fstop = f; c.dof.aperture_blades = 0
    bpy.context.view_layer.update(); return o
def printer(exp=0., mist=None, glow=.35, sat=.82, look='AgX - Medium High Contrast'):
    """mist=(start, end, colour, amount): rain haze with distance. glow: how far the lights bleed in the lens"""
    S = bpy.context.scene; S.view_settings.view_transform = 'AgX'; S.view_settings.look = look; S.view_settings.exposure = exp; S.use_nodes = True; t = S.node_tree; t.nodes.clear(); a = t.nodes.new('CompositorNodeRLayers'); x = a.outputs['Image']; A = lambda k, **p: [q := t.nodes.new(k), [setattr(q, i, v) for i, v in p.items()]][0]
    if mist:
        S.view_layers[0].use_pass_mist = True; M = S.world.mist_settings; M.start, M.depth, M.falloff = mist[0], mist[1] - mist[0], 'LINEAR'; k = A('CompositorNodeMath', operation='MULTIPLY'); t.links.new(a.outputs['Mist'], k.inputs[0]); k.inputs[1].default_value = mist[3]; q = A('CompositorNodeMixRGB'); t.links.new(k.outputs[0], q.inputs[0]); t.links.new(x, q.inputs[1]); q.inputs[2].default_value = lin(mist[2]); x = q.outputs[0]
    g = A('CompositorNodeGlare', glare_type='BLOOM', quality='HIGH'); t.links.new(x, g.inputs[0]); [setattr(g.inputs[i], 'default_value', v) for i, v in (('Threshold', 1.2), ('Strength', glow), ('Size', .55)) if i in g.inputs]; x = g.outputs[0]
    h = A('CompositorNodeHueSat'); t.links.new(x, h.inputs['Image']); h.inputs['Saturation'].default_value = sat; c = A('CompositorNodeComposite'); t.links.new(h.outputs[0], c.inputs[0])
def render(path, k=1., spp=64, noise=.03):
    S = bpy.context.scene; S.render.engine = 'CYCLES'; C = S.cycles; C.device = 'CPU'; S.render.threads_mode = 'FIXED'; S.render.threads = 4; C.samples = spp; C.use_adaptive_sampling = True; C.adaptive_threshold = noise; C.adaptive_min_samples = min(16, spp); C.use_denoising = True; C.denoiser = 'OPENIMAGEDENOISE'; C.denoising_input_passes = 'RGB_ALBEDO_NORMAL'; C.max_bounces = 5; C.diffuse_bounces = 2; C.glossy_bounces = 2; C.transmission_bounces = 2; C.transparent_max_bounces = 24; C.sample_clamp_indirect = 3; C.sample_clamp_direct = 30; C.caustics_reflective = C.caustics_refractive = False; S.render.use_persistent_data = True
    S.render.resolution_x, S.render.resolution_y, S.render.resolution_percentage = int(W * k), int(H_ * k) // 2 * 2, 100; S.render.filepath = path; S.render.image_settings.file_format = 'PNG'; import time; a = time.time(); bpy.ops.render.render(write_still=True); print('RENDER', os.path.basename(path), '%dx%d' % (S.render.resolution_x, S.render.resolution_y), 'spp', spp, '%.1f s' % (time.time() - a), flush=True)
if __name__ == '__main__': stock()
