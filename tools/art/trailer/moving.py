"""What the moving version needs on top of stage.py and pieces.py: one clock for all shots, one roll for ship, lamp and camera,
figures that weigh something, water, rain, splinters and cloth that travel, and motion blur from two moments of the same scene."""
import stage, pieces, time
from stage import *
from pieces import *
from mathutils import Euler
FPS = 24
# frames per shot; the clock runs through all of them, so the sea does not start again at every cut
LEN = {'01': 120, '02': 96, '03': 36, '05': 48, '04': 60, '06': 72, '07': 48, '08': 42, '09': 60, '10': 120, '11': 60, '12': 132, '13': 84, '14': 90, '15': 108, '16': 120}
START = dict(zip(LEN, np.cumsum([0] + list(LEN.values()))[:-1].tolist()))
def ease(x, a=0., b=1.): u = smooth(x, a, b); return float(u) if np.ndim(u) == 0 else u
def out(x, a, b, p=3.): u = min(max((x - a) / (b - a), 0), 1); return 1 - (1 - u) ** p
def into(x, a, b, p=2.2): u = np.clip((x - a) / (b - a), 0, 1) ** p; return float(u) if np.ndim(u) == 0 else u
def spring(x, f=2.2, d=4.): return 0. if x <= 0 else 1 - math.exp(-d * x) * math.cos(2 * math.pi * f * x)
def keys(x, *k):
    """eased between (time, value) pairs, resting at each"""
    if x <= k[0][0]: return np.array(k[0][1], float)
    for (a, p), (b, q) in zip(k, k[1:]):
        if x < b: return np.array(p, float) + (np.array(q, float) - np.array(p, float)) * ease(x, a, b)
    return np.array(k[-1][1], float)
def roll(T): A = 3.6 + 3.2 * ease(T, 0, 30); return A * (math.sin(2 * np.pi * T / 5.4) + .28 * math.sin(2 * np.pi * T / 3.1 + 1.))
def pitch(T): return 1.5 * math.sin(2 * np.pi * T / 4.3 + .6)
def heave(T): return .45 * math.sin(2 * np.pi * T / 4.3 + 2.1)
def lampswing(T): return -1.9 * roll(T - .48) - 3. * math.sin(2 * np.pi * T / 1.75)

# ---------------------------------------------------------------- materials made once
def memo(f):
    kept = {}
    def g(*a, **k):
        q = (a, tuple(sorted(k.items())))
        try: kept[q].name
        except (KeyError, ReferenceError): kept[q] = f(*a, **k)
        return kept[q]
    return g
for n in ('plain', 'water'): f = memo(getattr(stage, n)); setattr(stage, n, f); setattr(pieces, n, f); globals()[n] = f
for n in ('paintwood', 'hemp', 'canvas'): f = memo(getattr(pieces, n)); setattr(pieces, n, f); globals()[n] = f

# ---------------------------------------------------------------- the clips, read straight from their curves
_curves = {}
def curves(who, clip):
    if (who, clip) in _curves: return _curves[who, clip]
    C = {}
    for f in bpy.data.actions[f'{who}|{clip}'].fcurves:
        if f.data_path[:4] == 'pose': C.setdefault(f.data_path.split('"')[1], {})[f.data_path.split('.')[-1], f.array_index] = f
    _curves[who, clip] = C; return C
def fast(s, clip, f):
    if not s.arm.get('set'):      # the clips also carry the rig itself, which lies on its back without them
        g = {(c.data_path, c.array_index): c.evaluate(1) for c in bpy.data.actions[f'{s.who}|{clip}'].fcurves if c.data_path[:4] != 'pose'}; v = lambda p, d: [g.get((p, i), d) for i in range(3)]; q = Euler(v('rotation_euler', 0.)) if ('rotation_euler', 0) in g else Quaternion([g.get(('rotation_quaternion', i), float(i == 0)) for i in range(4)]); s.arm.matrix_basis = Matrix.LocRotScale(Vector(v('location', 0.)), q, Vector(v('scale', 1.))); s.arm['set'] = 1
    B = {}; C = curves(s.who, clip)
    for b in s.arm.pose.bones:
        c = C.get(b.name, {}); g = lambda p, i, d: c[p, i].evaluate(f) if (p, i) in c else d
        B[b.name] = Matrix.LocRotScale(Vector([g('location', i, 0.) for i in range(3)]), Quaternion([g('rotation_quaternion', i, float(i == 0)) for i in range(4)]).normalized(), Vector((1, 1, 1)))
    return B
