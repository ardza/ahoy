"""Things only the trailer needs, built up close: the mast that breaks, its torn sail, the crack in the wood, the rope that parts, splinters."""
from stage import *
import bmesh
def paintwood(name, raw=False, wetk=.35):
    """the game's red-brown mast, sharp enough to stand a hand's breadth from it. Attribute raw = pale broken wood, char = scorched"""
    m = bpy.data.materials.new('hero_' + name); m.use_nodes = True; n = N(m); p = n.n('ShaderNodeTexCoord').outputs['Object']; g = n.noise(p, (16, 16, .9), 4, .55); f = n.noise(p, (70, 70, 3.), 4, .6); b = n.noise(p, (2.2, 2.2, .5), 3); r = n.n('ShaderNodeAttribute', attribute_name='raw').outputs['Fac']; ch = n.n('ShaderNodeAttribute', attribute_name='char').outputs['Fac']
    c = n.ramp(n.add(n.mul(g, .75), n.mul(b, .25)), [(.28, lin('#3a2016')), (.46, lin('#6e3f26')), (.60, lin('#8a5530')), (.78, lin('#a86f3f'))]); c = n.mix(n.step(f, .60, .74), c, lin('#2a1710')); w = n.ramp(n.add(n.mul(f, .7), n.mul(g, .3)), [(.3, lin('#a8763f')), (.5, lin('#dcae6c')), (.7, lin('#f0cf93'))]); c = n.mix(1. if raw else r, c, w); c = n.mix(ch, c, lin('#0b0706'))
    hot = n.n('ShaderNodeAttribute', attribute_name='hot').outputs['Fac']; q = n.n('ShaderNodeBsdfPrincipled', {'Base Color': c, 'Emission Color': lin('#ff6a1c'), 'Emission Strength': n.mul(hot, 9.), 'Roughness': n.add(wetk, n.mul(r, .3)), 'Normal': n.n('ShaderNodeBump', {'Height': n.add(n.mul(g, .6), n.mul(f, .4)), 'Distance': .012}).outputs[0]}); n.n('ShaderNodeOutputMaterial', {0: q.outputs[0]}); return m
def shard(P0, d, L, w, R, bend=.15):
    """one long splinter: a tapering, slightly bent wedge. Returns vertices and faces"""
    d = np.array(d, float); d /= np.linalg.norm(d); a = np.cross(d, R.normal(size=3)); a /= np.linalg.norm(a); b = np.cross(d, a); V = []; k = 5
    for i in range(k + 1): t = i / k; s = w * (1 - t ** 1.6) * (.8 + .4 * R.uniform()) + 1e-4; c = P0 + d * L * t + a * bend * L * t * t; V += [c + a * s, c + b * s * .35, c - a * s * .8, c - b * s * .45]
    F = [(i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j) for i in range(k) for j in range(4)] + [(3, 2, 1, 0)]; return V, F
def shards(L, m, par=None):
    V, F = [], []
    for v, f in L: F += [tuple(q + len(V) for q in x) for x in f]; V += list(v)
    return mesh('shards', V, F, m, par, False)
def bits(at, n, r, dir=(0, 0, 0), size=.12, seed=2, m=None, par=None):
    """splinters in the air"""
    R = np.random.default_rng(seed); return shards([shard(np.array(at) + np.array(dir) * R.uniform(0, 1) + R.normal(size=3) * r, R.normal(size=3), size * R.lognormal(0, .7), size * R.uniform(.05, .16), R, .1) for _ in range(n)], m or paintwood('bits', True), par)
def tube(P, r, m, par=None, k=7, name='tube'):
    P = np.asarray(P, float); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9; u = np.cross(T, (.13, .2, .97)); u /= np.linalg.norm(u, axis=1)[:, None] + 1e-9; v = np.cross(T, u); an = np.linspace(0, 2 * np.pi, k, endpoint=False); r = np.broadcast_to(r, len(P))[:, None, None]; V = P[:, None] + r * (np.cos(an)[None, :, None] * u[:, None] + np.sin(an)[None, :, None] * v[:, None]); F = [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(P) - 1) for j in range(k)]; return mesh(name, V.reshape(-1, 3), F, m, par)
