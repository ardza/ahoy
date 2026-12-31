"""The moving trailer, one function per shot.  python film.py out_dir size samples 01,02,... [grey] [frames 0:120:10]
Each builds its scene once and returns at(t), t in seconds from the cut; what flies, falls or flows is made again for every frame."""
from moving import *
import moving
from wreck import Wreck, beam
from shots import bare, morning, open_bow
rng = np.random.default_rng
EV = {}      # moments that the sound and the cut need, in frames of the shot
def set_ship(root, T, z=0., x=0., k=1.): root.matrix_local = mat((0, heave(T) * k, 0), (x + pitch(T) * k, 0, z + roll(T) * k)); bpy.context.view_layer.update()
def carried(T, a=1.): return a * np.array([.010 * math.sin(1.3 * T) + .004 * math.sin(3.1 * T + 1), .012 * math.sin(1.7 * T + 2) + .003 * math.sin(4.3 * T), 0])
def camroll(T, k=.25): return -k * roll(T - .25)
def jolt(t, a, f=11., d=6.): return np.zeros(3) if t <= 0 else a * math.exp(-d * t) * np.array([math.sin(f * 6.28 * t * .9 + 1), math.sin(f * 6.28 * t), .4 * math.sin(f * 7 * t + 2)])
def fbm(x, z, f, n=4, s=0.): return sum(np.sin(x * f * 2 ** i * .83 + 1.7 * np.sin(z * f * 2 ** i * .61 + s + i) + s) * np.sin(z * f * 2 ** i + 1.3 * np.sin(x * f * 2 ** i * .7 + 2 * s + i * 1.9)) / 2 ** i for i in range(n))
class Bundle:
    """many tubes, one mesh"""
    def __init__(s): s.V, s.F, s.n = [], [], 0
    def tube(s, P, r, k=6):
        P = np.asarray(P, float); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9; u = np.cross(T, (.13, .2, .97)); u /= np.linalg.norm(u, axis=1)[:, None] + 1e-9; v = np.cross(T, u); an = np.linspace(0, 2 * np.pi, k, endpoint=False); r = np.broadcast_to(r, len(P))[:, None, None]; s.V.append((P[:, None] + r * (np.cos(an)[None, :, None] * u[:, None] + np.sin(an)[None, :, None] * v[:, None])).reshape(-1, 3)); i, j = np.meshgrid(np.arange(len(P) - 1), np.arange(k), indexing='ij'); s.F.append(np.stack([i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j], -1).reshape(-1, 4) + s.n); s.n += len(P) * k; return s
    def done(s, film, m, par): return film.dyn(quads('tubes', np.concatenate(s.V), np.concatenate(s.F), m, par))
class Bolt:
    """a stroke that is there only as long as it burns"""
    def __init__(s, film, a, b, seed, r, par=None, glow=80, lamp=0., n=3):
        q = set(bpy.data.objects); m = plain('bolt%d' % seed, '#dcebff', glow=glow); keep = stage.plain; stage.plain = lambda *x, **k: m; bolt(a, b, seed, r, glow, 5, .11, par); stage.plain = keep; s.o = [o for o in bpy.data.objects if o not in q]; s.e = [x for x in m.node_tree.nodes if x.type == 'EMISSION'][0]; s.glow = glow; s.l = [light('POINT', tuple(np.array(a) + (np.array(b) - a) * u), lamp / n, (.72, .85, 1), 1.2, par=par) for u in np.linspace(.35, .97, n)] if lamp else []; s.lamp = lamp / n
    def at(s, v):
        s.e.inputs[1].default_value = s.glow * v
        for o in s.o: o.hide_render = v < .04
        for l in s.l: l.data.energy = s.lamp * v; l.hide_render = v < .005
class Cloth:
    """the torn sail on its yard: hangs by its own weight, streams when the yard moves"""
    def __init__(s, par, **k): s.o = sail(par, **k); s.c = sail.cloth
    def at(s, T, drop=7., blow=1., hang=0., stream=.55, wild=1.):
        """hang: how far the cloth has swung out from the mast, degrees; stream: the size of the waves that run down it"""
        u, v, split, a, b = s.c; ph = split * 1.7; loose = np.clip(v - .1, 0, 1); P = a + (b - a) * u[..., None]; fl = np.sin(5.2 * v - 9 * T * wild + ph) * loose * stream + np.sin(11 * v - 14 * T * wild + 2 * ph) * loose ** 2 * stream * .4; belly = blow * np.sin(np.pi * np.clip(v * .62, 0, 1)) * (1 - .55 * (2 * u - 1) ** 2)
        y, z = -drop * v, belly + fl + .10 * np.sin(u * 56) * (1 - v) ** 3; h = np.radians(hang) * np.clip(.35 + v, 0, 1); P = P + np.stack([.35 * np.sin(ph * 1.3 + T) * loose + .12 * np.sin(9 * v + ph - 3 * T), y * np.cos(h) + z * np.sin(h) * .3, -y * np.sin(h) + z * np.cos(h)], -1); s.o.data.vertices.foreach_set('co', (P.reshape(-1, 3) @ C3.T).astype(np.float32).ravel()); s.o.data.update()

# ================================================================ the shots
def s01(film):
    """Black, creaking. The captain asleep on the chart, the lantern swinging over him."""
    fl = Flash((3.05, 1.), floor=.10).sky((-.35, .22, -1), 4, gain=3.); root = empty(); ship(root, lamps=0, door=0); lamp = empty(root); put('prop_lantern', (0, -.36, 0), par=lamp); light('POINT', (0, -.62, 0), 45, (1, .47, .15), .05, par=lamp); light('POINT', (.86, 1.06, -14.55), 1.2, (1, .5, .2), .03, par=root); fl.lamp(light('AREA', (-1.0, 2.0, -18.5), 60, (.62, .78, 1), .7, (0, 1., -15), root)); cam = camera(root); f = Fig('captain', (.02, -.13, -15.33), 0, root); EV['01'] = dict(picture=22, flash=73); printer(1.0, None, .4)
    def at(t):
        T = film.T0 + t; set_ship(root, T); fl.at(t); lamp.matrix_local = mat((-.42, 1.98, -14.15), (3 * math.sin(3.1 * T), 0, lampswing(T))); br = math.sin(2 * np.pi * t / 3.6 - .8);
        f.pose('idle', 0); bare(f); f.turn(spine=(24 - .7 * br, 0, 0), chest=(28 - 1.6 * br, 0, -.25 * roll(T - .3)), neck=(-14 + 1.2 * br, 0, 0), head=(-46 + .9 * br, 14, 58)); f.shift(hips=(0, -.02, 0)); f.face(lids=1, jaw=9 + 2 * br, brow=.2); f.reach('L', local(root, (.40, .90, -14.92)), (1, -.2, .2), (60, -40, 0)); f.reach('R', local(root, (-.36, .90, -14.86)), (-1, -.2, .2), (60, 50, 0)); aim(cam, np.array([.30 - .02 * t, 1.16, -12.70 - .035 * t]) + carried(T, .4), (-.04, 1.10, -15.2), 56, camroll(T), (0.02, 1.02, -15.02), 2.0)
    return at
def s02(film):
    """The ship, tiny, side on, under a wave as high as a church. Lightning lights the water from behind."""
    fl = Flash((.55, 1.), (2.65, .9), floor=.045).sky((1, .30, .10), 1.6, gain=9., seed=2); root = empty(); ship(root, lamps=4.); cam = camera(); fl.lamp(light('SUN', (60, 40, 14), 4.5, (.70, .83, 1), .05), .06); fl.lamp(light('SUN', (-70, 40, -90), 1.0, (.6, .75, 1), .3), .40); EV['02'] = dict(flash=[13, 64], **{'break': 80}); printer(.75, (120, 600, '#1c2a35', .55), .5); R = rng(3); zz = R.uniform(-110, 95, 420); born = R.uniform(-2.2, 4., 420); zd = R.uniform(-95, 80, 5200); bd = R.uniform(-1.8, 4., 5200); ud = R.normal(size=(5200, 3)); QX = np.linspace(-150, 150, 3000); QA = np.zeros(3000); QP = np.full(3000, .4)
    for c_, w_, a_, p_ in zip(np.cumsum(R.gamma(1.1, 4.6, 64)) - 150, .25 * R.lognormal(.35, .75, 64), R.uniform(.25, 1.15, 64), R.uniform(.08, .72, 64)): g_ = a_ * np.exp(-((QX - c_) / w_) ** 2); QP = np.where(g_ > QA, p_, QP); QA = np.maximum(QA, g_)      # runs of foam, no two alike, some short and some down to the foot
    def crest(z, t): g = ease(t, 0, 4.); return 52 - 6.2 * t + 10 * np.sin(z * .017 + .9) + .5 * np.sin(z * .10 + .7 * t), (30 + 7 * g) * (.72 + .34 * np.exp(-((z + 14) / 62) ** 2)) * (1 + .030 * np.sin(z * .062 + .5 * t) + .010 * np.sin(z * .15 + 1 - .6 * t)), 6 + 7 * into(t, .3, 4.2, 1.6)
    def wave(x, z, y, T):
        t = T - film.T0; c, A, over = crest(z, t); d = x - c; p = np.where(d < 0, np.exp(-(np.maximum(-d, 0) / 21) ** 1.05), np.exp(-(np.maximum(d, 0) / 34) ** 2)); u = smooth(p, .55, 1.) * (d < 6); h = y * (1 - .6 * p) + A * p; top = smooth(p, .72, .98) * (d < 24); br = fbm(x * .6, z, .09, 2, .5 * t + 2)      # one long lip, thicker here and thinner there
        h = h + top * .55 * br; q = z + 3.5 * np.sin(z * .06 + .3) + .10 * h; streak = np.interp(q, QX, QA) * smooth(p, np.interp(q, QX, QP), np.interp(q, QX, QP) + .25) * (.8 + .35 * np.sin(.5 * h + 3 * np.sin(z * .21) - 2.2 * t)); veil = smooth(p, .80, .97) * (d < 5) * (.5 + .3 * br); wob = 1 + .16 * np.sin(z * .075 + 2) + .08 * np.sin(z * .19 + .6 * t)
        return x - over * wob * u ** 2.2, h - (1.2 + 1.8 * ease(t, 2, 4)) * smooth(p, .55, 1.) ** 4, s02.v * smooth(p, .10, .85) * (d < 4) * (1 - .55 * top), 1.15 * smooth(p, .86, .99) * (d < 24) * (.85 + .25 * br) + .55 * veil + 1.05 * streak * (d < 2) - .36 - .5 * (d < -45)
    water_ = Sea(-2.7, .9, (6, -4), wave, 460, 760, True, foam=1.2, gather=1.7)
    def at(t):
        T = film.T0 + t; v = fl.at(t); s02.v = .05 + .11 * min(v, 1.2); g = ease(t, 0, 4); root.matrix_local = mat((0, 1.2 + 3.0 * g + .4 * math.sin(1.4 * T), 0), (-5 - 7 * g, 0, -8 - 9 * g)); aim(cam, (-178 + 1.2 * t, 7.5 + .3 * math.sin(.9 * t), -40), (6, 13.0 + .5 * g, -1), 88, 1.2 + .4 * math.sin(.8 * T), None)
        if not film.on: return
        water_.at(T); rain_at(film, cam, T, 3000, (.42, 0), 5, 140, glow=.10 + .10 * v, length=3., thick=.7)
        a = (t - born) % 4.6; c, A, over = crest(zz, t - a); P = np.stack([c - over * .8 + 3.5 * a, A - 3.4 + 3.4 * a - .7 * a * a, zz + 2.5 * a], -1); mist(film, cam, P, 1.1 + 2.4 * a, .42 * np.minimum(a / .3, 1) * np.maximum(1 - a / 3.2, 0) ** 1.3 * (a < 3.2), '#b4c8d4', .5, noise=2.6); e = [n for n in mistpaint('#b4c8d4', .5, 2.6).node_tree.nodes if n.type == 'EMISSION'][0]; e.inputs[1].default_value = .08 + .45 * min(v, 1)
        a = (t - bd) % 4.; c, A, over = crest(zd, t - a); w = np.array([-5, 2.2, 0]) + ud * [2.2, 1.8, 1.2]; P = np.stack([c - over * .95, A - 4.2, zd], -1) + w * a[:, None]; P[:, 1] -= 4.9 * a * a; V = w.copy(); V[:, 1] -= 9.8 * a; ok = a < 1.7; drops(film, P[ok], V[ok] * 2, .045 * np.exp(.55 * ud[ok, 0]))
    return at