Fig._clip = fast
def mixed(s, clip, f, clip2=None, f2=0, k=0., fingers=None, fk=1.):
    def blend(a, b, k): la, qa, _ = a.decompose(); lb, qb, _ = b.decompose(); return Matrix.LocRotScale(la.lerp(lb, k), qa.slerp(qb, k), Vector((1, 1, 1)))
    B = s._clip(clip, f)
    if clip2 and k > 0: Q = s._clip(clip2, f2); B = {b: blend(m, Q[b], k) for b, m in B.items()}
    if fingers: Q = s._clip(*fingers); B.update({b: blend(B[b], m, fk) for b, m in Q.items() if any(x in b for x in ('index', 'middle', 'ring', 'pinky', 'thumb'))})
    for b, m in B.items(): s.arm.pose.bones[b].matrix_basis = m
    s.up(); return s
Fig.pose = mixed
def fear(s, k=1., jaw=9.):
    """The sculpted mouths want to grin. For the film the corners go down and in, so that an open mouth is a round one"""
    for i in 'LR': s.arm.pose.bones['mouth_' + i].matrix_basis = s.arm.pose.bones['brow_' + i].matrix_basis = Matrix.Identity(4)
    s.up(); s.turn(jaw=(jaw * k, 0, 0)); w = {'captain': (.038, -.060), 'pip': (.032, -.054), 'oda': (.013, -.030), 'doc': (.018, -.03)}[s.who]
    for i, d in (('L', 1), ('R', -1)): s.shift(**{'mouth_' + i: (d * w[0] * k, w[1] * k, -.004 * k), 'brow_' + i: (0, .020 * k, 0)}); s.turn(**{'brow_' + i: (0, 0, d * 15 * k), 'lid_up_' + i: (-15 * k, 0, 0), 'lid_lo_' + i: (9 * k, 0, 0)})
    return s
Fig.fear = fear
def lids(s, k):
    for i in 'LR': s.turn(**{'lid_up_' + i: (62 * k, 0, 0), 'lid_lo_' + i: (-22 * k, 0, 0)})
    return s
Fig.lids = lids
def grip(s, sd):
    """the hollow of the hand: its middle, the way a stick lies in it (little finger to thumb), and where the knuckles point"""
    F = ('index', 'middle', 'ring', 'pinky'); a = [s.head(f'{f}_1_{sd}') for f in F]; b = [s.head(f'{f}_2_{sd}') for f in F]; c = [(s.arm.matrix_world @ s.arm.pose.bones[f'{f}_2_{sd}'].tail) for f in F]; h = s.head('hand_' + sd); m = lambda q: sum(q, Vector()) / 4
    mid = (m(a) + m(b) + m(c)) / 3; mid = mid.lerp((m(c) + h) / 2, .25); return mid, (a[0] - a[3]).normalized(), (m(a) - mid).normalized()
