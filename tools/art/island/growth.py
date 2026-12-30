"""The growth a blade cuts down, what is left of it, the tall plant with long leaves, and the trees as seen from far off: python growth.py [names]
Leaves are cut out by the alpha of the albedo, as in trees.py. No bake: every picture here is drawn or taken from the near tree."""
import sys, os, math, time, bpy, numpy as np
import models, trees, tufts
from models import paint, Kit, V, unit, X, Y, Z, TAU, GOLD, curve, to_bl
from trees import Sheet, rgb, G
b8 = lambda v: (np.clip(v, 0, 1) * 255 + .5).astype(np.uint8)
class Mesh:
    """triangles with their own light and picture; part tells which child each belongs to"""
    def __init__(s, seed=1): s.P = []; s.N = []; s.U = []; s.F = []; s.G = []; s.part = 0; s.rg = np.random.default_rng(seed)
    def tri(s, *f): s.F.append(f); s.G.append(s.part)
    def quad(s, a, b, c, d): s.tri(a, b, c); s.tri(a, c, d)
    def grid(s, fn, na, nb, box, flip=False):
        """fn(q, t) -> point, normal for q across and t along, 0..1. box: u0, v0, u1, v1 in the picture"""
        o = len(s.P)
        for j in range(nb + 1):
            for i in range(na + 1): q, t = i / na, j / nb; p, n = fn(q, t); s.P.append(np.asarray(p, float)); s.N.append(unit(n)); q = 1 - q if flip else q; s.U.append((box[0] + (box[2] - box[0]) * q, box[1] + (box[3] - box[1]) * t))
        for j in range(nb):
            for i in range(na): a = o + j * (na + 1) + i; s.quad(a, a + 1, a + na + 2, a + na + 1)
    def tube(s, path, rad, n, box, caps=None, per=1.2):
        """bark runs to and fro along the strip, so that it never leaves it. caps: a box for the cut ends"""
        path = np.asarray(path, float); t = np.gradient(path, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; r = V(0, 0, 1) if abs(t[:, 2]).max() < .8 else X; L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]); o = len(s.P); m = n + 1
        for i, p in enumerate(path):
            a_ = unit(np.cross(r, t[i])); b_ = np.cross(t[i], a_); w = L[i] / per % 2; w = w if w < 1 else 2 - w
            for j in range(m): a = j / n * TAU; d = a_ * math.cos(a) + b_ * math.sin(a); s.P.append(p + d * rad[i]); s.N.append(d); s.U.append((box[0] + (box[2] - box[0]) * j / n, box[1] + (box[3] - box[1]) * w))
        for i in range(len(path) - 1):
            for j in range(n): a = o + i * m + j; s.quad(a, a + 1, a + m + 1, a + m)
        if caps:
            for i, sg in ((0, -1), (len(path) - 1, 1)):
                c = len(s.P); s.P += [s.P[o + i * m + j] for j in range(n)]; s.N += [t[i] * sg] * n; s.U += [((caps[0] + caps[2]) / 2 + (caps[2] - caps[0]) * .45 * math.cos(j / n * TAU), (caps[1] + caps[3]) / 2 + (caps[3] - caps[1]) * .45 * math.sin(j / n * TAU)) for j in range(n)]; [s.tri(c, c + j, c + j + 1) for j in range(1, n - 1)]
    def export(s, name, parts=None):
        P = to_bl(np.array(s.P)); N = to_bl(np.array(s.N)); F = np.array(s.F); Gp = np.array(s.G); g = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); sw = (g * N[F].mean(1)).sum(1) < 0; F[sw] = F[sw][:, ::-1]; U = np.array(s.U, np.float32); obs = []
        bpy.ops.wm.read_factory_settings(use_empty=True)
        for k, nm in enumerate(parts or [name]):
            f = F[Gp == k]; ix, inv = np.unique(f, return_inverse=True); inv = inv.reshape(f.shape); me = bpy.data.meshes.new(nm); me.from_pydata(P[ix].tolist(), [], inv.tolist()); me.uv_layers.new(name='UVMap').data.foreach_set('uv', U[f.ravel()].ravel()); me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); me.polygons.foreach_set('use_smooth', np.ones(len(f), bool)); me.normals_split_custom_set(N[f.ravel()].tolist()); ob = bpy.data.objects.new(nm, me); bpy.context.scene.collection.objects.link(ob); obs.append(ob)
        paint.export(obs, name, tint=False, ao=False); Q = np.array(s.P)[np.unique(F)]; print(f'  {name}: {len(F)} tris', [int((Gp == k).sum()) for k in range(len(obs))], 'x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f' % tuple(v for i in range(3) for v in (Q[:, i].min(), Q[:, i].max())), flush=True)
