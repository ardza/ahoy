"""Checks on the exported files, by reading them back. verify.py <captain|pip|oda|doc>"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import *; from poses import bring, use, take
import io_scene_fbx.parse_fbx as pf
WANT = {'captain': 'idle run sprint carry_idle carry_run aim throw brace stumble fall swim grab cheer slide paddle_l paddle_r paddle_hands_l paddle_hands_r kneel_l kneel_r kneel ride lift_idle lift_run pull reach_up limp limp_walk hauled_in fish_draw fish_hold fish_cast fish_wait fish_strike fish_pull fish_give fish_show fish_show_big pee_start pee pee_end knocked_out wake_wet pulled_up pull_up shake_slap wake_dry wake_alone make make_low collapse collapse_hard emote_wave emote_clap emote_smooth emote_jig'.split(), 'pip': 'cling wave leap run sit cheer sad_start sad sad_end sad_left_start sad_left sad_left_end emote_smooth emote_jig'.split()}; WANT['oda'] = WANT['doc'] = 'work turn run leap sit cheer down swim refuse haul giveup carry take emote_smooth emote_jig'.split(); WANT['doc'] = [x for x in WANT['doc'] if x not in ('haul', 'giveup', 'carry', 'take')]
SPEED = {('captain', 'run'): 5.5, ('captain', 'sprint'): 7., ('captain', 'carry_run'): 3.85, ('captain', 'limp'): 3.9, ('captain', 'limp_walk'): 1.1, ('pip', 'run'): 5.5, ('oda', 'run'): 5.2, ('oda', 'haul'): -2.2, ('oda', 'carry'): 3.2, ('doc', 'run'): 3.3}; ONCE = {'throw', 'take', 'reach_up', 'stumble', 'grab', 'leap', 'turn', 'down', 'refuse', 'emote_wave', 'hauled_in', 'giveup', 'fish_draw', 'fish_cast', 'fish_strike', 'fish_show', 'fish_show_big', 'pee_start', 'pee_end', 'wake_wet', 'pulled_up', 'pull_up', 'shake_slap', 'wake_dry', 'wake_alone', 'collapse', 'collapse_hard', 'sad_start', 'sad_end', 'sad_left_start', 'sad_left_end'}
def raw(path):
    root, ver = pf.parse(path); d = {e.id: e for e in root.elems}; st = [e.props[1].split(b'\x00')[0].decode() for e in d[b'Objects'].elems if e.id == b'AnimationStack']; out = {}
    for e in d[b'Objects'].elems:
        if e.id == b'Model':
            pr = next(x for x in e.elems if x.id == b'Properties70'); v = {p.props[0].decode(): p.props[4:] for p in pr.elems if p.props[0].startswith(b'Lcl')}; out[e.props[1].split(b'\x00')[0].decode()] = v
    gs = {p.props[0].decode(): p.props[4] for x in d[b'GlobalSettings'].elems if x.id == b'Properties70' for p in x.elems if len(p.props) > 4}; return st, out, gs
who = sys.argv[1]; bad = []; ok = lambda c, m: (print(('ok    ' if c else 'FAIL  ') + m), None if c else bad.append(m)); path = MODELS + '/%s.fbx' % who
st, nodes, gs = raw(path); print('takes in file:', st); ok(sorted(st) == sorted(WANT[who]), 'take names match the contract exactly'); print('axes: up', gs.get('UpAxis'), 'front', gs.get('FrontAxis'), 'sign', gs.get('FrontAxisSign'), 'unit scale', gs.get('UnitScaleFactor'))
for n in (who, who + '_rig'): v = nodes[n]; r, s = v.get('Lcl Rotation', (0, 0, 0)), v.get('Lcl Scaling', (1, 1, 1)); ok(max(abs(x) for x in r) < .01 and max(abs(x - 1) for x in s) < 1e-4, '%s node: no rotation, scale 1 (%s, %s)' % (n, [round(x, 3) for x in r], [round(x, 4) for x in s]))
sc = reset(); arm, ob = bring(who); me = ob.data; names = {b.name for b in arm.data.bones}; need = {'hips', 'spine', 'chest', 'neck', 'head', 'jaw', 'hand_L', 'hand_R', 'carry', 'foot_L', 'foot_R', 'eye_L', 'lid_up_L'}; ok(need <= names, 'bones: %d, all the named ones present' % len(names)); ok(not [b for b in names if b.endswith('_end')], 'no leaf bones')
nw = np.array([sum(1 for g in v.groups if g.weight > 1e-5) for v in me.vertices]); sw = np.array([sum(g.weight for g in v.groups) for v in me.vertices]); ok(nw.max() <= 4 and nw.min() >= 1, 'weights per vertex %d to %d' % (nw.min(), nw.max())); ok(abs(sw - 1).max() < .01, 'weights add up to 1 (worst %.4f)' % abs(sw - 1).max()); used = {ob.vertex_groups[g.group].name for v in me.vertices for g in v.groups if g.weight > 0}; print('bones without skin:', sorted(names - used)); print('triangles', sum(len(p.vertices) - 2 for p in me.polygons), 'vertices', len(me.vertices), 'materials', len(me.materials))
def png(k): im = bpy.data.images.load(MODELS + '/%s_%s.png' % (who, k)); im.colorspace_settings.name = 'Non-Color'; q = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(q); return q.reshape(im.size[1], im.size[0], 4)
uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2).mean(1); ok(uv.min() >= 0 and uv.max() <= 1, 'uvs inside the sheet'); at = lambda im: im[(uv[:, 1] * im.shape[0]).astype(int).clip(0, im.shape[0] - 1), (uv[:, 0] * im.shape[1]).astype(int).clip(0, im.shape[1] - 1), :3]
al, no, ma = (at(png(k)) for k in ('albedo', 'normal', 'mask')); ref = {'captain': dict(coat=(.94, .66, .13), hat=(.13, .24, .42), skin=(.88, .60, .42), sash=(.76, .15, .17), hair=(.40, .14, .08), feather=(.15, .70, .65)), 'pip': dict(hair=(.93, .35, .11), skin=(.94, .68, .51), stripe=(.17, .31, .45), shirt=(.95, .92, .85), trousers=(.85, .47, .12), sash=(.12, .60, .57), iris=(.31, .68, .24)), 'oda': dict(skin=(.45, .22, .13), shirt=(.92, .81, .55), apron=(.55, .26, .15), trousers=(.30, .35, .44), hair=(.20, .13, .11), braid=(.63, .27, .16)), 'doc': dict(skin=(.90, .69, .56), coat=(.17, .25, .34), hair=(.93, .92, .88), vest=(.48, .16, .19), hat=(.15, .15, .18), band=(.66, .16, .18), iris=(.43, .58, .67))}[who]
for k, c in ref.items(): f = (np.abs(al - np.array(c)).max(1) < .17).mean(); ok(f > (.0008 if k == 'iris' else .004), 'paint: %.2f%% of triangles wear the %s colour' % (100 * f, k))
ok(al.std(0).min() > .10, 'paint varies (deviation %s)' % al.std(0).round(3)); ok(no[:, :2].std() > .02 and abs(no[:, 2].mean() - .97) < .08, 'normal map has detail (deviation %.3f, mean blue %.2f)' % (no[:, :2].std(), no[:, 2].mean())); ok(ma[:, 2].max() < .004, 'mask blue is 0'); ok(ma[:, 0].min() < .1 and ma[:, 0].max() > .9, 'mask has metal and non-metal')
def pts(): dg = bpy.context.evaluated_depsgraph_get(); e = ob.evaluated_get(dg); m = e.to_mesh(); a = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', a); M = np.array(ob.matrix_world); e.to_mesh_clear(); p = a.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; return np.c_[p[:, 0], p[:, 2], -p[:, 1]]     # back to x left, y up, z forward
arm.data.pose_position = 'REST'; bpy.context.view_layer.update(); p = pts(); print('rest bounds m: x %.2f..%.2f  y %.3f..%.3f  z %.2f..%.2f' % tuple(x for a in range(3) for x in (p[:, a].min(), p[:, a].max()))); ok(abs(p[:, 1].min()) < .004, 'soles on the ground'); arm.data.pose_position = 'POSE'
grp = [{ob.vertex_groups[g.group].name: g.weight for g in v.groups} for v in me.vertices]; foot = {s: np.array([w.get('foot_' + s, 0) + w.get('toe_' + s, 0) > .6 for w in grp]) for s in 'LR'}; toe = {s: np.array([w.get('toe_' + s, 0) > .8 for w in grp]) for s in 'LR'}
mats = lambda: {b.name: np.array(b.matrix) for b in arm.pose.bones}
print('%-11s %6s %6s %5s  %s' % ('clip', 'frames', 'secs', 'loop', 'notes'))
for c in WANT[who]:
    a = use(arm, c); f0, f1 = a.frame_range; n = f1 - f0; note = ''
    if c not in ONCE:
        sc.frame_set(int(f0)); A0 = mats(); p0 = pts(); sc.frame_set(int(f1)); A1 = mats(); d = max(np.abs(A0[k] - A1[k]).max() for k in A0); e = np.abs(pts() - p0).max(); note += 'loop gap %.2f mm; ' % (e * 1000)
        if e > .001: bad.append(c + ' loop gap')
    low = 9; sp = {'L': [], 'R': []}; prev = None; H = []
    for f in np.arange(f0, f1 + .01): sc.frame_set(int(f)); q = pts(); low = min(low, q[:, 1].min()); H.append(q)
    note += 'lowest point %.0f mm; ' % (low * 1000)
    if (who, c) in SPEED:
        v = SPEED[(who, c)]; con = {}
        for s in 'LR':
            idx = np.where(toe[s])[0]
            for i in range(int(n)):
                a_, b_ = H[i][idx], H[i + 1][idx]; m = (a_[:, 1] < .010) & (b_[:, 1] < .010)
                if m.sum() > 3: sp[s].append(((a_[m, 2] - b_[m, 2]).mean() * 30, i)); con.setdefault(s, []).append(i)
        al = np.array([x for s in 'LR' for x, _ in sp[s]]); note += 'ground speed of planted boots %.2f m/s (%.2f to %.2f, wanted %.2f), planted from frames L %s R %s; ' % (al.mean(), al.min(), al.max(), v, con['L'], con['R'])
        if abs(al - v).max() > .03 * abs(v): bad.append(c + ' foot slip')
    print('%-11s %6d %6.2f %5s  %s' % (c, n, n / 30, c not in ONCE, note))
print('\nRESULT', 'all passed' if not bad else 'problems: %s' % bad)
