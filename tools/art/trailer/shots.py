"""The storyboard, one function per shot.  python shots.py out_dir size samples 01,02,...
Each function builds its scene and returns at(t), t in seconds from the start of the shot; STILL is the moment the board shows."""
from pieces import *
from stage import *
ROLL = lambda t, a=6., T=7.: a * math.sin(2 * np.pi * t / T)
def handheld(t, a=1.): return a * np.array([.010 * math.sin(1.3 * t) + .005 * math.sin(3.1 * t + 1), .012 * math.sin(1.7 * t + 2) + .004 * math.sin(4.3 * t), 0])
def bare(f):
    f.arm.pose.bones['hat'].scale = (.001,) * 3; f.up(); return f
def s01():
    """Black, creaking. The captain asleep on the chart, the lantern swinging over him, the spoon beside his hand."""
    sky(.02, 1.2, (-.35, .22, -1), 4); root = empty(); ship(root, lamps=0, door=0); lamp = empty(root); put('prop_lantern', (0, -.36, 0), par=lamp); light('POINT', (0, -.62, 0), 45, (1, .47, .15), .05, par=lamp); light('POINT', (.86, 1.06, -14.55), 1.6, (1, .5, .2), .03, par=root)
    f = Fig('captain', (.02, -.13, -15.33), 0, root); put('item_spoon', (-.34, .876, -14.56), (0, 58, 0), root, 1.)
    def at(t):
        root.matrix_local = mat(rot=(0, 0, ROLL(t, 5))); lamp.matrix_local = mat((-.42, 1.98, -14.15), (0, 0, 15 * math.sin(2.2 * t + 1.2)))
        br = .012 * math.sin(1.5 * t); f.pose('idle', 0); bare(f); f.turn(spine=(24, 0, 0), chest=(28, 0, 0), neck=(-14, 0, 0), head=(-46, 14, 58)); f.shift(hips=(0, -.02 + br * .3, 0)); f.face(lids=1, jaw=9, brow=.2)
        f.reach('L', (.40, .90, -14.92), (1, -.2, .2), (60, -40, 0)); f.reach('R', (-.36, .90, -14.86), (-1, -.2, .2), (60, 50, 0)); f.up(); aim(cam, np.array([.30, 1.16, -12.75]) + handheld(t, .5), (-.04, 1.10, -15.2), 56, 0, (0.02, 1.02, -15.02), 2.0)
    cam = camera(root); printer(1.0, None, .4); return at, 1.
def s02():
    """The ship, tiny, side on, under a wave as high as a church. Lightning lights the water from behind."""
    sky(.02, 9, (1, .30, .10), 1.6, seed=2); root = empty(); ship(root, lamps=4.); cam = camera(); light('SUN', (60, 40, 14), 4.5, (.70, .83, 1), .05); light('SUN', (-70, 40, -90), .5, (.6, .75, 1), .3)
    def at(t):
        def wave(x, z, y):
            c = 34 + 10 * np.sin(z * .017 + .9); d = x - c; A = 36 * (.72 + .34 * np.exp(-((z + 14) / 62) ** 2)) * (1 + .035 * np.sin(z * .11) + .02 * np.sin(z * .31 + 1) + .012 * np.sin(z * .83)); p = np.where(d < 0, np.exp(-(np.maximum(-d, 0) / 21) ** 1.05), np.exp(-(np.maximum(d, 0) / 34) ** 2)); u = smooth(p, .55, 1.) * (d < 6); h = y * (1 - .6 * p) + A * p
            wob = 1 + .25 * np.sin(z * .19 + 2) + .15 * np.sin(z * .47); streak = (.5 + .5 * np.sin(z * 1.1 + 5 * np.sin(z * .13) + .22 * h)) * (.5 + .5 * np.sin(z * .37 + 1 + .1 * h)); lip = smooth(p, .87, .97) * (d < 3)
            return x - 9.5 * wob * u ** 2.2, h - 1.5 * u ** 4, .12 * smooth(p, .10, .8) * (d < 4) * (1 - .4 * lip), 1.3 * lip + .95 * streak * smooth(p, .12, .75) * (d < 2) - .3 - .5 * (d < -45)
        sea(-2.7, t, .9, (6, -4), wave, 460, 900, True, foam=1.2, gather=1.7); root.matrix_local = mat((0, 2.9, 0), (-10, 0, -13)); aim(cam, (-178, 7.5, -40), (6, 13.2, -1), 88, 1.2)
    at(.8); rain(cam, 3000, (.42, 0), 5, 140, glow=.16, length=3., thick=.7); P = np.random.default_rng(3); z = P.uniform(-110, 95, 150); c = 34 + 10 * np.sin(z * .017 + .9); puffs(np.stack([c - P.uniform(3, 12, 150), 36 * (.72 + .34 * np.exp(-((z + 14) / 62) ** 2)) - 3.6 + P.normal(0, 1.2, 150), z], -1), 3.0, '#bccfdb', .5, 4, cam, .30); printer(.85, (120, 600, '#1c2a35', .55), .5); return None, .8