def save(name, col, al, nr, oc, smooth=.2):
    f = lambda q: f'{paint.OUT}/{name}_{q}.png'; paint.png(f('albedo'), b8(np.dstack([col, al])).copy()); paint.png(f('normal'), b8(nr * .5 + .5).copy()); z = np.zeros_like(oc); paint.png(f('mask'), b8(np.dstack([z, oc, z, z + smooth])).copy())
# ------------------------------------------------------------------ the curtain
PALE = (G('#4f6a26', '#7f9a35', '#b4c154', '#cdd378'), G('#6d8a2e', '#a6b944', '#dcdc74', '#ece9a4'), G('#8aa038', '#c3cc58', '#efe892', '#f6f0bd'))
def flower(s, at, r, rg):
    a0 = rg.uniform(0, TAU)
    for i in range(5): s.leaf(np.array(at), a0 + i * TAU / 5, r, .36, G('#d9b9a0', '#f7ead6', '#fff8ea', '#f3dcc0'), 1.)
    s.twig(np.array(at) - .004, np.array(at) + .004, r * .24, '#d9962e')
def wallpic(seed, n=1024):
    """leaves over leaves, closed in the middle and ragged all round"""
    rg = np.random.default_rng(seed); s = Sheet(n); k = (abs(s.x - .5) < .43) & (abs(s.y - .5) < .43); s.c[:] = rgb('#33441d'); s.a[k] = 1; m = 1150
    for i in range(m):
        q = i / m; L = rg.uniform(.085, .135) * (1.25 - .35 * q); an = -math.pi / 2 + rg.normal(0, .75); at = rg.uniform(.03, .97, 2); e = at + np.array([math.cos(an), math.sin(an)]) * L
        if min(at.min(), e.min(), 1 - at.max(), 1 - e.max()) < .02: continue
        s.leaf(at, an, L, rg.uniform(.24, .32), PALE[0 if q < .45 else 1 if rg.random() < .78 else 2], (.50 + .52 * q) * rg.uniform(.88, 1.1), rg.uniform(-.25, .25))
    for i in range(5): flower(s, (rg.uniform(.15, .85), (.2, .75, .45, .88, .6)[i]), .040, rg)
    return s.small()
def spraypic(seed, tone, lit, fl):
    c, al, nr, oc = trees.spray(seed, PALE[tone], lit)
    if fl:
        rg = np.random.default_rng(seed); s = Sheet(1024); [flower(s, p, .062, rg) for p in ((.40, .78), (.60, .62), (.33, .52), (.55, .88), (.68, .42))]; c2, a2, n2, o2 = s.small(); m = a2[..., None]; c = c * (1 - m) + c2 * m; al = np.maximum(al, a2); nr = nr * (1 - m) + n2 * m; oc = oc * (1 - a2) + a2
    return c, al, nr, oc
def barkpic(h, w, seed=3):
    rg = np.random.default_rng(seed); y, x = np.mgrid[0:h, 0:w]; x = x / w * TAU; y = y / h; g = sum(rg.uniform(.4, 1) * np.sin(x * f + rg.uniform(0, 6) + 1.6 * np.sin(y * rg.uniform(3, 9) + rg.uniform(0, 6))) for f in (2, 3, 5, 7, 9)) / 3; g = np.clip(g * .5 + .5, 0, 1)[..., None]; c = rgb('#4b2c1c') * (1 - g) + rgb('#9a6a42') * g; r = np.clip(1 - abs((y * 7 + .2 * np.sin(x)) % 1 - .5) / .06, 0, 1)[..., None] * .45; return c * (1 - r) + rgb('#5a3522') * r