def hemp(): 
    m = bpy.data.materials.new('hemp'); m.use_nodes = True; n = N(m); p = n.n('ShaderNodeTexCoord').outputs['Object']; c = n.ramp(n.noise(p, (60, 60, 60), 3), [(.3, lin('#4a3a28')), (.55, lin('#8d7654')), (.75, lin('#b9a682'))]); q = n.n('ShaderNodeBsdfPrincipled', {'Base Color': c, 'Roughness': .7}); n.n('ShaderNodeOutputMaterial', {0: q.outputs[0]}); return m
def curl(a, d, L, sag, w, seed, n=60):
    """a loose rope end whipping away from a"""
    R = np.random.default_rng(seed); t = np.linspace(0, 1, n); d = np.array(d, float); q = R.normal(size=3); e = np.cross(d, q); e /= np.linalg.norm(e); f = np.cross(d / np.linalg.norm(d), e); ph = R.uniform(0, 6); return np.array(a) + d[None] * (L * t)[:, None] + (w * t ** 1.2 * (np.sin(7 * t * (1 + t) + ph) - np.sin(ph) * (1 - t)))[:, None] * e + (w * t ** 1.2 * np.cos(6 * t * (1 + t) + ph))[:, None] * f - np.array([0, 1, 0]) * (sag * t * t)[:, None]
CUT = 1.45
def canvas():
    m = bpy.data.materials.new('canvas'); m.use_nodes = True; n = N(m); a = n.n('ShaderNodeAttribute', attribute_name='hole').outputs['Fac']; uv = n.n('ShaderNodeUVMap').outputs[0]; s = n.n('ShaderNodeSeparateXYZ', {0: uv}); fr = n.m('FRACT', n.mul(s.outputs[0], 9.)); seam = n.m('SUBTRACT', 1., n.step(n.m('ABSOLUTE', n.m('SUBTRACT', fr, .5)), .0, .035)); st = n.noise(uv, (5, 3, 1), 5, .6); wv = n.noise(uv, (900, 60, 1), 2); c = n.ramp(n.add(n.mul(st, .8), n.mul(wv, .2)), [(.3, lin('#6d614f')), (.5, lin('#a59678')), (.7, lin('#c9bb98'))]); c = n.mix(n.mul(seam, .55), c, lin('#3b3227'))
    edge = n.step(a, .40, .5); c = n.mix(n.m('SUBTRACT', 1., n.step(a, .5, .60)), c, lin('#d6cbb0')); bp = n.n('ShaderNodeBump', {'Height': n.add(st, seam), 'Distance': .04}).outputs[0]; b = n.n('ShaderNodeMixShader', {0: .42, 1: n.n('ShaderNodeBsdfDiffuse', {0: c, 'Normal': bp}).outputs[0], 2: n.n('ShaderNodeBsdfTranslucent', {0: c, 'Normal': bp}).outputs[0]}).outputs[0]; n.n('ShaderNodeOutputMaterial', {0: n.n('ShaderNodeMixShader', {0: n.m('GREATER_THAN', a, .5), 1: n.n('ShaderNodeBsdfTransparent').outputs[0], 2: b}).outputs[0]}); return m
