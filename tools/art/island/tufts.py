"""Grass and the big-leaved plant, painted on cut-out cards: python tufts.py [--geo] [names]. Texture 1024 x 512, two pictures side by side."""
import sys, math, time, bpy, numpy as np
from models import paint, V, unit, Y, TAU, GOLD, to_bl
from trees import Sheet, rgb, G
W, H, Q = 1024, 512, 512
def blade(s, x0, tip, h, w, cols, lit, over=0., root=.50):
    """a ribbon from the ground at x0, up to h and bending over towards tip. cols: root, middle, tip"""
    m = 22; t = np.linspace(0, 1, m); a = np.array([x0, -.01]); c = np.array([x0 + (tip - x0) * .22, h * (1. + .35 * over)]); b = np.array([tip, h * (1 - .55 * over)]); p = a * ((1 - t) ** 2)[:, None] + c * (2 * t * (1 - t))[:, None] + b * (t ** 2)[:, None]; n = s.n; pad = w + .02
    x0i, x1i = max(0, int((p[:, 0].min() - pad) * n)), min(n, int((p[:, 0].max() + pad) * n)); y0i, y1i = max(0, int((1 - p[:, 1].max() - pad) * n)), min(n, int((1 - p[:, 1].min() + pad) * n))
    if x1i - x0i < 2 or y1i - y0i < 2: return p[-1], p[-1] - p[-2]
    k = np.s_[y0i:y1i, x0i:x1i]; X, Yy = s.x[k], s.y[k]; best = np.full(X.shape, 9.); T = np.zeros(X.shape); S = np.zeros(X.shape)
    for i in range(m - 1):
        d = p[i + 1] - p[i]; L = np.hypot(*d) + 1e-9; d = d / L; u = np.clip(((X - p[i, 0]) * d[0] + (Yy - p[i, 1]) * d[1]) / L, 0, 1); ex, ey = X - p[i, 0] - d[0] * u * L, Yy - p[i, 1] - d[1] * u * L; q = np.hypot(ex, ey); z = q < best; best = np.where(z, q, best); T = np.where(z, (i + u) / (m - 1), T); S = np.where(z, -ex * d[1] + ey * d[0], S)
    hw = w * (.62 + .38 * np.sin(math.pi * np.clip(T * 1.25, 0, 1))) * np.clip(1 - T, 0, 1) ** .55 + .0006; mk = np.clip((hw - best) * n * .7 + .5, 0, 1); sh = np.clip((hw + .012 - best) / .014, 0, 1) * (1 - mk); s.c[k] *= (1 - .30 * sh)[..., None]
    r, mi, ti = cols; g = np.clip(T, 0, 1)[..., None]; col = np.where(g < .5, r + (mi - r) * g * 2, mi + (ti - mi) * (g * 2 - 1)); side = np.clip(S / hw, -1, 1); col = col * (1 + .15 * np.sign(side) * np.clip(abs(side) * 4, 0, 1))[..., None]; low = np.clip(Yy / .26, 0, 1) ** .8; col = col * lit * (root + (1 - root) * low)[..., None]
    K = mk[..., None]; s.c[k] = s.c[k] * (1 - K) + np.clip(col, 0, 1) * K; nx = side * .35; nn = np.stack([nx, 0 * nx + .15, np.ones_like(nx)], -1); nn /= np.linalg.norm(nn, axis=-1, keepdims=True); s.nr[k] = s.nr[k] * (1 - K) + nn * K; s.o[k] = s.o[k] * (1 - mk) + (.62 + .38 * low) * mk; s.a[k] = np.maximum(s.a[k], mk); return p[-1], p[-1] - p[-2]