def eyeball(m, name='iris'):
    """an eye that can be looked at from a hand's breadth: a round ball, fibres in the iris, a wet skin over it"""
    m = bpy.data.materials.new(name); m.use_nodes = True; n = N(m); p = n.n('ShaderNodeTexCoord').outputs['Object']; s = n.n('ShaderNodeSeparateXYZ', {0: p}); x, y, z = s.outputs[0], s.outputs[2], s.outputs[1]; r = n.m('SQRT', n.add(n.mul(x, x), n.mul(y, y))); an = n.m('ARCTAN2', y, x); sp = n.n('ShaderNodeCombineXYZ', {0: n.mul(n.m('COSINE', an), 9.), 1: n.mul(n.m('SINE', an), 9.), 2: n.mul(r, 2.2)}).outputs[0]; fib = n.noise(sp, (1.2, 1.2, 1.2), 5, .65); c = n.ramp(n.add(n.mul(fib, .8), n.mul(r, .25)), [(.30, lin('#0d3f3b')), (.47, lin('#1c8577')), (.62, lin('#35bfab')), (.75, lin('#9fe6d2'))]); c = n.mix(n.step(r, .36, .43), c, lin('#0b1d1c')); vein = n.m('ABSOLUTE', n.m('SUBTRACT', n.noise(p, (4, 4, 4), 5, .6), .5)); w = n.mix(n.mul(n.step(vein, .022, .0), n.step(r, .55, .95)), lin('#d8d2c6'), lin('#a8574a')); w = n.mix(n.step(r, .5, 1.), w, lin('#b9a596')); c = n.mix(n.step(r, .425, .45), c, w); pu = n.n('ShaderNodeValue'); pu.outputs[0].default_value = .19; k = n.m('SUBTRACT', r, pu.outputs[0]); c = n.mix(n.step(k, .0, .018), lin('#020202'), c)
    b = n.n('ShaderNodeBsdfPrincipled', {'Base Color': c, 'Roughness': .30, 'Coat Weight': 1., 'Coat Roughness': .012, 'Coat IOR': 1.45, 'Subsurface Weight': .06, 'Subsurface Scale': .01}); n.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); return m, pu.outputs[0]
def isle(v):
    """all that hangs together with a vertex, or enough of it to know that it is a lot"""
    I = {v}; st = [v]
    while st and len(I) < 40:
        for e in st.pop().link_edges:
            for w in e.verts:
                if w not in I: I.add(w); st.append(w)
    return I
def eyes(f):
    """takes the modelled eyes out of the figure's copy and gives it round ones. Returns set(), to be called after each pose"""
    m, pupil = eyeball(None); o = [x for x in f.m if any(g.name == 'eye_L' for g in x.vertex_groups)][0]; me = o.data.copy(); o.data = me; b = bmesh.new(); b.from_mesh(me); dl = b.verts.layers.deform.active; L = []
    for sd in 'LR':
        gi = o.vertex_groups['eye_' + sd].index; vs = [v for v in b.verts if v[dl].get(gi, 0) > .5]; P = np.array([v.co[:] for v in vs]); q = np.linalg.lstsq(np.c_[2 * P, np.ones(len(P))], (P ** 2).sum(1), rcond=None)[0]; c = q[:3]; h = np.full(3, math.sqrt(q[3] + c @ c))      # the true ball, not its box: only then do the lids lie on it
        hd = o.vertex_groups['head'].index; glint = [v for v in b.verts if v[dl].get(hd, 0) > .5 and .995 < np.linalg.norm(np.array(v.co) - c) / h[0] < 1.04 and v.co.z > c[2] + .5 * h[0] and len(isle(v)) < 14]; bmesh.ops.delete(b, geom=vs + glint, context='VERTS'); L.append((sd, c, h))
    b.to_mesh(me); b.free(); out_ = []; rig = f.arm.data.bones; toarm = f.arm.matrix_world.inverted() @ o.matrix_world
    for sd, c, h in L:
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=96, v_segments=64, radius=1.); q = bpy.data.meshes.new('eye'); bm.to_mesh(q); bm.free(); q.materials.append(m); q.shade_smooth(); e = link(bpy.data.objects.new('eye_' + sd, q)); C = toarm @ Vector(c); H = toarm.to_3x3() @ Vector(h); e['c'] = C; out_.append((e, 'eye_' + sd, Matrix.Translation(C), Vector([abs(v) for v in H]), rig['eye_' + sd].matrix_local.inverted()))
    def put_():
        for e, bn, C, H, inv in out_: M = f.arm.matrix_world @ f.arm.pose.bones[bn].matrix @ inv @ C; e.matrix_world = M @ s_axes(f, H)
    return put_, pupil
def s_axes(f, H):
    """the ball's own y looks out of the face; Blender's figure looks along -y in the world and its rig may lie turned"""
    r = f.arm.data.bones; rest = f.arm.matrix_world.to_3x3().normalized().inverted(); F = rest @ Vector((0, -1, 0)); U = rest @ Vector((0, 0, 1)); X = F.cross(U); R = Matrix((X, F, U)).transposed(); size = [abs(v.dot(Vector([abs(q) for q in H]))) if 0 else sum(abs(a) * b for a, b in zip(v, H)) for v in (X, F, U)]; return (R @ Matrix.Diagonal(size)).to_4x4()
def s03(film):
    """An eye opens. The lantern swings in it."""
    sky(0); root = empty(); ship(root, lamps=0, door=0); f = Fig('captain', (0, 0, -15.3), 0, root); f.pose('idle', 0); f.up(); cam = camera(root); e = f.head('eye_L'); e = np.array([-e.x, e.z, -e.y]); lamp = empty(root); L = light('POINT', (0, -1., 0), 5.4, (1, .50, .17), .035, par=lamp); light('AREA', (e[0] - 1.0, e[1] + .5, e[2] + .5), 3.4, (.55, .75, 1), .5, tuple(e), root); seye, pupil = eyes(f); printer(.3, None, .3); EV['03'] = dict(open=8)
    for o in f.m: s = o.modifiers.new('fine', 'SUBSURF'); s.levels = 0; s.render_levels = 1
    def at(t):
        T = film.T0 + t; q = t * FPS; root.matrix_local = mat(rot=(0, 0, roll(T) * .5)); bpy.context.view_layer.update(); lamp.matrix_local = mat((e[0] + .50, e[1] + 1.28, e[2] + .72), (0, 0, lampswing(T))); f.pose('idle', 0); op = out(q, 7.5, 10.5) * (1 + .12 * math.exp(-max(q - 10.5, 0) * .5) * (q > 10.5)); bl = max(0, 1 - abs(q - 34.) / 1.8); shut = max(1 - op, bl * .9); f.face(lids=0, wide=1.1 * op * (1 - bl), brow=-.25 + 1.0 * op, browa=8 * op); f.lids(shut); f.turn(head=(0, 0, 1.2 * math.sin(2 * T)))
        d = keys(q, (11, (0, 0)), (12.4, (9, -3)), (20, (9, -3)), (21.2, (-6, -8)), (31, (-5, -8))); 
        for i in 'LR': f.turn(**{'eye_' + i: (d[1], d[0], 0)})
        seye(); pupil.default_value = .235 - .075 * out(q, 9, 17) + .004 * math.sin(20 * t); aim(cam, (e[0] + .02, e[1] + .02, e[2] + 1.05 - .035 * t), (e[0] + .012, e[1] + .006, e[2] + .1), 150, -7 + camroll(T, .2), .895 + .03 - .035 * t, 4.)
    return at
def s04(film):
    """Everybody runs. The deck stands at an angle and the barrels have come loose."""
    fl = Flash((.03, 1.), (1.55, .8), floor=.34).sky((-.7, .35, -.6), 3, gain=2.6); root = empty(); ship(root, lamps=2.6); cam = camera(root); fl.lamp(light('SUN', (-9, 11, -16), 3.6, (.70, .83, 1), .03), .6); light('AREA', (-3.4, 3.6, .6), 170, (.5, .68, 1), 1.4, (-1.6, .6, -4.2), root); light('AREA', (-4.5, 3.4, 6.5), 130, (.62, .78, 1), .8, (-2, 1, 1), root); a, b, c = Fig('pip', par=root), Fig('oda', par=root), Fig('doc', par=root); cap = Fig('captain', par=root); ba = [put('prop_barrel', par=root) for _ in range(3)]; wet(); printer(.75, (4, 40, '#1a2833', .55), .45); p = .72; HIT = 34; EV['04'] = dict(steps=[round(x * 24) for x in falls(12, p, 3, 2.5)], barrel=HIT)
    def at(t):
        T = film.T0 + t; q = t * FPS; set_ship(root, T, 9, 3); fl.at(t)
        for f, who, n, v, x, z, ph in ((a, 'pip', 12, 5.5, -2.05, -5.6, 3), (b, 'oda', 14, 5.2, -1.30, -6.6, 9), (c, 'doc', 14, 3.3, -2.95, -2.0, 5)): zz = z + v * p * t; x += {'pip': 1.15 * (1 - ease(zz, -5.4, -3.2)) - .12, 'oda': .40 * (1 - ease(zz, -2.6, -.6)) - .22}.get(who, 0); f.place((x + .06 * math.sin(2.2 * t + ph), 0, zz), 5 * math.cos(2.2 * t + ph)); stride(f, 'run', n, t, p, ph); sway(f, T, .8); f.turn(spine=(5, 0, 6), head=(-6, 0, 0))
        a.fear(1.); b.face(brow=-.6); b.turn(head=(0, 18 * ease(t, 1.0, 1.3) * (1 - ease(t, 1.7, 2.)), 0)); c.fear(1.); c.turn(head=(0, -26 * ease(q, 26, 32), 0))
        cap.place((1.15, 0, -4.3 + .5 * t), -18).pose('idle', 1 + 24 * t); sway(cap, T, .8); cap.turn(spine=(6, 0, 0), chest=(0, 20 * math.sin(2.6 * t), 0)); cap.look(local(root, tuple(keys(t, (.2, (-4, 1, 3)), (.8, (-4, 2, 3)), (1.3, (3, 6, 2)), (2.4, (1, 8, 1))))), .4, .5); cap.fear(.9)
        u = q / HIT; x = 2.5 - 5.75 * min(u, 1) ** 1.7 if u < 1 else -3.25 + .5 * math.sin(min((q - HIT) / 16, 1) * np.pi) * .55 + .10 * ease(q, 50, 60); z = 4.25 - .35 * min(u, 1); ro = (2.5 - x) / .36 * 57.3; y = .37 + (.10 * abs(math.sin((q - HIT) * .35)) * math.exp(-(q - HIT) / 8) if u > 1 else .02 * abs(math.sin(9 * u))); ba[0].matrix_local = mat((x, y, z)) @ mat(rot=(0, 6 + 14 * ease(q, HIT, HIT + 14), 0)) @ mat(rot=(90, 0, 0)) @ mat(rot=(0, ro, 0)); ba[1].matrix_local = mat((2.4 - 1.2 * ease(t, .3, 2.6), .36, -1.4)) @ mat(rot=(90, 0, 0)) @ mat(rot=(0, 350 * ease(t, .3, 2.6), 0)); ba[2].matrix_local = mat((3.1, .36, 1.2), (90, 80 + 8 * math.sin(T), 0))
        aim(cam, np.array([-1.65, .36, 5.6]) + carried(T, 2) + jolt(t - HIT / 24, .02), (-2.0, 1.02, 0), 36, 4 + camroll(T), (-2.2, 1.0, max(-1.6 + 1.6 * t, -1.6)), 3.2)
        if not film.on: return
        rain_at(film, cam, T, 1700, (-.30, 0), 1.4, 16, glow=.30); burst(film, t - HIT / 24, (-3.4, .45, 4.0), 900, 1.5, 3.2, .007, 5, root, (1.0, .5, 0)); smoke(film, cam, t - HIT / 24, local_np(root, (-3.5, .5, 3.9)), 10, (.6, 1.2, 0), .6, (.15, .7), 1., .3)
        for f, n, v, x0, z0, ph, sd in ((a, 12, 5.5, -2.05, -5.6, 3, 4), (c, 14, 3.3, -2.95, -2.0, 5, 6)):
            for j, s in enumerate(falls(n, p, ph, 2.5)): 0 < t - s < .5 and burst(film, t - s, (x0, .03, z0 + v * p * s + .15), 150, .8, 1.3, .005, sd * 50 + j, root, (0, 0, 1.0))
    return at