def fist(s, sd, p, along, back=None, pole=(0, -1, -.4)):
    """closes the hand round a stick through p: along = the stick's way out past the thumb, back = where the knuckles point"""
    p, along = Vector(p), Vector(along).normalized(); s.reach(sd, p, pole)
    for _ in range(3):
        c, a, b = grip(s, sd); s.rot('hand_' + sd, a.rotation_difference(along).to_matrix())
        if back is not None: c, a, b = grip(s, sd); K = Vector(back); x = (b - along * b.dot(along)).normalized(); y = (K - along * K.dot(along)).normalized(); s.rot('hand_' + sd, Matrix.Rotation(math.atan2(along.dot(x.cross(y)), x.dot(y)), 3, along))
        c = grip(s, sd)[0]; w = s.W('hand_' + sd).to_3x3().normalized(); s.reach(sd, s.head('hand_' + sd) + (p - c), pole); s.rot('hand_' + sd, w @ s.W('hand_' + sd).to_3x3().normalized().inverted())
    b = 'thumb_2_' + sd; a = s.arm.matrix_world @ s.arm.pose.bones[b].tail - s.head(b); t = s.arm.matrix_world @ s.arm.pose.bones['middle_2_' + sd].tail - s.head(b); s.rot(b, Quaternion().slerp(a.rotation_difference(t), .8).to_matrix())      # the thumb closes over the fingers
    m = (grip(s, sd)[0] - p).length; m > .012 and print('Error: fist', s.who, sd, 'misses by %.3f' % m, flush=True); return s
Fig.fist = fist
def sway(f, T, k=.6, lag=.22, x=0.):
    """She rolls; they feel it a moment later: hips go with the deck, the back stays upright"""
    a = roll(T - lag) * k; f.turn(spine=(x - pitch(T - lag) * k, 0, -a * .6), chest=(0, 0, -a * .35), neck=(0, 0, -a * .2)); return f

def aim(o, eye, to, mm=50., roll=0., focus=None, f=2.8):
    """as in stage.py, but in a way that can be blurred"""
    q = (BL(to) - BL(eye)).to_track_quat('-Z', 'Y') @ Quaternion((0, 0, 1), math.radians(roll)); o.matrix_basis = Matrix.LocRotScale(BL(eye), q, None); c = o.data; c.lens = mm; c.dof.use_dof = focus is not None
    if focus is not None: c.dof.focus_distance = focus if np.isscalar(focus) else (BL(focus) - BL(eye)).length; c.dof.aperture_fstop = f; c.dof.aperture_blades = 0
    bpy.context.view_layer.update(); return o
def local(root, p): return root.matrix_world @ BL(p)
def way(root, v): return (root.matrix_world.to_3x3() @ BL(v)).normalized()
def stick(e, p, along, face, slide=.10, k=1.):
    """the spoon in the world: bowl towards along, its hollow towards face, held slide metres below its middle"""
    z = Vector(along).normalized(); f = Vector(face); y = (f - z * f.dot(z)).normalized(); x = z.cross(y); M = Matrix((np.array([x, y, z]).T @ C3.T * k).tolist()).to_4x4(); M.translation = Vector(p) + z * slide; e.matrix_world = M; return e
def stride(f, clip, n, t, pace=1., ph=0., **k):
    """a running clip at its own ground speed times pace; ph in clip frames. The left foot lands at 0, the right one at n / 2"""
    return f.pose(clip, 1 + (30 * pace * t + ph) % n, **k)
def lift(f, b):
    """how far a bone looks up, in degrees"""
    return math.degrees(math.asin(max(-1, min(1, f.fwd(b, f.R()).z))))
def gaze(f, p, neck=.35, head=.55, up=40, side=45):
    """look, but no further than a neck goes: up degrees back from the chest and side degrees round"""
    e = (f.head('eye_L') + f.head('eye_R')) / 2; d = f.R().inverted() @ (Vector(p) - e); g = BL((0, 0, 1)); s_ = BL((1, 0, 0)); flat = Vector((d.x, d.y, 0)); a = math.atan2(flat.dot(s_), flat.dot(g)); a = max(-math.radians(side), min(math.radians(side), a)); h = math.degrees(math.atan2(d.z, flat.length)); h = math.radians(min(h, lift(f, 'chest') + up + 12)); f.look(e + f.R() @ ((g * math.cos(a) + s_ * math.sin(a)) * math.cos(h) + Vector((0, 0, math.sin(h)))) * 6, neck, head)
    over = lift(f, 'head') - lift(f, 'chest') - up
    if over > 0: f.turn(head=(over, 0, 0))
    return lift(f, 'head') - lift(f, 'chest')
