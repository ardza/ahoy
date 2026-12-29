"""Procedural painted materials, baking to trim atlases or unique textures, FBX export."""
import bpy, math, os, struct, zlib, time, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.environ.get('AHOY_MODELS', os.path.normpath(HERE + '/../../../Assets/Resources/Models'))
TILE = 3.0   # metres of plank per atlas width (2048 px -> 683 px/m)
def lin(h, k=1.):
    h = h.lstrip('#'); return tuple(min(1, k * ((c/12.92) if c <= .04045 else ((c+.055)/1.055)**2.4)) for c in (int(h[i:i+2], 16)/255 for i in (0, 2, 4))) + (1,)
def mul(c, k, w=0.): return (min(1, c[0]*k*(1+w)), min(1, c[1]*k), min(1, c[2]*k*(1-w)), 1)
g = lambda v: (v, v, v, 1)
Sock = bpy.types.NodeSocket
class N:
    def __init__(s, m): s.t = m.node_tree; s.t.nodes.clear()
    def n(s, ty, ins={}, **k):
        o = s.t.nodes.new(ty)
        for a, b in k.items(): setattr(o, a, b)
        for a, b in ins.items():
            if isinstance(b, Sock): s.t.links.new(b, o.inputs[a])
            else: o.inputs[a].default_value = b
        return o
    def ramp(s, f, stops, ease=False):
        r = s.n('ShaderNodeValToRGB', {'Fac': f}); r.color_ramp.interpolation = 'EASE' if ease else 'LINEAR'; e = r.color_ramp.elements; e.remove(e[-1]); e[0].position, e[0].color = stops[0]
        for p, c in stops[1:]: e.new(p).color = c
        return r.outputs[0]
    def mix(s, f, a, b, bl='MIX'):
        m = s.n('ShaderNodeMix', data_type='RGBA', blend_type=bl)
        for i, v in ((0, f), (6, a), (7, b)):
            if isinstance(v, Sock): s.t.links.new(v, m.inputs[i])
            else: m.inputs[i].default_value = v
        return m.outputs[2]
    def m(s, op, a, b=0., c=None, clamp=False):
        q = {0: a, 1: b}
        if c is not None: q[2] = c
        return s.n('ShaderNodeMath', q, operation=op, use_clamp=clamp).outputs[0]
    def add(s, a, b): return s.m('ADD', a, b)
    def mul(s, a, b): return s.m('MULTIPLY', a, b)
    def step(s, x, a, b): return s.n('ShaderNodeMapRange', {0: x, 1: a, 2: b, 3: 0., 4: 1.}, interpolation_type='SMOOTHSTEP').outputs[0]
    def noise(s, co, sc, d=2, r=.5, off=(0, 0, 0)): return s.n('ShaderNodeTexNoise', {'Vector': s.n('ShaderNodeMapping', {'Vector': co, 'Scale': sc, 'Location': off}).outputs[0], 'Scale': 1., 'Detail': d, 'Roughness': r}).outputs[0]

