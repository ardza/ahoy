"""Pictures of the EXPORTED island models. python look.py out.jpg kit|beach|far|under|@a+b [w h spp]"""
import sys, os, math, models; import bpy, numpy as np, preview as pv
try: import sites
except ImportError: pass
from paint import N, lin
from models import V, paint
CAP = 'Characters/captain'
def sand(h, col='#ebc98a', span=70, n=180, green=True):
    r = np.linspace(-1, 1, n); r = np.sign(r) * abs(r) ** 1.6 * span; x, z = np.meshgrid(r, r); P = np.stack([x, h(x, z), z], -1).reshape(-1, 3); i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1].ravel(); me = bpy.data.meshes.new('ground'); me.from_pydata(pv.to_bl(P).tolist(), [], np.stack([i, i + 1, i + n + 1, i + n], 1).tolist()); me.shade_smooth()
    m = bpy.data.materials.new('ground'); m.use_nodes = True; q = N(m); g = q.n('ShaderNodeNewGeometry'); y = q.n('ShaderNodeSeparateXYZ', {0: g.outputs['Position']}).outputs[2]; a = q.noise(g.outputs['Position'], (.35, .35, .35), 3); c = q.mix(q.step(y, .15, .7), lin('#b98c58'), lin(col))
    if green: c = q.mix(q.step(q.add(y, q.mul(a, 1.6)), 2.0, 2.7), c, q.mix(q.step(a, .4, .6), lin('#4f8a3a'), lin('#a3b848')))
    b = q.n('ShaderNodeBsdfPrincipled', {'Base Color': c, 'Roughness': .92, 'Normal': q.n('ShaderNodeBump', {'Height': q.noise(g.outputs['Position'], (2.2, 2.2, 2.2), 3), 'Distance': .10}).outputs[0]}); q.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); me.materials.append(m); bpy.context.scene.collection.objects.link(bpy.data.objects.new('ground', me))
def day(): pv.world('#3c93bd', '#bfe0e4', '#7fb0a6', .95); pv.light('SUN', (12, 13, 6), 4.6, (1, .84, .62), .03)
def shot(out, eye, to, fov, a): w, h, s = a; os.environ.setdefault('EXP', '.25'); pv.shoot(out, eye, to, fov, w, h, s)
def sea(shore):
    """swell, bright shallows and a line of foam where it meets the sand"""
    n = 260; r = np.linspace(-1, 1, n); r = np.sign(r) * abs(r) ** 1.7 * 220; x, z = np.meshgrid(r, r + 20); y = .05 * np.sin(.5 * x + .3 * z) + .06 * np.sin(.35 * z - .2 * x + 1) + .03 * np.sin(1.3 * x + .9 * z); P = np.stack([x, y, z], -1).reshape(-1, 3); i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1].ravel(); me = bpy.data.meshes.new('sea'); me.from_pydata(pv.to_bl(P).tolist(), [], np.stack([i, i + 1, i + n + 1, i + n], 1).tolist()); me.shade_smooth()
    a = me.attributes.new('deep', 'FLOAT', 'POINT'); a.data.foreach_set('value', (y - shore(x, z)).ravel()); m = bpy.data.materials.new('sea'); m.use_nodes = True; q = N(m); p = q.n('ShaderNodeNewGeometry').outputs[0]; d = q.n('ShaderNodeAttribute', attribute_name='deep').outputs['Fac']; w = q.noise(p, (.9, .9, .9), 3); c = q.ramp(q.mul(q.add(d, q.mul(w, .3)), .3), [(.05, lin('#8fe0cf')), (.25, lin('#35bdb8')), (.6, lin('#1294a0')), (1., lin('#0c6f86'))], True); f = q.step(q.add(d, q.mul(w, .22)), .20, .13); c = q.mix(f, c, lin('#fbfff8'))
    b = q.n('ShaderNodeBsdfPrincipled', {'Base Color': c, 'Roughness': q.add(.10, q.mul(f, .7)), 'Normal': q.n('ShaderNodeBump', {'Height': q.noise(p, (1.1, 1.1, 1.1), 2), 'Distance': .18}).outputs[0]}); q.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); me.materials.append(m); bpy.context.scene.collection.objects.link(bpy.data.objects.new('sea', me))
NAMES = list(models.ALL)
def wide(n): o = [c for c in pv.CACHE[n]]; P = np.concatenate([[v.co[:] for v in c.data.vertices] for c in o]); return -P[:, 0].max(), -P[:, 0].min()
def row(names, gap=.35, z=0., x=0.):
    for n in names:
        if n not in pv.CACHE: pv.spawn(n, (0, -500, 0))
        lo, hi = wide(n); pv.spawn(n, (x - lo, .0 if n[:3] != 'sea' else .26, z)); x += hi - lo + gap
    return x - gap
