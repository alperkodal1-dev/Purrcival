# Meshy/Tripo GLB → Mixamo'ya yüklenecek FBX (doku gömülü, Z yukarı, ayaklar yerde, önü -Y) + oyunun okuyacağı Base dokusu (jpg).
# blender -b --python Tools/blender/glb_for_rig.py -- <model.glb> <çıktı.fbx> <Tex/Ad_Base.jpg> [y_dönüş_derece]
import bpy, sys, math, os
a = sys.argv[sys.argv.index("--") + 1:]
glb, out, tex = a[0], a[1], a[2]
yaw = float(a[3]) if len(a) > 3 else 0.0
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in meshes:
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o)
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1: bpy.ops.object.join()
m = bpy.context.active_object
m.rotation_euler[2] += math.radians(yaw)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
vs = [m.matrix_world @ v.co for v in m.data.vertices]
minz = min(v.z for v in vs); h = max(v.z for v in vs) - minz
cx = (min(v.x for v in vs) + max(v.x for v in vs)) / 2; cy = (min(v.y for v in vs) + max(v.y for v in vs)) / 2
s = 1.8 / h   # Mixamo insan boyu civarı
for v in m.data.vertices: v.co = ((v.co.x - cx) * s, (v.co.y - cy) * s, (v.co.z - minz) * s)
# Base dokusu: ilk malzemenin Base Color görüntüsü
img = None
for mat in m.data.materials:
    if mat and mat.use_nodes:
        for n in mat.node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED' and n.inputs['Base Color'].is_linked:
                img = n.inputs['Base Color'].links[0].from_node.image; break
    if img: break
if img:
    img.filepath_raw = tex; img.file_format = 'JPEG'; img.save()
    img.filepath = tex; img.reload(); img.pack()
print("IMG", img.name if img else None, "H", h, "verts", len(m.data.vertices))
# Tek malzeme, sadece Base dokusu (normal/roughness gömülmesin: Mixamo yükleme sınırı)
mat = bpy.data.materials.new("Body"); mat.use_nodes = True
if img:
    t = mat.node_tree.nodes.new("ShaderNodeTexImage"); t.image = img
    mat.node_tree.links.new(t.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs[0])
m.data.materials.clear(); m.data.materials.append(mat)
for im in list(bpy.data.images):
    if im != img: bpy.data.images.remove(im)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, path_mode='COPY', embed_textures=True,
    axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE')
print("DONE")