def strand_pics():
    """left two thirds: hanging stems; right: bark, below it the pale cut wood"""
    c, al, nr, oc = trees.creeper(21, PALE[1]); q = trees.Q; w = int(q * .34); x0 = int(q * .66); al[:, x0 - 4:] = 0; s = slice(q - w, q); c[:, s] = barkpic(q, w); al[:, s] = 1; nr[:, s] = (0, 0, 1); oc[:, s] = 1
    y, x = np.mgrid[0:64, 0:w]; r = np.hypot((x - w / 2) / (w / 2), (y - 32) / 32); c[q - 64:, s] = (rgb('#c99a62') * (.86 + .14 * np.cos(r * 16)))[...] if False else rgb('#d2a56c')[None, None] * (.88 + .12 * np.cos(r * 16))[..., None]; return c, al, nr, oc
BARK = (.5 + .5 * .675, .5 * .135, .5 + .5 * .995, .497); CUT = (.5 + .5 * .69, .5 * .01, .5 + .5 * .98, .5 * .115); PIC = {0: (.003, .503, .497, .997), 1: (.503, .503, .997, .997), 2: (.003, .003, .497, .497)}
def vinebox(i): u = (i % 2) / 3; return (.5 + .5 * (u + .02), .497, .5 + .5 * (u + .31), .003)
def curtain_pics(name): r = [wallpic(5), spraypic(31, 1, 1., False), spraypic(32, 2, 1.02, True), strand_pics()]; save(name, *[np.vstack([np.hstack([r[0][i], r[1][i]]), np.hstack([r[2][i], r[3][i]])]) for i in range(4)])
def spray(m, at, along, face, size, pic, mid, droop=.3, wide=.92, na=2, nb=2):
    along = unit(along); face = unit(face - along * np.dot(face, along)); side = np.cross(face, along); at = np.asarray(at, float)
    def f(q, t): q -= .5; p = at + size * (along * t * (1 - .12 * t) + side * q * wide - face * (droop * t * t + .08 * (2 * q) ** 2)); return p, unit(p - mid) + Y * .35 + face * .4
    m.grid(f, na, nb, PIC[pic], flip=m.rg.random() < .5)
STRANDS = [lambda x: V(x, 1.98 - .30 * x + .10 * math.sin(2.3 * x), .34 + .05 * math.sin(3 * x)), lambda x: V(x, 1.18 + .33 * x + .09 * math.sin(2 * x + 1), .36 + .04 * math.sin(2 * x)), lambda x: V(x, .52 - .10 * x + .07 * math.sin(3 * x), .30)]
def curtain(m):
    cs = (-1.07, 0., 1.07)
    for k, cx in enumerate(cs):
        m.part = k; rg = m.rg; mid = V(cx, 1.4, -.9)
        for j, (y0, y1) in enumerate(((-.12, 1.58), (1.36, 2.92))):
            def wall(q, t): x = cx + (q - .5) * (1.36 if k == 1 else 1.18) - (0 if k == 1 else .06 * np.sign(cx)); return V(x, y0 + (y1 - y0) * t, .05 * math.sin(3 * x + 4 * t + j) + .06 * j * t), V(.35 * math.sin(2.2 * x), .35, 1)
            m.grid(wall, 2, 2, PIC[0], flip=(k + j) % 2)
        for i, s in enumerate(STRANDS): x = np.linspace(cx - .55, cx + .55, 4); m.tube([s(q) for q in x], [.056 - .007 * i] * 4, 5, BARK)
        x0 = cx + (-.18, .22, -.10)[k]; m.tube([V(x0 + .10 * math.sin(h * 2 + k), h, .16 + .05 * math.sin(h * 3)) for h in (-.05, .75, 1.5, 2.2, 2.85)], [.040, .034, .030, .026, .018], 4, BARK)
        for i in range(14):   # in front, hanging like shingles; the outer ones reach past the edge
            h = 2.62 - 2.35 * (i + .5) / 14; x = cx + .46 * math.sin(i * 2.4 + k) * (1 if k == 1 else 1.08); out = np.sign(cx) * .10 * (x * cx > .6); low = h < .6
            spray(m, (x, h + (.10 if not low else -.25), .10 + .10 * (i % 2)), V(out + rg.uniform(-.4, .4), 1. if low else -.75, .35), V(rg.uniform(-.3, .3), .35, 1), rg.uniform(.62, .84), 2 if i % 3 == 0 else 1, mid, droop=.22 if not low else -.05, nb=2, na=2)
        for i in range(5): h = 2.35 - .47 * i; spray(m, (cx + .40 * math.sin(i * 2.4 + 1), h, -.08), V(rg.uniform(-.4, .4), -.7, -.35), V(0, .3, -1), .80, 1, V(cx, 1.4, .9), nb=1, na=1)
        for i in range(3): x = cx + (-.36, .05, .38)[i]; L = (1.5, 1.15, 1.75)[(i + k) % 3]; h = 2.80 - .1 * i; m.grid(lambda q, t: (V(x + (q - .5) * .26, h - L * t, .33 + .02 * math.sin(6 * t)), V(q - .5, .3, 1)), 1, 3, vinebox(i))
        for i in range(3): x = cx + (-.33, .02, .35)[i]; spray(m, (x, 2.52, .02), V(rg.uniform(-.5, .5), .8, .25), V(0, .3, 1), (.46, .74, .58, .86, .50, .70, .44, .80, .40)[k * 3 + i], 2 if i == 1 else 1, mid, nb=1, na=1)
    m.part = 0
