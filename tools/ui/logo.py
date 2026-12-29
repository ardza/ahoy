#!/usr/bin/env python3
"""The dark AHOY logo: ship's timbers and a wheel, lit by one lantern and the storm. Needs Blender's Python module.
    python tools/ui/logo.py out.png [width] [samples]"""
import sys, math, random
import bpy, bmesh
import numpy as np
from mathutils import Vector


def bumps(v, W=[(random.Random(i).uniform(-1, 1) * 2.6, random.Random(i + 50).uniform(-1, 1) * 2.6, random.Random(i + 90).uniform(-1, 1) * 2.6, i * 1.7) for i in range(9)]):
    """Smooth lumps, about -1 to 1."""
    return sum(math.sin(v.x * a + v.y * b + v.z * c + f) for a, b, c, f in W) / 4.2


out, W, SPP = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 2048, int(sys.argv[3]) if len(sys.argv) > 3 else 96
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def mat(name, build):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; build(t, b, lambda k, **kw: node(t, k, **kw)); return m


def node(t, kind, **kw):
    n = t.nodes.new('ShaderNode' + kind)
    for k, v in kw.items():
        if k == 'ins':
            for a, x in v.items(): n.inputs[a].default_value = x
        else: setattr(n, k, v)
    return n


def ramp(t, src, stops):
    r = node(t, 'ValToRGB'); e = r.color_ramp.elements
    while len(e) < len(stops): e.new(.5)
    for q, (p, c) in zip(e, stops): q.position = p; q.color = (*c, 1) if len(c) == 3 else c
    t.links.new(src, r.inputs[0]); return r.outputs[0]


def timber(dark, mid, pale, paint):
    """Old oak: long grain, deep splits, and what is left of a coat of whitewash."""
    def b(t, p, N):
        L = t.links.new; co = N('TexCoord').outputs['Object']; oi = N('ObjectInfo').outputs['Random']
        add = N('VectorMath', operation='ADD'); L(co, add.inputs[0]); k = N('CombineXYZ'); mu = N('Math', operation='MULTIPLY', ins={1: 37}); L(oi, mu.inputs[0]); L(mu.outputs[0], k.inputs[0]); L(k.outputs[0], add.inputs[1])
        def grain(sx, sy, sc, det=8, dist=.4):
            m = N('Mapping'); m.inputs['Scale'].default_value = (sx, sy, sy); L(add.outputs[0], m.inputs[0]); n = N('TexNoise', ins={'Scale': sc, 'Detail': det, 'Roughness': .62, 'Distortion': dist}); L(m.outputs[0], n.inputs['Vector']); return n.outputs['Fac']
        fine, broad, split = grain(.10, 1.7, 22), grain(.25, 1.0, 5), grain(.09, 3.2, 9, 6, .25)
        wood = ramp(t, fine, [(.30, dark), (.52, mid), (.72, pale)])
        mx = N('MixRGB', blend_type='MULTIPLY', ins={0: .75}); L(wood, mx.inputs[1]); L(ramp(t, broad, [(.30, (.42, .39, .37)), (.68, (1, .97, .93))]), mx.inputs[2])
        chips = grain(.45, 1.0, 7, 10); mm = N('Math', operation='ADD'); L(chips, mm.inputs[0]); sm = N('Math', operation='MULTIPLY', ins={1: .5}); L(fine, sm.inputs[0]); L(sm.outputs[0], mm.inputs[1])
        cover = ramp(t, mm.outputs[0], [(.77, (0, 0, 0)), (.86, (.8, .8, .8))])
        lay = N('MixRGB'); L(cover, lay.inputs[0]); L(mx.outputs[0], lay.inputs[1]); lay.inputs[2].default_value = (*paint, 1)
        crack = ramp(t, split, [(.33, (.04, .03, .025)), (.37, (1, 1, 1))])
        fin = N('MixRGB', blend_type='MULTIPLY', ins={0: 1}); L(lay.outputs[0], fin.inputs[1]); L(crack, fin.inputs[2]); L(fin.outputs[0], p.inputs['Base Color'])
        L(ramp(t, broad, [(.35, (.22,) * 3), (.65, (.6,) * 3)]), p.inputs['Roughness'])
        h = N('Math', operation='MULTIPLY', ins={1: .5}); L(fine, h.inputs[0]); a = N('Math', operation='ADD'); L(h.outputs[0], a.inputs[0]); L(crack, a.inputs[1]); c2 = N('Math', operation='MULTIPLY_ADD', ins={1: .18}); L(cover, c2.inputs[0]); L(a.outputs[0], c2.inputs[2])
        bu = N('Bump', ins={'Strength': .75, 'Distance': .035}); L(c2.outputs[0], bu.inputs['Height']); L(bu.outputs[0], p.inputs['Normal'])
    return b


