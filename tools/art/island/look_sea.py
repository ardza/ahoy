"""A sea for pictures. clear = how far one sees down into it, 0..1"""
import bpy, numpy as np, preview as pv
from paint import N, lin
DECK = .27
def sea(clear):
    n = 300; r = np.linspace(-1, 1, n); r = np.sign(r) * abs(r) ** 1.9 * 160; x, z = np.meshgrid(r, r); y = .05 * np.sin(.9 * x + .5 * z) + .04 * np.sin(1.3 * z - .6 * x + 1) + .02 * np.sin(2.7 * x + 1.9 * z); P = np.stack([x, y, z], -1).reshape(-1, 3); i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1].ravel(); me = bpy.data.meshes.new('sea'); me.from_pydata(pv.to_bl(P).tolist(), [], np.stack([i, i + 1, i + n + 1, i + n], 1).tolist()); me.shade_smooth()
    m = bpy.data.materials.new('sea'); m.use_nodes = True; q = N(m); p = q.n('ShaderNodeNewGeometry').outputs[0]; w = q.noise(p, (.8, .8, .8), 3); b = q.n('ShaderNodeBsdfPrincipled', {'Base Color': q.ramp(w, [(.3, lin('#0c6377')), (.7, lin('#1a93a0'))], True), 'Roughness': .10, 'Alpha': 1 - clear, 'Normal': q.n('ShaderNodeBump', {'Height': q.noise(p, (1.6, 1.6, 1.6), 3), 'Distance': .14}).outputs[0]}); q.n('ShaderNodeOutputMaterial', {0: b.outputs[0]}); me.materials.append(m); bpy.context.scene.collection.objects.link(bpy.data.objects.new('sea', me))
    f = bpy.data.meshes.new('floor'); f.from_pydata([pv.BL(v) for v in ((-160, -7, -160), (160, -7, -160), (160, -7, 160), (-160, -7, 160))], [], [(0, 1, 2, 3)]); e = bpy.data.materials.new('deep'); e.use_nodes = True; e.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = lin('#0f6f80'); f.materials.append(e); bpy.context.scene.collection.objects.link(bpy.data.objects.new('floor', f))