FRESH = [G('#3a7d38', '#5fa93d', '#b2d65a'), G('#438538', '#74b840', '#c6de68'), G('#4d8c38', '#86bf44', '#d6e47a'), G('#347640', '#54a046', '#a0cc5c')]
DRY = [G('#7f8a3c', '#c0ae54', '#e6d48c'), G('#8a8a42', '#cdb65e', '#eedfa2')]
def tuft(seed, count, high, wide, dry, wth, ears=0, lean=0., foot=.20, n=Q * 2):
    """many thin blades of uneven length out of one narrow foot"""
    rg = np.random.default_rng(seed); s = Sheet(n)
    for i in range(count):
        q = i / count; x = .5 + rg.uniform(-1, 1) * foot * wide; out = (x - .5) / (foot * wide) * min(.30, .46 - foot) * wide + rg.normal(0, .10 if foot < .3 else .05) + lean; h = high * rg.uniform(.52, 1.) * (1 - .55 * min(1, abs(out) * 1.5)) * (1 - max(0, foot - .2) * 3.6 * (abs(x - .5) / foot / wide) ** 2); is_dry = rg.random() < dry; c = DRY[rg.integers(2)] if is_dry else FRESH[rg.integers(4)]
        tip = min(.965, max(.035, x + out)); e, d = blade(s, x, tip, h, wth * rg.uniform(.75, 1.25), c, (.70 + .36 * q) * rg.uniform(.92, 1.08), over=rg.uniform(.05, .75) if abs(out) > .08 else rg.uniform(0, .25))
    for i in range(ears):   # ripe stalks stand above the rest
        x = .5 + rg.uniform(-.16, .16) * wide; tip = min(.93, max(.07, x + rg.uniform(-.20, .20) + lean)); e, d = blade(s, x, tip, high * rg.uniform(.92, 1.02), wth * .42, DRY[i % 2], 1.02, over=.10, root=.6); d = unit(d)
        for j in range(15): p = e - d * j * .0095; a = math.atan2(d[1], d[0]) + (1 if j % 2 else -1) * .32; s.leaf(p, a, .027 + .008 * math.sin(j / 14 * math.pi), .17, G('#8a7434', '#c8a852', '#ecd894', '#f0e2ac'), 1.)
    return s.small()
def broad(seed, cols, n=Q * 2):
    """one big leaf, split between its side ribs, a hole or two along the middle, stem at the lower edge"""
    rg = np.random.default_rng(seed); s = Sheet(n); x = s.x - .5; y = s.y; stem = .10; t = np.clip((y - stem) / (.97 - stem), -.12, 1.02); bend = .035 * (np.sin(np.maximum(t, 0) * 2.6 + seed) - math.sin(seed)); xx = x - bend; tt = np.clip(t, 0, 1); hw = .455 * np.sin(math.pi * tt ** .62) ** .72 * (1 - .22 * tt); hw = np.where(t > 0, np.maximum(hw, 0), 0)
    v = (tt - abs(xx) * .85) * 7.0 + .15; cell = np.floor(v); f = v - cell; side = (xx > 0).astype(int); R = rg.uniform(0, 1, (2, 24)); ci = np.clip(cell.astype(int), 0, 23); rnd = R[side, ci]; r = abs(xx) / (hw + 1e-6)
    deep = .52 + .36 * rnd; gap = np.clip((r - deep) / (1 - deep), 0, 1) * (.10 + .10 * rnd) * (ci > 0) * (ci < 6); cutline = np.minimum(f, 1 - f); inside = (hw - abs(xx)) * n * .5; notch = (cutline - gap) / 7 * n * .8 + (gap <= 0) * 9; m = np.clip(np.minimum(inside, notch) + .5, 0, 1) * (hw > .004)
    hole = np.hypot((f - .5) * .85, (r - .27) * 3.0) - .20; m = m * np.where((rnd > .60) & (ci > 0) & (ci < 5), np.clip(hole / 7 * n * .5 + .5, 0, 1), 1)
    st = np.clip((.011 * (1.3 - .9 * tt) - abs(xx)) * n * .5 + .5, 0, 1) * (t < .97); m = np.maximum(m, st); a, b, c, rib = cols
    lam = np.clip(.18 + .62 * r + .20 * np.sin(tt * 3), 0, 1)[..., None]; col = np.where(lam < .5, a + (b - a) * lam * 2, b + (c - b) * (lam * 2 - 1)); vein = np.clip(1 - abs(f - .5) / (.045 * (1.2 - np.minimum(r, 1))), 0, 1) * (r < .93); fine = .05 * np.sin(v * 22) * (1 - vein); puff = np.sin(f * math.pi); col = col * (1 + .10 * np.sign(xx) + fine + .16 * (puff - .6))[..., None]; col = col + (rib - col) * np.clip(.55 * vein + .9 * st, 0, .9)[..., None]
    age = np.clip((r - .86) * 7, 0, 1) * np.clip(np.sin(v * 2.1 + seed) * 2 - .8, 0, 1) * (t > .02); col = col + (rgb('#c9b04e') - col) * (.7 * age)[..., None]; s.c = np.clip(col, 0, 1); s.a = m; nx = -np.sign(xx) * (np.cos(f * math.pi) * .35 + .25 * np.clip(r * 6, 0, 1)); nn = np.stack([nx, np.cos(f * math.pi) * .45, np.ones_like(nx)], -1); s.nr = nn / np.linalg.norm(nn, axis=-1, keepdims=True); s.o = .72 + .28 * np.clip(r * 2.2, 0, 1) * (.8 + .2 * puff); return s.small()
