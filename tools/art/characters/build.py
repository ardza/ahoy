"""build.py <captain|pip|oda|doc> [geo] [bake] [anim]  - sculpt and reduce, paint textures, animate and export.
Steps are cached in $CHR_TMP so animation can be redone without rebaking."""
import sys, os, time, pickle, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, bpy, kit; from kit import *; from sdf import nrm, sstep
who = sys.argv[1]; steps = sys.argv[2:] or ['geo', 'bake', 'anim']; GEO = OUT + '/%s_geo.pkl' % who; HI = OUT + '/%s_hi.pkl' % who; T0 = time.time(); say = lambda *a: print('[%5.0fs]' % (time.time() - T0), *a, flush=True)
SMOOTH = {'coat': 3, 'trousers': 3, 'shirt': 3, 'arm': 2, 'head': 1, 'hair': 2, 'scarf': 2, 'boot': 1, 'hand': 1, 'tail': 1, 'apron': 1, 'beard': 2}

def tris(V, F):
    out = []
    for f in F:
        if len(f) == 3: out.append(tuple(f)); continue
        a, b, c, d = f; out += [(a, b, c), (a, c, d)] if np.sum((V[a] - V[c]) ** 2) <= np.sum((V[b] - V[d]) ** 2) else [(a, b, d), (b, c, d)]
    F = np.array(out, int); return F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]

def islands(F, uv):
    """Label triangles that share a uv edge."""
    par = np.arange(len(F))
    def root(x):
        while par[x] != x: par[x] = par[par[x]]; x = par[x]
        return x
    seen = {}
    for t, f in enumerate(F):
        for a, b in ((0, 1), (1, 2), (2, 0)):
            if f[a] > f[b]: a, b = b, a
            k = (f[a], f[b], *np.round(uv[t, a], 5), *np.round(uv[t, b], 5))
            if k in seen: par[root(t)] = root(seen[k])
            else: seen[k] = t
    return np.array([root(t) for t in range(len(F))])
def merge(F, lab, V, small=14):
    """Fold crumbs into the neighbour they share most edge with, so the texture is not wasted on margins."""
    lab = lab.copy(); area = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1); E = {}
    for t, f in enumerate(F):
        for a, b in ((0, 1), (1, 2), (2, 0)): E.setdefault((min(f[a], f[b]), max(f[a], f[b])), []).append(t)
    pairs = [(v[0], v[1], np.linalg.norm(V[k[0]] - V[k[1]])) for k, v in E.items() if len(v) == 2]
    for _ in range(12):
        ids, n = np.unique(lab, return_counts=True); ar = {i: area[lab == i].sum() for i in ids}; sm = {i for i, c in zip(ids, n) if c < small or ar[i] < .0011}; W = {}
        for a, b, l in pairs:
            la, lb = lab[a], lab[b]
            if la != lb:
                if la in sm: W.setdefault(la, {}); W[la][lb] = W[la].get(lb, 0) + l
                if lb in sm: W.setdefault(lb, {}); W[lb][la] = W[lb].get(la, 0) + l
        if not W: break
        done = set()
        for i in sorted(W, key=lambda q: ar[q]):
            j = max(W[i], key=W[i].get)
            if i in done or j in done: continue
            lab[lab == i] = j; done |= {i, j}
    return lab

