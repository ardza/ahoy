"""The shark, first as a sculpt for pictures only: nothing here is exported to the game yet.
python shark.py out.jpg side|front|fin|under|bite [w h spp]      game space: x right, y up, nose along +z, origin at the middle of the body"""
import sys, os, math, models; import bpy, bmesh, numpy as np, preview as pv, look_sea
from mathutils import Matrix, Vector
from paint import N, lin
A = lambda *a: np.array(a, float); BL = pv.BL; TAU = 2 * math.pi
def link(o): bpy.context.scene.collection.objects.link(o); return o
def obj(name, P, F): me = bpy.data.meshes.new(name); me.from_pydata(pv.to_bl(np.asarray(P, float)).tolist(), [], [list(f) for f in F]); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); return link(bpy.data.objects.new(name, me))
def loft(name, rings):
    n = len(rings[0]); P = np.concatenate(rings); m = len(rings); return obj(name, P, [(i*n+j, i*n+(j+1)%n, i*n+n+(j+1)%n, i*n+n+j) for i in range(m-1) for j in range(n)] + [tuple(range(n)), tuple((m-1)*n + j for j in range(n))])
def smooth(t, x, y):
    x = np.asarray(x, float); y = np.asarray(y, float); m = np.gradient(y, x, axis=0); i = np.clip(np.searchsorted(x, t, 'right') - 1, 0, len(x) - 2); h = (x[i+1] - x[i])[:, None]; u = ((t - x[i]) / h[:, 0])[:, None]; return (2*u**3-3*u**2+1)*y[i] + (u**3-2*u**2+u)*h*m[i] + (-2*u**3+3*u**2)*y[i+1] + (u**3-u**2)*h*m[i+1]
# along the body: z, half width, top, bottom
ST = np.array([(-2.02, .06, .15, -.06), (-1.75, .10, .18, -.10), (-1.4, .19, .27, -.19), (-.9, .37, .43, -.34), (-.3, .57, .57, -.49), (.3, .70, .63, -.57), (.9, .76, .58, -.57), (1.3, .75, .47, -.52), (1.65, .665, .335, -.44), (1.90, .52, .225, -.335), (2.08, .355, .14, -.205), (2.20, .205, .08, -.115), (2.275, .085, .03, -.045)])
HARD = lambda z: float(np.interp(z, [.85, 1.45], [0, 1]))   # towards the snout the top meets the sides in an edge
EDGE = (.84, .52)
def section(z, a, w, t, b):
    """one ring of the body, a = angle from the right side over the back"""
    c, q = np.cos(a), np.sin(a); x = np.sign(c) * abs(c) ** .86 * w; y = np.where(q > 0, abs(q) ** .95 * t, abs(q) ** .80 * b); e = abs(c); lim = math.cos(math.atan2(EDGE[1], EDGE[0])); ex = np.where(e > lim, EDGE[0] + (1 - EDGE[0]) * (e - lim) / (1 - lim), EDGE[0] * e / lim); ey = np.where(e > lim, EDGE[1] * (1 - (e - lim) / (1 - lim)), 1 - (1 - EDGE[1]) * e / lim); h = HARD(z)
    return np.where(q > 0, x * (1 - h) + np.sign(c) * ex * w * h, x), np.where(q > 0, y * (1 - h) + ey * t * h, y)
def flank(z, y):
    """how far out the skin lies at this height"""
    w, t, b = smooth(np.array([float(z)]), ST[:, 0], ST[:, 1:])[0]; x, h = section(z, np.linspace(0, math.pi / 2, 60) * (1 if y >= 0 else -1), w, t, b); return float(np.interp(abs(y), abs(h), x))
def body():
    z = np.concatenate([np.linspace(-2.02, 1.8, 46), np.linspace(1.84, 2.275, 14)]); q = smooth(z, ST[:, 0], ST[:, 1:]); a = np.arange(56) / 56 * TAU
    return loft('body', [np.stack([*section(z[k], a, w, t, b), np.full(56, z[k])], 1) for k, (w, t, b) in enumerate(q)])
def fin(name, secs, side):
    """sections (centre, forward half chord, back half chord, half thickness) from root to tip; side = direction of thickness"""
    a = np.arange(28) / 28 * TAU; c, s = np.cos(a), np.sin(a); side = np.asarray(side, float); S = smooth(np.linspace(0, 1, 18), np.linspace(0, 1, len(secs)), np.array([[*q, f, b, h] for q, f, b, h in secs]))
    return loft(name, [A(cx, cy, cz) + np.where(c > 0, c * f, c * b)[:, None] * A(0, 0, 1) + (np.sign(s) * abs(s) ** .9 * h * np.where(c < 0, 1 - .5 * abs(c) ** 1.6, 1))[:, None] * side for cx, cy, cz, f, b, h in S])