# ---------------------------------------------------------------- materials: f(n, e) -> dict(col, rough, metal, h, glow)
def wood(c, paint=None, chip=.35, rough=.55, wear=.8, tone=1., knots=True, seed=0., grime=.35):
    c = lin(c)
    def f(n, e):
        P = e.P; o = lambda k: (seed * 3.1 + k, seed * 7.7 + k * 2, seed * 1.3 + k * 5)
        sep = n.n('ShaderNodeSeparateXYZ', {0: P}); w = n.mul(n.m('SUBTRACT', n.noise(P, (.9, .9, 3), 1, off=o(1)), .5), .16)
        h = 0.; ring = 0.
        if knots:
            v = n.n('ShaderNodeTexVoronoi', {'Vector': n.n('ShaderNodeMapping', {'Vector': P, 'Scale': (1.1, 1.1, 2.6), 'Location': o(9)}).outputs[0], 'Scale': 1., 'Randomness': 1.}).outputs[0]
            ring = n.step(v, .34, .02); w = n.add(w, n.mul(ring, .10))
        Q = n.n('ShaderNodeCombineXYZ', {0: sep.outputs[0], 1: sep.outputs[1], 2: n.add(sep.outputs[2], w)}).outputs[0]
        a = n.noise(Q, (.55, .55, 11), 2, .5, o(2)); b = n.noise(Q, (.8, .8, 34), 1, .5, o(3)); d = n.noise(P, (.8, .8, 2.2), 2, .5, o(4))
        col = n.ramp(a, [(.30, mul(c, .60, .10)), (.47, mul(c, .92, .03)), (.58, mul(c, 1.12)), (.72, mul(c, 1.28, .02))], True)
        ln = n.step(b, .47, .33); col = n.mix(n.mul(ln, .28), col, mul(c, .42, .12))
        col = n.mix(n.mul(n.step(d, .45, .75), .45), col, mul(c, 1.35, -.10)); col = n.mix(n.mul(n.step(d, .45, .25), .35), col, mul(c, .62, .22))
        if knots: k = n.step(v, .10, .055); col = n.mix(n.mul(k, .75), col, mul(c, .30, .1))
        h = n.add(n.mul(a, .5), n.mul(ln, -.28))
        if knots: h = n.add(h, n.mul(k, -.25))
        r = n.add(rough + .03, n.mul(d, .14)); br = n.noise(P, (3, 3, 9), 2, .55, o(6))
        col = n.n('ShaderNodeHueSaturation', {'Hue': .507, 'Saturation': .87, 'Value': .97, 'Fac': 1., 'Color': col}).outputs[0]
        if paint:
            p = lin(paint); pc = n.ramp(n.noise(Q, (.7, .7, 14), 2, .5, o(7)), [(.3, mul(p, .74)), (.5, p), (.7, mul(p, 1.28))], True)
            st = n.noise(P, (1.6, 1.6, 22), 3, .6, o(8)); m = n.step(n.add(n.add(n.mul(st, .62), n.mul(a, .20)), n.mul(e.edge, .40)), .95 - chip * .5, .89 - chip * .5)   # paint goes at the edges first, in streaks along the grain
            col = n.mix(m, col, pc); h = n.add(n.mul(h, .5), n.mul(m, .30)); r = n.add(n.mul(m, -.10), r)
        ew = n.mul(n.step(n.add(e.edge, n.mul(n.m('SUBTRACT', br, .5), .9)), .35, .8), wear); col = n.mix(n.mul(ew, .55), col, mul(c, 1.9, .02))
        col = n.mix(n.mul(e.cav, grime), col, mul(c, .22, .1))
        return dict(col=col, rough=r, h=h, dist=.011)
    return f
def endg(c):
    c = lin(c)
    def f(n, e):
        d = n.n('ShaderNodeVectorMath', {0: n.n('ShaderNodeCombineXYZ', {0: n.m('SUBTRACT', n.m('FRACT', n.mul(e.u, 5 / TILE * 1.)), .5), 1: n.m('SUBTRACT', e.f, .5)}).outputs[0]}, operation='LENGTH').outputs['Value']
        w = n.m('SINE', n.add(n.mul(d, 46.), n.mul(n.noise(e.P, (9, 9, 9), 2), 7))); q = n.add(n.mul(w, .5), .5); q2 = n.noise(e.P, (3, 3, 3), 2)
        col = n.mix(n.mul(q, .5), mul(c, 1.15), mul(c, .62, .1)); col = n.mix(n.step(q2, .6, .3), col, mul(c, .7))
        return dict(col=n.mix(n.mul(e.cav, .4), col, mul(c, .3)), rough=.72, h=n.mul(q, -.3), dist=.008)
    return f
def metal(c, rust=None, rough=.42, hammered=.6, amount=.4, edge=1.9, met=1.):
    c = lin(c)
    def f(n, e):
        a = n.noise(e.P, (3.2, 3.2, 3.2), 3); b = n.noise(e.P, (14, 14, 14), 1); col = n.ramp(a, [(.3, mul(c, .72)), (.55, c), (.75, mul(c, 1.3))], True)
        m = met; r = n.add(rough - .1, n.mul(a, .22))
        if rust: k = n.mul(n.step(n.add(a, n.mul(n.noise(e.P, (9, 9, 9), 2), .4)), .70 - amount * .3 + .12, .82 - amount * .3 + .12), .9); k = n.m('MAXIMUM', k, n.mul(e.cav, .8)); col = n.mix(k, col, lin(rust)); m = n.m('SUBTRACT', met, n.mul(k, .8 * met)); r = n.add(r, n.mul(k, .3))
        col = n.mix(n.mul(e.edge, .5), col, mul(c, edge)); col = n.mix(n.mul(e.cav, .4), col, mul(c, .25))
        return dict(col=col, rough=r, metal=m, h=n.mul(b, hammered), dist=.007)
    return f