def unwrap(V, F, dens):
    ob = make('low', V, F); active(ob); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.0, area_weight=.3, correct_aspect=False, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT'); L = lambda: ob.data.uv_layers[0].data; uv = np.empty(len(F) * 6); L().foreach_get('uv', uv)
    lab = merge(F, islands(F, uv.reshape(-1, 3, 2)), V); keep = uv.reshape(-1, 3, 2).copy()
    for tryn in range(3):
        ed = {tuple(sorted(e.vertices)): e.index for e in ob.data.edges}; sides = {}
        for t, f in enumerate(F):
            for a, b in ((0, 1), (1, 2), (2, 0)): sides.setdefault(tuple(sorted((f[a], f[b]))), set()).add(lab[t])
        sm = np.zeros(len(ed), bool); sm[[ed[k] for k, v_ in sides.items() if len(v_) > 1]] = True; ob.data.edges.foreach_set('use_seam', sm); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED', fill_holes=True, margin=0); bpy.ops.object.mode_set(mode='OBJECT'); L().foreach_get('uv', uv)
        q = uv.reshape(-1, 3, 2); sg = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]); a3 = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1); rt = sg / a3.clip(1e-10); bad = [l for l in np.unique(lab) if (lambda r_, a_: (r_ < 0).mean() > .02 or (r_ * a_).sum() / a_.sum() > 3 * np.median(r_) or np.percentile(r_, 90) > 9 * max(np.percentile(r_, 10), 1e-9))(rt[lab == l], a3[lab == l])]; dg = lambda m: np.linalg.norm(np.ptp(V[F[m]].reshape(-1, 3), axis=0)); ex = lambda m, q_: np.ptp(q_[m].reshape(-1, 2), axis=0).max() * np.sqrt(a3[m].sum() / max(np.abs(np.cross(q_[m][:, 1] - q_[m][:, 0], q_[m][:, 2] - q_[m][:, 0])).sum(), 1e-12)); bad += [l for l in np.unique(lab) if l not in bad and ex(lab == l, q) > 3.8 * dg(lab == l)]; say('uv islands', len(np.unique(lab)), 'to split again', len(bad), 'flipped tris', int((sg < 0).sum()))
        if not bad: break
        base_ = islands(F, keep); m = np.isin(lab, bad); lab[m] = base_[m] + lab.max() + 1
    uv = uv.reshape(-1, 3, 2).copy()
    for l in bad: uv[lab == l] = keep[lab == l]      # stubborn ones keep the flat projection
    for l in np.unique(lab): m = lab == l; q = uv[m]; uv[m] = q * np.sqrt(a3[m].sum() / max(np.abs(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0])).sum(), 1e-9))
    for l in np.unique(lab): m = lab == l; k = np.ptp(uv[m].reshape(-1, 2), axis=0).max() / (3.8 * dg(m)); uv[m] = uv[m] / max(k, 1)
    uv = uv * dens[:, None, None]
    bpy.data.objects.remove(ob); import pack; return pack.pack(uv, lab, say=say)

def geo():
    import cast; reset(); J, P, info = getattr(cast, who)(); say('sculpted', len(P)); VV, FF, part, names, W, NN, dens, base = [], [], [], [], [], [], [], 0
    for i, p in enumerate(P):
        if p.low is not None: v, f = p.low; own = None
        else: v, f = decimate(p.V, p.F, p.tris)
        v = np.asarray(v, float); f = tris(v, f); w = {k: np.asarray(x, float) for k, x in p.w(v).items()}
        c_ = v[f].mean((0, 1)); vol = np.einsum('ij,ij->i', v[f[:, 0]] - c_, np.cross(v[f[:, 1]] - c_, v[f[:, 2]] - c_)).sum()
        if vol <= 0: raise SystemExit('Error: part %s is inside out' % p.name)
        # shading normals come from the sculpt, so the light rolls over the shapes smoothly
        me = make('t', v, f); n = np.array([q.vector for q in me.data.vertex_normals]) if False else np.array([x.normal[:] for x in me.data.vertices]); bpy.data.objects.remove(me)
        if p.low is None:
            h = make('h', p.V, p.F); hn = np.array([x.normal[:] for x in h.data.vertices]); from mathutils import kdtree; kd = kdtree.KDTree(len(p.V)); [kd.insert(c, j) for j, c in enumerate(p.V)]; kd.balance()
            for j, c in enumerate(v): _, q, _ = kd.find(c); n[j] = hn[q] if hn[q] @ n[j] > .35 else n[j]
            bpy.data.objects.remove(h)
        it = next((k for q, k in SMOOTH.items() if p.name.startswith(q)), 0)
        if it:
            A_ = [set() for _ in v]; [A_[a].update((b, c)) or A_[b].update((a, c)) or A_[c].update((a, b)) for a, b, c in f]; ks = list(w); M = np.stack([w[k] for k in ks], 1)
            for _ in range(it): M = np.array([.5 * M[j] + .5 * M[list(s_)].mean(0) if s_ else M[j] for j, s_ in enumerate(A_)])
            w = dict(zip(ks, M.T))
        VV.append(v); FF.append(f + base); part += [i] * len(f); names.append(p.name); W.append((base, len(v), w)); NN.append(n); dens.append(p.dens); base += len(v)
    V = np.concatenate(VV); F = np.concatenate(FF); part = np.array(part); N_ = np.concatenate(NN); bones = sorted({k for _, _, w in W for k in w}); M = np.zeros((len(V), len(bones)))
    for b, n, w in W:
        for k, x in w.items(): M[b:b + n, bones.index(k)] = x
    M = np.clip(M, 0, None); M /= M.sum(1)[:, None]; M[M < .015] = 0; cut = np.sort(M, 1)[:, -4][:, None]; M[M < cut] = 0
    for r in np.where((M > 0).sum(1) > 4)[0]: k = np.argsort(M[r])[:-4]; M[r, k] = 0
    M /= M.sum(1)[:, None]; say('low mesh', len(V), 'verts', len(F), 'tris'); pickle.dump((V, F, dens, part), open(OUT + '/uvtest.pkl', 'wb')); uv = unwrap(V, F, np.array(dens)[part])
    e = lambda p: np.abs(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])).sum() / 2; say('uv range', uv.min((0, 1)), uv.max((0, 1)), 'used', round(e(uv), 3))
    for n_, i in sorted(((names[i], i) for i in range(len(names)))): print('  %-12s %5d' % (n_, (part == i).sum()), end='')
    print(); pickle.dump(dict(V=V, F=F, part=part, names=names, N=N_, bones=bones, M=M, uv=uv, J=J, H=info['H']), open(GEO, 'wb')); pickle.dump([dict(name=p.name, V=p.V, F=p.F, col=p.col, prop=p.prop, flow=p.flow, kind=p.kind, cage=p.cage) for p in P], open(HI, 'wb')); say('saved')