def ball(name, c, r): bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=24, radius=1); o = bpy.context.object; o.name = name; o.data.transform(Matrix.Translation(BL(c)) @ Matrix.Diagonal((r[0], r[2], r[1], 1))); return o
def apply(o, kind, **kw):
    m = o.modifiers.new('m', kind); [setattr(m, k, v) for k, v in kw.items()]
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o]): bpy.ops.object.modifier_apply(modifier='m')
def boole(a, b, op='DIFFERENCE', keep=False):
    apply(a, 'BOOLEAN', object=b, operation=op, solver='EXACT')
    if not keep: bpy.data.objects.remove(b)
def soften(o, vox, it): apply(o, 'REMESH', mode='VOXEL', voxel_size=vox); apply(o, 'SMOOTH', iterations=it, factor=.5); o.data.shade_smooth()
# marks that stay, each at its own place (game space): a list of strokes, from, to, half width. All on the outside of the body, seen from the side they are on
SLASH = [((.6, .47, .62), (.6, .33, .22), .014), ((.6, .33, .22), (.6, .19, -.18), .019), ((.6, .19, -.18), (.6, .13, -.58), .013)]
def rub(x, y, z, dy, dz, n=3, gap=.05, w=.006): return [((x, y + gap * i, z - gap * .5 * i), (x, y + gap * i + dy * (1 - .2 * i), z - gap * .5 * i + dz * (1 - .2 * i)), w) for i in range(n)]
SCRAPES = [rub(.46, .19, 1.86, -.05, -.20), rub(.60, -.02, 1.44, .10, -.16), rub(.50, .36, -.02, .02, -.26), rub(-.46, .17, 1.90, .06, -.20), rub(-.66, .02, 1.40, -.08, -.18), rub(-.58, .20, .10, .05, -.28)]
def stroke(n, p, a, b, w):
    side = 1 if a[0] > 0 else -1; a, b = Vector(BL((0, *a[1:]))), Vector(BL((0, *b[1:]))); d = b - a; q = n.n('ShaderNodeVectorMath', {0: p, 1: (0, 1, 1)}, operation='MULTIPLY').outputs[0]; far = n.mul(n.step(n.mul(n.n('ShaderNodeSeparateXYZ', {0: p}).outputs[0], -side), .10, .02), 9.); q = n.n('ShaderNodeVectorMath', {0: q, 1: a}, operation='SUBTRACT').outputs[0]; t = n.n('ShaderNodeVectorMath', {0: q, 1: d / d.length_squared}, operation='DOT_PRODUCT').outputs['Value']; t = n.m('MINIMUM', n.m('MAXIMUM', t, 0.), 1.); c = n.n('ShaderNodeVectorMath', {0: d}, operation='SCALE'); n.t.links.new(t, c.inputs['Scale']); l = n.n('ShaderNodeVectorMath', {0: q, 1: c.outputs[0]}, operation='DISTANCE').outputs['Value']; return n.add(l, far), w
def hide(n, p, nrm, marks=None, fresh=False):
    z = n.n('ShaderNodeSeparateXYZ', {0: p}).outputs[2]; nz = n.n('ShaderNodeSeparateXYZ', {0: nrm}).outputs[2]
    a = n.noise(p, (1.3, 1.3, 1.3), 3); b = n.noise(p, (4, 1.6, 4), 3); hi = n.add(n.add(z, n.mul(n.m('SUBTRACT', a, .5), .30)), n.mul(nz, .10))
    top = n.ramp(n.add(n.mul(hi, .9), n.mul(n.m('SUBTRACT', b, .5), .28)), [(.0, lin('#456274')), (.30, lin('#2f4a5c')), (.62, lin('#1f3342'))], True); low = n.ramp(b, [(.3, lin('#dccba6')), (.7, lin('#f1e5c6'))], True); c = n.mix(n.step(hi, -.075, -.015), low, top)
    if marks:   # healed: a pale ridge with a darker line in it. fresh: only the dark line
        jit = n.mul(n.m('SUBTRACT', n.noise(p, (7, 7, 7), 3), .5), .060); wide = n.ramp(n.noise(p, (4.2, 4.2, 4.2), 2, off=(1, 8, 3)), [(.34, (2.4,) * 3 + (1,)), (.5, (1.1,) * 3 + (1,)), (.64, (.6,) * 3 + (1,))]); worn = n.ramp(n.noise(p, (5, 5, 5), 2, off=(7, 2, 5)), [(.35, (.35,) * 3 + (1,)), (.6, (1, 1, 1, 1))])
        for a_, b_, w in SLASH + sum(SCRAPES, []):
            l, w = stroke(n, p, a_, b_, w); l = n.mul(n.add(l, jit), wide); big = w > .012; m1 = n.step(l, w + .016, w * .6 + .006); m2 = n.step(l, w * .4 + .007, w * .1 + .002)
            if fresh: c = n.mix(n.mul(m1, .45), c, lin('#1f2c36')); c = n.mix(m2, c, lin('#10151a'))
            else: c = n.mix(n.mul(n.mul(m1, worn), .9 if big else .6), c, lin('#dccfb2') if big else lin('#a9b7b4')); c = n.mix(n.mul(m2, .55 if big else 0.), c, lin('#a08a7c'))
    return c, n.add(.52, n.mul(b, .18)), b
