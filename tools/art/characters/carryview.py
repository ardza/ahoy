"""Oda with her arms full: take, then carry, first a cask, then three small things. carryview.py out_dir [every] - frames for a little video.
Things sit where ShoreRig.Arms puts them and her hands go to them as CrewGrip does it, so this is what the island shows."""
import json; from poses import *
out = sys.argv[1]; every = int(sys.argv[2]) if len(sys.argv) > 2 else 1; os.makedirs(out, exist_ok=True); ITEMS = os.path.join(ROOT, 'Assets/Resources/Models'); FPS = 30
sc = reset(); arm, ob = bring('oda'); studio(sc); sc.cycles.adaptive_threshold = .08; root = bpy.data.objects.new('walks', None); sc.collection.objects.link(root); arm.parent = root; 
for o in [o for o in bpy.data.objects if o.type == 'LIGHT']: o.parent = root      # the lamps come along
X = lambda p: Vector((p[0], -p[2], p[1]))      # her left, up, ahead
def item(n):
    b = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=ITEMS + '/item_%s.fbx' % n); m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; s = t.nodes['Principled BSDF']; i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(ITEMS + '/item_%s_albedo.png' % n); t.links.new(i.outputs[0], s.inputs['Base Color']); s.inputs['Roughness'].default_value = .6; e = bpy.data.objects.new(n, None); sc.collection.objects.link(e)
    for o in [o for o in bpy.data.objects if o not in b and o != e]:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(m)
        if o.parent is None: M = o.matrix_world.copy(); o.parent = e; o.matrix_world = M
    return e
def place(sizes, big):
    P = []; up = 0
    for k, (w, h, z) in enumerate(sizes): x = 0 if len(sizes) == 1 or k == 2 else -.5 * w - .02 if k == 0 else .5 * w + .02; y = up if k == 2 else max(.4, 1.05 - .5 * h) if big else .92; P.append((x, y, .3 + .5 * z)); up = max(up, y + h + .01) if k < 2 else up
    q = [(abs(p[0]) + s[0] / 2, p[1] + .3 * min(s[1], .5), p[2]) for p, s in zip(P[:2], sizes)]; return P, (min(max(a[0] for a in q), .34), min(a[1] for a in q), max(a[2] for a in q))
line = bpy.data.materials.new('line'); line.use_nodes = True; line.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (*lin('#ab9878'), 1)
for i in range(-6, 60): me = bpy.data.meshes.new('l'); me.from_pydata([(-4, -i * .5, .001), (4, -i * .5, .001), (4, -i * .5 - .018, .001), (-4, -i * .5 - .018, .001)], [], [(0, 1, 2, 3)]); me.materials.append(line); sc.collection.objects.link(bpy.data.objects.new('l', me))
B = arm.pose.bones
def sample(c, f): use(arm, c); sc.frame_set(int(f), subframe=f - int(f)); return {b.name: b.matrix_basis.copy() for b in B}
def bend(side, to, k):
    names = [n + '_' + side for n in ('upper_arm', 'forearm', 'hand')]; W = lambda n: arm.matrix_world @ B[n].matrix; s, e, h = (W(n).translation for n in names); up, low = (e - s).length, (h - e).length; way = to - s; far = min(max(way.length, abs(up - low) + .02), (up + low) * .995); way.normalize(); o = s - root.matrix_world.translation; o.z = 0; hang = Vector((0, 0, -1)) + o.normalized() * .4; hang = (hang - way * hang.dot(way)).normalized(); al = (up * up + far * far - low * low) / (2 * far); el = s + way * al + hang * math.sqrt(max(0, up * up - al * al)); hd = s + way * far; keep = W(names[2]).to_quaternion()
    for n, a, b in ((names[0], lambda: W(names[1]).translation - s, el - s), (names[1], lambda: W(names[2]).translation - W(names[1]).translation, None)):
        b = b or hd - W(names[1]).translation; q = Quaternion().slerp(a().rotation_difference(b), k); m = W(n); p = m.translation.copy(); B[n].matrix = arm.matrix_world.inverted() @ Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p) @ m; bpy.context.view_layer.update()
    m = W(names[2]); q = m.to_quaternion().slerp(keep, .5 * k); B[names[2]].matrix = arm.matrix_world.inverted() @ Matrix.LocRotScale(m.translation, q, m.to_scale()); bpy.context.view_layer.update()
from mathutils import Matrix, Quaternion
PARTS = [(['water'], [(.6, .8, .6)], True), (['hardtack', 'rum', 'rope'], [(.35, .25, .35), (.3, .4, .3), (.5, .22, .5)], False)]; n = 0; all_ = {i: item(i) for p in PARTS for i in p[0]}
for part, (names, sizes, big) in enumerate(PARTS):
    P, hands = place(sizes, big); z = 0.; ct = 0.; w = 0.
    for i, e in all_.items(): e.location = (0, 0, -50)
    for f in range(82):
        t = f - 4; go = smooth = max(0, min(1, (t - 12) / 8)); go = go * go * (3 - 2 * go); v = 3.2 * go
        if go > 0: z += v / FPS; ct += v / 3.2; w = min(1, w + 8 / FPS)
        n += 1
        if n % every: continue
        a = sample('take', max(0, min(12, t))); b = sample('carry', ct % 14); arm.animation_data.action = None; root.location = X((0, 0, z))
        for q in B: q.matrix_basis = a[q.name].lerp(b[q.name], w)
        bpy.context.view_layer.update(); u = max(0, min(1, t / 12)); u = u * u * (3 - 2 * u); grip = min(1, max(0, t) / 5)
        for i, p in zip(names, P): e = all_[i]; o = Vector(X((p[0] * 1., p[1] - .06 * (1 - u), p[2] + .55 * (1 - u)))); o.z += .12 * math.sin(u * math.pi); e.location = root.location + o
        gp = Vector(X(hands)); off = Vector((0, -.55 * (1 - u), 0))
        for s, sg in (('L', 1), ('R', -1)): bend(s, root.location + off + Vector((sg * gp.x, gp.y, gp.z)), grip)
        yaw = 38 + (52 * f / 82 if part == 0 else 0) if part == 0 else 90 - 62 * f / 82; shot(sc, out + '/%04d.png' % n, yaw, tuple(root.location + Vector((0, -.18, .93))), 6.2, 21, 6, (600, 600), 10)