def rope(c, strands=3, per=24, deep=1.):
    c = lin(c)
    def f(n, e):
        ph = n.add(n.mul(e.f, float(strands)), n.mul(e.u, per * strands / 3.)); s = n.m('ABSOLUTE', n.m('SINE', n.mul(ph, math.pi))); d = n.noise(e.P, (2.5, 2.5, 2.5), 2)
        fib = n.m('SINE', n.mul(n.add(n.mul(e.f, float(strands * 4)), n.mul(e.u, per * strands * -2.)), math.tau))
        col = n.ramp(s, [(.0, mul(c, .26, .14)), (.3, mul(c, .58, .08)), (.65, mul(c, .98, .02)), (1., mul(c, 1.22))], True); col = n.mix(n.mul(n.step(d, .5, .75), .4), col, mul(c, .7, .05)); col = n.mix(n.mul(e.cav, .3), col, mul(c, .3)); col = n.mix(n.add(.06, n.mul(fib, .06)), col, mul(c, .5))
        return dict(col=col, rough=.86, h=n.mul(s, deep), dist=.014)
    return f
def cloth(c, c2=None, stripes=0, stain=.35, weave=.25, rough=.85, axis='f', seed=0.):
    c = lin(c)
    def f(n, e):
        a = n.noise(e.P, (.9, .9, 2.0), 3, .5, (seed, 0, 0)); b = n.noise(e.P, (4, 4, 5), 2, off=(seed, 4, 0)); base = c
        if c2: t = n.m('FRACT', n.mul(e.f if axis == 'f' else e.u, float(stripes))); base = n.mix(n.step(t, .47, .53), c, lin(c2))
        col = n.mix(1., base, n.ramp(a, [(.3, (.74, .68, .62, 1)), (.5, g(.96)), (.72, g(1.16))], True), 'MULTIPLY'); col = n.mix(n.mul(n.step(b, .52, .72), stain), col, n.mix(1., col, (.66, .55, .42, 1), 'MULTIPLY'))
        w = n.m('MAXIMUM', n.m('SINE', n.mul(e.u, math.tau * 150)), n.m('SINE', n.mul(e.v, math.tau * 150))); col = n.mix(n.mul(e.edge, .25), col, mul(c, 1.35)); col = n.mix(n.mul(e.cav, .35), col, n.mix(1., col, (.35, .3, .3, 1), 'MULTIPLY'))
        return dict(col=col, rough=rough, h=n.add(n.mul(w, weave * .15), n.mul(a, 1.2)), dist=.012)
    return f
def rugs():
    """woven runner: plain red field worn pale down the middle, one ochre line, dark border"""
    def f(n, e):
        d = n.m('ABSOLUTE', n.m('SUBTRACT', e.f, .5)); a = n.noise(e.P, (.9, .9, 2.4), 3); b = n.noise(e.P, (6, 6, 1.2), 2)
        col = n.mix(n.mul(n.step(n.add(d, n.mul(a, .22)), .26, .08), .45), lin('#8a2a30'), lin('#b8705a')); col = n.mix(n.step(d, .355, .362), col, lin('#c39a55')); col = n.mix(n.step(d, .385, .392), col, lin('#2a3350')); col = n.mix(n.step(d, .462, .468), col, lin('#8a2a30'))
        col = n.mix(1., col, n.ramp(n.add(n.mul(a, .6), n.mul(b, .4)), [(.3, g(.72)), (.5, g(.98)), (.7, g(1.14))], True), 'MULTIPLY'); return dict(col=col, rough=.9, h=n.mul(b, .8), dist=.008)
    return f
def plain(c, rough=.6, var=.2, bump=.25, sc=4., met=0., spots=None):
    c = lin(c)
    def f(n, e):
        a = n.noise(e.P, (sc,) * 3, 3); col = n.ramp(a, [(.3, mul(c, 1 - var, .05)), (.5, c), (.7, mul(c, 1 + var))], True)
        if spots: col = n.mix(n.mul(n.step(n.noise(e.P, (sc * 4,) * 3, 1), .62, .70), .8), col, lin(spots))
        col = n.mix(n.mul(e.edge, .4), col, mul(c, 1.5)); col = n.mix(n.mul(e.cav, .5), col, mul(c, .35, .1))
        return dict(col=col, rough=rough, metal=met, h=n.mul(a, bump), dist=.012)
    return f
def glass(c='#ffb648', hot='#ffe39a', glow=1.):
    def f(n, e):
        a = n.noise(e.P, (2.2, 2.2, 3.4), 2); return dict(col=n.ramp(a, [(.32, lin(c, .75)), (.5, lin(c)), (.7, lin(hot))], True), rough=.16, h=n.mul(a, .8), dist=.01, glow=n.mul(n.add(.55, n.mul(a, .7)), glow))
    return f