def curtain_cut(m):
    rg = m.rg; top = lambda x: V(x, 2.62 + .05 * math.sin(2.4 * x) - .035 * x * x, .08 + .05 * math.sin(3 * x)); m.tube([top(x) for x in np.linspace(-1.62, 1.62, 7)], [.034, .042, .045, .046, .044, .040, .032], 6, BARK, CUT)
    for i, x in enumerate((-1.02, -.55, -.12, .30, .74, 1.10)): p = top(x); L = (.20, .13, .24, .16, .22, .15)[i]; m.tube([p, p + V(.02 * (-1) ** i, -L, .03)], [.024, .021], 5, BARK, CUT)
    for i in range(7): x = -1.15 + 2.3 * i / 6; spray(m, top(x) + V(0, .02, .02), V(rg.uniform(-.6, .6), .45, .5 * (-1) ** i), V(0, 1, .6), .42, 1 + (i % 3 == 0), V(x, 2.2, -.4), nb=1, na=1)
    for sg in (-1, 1):   # what hangs on to the rock on either side
        cx = sg * 1.44; mid = V(sg * 1.5, 1.3, -.8)
        for j, (y0, y1) in enumerate(((-.10, 1.36), (1.30, 2.72))): m.grid(lambda q, t: (V(cx + (q - .5) * .46 + sg * .03 * math.sin(5 * t + j), y0 + (y1 - y0) * t, .04 * math.sin(4 * t)), V(.3 * (q - .5), .35, 1)), 1, 2, (.003, .503, .20, .997) if j == 0 else (.497, .503, .30, .997), flip=sg < 0)
        for i in range(6): h = 2.45 - .40 * i; spray(m, (sg * (1.42 + .05 * (i % 2)), h, .08), V(sg * rg.uniform(0, .35), -.8, .3), V(-sg * .2, .3, 1), rg.uniform(.46, .60), 1 + (i % 3 == 1), mid, nb=2, na=1)
        for i in range(2): x = sg * (1.36 + .12 * i); L = (.9, 1.5)[i]; m.grid(lambda q, t: (V(x + (q - .5) * .22, 2.55 - L * t, .20), V(q - .5, .3, 1)), 1, 2, vinebox(i))
        for i, (h, L) in enumerate(((2.28, .26), (.78, .24), (.50, .30))): m.tube([V(sg * 1.62, h, .12), V(sg * (1.62 - L), h + .05 * (-1) ** i, .16)], [.036, .034], 5, BARK, CUT)   # strands cut through
    for i in range(13): a = i * GOLD; r = 1.15 * math.sqrt((i + .5) / 13); y = .018 + .004 * (i % 5); an = rg.uniform(0, TAU); d = V(math.sin(an), 0, math.cos(an)); w = V(d[2], 0, -d[0]); c = V(math.sin(a) * r, y, math.cos(a) * r * .42 + .12); L = rg.uniform(.40, .62); m.grid(lambda q, t: (c + d * (t - .5) * L + w * (q - .5) * L * .9 + Y * (.03 * (q > .5) + .02 * t), Y + V(0, 0, .15)), 1, 1, PIC[1 + (i % 4 == 0)])
    for i, (x, z, a, L) in enumerate(((-.55, .30, .4, .62), (.40, .10, 2.0, .75), (.85, .45, -.5, .45))): d = V(math.sin(a), 0, math.cos(a)); m.tube([V(x, .035, z) - d * L / 2, V(x, .035, z) + d * L / 2], [.034, .032], 5, BARK, CUT)