def skin(marks=None, fresh=False):
    m = bpy.data.materials.new('skin'); m.use_nodes = True; n = N(m); t = n.n('ShaderNodeTexCoord'); c, ro, b = hide(n, t.outputs['Object'], t.outputs['Normal'], marks, fresh); bs = n.n('ShaderNodeBsdfPrincipled', {'Base Color': c, 'Roughness': ro, 'Normal': n.n('ShaderNodeBump', {'Height': b, 'Distance': .02}).outputs[0]}); n.n('ShaderNodeOutputMaterial', {0: bs.outputs[0]}); return m
def flat(name, col, rough, metal=0.): m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = lin(col); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; return m
HINGE = (0, -.33, 1.20); lip = lambda z: float(np.interp(z, [1.0, 1.16, 1.32, 1.55, 1.85, 2.02, 2.3], [-.40, -.365, -.285, -.232, -.215, -.212, -.21]))   # corners down
ARCH = (.68, 1.10, .84)   # the bow of the lower jaw from above: half width, where it is widest, length. It ends well behind the snout
arch = lambda z, k=1.: ARCH[0] * k * math.sqrt(max(0., 1 - max(0., (z - ARCH[1]) / (ARCH[2] * k)) ** 2))
def below(gap, back=1.16):
    """everything under the line of the lips, from the hinge forward"""
    zs = np.linspace(back, 2.6, 25); return loft('cut', [A((-1, lip(z) - gap, z), (1, lip(z) - gap, z), (1, -1.2, z), (-1, -1.2, z)) for z in zs])
def bow(k, y0, y1, back):
    """a block with the outline of the jaw"""
    a = np.linspace(-math.pi / 2, math.pi / 2, 33); xz = [(ARCH[0] * k * math.sin(q), ARCH[1] + ARCH[2] * k * math.cos(q)) for q in a]; xz = [(-ARCH[0] * k, back)] + xz + [(ARCH[0] * k, back)]; return loft('bow', [np.array([(x, y, z) for x, z in xz]) for y in (y0, y1)])
def hollow(up):
    """the inside of the mouth: the roof is a low vault, the floor a trough. Runs back into the throat"""
    out = []
    for z in np.concatenate([np.linspace(.98, 1.7, 15), np.linspace(1.72, ARCH[1] + ARCH[2] * .80 - .004, 9)]):
        w = arch(z, .80) if z > 1.2 else arch(1.2, .80) * (.62 + .38 * (z - .98) / .22); b = float(smooth(np.array([z]), ST[:, 0], ST[:, 1:])[0][2]); f = math.sqrt(max(.02, w / (ARCH[0] * .8))); h = (.185 if up else min(.20, abs(b - lip(z)) - .085)) * f; h = max(h, .012); a = np.arange(24) / 24 * TAU
        out.append(np.stack([np.cos(a) * w, lip(z) + np.where(np.sin(a) > 0, np.sin(a) * (h if up else .06), np.sin(a) * (.05 if up else h)), np.full(24, z)], 1))
    return loft('hollow', out)