def s03():
    """An eye opens. The lantern swings in it."""
    sky(0); root = empty(); ship(root, lamps=0, door=0); f = Fig('captain', (0, 0, -15.3), 0, root); f.pose('idle', 0); f.face(wide=1.15, brow=.7, browa=8); cam = camera(root); e = f.head('eye_L'); e = np.array([-e.x, e.z, -e.y])
    L = light('POINT', (e[0] + .55, e[1] + .30, e[2] + .75), 5.0, (1, .50, .17), .035, par=root); light('AREA', (e[0] - 1.0, e[1] + .5, e[2] + .5), 2.2, (.55, .75, 1), .5, tuple(e), root); print('eye', e)
    def at(t): f.up(); aim(cam, (e[0] + .02, e[1] + .02, e[2] + 1.02), (e[0] + .012, e[1] + .006, e[2] + .1), 150, -7, .895, 4.)
    printer(.3, None, .3); return at, 0.
def tilt(root, z, x=0): root.matrix_local = mat(rot=(x, 0, z))
def s04():
    """Everybody runs. The deck stands at an angle and the barrels have come loose."""
    sky(.02, 2.2, (-.7, .35, -.6), 3); root = empty(); ship(root, lamps=2.6); cam = camera(root); light('SUN', (-9, 11, -16), 3.2, (.70, .83, 1), .03); light('AREA', (-4.5, 3.4, 6.5), 150, (.62, .78, 1), .8, (-2, 1, 1), root)
    a, b, c = Fig('pip', par=root), Fig('oda', par=root), Fig('doc', par=root); ba = [put('prop_barrel', par=root) for _ in range(3)]
    def at(t):
        tilt(root, 13, 3); a.place((-2.2, 0, 1.75), 10).pose('run', 3).turn(head=(-6, 0, 0)).face(jaw=16, brow=1, browa=16, wide=1, smile=-2.6); b.place((-1.30, 0, -.35), 4).pose('run', 10).face(brow=-.6); c.place((-2.95, 0, -.9), 8).pose('run', 5).turn(head=(0, -28, 0)).face(jaw=16, brow=1, browa=12, wide=.8)
        for e, p, r in zip(ba, ((-3.3, .37, 2.75), (-1.9, .95, -3.0), (-.9, .36, -4.6)), ((90, 74, 0), (62, 120, 30), (90, 95, 0))): e.matrix_local = mat(p, r)
        aim(cam, np.array([-1.72, .34, 5.2]) + handheld(t, 2), (-2.05, 1.0, 0), 38, 5, (-2.3, 1.1, 1.9), 2.8)
    at(0); rain(cam, 1700, (-.30, 0), 1.4, 16, glow=.30); spray((-1.4, .05, 1.6), 260, .55, .9, 3, .011, root); spray((-2.3, .02, 2.0), 160, .4, .5, 8, .009, root); spray((-3.6, .7, .4), 500, .8, 1.7, 9, .014, root); wet(); printer(.75, (4, 40, '#1a2833', .55), .45); return None, 0.
def s05():
    """The spoon slides across the chart. A hand comes down on it."""
    sky(.02, 1.5, (-.3, .25, -1), 4); root = empty(); ship(root, lamps=0, door=0); cam = camera(root); light('POINT', (.85, 1.62, -14.05), 22., (1, .47, .15), .05, par=root); light('AREA', (-1.2, 1.7, -16.2), 14, (.55, .75, 1), .6, (0, .9, -14.7), root)
    f = Fig('captain', (.06, .04, -15.10), 0, root); sp = put('item_spoon', par=root)
    def at(t):
        tilt(root, 7); sp.matrix_local = mat((.13, .885, -14.58), (0, 252, 0)); f.pose('idle', 0, fingers=('fall', 4)); f.turn(spine=(6, 0, 0), chest=(4, 0, 0), head=(-20, 0, 0)); f.reach('R', (.185, 1.03, -14.665), (1, .5, -.2), (46, 0, 0)); f.up(); aim(cam, (.50, 1.36, -13.55), (.13, .975, -14.62), 92, 5, (.12, .94, -14.62), 5.)
    printer(.5, None, .4); return at, 0.
