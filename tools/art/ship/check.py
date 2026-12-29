"""Reads the exported files the way Unity does (raw FBX, X negated, units applied, no axis bake) and compares them with
ShipLayout.cs, ShipSolids.cs conventions and Items.cs. python check.py  -> non-zero exit if anything fails."""
import sys, os, re, struct, numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, addon_utils; from io_scene_fbx import parse_fbx; from mathutils.bvhtree import BVHTree; from mathutils import Vector
import paint; OUT = paint.OUT; ROOT = os.path.normpath(os.path.dirname(os.path.abspath(__file__)) + '/../../..')
bad = []; warn = []
def fail(m): bad.append(m); print('  FAIL', m)
def ok(c, m): (None if c else fail(m)); return c
def kid(e, n): return next((x for x in e.elems if x.id == n), None)
def props70(e): p = kid(e, b'Properties70'); return {q.props[0].decode(): q.props[4:] for q in p.elems} if p else {}
def load(name):
    """-> dict of object name -> (verts in Unity metres, triangles as Unity winds them, corner normals, corner uv, has colour)"""
    root = parse_fbx.parse(f'{OUT}/{name}.fbx')[0]; gs = props70(kid(root, b'GlobalSettings')); ob = kid(root, b'Objects'); unit = gs['UnitScaleFactor'][0]
    ok(abs(unit - 100) < 1e-6, f'{name}: unit factor {unit}'); ok(gs['UpAxis'][0] == 1 and gs['UpAxisSign'][0] == 1 and gs['FrontAxis'][0] == 2 and gs['CoordAxis'][0] == 0, f'{name}: axis settings')
    mats = [e.props[1].split(b'\0')[0].decode() for e in ob.elems if e.id == b'Material']; ok(mats == [name], f'{name}: materials {mats}')
    con = [(c.props[1], c.props[2]) for c in kid(root, b'Connections').elems]; geo = {e.props[0]: e for e in ob.elems if e.id == b'Geometry'}; R = {}
    for m in (e for e in ob.elems if e.id == b'Model'):
        p = props70(m); t, r, s = (np.array(p.get(k, d)[-3:], float) for k, d in (('Lcl Translation', (0, 0, 0)), ('Lcl Rotation', (0, 0, 0)), ('Lcl Scaling', (1, 1, 1))))
        axle = m.props[1].startswith(b'spokes'); ok((axle or abs(t).max() < 1e-5) and abs(r).max() < 1e-4 and abs(s - 1).max() < 1e-4, f'{name}: node transform {t} {r} {s}')
        g = next(geo[a] for a, b in con if b == m.props[0] and a in geo); v = (np.array(kid(g, b'Vertices').props[0]).reshape(-1, 3) + t) * (unit / 100) * [-1, 1, 1]; i = np.array(kid(g, b'PolygonVertexIndex').props[0]); assert (i[2::3] < 0).all(), 'not triangles'; i = np.where(i < 0, -i - 1, i).reshape(-1, 3)
        ln = kid(g, b'LayerElementNormal'); n = np.array(kid(ln, b'Normals').props[0]).reshape(-1, 3) * [-1, 1, 1]; ix = kid(ln, b'NormalsIndex')
        if ix is not None: n = n[np.array(ix.props[0])]
        ok(kid(ln, b'MappingInformationType').props[0] == b'ByPolygonVertex', f'{name}: normals mapping'); uvs = [e for e in g.elems if e.id == b'LayerElementUV']; ok(len(uvs) == 1, f'{name}: {len(uvs)} uv sets'); u = np.array(kid(uvs[0], b'UV').props[0]).reshape(-1, 2); u = u[np.array(kid(uvs[0], b'UVIndex').props[0])]
        R[m.props[1].split(b'\0')[0].decode()] = (v, i, n.reshape(-1, 3, 3), u.reshape(-1, 3, 2), kid(g, b'LayerElementColor') is not None)
    return R