def lowmesh(g, sel=None, name='low'):
    F = g['F'] if sel is None else g['F'][sel]; uv = g['uv'] if sel is None else g['uv'][sel]; ids, inv = np.unique(F, return_inverse=True); ob = make(name, g['V'][ids], inv.reshape(-1, 3)); ob.data.uv_layers.new(name='UVMap').data.foreach_set('uv', uv.ravel()); ob.data.normals_split_custom_set_from_vertices(g['N'][ids].tolist()); return ob

def paintcheck(g, hi, col, miss, hit):
    """Stop before saving if the paint is not the sculpt's paint: each part's baked colours against the sculpt's own."""
    n = len(col); c = (g['uv'].mean(1) * n).astype(int).clip(0, n - 1); got = col[n - 1 - c[:, 1], c[:, 0]]; V, F = g['V'], g['F']; ar = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1); bad = []; worst = (0, '')
    for i, nm in enumerate(g['names']):
        t = g['part'] == i; p = next(q for q in hi if q['name'] == nm); vc = np.median(enc(p['col']), 0); lc = np.median(enc(got[t]), 0); d = float(np.abs(vc - lc).max()); worst = max(worst, (d, nm))
        if t.sum() >= 200 and d > .16: bad.append((nm, round(d, 2)))
    f = (miss.sum()) / hit.sum(); say('paint check: worst part', worst, 'missed %.1f%%' % (100 * f))
    if bad or f > .06: raise SystemExit('Error: bake does not match the sculpt %s, missed %.3f; nothing saved' % (bad, f))