def brick(c='#a5502f'):
    c = lin(c)
    def f(n, e):
        r = n.mul(e.f, 4.); row = n.m('FLOOR', r); x = n.add(n.mul(e.u, 5.), n.mul(row, .5)); d = n.m('MINIMUM', n.m('PINGPONG', x, .5), n.mul(n.m('PINGPONG', r, .5), .55)); k = n.step(d, .03, .10); q = n.n('ShaderNodeTexWhiteNoise', {0: n.n('ShaderNodeCombineXYZ', {0: n.m('FLOOR', n.m('MODULO', n.add(x, 100.), 15.)), 1: row}).outputs[0]}).outputs[0]
        col = n.mix(q, mul(c, .65), mul(c, 1.25)); col = n.mix(k, lin('#7d6a5a'), col); return dict(col=n.mix(n.mul(e.cav, .4), col, lin('#1c1210')), rough=.85, h=n.mul(k, 1.4), dist=.014)
    return f
def bronze_old():
    def f(n, e):
        a = n.noise(e.P, (2.4, 2.4, 2.4), 4, .6); d = n.noise(e.P, (1.1, 1.1, 6), 3); dr = n.noise(e.P, (.8, .8, 16), 2)
        col = n.ramp(n.add(n.mul(a, .7), n.mul(d, .3)), [(.33, lin('#173f3a')), (.46, lin('#2f7d6c')), (.56, lin('#5cae94')), (.64, lin('#8a6a34')), (.74, lin('#b98a3c'))], True)
        col = n.mix(n.mul(n.step(dr, .56, .70), .75), col, lin('#0d2422')); col = n.mix(n.mul(e.edge, .6), col, lin('#d8b15a')); col = n.mix(n.m('MINIMUM', n.mul(e.cav, 1.1), 1.), col, lin('#06100f'))
        return dict(col=col, rough=n.ramp(a, [(.4, g(.68)), (.65, g(.34))]), metal=n.ramp(a, [(.45, g(.35)), (.62, g(.95))]), h=n.mul(a, .8), dist=.012)
    return f