def iron(t, p, N):
    L = t.links.new; n = N('TexNoise', ins={'Scale': 14, 'Detail': 9, 'Roughness': .7}); L(N('TexCoord').outputs['Object'], n.inputs['Vector'])
    L(ramp(t, n.outputs['Fac'], [(.42, (.045, .045, .05)), (.60, (.13, .055, .025))]), p.inputs['Base Color']); p.inputs['Metallic'].default_value = .75
    L(ramp(t, n.outputs['Fac'], [(.4, (.32,) * 3), (.6, (.75,) * 3)]), p.inputs['Roughness']); b = N('Bump', ins={'Strength': .5, 'Distance': .02}); L(n.outputs['Fac'], b.inputs['Height']); L(b.outputs[0], p.inputs['Normal'])


def plain(col, rough=.6, metal=0, glow=0):
    def b(t, p, N):
        p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Roughness'].default_value = rough; p.inputs['Metallic'].default_value = metal
        if glow: p.inputs['Emission Color'].default_value = (*col, 1); p.inputs['Emission Strength'].default_value = glow
    return b


OAK = mat('oak', timber((.035, .024, .018), (.16, .115, .08), (.36, .29, .21), (.47, .44, .38)))
WHEEL = mat('wheel', timber((.03, .014, .008), (.14, .062, .028), (.30, .15, .07), (.24, .13, .07)))
IRON, ROPE, FLAME, GLASS = mat('iron', iron), mat('rope', plain((.20, .145, .085), .9)), mat('flame', plain((1, .42, .10), glow=38)), mat('glass', plain((1, .5, .16), glow=2.6))


def link(name, me, m, smooth=True):
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); me.materials.append(m)
    if smooth:
        for f in me.polygons: f.use_smooth = True
    return o


def plank(a, b, w0, w1, d, y=0, seed=0, m=None, tear=(.10, .10)):
    """A baulk from a to b (x, z), its ends broken across the grain and its edges knocked about."""
    a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1])); L = (b - a).length; nx, ny, nz = int(L * 46), 18, 6; bm = bmesh.new(); vs = {}
    rnd = random.Random(seed); ends = [[rnd.uniform(-1, .35) for _ in range(6)] for _ in range(2)]
    def end(e, v): q = (v + 1) * .5 * 4.99; i = int(q); f = q - i; f = f * f * (3 - 2 * f); return ends[e][i] * (1 - f) + ends[e][min(i + 1, 5)] * f
    for i in range(nx + 1):
        for j in range(ny + 1):
            for k in range(nz + 1):
                if 0 < i < nx and 0 < j < ny and 0 < k < nz: continue
                u, v, w = i / nx, j / ny * 2 - 1, k / nz * 2 - 1; hw = (w0 * (1 - u) + w1 * u) * .5
                x = u * L + end(0, v) * -tear[0] * (1 - u) ** 6 + end(1, v) * tear[1] * u ** 6
                r = .045; q = Vector((v * hw, w * d * .5)); cx = max(0, abs(q.x) - (hw - r)); cy = max(0, abs(q.y) - (d * .5 - r)); l = math.hypot(cx, cy)
                if cx > 0 and cy > 0 and l > r: s = r / l; q.x = math.copysign(hw - r + cx * s, q.x); q.y = math.copysign(d * .5 - r + cy * s, q.y)
                n = bumps(Vector((x * 1.4 + seed * 7, v * 1.3, w * 1.3))) * .020 + bumps(Vector((x * 4 + seed * 3, v * 2, w * 2))) * .010
                bite = max(0, bumps(Vector((x * 2.2 + seed * 11, math.copysign(3, v), w * .5))) - .30) * abs(v) ** 5 * .20
                vs[i, j, k] = bm.verts.new((x, q.y * (1 + n * 3), q.x * (1 - bite / hw) + n))
    def quad(far, *k): bm.faces.new([vs[q] for q in (k[::-1] if far else k)])
    for i in range(nx):
        for j in range(ny):
            for k in (0, nz): quad(k, (i, j, k), (i + 1, j, k), (i + 1, j + 1, k), (i, j + 1, k))
        for k in range(nz):
            for j in (0, ny): quad(j, (i, j, k), (i, j, k + 1), (i + 1, j, k + 1), (i + 1, j, k))
    for j in range(ny):
        for k in range(nz):
            for i in (0, nx): quad(i, (i, j, k), (i, j + 1, k), (i, j + 1, k + 1), (i, j, k + 1))
    me = bpy.data.meshes.new('plank'); bm.to_mesh(me); bm.free()
    o = link('plank', me, m or OAK); o.location = a + Vector((0, y, 0)); o.rotation_euler = (0, -math.atan2(b.z - a.z, b.x - a.x), 0); return o