def local_np(root, p): q = local(root, p); return np.array([-q.x, q.z, -q.y])
def s05(film):
    """The cabin door flies open. The captain, out of the warm and into it."""
    D = 6; fl = Flash((11 / 24, 1.), (36 / 24, .5), floor=.20).sky((.5, .4, 1), 2.5, gain=4., seed=3); root = empty(); ship(root, lamps=.28); [bpy.data.objects.remove(c) for c in bpy.data.objects if c.name.startswith('ship_door/') and c.name.endswith('/x')]; do = put('ship_door', par=root); cam = camera(root); fl.lamp(light('SUN', (8, 12, 10), 6.5, (.62, .79, 1), .03), .42); light('POINT', (.2, 1.7, -10.6), 34, (1, .50, .17), .25, par=root); light('AREA', (3.0, 2.6, -3.0), 230, (.45, .64, 1), 1.2, (.3, 1, -7), root); f = Fig('captain', par=root); wet(); printer(.42, (4, 40, '#1a2833', .5), .5); pc = .60; ph = 5.; EV['05'] = dict(door=D, steps=[x for x in (round(x * 24) for x in falls(12, pc, ph, 2.)) if x > D])
    def at(t):
        T = film.T0 + t; q = t * FPS; set_ship(root, T, 4, 1); fl.at(t); u = t - D / 24; do.matrix_local = mat((-.75, 0, -9.1), (0, -118 * out(q, D, D + 4, 2.) + 16 * math.exp(-5 * max(u - .16, 0)) * abs(math.sin(11 * max(u - .16, 0))) + (1.2 * math.sin(40 * t) if q < D else 0), 0)); z = -11.2 + 7. * pc * t; x = .05 + .95 * ease(z, -9.2, -5.2); f.place((x, 0, z), 14 * (1 - ease(z, -6.5, -4.5)) * ease(z, -9.6, -8.6)); stride(f, 'sprint', 12, t, pc, ph); sway(f, T, .7); sh = ease(q, 12, 17) * (1 - ease(q, 27, 34)); f.turn(spine=(9 - 12 * sh, 0, 0), chest=(0, 0, 0), head=(-4 + 10 * sh, -12 * sh, 0)); look = ease(q, 30, 40); f.look(local(root, (2.5 - 1.5 * look, 1.2 + 6.5 * look, z + 6)), .25 + .1 * look, .4 + .1 * look); f.fear(.9, 9); f.lids(.45 * sh)
        push = ease(q, -2, 5) * (1 - ease(q, 9, 13))
        if push > .01: f.reach('R', local(root, (x + .22, 1.05, z + .42)), (1, -.6, -.2))
        if sh > .01: f.reach('L', local(root, np.array([x, 0, z]) + [-.34 + .18 * sh, .8 + .52 * sh, .30]), (-1, -.5, 0), (-30 * sh, 0, 0))
        c = np.array([x * .6 + .75, .92, max(z, -9.4) + 3.3 - .5 * ease(t, 0, 2)]) + carried(T, 2.5) + jolt(u, .02, 10, 6); aim(cam, c, (x * .75 + .05, 1.18, z if q > D else -10.), 40, -4 + camroll(T), (x, 1.15, max(z, -9.1) + .15), 3.2)
        if not film.on: return
        rain_at(film, cam, T, 1700, (-.24, 0), 1.3, 16, glow=.24 + .1 * fl.value(t)); burst(film, u - .02, (.3, .05, -8.7), 300, 1.0, 1.2, .005, 5, root, (.4, 0, 1.2), 0.)
        for k, s in enumerate(falls(12, pc, ph, 2.)): z0 = -11.2 + 7 * pc * s; 0 < t - s < .5 and z0 > -9 and burst(film, t - s, (.05 + .95 * ease(z0, -9.2, -5.2), .03, z0 + .1), 160, .8, 1.4, .005, 90 + k, root, (0, 0, .8))
    return at
def s06(film):
    """From the water, far astern: the bolt finds the top of the mast."""
    fl = Flash((30 / 24, 1.), (61 / 24, .55), floor=.012).sky((.06, .24, 1), 9, gain=7., seed=5); root = empty(); ship(root, lamps=3.2); cam = camera(); fl.lamp(light('POINT', (0, 12.2, -3), 9000, (.72, .85, 1), .5, par=root)); fl.lamp(light('SUN', (4, 12, 40), 3.0, (.70, .83, 1), .03), .10); light('SUN', (-20, 30, -30), .10, (.6, .75, 1), .3); wet(); printer(.40, (30, 260, '#1b2832', .55), .7); EV['06'] = dict(strike=30, flash=61); tilt0 = (-6, -4)
    root.matrix_local = mat((0, heave(film.T0 + 1.25), 0), (tilt0[1] + pitch(film.T0 + 1.25), 0, tilt0[0] + roll(film.T0 + 1.25))); bpy.context.view_layer.update(); tipw = local_np(root, (0, 10.95, -3)); B = Bolt(film, (13, 70, 30), tuple(tipw), 11, .16, None, 90, 26000); B2 = Bolt(film, (-60, 90, 150), (-46, -2, 170), 21, .3, None, 70, 0); fly = plain('spark', '#ff8a3a', glow=30); sea_ = Sea(-2.7, 1.25, (0, -20), None, 360, 640, True, foam=1.2, gather=1.8); em = light('POINT', (0, 11., -3), 0, (1, .42, .12), .12, par=root)
    def at(t):
        T = film.T0 + t; q = t * FPS; set_ship(root, T, *tilt0); v = fl.at(t); B.at(v if q < 58 and v > .22 else 0); B2.at(v if q >= 58 and v > .12 else 0); u = t - 30 / 24; em.data.energy = 0 if u < 0 else 260 * math.exp(-u * .9) * (.8 + .2 * math.sin(23 * t)); aim(cam, (9.5, 1.4 + .8 * swellat(9.5, -56, T), -56 + .3 * t), (1.2, 8.1, -3), 56, -2.5 + 1.2 * math.sin(.9 * T), None)
        if not film.on: return
        sea_.at(T); rain_at(film, cam, T, 3600, (.30, 0), 1.5, 60, glow=.12 + .2 * min(v, 1), length=1.6, thick=.8)
        if u > 0:
            R = rng(9); n = 260; w = R.normal(size=(n, 3)) * [3.2, 2.6, 3.2] + [0, 2.5, 0]; P = tipw + (w * (1 - np.exp(-1.2 * u)) / 1.2); P[:, 1] -= 3.6 * u * u; life = R.uniform(.4, 1.7, n); ok = life > u; P = P[ok]; W = w[ok] * math.exp(-1.2 * u) - [0, 7.2 * u, 0]; r = .022 * (1 - u / life[ok])[:, None] + .005; side = np.cross(W, (0, 0, 1.)); side /= np.linalg.norm(side, axis=1)[:, None] + 1e-6; d = W / 40; film.dyn(quads('sparks', np.stack([P - side * r, P + side * r, P + d + side * r * .3, P + d - side * r * .3], 1), np.arange(4 * len(P)).reshape(-1, 4), fly, None, False)); smoke(film, cam, u, tipw, 40, (2.2, 1.0, .4), .5, (.35, 1.9), 2.4, .13, rate=20, col='#2c343a')
    return at