def falls(n, pace, ph, L):
    """the moments of the footfalls within L seconds"""
    return sorted(round((j * n / 2 - ph) / 30 / pace, 3) for j in range(99) if 0 <= (j * n / 2 - ph) / 30 / pace < L)

# ---------------------------------------------------------------- a scene that is set again for every moment
class Film:
    def __init__(s, shot): s.shot = shot; s.T0 = START[shot] / FPS; s.loose = []; s.on = True
    def dyn(s, o): s.loose.append(o); return o
    def wipe(s):
        for o in s.loose:
            try: me = o.data; bpy.data.objects.remove(o); me.users or bpy.data.meshes.remove(me)
            except ReferenceError: pass
        s.loose = []
def quads(name, V, F, m, par=None, smooth=True, attrs=None, bl=False):
    """a mesh from arrays, without a list in between"""
    V = np.asarray(V, np.float32).reshape(-1, 3); V = V if bl else (V @ C3.T.astype(np.float32)); F = np.asarray(F, np.int32); n, k = F.shape; me = bpy.data.meshes.new(name); me.vertices.add(len(V)); me.vertices.foreach_set('co', V.ravel()); me.loops.add(n * k); me.loops.foreach_set('vertex_index', F.ravel()); me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n * k, k, dtype=np.int32)); me.update(calc_edges=True); me.materials.append(m); m.cycles.emission_sampling = 'NONE'
    if smooth: me.shade_smooth()
    for a, v in (attrs or {}).items(): q = me.attributes.new(a, 'FLOAT', 'POINT'); q.data.foreach_set('value', np.asarray(v, np.float32).ravel())
    return link(bpy.data.objects.new(name, me), par)
class Sea:
    """one grid that is moved, not made again"""
    def __init__(s, level=-2.7, k=1., mid=(0, 0), extra=None, size=260., n=460, hull=True, col='#0a1c24', foam=1., gather=2.1):
        r = np.linspace(-1, 1, n); r = np.sign(r) * abs(r) ** gather * size; s.x, s.z = np.meshgrid(r + mid[0], r + mid[1]); s.level, s.k, s.extra, s.hull, s.gap = level, k, extra, hull, 0.; i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1].ravel(); s.F = np.stack([i, i + 1, i + n + 1, i + n], 1); s.o = None; s.m = water(col, foam)
    def at(s, T):
        x, z, k = s.x, s.z, s.k; y = swell(x, z, T, k); lit = np.zeros_like(y); fx = 0.; xx = x; y0 = y
        if s.extra: xx, y, lit, fx = s.extra(x, z, y, T)
        gz, gx = np.gradient(y, z[:, 0], x[0]); st = np.hypot(gx, gz); f = smooth(y0, .45 * k, 1.6 * k) * .8 + smooth(st, .55, 1.3) * .5
        if s.hull: half = np.interp(z, [-18, -14, 6, 11, 14.5], [2.6, 3.5, 3.6, 2.2, .1]); ins = (abs(x) < half) & (z > -17.6) & (z < 14.3) & (abs(z + 3) >= s.gap); y = np.where(ins, np.minimum(y, -3.2 - s.level), y); f = f + np.exp(-np.maximum(abs(x) - half, 0) * 1.1) * ((z > -19) & (z < 16)) * .9
        P = np.stack([xx, y + s.level, z], -1)
        if s.o is None: s.o = quads('sea', P, s.F, s.m, attrs=dict(foam=f + fx, lit=lit))
        else: me = s.o.data; me.vertices.foreach_set('co', (P.reshape(-1, 3) @ C3.T).astype(np.float32).ravel()); me.attributes['foam'].data.foreach_set('value', (f + fx).astype(np.float32).ravel()); me.attributes['lit'].data.foreach_set('value', lit.astype(np.float32).ravel()); me.update()