# ------------------------------------------------------------------ the tall plant
def broadleaf(m):
    """a short stem of folded leaf stalks, long leaves standing up round it and bending over, a younger shoot beside it"""
    rg = m.rg; stalk = lambda k: ((.25 + .5 * k) - .006, .006, (.25 + .5 * k) + .006, .06)
    m.tube([V(0, -.10, 0), V(.01, .30, .01), V(.03, .72, .02)], [.085, .070, .045], 5, stalk(0)); m.tube([V(.30, -.10, .24), V(.33, .36, .27)], [.048, .030], 4, stalk(1))
    #       azimuth, foot height, stalk, pitch at foot and tip, length, width
    L = [(.3, .70, .26, 84, 46, 1.36, .66), (2.4, .68, .24, 78, 24, 1.34, .70), (4.5, .66, .24, 76, 20, 1.34, .70), (1.35, .55, .22, 70, -8, 1.26, .70), (5.0, .60, .22, 80, 30, 1.28, .66), (.6, .58, .22, 72, 6, 1.24, .66), (2.95, .60, .22, 74, 8, 1.24, .66), (3.45, .54, .22, 68, -12, 1.26, .70), (5.5, .52, .22, 66, -14, 1.26, .68), (.8, .34, .18, 58, -30, 1.10, .62), (2.9, .32, .18, 56, -34, 1.10, .62), (5.0, .30, .18, 58, -32, 1.10, .62), (1.9, .20, .14, 48, -38, .94, .56), (4.0, .18, .14, 46, -40, .94, .56), (6.1, .20, .14, 48, -38, .94, .56), (1.1, .34, .18, 78, 20, .98, .52),  (.0, .28, .16, 64, -16, .90, .48), (.35, .20, .16, 60, -10, 1.0, .54)]
    for i, (a, h, st, e0, e1, l, w) in enumerate(L):
        a += rg.uniform(-.1, .1); base = V(.32, 0, .26) if i > 14 else V(0, 0, 0); d = V(math.sin(a), 0, math.cos(a)); s = np.cross(Y, d); N = 24; T = np.linspace(0, 1, N + 1); pit = np.radians(e0 + (e1 - e0) * T ** 1.2); D = np.cos(pit)[:, None] * d + np.sin(pit)[:, None] * Y + s * (rg.uniform(-.25, .25) * T)[:, None]; tot = st + l; C = np.concatenate([[V(0, 0, 0)], np.cumsum((D[1:] + D[:-1]) / 2 * tot / N, 0)]) + base + Y * h + d * .03; at = lambda t: np.array([np.interp(t, T, C[:, k]) for k in range(3)]); up = lambda t: unit(np.cross(D[int(round(t * N))], s)) * (1 if np.cross(D[int(round(t * N))], s)[1] > 0 else -1); t0 = st / tot
        def blade(q, t): t_ = t0 * .8 + (1 - t0 * .8) * t; n = up(min(1, t_)); x = q - .5; return at(t_) + s * x * w * .97 + n * (abs(x) * 2) * w * (.20 - .30 * t), n + Y * .4 + d * .2 + s * x * .5
        m.grid(blade, 2, 3, (.006 + .5 * (i % 2), .006, .494 + .5 * (i % 2), .994), flip=i % 3 == 0)
        for e in (s, up(0)): m.grid(lambda q, t: (at(t * t0 * 1.02) + e * (q - .5) * (.05 - .015 * t) - d * .02 * (1 - t), d + Y * .6), 1, 1, stalk(i % 2))
def broad_pics(name):
    r = [tufts.broad(11, G('#1f6f38', '#45a244', '#9ccb52', '#dbe79a')), tufts.broad(14, G('#267a3a', '#5bb046', '#b4d558', '#e4ecab'))]; save(name, *[np.hstack([q[i] for q in r]) for i in range(4)], smooth=.30)
# ------------------------------------------------------------------ from far off
class Far(trees.Cards):
    """the near tree's own sprays, one flat card each"""
    def add(s, root, along, face, size, pic, mid, **kw):
        kw.update(na=1, nb=1); a = len(s.P); f = len(s.F); super().add(root, along, face, size, pic, mid, **kw); c = np.mean(s.P[a:], 0); s.info = getattr(s, 'info', []) + [(9. if pic == 3 else float(np.linalg.norm(c - mid)) * size, a, f)]