def swellat(x, z, T): return float(swell(np.array([float(x)]), np.array([float(z)]), T, 1.)[0])
class Crack:
    """The wood of the mast at a hand's breadth. It tears along its fibres: the lips are teeth, long ones, and the wood between them is pale and hairy"""
    def __init__(s, y0=-.9, y1=1.1, r=.33, nt=620, ny=1050, seed=6):
        s.y0, s.y1, s.r, s.ny = y0, y1, r, ny; u = np.linspace(-1, 1, nt); th = .05 + 1.72 * np.sign(u) * (.30 * abs(u) + .70 * abs(u) ** 2.4); y = np.linspace(y0, y1, ny); s.T, s.Y = np.meshgrid(th, y); s.s = (s.Y - y0) / (y1 - y0); R = rng(seed); yy = np.linspace(0, 1, ny)
        def line(p, amp, sd, ks=(2, 5, 11, 24)):
            q = rng(sd); g = np.zeros(ny)
            for k in ks: pts = q.uniform(-1, 1, k * 2 + 2); g += np.interp(yy, np.linspace(0, 1, len(pts)), pts) / k ** .8
            return (p + amp * g)[:, None]
        def teeth(sd, n):
            """a saw with uneven teeth: each side of the tear leaves long points and steps back"""
            q = rng(sd); e = np.sort(q.uniform(0, 1, n)); i = np.clip(np.searchsorted(e, yy) - 1, 0, n - 1); w = np.diff(np.r_[e, 1.02]); return (((yy - e[i]) / w[i]).clip(0, 1) * q.uniform(.3, 1.6, n)[i])[:, None]
        s.m0 = line(.05, .10, 3); s.C = [(s.m0, 0., 1., .040, .15), (line(-.13, .06, 5) + .5 * (s.m0 - .05), .05, .62, .015, .06), (line(.24, .05, 9), .16, .82, .013, .05), (s.m0 + line(-.05, .03, 12) - .25 * np.clip(s.s - .5, 0, 1), .5, 1.10, .006, .02), (s.m0 + line(.05, .03, 15) + .30 * np.clip(s.s - .7, 0, 1), .68, 1.16, .005, .02)]; s.teeth = [(teeth(20 + 2 * i, 34 + 10 * i), teeth(21 + 2 * i, 30 + 9 * i)) for i in range(5)]
        fx = np.interp(s.T, np.linspace(-2, 2, 900), rng(31).normal(size=900)); f2 = np.interp(s.T, np.linspace(-2, 2, 330), rng(33).normal(size=330)); s.fib = .6 * fx * (1 + .3 * np.sin(s.Y * 21 + 3 * f2)) + .7 * f2 * (1 + .4 * np.sin(s.Y * 9 + 5 * fx)); i = np.arange((ny - 1) * nt).reshape(ny - 1, nt)[:, :-1].ravel(); s.F = np.stack([i, i + nt, i + nt + 1, i + 1], 1); s.o = None; q = rng(8); s.sh = [dict(q=q.uniform(.02, .95), sd=q.choice([-1, 1]), L=q.uniform(.05, .24), w=q.uniform(.0025, .008), o=q.uniform(.10, .55), up=q.choice([1, 1, -1]), seed=int(q.integers(1e6)), k=q.uniform(.7, 1.5)) for _ in range(74)]
    def tip(s, g): return s.on(min(g, .999))
    def on(s, q): t = s.m0[int(np.clip(q, 0, .999) * s.ny), 0]; return np.array([-s.r * np.sin(t), s.y0 + q * (s.y1 - s.y0), -s.r * np.cos(t)])
    def at(s, film, g, t, hist, open_=1.):
        dep = np.zeros_like(s.T); raw = np.zeros_like(s.T); lift = np.zeros_like(s.T)
        for (cen, a, b, w, deep), (tl, tr) in zip(s.C, s.teeth):
            a, b = a * g, b * g; q = np.clip((s.s - a) / max(b - a, 1e-3), 0, 1); on = (s.s >= a) & (s.s < b); wd = open_ * w * np.where(on, (1 - q) ** .6 * (np.minimum(1, (s.s - a) / .03) if a > 0 else 1), 0); D = (s.T - cen) * s.r; d = abs(D); tt = np.where(D > 0, tl, tr); jag = .62 + .62 * tt + .10 * s.fib; jag = np.maximum(jag, .15); dep = np.maximum(dep, deep * min(open_, 1) * np.clip(1 - d / (wd * jag + 1e-6), 0, 1) ** .5 * (wd > 2e-4)); pr = wd * (jag + .55 + .55 * tt); raw = np.maximum(raw, smooth(pr - d, -.0015, .0015) * (wd > 5e-4)); lift += .007 * np.exp(-((d - wd * jag * 1.25) / (wd * .8 + .0015)) ** 2) * (wd > 6e-4) * np.clip(wd / .04, 0, 1) * (.6 + .8 * tt)
        P_ = s.r - dep + lift + raw * .0016 * s.fib + dep * .05 * s.fib; P = np.stack([-P_ * np.sin(s.T), s.Y, -P_ * np.cos(s.T)], -1); A = dict(raw=np.clip(raw * (.85 + .2 * s.fib), 0, 1), char=smooth(dep, .02, .09) * .96, hot=smooth(dep, .07, .15) ** 2 * smooth(s.s, 0, .3) * (.4 + .6 * np.sin(s.Y * 60 + 9 * np.sin(s.Y * 23) + 7 * t) ** 2))
        if s.o is None: s.o = quads('crack', P, s.F, paintwood('crack', False, .5), attrs=A)
        else:
            me = s.o.data; me.vertices.foreach_set('co', (P.reshape(-1, 3) @ C3.T).astype(np.float32).ravel()); [me.attributes[k].data.foreach_set('value', v.astype(np.float32).ravel()) for k, v in A.items()]; me.update()
        if not film.on: return
        L = []
        for h in s.sh:
            t0 = hist(h['q'] / .93)      # when the tear came by
            if t0 is None or t < t0: continue
            w = .040 * open_ * max(1 - h['q'] / g, .01) ** .6; th = s.m0[int(h['q'] * s.ny), 0] + h['sd'] * (w * 1.0 + .003) / s.r; n_ = np.array([-np.sin(th), 0, -np.cos(th)]); tn = np.array([-np.cos(th), 0, np.sin(th)]); k = spring(t - t0, 9, 9); L.append(shard(n_ * (s.r - .006) + [0, s.y0 + h['q'] * (s.y1 - s.y0), 0], np.array([0, h['up'], 0]) + n_ * h['o'] * k * h['k'] + tn * h['sd'] * .22 * k, h['L'], h['w'], rng(h['seed']), .10 * k))
        if L:
            V, F = [], []
            for v, f in L: F += [tuple(q + len(V) for q in x) for x in f]; V += list(v)
            film.dyn(mesh('hair', V, F, paintwood('pale', True), None, False))
JERK = ((3, .10), (6, .30), (14, .34), (17, .56), (26, .60), (29, .80), (37, .83), (41, 1.10))
def s07(film):
    """The crack runs up the wood, close enough to hear."""
    fl = Flash((.02, .5), (28 / 24, .7), floor=.55).sky((.5, .3, .5), 3, gain=1.5); cam = camera(); C = Crack(); drops.near = .25; band(-.30, burst=.17); lashing(.72); fl.lamp(light('SUN', (-5, 6, -3.6), 1.5, (.72, .85, 1), .02), .2); light('SUN', (5, 1.5, -1.6), .5, (.45, .6, .9), .1); light('POINT', (.75, -.55, -.95), 12, (1, .47, .15), .06); put('ship_cabin', (0, -1.6, 10.8), (0, 180, 0)); printer(.5, None, .3); EV['07'] = dict(crack=[3, 41], jerk=[3, 14, 26, 37])
    def grow(q): 
        g = .02
        for (a, x), (b, y) in zip(((0, .02),) + JERK, JERK): g = g if q < a else x + (y - x) * min((q - a) / (b - a), 1) ** .7
        return g
    H = [(i / 48, grow(i / 2)) for i in range(110)]
    def hist(g): return next((t for t, x in H if x >= g), None)
    def at(t):
        q = t * FPS; g = grow(q); fl.at(t); C.at(film, g, t, hist, .45 + .75 * ease(q, 0, 46)); y = np.interp(grow(q - 3), (0, .5, 1.1), (-.62, -.10, .34)) ; ys = sum(np.interp(grow(q - d), (0, .5, 1.1), (-.62, -.10, .34)) for d in range(2, 9)) / 7; j = sum(jolt(t - a / 24, .0035, 13, 9) for a in (3, 14, 26, 37)); aim(cam, np.array([.24, ys - .52, -1.12]) + j, np.array([-.02, ys + .08, -.30]) + j, 62, 9 - 3 * t, tuple(C.on(min(max(g - .10, .05), .9))), 4.)
        if not film.on: return
        rain_at(film, cam, film.T0 + t, 260, (.12, 0), .5, 6, glow=.3, length=.6)
        for i, a in enumerate((3, 14, 26, 37)): p = C.on(min(grow(a + 3), .9)); splinters(film, t - a / 24, tuple(p + [0, 0, -.03]), 26, .55, 1.1, .028, 20 + i, None, (0, .2, -.7), -9.); burst(film, t - a / 24, tuple(p + [0, 0, -.02]), 420, .5, .8, .0016, 30 + i, None, (0, 0, -.5))
    return at
def s08(film):
    """One rope. Two strands go. The third thinks about it, and then goes too."""
    fl = Flash((20 / 24, .8), floor=.5).sky((.3, .2, 1), 3, gain=3., seed=7); root = empty(); ship(root, lamps=3.); cam = camera(root); drops.near = .3; e = empty(root); fl.lamp(light('SUN', (-4, 6, 9), 6., (.72, .85, 1), .02), .4); light('POINT', (2.0, 1.55, -1.6), 5, (1, .47, .15), .08, par=root); wet(); printer(.35, (5, 60, '#1a2833', .4), .4); POP = (34, 9, 21); EV['08'] = dict(ropes=[9, 21, 34]); L, r = 1.5, .030; tw = 2 * np.pi / .24; Y = {(s, sd): (rng(100 + s * 3 + sd).normal(size=(64, 3)), rng(200 + s * 3 + sd).normal(size=(64, 3)), rng(300 + s * 3 + sd).uniform(.05, .22, 64)) for s in range(3) for sd in (-1, 1)}
    def yarns(B, P, rr):
        T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; u = np.cross(T, (0, 0, 1.)); u /= np.linalg.norm(u, axis=1)[:, None]; v = np.cross(T, u); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
        for i in range(10): a = -s * 38 + i * .6283; B.tube(P + (rr * .9)[:, None] * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v), rr * .27, 5)
        B.tube(P, rr, 10)
    def at(t):
        T = film.T0 + t; q = t * FPS; set_ship(root, T, 5); fl.at(t); k = sum(spring(t - p / 24, 7, 7) for p in POP[1:]) / 2; hum = .004 * sum(math.exp(-7 * (t - p / 24)) * math.sin(2 * np.pi * 26 * (t - p / 24)) for p in POP if t > p / 24); e.matrix_local = mat((2.6, 2.05 + hum, -1.0), (0, 0, -24 - .6 * k)); last = t - POP[0] / 24; aim(cam, np.array([2.42, 1.86, -2.55]) + carried(T, .4), (2.56, 2.06, -1.0), 88 - 5 * ease(q, 0, 34), 4 + camroll(T, .15), 1.545, 3.5)
        if not film.on: return
        B = Bundle(); away = 0 if last <= 0 else 2.6 * last + .30 * (1 - math.exp(-14 * last)); whip = 0 if last <= 0 else 1 - math.exp(-9 * last)
        for s in range(3):
            u = t - POP[s] / 24
            if u <= 0:
                x = np.linspace(-L, L, 420); a = x * tw + s * 2.094; st = (.25 + .35 * (t > POP[1] / 24) + .4 * (t > POP[2] / 24) + .25 * ease(q, 24, 34)) if s == 0 else .35 * ease(q, POP[s] - 8, POP[s]); n = np.exp(-(x / .17) ** 2); rr = r * .60 * (1 - .52 * st * n); P = np.stack([x, r * .58 * np.cos(a) * (1 - .6 * n * st), r * .58 * np.sin(a) * (1 - .6 * n * st)], -1); yarns(B, P, rr); f = ease(q, POP[s] - 7, POP[s])      # a few yarns go before the strand does
                if f > 0:
                    y0, y1, ln = Y[s, 1]
                    for i in range(int(16 * f)): c = P[210 + int(18 * y0[i, 0])]; z = np.linspace(0, 1, 8)[:, None]; B.tube(c + (np.array([.3 * y0[i, 2], 0, 0]) + y0[i] * .4) * ln[i] * .7 * z + y1[i] * .02 * z ** 2, np.linspace(.0018, .0006, 8), 4)
            else:
                g = 1 - math.exp(-22 * u); 
                for sd in (-1, 1):
                    gap = (.02 + .06 * (1 + .5 * s) * g * (1.3 if sd > 0 else 1)); xs = np.linspace(L, gap, 220); v = np.clip((.42 - xs) / .42, 0, 1); an = sd * xs * tw + s * 2.094 + 1.6 * v * (1 - spring(u, 4, 5)); o = r * .58 + .20 * spring(u, 5, 7) * v ** 2.6 * (1 if s == 1 else .8); P = np.stack([sd * (xs + .10 * v ** 2 * g), o * np.cos(an), o * np.sin(an) + .04 * v ** 2], -1)
                    if whip: P = P + np.stack([sd * away * np.ones_like(v), whip * (.10 * np.sin(6 * v - 30 * last) * v) - .25 * last * v, .18 * whip * v ** 2 * np.sin(20 * last + sd)], -1)
                    rr = r * .60 * (1 - .15 * v); yarns(B, P, rr); d = P[-1] - P[-8]; d /= np.linalg.norm(d); y0, y1, ln = Y[s, sd]; z = np.linspace(0, 1, 9)[:, None]; w = .35 + .65 * spring(u, 6, 8)
                    for i in range(56): B.tube(P[-1] + y1[i] * r * .28 + (d + y0[i] * .42 * w) * ln[i] * z + y1[i, ::-1] * .05 * z ** 2, np.linspace(.0022, .0007, 9), 4)
        if last > 0 and s == 2: pass
        B.done(film, hemp(), e); rain_at(film, cam, T, 700, (.2, 0), .5, 12, glow=.3, length=.8)
        for s, p in enumerate(POP): burst(film, t - p / 24, (2.6, 2.05, -1.0), 260, .9, .5, .0020, 40 + s, root); splinters(film, t - p / 24, (2.6, 2.05, -1.0), 14, .8, .5, .022, 50 + s, root, floor=-9.)
    return at