def parts(v, t):
    p = np.arange(len(v))
    while True:
        m = p[t].min(1); q = p.copy(); np.minimum.at(q, t.ravel(), np.repeat(m, 3)); q = q[q]
        if (q == p).all(): return p
        p = q
def png(path):
    h = open(path, 'rb').read(29); return struct.unpack('>II', h[16:24]) + (h[25],)
def items():
    s = open(ROOT + '/Assets/Scripts/Core/Items.cs').read(); return {a: tuple(float(x) for x in b) for a, *b in re.findall(r'I\("(\w+)",.*?ItemSize\.\w+, Zone\.\w+, \w+, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f', s)}
IT = items(); assert len(IT) >= 12
BOX = {'prop_wheel': (1.1, 1.4, .5), 'prop_pump_handle': (.36, None, .86), 'prop_chest': (.95, .65, .60), 'raft': (3.6, None, 3.0), 'prop_barrel': (.72, .92, .72), 'prop_crate': (.88, .78, .84), 'prop_cannon': (.86, None, 1.75)}; BOX.update({'item_' + k: v for k, v in IT.items()})
BUD = lambda n: 40000 if n == 'raft' else 15500 if n[:4] in ('prop', 'item', 'loos') or n == 'ship_door' else 130000
NAMES = 'ship_hull ship_deck ship_cabin ship_galley ship_hold ship_store ship_berth ship_stairs_stern ship_stairs_hold ship_stairs_aft ship_net ship_mast ship_mast_stump ship_door prop_cannon prop_barrel prop_crate prop_lantern prop_wheel prop_pump_handle prop_chest raft'.split() + ['item_' + k for k in IT] + ['loose_' + k for k in ('chart', 'book', 'bottle', 'pan', 'plate')]
M = {}; tot = 0; shipt = 0; size = 0
for n in NAMES:
    if not os.path.exists(f'{OUT}/{n}.fbx'): fail(n + ' missing'); continue
    R = load(n); M[n] = R; v = np.concatenate([a[0] for a in R.values()]); T = sum(len(a[1]) for a in R.values()); lo, hi = v.min(0), v.max(0); inv = 0; nb = 0
    for on, (vv, t, nn, uv, c) in R.items():
        # X was mirrored, so a face that was counter-clockwise from outside is now clockwise from outside: Unity's front.
        a, b, d = vv[t[:, 0]], vv[t[:, 1]], vv[t[:, 2]]; fn = -np.cross(b - a, d - a); ar = np.linalg.norm(fn, axis=1); g = ar > 1e-10; dt = (fn[:, None] * nn).sum(2)[g] / ar[g][:, None]; nb += (dt.mean(1) < .1).mean() * 100
        p = parts(vv, t); c0 = np.zeros((len(vv), 3)); cnt = np.bincount(p, minlength=len(vv)); [np.add.at(c0[:, k], p, vv[:, k]) for k in range(3)]; ce = c0[p] / cnt[p][:, None]; vol = np.bincount(p[t[:, 0]], ((a - ce[t[:, 0]]) * fn).sum(1), minlength=len(vv)); s = np.bincount(p[t[:, 0]], ar, minlength=len(vv)); inv += int((vol[s > 1e-7] < -1e-9).sum())
        ok(np.isfinite(uv).all() and np.ptp(uv.reshape(-1, 2), 0).min() > .01, f'{n}: uv empty'); ok(uv[..., 1].min() > -1e-3 and uv[..., 1].max() < 1.001, f'{n}: uv outside in v'); ok(c == (n == 'raft' or (n[:5] == 'ship_' and n != 'ship_door')), f'{n}: vertex colour layer {c}')
    ok(nb < .5, f'{n}: {nb:.2f}% of faces disagree with their normals')
    if inv: (fail if inv > 2 else warn.append)(f'{n}: {inv} parts inside out')
    ok(T <= BUD(n), f'{n}: {T} tris over budget'); tot += T; shipt += T if n in NAMES[:10] + ['ship_mast'] else 0; tx = []
    for s, ct in (('albedo', 2), ('normal', 2), ('mask', 6)):
        f = f'{OUT}/{n}_{s}.png'
        if ok(os.path.exists(f), f'{n}: no {s}'): w, h, c = png(f); ok(c == ct and w == h and w in (512, 1024, 2048), f'{n}_{s}: {w}x{h} type {c}'); tx.append(w)
    size += sum(os.path.getsize(f'{OUT}/{f}') for f in os.listdir(OUT) if re.fullmatch(n + r'(\.fbx|_(albedo|normal|mask)\.png)', f)); print(f'{n:18s} {T:7d} tris  x {lo[0]:6.2f} {hi[0]:6.2f}  y {lo[1]:6.2f} {hi[1]:6.2f}  z {lo[2]:6.2f} {hi[2]:6.2f}  tex {tx[0] if tx else 0}')
    if n in BOX:
        b = BOX[n]; d = hi - lo; c = (hi + lo) / 2; tol = .035 if n[:4] == 'item' else .06
        ok(all(x is None or -(tol * 1.6 if k != 1 else .045) <= d[k] - x <= tol for k, x in enumerate(b)), f'{n}: size {d.round(3)} wants {b}')
        if n not in ('raft', 'prop_wheel', 'prop_cannon', 'prop_pump_handle'): ok(abs(c[0]) < .03 and abs(c[2]) < .03 and abs(lo[1]) < .012, f'{n}: origin off, centre {c.round(3)} base {lo[1]:.3f}')
