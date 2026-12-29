"""Blender side of the character tools: meshes, materials, look-dev renders."""
import bpy, bmesh, math, numpy as np, os
from mathutils import Matrix, Vector
OUT = os.environ.get('CHR_TMP', '/tmp/ahoy_chr'); os.makedirs(OUT, exist_ok=True)
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
MODELS = os.environ.get('CHR_MODELS') or os.path.join(ROOT, 'Assets/Resources/Models/Characters'); PREV = os.path.join(ROOT, 'art/previews')
FLIP = Matrix.Rotation(math.pi / 2, 4, 'X')       # tool space (y up, z forward) -> Blender world (z up, -y forward)

def lin(h):
    if not isinstance(h, str): return np.asarray(h, float)
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def enc(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.threads_mode = 'FIXED'; s.render.threads = 2; s.render.fps = 30; return s

def make(name, V, F, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(V).tolist(), [], [tuple(int(i) for i in f) for f in F]); me.update()
    if smooth: me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
    ob = bpy.data.objects.new(name, me); ob.matrix_world = FLIP; bpy.context.scene.collection.objects.link(ob); return ob
def verts(ob): a = np.empty(len(ob.data.vertices) * 3); ob.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def faces(ob): return [tuple(p.vertices) for p in ob.data.polygons]
def attr(ob, name, val):
    val = np.asarray(val, float); a = ob.data.attributes.new(name, 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', np.broadcast_to(val, (len(ob.data.vertices), 3)).astype(np.float32).ravel())
def active(ob, *more):
    bpy.ops.object.select_all(action='DESELECT')
    for o in (*more, ob): o.select_set(True)
    bpy.context.view_layer.objects.active = ob

def decimate(V, F, tris):
    """Adaptive reduction: flat areas give up triangles first."""
    ob = make('dec', V, F); m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, tris / sum(len(f) - 2 for f in F)); m.use_collapse_triangulate = True
    active(ob); bpy.ops.object.modifier_apply(modifier='d'); r = verts(ob), faces(ob); bpy.data.objects.remove(ob); return r

# ---------------------------------------------------------------- materials
class N:
    def __init__(s, m): s.t = m.node_tree; s.t.nodes.clear()
    def n(s, k, i=None, **p):
        o = s.t.nodes.new(k)
        for a, b in p.items(): setattr(o, a, b)
        for a, b in (i or {}).items():
            q = o.inputs[a]
            if isinstance(b, bpy.types.NodeSocket): s.t.links.new(b, q)
            else: q.default_value = b
        return o
    def m(s, op, a, b=0., c=None):
        i = {0: a, 1: b}
        if c is not None: i[2] = c
        return s.n('ShaderNodeMath', i, operation=op).outputs[0]
    def mix(s, f, a, b, mode='MIX'):
        o = s.n('ShaderNodeMix', data_type='RGBA', blend_type=mode)
        for k, x in ((0, f), (6, a), (7, b)):
            if isinstance(x, bpy.types.NodeSocket): s.t.links.new(x, o.inputs[k])
            else: o.inputs[k].default_value = x
        return o.outputs[2]
    def ramp(s, f, st):
        o = s.n('ShaderNodeValToRGB', {'Fac': f}); e = o.color_ramp.elements
        while len(e) < len(st): e.new(.5)
        for q, (p, c) in zip(e, st): q.position = p; q.color = c if len(c) == 4 else (*c, 1)
        return o.outputs[0]
    def noise(s, v, sc, d=4, r=.55, st=None):
        if st: v = s.n('ShaderNodeVectorMath', {0: v, 1: st}, operation='MULTIPLY').outputs[0]
        return s.n('ShaderNodeTexNoise', {'Vector': v, 'Scale': sc, 'Detail': d, 'Roughness': r}).outputs[0]
    def bump(s, h, dist, prev=None):
        i = {'Height': h, 'Distance': dist, 'Strength': 1.}
        if prev is not None: i['Normal'] = prev
        return s.n('ShaderNodeBump', i).outputs[0]
g_ = lambda v: (v, v, v, 1)

def material(kind):
    """Paint for the detailed sculpt. Colour, roughness and metal come from point attributes; kind adds surface character.
    Three sockets are labelled so the baker can read them back."""
    m = bpy.data.materials.get('k_' + kind)
    if m: return m
    m = bpy.data.materials.new('k_' + kind); m.use_nodes = True; n = N(m)
    A_ = lambda s: n.n('ShaderNodeAttribute', attribute_name=s); col = A_('col').outputs['Color']; pr = n.n('ShaderNodeSeparateXYZ', {'Vector': A_('prop').outputs['Vector']}); ro, me, dt = pr.outputs
    co = n.n('ShaderNodeTexCoord').outputs['Object']; ao = n.n('ShaderNodeAmbientOcclusion', {'Distance': .035}, samples=8, only_local=False).outputs['AO']
    pt = n.n('ShaderNodeNewGeometry').outputs['Pointiness']; nor = None
    soft = n.noise(co, 6, 2, .45); tone = lambda lo, hi: n.ramp(soft, [(.35, lo if isinstance(lo, tuple) else g_(lo)), (.65, hi if isinstance(hi, tuple) else g_(hi))])
    mul = lambda a, b: n.mix(1., a, b, 'MULTIPLY'); occ = lambda c: n.ramp(ao, [(.2, c), (.8, g_(1))]); edge = lambda c, k, x: n.mix(n.ramp(pt, [(.505, g_(0)), (.56, g_(x))]), c, mul(c, (*k, 1)))
    # smooth painted look: broad colour shifts, soft shadows in creases, light on edges; almost no fine noise
    if kind == 'skin':
        col = mul(mul(col, tone((.96, .93, .92, 1), (1.04, 1.03, 1.02, 1))), occ((.66, .38, .33, 1)))
    elif kind == 'cloth':
        f = n.noise(co, 7, 2, .4, (1., .5, 1.)); col = mul(col, tone((.88, .84, .84, 1), (1.06, 1.06, 1.03, 1))); col = edge(col, (1.35, 1.3, 1.2), .5); col = mul(col, occ((.52, .40, .42, 1))); nor = n.bump(f, .008)
    elif kind == 'leather':
        f = n.noise(co, 9, 3, .45); col = mul(col, tone((.80, .76, .76, 1), (1.12, 1.08, 1.02, 1))); col = edge(col, (1.9, 1.65, 1.4), .6); col = mul(col, occ((.45, .34, .36, 1))); ro = n.m('ADD', ro, n.m('MULTIPLY', n.m('SUBTRACT', soft, .5), .3)); nor = n.bump(f, .004)
    elif kind == 'hair':
        fl = A_('flow').outputs['Vector']; s1 = n.noise(fl, 1., 1, .4, (13, 1.0, 1)); s1 = n.m('ADD', .5, n.m('MULTIPLY', n.m('SUBTRACT', s1, .5), dt)); col = mul(col, n.ramp(s1, [(.35, (.72, .66, .70, 1)), (.52, g_(1)), (.7, (1.22, 1.15, 1.08, 1))])); col = edge(col, (1.5, 1.35, 1.2), .45); col = mul(col, occ((.45, .32, .34, 1))); nor = n.bump(s1, .006)
    elif kind == 'felt':
        f = n.noise(co, 5, 2, .4); col = mul(col, tone(.85, (1.12, 1.1, 1.08, 1))); col = edge(col, (1.7, 1.6, 1.5), .5); col = mul(col, occ(g_(.55))); nor = n.bump(f, .008)
    elif kind == 'metal':
        v = n.noise(co, 14, 3, .5); col = mul(mul(col, n.ramp(v, [(.35, (.78, .72, .66, 1)), (.6, g_(1.03))])), occ((.45, .32, .25, 1))); ro = n.m('ADD', ro, n.m('MULTIPLY', n.m('SUBTRACT', .5, v), .25)); nor = n.bump(v, .0012)
    elif kind != 'bare':   # plain: eyes, teeth, mouth
        col = n.mix(1., col, n.ramp(ao, [(.1, (.55, .42, .42)), (.6, g_(1))]), 'MULTIPLY')
    b = n.n('ShaderNodeBsdfPrincipled', {'Base Color': col, 'Roughness': ro, 'Metallic': me})
    if nor is not None: n.t.links.new(nor, b.inputs['Normal'])
    if kind == 'skin': b.inputs['Subsurface Weight'].default_value = .18; b.inputs['Subsurface Radius'].default_value = (.03, .012, .006); b.inputs['Subsurface Scale'].default_value = .5
    n.n('ShaderNodeOutputMaterial', {'Surface': b.outputs[0]}, name='out'); b.name = 'bsdf'; return m

# ---------------------------------------------------------------- render set
def studio(scene, bg='#c9b79a', exposure=0.):
    w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*lin(bg), 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    for loc, e, c, s in (((-2.4, -3.6, 3.0), 260, (1, .88, .74), 1.6), ((3.2, -2.6, 1.6), 70, (.85, .92, 1), 2.5), ((1.6, 3.4, 3.0), 190, (1, .80, .58), 1.4), ((-2.4, 2.8, 1.6), 60, (.6, .85, 1), 1.6)):
        l = bpy.data.lights.new('a', 'AREA'); l.energy = e; l.color = c; l.size = s; o = bpy.data.objects.new('a', l); o.location = loc; o.rotation_euler = (Vector((0, 0, 1)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); scene.collection.objects.link(o)
    f = bpy.data.meshes.new('floor'); f.from_pydata([(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)], [], [(0, 1, 2, 3)]); fo = bpy.data.objects.new('floor', f); scene.collection.objects.link(fo)
    m = bpy.data.materials.new('floor'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs[0].default_value = (*lin(bg), 1); b.inputs['Roughness'].default_value = .9; f.materials.append(m)
    c = scene.cycles; scene.render.engine = 'CYCLES'; c.device = 'CPU'; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.max_bounces = 4; c.use_adaptive_sampling = True; c.adaptive_threshold = .05; c.caustics_reflective = c.caustics_refractive = False
    scene.view_settings.view_transform = 'AgX'; scene.view_settings.look = 'AgX - Medium High Contrast'; scene.view_settings.exposure = exposure; scene.render.image_settings.file_format = 'PNG'
    cd = bpy.data.cameras.new('cam'); ca = bpy.data.objects.new('cam', cd); scene.collection.objects.link(ca); scene.camera = ca; return ca

def shot(scene, path, yaw, target, dist, fov=22, pitch=4, res=(500, 750), spp=24):
    """yaw 0 = front, 90 = the character's left side."""
    ca = scene.camera; t = Vector(target); y, p = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p))); ca.location = t + d * dist; ca.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); ca.data.sensor_fit = 'VERTICAL'; ca.data.angle = math.radians(fov)
    scene.render.resolution_x, scene.render.resolution_y = res; scene.cycles.samples = spp; scene.render.filepath = path; bpy.ops.render.render(write_still=True)

def load(path):
    im = bpy.data.images.load(path, check_existing=False); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(h, w, 4)[::-1]
def save(path, a, quality=90):
    a = np.asarray(a, np.float32); h, w = a.shape[:2]
    if a.shape[2] == 3: a = np.concatenate([a, np.ones((h, w, 1), np.float32)], 2)
    alpha = path.endswith('mask.png'); im = bpy.data.images.new('o', w, h, alpha=alpha, float_buffer=False); im.colorspace_settings.name = 'Non-Color'
    if alpha: im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(a[::-1].ravel()); im.filepath_raw = path; im.file_format = 'JPEG' if path.endswith('jpg') else 'PNG'; im.save(quality=quality) if path.endswith('jpg') else im.save(); bpy.data.images.remove(im)
def grid(paths, cols, out, quality=90):
    a = [load(p)[..., :3] for p in paths]; h, w = a[0].shape[:2]; rows = -(-len(a) // cols); g = np.ones((rows * h, cols * w, 3), np.float32) * .2
    for i, x in enumerate(a): r, c = divmod(i, cols); g[r * h:(r + 1) * h, c * w:(c + 1) * w] = x
    save(out, g, quality)