def bake(size=2048):
    sc = reset(); g = pickle.load(open(GEO, 'rb')); hi = pickle.load(open(HI, 'rb')); c = sc.cycles; sc.render.engine = 'CYCLES'; c.device = 'CPU'; c.use_denoising = False; c.use_adaptive_sampling = False; c.max_bounces = 1; w = bpy.data.worlds.new('w'); sc.world = w
    ims = {}
    for k in ('col', 'prop', 'nrm', 'ao'): im = bpy.data.images.new(k, size, size, alpha=True, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(np.full(size * size * 4, -9, np.float32)); ims[k] = im
    tm = bpy.data.materials.new('target'); tm.use_nodes = True; tn = tm.node_tree.nodes.new('ShaderNodeTexImage'); tm.node_tree.nodes.active = tn; sc.render.bake.margin = 0; sc.render.bake.use_clear = False
    def to_pass(m, k):
        t = m.node_tree; b = t.nodes['bsdf']; o = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); e = t.nodes.get('emit') or t.nodes.new('ShaderNodeEmission'); e.name = 'emit'
        if k == 'nrm': t.links.new(b.outputs[0], o.inputs[0]); return
        if k == 'col': t.links.new(b.inputs['Base Color'].links[0].from_socket, e.inputs[0])
        else:
            q = t.nodes.get('cmb') or t.nodes.new('ShaderNodeCombineXYZ'); q.name = 'cmb'
            for i, s in ((0, 'Metallic'), (2, 'Roughness')): t.links.new(b.inputs[s].links[0].from_socket, q.inputs[i])
            t.links.new(q.outputs[0], e.inputs[0])
        t.links.new(e.outputs[0], o.inputs[0])
    groups = {}
    for i, p in enumerate(hi): groups.setdefault(p['name'].replace('_L', '').replace('_R', '') if p['kind'] != 'x' else p['name'], []).append(i)
    # parts that never touch can share a pass
    sets = [[k] for k in groups]
    for k in sets:
        ids = groups[k[0]]; H = []
        for i in ids:
            p = hi[i]; o = make('hi', p['V'], p['F']); attr(o, 'col', p['col']); attr(o, 'prop', p['prop']); attr(o, 'flow', p['flow']); m = material(p['kind']); o.data.materials.append(m); H.append(o)
        lo = lowmesh(g, np.isin(g['part'], ids)); lo.data.materials.append(tm); r = sc.render.bake; r.use_selected_to_active = True; r.cage_extrusion = max(hi[i]['cage'] for i in ids); r.max_ray_distance = r.cage_extrusion * 2.2; kinds = {hi[i]['kind'] for i in ids}
        for ps, spp in (('col', 12), ('prop', 2), ('nrm', 6)):
            for kd in kinds: to_pass(material(kd), ps)
            tn.image = ims[ps]; c.samples = spp; active(lo, *H); bpy.ops.object.bake(type='NORMAL' if ps == 'nrm' else 'EMIT')
        for o in (*H, lo): bpy.data.objects.remove(o)
    say('painted', len(sets), 'groups'); flt = np.isin(g['part'], [i for i, q in enumerate(g['names']) if q.startswith(('brow', 'glint', 'lash', 'button', 'cuffstud', 'pocket', 'vent', 'lens'))]); lo = lowmesh(g, ~flt); lo.data.materials.append(tm); tn.image = ims['ao']; w.light_settings.distance = .10; c.samples = 48; sc.render.bake.use_selected_to_active = False; active(lo); bpy.ops.object.bake(type='AO'); say('ao')
    get = lambda k: (ims[k].pixels.foreach_get(a := np.empty(size * size * 4, np.float32)), a.reshape(size, size, 4)[::-1, :, :3])[1]
    miss = np.abs(get('prop')[..., 2]) < .02      # blue is roughness, never 0 on a real surface; rays that found no sculpt: borrow the neighbours' paint instead of black
    def fill(a, m=miss):
        ok = (a[..., 0] > -5) & ~m; a = np.where(ok[..., None], a, 0).astype(np.float32); own = ok.copy()
        for _ in range(24):
            s = np.zeros_like(a); n = np.zeros(ok.shape, np.float32)
            for d in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)): s += np.roll(a * ok[..., None], d, (0, 1)); n += np.roll(ok, d, (0, 1))
            new = ~ok & (n > 0); a[new] = s[new] / n[new][:, None]; ok = ok | new
        a[~ok] = a[own].mean(0); return a, own
    col, own = fill(get('col')); pr, _ = fill(get('prop')); nr, _ = fill(get('nrm')); ao, _ = fill(get('ao'), miss & False); hit = get('col')[..., 0] > -5; say('missed texels', int((miss & hit).sum()), 'of', int(hit.sum())); paintcheck(g, hi, col, miss & hit, hit); say('texels used', own.mean().round(3)); ao = np.clip(ao[..., :1], 0, 1); ao[own & (get('ao')[..., 0] < -5)] = 1; blur = sum(np.roll(ao, d, (0, 1)) for d in ((0, 0), (0, 1), (1, 0), (0, -1), (-1, 0))) / 5
    d_ = 1 - np.clip((blur - .15) / .75, 0, 1); col = col * (1 - d_ * np.array([.26, .34, .32])); os.makedirs(MODELS, exist_ok=True); nr = np.where(own[..., None], nr, [.5, .5, 1])
    save(MODELS + '/%s_albedo.png' % who, enc(col)); save(MODELS + '/%s_normal.png' % who, np.clip(nr, 0, 1)); save(MODELS + '/%s_mask.png' % who, np.concatenate([np.clip(pr[..., :1], 0, 1), .3 + .7 * blur, np.zeros_like(blur), np.clip(1 - pr[..., 2:3], 0, 1)], 2)); say('textures saved')