def rain_at(film, cam, T, n=1500, slant=(.20, 0), near=1.2, far=26., seed=3, glow=.30, length=1., thick=1., speed=11.):
    """falling, not standing: each streak as long as the shutter sees it"""
    R = np.random.default_rng(seed); S = cam.data; hw = S.sensor_width / 2 / S.lens; d = near * (far / near) ** R.uniform(size=n); X, Y = 2.5 * hw * d, 1.6 * hw * d; L = R.uniform(.22, .42, n) * length; v = speed * R.uniform(.9, 1.1, n); y = (R.uniform(0, 1, n) * Y - v * T) % Y - Y / 2; x = (R.uniform(0, 1, n) * X + slant[0] * v * T) % X - X / 2; w = (.0011 + .00042 * d) * thick * R.uniform(.6, 1.4, n)
    a = np.stack([x, y, -d], -1); b = a + np.array([slant[0], -1, slant[1]]) * L[:, None]; o = np.stack([w, w * 0, w * 0], -1); P = np.stack([a - o * .2, a + o * .2, b + o, b - o], 1); q = film.dyn(quads('rain', P, np.arange(4 * n).reshape(-1, 4), plain('rain', '#aebfcc', glow=glow * .62, alpha=.30), cam, False, bl=True)); q.visible_shadow = q.visible_diffuse = q.visible_glossy = False
_ico = None
def drops(film, P, V, size, par=None, k=1.):
    """drops at P flying with V, drawn out along their way by the shutter"""
    global _ico
    if _ico is None: import bmesh; b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=1, radius=1); _ico = np.array([q.co[:] for q in b.verts]), np.array([[q.index for q in g.verts] for g in b.faces]); b.free()
    cam = bpy.context.scene.camera.matrix_world.translation; W = P @ C3.T if par is None else (P @ C3.T) @ np.array(par.matrix_world.to_3x3()).T + np.array(par.matrix_world.translation); ok = np.linalg.norm(W - np.array(cam), axis=1) > 1.3 * drops.near; P, V, size = P[ok], V[ok], np.broadcast_to(size, len(P))[ok]
    if not len(P): return
    B, F = _ico; sp = np.linalg.norm(V, axis=1)[:, None]; d = V / (sp + 1e-6); size = np.broadcast_to(size, len(P)); st = np.minimum(sp / 48 / np.maximum(size[:, None], 1e-4), 8) * k; q = B[None] * size[:, None, None]; q = P[:, None] + q + d[:, None] * ((q * d[:, None]).sum(-1, keepdims=True) * st[:, None])
    return film.dyn(quads('spray', q, (F[None] + len(B) * np.arange(len(P))[:, None, None]).reshape(-1, 3), bpy.data.materials.get('drop') or water_drop(), par))
drops.near = 1.      # nothing flies closer to the lens than this
def burst(film, t, at, n=300, v=2., up=3., size=.008, seed=1, par=None, way=(0, 0, 0), floor=-9., g=9.8, spread=(1, .4, 1), late=.05):
    """water thrown at t = 0 from one place, and what gravity does with it"""
    if t <= 0: return
    R = np.random.default_rng(seed); u = R.normal(size=(n, 3)) * v * np.array(spread); u[:, 1] += up * R.uniform(0, 1, n) ** 1.4; u += np.array(way) * R.uniform(.3, 1, n)[:, None]; tau = t - R.uniform(0, late, n); s = size * R.lognormal(0, .5, n); P = np.array(at) + R.normal(size=(n, 3)) * .05 + u * tau[:, None]; P[:, 1] -= .5 * g * tau ** 2; V = u.copy(); V[:, 1] -= g * tau; ok = (tau > 0) & (P[:, 1] > floor); return drops(film, P[ok], V[ok], s[ok], par)