class Tuft:
    def __init__(s, seed): s.P = []; s.N = []; s.U = []; s.F = []; s.rg = np.random.default_rng(seed)
    def add(s, foot, side, up, out, wide, high, pic, curl=0., nb=2, na=1, flip=False, cup=0., grow=.45):
        """a card from foot along up, curling towards out. pic: 0 left, 1 right"""
        side, up, out = map(unit, (side, up, out)); b = len(s.P); m = .004
        for j in range(nb + 1):
            t = j / nb
            for i in range(na + 1): q = i / na - .5; p = foot + side * q * wide + up * high * t * (1 - .28 * curl * t) + out * high * curl * t * t - out * cup * (2 * q) ** 2; s.P.append(p); s.N.append(unit(Y + V(p[0], 0, p[2]) * grow)); u = (1 - i / na) if flip else i / na; s.U.append(((pic + m + (1 - 2 * m) * u) * .5, m + (1 - 2 * m) * t))
        for j in range(nb):
            for i in range(na): a = b + j * (na + 1) + i; s.F += [(a, a + 1, a + na + 2), (a, a + na + 2, a + na + 1)]
def stand(c, r, inner, outer, wide, high, low, lean, curl, nb=2, turn=0., wind=0.):
    """inner cards crossed in the middle, outer ones round them, leaning away"""
    rg = c.rg
    for i in range(inner): a = turn + i * math.pi / inner + rg.uniform(-.15, .15); d = V(math.sin(a), 0, math.cos(a)); c.add(d * rg.uniform(-.03, .03) - Y * .07, np.cross(Y, d), Y + d * .10 + V(wind, 0, 0), d, wide * rg.uniform(.92, 1.06), high * rg.uniform(.93, 1.) + .07, i % 2, curl * .35, nb, flip=i % 2)
    for i in range(outer): a = turn + .4 + i * TAU / outer + rg.uniform(-.22, .22); d = V(math.sin(a), 0, math.cos(a)); c.add(d * r - Y * .07, np.cross(Y, d), Y + d * lean + V(wind, 0, 0), d, wide * rg.uniform(.80, 1.02), low * rg.uniform(.86, 1.10) + .07, (i + 1) % 2, curl, nb, flip=i % 3 == 0)
def tall_a(c): stand(c, .16, 2, 4, 1.10, 1.02, .88, .42, .36, nb=3)
def tall_b(c): stand(c, .14, 2, 4, .96, 1.20, .92, .36, .32, nb=3, turn=.7)
def tall_c(c): stand(c, .20, 2, 4, 1.14, .84, .74, .60, .44, nb=3, turn=.3, wind=.10)
def low(c):
    """half a metre high and .3 to each side: the stones in the meadow are hidden by just that much"""
    stand(c, .10, 2, 4, .52, .50, .47, .26, .24, turn=.2); P = np.array(c.P); y = P[:, 1] > 0; w = np.abs(P[:, [0, 2]]).max(); P[:, [0, 2]] *= .36 / w; P[y, 1] *= .50 / P[:, 1].max(); c.P = list(P)