def s09(film):
    """Nobody runs any more. Four faces, and a shadow that crosses them."""
    sky(.02, 1.0, (0, .6, 1), 2); root = empty(); ship(root, lamps=.7); cam = camera(root); O = np.array([.55, 0, -5.95]); light('SUN', (6.5, 9, 3.4), 6.5, (.74, .86, 1), .012, par=root); light('AREA', (1, 5, -1), 9, (.40, .55, .8), 3, (1, 1, -6), root); m = plain('shade', '#000000'); s = np.array((6.5, 9, 3.4)); s /= np.linalg.norm(s); a = np.cross(s, (0, 1, 0)); a /= np.linalg.norm(a); b = np.cross(s, a); sh = empty(root); wet(); printer(.1, (4, 30, '#16222c', .5), .35); EV['09'] = dict(look=[8, 24], shadow=[26, 48])
    for lo, hi in ((-.30, .30), (-6., -.62)): c = quads('shade', [a * p + b * q for p, q in ((lo, -5), (hi, -5), (hi, 5), (lo, 5))], [(0, 1, 2, 3)], m, sh, False); c.visible_camera = False
    P = dict(pip=((.40, 0, .10), -8, 10), captain=((-.34, 0, -.45), 6, 14), oda=((1.02, 0, -.85), -10, 8), doc=((-1.02, 0, -1.05), 12, 17)); P = {w: (tuple(np.array(p) + O), y, d) for w, (p, y, d) in P.items()}; F = {w: Fig(w, p, y, root) for w, (p, y, _) in P.items()}
    def at(t):
        T = film.T0 + t; q = t * FPS; set_ship(root, T, 3); sh.matrix_local = mat(tuple(np.array((0, 1.4, -.5)) + s * 6 + a * (-2.7 + 5.6 * into(q, 22, 54, 1.5)) + O))
        for i, (w, (p, y, d)) in enumerate(P.items()):
            f = F[w]; u = ease(q, d, d + 11); f.pose({'pip': 'wave', 'captain': 'idle'}.get(w, 'cheer'), 1 + 30 * t if w == 'captain' else 0); sway(f, T, .6, .2 + .03 * i); f.turn(spine=(9 - 15 * u, 0, 0), chest=(6 - 13 * u, 0, 0)); v = (1 - u); pt = O + np.array([.3 - 2.6 * ease(q, 22, 60), 1.1 + 8.4 * u, 7.5]) + v * np.array([[-1.5, 0, 0], [2., .4, 0], [-2., 0, 0], [1.2, -.3, 0]][i]); up = gaze(f, local(root, tuple(pt)), .30, .52); br = .4 * math.sin(7 * t + i) * u; f.fear(.35 + .75 * u, {'pip': 15, 'captain': 11, 'oda': 5, 'doc': 13}[w] + br * 2); q_ = np.array(p)
            if w == 'oda': f.shift(brow_L=(0, -.012, 0), brow_R=(0, -.012, 0))
            if w == 'pip': f.reach('L', local(root, q_ + [-.26, .62 + .02 * br, .16]), (-1, -.3, -.2)); f.reach('R', local(root, q_ + [.26, .60, .14]), (1, -.3, -.2))
        aim(cam, O + np.array([.10, 2.72, 3.25 - .10 * t]) + carried(T, .7), O + np.array((.04, 1.30, -.75)), 62, -5 + camroll(T), tuple(O + np.array((.0, 1.35, -.45))), 3.6)
        if film.on: rain_at(film, cam, T, 1300, (.12, .35), 1.2, 12, glow=.28)
    return at
PORT = -51.3      # the way it falls in the game: from the middle over the side at -x
def leaning(th, s, base=(0, 0, -3), y=None): r_ = np.radians((PORT, th)); return np.array([math.sin(r_[0]) * math.sin(r_[1]), math.cos(r_[1]), math.cos(r_[0]) * math.sin(r_[1])]) * s + [base[0], CUT if y is None else y, base[2]]
def topple(t0, th0, t1, th1, v0=1.5):
    """how a mast falls: the more it leans the faster it goes. Finds the heaviness that brings it to th1 at t1"""
    n = 400; ts = np.linspace(t0, t1, n); dt = ts[1] - ts[0]
    def go(w):
        a, v, A = th0, v0, []
        for _ in ts: A.append(a); v += w * w * math.degrees(math.sin(math.radians(a))) * dt; a = min(a + v * dt, 175.)
        return np.array(A)
    lo, hi = .05, 6.
    for _ in range(50): w = (lo + hi) / 2; lo, hi = (w, hi) if go(w)[-1] < th1 else (lo, w)
    A = go(lo); return lambda t: float(np.interp(t, ts, A))
def s10(film):
    """It leans. Slowly, and all of it: out from the middle, over the captain, over the side."""
    fl = Flash((.10, .7), (1.92, 1.), (3.58, .8), floor=.30).sky((-.40, .55, -1), 2.4, gain=8., seed=9); root = empty(); ship(root, mast=False, lamps=2.2, hide=('ship_galley', 'ship_deck', 'ship_hull')); open_bow(root); cam = camera(root); e = broken_mast(root, sailkw=None); cl = Cloth(e, drop=7.2, rip=1.0); fl.lamp(light('SUN', (9, 15, -17), 12, (.72, .85, 1), .03), .45); light('AREA', (1.0, 2.7, 2.2), 230, (.5, .66, .9), 1.2, (-1.7, 1, -.4), root); f = Fig('captain', par=root); wet(); printer(.55, (6, 60, '#223240', .5), .55); S0 = 14; fall = topple(S0 / 24, 4.5, 120 / 24, 66., 5.); eye = np.array([.45, .36, 3.95]); yaw = PORT; EV['10'] = {}; C0 = np.array((-1.55, 0, -.45)); BACK = np.array((-.30, 0, -.09)); G = 102
    def at(t):
        T = film.T0 + t; q = t * FPS; set_ship(root, T, 3 + 3 * ease(q, 40, 120), 0, .7); fl.at(t); sh = 0 if q < 3 else .5 * math.exp(-1.4 * (t - .12)) * math.sin(2 * np.pi * 7 * t); th = 1.2 + 3.3 * spring(t - .12, 1.6, 3.) * (q > 3) + sh if q < S0 else fall(t) + sh; w = (fall(t + .02) - fall(t - .02)) / .04 if q >= S0 else 0; e.matrix_local = mat((0, CUT, -3), (th, yaw, 3.5 * math.sin(math.radians(th)))); cl.at(T, 7.0, 1.5, 0.80 * th - .28 * w, .42 + .004 * w)
        run = max(t - G / 24, 0); d = ease(q, 58, 72) * (1 - ease(q, G - 4, G + 4)); go = ease(q, G - 4, G + 6); p = C0 + np.array([.06, 0, 1.]) * 3.4 * (run - .12 * (1 - math.exp(-8 * run))) + BACK * ease(q, 56, 76); f.place(tuple(p), 74 * (1 - go) + 3 * go); f.pose('idle', 1 + (24 * t) % 40, 'sprint', 1 + (30 * .55 * run) % 12, go); sway(f, T, .6 * (1 - go)); feet = {sd: f.head('foot_' + sd).copy() for sd in 'LR'}; f.turn(spine=(-6 * (1 - go) - 6 * d, 0, 0), chest=(-7 * (1 - go) - 6 * d, 0, 0)); tip = local(root, tuple(leaning(th, 7.))); 
        if go < .5: up = gaze(f, tip, up=34); f.fear(.9)
        if q < G - 4:      # one step back, a foot at a time; the other one stands
            for sd, a in (('R', 54), ('L', 65)): st = ease(q, a, a + 11); f.leg(sd, feet[sd] + way(root, tuple(BACK)) * float(np.linalg.norm(BACK)) * (st - ease(q, 56, 76)) + Vector((0, 0, .09 * math.sin(math.pi * st))))
        if d > .02:
            for sd, o in (('R', (.33, -.05)), ('L', (.33, .30))): f.reach(sd, local(root, p + [o[0] + .05, .80 + .36 * d, -.12 + o[1]]), (0, -.6, .2))
        k = ease(q, 40, 118); m = leaning(th, 6.5); to = np.array([-.55, 3.75, -3.]) * (1 - .50 * k) + m * .50 * k; to[1] = min(to[1], 3.45); aim(cam, eye + carried(T, 1.2) + jolt(t - .12, .012, 9, 3), to, 19, 3 + camroll(T), (-1.72, 1.1, -.45), 6.)
        if not film.on: return
        rain_at(film, cam, T, 2200, (.22, 0), 1.6, 26, glow=.32); splinters(film, t - .12, (0, 1.5, -2.7), 110, 1.3, 2.2, .12, 3, root, (0, 0, .8)); 
        for i, a in enumerate((S0, 44, 66, 84)): splinters(film, t - a / 24, (.05, 1.5, -2.75), 60, .8 + .3 * i, 1.4 + .4 * i, .12, 13 + i, root, (-.8, .2, .6)); burst(film, t - a / 24, (0, 1.5, -2.9), 350, 1., 1.6, .010, 23 + i, root)
        smoke(film, cam, t - .12, local_np(root, (0, 1.6, -3)), 24, (.8, .8, .3), .3, (.15, .9), 1.8, .16, rate=6, col='#59646c')
    return at
def s11(film):
    """The captain runs along the deck. Behind them the mast comes down across it, through the rail and into the sea."""
    HIT = 24; fl = Flash((.35, .7), floor=.45).sky((-.3, .3, -1), 3, gain=6., seed=12); root = empty(); ship(root, mast=False, lamps=2.6, hide=('ship_galley', 'ship_deck', 'ship_hull')); open_bow(root); cam = camera(root); e = broken_mast(root, sailkw=None); cl = Cloth(e, drop=4.6, rip=1.2); light('SUN', (-7, 6, 13), 2.6, (.72, .85, 1), .03); fl.lamp(light('SUN', (7, 9, -14), 6.5, (.72, .85, 1), .03), .5); light('AREA', (-3, 2.2, 9), 40, (.42, .58, .85), 3, (-1, 1, 3), root); f = Fig('captain', par=root); wet(); printer(.55, (5, 50, '#223240', .5), .5); pc = .50; ph = 2.; X, Z = -1.62, -2.0; END = 101.; fall = topple(0, 63, HIT / 24, END, 14); sea_ = Sea(-1.75, .8, (-8, 0), None, 260, 420, True, foam=1.1, gather=1.9); EV['11'] = dict(crash=HIT, splash=HIT + 3, steps=[round(x * 24) for x in falls(12, pc, ph, 2.5)]); xr = leaning(END, 5.1)
    def at(t):
        T = film.T0 + t; q = t * FPS; set_ship(root, T, 6, 1, .6); fl.at(t); u = t - HIT / 24; th = fall(t) if u <= 0 else END - 3.2 * abs(math.sin(8.5 * u)) * math.exp(-4. * u); e.matrix_local = mat((-.25 * out(u, 0, .4), CUT - .55 * into(u, .02, .22, 2.), -3 + .2 * out(u, 0, .4)), (th - 4.5 * into(u, .02, .22, 2.), PORT, 5 * math.sin(math.radians(th)))); cl.at(T, 5.0, .7, (.72 * th - 30 * ease(q, 0, HIT)) if u < 0 else 43 + 30 * out(u, 0, .7), .5 + .5 * math.exp(-3 * max(u, 0)) * (u > 0)); z = Z + 7. * pc * t; gust = math.exp(-5 * u) * (1 - math.exp(-25 * u)) if u > 0 else 0
        f.place((X + .10 * gust, .0, z), 3); stride(f, 'sprint', 12, t, pc, ph); sway(f, T, .6); f.turn(spine=(4 + 14 * gust, 0, 0), head=(-6, -40 * ease(q, 7, 13) * (1 - ease(q, 17, 22)), 0)); f.fear(1., 10); c = np.array([-.55, .70, z + 4.3 - .75 * ease(t, 0, 2.5)]) + carried(T, 3) + jolt(u, .08, 9, 5); aim(cam, c, (-1.78, 1.30, z - .8), 32, -4 + camroll(T), (X, 1.2, z + .1), 2.8)
        if not film.on: return
        sea_.at(T); rain_at(film, cam, T, 1500, (.26, 0), 1.6, 18, glow=.30)
        for i, (p, n, w) in enumerate((((-1.7, .5, -1.6), 40, (-.4, .4, .8)), (tuple(xr + [0, .3, 0]), 90, (.2, .8, .9)), ((-3.9, .8, 1.3), 40, (.3, .8, .9)), ((-.2, 1.3, -2.9), 40, (-.5, .4, .8)))): splinters(film, u - .012 * i, p, n, 1.9, 4.2, .24, 60 + i, root, w, chunk=2.3); burst(film, u - .012 * i, (p[0], .1, p[2]), 900, 1.5, 3.0, .010, 70 + i, root, (0, 0, 1.0)); smoke(film, cam, u - .012 * i, local_np(root, p), 8, (0, 1.4, .8), 1.1, (.3, 1.3), 1.2, .10, seed=80 + i)
        for i, sd in enumerate((6.6, 8.2, 9.6)): p = local_np(root, tuple(leaning(END, sd))); p[1] = -1.6; w = u - .125 + .02 * i; burst(film, w, tuple(p), 2600, 1.5, 9.5, .020, 40 + i, None, (.6, 1.0, 0), -2.6, spread=(1, .3, 1), late=.18); smoke(film, cam, w, p, 16, (.3, 4.6, 0), 1.2, (.5, 2.1), 1.7, .22, seed=50 + i, col='#c3d2da')
        for j, s in enumerate(falls(12, pc, ph, 2.5)): 0 < t - s < .6 and burst(film, t - s, (X, .03, Z + 7 * pc * s + .1), 220, .9, 1.7, .006, 90 + j, root, (0, 0, .8))
    return at