def near(name):
    """what the near model looks like, triangle by triangle: middle, area, colour, uv"""
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{SRC}/{name}.fbx'); o = [q for q in bpy.data.objects if q.type == 'MESH'][0]; me = o.data; me.transform(o.matrix_world); me.calc_loop_triangles(); T = np.array([t.vertices[:] for t in me.loop_triangles]); L = np.array([t.loops[:] for t in me.loop_triangles]); P = np.array([v.co[:] for v in me.vertices]); P = np.stack([-P[:, 0], P[:, 2], -P[:, 1]], 1); U = np.array([u.uv[:] for u in me.uv_layers[0].data])[L]; A = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1) / 2
    tx = pic(name, 'albedo'); h, w = tx.shape[:2]; c = 0
    for q in ((.33, .33, .34), (.6, .2, .2), (.2, .6, .2), (.2, .2, .6)): u = (U * np.array(q)[None, :, None]).sum(1); c = c + tx[np.clip(((1 - u[:, 1]) * h).astype(int), 0, h - 1), np.clip((u[:, 0] * w).astype(int), 0, w - 1), :3] / 4
    return P[T].mean(1), A, c, U.mean(1), tx
SRC = '/home/user/ahoy/Assets/Resources/Models'
def pic(name, s): i = bpy.data.images.load(f'{SRC}/{name}_{s}.png'); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; a = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], 4)[::-1].astype(float)
def shrink4(a, f): h, w, d = a.shape; return a.reshape(h // f, f, w // f, f, d).mean((1, 3))
def far_tree(name):
    fn, tone, seed = trees.TREES[name]; C, A, col, uv, tx = near(name); wood = uv[:, 0] > .5; H_ = np.linspace(0, 8, 17); cw, yw, aw = col[wood], C[wood][:, 1], A[wood]; band = [(cw * (w := np.exp(-((yw - np.clip(h, yw.min(), yw.max())) / .6) ** 2) * aw)[:, None]).sum(0) / w.sum() for h in H_]
    f = 4; al = shrink4(tx, f); nr = shrink4(pic(name, 'normal'), f)[..., :3] * 2 - 1; nr /= np.linalg.norm(nr, axis=2, keepdims=True); oc = shrink4(pic(name, 'mask'), f)[..., 1]; h, w = al.shape[:2]; x0 = w // 2; yy = (1 - (np.arange(h) + .5) / h) * 8; al[:, x0:, :3] = np.stack([np.interp(yy, H_, np.array(band)[:, k]) for k in range(3)], -1)[:, None]; al[:, x0:, 3] = 1; nr[:, x0:] = (0, 0, 1); oc[:, x0:] = .9
    m = Mesh(); old = trees.trunk, trees.limb; box = lambda p: (.55, 0, .95, 0)
    def rod(path, rad, n):
        b = len(m.P); m.tube(path, rad, n, (.6, 0, .9, 1)); m.U[b:] = [(u[0], min(.99, max(.01, p[1] / 8))) for u, p in zip(m.U[b:], m.P[b:])]
    trees.trunk = lambda k, path, rad, foot, **kw: rod([path[i] for i in (0, 2, 4, len(path) - 1)], [rad[0] * 1.35, rad[2] * 1.12, rad[4], rad[-1]], 5)
    trees.limb = lambda k, pts, r0, r1, *a, **kw: rod([pts[0], pts[1] if len(pts) == 3 else pts[2], pts[-1]] if r0 > .15 else [pts[0], pts[-1]], [r0, (r0 + r1) / 2, r1] if r0 > .15 else [r0, r1], 3)
    c = Far(seed); fn(None, c); trees.trunk, trees.limb = old; room = 298 - len(m.F); keep = sorted(c.info, reverse=True)[:room // 2]; print('  sprays', len(c.info), 'kept', len(keep))
    for _, a, f0 in keep: o = len(m.P); m.P += c.P[a:a + 4]; m.N += c.N[a:a + 4]; m.U += c.U[a:a + 4]; m.quad(o, o + 1, o + 3, o + 2)
    n = name + '_far'; save(n, al[..., :3], al[..., 3], nr, oc); m.export(n)
FW, FH = 128, 512
def fill(img, poly, W_, H_):
    """polygon in 0..1 over a picture, y up; soft edge by 3 x 3 samples"""
    p = np.asarray(poly, float) * (W_, H_); p[:, 1] = H_ - p[:, 1]
    for sy in (1/6, .5, 5/6):
        for sx in (1/6, .5, 5/6):
            y, x = np.mgrid[0:H_, 0:W_].astype(float); x += sx; y += sy; ins = np.zeros(x.shape, bool)
            for i in range(len(p)): a, b = p[i], p[i - 1]; c = (a[1] > y) != (b[1] > y); ins ^= c & (x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1] + 1e-12) + a[0])
            img += ins / 9.