MATS = {
 'deck': [wood('#a8663c', seed=1), wood('#96552f', seed=2), wood('#b87742', seed=3), wood('#8c4d2e', seed=4), wood('#a45f35', seed=5), wood('#c0834c', seed=6)],
 'plank': [wood('#8f4f2b', seed=11), wood('#7c4023', seed=12), wood('#a05c30', seed=13), wood('#86472a', seed=14)],
 'honey': [wood('#c17c39', seed=21), wood('#b06a2f', seed=22), wood('#cd8c44', seed=23), wood('#a9622c', seed=24)],
 'beam': [wood('#5e301c', seed=31, rough=.5), wood('#6b3921', seed=32, rough=.5)],
 'trim': [wood('#a8652c', '#c98f38', .24, .50, seed=41), wood('#a8652c', '#bd8232', .36, .50, seed=42)],
 'honeyd': [wood('#cf9450', seed=25)], 'trimworn': [wood('#b9793c', '#c98f38', 1.32, .42, seed=43)],
 'teal': [wood('#8a4f2c', '#1c6570', .16, seed=51), wood('#8a4f2c', '#22737a', .28, seed=52)],
 'red': [wood('#8a4f2c', '#a92f27', .30, seed=55)],
 'navy': [wood('#6b3a22', '#26324e', .30, seed=57)],
 'tar': [wood('#4a2718', seed=61, rough=.42), wood('#3c2219', seed=62, rough=.42)],
 'weed': [wood('#4f5a34', seed=63, rough=.38), wood('#5d4a2c', seed=64, rough=.38)],
 'end': [endg('#c2844a')], 'enddark': [endg('#8a5530')],
 'iron': [metal('#34363f', '#6a3c28', .48, amount=.02, met=.85)], 'gun': [metal('#262a36', '#54301f', .36, amount=.05, met=.8, hammered=.25)], 'steel': [metal('#8b929b', '#8a4a2a', .36, amount=.2)],
 'wool': [cloth('#7d8a5c', weave=1.6, stain=.25)], 'woolstripe': [cloth('#7d8a5c', '#c9a84e', 3, .2)], 'pitch': [plain('#1c1614', .16, .3, .3, 5)], 'stone': [plain('#d3a869', .30, .2, .2, 4)], 'stonedark': [plain('#6e3a20', .24, .25, .2, 4)],
 'silver': [metal('#c9ccd2', '#4a4650', .20, .25, .10, 1.25)], 'straw': [cloth('#dcb35c', weave=2., stain=.2)], 'oilskin': [plain('#d9a024', .38, .2, .3, 6)], 'felt': [plain('#28232c', .75, .3, .2, 6)],
 'brass': [metal('#e0a63a', '#7a4f1c', .28, .3, .1, 1.5)], 'tin': [metal('#c9b06c', '#8f5a2c', .38, .4, .04, 1.4)], 'copper': [metal('#c8703f', '#6a3a22', .34, .5, .02, 1.35)],
 'rope': [rope('#d8b277')], 'ropebig': [rope('#d8b277', per=8)], 'ropedark': [rope('#8d6a43')],
 'sail': [cloth('#eadcb6', seed=1), cloth('#e2d2a8', seed=5), cloth('#efe3c2', seed=9)], 'sailred': [cloth('#b03a2e')], 'linen': [cloth('#f1e6cf', stain=.15)],
 'clothred': [cloth('#a4262c', stain=.2)], 'clothteal': [cloth('#1f7f80', stain=.2)], 'clothgold': [cloth('#d99a2c', stain=.2)], 'stripe': [cloth('#f0e6cf', '#2f5f86', 4, .15)], 'rug': [rugs()], 'sack': [cloth('#b8915c', weave=1.)],
 'glass': [glass()], 'ember': [glass('#ff5a14', '#ffc04a')], 'glassdim': [glass('#4a8f8c', '#8fd0bd', .0)], 'bottle': [plain('#2f7a4a', .14, .3, .2)], 'bottleb': [plain('#7a3a1a', .14, .3, .2)],
 'brick': [brick()], 'leather': [plain('#7a3d22', .5, .3, .5, 7)], 'leatherdark': [plain('#3e2119', .5, .3, .5, 7)], 'paper': [plain('#ecd9a8', .8, .16, .1, 3)], 'wax': [plain('#f4e7c4', .45, .1, .1)], 'china': [plain('#efe8d8', .2, .08, .05)],
 'bookr': [plain('#93302a', .55, .25, .2)], 'bookg': [plain('#2f6b52', .55, .25, .2)], 'bookb': [plain('#2d4d78', .55, .25, .2)],
 'lime': [plain('#8fc02f', .38, .22, .5, 9, spots='#c3dc5a')], 'onion': [plain('#d08a3c', .4, .25, .2, 7)], 'meat': [plain('#a8402f', .4, .25, .3, 6)], 'coal': [plain('#1e1a1c', .7, .4, 1.2, 12)], 'bone': [plain('#e9dcbd', .5, .1, .2)],
 'skin': [plain('#e2925c', .6, .10, .1, 3)], 'hair': [wood('#6a2f1e', knots=False, seed=70)], 'blond': [wood('#e6c57e', knots=False, seed=71)], 'ink': [plain('#1d2033', .5, .25, .2)], 'white': [plain('#f6efe0', .5, .05, .1)], 'eye': [plain('#1f8a78', .3, .1, 0)], 'canvas': [plain('#2d6f74', .75, .35, .4, 5)], 'cream': [plain('#f0d9a0', .7, .12, .3, 4)],
 'bronze': [bronze_old()], 'barnacle': [plain('#cfc4a4', .85, .3, .8, 14)], 'paintblue': [plain('#2d74a8', .5, .2, .2, 5)], 'paintyellow': [plain('#e3b13a', .5, .2, .2, 5)], 'paintred': [plain('#b5382c', .5, .2, .2, 5)],
}
WRAPV = {'rope', 'ropebig', 'ropedark'}
# ---------------------------------------------------------------- node trees
class Env: pass
def _attr(n, name, out='Fac'): return n.n('ShaderNodeAttribute', attribute_name=name).outputs[out]
def build(fn, name, atlas):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = N(m); e = Env(); uv = n.n('ShaderNodeSeparateXYZ', {0: n.n('ShaderNodeUVMap', uv_map='uvm').outputs[0]}); e.u, e.v = uv.outputs[0], uv.outputs[1]; rnd = _attr(n, 'rnd'); e.f = _attr(n, 'vf')
    if atlas:
        a = n.mul(e.u, math.tau / TILE); R = TILE / math.tau; e.P = n.n('ShaderNodeCombineXYZ', {0: n.mul(n.m('COSINE', a), R), 1: n.mul(n.m('SINE', a), R), 2: n.add(e.v, n.mul(rnd, 37.))}).outputs[0]
        d = n.m('ABSOLUTE', n.m('SUBTRACT', e.f, .5)); e.edge = n.step(d, .40, .47); e.cav = n.mul(n.step(d, .30, .42), .25); e.ao = 1.; bn = None
        if name.split('#')[0] in WRAPV | {'glass', 'ember', 'sail', 'brick'}: e.edge = 0.; e.cav = 0.
        e.edge = n.add(e.edge, 0.); e.cav = n.add(e.cav, 0.)
    else:
        e.P = n.n('ShaderNodeCombineXYZ', {0: n.add(e.u, n.mul(rnd, 11.)), 1: n.mul(rnd, 37.), 2: n.add(e.v, n.mul(rnd, 23.))}).outputs[0]
        ao = n.n('ShaderNodeAmbientOcclusion', {'Distance': .22}); ao.samples = 8; e.ao = n.m('POWER', ao.outputs['AO'], .8); ao2 = n.n('ShaderNodeAmbientOcclusion', {'Distance': .05}); ao2.samples = 8
        bv = n.n('ShaderNodeBevel', {'Radius': .010}); bv.samples = 6; bn = bv.outputs[0]; dt = n.n('ShaderNodeVectorMath', {0: bn, 1: n.n('ShaderNodeNewGeometry').outputs['Normal']}, operation='DOT_PRODUCT').outputs['Value']
        e.edge = n.mul(n.step(dt, .985, .90), n.step(ao2.outputs['AO'], .55, .9)); e.cav = n.step(ao2.outputs['AO'], .8, .25)
    q = fn(n, e); tint = _attr(n, 'Col', 'Color')
    col = q['col'] if atlas else n.mix(1., q['col'], tint, 'MULTIPLY')
    A = n.n('ShaderNodeEmission', {0: col}); B = n.n('ShaderNodeEmission', {0: n.n('ShaderNodeCombineColor', {0: q.get('metal', 0.), 1: e.ao, 2: q['rough']}).outputs[0]}); D = n.n('ShaderNodeEmission', {0: n.n('ShaderNodeCombineColor', {0: q.get('glow', 0.)}).outputs[0]})
    bi = {'Height': q['h'], 'Distance': q.get('dist', .01), 'Strength': 1.}
    if bn: bi['Normal'] = bn
    C = n.n('ShaderNodeBsdfPrincipled', {'Normal': n.n('ShaderNodeBump', bi).outputs[0]}); O = n.n('ShaderNodeOutputMaterial'); T = n.n('ShaderNodeTexImage')
    n.t.nodes.active = T; REG[m.name] = (n.t, {'albedo': A, 'mask': B, 'glow': D, 'normal': C}, O, T); return m