def s06():
    """From the water, far astern: the bolt finds the top of the mast."""
    sky(.02, 9., (.06, .24, 1), 9, seed=5); root = empty(); ship(root, lamps=4.); cam = camera(); light('POINT', (0, 12.2, -3), 9000, (.72, .85, 1), .5, par=root); light('SUN', (4, 12, 40), 2.6, (.70, .83, 1), .03)
    tilt(root, -9, -6); bolt((13, 66, 34), (.35, 8.25 + 2.7, -3.0), 11, .17, 90, 5, .11, root); spray((0, 11.1, -3), 260, 2.4, 2., 4, .035, root, glow=0.)
    sea(-2.7, .4, 1.25, (0, -20), None, 360, 700, True, foam=1.2, gather=1.8); aim(cam, (9.5, 1.4, -56), (1.2, 7.9, -3), 56, -2.5, None); rain(cam, 3800, (.30, 0), 1.5, 60, glow=.32, length=1.6, thick=.8); P = np.random.default_rng(5); puffs(np.stack([P.normal(0, 5, 26), P.normal(-1.2, 1, 26), P.normal(-17, 5, 26)], -1), 2.2, '#9fb3c1', .35, 6, cam); wet(); printer(.45, (30, 260, '#2c3f4e', .55), .7); return None, 0.
def s07():
    """The crack runs up the wood, close enough to hear."""
    sky(.02, 1.5, (.5, .3, .5), 3); cam = camera(); o, on = crackmast(); band(-.30, burst=.17); lashing(.72); light('SUN', (-5, 6, -3.6), 1.3, (.72, .85, 1), .02); light('SUN', (5, 1.5, -1.6), .5, (.45, .6, .9), .1); light('POINT', (.75, -.55, -.95), 12, (1, .47, .15), .06); tip = on(.72)
    P = on(.60); bits(P + [0, 0, -.06], 46, .10, (.0, .16, -.30), .035, 4); spray(P + [0, 0, -.05], 160, .35, .3, 7, .0016)
    ship_ = put('ship_cabin', (0, -1.6, -3.2 + 14), (0, 180, 0)); aim(cam, (.22, -.42, -1.12), (-.03, .20, -.30), 66, 9, tuple(on(.52)), 4.); rain(cam, 260, (.12, 0), .5, 6, glow=.3, length=.6); printer(.5, None, .3); return None, 0.
def s08():
    """One rope. Two strands have gone. The third is thinking about it."""
    sky(.02, 3.0, (.3, .2, 1), 3, seed=7); root = empty(); ship(root, lamps=3.); cam = camera(root); e = empty(root); parting(e); e.matrix_local = mat((-2.6, 2.05, -1.0), (0, 0, 24)); light('SUN', (-4, 6, 9), 6., (.72, .85, 1), .02); light('POINT', (-2.0, 1.55, -1.6), 5, (1, .47, .15), .08, par=root); tilt(root, 8)
    spray((-2.6, 2.05, -1.0), 420, .55, .2, 7, .0021, root); wet(); aim(cam, (-2.42, 1.86, -2.55), (-2.56, 2.06, -1.0), 88, 4, 1.545, 3.5); rain(cam, 700, (.2, 0), .5, 12, glow=.3, length=.8); printer(.35, (5, 60, '#1a2833', .4), .4); return None, 0.
