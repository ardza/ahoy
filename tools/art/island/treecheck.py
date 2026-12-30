"""Reads the finished trees and vines back and checks what the game relies on: python treecheck.py [names]"""
import sys, trees, tufts, bpy, numpy as np
from models import paint, unit
bad = 0
for n in (sys.argv[1:] or [*trees.TREES, *tufts.TUFTS]):
    low = n in tufts.TUFTS; TW, TH = (tufts.W, tufts.H) if low else (trees.W, trees.H)
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{paint.OUT}/{n}.fbx'); ms = [o for o in bpy.data.objects if o.type == 'MESH']; E = []; me = ms[0].data; me.transform(ms[0].matrix_world); me.calc_loop_triangles()
    if len(ms) != 1 or len(me.materials) != 1 or len(me.uv_layers) != 1: E.append(f'{len(ms)} meshes, {len(me.materials)} materials, {len(me.uv_layers)} uv layers')
    P = np.array([v.co[:] for v in me.vertices]); P = np.stack([-P[:, 0], P[:, 2], -P[:, 1]], 1); T = np.array([t.vertices[:] for t in me.loop_triangles]); L = np.array([t.loops[:] for t in me.loop_triangles]); U = np.array([u.uv[:] for u in me.uv_layers[0].data]); N = np.array([c.vector[:] for c in me.corner_normals]); N = np.stack([-N[:, 0], N[:, 2], -N[:, 1]], 1)
    A = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1) / 2; card = U[L].mean(1)[:, 0] < (9 if low else .5)
    if (A < 1e-6).any(): E.append(f'{(A < 1e-6).sum()} triangles without area')
    if U.min() < 0 or U.max() > 1: E.append('uv outside the picture')
    if not low and (U[L[card]][..., 0] > .5).any() or (U[L[~card]][..., 0] < .5).any(): E.append('uv crosses from leaves to wood')
    if abs(np.linalg.norm(N, axis=1) - 1).max() > .02 or not np.isfinite(N).all(): E.append('normals')
    if n != 'isle_vines' and N[L[card]][..., 1].mean() < .15: E.append('leaf normals do not lean upwards')
    lim = (24 if n == 'isle_grass' else 48 if 'grass' in n else 240) if low else 6000 if 'old' in n else 600 if 'vines' in n else 2500
    if len(T) > lim: E.append(f'{len(T)} triangles, {lim} allowed')
    tx = {}
    for s in ('albedo', 'normal', 'mask'): i = bpy.data.images.load(f'{paint.OUT}/{n}_{s}.png'); tx[s] = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_get(tx[s]); tx[s] = tx[s].reshape(i.size[1], i.size[0], 4); E += [] if tuple(i.size) == (TW, TH) else [f'{s} is {tuple(i.size)}']
    a = tx['albedo']; W2 = TW if low else trees.W // 2; g = a[:, :W2][a[:, :W2, 3] > .45]
    if not low and a[:, W2:, 3].min() < 1: E.append('holes in the wood')
    if not .2 < (a[:, :W2, 3] > .45).mean() < .7: E.append('leaf cover')
    q = trees.Q; edge = [a[y0:y0 + q, x0 + d, 3].max() for y0 in ((0,) if low else (0, q)) for x0 in (0, q) for d in (0, q - 1)]
    if max(edge) > .45: E.append('a leaf touches the edge of its picture')
    if a[:, :W2, :3].max(2).min() < .02: E.append('black under the leaves')
    s = f'{n}: {len(T)} tris ({card.sum()} leaves), x {P[:,0].min():.2f}..{P[:,0].max():.2f} y {P[:,1].min():.2f}..{P[:,1].max():.2f} z {P[:,2].min():.2f}..{P[:,2].max():.2f}'
    if 'vines' not in n and not low: w = P[np.unique(T[~card])]; w = w[(w[:, 1] > .7) & (w[:, 1] < 1.85)]; s += f'; trunk .7 to 1.8 m up within {np.hypot(w[:, 0], w[:, 2]).max():.2f} m of the middle'
    print('  ' + s); [print('  FAIL', n, e) for e in E]; bad += len(E)
print('RESULT', f'{bad} FAILED' if bad else 'all tree checks passed')