# ---- walkable surfaces, by dropping rays from head height
def tree(names):
    V_, T_ = [], []; k = 0
    for n in names:
        for vv, t, *_ in M[n].values(): V_.append(vv); T_.append(t + k); k += len(vv)
    return BVHTree.FromPolygons(np.concatenate(V_).tolist(), np.concatenate(T_).tolist())
def drop(t, x, z, y): h = t.ray_cast(Vector((x, y, z)), Vector((0, -1, 0)))[0]; return h[1] if h else -99
def grid(label, tr, xs, zs, top, y, skip=lambda x, z: False, tol=.02):
    rg = np.random.default_rng(3); J = lambda a: a + rg.uniform(-.09, .09); G = [(x, z, drop(tr, x, z, top) - y) for x, z in ((J(x), J(z)) for x in xs for z in zs) if not skip(x, z)]; H = np.array([q[2] for q in G]);
    if '-v' in sys.argv: print('   off:', ' '.join(f'({x:.2f},{z:.2f}:{q*100:.0f})' for x, z, q in G if q < .25 and (q > tol or q < -tol))[:1500])
    obj = H > .025; no = obj.sum(); H = H[~obj]; gap = H < -.02;   # a seam or its bevel, nothing a foot can fall into
    g = H[~gap]
    print(f'{label:22s} samples {len(H):4d}  height error mean {g.mean()*100:5.2f} cm  worst {abs(g).max()*100:4.2f} cm  in plank gaps {gap.mean()*100:4.1f}%  on objects {no}'); ok((abs(g) <= tol).mean() > .985 and gap.mean() < .08, f'{label}: walkable height')