REG = {}
def png(path, a):
    """a: H x W x C uint8, row 0 at the top"""
    h, w, c = a.shape; x = a.astype(np.int16).reshape(h, w * c); up = np.vstack([np.zeros((1, w * c), np.int16), x[:-1]]); lf = np.hstack([np.zeros((h, c), np.int16), x[:, :-c]]); ul = np.hstack([np.zeros((h, c), np.int16), up[:, :-c]])
    p = lf + up - ul; pa, pb, pc = abs(p - lf), abs(p - up), abs(p - ul); pae = np.where((pa <= pb) & (pa <= pc), lf, np.where(pb <= pc, up, ul)); cand = [x, x - lf, x - up, x - ((lf + up) >> 1), x - pae]; cand = [q.astype(np.uint8) for q in cand]
    cost = np.stack([np.abs(q.astype(np.int8).astype(np.int16)).sum(1) for q in cand]); best = cost.argmin(0); raw = b''.join(bytes([best[i]]) + cand[best[i]][i].tobytes() for i in range(h)); ch = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, {1: 0, 3: 2, 4: 6}[c], 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw, 9)) + ch(b'IEND', b''))
def setup(samples=4):
    S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.device = 'CPU'; S.render.threads_mode = 'FIXED'; S.render.threads = 2; S.cycles.samples = samples; S.cycles.use_denoising = False; S.cycles.use_adaptive_sampling = False; S.render.bake.use_clear = True; S.render.use_persistent_data = False