def tube(pts, r, m, closed=False, res=6):
    c = bpy.data.curves.new('tube', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = res; c.resolution_u = 8; c.use_fill_caps = True; s = c.splines.new('NURBS' if len(pts) > 3 else 'POLY'); s.points.add(len(pts) - 1)
    for p, q in zip(s.points, pts): p.co = (*q, 1)
    s.use_cyclic_u = closed; s.use_endpoint_u = True; s.order_u = 3; o = bpy.data.objects.new('tube', c); sc.collection.objects.link(o); c.materials.append(m); return o


def rope(path, r, m=ROPE, twist=11):
    """Three strands laid round one another along a path."""
    P = [Vector(p) for p in path]; L = [0]
    for a, b in zip(P, P[1:]): L.append(L[-1] + (b - a).length)
    n = max(24, int(L[-1] / r * 3)); pts = []; j = 0
    for i in range(n + 1):
        s = L[-1] * i / n
        while j < len(P) - 2 and L[j + 1] < s: j += 1
        f = (s - L[j]) / max(1e-6, L[j + 1] - L[j]); pts.append((P[j].lerp(P[j + 1], f), (P[j + 1] - P[j]).normalized(), s))
    for k in range(3):
        q = []
        for p, t, s in pts:
            u = t.orthogonal().normalized() if abs(t.y) > .9 else t.cross(Vector((0, 1, 0))).normalized(); v = t.cross(u); a = s / r / twist * 6.28 * 2.2 + k * 2.094; q.append(p + (u * math.cos(a) + v * math.sin(a)) * r * .56)
        tube(q, r * .60, m, res=3)


def lathe(prof, at, axis, m, n=40):
    bm = bmesh.new(); rings = [[bm.verts.new((r * math.cos(a), r * math.sin(a), h)) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)] for r, h in prof]
    for p, q in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((p[i], p[(i + 1) % n], q[(i + 1) % n], q[i]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('lathe'); bm.to_mesh(me); bm.free(); o = link('lathe', me, m)
    o.location = at; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector(axis).to_track_quat('Z', 'Y'); return o


def nail(x, z, y, r=.036): lathe([(r * .7, -.02), (r, 0), (r * .9, .014), (r * .45, .026)], (x + random.uniform(-.01, .01), y, z), (random.uniform(-.1, .1), -1, random.uniform(-.1, .1)), IRON, 9)


def strap(a, b, wd, y):
    o = plank(a, b, wd, wd, .035, y, seed=int(abs(a[0]) * 90) + 5, m=IRON, tear=(.01, .01))


random.seed(7); D = .30; F = -D / 2
# A: two raking timbers and a crooked brace
plank((-3.42, -1.02), (-2.70, 1.10), .43, .38, D, .02, 1, tear=(.16, .10)); plank((-1.98, -1.05), (-2.72, 1.24), .43, .37, D, -.05, 2, tear=(.12, .20)); plank((-3.22, -.42), (-2.05, -.28), .30, .27, .20, -.24, 3, tear=(.14, .10))
for x, z in ((-3.12, -.44), (-3.04, -.36), (-2.17, -.33), (-2.24, -.26)): nail(x, z, -.35)
nail(-2.70, .93, -.21); nail(-2.62, .80, -.21)
# H
plank((-1.44, -1.10), (-1.40, 1.05), .43, .41, D, 0, 4, tear=(.10, .16)); plank((-.40, -1.02), (-.44, 1.02), .42, .43, D, .02, 5, tear=(.18, .10)); plank((-1.62, .02), (-.22, .08), .32, .34, .20, -.24, 6, tear=(.10, .16))
for x, z in ((-1.48, .08), (-1.36, -.03), (-.46, .11), (-.36, 0)): nail(x, z, -.35)
# Y
plank((2.88, -1.08), (2.86, .18), .43, .41, D, .02, 7, tear=(.14, .02)); plank((2.80, -.10), (2.26, 1.10), .39, .41, D, -.06, 8, tear=(.04, .16)); plank((2.88, -.10), (3.50, 1.02), .38, .42, D, .10, 9, tear=(.02, .20))
strap((2.62, -.20), (3.12, -.16), .13, -.235); strap((2.63, -.62), (3.12, -.60), .11, -.16)
for x, z, y in ((2.70, -.19, -.26), (3.03, -.17, -.26), (2.71, -.615, -.18), (3.04, -.605, -.18)): nail(x, z, y, .03)
# O: the wheel, its rim made of six felloes that no longer quite meet
ox, oz, R, w, d = 1.10, -.02, .80, .30, .26
for i in range(6):
    a0, a1 = math.radians(i * 60 + 12 + .8), math.radians(i * 60 + 72 - .8); bm = bmesh.new(); n = 26; rings = []; rr = random.Random(i + 40); off = rr.uniform(-.014, .014)
    sec = [(-w / 2 + .035, -d / 2), (w / 2 - .035, -d / 2), (w / 2, -d / 2 + .035), (w / 2, d / 2), (-w / 2, d / 2), (-w / 2, -d / 2 + .035)]
    sec = [tuple(Vector(sec[j]).lerp(Vector(sec[(j + 1) % 6]), f)) for j in range(6) for f in (0, .33, .66)]
    for k in range(n + 1):
        a = a0 + (a1 - a0) * k / n; ring = []
        for q, (r, y) in enumerate(sec):
            nn = bumps(Vector((a * 5 + i * 9, r * 5, y * 5))) * .022; ring.append(bm.verts.new((a * R - (a0 + a1) / 2 * R, y + nn * .6 + off, r + nn)))
        rings.append(ring)
    for p, q in zip(rings, rings[1:]):
        for j in range(len(sec)): bm.faces.new((p[j], p[(j + 1) % len(sec)], q[(j + 1) % len(sec)], q[j]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.reverse_faces(bm, faces=bm.faces); me = bpy.data.meshes.new('felloe'); bm.to_mesh(me); bm.free(); o = link('felloe', me, OAK)
    # bent into place by shape keys, so that the grain runs round the rim
    am = (a0 + a1) / 2; o.shape_key_add(name='flat'); key = o.shape_key_add(name='round')
    for v, kv in zip(me.vertices, key.data): a = v.co.x / R + am; rad = R + v.co.z; kv.co = (rad * math.cos(a), v.co.y, rad * math.sin(a))
    key.value = 1; o.location = (ox, 0, oz)
    for q in (.10, .90): a = a0 + (a1 - a0) * q; nail(ox + R * math.cos(a), oz + R * math.sin(a), F - .005, .03)
tube([(ox + (R - .005) * math.cos(a), F - .004, oz + (R - .005) * math.sin(a)) for a in np.linspace(0, 6.283, 72, endpoint=False)], .020, IRON, True)
for i in range(8):
    if i == 6: continue   # one handle gone
    a = math.radians(i * 45 + 14); u = Vector((math.cos(a), 0, math.sin(a)))
    lathe([(.050, R + .13), (.058, R + .17), (.042, R + .21), (.070, R + .27), (.078, R + .34), (.062, R + .43), (.040, R + .46), (.050, R + .485), (.030, R + .51)], Vector((ox, 0, oz)), u, WHEEL, 20)
for i in range(8):
    a = math.radians(i * 45 + 14); u = Vector((math.cos(a), 0, math.sin(a))); lathe([(.052, .12), (.036, .20), (.058, .30), (.040, .40), (.050, .52), (.045, R - .1)], Vector((ox, 0, oz)), u, WHEEL, 18)
lathe([(.21, -.14), (.21, .12), (.17, .16), (.16, .17), (.09, .19), (.085, .23), (.05, .25)], (ox, 0, oz), (0, -1, 0), IRON, 48)
# rope: a lashing on the H, a frayed end, and the lantern it carries
for k in range(4):
    x = -1.13 + k * .073; rope([(x + .02 * math.sin(k * 3), -.10, .30), (x, -.36, .27), (x + .015, -.40, .05), (x - .01, -.36, -.18), (x, -.10, -.2)], .036)
lx, lz = -.80, -.62
rope([(lx, -.10, .27), (lx, -.38, .25), (lx + .005, -.41, .05), (lx, -.40, -.15), (lx, -.36, lz + .34)], .026)


def lantern(x, y, z):
    tube([(x + .10 * math.cos(a), y, z + .22 + .115 * math.sin(a)) for a in np.linspace(0, math.pi, 12)], .012, IRON)
    lathe([(.125, -.235), (.135, -.20), (.11, -.18)], (x, y, z), (0, 0, 1), IRON, 8); lathe([(.135, .145), (.145, .165), (.07, .235), (.04, .25), (.045, .28), (.02, .30)], (x, y, z), (0, 0, 1), IRON, 8)
    for i in range(8): a = math.radians(i * 45 + 22.5); tube([(x + .115 * math.cos(a), y + .115 * math.sin(a), z - .19), (x + .125 * math.cos(a), y + .125 * math.sin(a), z + .15)], .011, IRON, res=2)
    lathe([(.018, -.13), (.036, -.07), (.026, 0), (.006, .07)], (x, y, z), (0, 0, 1), FLAME, 14); lathe([(.045, -.19), (.045, -.12)], (x, y, z), (0, 0, 1), mat('wax', plain((.8, .5, .2), glow=1.5)), 14)
    g = bpy.data.lights.new('flame', 'POINT'); g.color = (1, .44, .13); g.energy = 62; g.shadow_soft_size = .05; o = bpy.data.objects.new('flame', g); o.location = (x, y - .03, z); sc.collection.objects.link(o)
    g = bpy.data.lights.new('spill', 'POINT'); g.color = (1, .46, .15); g.energy = 34; g.shadow_soft_size = .12; o = bpy.data.objects.new('spill', g); o.location = (x, y - .55, z); o.visible_camera = False; sc.collection.objects.link(o)


lantern(lx, -.34, lz)


def area(at, to, size, col, power):
    g = bpy.data.lights.new('area', 'AREA'); g.size = size; g.color = col; g.energy = power; o = bpy.data.objects.new('area', g); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)


# grey storm light raking down from above and behind, and just enough from the front to read the word
area((3.5, 2.2, 4.2), (0, 0, 0), 2.2, (.86, .92, 1), 620); area((-5, .9, 3.6), (-1.5, 0, 0), 1.5, (.88, .93, 1), 300); area((1.5, -5.5, 5), (.4, 0, 0), 4, (.86, .92, 1), 190)
w_ = bpy.data.worlds.new('w'); sc.world = w_; w_.use_nodes = True; w_.node_tree.nodes['Background'].inputs[0].default_value = (.5, .55, .6, 1); w_.node_tree.nodes['Background'].inputs[1].default_value = .06

cam = bpy.data.cameras.new('c'); cam.lens = 88; co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
co.location = (.06, -18.4, -1.7); co.rotation_euler = (Vector((.03, 0, -.03)) - co.location).to_track_quat('-Z', 'Y').to_euler()
r = sc.render; r.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5; r.film_transparent = True; r.resolution_x = W; r.resolution_y = W * 2 // 5; r.image_settings.color_mode = 'RGBA'; r.threads_mode = 'FIXED'; r.threads = 3
sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .3; r.filepath = out
bpy.ops.render.render(write_still=True)