def main():
    out, what = sys.argv[1:3]; a = [int(q) for q in sys.argv[3:6]] or [1600, 900, 40]; bpy.ops.wm.read_factory_settings(use_empty=True); day()
    if what[0] == '@': ns = what[1:].split('+'); sand(lambda x, z: x * 0, '#d9c39a', 60, 40, False); W = row(ns); H = max(v.co.z for n in ns for c in pv.CACHE[n] for v in c.data.vertices); d = max(W * a[1] / a[0], H * 1.2) * 1.15 * 2; el = float(os.environ.get('EL', .32)); shot(out, (W / 2 + .3 * d, H * .5 + el * d, .95 * d), (W / 2, H * .45, 0), 30, a)
    elif what == 'kit':
        sand(lambda x, z: x * 0, '#d9c39a', 60, 40, False); pv.spawn('isle_palm', (-4.6, 0, -2.6)); pv.spawn('isle_palm_bent', (3.9, 0, -3.4), 60); pv.spawn(CAP, (-1.6, 0, -.6), 10)
        x = row(NAMES[2:7], .30, .2, 0.) ; row(NAMES[7:], .40, 2.5, -1.3); shot(out, (.8, 3.6, 13.2), (.8, 2.25, -1.), 34, a)
    elif what == 'far':
        g = (lambda x, z: 4.2 * np.exp(-((x + 8) ** 2 + (z + 6) ** 2) / 90) + 7 * np.exp(-((x - 9) ** 2 + (z + 14) ** 2) / 60) + 1.9 - .0045 * (x ** 2 + 1.5 * z ** 2)); sand(g); sea(g); rg = np.random.default_rng(4)
        for i in range(11): t = rg.uniform(0, 6.28); x, z = 15 * math.sin(t), 11 * math.cos(t); pv.spawn('isle_palm' if i % 3 else 'isle_palm_bent', (x, 1. - .0045 * (x * x + 1.5 * z * z) + .8, z), math.degrees(t))
        shot(out, (0, 2.6, 300), (0, 5, 0), 8, a)
    elif what == 'under': sand(lambda x, z: x * 0); pv.spawn('isle_palm', (0, 0, 0)); pv.spawn('isle_palm_bent', (3.8, 0, -1.5), 60); shot(out, (1.3, 1.55, 2.6), (.6, 4.3, -.6), 72, a)
    elif what == 'beach':
        g = lambda x, z: .95 - .115 * (z + .10 * x + .8 * np.sin(x * .22)) + 5.5 * np.exp(-((x - 11) ** 2 + (z + 19) ** 2) / 70) + 1.3 / (1 + np.exp((z + 7.5) * .9)) + .05 * np.sin(x * .9 + z * .5); G = lambda x, z: float(g(np.float64(x), np.float64(z))); sand(g); sea(g)
        for n, x, z, yw, s in (('isle_palm', -4.6, -5.2, 20, 1), ('isle_palm', 1.1, -10.6, 200, 1), ('isle_palm_bent', 4.9, -5.4, 45, 1), ('isle_palm', 8.8, -9.5, 90, 1), ('isle_palm', -9.8, -9.6, 140, 1), ('isle_palm_bent', -8.2, -3.6, -30, 1), ('isle_palm', 13.5, -14, 0, 1),
            ('isle_boulder', 6.6, -2.4, 40, 1), ('isle_boulder', 7.8, .4, 160, 1), ('isle_boulder', -3.6, -7.4, 250, 1), ('isle_spring', -.9, -5.6, 5, 1), ('isle_fruit_bush', 2.6, -6.0, 0, 1), ('isle_fruit_bush', 7.2, -7.2, 120, 1), ('isle_driftwood', -3.4, -.9, 18, 1), ('isle_driftwood', 4.1, 1.8, 120, 1),
            ('isle_fern', -2.9, -6.0, 0, 1), ('isle_fern', 1.2, -7.0, 70, 1), ('isle_fern', 5.7, -6.4, 30, 1), ('isle_bush', -5.6, -6.6, 0, 1), ('isle_bush', 3.9, -8.2, 90, 1), ('isle_bush', -1.6, -9.0, 50, 1), ('isle_bush', 9.8, -7.4, 10, 1), ('isle_fern', -7.0, -6.2, 200, 1)): pv.spawn(n, (x, G(x, z) - (.1 if s else 0), z), yw)
        for n, x, z, yw in (('sea_cask', 3.6, 10.2, 40), ('sea_crate', .2, 9.9, 25), ('sea_plank', 6.8, 10.6, 65)): pv.spawn(n, (x, .32 * math.sin(.27 * .8 * x) * 0 + .12, z), yw)
        pv.spawn(CAP, (-3.1, G(-3.1, 3.4), 3.4), 160); e = os.environ.get('SEAWARD'); shot(out, *(((-7.2, 3.1, 8.3), (2.2, 1.75, -2.2), 58) if not e else ((-.6, 3.0, -1.6), (-.4, .9, 9), 56)), a)
main()