def sail(par, drop=6.2, blow=2.2, lift=0., t=0., rip=.75, seed=4):
    """the whole sail as she carried it, now in ribbons: long tears from the foot, holes, loose cloth. blow = belly, lift = how far the foot streams up and out"""
    R = np.random.default_rng(seed); nu, nv = 420, 300; u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv)); a, b = np.array([-3.45, 9.35 - CUT, .72]), np.array([3.35, 10.15 - CUT, .72]); hole = np.ones_like(u)
    nz = sum(np.sin(v * k * 6.28 + p) / k * .5 for k, p in ((3, .2), (7, 1.1), (17, 2.), (41, .5)))
    split = np.zeros_like(u); 
    for i, (c, top) in enumerate(((.13, .45), (.27, .12), (.40, .62), (.545, .20), (.66, .5), (.80, .08), (.92, .55))):
        w = np.maximum(v - top, 0) ** 1.25 * (.055 + .05 * R.uniform()) * rip / .75; d = abs(u - (c + .012 * nz * (1 + i % 3 * .4) + .03 * np.sin(v * 5 + i))); hole = np.minimum(hole, .5 + (d - w) * 14 * (v > top) + 1. * (v <= top)); split += np.where(u > c, 1, 0)
    foot = .97 - .22 * (np.sin(split * 2.4) * .5 + .5) - .05 * nz * 0 + .03 * np.sin(u * 90) + .02 * np.sin(u * 230 + 1); hole = np.minimum(hole, .5 + (foot - v) * 9)
    for _ in range(9): cu, cv, r = R.uniform(.05, .95), R.uniform(.15, .8), R.uniform(.015, .05); an = np.arctan2((v - cv) * .8, u - cu); hole = np.minimum(hole, .5 + (np.hypot(u - cu, (v - cv) * .8) - r * (1 + .3 * np.sin(5 * an + cv * 9) + .15 * np.sin(11 * an))) * 14)
    ph = split * 1.7; loose = np.clip(v - .1, 0, 1); P = a + (b - a) * u[..., None]; flap = np.sin(5.2 * v - 9 * t + ph) * loose * .55 + np.sin(11 * v - 14 * t + 2 * ph) * loose ** 2 * .22; belly = blow * np.sin(np.pi * np.clip(v * .62, 0, 1)) * (1 - .55 * (2 * u - 1) ** 2); P = P + np.stack([.35 * np.sin(ph * 1.3) * loose + .12 * np.sin(9 * v + ph), -drop * (v - .5 * lift * v * v), belly + flap + lift * drop * .75 * v * v + .10 * np.sin(u * 56) * (1 - v) ** 3], -1)
    sail.cloth = u, v, split, a, b      # what the moving version needs to hang it again
    i = np.arange((nv - 1) * nu).reshape(nv - 1, nu)[:, :-1].ravel(); o = mesh('sail', P.reshape(-1, 3), np.stack([i, i + 1, i + nu + 1, i + nu], 1), canvas(), par); q = o.data.attributes.new('hole', 'FLOAT', 'POINT'); q.data.foreach_set('value', hole.ravel().astype(np.float32)); l = o.data.uv_layers.new(name='UVMap'); vi = np.zeros(len(o.data.loops), int); o.data.loops.foreach_get('vertex_index', vi); l.data.foreach_set('uv', np.stack([u.ravel()[vi], v.ravel()[vi]], 1).ravel().astype(np.float32)); return o
def broken_mast(root, base=(0, 0, -3), stump=True, sailkw=None, lines=True, crown=(0, 0, -1)):
    """the upper mast, broken off at the height of a chest; its empty is the hinge. Turn that to let it fall"""
    e = empty(root); e.matrix_local = mat((base[0], base[1] + CUT, base[2])); raw = paintwood('raw', True)
    for s in ('ship_mast', 'nest'):
        o = bpy.data.objects['ship_mast/' + s]; me = o.data.copy(); b = bmesh.new(); b.from_mesh(me); bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(0, 0, CUT), plane_no=(0, 0, 1), clear_inner=True); b.to_mesh(me); b.free(); me.transform(Matrix.Translation((0, 0, -CUT))); link(bpy.data.objects.new('brk', me), e)
    R = np.random.default_rng(8); L = []
    for i in range(46): an = R.uniform(0, 6.28); r = .30 * math.sqrt(R.uniform()); L.append(shard(np.array([r * np.cos(an), .10, r * np.sin(an)]), (R.normal() * .16, -1, R.normal() * .16), R.uniform(.25, .95), R.uniform(.03, .075), R, .05))
    shards(L, raw, e)
    if stump:
        put('ship_mast_stump', base, par=root); L = []
        for i in range(34): an = R.uniform(0, 6.28); r = .27 * math.sqrt(R.uniform()); L.append(shard(np.array(base) + [r * np.cos(an), CUT - .15, r * np.sin(an)], (R.normal() * .2, 1, R.normal() * .2), R.uniform(.2, .7), R.uniform(.03, .07), R, .06))
        shards(L, raw, root)
    if sailkw is not None: sail(e, **sailkw)
    if lines:
        h = hemp()
        for i, (a, d, l, sg, w) in enumerate((((-3.4, 7.9, .5), (-.5, -.4, .5), 4.2, 1.6, .5), ((3.4, 8.7, .5), (.7, -.3, .3), 4.6, 1.2, .6), ((-.3, 6.7, 0), (-.9, -.5, .2), 5.5, 1., .5), ((.3, 6.7, 0), (.8, -.6, -.1), 5.5, .8, .6), ((0, 9.2, 0), (.2, -.2, -.9), 5., 1.5, .5))): tube(curl(a, d, l, sg, w, i + 3), .022, h, e)
    return e
