# Yatık/çapraz gelen kılıç modelini dikleştirir: ana ekseni bulur (en uzak iki nokta), ince ucu (ağız ucu) aşağı,
# kabzayı yukarı çevirir (Tripo kılıç düzeni: modelTipDown). blender -b --python upright_blade.py -- <girdi.glb> <çıktı.glb>
import bpy, sys
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in ms:
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o)
bpy.ops.object.select_all(action='DESELECT')
for o in ms: o.select_set(True)
bpy.context.view_layer.objects.active = ms[0]
if len(ms) > 1: bpy.ops.object.join()
m = bpy.context.active_object
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
P = [v.co.copy() for v in m.data.vertices]
c = sum(P, Vector()) / len(P)
e1 = max(P, key=lambda p: (p - c).length)          # bir uç
e2 = max(P, key=lambda p: (p - e1).length)         # öbür uç
ax = (e2 - e1).normalized(); L = (e2 - e1).length
def width(end, sgn):
    pts = [p for p in P if (p - end).dot(ax) * sgn < L * 0.12 and (p - end).dot(ax) * sgn >= 0]
    if not pts: return 0
    mid = sum(pts, Vector()) / len(pts)
    return max((p - mid - ax * (p - mid).dot(ax)).length for p in pts)
w1, w2 = width(e1, 1), width(e2, -1)
tip, hilt = (e1, e2) if w1 < w2 else (e2, e1)
print("UC genislik", round(w1, 3), round(w2, 3))
up = (hilt - tip).normalized()
q = up.rotation_difference(Vector((0, 0, 1)))       # kabza yukarı (Blender Z)
m.data.transform(q.to_matrix().to_4x4())
P = [v.co for v in m.data.vertices]
zmin = min(p.z for p in P)
cx = sum(p.x for p in P) / len(P); cy = sum(p.y for p in P) / len(P)
for v in m.data.vertices: v.co -= Vector((cx, cy, zmin))
bpy.ops.export_scene.gltf(filepath=a[1], export_format='GLB')
print("OK")