def splinters(film, t, at, n=200, v=2., up=3., size=.14, seed=2, par=None, way=(0, 0, 0), floor=.02, g=9.8, spread=(1, .6, 1), chunk=1.):
    """broken wood in the air, turning over, until it lies"""
    if t <= 0: return
    R = np.random.default_rng(seed); u = R.normal(size=(n, 3)) * v * np.array(spread); u[:, 1] = abs(u[:, 1]) + up * R.uniform(0, 1, n); u += np.array(way) * R.uniform(.3, 1, n)[:, None]; V, F = [], []
    for i in range(n):
        q, f = shard(np.zeros(3), (0, 1, 0), size * R.lognormal(0, .7), size * chunk * R.uniform(.05, .15), R, .1 / chunk); q = np.array(q); y0 = at[1] - floor; land = (u[i, 1] + math.sqrt(u[i, 1] ** 2 + 2 * g * max(y0, 0))) / g; tt = min(t, land); p = np.array(at) + u[i] * tt; p[1] -= .5 * g * tt * tt; ax = R.normal(size=3); ax /= np.linalg.norm(ax); an = R.uniform(0, 6.3) + R.uniform(5, 19) * tt
        K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]]); q = q @ (np.eye(3) + math.sin(an) * K + (1 - math.cos(an)) * K @ K).T; c = q.mean(0); q = (q - c) * [1, max(1 - (t - tt) * 11, .10), 1] + [0, .02, 0] + c * (t <= tt) + p; F += [tuple(c + len(V) for c in x) for x in f]; V += list(q)
    o = mesh('splinters', [tuple(v) for v in V], F, paintwood('bits', True), par); return film.dyn(o)
@memo
def mistpaint(col, glow, noise):
    m = bpy.data.materials.new('mist'); m.use_nodes = True; n = N(m); uv = n.n('ShaderNodeUVMap').outputs[0]; c = n.n('ShaderNodeVectorMath', {0: uv, 1: (.5, .5, 0)}, operation='DISTANCE').outputs['Value']; A = lambda k: n.n('ShaderNodeAttribute', attribute_name=k).outputs['Fac']; q = A('turn'); p = n.n('ShaderNodeVectorMath', {0: uv, 1: n.n('ShaderNodeCombineXYZ', {0: q, 1: q, 2: q}).outputs[0]}, operation='ADD').outputs[0]; f = n.mul(n.mul(n.step(c, .5, .05), n.step(n.noise(p, (noise,) * 3, 6, .62), .28, .80)), A('a'))
    s = n.n('ShaderNodeEmission', {0: lin(col), 1: glow}).outputs[0] if glow else n.n('ShaderNodeMixShader', {0: .5, 1: n.n('ShaderNodeBsdfTranslucent', {0: lin(col)}).outputs[0], 2: n.n('ShaderNodeBsdfDiffuse', {0: lin(col)}).outputs[0]}).outputs[0]; n.n('ShaderNodeOutputMaterial', {0: n.n('ShaderNodeMixShader', {0: f, 1: n.n('ShaderNodeBsdfTransparent').outputs[0], 2: s}).outputs[0]}); return m
def mist(film, cam, P, size, alpha, col='#a9b9c4', glow=0., seed=0, noise=3.6):
    """spray, smoke and dust as soft cards in the world, turned to the lens; each has its own strength"""
    P = np.asarray(P, float).reshape(-1, 3); n_ = len(P)
    if not n_: return
    size = np.broadcast_to(size, n_); alpha = np.broadcast_to(alpha, n_); bpy.context.view_layer.update(); M = cam.matrix_world.to_3x3(); u, v = np.array(M.col[0]), np.array(M.col[1]); R = np.random.default_rng(seed); a = R.uniform(0, 6.28, n_); P = P @ C3.T; U = (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v) * size[:, None]; Q = (-np.sin(a)[:, None] * u + np.cos(a)[:, None] * v) * size[:, None]; V = np.stack([P - U - Q, P + U - Q, P + U + Q, P - U + Q], 1)
    o = film.dyn(quads('mist', V, np.arange(4 * n_).reshape(-1, 4), mistpaint(col, glow, noise), None, False, dict(a=np.repeat(alpha, 4), turn=np.repeat(np.arange(n_) * 1.37, 4)), True)); l = o.data.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', np.tile([0, 0, 1, 0, 1, 1, 0, 1], n_).astype(np.float32)); o.visible_shadow = False; return o