def s09():
    """Nobody runs any more. Four faces, and a shadow that crosses them."""
    sky(.02, 1.0, (0, .6, 1), 2); root = empty(); ship(root, lamps=1.6, hide=('ship_galley',)); cam = camera(root); tilt(root, 5); light('SUN', (6.5, 9, 3.4), 6.5, (.74, .86, 1), .012); light('AREA', (0, 5, 5), 9, (.40, .55, .8), 3, (0, 1, 0), root); up = BL((.3, 9.5, 7.5)); m = plain('shade', '#000000'); tube([(-2.6, 5.2, 2.0), (4.6, 4.6, 3.6)], .15, m, root).visible_camera = False
    P = dict(pip=(.40, 0, .10), captain=(-.34, 0, -.45), oda=(1.02, 0, -.85), doc=(-1.02, 0, -1.05)); deck = put('prop_crate', (0, -9, 0))
    for k, (w, p) in enumerate(P.items()):
        f = Fig(w, p, {'pip': -8, 'captain': 6, 'oda': -10, 'doc': 12}[w], root); f.pose({'pip': 'run', 'captain': 'idle', 'oda': 'cheer', 'doc': 'cheer'}[w], 0)
        if w == 'pip': f.pose('sit', 0) if 0 else f.pose('wave', 0)
        f.turn(spine=(-6, 0, 0), chest=(-7, 0, 0)); f.look(up, .30, .52); f.face(jaw={'pip': 15, 'captain': 13, 'oda': 5, 'doc': 16}[w], brow={'oda': .5}.get(w, 1.1), browa={'oda': -4}.get(w, 14), wide=1.1, smile={'pip': -2.6, 'captain': -1.8, 'oda': -1.6}.get(w, -.8))
        q = np.array(p)
        if w == 'pip': f.reach('L', q + [-.26, .62, .16], (-1, -.3, -.2)); f.reach('R', q + [.26, .60, .14], (1, -.3, -.2))
        if w == 'doc': f.reach('L', q + [-.27, 1.62, .10], (-1, .1, -.1), (-20, 0, 0))
    wet(); aim(cam, (.10, 2.75, 3.1), (.04, 1.24, -.75), 64, -5, (.0, 1.35, -.45), 3.6); rain(cam, 1300, (.12, .35), 1.2, 12, glow=.28); printer(.1, (4, 30, '#16222c', .5), .35); return None, 0.
def s10():
    """It leans. Slowly, and all of it. The captain has not moved."""
    sky(.02, 7.5, (-.22, .62, -1), 2.8, seed=9); root = empty(); ship(root, mast=False, lamps=2.2, hide=('ship_galley', 'ship_deck', 'ship_hull')); open_bow(root); cam = camera(root); tilt(root, 6); e = broken_mast(root, sailkw=dict(drop=7.2, blow=1.6, lift=.6, rip=1.1)); light('SUN', (-3, 15, -22), 13, (.72, .85, 1), .03); light('AREA', (0, 2, 9), 30, (.4, .55, .8), 4, (0, 6, 0), root); f = Fig('captain', par=root)
    def at(t):
        e.matrix_local = mat((0, CUT, -3), (44 + 1.5 * t * t, 0, 25)); f.place((2.0, 0, 3.9), 172).pose('idle', 20); f.turn(spine=(-8, 0, 0), chest=(-6, 0, 0)); q = np.array((2.0, 0, 3.9)); f.reach('R', q + [-.34, .72, -.10], (-1, -.2, .3)); f.reach('L', q + [.34, .74, -.12], (1, -.2, .3)); f.look(root.matrix_world @ BL((-1.5, 9, 1.5))); aim(cam, (1.9, .34, 8.2), (-.5, 4.55, -1), 21, 4, (.75, 1.1, 4.75), 5.6)
    at(0); bits((0, 1.6, -2.7), 120, .5, (0, 1.6, 2.2), .16, 3, par=root); rain(cam, 2200, (.22, 0), 1.6, 26, glow=.32); spray((0, 1.5, -3), 260, 1.2, 1.5, 5, .013, root); wet(); printer(.55, (6, 60, '#223240', .5), .55); return None, 0.
def s11():
    """The captain runs. Behind him the mast arrives."""
    sky(.02, 5., (.2, .3, -1), 3, seed=12); root = empty(); ship(root, mast=False, lamps=2.6, hide=('ship_galley', 'ship_deck', 'ship_hull')); open_bow(root); cam = camera(root); tilt(root, 7, 4); e = broken_mast(root, base=(0, 0, -5.6), sailkw=dict(drop=2.8, blow=-.3, lift=.2, rip=1.2)); light('SUN', (-7, 6, 13), 2.6, (.72, .85, 1), .03); light('SUN', (5, 9, -16), 6.5, (.72, .85, 1), .03); light('AREA', (-3, 2.2, 10), 40, (.42, .58, .85), 3, (-1, 1, 4), root); f = Fig('captain', par=root)
    def at(t): e.matrix_local = mat((0, CUT, -5.6), (77, 11, 16)); f.place((-1.75, .04, 5.6), 4).pose('sprint', 4, fingers=('fish_hold', 0)).turn(head=(-4, 0, 0)).face(jaw=16, brow=.9, browa=10, wide=1., smile=-1.8); aim(cam, np.array([-1.35, .62, 9.1]) + handheld(t, 3), (-1.15, 1.30, 4.6), 38, -6, (-1.75, 1.2, 5.6), 2.8)
    at(0); R = np.random.default_rng(3); bits((.6, .4, 2.4), 300, .75, (0, 1.9, 1.7), .19, 6, par=root); bits((-.6, .7, 3.6), 46, .7, (0, 1.2, 2.4), .15, 9, par=root); puffs(R.normal(size=(34, 3)) * [1.7, .5, .7] + [.6, .7, 1.6], .85, '#a9b9c4', .42, 3, cam); spray((.6, .1, 2.2), 900, 1.5, 2.3, 5, .015, root); rain(cam, 1500, (.26, 0), 1.6, 18, glow=.30); wet(); f.reach('L', root.matrix_world @ BL((-2.16, 1.02, 5.98)), (-1, -.8, -.3)); f.hold('item_spoon', 'hand_L', (-.02, .13, .06), (-84, 0, 12)); printer(.55, (5, 40, '#223240', .5), .5); return None, 0.