def dim(name):
    """a knob on what glows in one of the ship's materials"""
    m = bpy.data.materials[name]; t = m.node_tree; i = [x for x in t.nodes if x.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength']; k = t.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = 1.
    if i.links: t.links.new(i.links[0].from_socket, k.inputs[0])
    else: k.inputs[0].default_value = i.default_value
    t.links.new(k.outputs[0], i); return k.inputs[1]
def s12(film):
    """The last two steps, the planks going under them; then the leap, and in the same moment her back breaks and the great wave comes down on her."""
    CUTF, QB = 26, 31; rate = lambda q: .55 if q < QB else .20 + .38 * math.exp(-(q - QB) / 4.5); tab = np.cumsum([0] + [rate(i / 8) / 8 / FPS for i in range(140 * 8)]); tau_ = lambda q: float(np.interp(q, np.arange(len(tab)) / 8, tab)) if q >= 0 else q * .55 / FPS; TB = tau_(QB); T1 = film.T0
    fl = Flash((QB / 24, 1.2), (78 / 24, .9), floor=.40).sky((.16, .14, -1), 4.0, gain=8., seed=15); root = empty(); W = Wreck(root); aft, fore = W.N['aft'], W.N['fore']; ca = W.C['aft']; cam = camera(); glow = dim('m_ship_cabin'); warm = (1, .50, .17); lamps = [(light('POINT', tuple(np.array(q) - ca), e, warm, .10, par=aft), e, k) for q, e, k in (((-1.12, 1.62, -8.3), 110, 20), ((1.12, 1.62, -8.3), 110, 13), ((0, 1.7, -11.), 160, 27), ((-1.6, -1.2, -5.4), 130, 34), ((1.2, -1.6, -6.4), 90, 17))]
    for q in ((-1.12, 1.95, -8.82), (1.12, 1.95, -8.82)): put('prop_lantern', tuple(np.array(q) - ca), par=aft)
    fl.lamp(light('SUN', (-9, 8, -30), 5.0, (.72, .85, 1), .03), .45); light('SUN', (-20, 14, 26), .60, (.55, .7, .95), .2); fl.lamp(light('AREA', (-13., 5.0, 6.), 700, (.72, .85, 1), 2., (-3.0, 0, -3.)), .12); mst = broken_mast(aft, base=tuple(np.array((0, 0, -3.)) - ca), sailkw=None, lines=False); cl = Cloth(mst, drop=5.0, rip=1.2); f = Fig('captain'); B = Bolt(film, (28, 70, -130), (20, -1, -140), 21, .34, None, 80); B2 = Bolt(film, (4, 70, -130), (11, -1, -145), 33, .30, None, 80); toplight = light('AREA', (-1., 4.2, 1.5), 170, (.6, .75, 1), 1.6, (-2.4, 0, 4.6), root)
    ra = put('raft'); light('POINT', (0, 1.0, 0), 34, (1, .47, .15), .05, par=ra); crew = [Fig(k, p, a, ra) for k, p, a in (('pip', (.90, .13, .02), 60), ('oda', (-1.0, .13, -.2), 70), ('doc', (-.5, .13, .9), 100))]; box = put('prop_crate', par=fore); cf = W.C['fore']; wet(); printer(.40, (14, 220, '#24343f', .5), .6); EV['12'] = {}
    R = rng(4); throw = {}
    for n, c in W.C.items():
        k = n.rstrip('0123456789'); u = R.normal(size=3)
        if k == 'mid': big = 1.5 if abs(c[0]) > 2.6 else 1.; throw[n] = (TB + R.uniform(0, .05), np.array([c[0] * .35 + .8 * u[0], R.uniform(2.6, 6.4) / big, .8 + 1.4 * u[1]]), u[[2, 0, 1]] * 75 / big)
        if k == 'rail': throw[n] = (TB + .035 + .035 * abs(c[2] - 5.6) + .02 * R.uniform(), np.array([-.5 - .9 * R.uniform(), R.uniform(.6, 2.6), .7 * u[1] + .5]), np.array([u[2] * 60, u[0] * 40, 90 + 60 * R.uniform()]))
        if k == 'deck': d = math.hypot(c[0] + 3.2, c[2] - 5.2); throw[n] = (tau_(21 - 5. * d) if d > .8 else tau_(23), np.array([.35 * u[0], R.uniform(1.4, 3.0), .35 * u[1]]), np.array([u[2] * 60, u[0] * 20, u[1] * 60]))
        if k == 'front': throw[n] = (TB + .10 + .16 * R.uniform(), np.array([.5 * c[0] + .6 * u[0], R.uniform(1., 4.4), R.uniform(2.2, 5.)]), u[[1, 2, 0]] * 120)
    loose = [(beam(root, L, w, h, 40 + i), np.array(p, float), np.array(v, float), np.array(sp, float), d) for i, (L, w, h, p, v, sp, d) in enumerate((
        (2.6, .11, .10, (-1.2, .4, 3.8), (.2, 3.2, 9.6), (60, 25, 20), .02), (1.7, .16, .03, (-2.6, .3, 4.6), (-1.2, 1.5, 9.4), (150, 60, 80), .05), (3.4, .13, .12, (.6, .2, -1.2), (-.4, 6.6, 6.4), (45, 20, 35), 0.), (1.3, .15, .03, (-3.2, .2, 3.6), (-2.6, .4, 9.8), (210, 90, 40), .06),
        (2.2, .15, .035, (-1.5, .2, -2.4), (-.2, 6.0, 3.), (100, 40, 90), .02), (4.2, .15, .14, (1.6, -.4, -2.8), (.8, 7.4, 2.2), (30, 14, 40), 0.), (1.9, .14, .03, (-3.4, .6, -.4), (-.3, 3.4, 4.4), (130, 80, 60), .04), (1.5, .15, .03, (2.2, .4, 1.6), (.4, 5.6, 5.4), (160, 50, 100), .03), (2.8, .10, .09, (-3.0, -1.4, -2.8), (-1.2, 5.0, 1.4), (55, 45, 30), .02)))]
    loose += [(put('prop_barrel', par=root), np.array(p, float), np.array(v, float), np.array(sp, float), d) for p, v, sp, d in (((-2.4, .1, 1.4), (-1.0, 4.2, 4.6), (150, 30, 70), .04), ((1.4, .1, 0.), (.6, 5.4, 4.0), (100, 60, 90), .03), ((2.6, .1, -4.6), (.4, 5.2, 2.), (80, 20, 120), .06))]
    def crest(z, t): return 16.5 - 2.9 * t + .5 * np.sin(z * .13), (8.0 + 3.2 * ease(t, -.6, 2.6)) * np.where(z > -4, np.exp(-((z + 4) / 21) ** 2), np.exp(-((z + 4) / 48) ** 2)) * (1 + .04 * np.sin(z * .19 + .6 * t) + .012 * np.sin(z * .53 + 1)), 2.6 + 5.2 * into(t, .2, 3.8, 1.5)
    def wave(x, z, y, T):
        t = s12.u; c, A, over = crest(z, t); d = x - c; p = np.where(d < 0, np.exp(-(np.maximum(-d, 0) / 7.6) ** 1.1), np.exp(-(np.maximum(d, 0) / 15) ** 2)); u = smooth(p, .55, 1.) * (d < 3); h = y * (1 - .6 * p) + A * p; top = smooth(p, .72, .98) * (d < 10); br = fbm(x * 1.3, z, .23, 3, .5 * t + 2); h = h + top * .16 * br; q = z + .8 * np.sin(z * .2 + .3) + .22 * h; st = np.maximum(np.sin(q * 2.1 + 2.2 * np.sin(q * .53)) * .5 + .5, 0) ** 5 * (.5 + .5 * np.sin(q * .37 + 1)) * smooth(p, .30, .75)
        g = np.exp(-((z + 3) / (1.2 + s12.g)) ** 2) * smooth(-abs(x), -7.5, -4.) * (1 - smooth(p, .05, .3)) * min(s12.g, 1); return x - over * (1 + .16 * np.sin(z * .21 + 2) + .07 * np.sin(z * .55 + .6 * t)) * u ** 2.2, h - 1.1 * smooth(p, .55, 1.) ** 4 + g * (.55 * br + .35), s12.v * smooth(p, .10, .85) * (d < 2) * (1 - .55 * top), 1.2 * smooth(p, .84, .99) * (d < 10) * (.85 + .25 * br) + .9 * st * (d < 1) - .30 + 2.4 * g
    sea_ = Sea(-2.7, .85, (-3, 2), wave, 420, 640, True, foam=1.1, gather=1.8); LP = [np.array(p) for p in ((-1.35, 0., 4.05), (-2.25, 0., 4.62), (-3.12, .56, 5.12), (-3.95, .86, 5.62))]; TF = [tau_(4) - .24, tau_(4), tau_(15), tau_(27)]; YAW = -60.; v0 = np.array([-4.9, 3.75, .5]); PZ = np.array((.0, -.30, 0))
    def stand(T): root.matrix_local = mat((0, -.3, 0), (3 + pitch(T), 0, 6 + .4 * roll(T))); bpy.context.view_layer.update()
    stand(T1 + TB); pB = local_np(root, tuple(LP[3] + [-.10, 0, .05]))
    def at(t):
        q = t * FPS; tau = tau_(q); T = T1 + tau; stand(T); v = fl.at(t); B.at(v if QB <= q < 60 and v > .5 else 0); B2.at(v if q >= 78 and v > .5 else 0); u = (q - QB) / FPS; s12.u = u; s12.v = .06 + .16 * min(v, 1.2); s12.g = 0 if u <= 0 else 2.6 * out(u, 0, 2.6, 2.); sea_.gap = s12.g + 15 * ease(u, 1.0, 3.4)
        k = out(u, 0, .55, 2.6) if u > 0 else 0; s = ease(u, .5, 4.6); W.turn('aft', (-7.5 * k + 13 * s, -5 * k - 9 * s, -4 * k - 13 * s), (.5 * s, .35 * k - .9 * s, -.7 * k - 2.4 * s), (0, -1.5, -13)); W.turn('fore', (5.0 * k - 9 * s, 2 * k + 5 * s, -3 * k - 9 * s), (.3 * k + .9 * s, .15 * k - .7 * s, .25 * k + .4 * s), (0, -1.5, 9))
        for n, (t0, vel, spin) in throw.items(): W.fly(n, tau - t0, vel, spin); W.bite(n, tau > t0)
        toplight.data.energy = 170 * (.5 + v) if q < CUTF - .5 else 0; W.bite('aft', u > 0); W.bite('fore', q > 4); W.bite('fore', u > 0, 'gums')
        for o, p, vel, spin, d in loose: a = max(tau - TB - d, 0); o.matrix_local = mat(tuple(p + vel * a - [0, 4.9 * a * a, 0]), tuple(spin * a + np.array([11, 40, 5]))) if a > 0 else mat((0, -40, 0))
        mst.matrix_local = mat(tuple(np.array((-.25 - 1.0 * s, CUT - .55 - .3 * k - 2.6 * s, -2.8)) - ca), (96.5 + 9 * k + 14 * s, PORT, 5 + 25 * s)); cl.at(T, 5.0, .7, 72, .35)
        for o, e, k_ in lamps: x = q - QB - k_; o.data.energy = e * (1 if x < -8 else 0 if x > 0 else .5 + .5 * math.sin(2.3 * x * x))
        x = q - QB - 14; glow.default_value = 1 if x < -8 else 0 if x > 3 else max(0, .5 + .5 * math.sin(1.9 * x * x)); box.matrix_local = mat(tuple(np.array((-3.12, .0, 5.12)) - cf), (0, 24, 0))
        # the captain: two steps and a push
        a = tau - TB
        if a <= 0:
            i = 0 if tau < TF[1] else 1 if tau < TF[2] else 2; b = min(max((tau - TF[i]) / ((TF[i + 1] if i < 3 else TB) - TF[i]), 0), 1); hop = (.10, .16, .16)[i]; lp = LP[i] * (1 - b) + LP[i + 1] * b; lp[1] = LP[i][1] + (LP[i + 1][1] - LP[i][1]) * ease(b, 0, .8) + hop * 4 * b * (1 - b); sit = 0
            if tau >= TF[3]: b = (tau - TF[3]) / (TB - TF[3]); lp = LP[3] + np.array([-.10, 0, .05]) * b; sit = math.sin(math.pi * b)
            p = local_np(root, tuple(lp - [0, .13 * sit, 0])); f.place(tuple(p), 0, (14 + 12 * sit, YAW - 8 * ease(tau, TF[2], TB), 0)); f.pose('sprint', 1 + (6 * (i + b) + 3) % 12 if tau < TF[3] else 5.2); f.fear(.8, 8)
            if tau >= TF[2] - .06: g = local(root, tuple((LP[2] if tau < TF[2] + .09 else LP[3]) + np.array([0, .07, 0]))); f.leg('L' if tau < TF[2] + .09 else 'R', g) if tau < TF[2] + .09 or tau >= TF[3] - .02 else None
        else:
            p = pB + v0 * a; p[1] -= 4.9 * a * a; k = ease(a, .16, .75); spin = 24 - 44 * ease(a, 0, .22) + 26 * ease(a, .15, 1.0); f.place(tuple(p), 0, (spin, YAW - 8 - 22 * ease(a, 0, .5), 0)); f.pose('sprint', 5.2 + 3.2 * a, 'fall', 4 + 6 * a, .75 * k); f.turn(chest=(-10 + 12 * k, 0, 0), head=(4 - 14 * k, 0, 0)); f.fear(.7, 10); w = .10 * math.sin(6 * a + 1); r = lambda *o: BL(p + np.array(o)); f.reach('L', r(-.42, 1.30 + .25 * k + w * .4, -.30), (0, -.4, -1)); f.reach('R', r(.30, 1.15 + .38 * k + w, .34), (0, -.5, 1))
        ra.matrix_local = mat((-8.7, -2.2 + .8 * swellat(-8.7, -11., T), -11.), (6 + 3 * math.sin(T * 1.2), 20, -8 + 4 * math.sin(T * 1.5)))
        for i, g in enumerate(crew): g.pose('sit', (10, 5, 20)[i]); g.look(BL((-5, 1.5, 3)), .3, .5); g.fear(.8)
        if q < CUTF - .5: x = t * .55; c = local_np(root, (-.25 - .9 * x, 1.62 + .05 * x, 2.05 + .8 * x)); aim(cam, c + jolt(tau - tau_(8), .03, 9, 5) + jolt(tau - tau_(20), .05, 9, 5), local_np(root, (-3.0 - .4 * x, .66 + .62 * x, 5.0)), 20, 5 + 3 * x, None)
        else:
            x = (q - CUTF) / FPS; y = pB + v0 * max(a, 0); y[1] -= 4.9 * max(a, 0) ** 2; tx = keys(x, (0, pB[0]), (.2, pB[0])) if a <= 0 else y[0]; aim(cam, (-10.4 + .45 * (tx - pB[0]), -.95 + .06 * x, 13.4 - .16 * x) + jolt(u, .16, 8, 4.5), (-2.9 + .62 * (tx - pB[0]), 1.55 + .28 * (y[1] - pB[1]), 3.), 37, -3 + .6 * x, None)
        if not film.on: return
        sea_.at(T); rain_at(film, cam, T, 1700, (-.26, 0), 2., 60, glow=.30, length=.55)
        for i, (n, t0) in enumerate(sorted((n, x[0]) for n, x in throw.items() if n[:4] == 'deck')): c = W.C[n]; splinters(film, tau - t0, tuple(c), 14, .7, 2.4, .10, 100 + i, root, (0, 0, .4), 3.); burst(film, tau - t0 - .04, tuple(c - [0, .5, 0]), 160, .6, 3.6, .008, 120 + i, root)
        if a > 0:
            splinters(film, a, tuple(LP[3]), 70, 1.3, 2.0, .13, 8, root, (-.6, .2, .3), 3.5, chunk=1.6); burst(film, a, tuple(LP[3]), 200, .9, 1.4, .006, 7, root)
            for i, x in enumerate((-3.4, -1.7, 0, 1.8, 3.4)): burst(film, 2.2 * a + .06 - .012 * i, (x, -1.5, -3. - .4 * a), 1700, 1.2, 11., .050, 30 + i, root, (0, 1.5, .6), -2.9, spread=(1, .3, .7), late=.45); splinters(film, a - .01 * i, (x, .2, -3), 60, 2.0, 5.5, .22, 60 + i, root, (0, .6, 1.4), 3.4, chunk=2.4); smoke(film, cam, 2. * a - .01 * i, local_np(root, (x, -1.8, -3.2)), 26, (0, 6.6, .6), 1.5, (.6, 2.6), 2.2, .45, seed=50 + i, col='#c3d2da')
            splinters(film, a - .10, (0, 1.3, -8.8), 90, 2.4, 3., .16, 70, root, (0, .4, 3.), 3.4, chunk=1.8)
        if u > -.5:      # spray torn off the lip, and the lip coming down on her
            n = 1500; Rz = rng(15); zz = Rz.uniform(-34, 5, n); bo = Rz.uniform(-.8, 4.4, n); ag = u - bo; ok = (ag > 0) & (ag < 1.7); c, A, over = crest(zz, u - ag); P = np.stack([c - over * .95 - 1.6 * ag, A - 3.5 + .8 * ag - .9 * ag * ag, zz + .5 * ag], -1); mist(film, cam, P[ok], (.6 + 1.3 * ag)[ok], (.50 * np.minimum(ag / .2, 1) * (1 - ag / 1.7) ** 1.2)[ok], '#b4c8d4', 0, 16)
    return at
class Calm:
    """the sea of the morning, fine where the camera looks; a fin draws its two lines on it"""
    def __init__(s, mid=(0, 0), n=560, size=900.): u = np.linspace(-1, 1, n); r = np.sinh(8.6 * u) / np.sinh(8.6) * size; s.x, s.z = np.meshgrid(r + mid[0], r + mid[1]); i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1].ravel(); s.F = np.stack([i, i + 1, i + n + 1, i + n], 1); s.o = None; s.m = water('#5d7076', 1., True)
    def y(s, x, z, T): return .030 * np.sin(.9 * x + .5 * z - 1.3 * T) + .045 * np.sin(.23 * z - .31 * x + .9 * T) + .010 * np.sin(2.3 * x - 1.2 * z + 2.1 * T) + .004 * np.sin(5.1 * x + 3.3 * z - 3 * T)
    def at(s, T, wake=None, force=1.):
        x, z = s.x, s.z; y = s.y(x, z, T) - .012; f = np.full_like(y, -1.)
        if wake:
            d = wake[0] - x; l = abs(z - wake[1]); D = np.maximum(d, 0); arm = .07 + .34 * D; k = np.exp(-D / 3.) * smooth(d, -.10, .08) * min(force, 1.2); y = y + (.085 * np.exp(-((l - arm) / (.045 + .035 * D)) ** 2) - .030 * np.exp(-(l / (.06 + .20 * D)) ** 2) + .016 * np.sin(14 * d) * np.exp(-(l / (.05 + .24 * D)) ** 2)) * k; tr = np.exp(-((l - arm * .92) / (.03 + .03 * D)) ** 2) + .8 * np.exp(-(l / (.05 + .05 * D)) ** 2); f = f + 2.6 * tr * k * np.exp(-D / 1.8)
        P = np.stack([x, y, z], -1)
        if s.o is None: s.o = quads('sea', P, s.F, s.m, attrs=dict(foam=f))
        else: me = s.o.data; me.vertices.foreach_set('co', (P.reshape(-1, 3) @ C3.T).astype(np.float32).ravel()); me.attributes['foam'].data.foreach_set('value', f.astype(np.float32).ravel()); me.update()
