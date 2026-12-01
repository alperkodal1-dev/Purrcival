# Kaideli kılıç modelinden kaideyi ayıklar: alt kısımda (frac) eksenden uzak (yarıçap > rad × boy) köşeleri siler.
# blender -b --python Tools/blender/strip_base.py -- <girdi.glb> <çıktı.glb> [frac=0.32] [rad=0.045]
import bpy, bmesh, sys
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]
src, dst = a[0], a[1]
frac = float(a[2]) if len(a) > 2 else 0.32
rad = float(a[3]) if len(a) > 3 else 0.045
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
# glTF içe aktarımında Blender yukarısı Z
zmin = min(p.z for p in pts); zmax = max(p.z for p in pts); H = zmax - zmin
# Kılıç ekseni: üst %40'ın (kabza + ağız) yatay merkezi
top = [p for p in pts if p.z > zmin + H * 0.6]
cx = sum(p.x for p in top) / len(top); cy = sum(p.y for p in top) / len(top)
cut = zmin + H * frac
removed = 0
for o in objs:
    bm = bmesh.new(); bm.from_mesh(o.data)
    kill = [v for v in bm.verts if (o.matrix_world @ v.co).z < cut and
            ((o.matrix_world @ v.co).xy - Vector((cx, cy))).length > rad * H]
    removed += len(kill)
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    # Kesilen yerde kalan kopuk küçük parçalar (kaya kırıntıları): ağızdan uzak ve alçakta olan tek köşeleri de temizle
    loose = [v for v in bm.verts if not v.link_faces]
    bm.verts.index_update()
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.verts.ensure_lookup_table(); bm.verts.index_update()
    # Küçük kopuk adacıklar (kaya kırıntısı): 60 köşeden az bağlı parçaları sil
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=H * 0.0005)
    bm.verts.ensure_lookup_table(); bm.verts.index_update()
    seen = set(); small = []
    for v in list(bm.verts):
        if v.index in seen: continue
        comp = []; stack = [v]
        while stack:
            x = stack.pop()
            if x.index in seen: continue
            seen.add(x.index); comp.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in seen: stack.append(y)
        if len(comp) < 60 and all((o.matrix_world @ x.co).z < cut for x in comp): small.extend(comp)
    if small: bmesh.ops.delete(bm, geom=small, context='VERTS')
    bm.to_mesh(o.data); bm.free()
print("SILINEN", removed, "kesim", round(frac, 2))
bpy.ops.export_scene.gltf(filepath=dst, export_format='GLB')