def s12():
    """No sound at all. One small figure between the ship and the sea."""
    sky(.02, 10., (-.16, .16, 1), 4.5, seed=15); root = empty(); ship(root, lamps=3.); cam = camera(); tilt(root, 10, 5); light('SUN', (7, 7, 30), 3.6, (.72, .85, 1), .03); f = Fig('captain')
    p = np.array((-8.6, .75, -6.)); f.place(tuple(p), 0, (-14, -90, 0)).pose('sprint', 6, fingers=('fish_hold', 0)); r = lambda v: p + np.array(v); f.turn(chest=(-10, 0, 0), head=(4, 0, 0))
    f.reach('L', r((-.72, 1.62, -.16)), (0, -.4, -1)); f.reach('R', r((.80, 1.05, .16)), (0, -.5, -1))
    f.hold('item_spoon', 'hand_L', (0, .16, .10), (-62, 0, 90), 1.25); bolt((-46, 66, 120), (-40, -1, 150), 21, .26, 70, 5, .12)
    sea(-2.7, 1.1, .85, (-6, 0), None, 380, 640, True, foam=1.1, gather=1.8); put('raft', (-14.0, -2.2, -4.4), (6, 20, -8)); light('POINT', (-13.8, -1.2, -4.2), 30, (1, .47, .15), .05); aim(cam, (-10.2, -.9, -18), (-9.0, 1.05, -4), 56, 3, None); R = np.random.default_rng(4); spray((-5.0, -1.8, -5), 1500, 2.4, 3.4, 5, .022); spray((-8.4, 1.4, -7.5), 260, 2.2, 1., 6, .010); puffs(R.normal(size=(20, 3)) * [1.4, .7, 2] + [-5.0, -1.6, -4], 1.3, '#a9b9c4', .30, 3, cam); wet(); printer(.40, (14, 220, '#24343f', .5), .6); return None, 0.
def morning(h=.115): 
    w = bpy.data.worlds.new('dawn'); bpy.context.scene.world = w; w.use_nodes = True; n = N(w); d = n.n('ShaderNodeTexCoord').outputs['Generated']; z = n.n('ShaderNodeSeparateXYZ', {0: d}).outputs[2]; c = n.ramp(n.add(n.mul(z, .5), .5), [(0, lin('#aeb7b8')), (.497, lin('#d9d8d0')), (.52, lin('#dcdad2')), (.60, lin('#c3cbcd')), (1., lin('#8fa0a8'))]); s = BL((-.10, h, 1)).normalized(); g = n.n('ShaderNodeVectorMath', {0: d, 1: tuple(s)}, operation='DOT_PRODUCT').outputs['Value']; disc = n.step(g, .99982, .99988); halo = n.m('POWER', n.m('MAXIMUM', g, 0.), 220.); k = n.add(1., n.add(n.mul(disc, 2.6), n.mul(halo, .22))); c = n.mix(n.mul(disc, .7), c, lin('#fff3dc')); n.n('ShaderNodeOutputWorld', {0: n.n('ShaderNodeBackground', {0: c, 1: k}).outputs[0]}); light('SUN', (-10, 13, 50), 1.7, (1, .93, .82), .03)