def crackmast(par=None, y0=-.9, y1=1.1, r=.33, grow=.74, seed=6, w0=.040, nt=1100, ny=1500):
    """A hand's breadth of the mast with a crack running up it: real depth, pale torn wood on its lips, hair cracks ahead of it.
    The face at z = -r looks at the viewer; grow is how far up the crack has come"""
    R = np.random.default_rng(seed); th = np.linspace(-1.75, 1.75, nt); y = np.linspace(y0, y1, ny); T, Y = np.meshgrid(th, y); s = (Y - y0) / (y1 - y0)
    def line(p, amp, sd):
        q = np.random.default_rng(sd); g = np.zeros(ny); yy = np.linspace(0, 1, ny)
        for k in (2, 5, 11, 24, 50): pts = q.uniform(-1, 1, k * 2 + 2); g += np.interp(yy, np.linspace(0, 1, len(pts)), pts) / k ** .8
        return (p + amp * g)[:, None]
    dep = np.zeros_like(T); raw = np.zeros_like(T); lift = np.zeros_like(T)
    def crack(cen, a, b, w, deep):
        nonlocal dep, raw, lift
        q = np.clip((s - a) / (b - a), 0, 1); wd = w * np.where((s > a) & (s < b), (1 - q) ** .55 * np.minimum(1, (s - a) / .02 + (a <= 0)), 0); d = abs(T - cen) * r; jag = 1 + .30 * (2 * abs((Y * 13 + .4 * np.sin(Y * 31)) % 1 - .5) - .5) + .12 * np.sin(T * 40 + Y * 90); dep = np.maximum(dep, deep * np.clip(1 - d / (wd * jag + 1e-6), 0, 1) ** .45 * (wd > 0)); raw = np.maximum(raw, smooth(-(d - wd * 1.75 * jag), -.004, .004) * (wd > .0006)); lift += .006 * np.exp(-((d - wd * 1.3) / (wd * .9 + .002)) ** 2) * (wd > .0008) * np.clip(wd / w0, 0, 1)
    m0 = line(.05, .10, 3); crack(m0, 0, grow, w0, .15); crack(line(-.16, .07, 5) + .5 * (m0 - .05), .05, grow * .62, w0 * .42, .07); crack(line(.27, .06, 9), .16, grow * .82, w0 * .36, .06); crack(line(-.02, .05, 12) + 1.6 * np.clip(s - grow * .55, 0, 1) * -.4, grow * .5, grow * 1.13, w0 * .16, .02); crack(line(.12, .06, 15) + np.clip(s - grow * .7, 0, 1) * .8, grow * .68, grow * 1.18, w0 * .12, .02)
    rad = r - dep + lift; P = np.stack([-rad * np.sin(T), Y, -rad * np.cos(T)], -1).reshape(-1, 3); i = np.arange((ny - 1) * nt).reshape(ny - 1, nt)[:, :-1].ravel(); m = paintwood('crack', False, .5); o = mesh('crack', P, np.stack([i, i + nt, i + nt + 1, i + 1], 1), m, par)
    for k, v in (('raw', np.clip(raw, 0, 1)), ('char', smooth(dep, .012, .07) * .96), ('hot', smooth(dep, .05, .15) ** 2 * smooth(s, 0, .3) * (.4 + .6 * np.sin(Y * 60 + 9 * np.sin(Y * 23)) ** 2))): a = o.data.attributes.new(k, 'FLOAT', 'POINT'); a.data.foreach_set('value', v.ravel().astype(np.float32))
    L = []; pale = paintwood('pale', True)
    for _ in range(34):
        q = R.uniform(.02, grow * .9); j = int(q * ny); sd = R.choice([-1, 1]); w = w0 * (1 - q / grow) ** .55; t = m0[j, 0] + sd * (w * 1.05 + R.uniform(0, .012)) / r; p = np.array([-r * 1.0 * np.sin(t), y[j], -r * 1.0 * np.cos(t)]); out = np.array([-np.sin(t), 0, -np.cos(t)]); tan = np.array([-np.cos(t), 0, np.sin(t)]); L.append(shard(p - out * .012, np.array([0, R.choice([1, 1, -1]), 0]) + out * R.uniform(.12, .55) - tan * sd * R.uniform(-.25, .1), R.uniform(.05, .20), R.uniform(.004, .011), R, .12))
    shards(L, pale, par); return o, (lambda q: (lambda t: np.array([-r * np.sin(t), y0 + q * (y1 - y0), -r * np.cos(t)]))(m0[int(min(q, .999) * ny), 0]))
