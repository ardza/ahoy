"""keepold.py old.fbx new.fbx out.fbx [bone,bone..] : new.fbx, with every clip old.fbx has already taken over from it, number for number.
The cloth in some clips (the coat in ride and slide) comes out differently on another kind of processor, so building again changes clips nobody touched.
Bones named at the end keep what new.fbx has (used once, for the captain's right eyelids)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import bpy
import io_scene_fbx.parse_fbx as pf, io_scene_fbx.encode_bin as eb, io_scene_fbx.data_types as dt
nm = lambda e: e.props[1].split(b'\x00')[0].decode()
def curves(root):
    """(clip, bone, property, axis) -> curve, and (clip, bone, property) -> its node"""
    top = {e.id: e for e in root.elems}; ob = {e.props[0]: e for e in top[b'Objects'].elems}; up = {}; 
    for c in top[b'Connections'].elems: up.setdefault(c.props[1], []).append((c.props[2], c.props[3].decode() if len(c.props) > 3 else ''))
    def clip(l): return next(nm(ob[s]) for s, _ in up[l] if s in ob and ob[s].id == b'AnimationStack')
    cu, no = {}, {}
    for i, e in ob.items():
        if e.id != b'AnimationCurveNode': continue
        l = next(p for p, _ in up[i] if p in ob and ob[p].id == b'AnimationLayer'); m, pr = next((p, q) for p, q in up[i] if q); no[clip(l), nm(ob[m]), pr] = e; e_key = i
        for j, r in ((j, r) for j, r in kids(up).get(i, []) if j in ob and ob[j].id == b'AnimationCurve'): cu[clip(l), nm(ob[m]), pr, r] = ob[j]
    return cu, no
_k = {}
def kids(up):
    if id(up) not in _k:
        d = _k[id(up)] = {}
        for c, ps in up.items():
            for p, r in ps: d.setdefault(p, []).append((c, r))
    return _k[id(up)]
ADD = {dt.BOOL: 'bool', dt.INT16: 'int16', dt.INT32: 'int32', dt.INT64: 'int64', dt.FLOAT32: 'float32', dt.FLOAT64: 'float64', dt.BYTES: 'bytes', dt.STRING: 'string', dt.INT32_ARRAY: 'int32_array', dt.INT64_ARRAY: 'int64_array', dt.FLOAT32_ARRAY: 'float32_array', dt.FLOAT64_ARRAY: 'float64_array', dt.BOOL_ARRAY: 'bool_array', dt.BYTE_ARRAY: 'byte_array'}
if hasattr(dt, 'INT8'): ADD[dt.INT8] = 'int8'
if hasattr(dt, 'CHAR'): ADD[dt.CHAR] = 'char'
def enc(e):
    o = eb.FBXElem(e.id)
    for v, t in zip(e.props, e.props_type): getattr(o, 'add_' + ADD[t])(v)
    o.elems = [enc(c) for c in e.elems]; return o
old, new, out = sys.argv[1:4]; free = set(','.join(sys.argv[4:]).split(',')) - {''}; a, _ = pf.parse(old); b, ver = pf.parse(new); ca, na = curves(a); cb, nb = curves(b)
miss = [k for k in ca if k not in cb]; assert not miss, ('curves the new file lacks', miss[:5]); changed = set(); ca, na = ({k: e for k, e in d.items() if k[1] not in free} for d in (ca, na))
for k, e in ca.items():
    for x, y in zip(e.elems, cb[k].elems):
        if x.id == b'KeyValueFloat' and list(x.props[0]) != list(y.props[0]): changed.add(k[0])
    cb[k].elems[:] = e.elems
for k, e in na.items(): nb[k].elems[:] = e.elems
eb.write(out, enc(b), ver); c, _ = pf.parse(out); cc, _ = curves(c); same = all([[list(p) if hasattr(p, '__len__') and not isinstance(p, bytes) else p for p in q.props] for q in e.elems] == [[list(p) if hasattr(p, '__len__') and not isinstance(p, bytes) else p for p in q.props] for q in cc[k].elems] for k, e in ca.items())
print('clips taken over', len({k[0] for k in ca}), 'curves', len(ca), '; would have changed:', sorted(changed)); print('clips in the file', len({k[0] for k in cc}), '; old curves identical when read back:', same)