class Crew:
    """four people round one spoon; the captain has the honour of holding it"""
    def __init__(s, root, hero=False):
        """hero: near enough to see what it is. The captain holds it up at arm's length, clear of everybody, against the sky"""
        s.root = root; y = .13; s.hero = hero; s.F = {k: Fig(k, p, a, root) for k, p, a in ((('captain', (-.36, y, .55), 172), ('pip', (.84, y, .22), -124), ('oda', (-1.50, y, .02), 122), ('doc', (-1.06, y, .92), 146)) if hero else (('captain', (0, y, .62), 180), ('pip', (.90, y, .02), -140), ('oda', (-1.16, y, -.12), 130), ('doc', (-.78, y, .98), 150)))}; s.home = {k: (f.at, f.yaw) for k, f in s.F.items()}; s.sp = put('item_spoon'); s.p = np.array((.09, y + .84, .33) if hero else (0, y + .45, .20)); s.k = 1.6 if hero else 1.
    BEAT = dict(pip=.95, oda=1.45, doc=1.68, captain=2.08)
    def at(s, t, T, glance=0., see=None):
        """see: a point in the world that one after the other notices: the eyes first, then the head, then the shoulders, and last they shift round"""
        root, F = s.root, s.F; TW = {}
        for k, f in F.items():
            f.place(*s.home[k]); TW[k] = (0., 0., 0., 0.)
            if see is not None: u = t - s.BEAT[k]; q = root.matrix_world.inverted() @ BL(see); p_, a = s.home[k]; d = (math.degrees(math.atan2(-q.x - p_[0], -q.y - p_[2])) - a + 180) % 360 - 180; far = abs(d) - 88; TW[k] = (ease(u, 0, .16), ease(u, .08, .62), math.copysign(min(abs(d), 88) * .62, d) * ease(u, .22, .95), math.copysign(max(far, 0), d) * ease(u, .30, 1.15)); f.place(p_, a + TW[k][3])
        b = lambda i, w=3.4: math.sin(2 * np.pi * T / w + i * 1.9); W = lambda p: local(root, tuple(p)); F['captain'].pose('kneel', 40, fingers=('fish_hold', 0)); F['pip'].pose('sit', 10); F['oda'].pose('sit', 5); F['doc'].pose('sit', 20)
        for i, (k, f) in enumerate(F.items()): f.turn(spine=(.5 * b(i), TW[k][2] * .4, -1.2 * math.sin(1.1 * T - .4)), chest=(-1.1 * b(i), TW[k][2] * .6, 0))
        p = s.p + [0, .006 * b(0), 0]; o_ = np.array(s.home['captain'][0]); v_ = ease(TW['captain'][1], 0, 1) if s.hero else 0; g_ = math.radians(TW['captain'][3] + (.8 + .7 * v_) * TW['captain'][2]); w_ = p - o_; w_ = w_ * [1 - 1.0 * v_, 1 - .74 * v_, 1 + .45 * v_]; p = o_ + [w_[0] * math.cos(g_) + w_[2] * math.sin(g_), w_[1], -w_[0] * math.sin(g_) + w_[2] * math.cos(g_)]; Y = lambda x, z: way(root, (x * math.cos(g_) + z * math.sin(g_), 0, -x * math.sin(g_) + z * math.cos(g_))); al = way(root, (.02, 1, .03 + .01 * b(0))); hand = W(p); c = F['captain']; 
        if s.hero: c.turn(chest=(0, -10, -3))
        if s.hero and v_ > 0:      # turned round: the hand sinks before the belly, the spoon leans out to the side, clear of the face
            sh, d = c.head('upper_arm_L').copy(), c.fwd('chest', c.R()); d.z = 0; d.normalize(); o = sh - c.head('chest'); o.z = 0; o = (o - d * o.dot(d)).normalized(); hand = hand.lerp(sh + d * .20 - o * .12 + Vector((0, 0, -.30)), v_); al = (al - o * 1.5 * v_).normalized()
        if s.hero: c.fist('L', hand, al, Y(.6 - .2 * v_, .8 - 1.8 * v_), (.3, -1, 0)); c.reach('R', W(np.array(s.home['captain'][0]) + [-.24, .34, -.26] if not g_ else o_ + [-.24 * math.cos(g_) - .26 * math.sin(g_), .34, .24 * math.sin(g_) - .26 * math.cos(g_)]), (-.8, -.5, 0)); stick(s.sp, grip(c, 'L')[0], al, Y(-.15, -1), .06 * s.k, s.k)
        else: c.fist('R', hand, al, Y(.25, -1), (.8, -1, 0)); c.fist('L', W(p - [0, .085, 0]), al, Y(-.25, -1), (-.8, -1, 0)); stick(s.sp, grip(c, 'R')[0], al, Y(0, -1), .075)
        eye = W(p + [0, .24 * s.k, 0]); g = ease(t, 1.15, 1.5) * (1 - ease(t, 2.35, 2.7)) * glance; g2 = ease(t, 1.6, 1.95) * (1 - ease(t, 3.0, 3.3)) * glance
        for k, f in F.items():
            to = eye
            if k == 'pip': to = eye.lerp(c.head('head') + Vector((0, 0, .1)), g)
            if k == 'oda': to = eye.lerp(F['pip'].head('head'), g2)
            n_, h_ = (.15, .3) if k == 'captain' else (.3, .6); w = TW[k][1]; f.look(to, n_ * (1 - w), h_ * (1 - w))
            if see is not None and TW[k][0] > 0: f.look(BL(see), .38 * w, .60 * w)
        bl = lambda a: max(0, 1 - abs(t - a) / .10) * glance; F['captain'].face(brow=.2, browa=3, smile=-1.3, lids=bl(2.9)); F['pip'].face(brow=.8, browa=8, wide=.5 * (1 - bl(.9)), jaw=4, smile=-.6, lids=bl(.9)); F['oda'].face(brow=-.5, lids=.25 + .7 * bl(2.0), smile=-.5); F['doc'].face(brow=.4, browa=9, smile=-.5, lids=bl(1.5))
        for k, f in F.items():
            w = TW[k][1]
            if w > 0: m = dict(pip=(.030, -.052), oda=(.008, -.018), doc=(.010, -.02), captain=(.020, -.034))[k]; f.shift(brow_L=(0, .014 * w, 0), brow_R=(0, .014 * w, 0), mouth_L=(m[0] * w, m[1] * w, 0), mouth_R=(-m[0] * w, m[1] * w, 0)); f.turn(brow_L=(0, 0, 12 * w), brow_R=(0, 0, -12 * w), jaw=(dict(pip=7, oda=2, doc=6, captain=4)[k] * w, 0, 0), lid_up_L=(-13 * w, 0, 0), lid_up_R=(-13 * w, 0, 0), lid_lo_L=(6 * w, 0, 0), lid_lo_R=(6 * w, 0, 0))
