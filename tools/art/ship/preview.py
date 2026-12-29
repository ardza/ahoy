"""Renders the EXPORTED models (fbx + baked png) with Cycles. python preview.py out.jpg shot [w h spp]"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np, paint
from kit import to_bl
from paint import N, lin
from mathutils import Vector, Matrix
OUT = paint.OUT; AO = os.environ.get('SHOW_VERTEX', '1') == '1'
BL = lambda p: Vector(to_bl(np.array(p, float)))
def material(name):
    m = bpy.data.materials.new('m_' + name); m.use_nodes = True; n = N(m); f = lambda s: f'{OUT}/{name}_{s}.png'
    if not os.path.exists(f('albedo')): b = n.n('ShaderNodeBsdfPrincipled', {'Base Color': (.4, .3, .22, 1), 'Roughness': .7}); n.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); return m
    def tex(s, cs): i = bpy.data.images.load(f(s)); i.colorspace_settings.name = cs; i.alpha_mode = 'CHANNEL_PACKED'; return n.n('ShaderNodeTexImage', image=i)
    a = tex('albedo', 'sRGB').outputs[0]; k = tex('mask', 'Non-Color'); s = n.n('ShaderNodeSeparateColor', {0: k.outputs[0]}); nm = n.n('ShaderNodeNormalMap', {1: tex('normal', 'Non-Color').outputs[0]}).outputs[0]
    if AO and name.startswith(('ship_', 'raft')) and name != 'ship_door': v = n.n('ShaderNodeVertexColor', layer_name='Col'); a = n.mix(1., n.mix(1., a, v.outputs[0], 'MULTIPLY'), (2, 2, 2, 1), 'MULTIPLY'); a = n.mix(1., a, n.add(.35, n.mul(v.outputs[1], .65)), 'MULTIPLY') if os.environ.get('VAO', '1') == '1' else a
    glow = s.outputs[2]
    b = n.n('ShaderNodeBsdfPrincipled', {'Base Color': a, 'Metallic': s.outputs[0], 'Roughness': n.m('SUBTRACT', 1., k.outputs[1]), 'Normal': nm, 'Emission Color': a, 'Emission Strength': n.mul(glow, 5.)}); n.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); return m
CACHE = {}
def spawn(name, at=(0, 0, 0), yaw=0., hide=()):
    if name not in CACHE:
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{OUT}/{name}.fbx'); new = [o for o in bpy.data.objects if o not in before]; m = material(name)
        for o in [q for q in new if q.type == "MESH"]:
            me = o.data; me.transform(o.matrix_world); o.matrix_world = Matrix(); me.materials.clear(); me.materials.append(m); o.hide_render = True
        CACHE[name] = [q for q in new if q.type == "MESH"]
    for o in CACHE[name]:
        if o.name.split('.')[0] in hide: continue
        c = bpy.data.objects.new(o.name, o.data); c.matrix_world = Matrix.Translation(BL(at)) @ Matrix.Rotation(-math.radians(yaw), 4, 'Z'); bpy.context.scene.collection.objects.link(c)
def light(kind, at, e, col, size=1., to=None):
    L = bpy.data.lights.new('l', kind); L.energy = e; L.color = col
    if kind == 'AREA': L.size = size
    elif kind == 'SUN': L.angle = size
    else: L.shadow_soft_size = size
    o = bpy.data.objects.new('l', L); o.location = BL(at); o.rotation_euler = (BL(to or (0, 0, 0)) - BL(at)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o); return o
def world(top, hor, low, s):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; n = N(w); z = n.n('ShaderNodeSeparateXYZ', {0: n.n('ShaderNodeTexCoord').outputs['Generated']}).outputs[2]; c = n.ramp(n.add(n.mul(z, .5), .5), [(.0, lin(low)), (.48, lin(low)), (.52, lin(hor)), (.85, lin(top))]); n.n('ShaderNodeOutputWorld', {0: n.n('ShaderNodeBackground', {0: c, 1: s}).outputs[0]})
def sea(y=-2.6, col='#0f6b78'):
    me = bpy.data.meshes.new('sea'); G = 220; r = np.linspace(-1, 1, G); r = np.sign(r) * abs(r) ** 1.8 * 120; x, z = np.meshgrid(r, r); h = sum(a * np.sin(k * (x * c + z * s) + p) for a, k, c, s, p in ((.32, .27, .8, .6, 0), (.2, .47, -.35, .94, 1), (.10, .8, .98, -.2, 2), (.05, 1.5, -.7, -.7, 3))); h = np.where((abs(x) < 3.6) & (z > -14) & (z < 11.5), -6, h); P = to_bl(np.stack([x, y + h, z], -1).reshape(-1, 3)); i = np.arange((G - 1) * G).reshape(G - 1, G)[:, :-1].ravel(); me.from_pydata(P.tolist(), [], np.stack([i, i + 1, i + G + 1, i + G], 1).tolist()); me.shade_smooth()
    m = bpy.data.materials.new('sea'); m.use_nodes = True; n = N(m); b = n.n('ShaderNodeBsdfPrincipled', {'Base Color': lin(col), 'Roughness': .12, 'Normal': n.n('ShaderNodeBump', {'Height': n.noise(n.n('ShaderNodeNewGeometry').outputs[0], (.8, .8, .8), 2), 'Distance': .25}).outputs[0]}); n.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); me.materials.append(m); bpy.context.scene.collection.objects.link(bpy.data.objects.new('sea', me))
def ground(col='#c9b79a', y=0):
    me = bpy.data.meshes.new('g'); s = 60; me.from_pydata([BL((x, y, z)) for x, z in ((-s, -s), (s, -s), (s, s), (-s, s))], [], [(0, 1, 2, 3)]); m = bpy.data.materials.new('g'); m.use_nodes = True; n = N(m); b = n.n('ShaderNodeBsdfPrincipled', {'Base Color': lin(col), 'Roughness': .9}); n.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); me.materials.append(m); bpy.context.scene.collection.objects.link(bpy.data.objects.new('g', me))
def shoot(path, eye, to, fov=55, w=1280, h=720, spp=40, up=None, exp=.0):
    S = bpy.context.scene; c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); o.location = BL(eye); o.rotation_euler = (BL(to) - BL(eye)).to_track_quat('-Z', 'Y').to_euler(); c.sensor_fit = 'VERTICAL'; c.angle = math.radians(fov); c.clip_end = 1000; c.clip_start = .03; S.collection.objects.link(o); S.camera = o
    paint.setup(spp); C = S.cycles; C.use_denoising = True; C.denoiser = 'OPENIMAGEDENOISE'; C.use_adaptive_sampling = True; C.adaptive_threshold = .04; C.max_bounces = 5; C.sample_clamp_indirect = 3; S.render.use_persistent_data = True; S.render.resolution_x, S.render.resolution_y = w, h; S.view_settings.view_transform = 'AgX'; S.view_settings.look = 'AgX - Medium High Contrast'; S.view_settings.exposure = exp + float(os.environ.get('EXP', .9)); S.render.filepath = path; S.render.image_settings.file_format = 'JPEG'; S.render.image_settings.quality = 90; bpy.ops.render.render(write_still=True); print('shot', path, flush=True)
SHIP = ['ship_hull', 'ship_deck', 'ship_cabin', 'ship_galley', 'ship_hold', 'ship_stairs_stern', 'ship_stairs_hold', 'ship_store', 'ship_berth', 'ship_stairs_aft']
def ship(hold='ship_stairs_hold', mast=True, pieces=SHIP):
    for s in pieces: spawn(s)
    if 'ship_store' in pieces and os.path.exists(f'{OUT}/prop_pump_handle.fbx'): spawn('prop_pump_handle', (2.98, -1.96, -4.65))
    if mast: spawn('ship_mast', (0, 0, -3))
    if 'ship_deck' in pieces and os.path.exists(f'{OUT}/prop_wheel.fbx'): spawn('prop_wheel', (0, 2.8, -11.4)); spawn('prop_chest', (-3.2, 0, -16.2)); spawn('ship_door', (-.75, 0, -9.1), -105); spawn('prop_cannon', (2.92, 0, 3.74), 90); [spawn('prop_barrel', (x, 0, z), a) for x, z, a in ((1.55, 6.55, 10), (2.35, 6.55, 60), (1.95, -.95, 200))]; spawn('prop_crate', (1.75, 0, -2.), 12); [spawn('prop_lantern', p) for p in ((-1.12, 1.95, -8.82), (1.12, 1.95, -8.82), (0, -.3, 8.5), (-2, -.3, 2.2), (2, -.3, -2.4), (.6, -.3, -6.4), (0, 2.55, -10.4), (0, 2.25, 9.2))]; loose()
def loose():
    if os.path.exists(f'{OUT}/loose_pan.fbx'): [spawn(n, p, a) for n, p, a in (('loose_chart', (-.35, .85, -14.7), 12), ('loose_book', (.6, .845, -14.55), 25), ('loose_bottle', (-.7, .845, -14.95), 0), ('loose_plate', (2.5, .89, 8.95), 0), ('loose_plate', (2.56, .89, 9.27), 80))] + [spawn('loose_pan', (-2.45 + .12 * i, 1.55, 8.75 + .28 * i), 20 * i) for i in range(4)]
def storm():
    world('#3f8796', '#c3e2da', '#1c5f6c', 1.15); light('SUN', (-13, 15, 13), 5.0, (1, .86, .66), .05); light('POINT', (0, 1.7, -8.2), 160, (1, .55, .2), .3); light('POINT', (0, 2.1, -12.05), 420, (1, .62, .28), .35); light('POINT', (0, 1.9, 9.2), 170, (1, .60, .26), .3); light('POINT', (-1.9, .5, 9.25), 30, (1, .35, .08), .15)
def below():
    light('POINT', (-2.0, -.95, 2.2), 260, (1, .66, .34), .2); light('AREA', (0, .5, 1.8), 120, (.55, .85, .95), 2, (0, -3, 1.8)); light('POINT', (2.0, -.95, -2.4), 220, (1, .66, .34), .2); light('POINT', (.6, -.95, -6.4), 260, (1, .64, .32), .2); light('AREA', (-2.1, .5, -6), 70, (.55, .85, .95), 1.4, (-2.1, -3, -6)); light('POINT', (0, -.95, 8.5), 260, (1, .64, .32), .2)
SHOTS = {   # eye, target, fov
 'side': ((-27, 5, 14), (0, 2.6, -2), 42), 'stern': ((-13, 5, -31), (0, 1.8, -12), 38), 'bow': ((12, 4, 26), (0, 1.8, 7), 40), 'deck': ((-1.6, 2.5, 4.6), (.3, 1.3, -8), 62), 'deckfwd': ((-2.2, 4.6, -8.2), (.3, .6, 4), 62), 'quarter': ((-2.6, 4.7, -9.8), (.6, 3., -17), 62), 'top': ((-9, 13, 6), (0, 1, -1), 50),
 'widow': ((-3.6, 2.2, 18.0), (-.1, 1.75, 12.9), 36), 'sidewall': ((-1.2, 1.7, -12.4), (3.8, 1.35, -12.9), 62), 'cabin': ((.6, 1.9, -9.5), (-.5, 1.15, -16), 68), 'cabin2': ((-1.2, 1.9, -16.4), (.8, 1.0, -10), 68), 'galley': ((.7, 1.75, 7.6), (-.9, 1.0, 11), 72), 'galley2': ((-1.3, 1.75, 10.9), (1.3, 1.0, 8), 72), 'hold': ((1.2, -1.15, 5.7), (-.5, -1.85, -2), 68), 'store': ((.2, -1.1, -3.9), (.5, -1.75, -8), 72), 'store2': ((.6, -1.1, -7.9), (-.6, -1.8, -4), 72), 'berth': ((.1, -1.1, 6.95), (.0, -1.8, 11), 74), 'berth2': ((-.1, -1.1, 10.2), (.3, -1.7, 7), 74), 'fore': ((-2.4, 4.4, 7.0), (.6, 2.7, 11.5), 62), 'windows': ((.3, 1.7, -13.2), (0, 1.5, -17), 62), 'hold2': ((-1.2, -1.15, -3.4), (.8, -1.75, 4), 68)}
if __name__ == '__main__':
    out, shots = sys.argv[1], sys.argv[2].split(','); w, h, spp = [int(x) for x in (sys.argv[3:6] + ['960', '540', '24'][len(sys.argv) - 3:])]; bpy.ops.wm.read_factory_settings(use_empty=True)
    if shots[0].startswith('@'):   # @a+b+c : line-up of props, each framed on its own
        names = shots[0][1:].split('+'); world('#7fa8b8', '#e8d9bd', '#8a7a66', .8); ground(); light('SUN', (6, 9, 7), 3.2, (1, .85, .65), .08); light('AREA', (-4, 3, 2), 120, (.6, .85, 1), 3); x = 0; 
        import mathutils
        for n in names:
            q0 = set(bpy.context.scene.collection.objects); spawn(n); o = [c for c in bpy.context.scene.collection.objects if c not in q0 and not c.hide_render]; P = np.concatenate([[v.co[:] for v in c.data.vertices] for c in o]); lo, hi = P.min(0), P.max(0)
            for c in o: c.location = (-(x + (hi[0] - lo[0]) / 2) - (hi[0] + lo[0]) / 2, 0, max(0, -lo[2]))
            x += hi[0] - lo[0] + .28
        L = x - .28; hmax = max(c.dimensions.z for c in bpy.context.scene.collection.objects if c.type == 'MESH' and c.name[0] != 'g' and not c.hide_render); asp = w / h; D_ = max(L / asp, hmax * 1.25) * 1.18 * 3.2; exp0 = os.environ.setdefault("EXP", "0"); shoot(out, (L / 2 - .22 * D_, hmax * .5 + .32 * D_, .92 * D_), (L / 2, hmax * .42, 0), 1.1 * 2 * math.degrees(math.atan(.5 / 3.2)), w, h, spp)
    else:
        ship(); storm(); below(); sea()
        for s in shots: e, t, f = SHOTS[s]; shoot(out.replace('.jpg', f'_{s}.jpg') if len(shots) > 1 else out, e, t, f, w, h, spp)