def band(y, par=None, r=.335, h=.075, burst=0.):
    """iron hoop; burst opens it where the crack goes through"""
    a = np.linspace(burst, 2 * np.pi - burst, 160) - np.pi / 2; pr = np.array([(0, -1), (.018, -.92), (.022, -.6), (.022, .6), (.018, .92), (0, 1)]) * [1, h / 2]; q = 1 + 1.6 * np.clip(burst * 2.5 - np.minimum(a - a[0], a[-1] - a), 0, 9); V = np.array([[(r * k + p[0]) * np.cos(t), y + p[1], (r * k + p[0]) * np.sin(t)] for t, k in zip(a, q) for p in pr]); n = len(pr); F = [(i * n + j, i * n + n + j, i * n + n + j + 1, i * n + j + 1) for i in range(len(a) - 1) for j in range(n - 1)]; m = plain('iron', '#20242a', .32, metal=.8); o = mesh('band', V, F, m, par)
    s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = .012; return o
def lashing(y, par=None, r=.335, turns=5, rr=.017):
    t = np.linspace(0, 2 * np.pi * turns, 90 * turns); m = hemp()
    for k in range(3): a = t * 9 + k * 2.094; tube(np.stack([(r + rr + .55 * rr * np.cos(a)) * np.cos(t), y + t / 6.283 * rr * 2.15 + .55 * rr * np.sin(a), (r + rr + .55 * rr * np.cos(a)) * np.sin(t)], -1), rr * .62, m, par)
def parting(par=None, L=1.5, r=.030, seed=5, gap=.05, k=1.):
    """a three-strand rope in the moment it parts: one strand still holds, two have gone, the yarns stand off like hair"""
    R = np.random.default_rng(seed); m = hemp(); x = np.linspace(-L, L, 420); tw = 2 * np.pi / .24
    for s in range(3):
        a = x * tw + s * 2.094
        if s == 0:      # the one that holds, stretched thin and straight
            q = np.exp(-(x / .17) ** 2); P = np.stack([x, r * .58 * np.cos(a) * (1 - .6 * q), r * .58 * np.sin(a) * (1 - .6 * q)], -1); tube(P, r * .60 * (1 - .52 * q), m, par, 12); strands(P, r * .6 * (1 - .52 * q), 10, m, par, R)
        else:
            for sd in (-1, 1):
                e = gap * (1 + .9 * s) * (1.3 if sd > 0 else 1); xs = np.linspace(L, e, 220); u = np.clip((.42 - xs) / .42, 0, 1); an = sd * xs * tw + s * 2.094; o = r * .58 + .20 * k * u ** 2.6 * (1 if s == 1 else .8); P = np.stack([sd * (xs + .10 * u ** 2), o * np.cos(an * (1 - .0 * u)), o * np.sin(an) + .04 * u ** 2], -1); tube(P, r * .60 * (1 - .15 * u), m, par, 12); strands(P, r * .6 * (1 - .15 * u), 10, m, par, R)
                d = P[-1] - P[-8]; d /= np.linalg.norm(d)      # the yarns, burst out of the end
                for _ in range(64): v = d + R.normal(size=3) * .42; ll = R.uniform(.05, .22); t = np.linspace(0, 1, 9)[:, None]; tube(P[-1] + R.normal(size=3) * r * .28 + v * ll * t + R.normal(size=3) * .05 * t ** 2 + np.array([0, -.02, 0]) * t ** 2, np.linspace(.0022, .0007, 9), m, par, 4)
    for _ in range(150):    # hairs along the lay
        x0 = R.uniform(-.8, .8); a = R.uniform(0, 6.28); o = np.array([0, np.cos(a), np.sin(a)]); t = np.linspace(0, 1, 6)[:, None]; tube(np.array([x0, 0, 0]) + o * r * 1.02 + (o * R.uniform(.02, .07) + np.array([R.normal() * .05, 0, 0])) * t, np.linspace(.0011, .0004, 6), m, par, 3)
def strands(P, r, n, m, par, R):
    """the yarns that a strand is laid from, as fine ridges"""
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; u = np.cross(T, (0, 0, 1.)); u /= np.linalg.norm(u, axis=1)[:, None]; v = np.cross(T, u); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    for i in range(n): a = -s * 38 + i * 2 * np.pi / n; q = P + (r * .90)[:, None] * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v); tube(q, r * .27, m, par, 5)