def smoke(film, cam, t, at, n=30, v=(0, 1, 0), wild=.6, size=(.3, 1.2), life=2., alpha=.4, seed=1, rate=None, **k):
    """puffs that rise, spread and thin out; all at once at t = 0, or rate a second from then on"""
    if t <= 0: return
    R = np.random.default_rng(seed); born = np.arange(n) / rate if rate else R.uniform(0, .12, n); a = t - born; u = R.normal(size=(n, 3)) * wild + np.array(v); sl = (1 - np.exp(-1.8 * np.maximum(a, 0))) / 1.8; P = np.array(at) + R.normal(size=(n, 3)) * size[0] * .5 + u * sl[:, None]; q = np.clip(a / life, 0, 1); s = size[0] + (size[1] - size[0]) * (1 - (1 - q) ** 2); ok = (a > 0) & (a < life); return mist(film, cam, P[ok], s[ok], (alpha * (1 - q) ** 1.5 * np.clip(a / .06, 0, 1))[ok], seed=seed, **k)
class Flash:
    """the lightning's hand on the sky and on its lamps: strikes = (time, strength), flickering as it does"""
    def __init__(s, *strikes, floor=.02): s.k = strikes; s.floor = floor; s.lamps = []; s.node = None
    def sky(s, at=(0, .3, 1), wide=4., gain=10., **k):
        sky(.02, 7.7772, at, wide, **k); s.gain = gain
        for x in bpy.context.scene.world.node_tree.nodes:
            if x.type == 'MATH':
                for i in x.inputs[:2]:
                    if not i.is_linked and any(abs(i.default_value - c) < 1e-3 for c in (7.7772, 3.8886)): s.node = i; s.half = i.default_value / 7.7772
        assert s.node, 'the sky has no flash to turn'; return s
    def lamp(s, o, base=0.): s.lamps.append((o, o.data.energy, base)); return o
    def value(s, t):
        v = s.floor
        for a, p in s.k:
            u = t - a
            if u >= 0: v += p * (math.exp(-u * 26) + .75 * math.exp(-max(u - .085, 0) * 13) * (u > .085) + .5 * math.exp(-max(u - .21, 0) * 6) * (u > .21)) * (.9 + .1 * math.sin(u * 190))
        return v
    def at(s, t):
        v = s.value(t)
        if s.node: s.node.default_value = s.gain * s.half * max(v, 0)
        for o, e, b in s.lamps: o.data.energy = e * (b + v)
        return v

# ---------------------------------------------------------------- motion blur: the scene a little before and a little after, the shutter between
def snap(): return {o.name: (o.matrix_basis.copy(), {b.name: b.matrix_basis.copy() for b in o.pose.bones} if o.type == 'ARMATURE' else None) for o in bpy.context.scene.objects}
def differ(a, b): return max(abs(x - y) for r, q in zip(a, b) for x, y in zip(r, q)) > 1e-5
def blurkeys(A, B):
    """keys at 0 and 2 for whatever moved; the picture is taken at 1"""
    done = set()
    def key(x, m0, m1):
        l0, q0, s0 = m0.decompose(); l1, q1, s1 = m1.decompose(); q1 = -q1 if q0.dot(q1) < 0 else q1
        for f, l, q, s in ((0, l0, q0, s0), (2, l1, q1, s1)): x.location, x.rotation_quaternion, x.scale = l, q, s; x.keyframe_insert('location', frame=f); x.keyframe_insert('rotation_quaternion', frame=f)
    for n, (m, p) in B.items():
        o = bpy.data.objects.get(n)
        if o is None or n not in A: continue
        if differ(A[n][0], m): key(o, A[n][0], m); done.add(n)
        for b, q in (p or {}).items():
            if differ(A[n][1][b], q): key(o.pose.bones[b], A[n][1][b], q); done.add(n)
    for n in done:
        for f in bpy.data.objects[n].animation_data.action.fcurves:
            for k in f.keyframe_points: k.interpolation = 'LINEAR'
    return done