L = lambda a, b, n=41: np.linspace(a, b, n) + .0137
if all(n in M for n in NAMES[:10]):
    deck = tree(['ship_deck', 'ship_cabin', 'ship_galley', 'ship_hold', 'ship_store', 'ship_berth']); hatch = lambda x, z: (abs(x) < 1.12 and -.02 < z < 3.62) or (-2.92 < x < -1.28 and -7.62 < z < -4.58); mast = lambda x, z: x * x + (z + 3) ** 2 < .42 ** 2
    grid('main deck', deck, L(-3.7, 3.7), L(-8.8, 6.8), 1.6, 0, lambda x, z: hatch(x, z) or mast(x, z)); grid('cabin floor', deck, L(-3.5, 3.5), L(-16.7, -9.4), .06, 0); grid('galley floor', deck, L(-2, 2), L(7.4, 11.2), .06, 0); grid('quarterdeck', deck, L(-3.7, 3.7), L(-16.8, -9.2), 3.0, 2.8); grid('foredeck', deck, L(-3, 3), L(7.3, 11), 2.7, 2.5); grid('hold floor', deck, L(-3.2, 3.2), L(-3.4, 6.3), -2.74, -2.8, lambda x, z: x * x + (z + 3) ** 2 < .65 ** 2); grid('store floor', deck, L(-3.2, 3.2), L(-8.3, -3.9), -2.74, -2.8); grid('berth floor', deck, L(-1.6, 1.6), L(6.9, 10.2), -2.74, -2.8)
    for n, x, (z0, y0), (z1, y1) in (('ship_stairs_stern', 3.2, (-9., 2.8), (-5.2, 0.)), ('ship_stairs_hold', 0., (.2, -2.8), (3.6, 0.)), ('ship_stairs_aft', -2.1, (-7.6, 0.), (-4.9, -2.8))):
        t = tree([n]); e = np.array([drop(t, x, z, 6) - (y0 + (y1 - y0) * (z - z0) / (z1 - z0)) for z in np.linspace(z0 + .1, z1 - .1, 120)]); e = e[e > -.5]; print(f'{n:22s} treads against the ramp: mean {e.mean()*100:.1f} cm, swing {e.min()*100:.1f}..{e.max()*100:.1f} cm'); ok(abs(e.mean()) < .03, n + ': tread line')
    allt = tree(NAMES[:10]); src = open(ROOT + '/Assets/Scripts/Core/ShipLayout.cs').read(); pts = [(float(a), {'0': 0., 'HoldFloorY': -2.8, 'QuarterdeckY': 2.8}[b], float(c)) for a, b, c in re.findall(r'V\((-?[\d.]+)f?, (0|HoldFloorY|QuarterdeckY), (-?[\d.]+)f\)', src)] + [(1.6, -2.8, -7.4)]; print(len(pts), 'spawn points'); ok(len(pts) >= 26, f'found {len(pts)} spawn points')
    for x, y, z in pts:
        for r, a in [(0, 0)] + [(.26, k * np.pi / 4) for k in range(8)]:
            h = drop(allt, x + r * np.cos(a), z + r * np.sin(a), y + 1.) - y
            if h > .03: fail(f'spawn point {(x, y, z)}: something {h:.2f} m high in the way'); break
    for lab, x, z, y, want in (('cabin', .8, -13.4, .5, 2.4), ('cabin side', 2, -12.4, .5, 2.4), ('galley', 0, 9.5, .5, 2.2), ('hold', 1.8, 2.4, -2.3, 2.3), ('store opening', .8, -3.6, -2.3, 2.05), ('berth door', 0, 6.62, -2.3, 2.05), ('berth', 0, 8.6, -2.3, 2.2), ('store', 0, -6.9, -2.3, 2.2), ('cabin door', 0, -9.1, .5, 2.1), ('galley door', 0, 7.1, .5, 2.05)):
        h = allt.ray_cast(Vector((x, y, z)), Vector((0, 1, 0)))[0]; c = h[1] - (y - .5); print(f'headroom {lab}: {c:.2f} m'); ok(c >= want, f'headroom {lab} {c:.2f}')
print(f'\nwhole ship {shipt} tris, everything {tot} tris, files {size/1e6:.1f} MB'); ok(shipt <= 500000, 'ship over 500k'); [print('  note', w) for w in warn]; print('RESULT', 'FAILED %d' % len(bad) if bad else 'all checks passed'); sys.exit(bool(bad))