def flat(size=500, eye=(0, 0), wake=None):
    n = 360; r = np.linspace(-1, 1, n); r = np.sign(r) * abs(r) ** 2.2 * size; x, z = np.meshgrid(r + eye[0], r + eye[1]); y = .022 * np.sin(.9 * x + .5 * z) + .03 * np.sin(.23 * z - .31 * x) + .008 * np.sin(2.3 * x - 1.2 * z)
    if wake: d = wake[0] - x; l = abs(z - wake[1]); y = y + (.050 * np.exp(-((l - .10 - .30 * d) / (.07 + .04 * np.maximum(d, 0))) ** 2) + .02 * np.sin(9 * d) * np.exp(-(l / (.12 + .2 * np.maximum(d, 0))) ** 2)) * np.exp(-np.maximum(d, 0) / 2.2) * smooth(d, -.25, .1)
    i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1].ravel(); return mesh('sea', np.stack([x, y, z], -1).reshape(-1, 3), np.stack([i, i + 1, i + n + 1, i + n], 1), water('#5d7076', 0., True))
SPOON = -90
def crew_on_raft(root, close=True):
    """four people round one spoon; the captain has the honour of holding it"""
    y = .13; F = {}; F['captain'] = Fig('captain', (0, y, .62), 180, root).pose('kneel', 40, fingers=('fish_hold', 0)); F['pip'] = Fig('pip', (.90, y, .02), -118, root).pose('sit', 10); F['oda'] = Fig('oda', (-1.16, y, -.12), 112, root).pose('sit', 5); F['doc'] = Fig('doc', (-.78, y, .98), 150, root).pose('sit', 20); sp = np.array((.0, y + .755, .10)); sr = put('item_spoon', tuple(sp), (SPOON, 0, 0), root, 1.)
    bpy.context.view_layer.update(); W = root.matrix_world; c = F['captain']; c.reach('R', W @ BL((.05, y + .66, .15)), (.8, -1, 0), None); c.reach('L', W @ BL((-.05, y + .59, .15)), (-.8, -1, 0), None)
    for k, f in F.items(): f.look(W @ BL(sp + [0, .05, 0]), *((.15, .3) if k == 'captain' else (.3, .6)))
    F['captain'].face(brow=.2, browa=3, smile=-1.3); F['pip'].face(brow=.8, browa=8, wide=.5, jaw=4, smile=-.6); F['oda'].face(brow=-.5, lids=.25, smile=-.5); F['doc'].face(brow=.4, browa=9, smile=-.5); return F, sp
def s13():
    """Morning. The sea has forgotten everything."""
    morning(); root = empty(); put('raft', par=root); root.matrix_local = mat((0, .14, 0), (1, 24, 0)); crew_on_raft(root); cam = camera(); flat(900); R = np.random.default_rng(6)
    for _ in range(9): put('sea_plank', (R.uniform(-9, 12), -.02, R.uniform(-9, 14)), (0, R.uniform(0, 180), 0))
    aim(cam, (4.5, 2.3, -46), (4.6, 4.3, 0), 75, 0, None); printer(-.05, (20, 700, '#d6d6cf', .75), .25, .75); return None, 0.
def s14():
    """What they saved."""
    morning(.080); root = empty(); put('raft', par=root); F, sp = crew_on_raft(root); cam = camera(); flat(900); light('AREA', (-2, 3, -4), 60, (.95, .97, 1), 3, (0, 1, 0)); aim(cam, (.02, 1.22, -4.15), (0, .98, .2), 64, 0, tuple(sp), 2.2); printer(0., (20, 700, '#d6d6cf', .75), .2, .8); return None, 0.
def s15():
    """Behind them, something that also survived."""
    morning(); root = empty(); put('raft', par=root); root.matrix_local = mat((-1.7, .16, 6.5), (0, 200, 0)); crew_on_raft(root); cam = camera(); flat(900, (.6, -1.5), (1.45, -.4)); f = Fig('shark', (1.05, -1.02, -.4), 98); f.pose('cruise', 10); f.m = [bpy.data.objects.remove(o) for o in f.m if 'torn' in o.name]; aim(cam, (0.05, .34, -6.2), (-.15, .62, 0), 85, 0, (1.05, .3, -.4), 2.8); printer(0., (20, 700, '#d6d6cf', .75), .2, .8); return None, 0.
ALL = {k[1:]: v for k, v in sorted(globals().items()) if k[0] == 's' and k[1:].isdigit()}
if __name__ == '__main__':
    out, k, spp, which = sys.argv[1], float(sys.argv[2]), int(sys.argv[3]), sys.argv[4]; import time
    for s in (ALL if which == 'all' else which.split(',')):
        a = time.time(); open_stock(); at, t = ALL[s](); at and at(t); print('BUILD', s, '%.1f s' % (time.time() - a), flush=True); render(f'{out}/{s}.png', k, spp)