def frondpic(cols, segs=7, web=.34, sweep=.13, stalk=.10, shape=(.50, .62)):
    """outline of the modelled frond laid flat, leaflet by leaflet"""
    rg = np.random.default_rng(2); T = np.concatenate([[0.], stalk + (1 - stalk) * np.linspace(0, 1, segs + 1) ** .92]); wide = lambda t: (math.sin(math.pi * min(1, max(0, t)) ** shape[0]) ** shape[1] * .97 + .03) * .47; al = np.zeros((FH, FW)); f = .985
    y, x = np.mgrid[0:FH, 0:FW]; x = (x + .5) / FW - .5; t = 1 - (y + .5) / FH
    for sg in (-1, 1):
        for j in range(1, len(T) - 1):
            a, b = T[j], T[j + 1]; tm = a * .45 + b * .55; q = wide(tm) * rg.uniform(.92, 1.06); wa = wide(a) * web if j > 1 else .05; wb = wide(b) * web if j + 1 < len(T) - 1 else 0; fill(al, [(.5 + sg * s, v * f) for s, v in ((0, a), (wa, a + .04 * (j > 1)), (q, min(1, tm + sweep)), (wb, min(1, b + .04)), (0, b))], FW, FH)
    fill(al, [(.46, 0), (.54, 0), (.53, .12), (.47, .12)], FW, FH); al = np.clip(al, 0, 1); deep, main, tip, rib = cols; r = np.clip(abs(x) / .47, 0, 1)[..., None]; c = np.where(r < .5, deep + (main - deep) * r * 2, main + (tip - main) * (r * 2 - 1)); v = np.clip(1 - abs(abs(x) - 0) / .025, 0, 1)[..., None]; c = c * (1 + .10 * np.sign(x))[..., None]; return c + (rib - c) * v, al