def bake(ob, name, w, h, samples, margin=8):
    """bakes whatever materials sit on ob through its 'UVMap' layer"""
    t0 = time.time(); ob.data.uv_layers.active = ob.data.uv_layers['UVMap']; ob.data.uv_layers['UVMap'].active_render = True; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; R = {}
    for ps in ('albedo', 'normal', 'mask', 'glow'):
        if ps == 'glow' and not any(k in str([m.name for m in ob.data.materials]) for k in ('glass', 'ember')): R[ps] = np.zeros((h, w, 4), np.float32); continue
        im = bpy.data.images.new('b', w, h, float_buffer=True, alpha=False); im.colorspace_settings.name = 'Non-Color'
        for m in ob.data.materials: t, outs, O, T = REG[m.name]; T.image = im; t.links.new(outs[ps].outputs[0], O.inputs[0])
        setup(samples if ps != 'normal' else max(4, samples // 2)); bpy.ops.object.bake(type='NORMAL' if ps == 'normal' else 'EMIT', margin=margin, margin_type='EXTEND')
        a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); R[ps] = a.reshape(h, w, 4)[::-1]; bpy.data.images.remove(im)
    c = np.clip(R['albedo'][..., :3], 0, 1); c = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055); q = lambda x: (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8); os.makedirs(OUT, exist_ok=True)
    png(f'{OUT}/{name}_albedo.png', q(c)); png(f'{OUT}/{name}_normal.png', q(R['normal'][..., :3])); m = R['mask']; png(f'{OUT}/{name}_mask.png', q(np.stack([m[..., 0], m[..., 1], R['glow'][..., 0], 1 - m[..., 2]], -1))); 
    print('  baked', name, w, h, round(time.time() - t0, 1), 's', flush=True)
# ---------------------------------------------------------------- atlas
def layout(spec, size):
    """spec {mat: (variants, px)} -> {(mat, i): (v0, v1)} in 0..1, stretched to fill"""
    tot = sum(a * b for a, b in spec.values()); k = size / tot; y = 0; L = {}
    for mt, (cnt, px) in spec.items():
        for i in range(cnt): L[mt, i] = (y / size, (y + px * k) / size); y += px * k
    return L
def bands(spec, size, tile=TILE): L = layout(spec, size); return {m: (b - a) * tile for (m, i), (a, b) in L.items() if i == 0}
def atlas_bake(name, spec, size):
    L = layout(spec, size); P = []; F = []; UV = []; UM = []; VF = []; RN = []; me = bpy.data.meshes.new('atlas'); mats = []
    for k, ((mt, i), (a, b)) in enumerate(L.items()):
        n0 = len(P); P += [(0, a, 0), (1, a, 0), (1, b, 0), (0, b, 0)]; F.append((n0, n0+1, n0+2, n0+3)); UV += [(0, a), (1, a), (1, b), (0, b)]; p = 5 / size / (b - a); lo, hi = -p / (1 - 2*p), 1 + p / (1 - 2*p); H = (b - a) * TILE
        UM += [(0, lo * H), (TILE, lo * H), (TILE, hi * H), (0, hi * H)]; VF += [lo, lo, hi, hi]; RN.append(k * .37 % 1); mats.append(build(MATS[mt][i % len(MATS[mt])], f'{mt}#{i}', True))
    me.from_pydata([(x * TILE, y * TILE, 0) for x, y, _ in P], [], F); u = me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv', np.array(UV).ravel()); u = me.uv_layers.new(name='uvm'); u.data.foreach_set('uv', np.array(UM).ravel()); a = me.attributes.new('vf', 'FLOAT', 'CORNER'); a.data.foreach_set('value', VF); a = me.attributes.new('rnd', 'FLOAT', 'FACE'); a.data.foreach_set('value', RN)
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index', list(range(len(F)))); me.update(); ob = bpy.data.objects.new('atlas', me); bpy.context.scene.collection.objects.link(ob); bake(ob, name, size, size, 4, 2); bpy.data.objects.remove(ob)
def atlas_uv(ob, names, spec, size):
    me = ob.data; L = layout(spec, size); nl = len(me.loops); uvm = np.empty(nl * 2, np.float32); me.uv_layers['uvm'].data.foreach_get('uv', uvm); uvm = uvm.reshape(-1, 2); f = np.empty(nl, np.float32); me.attributes['vf'].data.foreach_get('value', f); np_ = len(me.polygons); r = np.empty(np_, np.float32); me.attributes['rnd'].data.foreach_get('value', r); mi = np.empty(np_, np.int32); me.polygons.foreach_get('material_index', mi); lp = np.empty(np_, np.int32); me.polygons.foreach_get('loop_total', lp); r = np.repeat(r, lp); mi = np.repeat(mi, lp)
    miss = [n for n in names if n not in spec]; assert not miss, f'{ob.name}: no atlas band for {miss}'
    v = np.zeros(nl)
    for k, nm in enumerate(names):
        cnt = spec[nm][0]; vi = (r * 9973).astype(int) % cnt; s = mi == k
        for i in range(cnt): a, b = L[nm, i]; p = 5 / size; t = s & (vi == i); v[t] = a + p + np.clip(f[t], 0, 1) * (b - a - 2 * p)
    o = np.stack([uvm[:, 0] / TILE, v], 1); u = me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv', o.astype(np.float32).ravel())