def cord(name, W, r, mat, loop=False):
    c = bpy.data.curves.new(name, 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 3; s = c.splines.new('NURBS'); s.points.add(len(W) - 1); [setattr(s.points[i], 'co', (*BL(w), 1)) for i, w in enumerate(W)]; s.use_cyclic_u = loop; s.use_endpoint_u = not loop; s.order_u = 4; c.materials.append(mat); return link(bpy.data.objects.new(name, c))
RAG = [(.98, -.80), (1.00, -.36), (1.045, -.25), (1.075, -.31), (1.13, -.185), (1.165, -.155), (1.19, -.225), (1.25, -.165), (1.30, -.265), (1.335, -.245), (1.37, -.33), (1.43, -.325), (1.45, -.41), (1.50, -.80)]
def ridge(s):
    """a heavy brow, one hard bar from the temple to the snout, hanging over the eye"""
    out = []
    for t in np.linspace(0, 1, 16):
        z = 1.34 + .58 * t; y = float(np.interp(t, [0, .45, .75, 1], [.250, .208, .148, .080])); m = max(.12, math.sin(math.pi * min(1, .06 + t * .94)) ** .55); a = np.arange(12) / 12 * TAU; out.append(np.stack([s * (flank(z, y) + .020 + .098 * m * np.cos(a)), y + .006 + .056 * m * np.where(np.sin(a) > 0, np.sin(a), np.sin(a) * .75) - .040 * np.cos(a) * m, np.full(12, z)], 1))
    return loft('brow', out)
def crest(s):
    """the brow runs on as a ridge along the edge of the forehead, back to the gills"""
    out = []
    for t in np.linspace(0, 1, 18):
        z = 1.52 - .86 * t; y = .232 + .10 * t; m = max(.10, math.sin(math.pi * min(1., .22 + .78 * t)) ** .6); a = np.arange(10) / 10 * TAU; x = flank(z, y); out.append(np.stack([s * (x - .012 + .052 * m * np.cos(a)), y + .010 + .046 * m * np.sin(a), np.full(10, z)], 1))
    return loft('crest', out)
EYE = lambda s: A(s * (flank(1.75, .090) - .026), .090, 1.75)
def fins():
    parts = [fin('second', [((0, .16, -1.30), .13, .13, .03), ((0, .30, -1.40), .08, .09, .02), ((0, .38, -1.47), .03, .04, .01)], (1, 0, 0)), fin('up', [((0, .02, -1.90), .20, .10, .055), ((0, .34, -2.05), .17, .13, .040), ((0, .68, -2.27), .12, .10, .026), ((0, .93, -2.46), .04, .05, .012)], (1, 0, 0)), fin('dn', [((0, .06, -1.90), .20, .10, .055), ((0, -.20, -1.98), .14, .10, .036), ((0, -.46, -2.12), .04, .06, .012)], (1, 0, 0))]
    for s in (-1, 1): parts += [fin('pec', [((s * .50, -.24, .62), .34, .30, .075), ((s * .86, -.36, .47), .28, .25, .055), ((s * 1.22, -.50, .22), .19, .19, .036), ((s * 1.48, -.61, .00), .06, .09, .014)], (0, 1, 0)), fin('pel', [((s * .24, -.24, -.86), .15, .13, .035), ((s * .40, -.33, -.97), .09, .09, .022), ((s * .50, -.38, -1.06), .03, .04, .010)], (0, 1, 0))]
    for s in (-1, 1): parts += [ridge(s), crest(s)]
    return parts
def teeth():
    """broad, worn, uneven, two rows: the front row stands, the one behind it still lies flat. Two are missing, one is broken off"""
    out = []; rg = np.random.default_rng(4)
    for up in (1, 0):
        for row in (0, 1):
            n = ((13, 10) if up else (11, 8))[row]; gone = {(1, 0): (3,), (0, 0): (7,), (1, 1): (2, 6), (0, 1): (1, 5)}[(up, row)]
            for i in range(n):
                size, turn, slip = rg.uniform(.72, 1.28), rg.uniform(-.16, .16), rg.uniform(-.5, .5)
                if i in gone: continue
                q = (i + .5 + slip * .22) / n * 2 - 1; a = q * math.radians(76); k = ((1.045, .85) if up else (.90, .77))[row]; x = ARCH[0] * k * math.sin(a); z = ARCH[1] + ARCH[2] * k * math.cos(a); far = max(0., (abs(q) - .66) / .34)
                if up and far > 0 and (row or i % 2): continue   # hardly any at the corners: they'd tangle when the upper jaw comes out
                size *= 1 - .5 * far; o = A(math.sin(a) / ARCH[0], 0, math.cos(a) / ARCH[2]); o /= np.linalg.norm(o); g = A(o[2], 0, -o[0]); g = g * math.cos(turn) + o * math.sin(turn); d = -1 if up else 1
                front = 1 - .35 * abs(q); h = (.150 if up else .100) * size * front * (.72 if row else 1.); w = (.094 if up else .060) * (.85 + .15 * size) * front * (.85 if row else 1.); lean = -.75 if row else (-.05 if up else -.16); broken = up and row == 0 and i == 9; y = lip(z) - d * .035; P = []
                for t, kw, th in ((0, 1., .019), (.42, .86, .017), (.62, .62, .014), (.70, .50, .012)) if broken else ((0, 1., .019), (.40, .74, .017), (.78, .40, .011), (1., .06, .005)):
                    c = A(x, y, z) + (A(0, d, 0) + o * lean * t) * t * (h + .035) + g * (.12 * w * t * (1 if q > 0 else -1)); P.append(np.array([c + g * w * kw * sx + o * th * sz for sx, sz in ((-1, 0), (0, 1), (1, 0), (0, -1))]))
                t = loft('tooth', P); m = t.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = 1; t.data.shade_smooth(); out.append((t, up))
    return out
def gum():
    """the upper jaw's own bone and gum: a horseshoe that reaches far up into the head, so that it can slide forward and down when the shark bites"""
    out = []
    for q in np.linspace(-1, 1, 41):
        a = q * math.radians(82); z0 = ARCH[1] + ARCH[2] * math.cos(a); y0 = lip(z0); bump = .010 * math.cos(q * 6.5 * TAU)
        out.append(np.array([(ARCH[0] * k * math.sin(a), y0 + y, ARCH[1] + ARCH[2] * k * math.cos(a)) for k, y in ((1.085, -.004 + bump), (1.10, .035), (1.05, .17), (.80, .17), (.74, .05), (.78, .0), (.92, -.022), (1.03, -.026 + bump))]))
    return loft('gum', out)
def apply2(o):
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o]): bpy.ops.object.modifier_apply(modifier='s')
def shark(gape=0., marks=False, fresh=False):
    """returns an empty that carries the whole animal"""
    root = link(bpy.data.objects.new('shark', None)); sk = skin(marks, fresh); mouth = flat('mouth', '#7c2f33', .45); tooth = flat('tooth', '#efe3c4', .35); eye = flat('eye', '#0d1013', .06); iron = flat('iron', '#5a3527', .7, .5); line = flat('line', '#b59a66', .85)
    b = body(); jaw = link(b.copy()); jaw.data = b.data.copy(); boole(b, below(0)); boole(jaw, below(.012, 1.06), 'INTERSECT'); cav = ball('cav', (0, -.25, 1.49), (.60, .135, .36)); boole(b, cav, keep=True); boole(jaw, cav)
    for s in (-1, 1):
        for g in range(4): boole(b, ball('gill', (s * .80, .04 - .012 * g, .98 - .115 * g), (.075, .27 - .02 * g, .018)))
    D = fin('dorsal', [((0, .46, .20), .56, .50, .092), ((0, .80, .00), .43, .33, .074), ((0, 1.14, -.20), .31, .21, .056), ((0, 1.44, -.39), .19, .15, .038), ((0, 1.64, -.53), .07, .08, .016)], (1, 0, 0)); boole(D, ball('notch', (0, .88, -.40), (.3, .080, .17)))
    if marks:   # the second wound: torn, not cut. The tip still stands on what is left of the front edge
        boole(D, loft('torn', [np.array([(x, y, z) for y, z in RAG]) for x in (-.3, .3)]))
    for v in D.data.vertices: v.co.x -= .085 * max(0, v.co.z - .5) ** 1.3   # it leans: an old wound healed that way
    parts = [D] + fins()
    if marks: boole(parts[2], ball('nick', (0, .52, -2.30), (.2, .055, .075))); boole(parts[5], ball('nick', (.98, -.42, .10), (.055, .2, .08)))
    for p in parts: boole(b, p, 'UNION')
    soften(b, .013, 7); soften(jaw, .012, 5); JM = Matrix.Translation(BL(HINGE)) @ Matrix.Rotation(math.radians(gape), 4, 'X') @ Matrix.Translation(-BL(HINGE)); c = np.array(BL((0, -.25, 1.49))); r = np.array((.615, .375, .15))
    for o in (b, jaw):   # the hollow of the mouth has a colour of its own
        o.data.materials.append(sk); o.data.materials.append(mouth); o.data.polygons.foreach_set('material_index', [int((((np.array(p.center) - c) / r) ** 2).sum() < 1. and p.normal.dot(Vector(np.array(p.center) - c)) < 0) for p in o.data.polygons])
    kids = [(b, None), (jaw, JM)]
    for t, up in teeth(): t.data.materials.append(tooth); kids.append((t, None if up else JM))
    for s in (-1, 1): e = ball('eye', (s * .752, .070, 1.70), (.030, .030, .036)); e.data.materials.append(eye); e.data.shade_smooth(); kids.append((e, None))
    o = ball('barb', (-.02, .885, -.215), (.115, .022, .022)); o.data.materials.append(iron); o.data.shade_smooth(); kids.append((o, None))
    kids.append((cord('line', [(-.02, .885, -.25), (.0, .86, -.44), (.03, .74, -.66), (.02, .66, -.98), (.10, .62, -1.4), (-.02, .59, -1.9), (.14, .58, -2.4), (.05, .57, -2.9), (.17, .56, -3.3)], .015, line), None))
    for k in range(3): kids.append((cord('turn', [(-.045 + .026 * k + .11 * math.cos(i / 8 * TAU), .87 + .018 * k, -.255 + .085 * math.sin(i / 8 * TAU)) for i in range(8)], .014, line, True), None))
    for q in (-.05, 0, .05): kids.append((cord('fray', [(.17, .56, -3.28), (.17 + q, .56, -3.36), (.17 + q * 2, .555, -3.44)], .006, line), None))
    for o, m in kids: o.parent = root; o.matrix_basis = (m or Matrix()) @ o.matrix_basis
    return root