def setup(k, spp, grey):
    S = bpy.context.scene; S.render.engine = 'CYCLES'; C = S.cycles; C.device = 'CPU'; S.render.threads_mode = 'FIXED'; S.render.threads = 1 if grey else 3; C.samples = spp; C.use_adaptive_sampling = not grey; C.adaptive_threshold = .10; C.adaptive_min_samples = min(6, spp); C.use_denoising = True; C.denoiser = 'OPENIMAGEDENOISE'; C.denoising_input_passes = 'RGB_ALBEDO_NORMAL'; C.max_bounces = 1 if grey else 3; C.diffuse_bounces = 1; C.glossy_bounces = 1; C.transmission_bounces = 0; C.transparent_max_bounces = 128; C.sample_clamp_indirect = 2; C.sample_clamp_direct = 20; C.caustics_reflective = C.caustics_refractive = False; S.render.use_persistent_data = True
    S.render.resolution_x, S.render.resolution_y, S.render.resolution_percentage = int(W * k) // 2 * 2, int(H_ * k) // 2 * 2, 100; S.render.image_settings.file_format = 'PNG'; S.render.use_motion_blur = not grey; S.render.motion_blur_shutter = 2.; S.render.motion_blur_position = 'CENTER'
    S.world.cycles.sampling_method = 'MANUAL'; S.world.cycles.sample_map_resolution = 128 if grey else 512; C.use_light_tree = False      # the sky changes in every picture, its light need not be measured finely
    for m in bpy.data.materials: m.cycles.emission_sampling = 'NONE'
    if grey: S.render.use_simplify = True; S.cycles.texture_limit_render = '256'
def run(shot, make, outdir, k, spp, grey=False, only=None):
    """frames on disk, those that exist are left alone. The dynamic things are made once per frame (film.on), the rest is set for both ends of the shutter"""
    os.makedirs(outdir, exist_ok=True); name = lambda f: f'{outdir}/{shot}_{f:03d}.png'; fr = [f for f in (range(LEN[shot]) if only is None else only) if not os.path.exists(name(f))]
    if not fr: return
    open_stock(); film = Film(shot); at = make(film); setup(k, spp, grey); S = bpy.context.scene; t0 = time.time()
    for o in S.objects:
        m = o.matrix_basis.copy(); o.rotation_mode = 'QUATERNION'; o.matrix_basis = m
        for x in o.modifiers:
            if x.type == 'ARMATURE': x.show_viewport = False      # the skin only has to follow in the picture, not at every step of a pose
    for f in fr:
        a = time.time(); t = f / FPS; held = set(); film.wipe()
        if not grey: film.on = False; at(t - 1 / 96); A = snap()
        film.on = True; at(t if grey else t + 1 / 96)
        if not grey: held = blurkeys(A, snap())
        b = time.time(); S.frame_set(1); S.render.filepath = f'{outdir}/part_{shot}.png'; bpy.ops.render.render(write_still=True); os.rename(S.render.filepath, name(f))
        for n in held:
            o = bpy.data.objects.get(n)
            if o: x = o.animation_data.action; o.animation_data_clear(); bpy.data.actions.remove(x)
        print('FRAME', shot, f, 'scene %.1f render %.1f' % (b - a, time.time() - b), flush=True)
    print('SHOT', shot, len(fr), 'frames %.0f s' % (time.time() - t0), flush=True)