def bigleaf(c):
    """eight big leaves on stalks of uneven height, the lower ones hanging out to the sides"""
    rg = c.rg
    for i in range(8):
        inner = i < 3; a = i * GOLD * 1.02 + .3; d = V(math.sin(a), 0, math.cos(a)); s = np.cross(Y, d); h = (1.10, .94, .80)[i] if inner else (.50, .66, .56, .42, .62)[i - 3]; r = (.05, .12, .16)[i] if inner else .30 + .03 * (i % 3); L = (.80, .76, .72)[i] if inner else (.74, .66, .72, .60, .68)[i - 3]; b = d * r + Y * h; el = math.radians((38, 26, 18)[i] if inner else (4, 14, 8, -4, 10)[i - 3]); t = unit(d * math.cos(el) + Y * math.sin(el) + s * rg.uniform(-.18, .18)); up = np.cross(t, s); up = up if up[1] > 0 else -up
        c.add(b - t * L * .10, s, t, -up, L * .92, L, i % 2, .34 if inner else .46, 4, 2, cup=.045, grow=.30)
        for w in (0, 1): e = unit(s if w == 0 else d); f0 = len(c.P); g = d * .04 - Y * .06; mid = g * .4 + b * .6 - d * .05; c.P += [g - e * .030, g + e * .030, mid - e * .022, mid + e * .022, b - e * .014, b + e * .014]; c.N += [unit(Y + d * .5)] * 6; c.U += [(.25 + x, y) for y, z in ((.004, .004), (.03, .004), (.055, .004)) for x in (-z, z)]; c.F += [(f0, f0 + 1, f0 + 3), (f0, f0 + 3, f0 + 2), (f0 + 2, f0 + 3, f0 + 5), (f0 + 2, f0 + 5, f0 + 4)]
A = ('#1f6a3a', '#3a9444', '#86bd4c', '#c4d987'); B_ = ('#24733c', '#4aa344', '#a0c94f', '#d3e08f')
TUFTS = {'isle_tallgrass': (tall_a, lambda: tuft(1, 84, .97, 1., .10, .0135), lambda: tuft(2, 62, .97, .9, .18, .0130)), 'isle_tallgrass_b': (tall_b, lambda: tuft(3, 68, .97, .8, .14, .0130), lambda: tuft(4, 52, .88, .75, .20, .0128, ears=4)), 'isle_tallgrass_c': (tall_c, lambda: tuft(5, 84, .96, 1.1, .14, .0140, lean=.03), lambda: tuft(6, 70, .96, 1.05, .26, .0132, lean=.04)),
    'isle_grass': (low, lambda: tuft(7, 66, .98, 1., .08, .0190, foot=.31), lambda: tuft(8, 58, .98, 1., .16, .0185, foot=.31)), 'isle_bigleaf': (bigleaf, lambda: broad(1, G(*A)), lambda: broad(2, G(*B_)))}
def build(name, geo):
    fn, p0, p1 = TUFTS[name]; t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); c = Tuft(len(name) * 7 + ord(name[-1])); fn(c); f = lambda s: f'{paint.OUT}/{name}_{s}.png'; b = lambda v: (np.clip(v, 0, 1) * 255 + .5).astype(np.uint8); co = []
    if not geo:
        r = [p0(), p1()]; co = [round(float((q[1] > .45).mean()), 2) for q in r]; paint.png(f('albedo'), np.hstack([b(np.dstack([q[0], q[1]])) for q in r]).copy()); paint.png(f('normal'), np.hstack([b(q[2] * .5 + .5) for q in r]).copy()); paint.png(f('mask'), np.hstack([b(np.dstack([0 * q[1], q[3], 0 * q[1], 0 * q[1] + (.28 if 'leaf' in name else .16)])) for q in r]).copy())
    me = bpy.data.meshes.new(name); me.from_pydata(to_bl(np.array(c.P)).tolist(), [], c.F); me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([c.U[i] for q in c.F for i in q], np.float32).ravel()); me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); nl = to_bl(np.array(c.N)); me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.normals_split_custom_set([nl[i].tolist() for q in c.F for i in q]); paint.export([ob], name, tint=False, ao=False)
    P = np.array(c.P); print(f'  {name}: {len(c.F)} tris; cover {co}; x {P[:,0].min():.2f}..{P[:,0].max():.2f} y {P[:,1].min():.2f}..{P[:,1].max():.2f} z {P[:,2].min():.2f}..{P[:,2].max():.2f}; {time.time()-t0:.0f} s', flush=True)
if __name__ == '__main__': [build(n, '--geo' in sys.argv) for n in ([a for a in sys.argv[1:] if a in TUFTS] or TUFTS)]