def pack_uv(ob, margin=.004):
    me = ob.data; me.uv_layers['pack'].name = 'UVMap'; me.uv_layers.active = me.uv_layers['UVMap']; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=margin, shape_method='AABB', rotate_method='AXIS_ALIGNED'); bpy.ops.object.mode_set(mode='OBJECT')
# ---------------------------------------------------------------- export
def vertex_ao(obs, rays=14, far=1.3):
    """soft occlusion between the parts of one model, into vertex colour alpha"""
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    V_, T_ = [], []; n = 0
    for ob in obs: me = ob.data; c = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', c); t = np.empty(len(me.loops), np.int64); me.loops.foreach_get('vertex_index', t); V_.append(c.reshape(-1, 3)); T_.append(t.reshape(-1, 3) + n); n += len(me.vertices)
    tree = BVHTree.FromPolygons(np.concatenate(V_).tolist(), np.concatenate(T_).tolist()); i = np.arange(rays) + .5; z = np.sqrt(1 - i / rays * .96); ph = i * 2.39996; D = np.stack([np.cos(ph) * np.sqrt(1 - z * z), np.sin(ph) * np.sqrt(1 - z * z), z], 1); cast = tree.ray_cast
    for ob, v in zip(obs, V_):
        me = ob.data; L = len(me.loops); t = np.empty(L, np.int64); me.loops.foreach_get('vertex_index', t); N_ = np.empty(L * 3); me.corner_normals.foreach_get('vector', N_); N_ = N_.reshape(-1, 3); P = v[t].reshape(-1, 3, 3); P = (P * .86 + P.mean(1, keepdims=True) * .14).reshape(-1, 3) + N_ * .012
        key = np.concatenate([t[:, None], np.round(N_ * 6)], 1); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); A = np.empty(len(first))
        for a, j in enumerate(first):
            n_ = N_[j]; u = np.cross(n_, (0, 0, 1) if abs(n_[2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u) + 1e-9; w = np.cross(n_, u); o = Vector(P[j]); s = 0.
            for d in (D[:, :1] * u + D[:, 1:2] * w + D[:, 2:] * n_).tolist():
                q = cast(o, d, far)[3]
                if q is not None: s += 1 - q / far
            A[a] = 1 - s / rays
        c = np.empty(L * 4, np.float32); C = me.color_attributes['Col']; C.data.foreach_get('color', c); c = c.reshape(-1, 4); c[:, 3] = np.clip(A[inv.ravel()] ** 1.15, .12, 1); C.data.foreach_set('color', c.ravel())
def export(obs, name, tint=True, ao=True):
    if tint and ao: vertex_ao(obs)
    os.makedirs(OUT, exist_ok=True); m = bpy.data.materials.new(name)
    for ob in obs:
        me = ob.data; me.materials.clear(); me.materials.append(m); me.polygons.foreach_set('material_index', np.zeros(len(me.polygons), np.int32))
        for l in ('uvm', 'pack'):
            if l in me.uv_layers: me.uv_layers.remove(me.uv_layers[l])
        for a in ('vf', 'rnd', 'grp'):
            if a in me.attributes: me.attributes.remove(me.attributes[a])
        if not tint: me.color_attributes.remove(me.color_attributes['Col'])   # unique textures already carry the tint
        else: c = me.color_attributes['Col']; q = np.empty(len(c.data) * 4, np.float32); c.data.foreach_get('color', q); q = q.reshape(-1, 4); q[:, :3] = np.clip(q[:, :3] * .5, 0, 1); c.data.foreach_set('color', q.ravel())   # half strength: the shader doubles it, 8 bit safe
    bpy.ops.object.select_all(action='DESELECT')
    for ob in obs: ob.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=False, mesh_smooth_type='OFF', use_triangles=False, colors_type='LINEAR', prioritize_active_color=False, bake_anim=False, add_leaf_bones=False, path_mode='STRIP', use_tspace=False)
    print(f'  {name}: {sum(len(o.data.polygons) for o in obs)} tris, {round(os.path.getsize(f"{OUT}/{name}.fbx") / 1e6, 2)} MB', flush=True)