def flag(at, size):
    """a black cloth behind the camera, for the metal to have something dark to mirror"""
    x, y, z = at; o = quads('flag', [(x - size, y - 1.6, z), (x + size, y - 1.6, z), (x + size, y + 3, z), (x - size, y + 3, z)], [(0, 1, 2, 3)], plain('flag', '#0c1114'), None, False); o.visible_camera = o.visible_diffuse = o.visible_shadow = False; return o
def drift(root, T, at=(0, .10, 0), yaw=0): root.matrix_local = mat((at[0], at[1] + .035 * math.sin(.9 * T), at[2]), (1.2 * math.sin(.8 * T + 1), yaw + .6 * math.sin(.4 * T), 1.6 * math.sin(1.1 * T))); bpy.context.view_layer.update()
def s13(film):
    """Morning. The sea has forgotten everything."""
    morning(); root = empty(); put('raft', par=root); C = Crew(root); cam = camera(); sea_ = Calm((0, -20)); R = rng(6); pl = [(put('sea_plank'), R.uniform(-9, 12), R.uniform(-9, 14), R.uniform(0, 180), R.uniform(0, 6)) for _ in range(9)]; printer(-.05, (20, 700, '#d6d6cf', .75), .25, .75); EV['13'] = dict(morning=0)
    def at(t):
        T = t + 3; drift(root, T, (0, .14, 0), 24); C.at(t, T)
        for o, x, z, y, h in pl: o.matrix_local = mat((x, -.02 + .03 * math.sin(.9 * T + h), z), (1.5 * math.sin(T + h), y + t, 0))
        sea_.at(T); aim(cam, (4.5 - .10 * t, 2.3 + .03 * math.sin(.8 * T), -46 + .25 * t), (4.6 - .10 * t, 4.3, 0), 75, .3 * math.sin(.7 * T), None)
    return at
def s14(film):
    """What they saved."""
    morning(.080); root = empty(); put('raft', par=root); C = Crew(root, True); cam = camera(); sea_ = Calm(); light('AREA', (-2, 3, -4), 60, (.95, .97, 1), 3, (0, 1, 0)); flag((.2, 1.3, -9), 7); light('AREA', (1.6, 2.6, -2.2), 26, (1, .97, .9), .35, (.2, 1.4, .3)); printer(0., (20, 700, '#d6d6cf', .75), .2, .8); EV['14'] = dict(glance=[28, 38])
    def at(t): T = t + 7; drift(root, T); C.at(t, T, 1.); sea_.at(T); aim(cam, (.05, 1.10, -5.2 + .22 * t), (-.20 + .055 * t, 1.00 + .035 * t, .30), 64, .35 * math.sin(.7 * T), tuple(C.p + [0, .3, 0]), 3.2)
    return at
def s15(film):
    """Behind them, something that also survived."""
    morning(); root = empty(); put('raft', par=root); C = Crew(root, True); C.home.update(captain=((-.22, .13, .55), 172), doc=((-1.12, .13, 1.0), 140), oda=((-1.66, .13, .16), 118)); C.p = C.p + [.14, 0, 0]; cam = camera(); flag((.2, 1.3, -10), 7); sea_ = Calm((.2, -1.2)); f = Fig('shark', par=None); f.m = [o for o in f.m if 'torn' not in o.name or bpy.data.objects.remove(o)]; light('AREA', (1.5, 3, -5), 90, (.95, .97, 1), 3, (0, 1, 3)); EV['15'] = {}; printer(0., (20, 700, '#d6d6cf', .75), .2, .8)
    for o in f.m:
        if 'fin' in o.name:
            me = o.data.copy(); o.data = me; P = np.array([v.co[:] for v in me.vertices]); top = P[:, 1].max(); 
            if top < 1.2: continue
            h = np.clip((P[:, 1] - top + .17) / .17, 0, 1); zc = np.interp(P[:, 1], *zip(*[(y, np.mean(P[abs(P[:, 1] - y) < .10, 2])) for y in np.linspace(P[:, 1].min(), top, 12)])); k = np.sqrt(np.maximum(1 - (.985 * h) ** 2, 0)); P[:, 2] += .10 * h ** 2 * 0; P[:, 2] = zc + (P[:, 2] - zc) * k; P[:, 0] *= k; me.vertices.foreach_set('co', P.astype(np.float32).ravel()); me.update()
    def at(t):
        T = t + 11; x = -2.15 + 1.62 * (1.5 * (1 - math.exp(-t / 1.5))) + .10 * t; z = -.4; vx = 1.62 * math.exp(-t / 1.5) + .10; drift(root, T, (.35, .10, 3.3), 200); C.at(t, T, 0., (x + .3, .45, z)); f.place((x, -1.02 + .05 * math.sin(1.3 * t) + .06 * ease(t, .1, .9), z), 96 + 3 * math.sin(2.4 * t)); f.pose('cruise', 1 + (24 * (1.5 * (1 - math.exp(-t / 1.5))) + 5 * t) % 40); aim(cam, (.05, .46, -6.2 + .05 * t), (.05, .74, 0), 92, .3 * math.sin(.7 * T), keys(t, (1.0, (max(x, -1.4), .3, -.4)), (1.9, (.35, .8, 2.9))), 5.); tipx = x + .72; sea_.at(T, (tipx, z), vx / 1.4)
        if film.on: R = rng(2); n = 90; a = (t * 1.6 + R.uniform(0, 1, n)) % 1 * .45; w = R.normal(size=(n, 3)) * [.25, .1, .25] + [-.5, .75, 0]; P = np.array([tipx - .04, .02, z]) - np.array([1.62, 0, 0]) * a[:, None] * .3 + w * a[:, None]; P[:, 1] -= 4.9 * a * a; ok = P[:, 1] > 0; drops(film, P[ok], (w - [0, 9.8, 0] * a[:, None])[ok], .0042)
    return at
SHOTS = {k[1:]: v for k, v in sorted(globals().items()) if k[0] == 's' and k[1:].isdigit()}
if __name__ == '__main__':
    out_, k, spp, which = sys.argv[1], float(sys.argv[2]), int(sys.argv[3]), sys.argv[4]; grey = 'grey' in sys.argv[5:]; sl = [a for a in sys.argv[5:] if ':' in a or a.isdigit() or ',' in a]
    for s in (SHOTS if which == 'all' else which.split(',')): only = None if not sl else [int(x) for x in sl[0].split(',')] if ':' not in sl[0] else list(range(LEN[s]))[slice(*[int(x) if x else None for x in sl[0].split(':')])]; run(s, SHOTS[s], out_, k, spp, grey, only); print('EVENTS', s, EV.get(s), flush=True)