def put(root, at, yaw=0., pitch=0.): root.matrix_world = Matrix.Translation(BL(at)) @ Matrix.Rotation(-math.radians(yaw), 4, 'Z') @ Matrix.Rotation(math.radians(-pitch), 4, 'X')
def show():
    out, what = sys.argv[1:3]; a = [int(q) for q in sys.argv[3:6]] or [1200, 700, 32]; os.environ.setdefault('EXP', '.25'); bpy.ops.wm.read_factory_settings(use_empty=True); pv.world('#3c93bd', '#bfe0e4', '#7fb0a6', .95); pv.light('SUN', (12, 13, 6), 4.6, (1, .84, .62), .03); CAP = 'Characters/captain'; K = look_sea.DECK
    if what == 'side': pv.ground('#cdbb95', -.95); put(shark(), (0, 0, 0)); pv.spawn(CAP, (1.5, -.95, 2.5), 60); pv.shoot(out, (8.6, 1.9, 1.2), (0, .12, -.05), 29, *a)
    elif what == 'pair': pv.ground('#cdbb95', -.95); put(shark(), (0, 0, -2.75)); put(shark(0, True), (0, 0, 3.05)); pv.shoot(out, (14.5, 2.6, 0), (0, .18, -.2), 16.5, *a)
    elif what == 'heads': pv.ground('#cdbb95', -.95); put(shark(0), (-1.35, 0, -.4), 34); put(shark(26, True, True), (1.35, 0, .2), 44); pv.shoot(out, (4.2, .75, 6.8), (.95, .22, .9), 33, *a)
    elif what == 'fins': look_sea.sea(0.); put(shark(), (-5, -.62, 28), 62); put(shark(0, True), (5, -.62, 28), 62); pv.shoot(out, (0, 2.0, -1.), (0, .6, 28), 22, *a)
    elif what == 'front': pv.ground('#cdbb95', -.95); put(shark(22), (0, 0, 0)); pv.shoot(out, (2.6, .9, 5.6), (-.05, .05, .9), 34, *a)
    else:
        look_sea.sea({'fin': .0, 'under': .72, 'bite': .3}[what]); pv.spawn('raft', (0, K, 0))   # her deck is at 0 in her own space
        if what == 'fin': put(shark(), (-1.6, -.62, 10.), 74); pv.spawn(CAP, (.45, K, .55), -8); pv.shoot(out, (.9, 2.35, -3.1), (-.5, .75, 5.5), 46, *a)
        elif what == 'under': put(shark(), (.55, -1.15, 1.75), 68); pv.spawn(CAP, (-.6, K, -.4), 60); pv.shoot(out, (.4, 7.0, -2.6), (.3, 0, .9), 46, *a)
        else: put(shark(40), (.25, -.36, 3.12), 180, 27); pv.spawn(CAP, (.75, K, -.35), -12); pv.shoot(out, (-3.5, 1.45, -.3), (.35, .62, 1.55), 48, *a)
if __name__ == '__main__': show()