def far_palm(name):
    C, A, col, uv, tx = near(name); m = Mesh(); k = Kit(name); rec = []; of, ot, ob = models.frond, models.tube, k.ball; tubes = []; balls = []
    def fr(k_, at, az, e0, e1, L, W, mat, segs, key, **kw): rec.append((np.asarray(at, float), az, e0, e1, L, W, mat, kw)); of(k_, at, az, e0, e1, L, W, mat, segs, key, **kw)
    def tb(k_, path, rad, *a, **kw): tubes.append((np.asarray(path), rad)); ot(k_, path, rad, *a, **kw)
    models.frond, models.tube = fr, tb; k.ball = lambda c, r, mat, *a, **kw: (balls.append((np.asarray(c, float), r, mat)), ob(c, r, mat, *a, **kw)); getattr(models, name[5:])(k); models.frond, models.tube = of, ot
    green = (col[:, 1] > col[:, 0] * 1.04); mean = lambda s: (col[s] * A[s, None]).sum(0) / A[s].sum(); g = mean(green); path, rad = tubes[0]; brown = ~green & (C[:, 1] < path[-1][1] - .5); tr = mean(brown); top = path[-1]; nut = ~green & (np.linalg.norm(C - top, axis=1) < .55); nt = mean(nut) if nut.any() else tr
    pal = {'palm_a': 1., 'palm_b': .90, 'palm_c': 1.16}; img = np.zeros((FH, 512, 3)); al = np.zeros((FH, 512))
    for i, (mat, s) in enumerate(pal.items()): c, a = frondpic([g * .72 * s, g * 1.0 * s, g * V(1.32, 1.22, 1.05) * s, g * V(1.5, 1.25, 1.1) * s]); w = a > .5; c = c * (g * s / c[w].mean(0)); img[:, i * FW:i * FW + FW] = np.where((a > .02)[..., None], c, g * s); al[:, i * FW:i * FW + FW] = a
    s = np.s_[:, 3 * FW:]; y = np.arange(FH)[:, None, None] / FH; img[s] = tr * (1 + .12 * np.sign(np.sin(y * 60))); al[s] = 1; img[:90, 3 * FW:] = nt; img[90:220, 3 * FW:] = rgb('#a8844c')
    for (at, az, e0, e1, L, W, mat, kw) in rec:
        h = V(math.sin(az), 0, math.cos(az)); s = np.cross(Y, h); N = 24; ts = np.linspace(0, 1, N + 1); pit = np.radians(e0 + (e1 - e0) * ts ** 1.15); D = np.cos(pit)[:, None] * h + np.sin(pit)[:, None] * Y; CC = np.concatenate([[V(0, 0, 0)], np.cumsum((D[1:] + D[:-1]) / 2 * (L / N), 0)]) + at + s * (kw.get('side', 0.) * ts ** 2)[:, None] * L; fold = kw.get('fold', (.35, .75)); dry = mat == 'palm_dry'; i = 0 if dry else list(pal).index(mat); nb = 2 if dry else 5
        def f(q, t):
            t = t ** .9; x = 2 * q - 1; c = np.array([np.interp(t, ts, CC[:, j]) for j in range(3)]); a = np.interp(t, ts, pit); n = -math.sin(a) * h + math.cos(a) * Y; r = kw.get('twist', 0.) * t; S, n = s * math.cos(r) + n * math.sin(r), n * math.cos(r) - s * math.sin(r); fo = fold[0] + (fold[1] - fold[0]) * t; return c + S * x * W / .94 * math.cos(fo) - n * abs(x) * W / .94 * math.sin(fo), n + S * x * .4 + Y * .15
        b = len(m.P); m.grid(f, 2, nb, (i * .25 + .002, 0, i * .25 + .248, 1)); m.U[b:] = [(u[0], u[1] ** .9) for u in m.U[b:]]
        if dry: m.U[b:] = [(.80 + .15 * ((u[0] - .002) / .246), .60 + .2 * u[1]) for u in m.U[b:]]
    q = np.linspace(0, 1, 5) ** 1.1; L = np.linspace(0, 1, len(path)); m.tube([[np.interp(x, L, path[:, j]) for j in range(3)] for x in q], [np.interp(x, L, rad) for x in q], 5, (.77, .02, .98, .52), per=1.)
    for c, r, mat in balls[1:]:   # nuts: four faces of a drop are enough
        o = len(m.P); D = [Y, -Y] + [V(math.sin(a), 0, math.cos(a)) for a in (.4, 2.5, 4.6)]; m.P += [c + d * r * 1.15 for d in D]; m.N += D; m.U += [(.875, .91)] * 5
        for j in range(3): a, b = o + 2 + j, o + 2 + (j + 1) % 3; m.tri(o, a, b); m.tri(o + 1, b, a)
    nr = np.zeros((FH, 512, 3)); nr[..., 2] = 1; n = name + '_far'; save(n, img, al, nr, np.full((FH, 512), .9), smooth=.3); m.export(n); print('  green', g.round(3), 'trunk', tr.round(3), 'nut', nt.round(3))
ALL = {'isle_curtain': lambda n: (curtain_pics(n), M(curtain, 5).export(n, ['strip_a', 'strip_b', 'strip_c'])), 'isle_curtain_cut': lambda n: (curtain_pics(n), M(curtain_cut, 6).export(n)), 'isle_broadleaf': lambda n: (broad_pics(n), M(broadleaf, 7).export(n)),
    **{n + '_far': (lambda n: far_tree(n[:-4])) for n in ('isle_jungle_tree', 'isle_jungle_tree_b', 'isle_jungle_tree_c')}, **{n + '_far': (lambda n: far_palm(n[:-4])) for n in ('isle_palm', 'isle_palm_bent')}}
def M(fn, seed): m = Mesh(seed); fn(m); return m
if __name__ == '__main__':
    os.makedirs(paint.OUT, exist_ok=True)
    for n in sys.argv[1:] or ALL: t = time.time(); print(n, flush=True); ALL[n](n); print(f'  {time.time()-t:.0f} s', flush=True)