def anim():
    import rig, clips; sc = reset(); g = pickle.load(open(GEO, 'rb')); J = g['J']; S = rig.Solver(J, who); ad = bpy.data.armatures.new(who + '_rig'); arm = bpy.data.objects.new(who + '_rig', ad); sc.collection.objects.link(arm); arm.matrix_world = FLIP; active(arm); bpy.ops.object.mode_set(mode='EDIT')
    for n, p, h, t, z in S.S:
        b = ad.edit_bones.new(n); b.head = Vector(h); b.tail = Vector(t); b.align_roll(Vector(z)); b.parent = ad.edit_bones[p] if p else None; b.use_deform = True
    bpy.ops.object.mode_set(mode='OBJECT'); ob = lowmesh(g, name=who); ids = np.unique(g['F']); M = g['M'][ids]
    for j, b in enumerate(g['bones']):
        assert b in ad.bones, b; vg = ob.vertex_groups.new(name=b)
        for i in np.where(M[:, j] > 0)[0]: vg.add([int(i)], float(M[i, j]), 'REPLACE')
    ob.parent = arm; ob.matrix_parent_inverse.identity(); ob.matrix_basis.identity(); md = ob.modifiers.new('rig', 'ARMATURE'); md.object = arm; mt = bpy.data.materials.new(who); mt.use_nodes = True; ob.data.materials.append(mt); bs = mt.node_tree.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = .6
    for f, s in (('albedo', 'Base Color'), ):
        tx = mt.node_tree.nodes.new('ShaderNodeTexImage'); tx.image = bpy.data.images.load(MODELS + '/%s_%s.png' % (who, f)); mt.node_tree.links.new(tx.outputs[0], bs.inputs[s])
    say('rigged', len(ad.bones), 'bones'); order = [b[0] for b in S.S]; rest = {b: np.array(ad.bones[b].matrix_local)[:3, :3] for b in order}; ad_ = arm.animation_data_create(); rep = {}
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
    from mathutils import Matrix as Mx
    for cl in clips.clips_of(who):
        S.miss = 0; fr, rep[cl.name] = cl.solve(S); rep[cl.name]['miss'] = S.miss; act = bpy.data.actions.new(cl.name); act.use_fake_user = True; ad_.action = act; nf = len(fr); X = np.arange(nf, dtype=float); FC = act.fcurves
        if ad_.action_slot is None: slot = act.slots.new(id_type='OBJECT', name=who + '_rig'); ad_.action_slot = slot
        for b in order:
            p = S.par[b]; Q = np.empty((nf, 4)); Lc = np.empty((nf, 3)); hd = S.head[b] - (S.head[p] if p else 0); Rr = rest[b]
            for i, P in enumerate(fr):
                D, o = P[b]; Dp, op = P[p] if p else (np.eye(3), np.zeros(3)); Q[i] = Mx((Rr.T @ Dp.T @ D @ Rr).tolist()).to_quaternion()[:]; Lc[i] = Rr.T @ (Dp.T @ (o - op) - hd)
                if i and Q[i] @ Q[i - 1] < 0: Q[i] *= -1
            for path, A_ in (('rotation_quaternion', Q), ('location', Lc)):
                if path == 'location' and np.abs(A_).max() < 1e-6: continue
                for k in range(A_.shape[1]):
                    c = FC.new('pose.bones["%s"].%s' % (b, path), index=k, action_group=b); c.keyframe_points.add(nf); c.keyframe_points.foreach_set('co', np.stack([X, A_[:, k]], 1).ravel()); c.keyframe_points.foreach_set('interpolation', np.ones(nf, int)); c.update()
        act.use_frame_range = True; act.frame_start = 0; act.frame_end = nf - 1; act.use_cyclic = cl.loop
    say('clips', len(rep), 'unreached foot targets, mm:', {k: round(v['miss'] * 1000) for k, v in rep.items()}); pickle.dump(rep, open(OUT + '/%s_rep.pkl' % who, 'wb')); ad_.action = bpy.data.actions[clips.clips_of(who)[0].name]; export(arm, ob)

def export(arm, ob):
    import io_scene_fbx.export_fbx_bin as fx     # take names should be 'run', not 'captain_rig|run'
    if not hasattr(fx, '_clean'):
        old = fx.fbx_animations_do
        def do(*a, **k): r = old(*a, **k); return r if r is None else (r[0], r[1], r[2], r[3].split(b'|')[-1], *r[4:])
        fx.fbx_animations_do = do; fx._clean = 1
    os.makedirs(MODELS, exist_ok=True); active(arm, ob); path = MODELS + '/%s.fbx' % who; bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1., bake_anim_simplify_factor=.02, mesh_smooth_type='OFF', use_tspace=False, path_mode='RELATIVE', embed_textures=False)
    say('exported', path, os.path.getsize(path) // 1024, 'kB')
def uvt():
    reset(); V, F, dens, part = pickle.load(open(OUT + '/uvtest.pkl', 'rb')); print([(int(x), int(np.searchsorted(part, x))) for x in (40, 31, 2)]); uv = unwrap(V, F, np.array(dens)[part]); a = np.abs(np.cross(uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0])).sum() / 2; say('used', a)
for s in steps: {'uvt': uvt, 'geo': geo, 'bake': bake, 'anim': anim}[s]()
