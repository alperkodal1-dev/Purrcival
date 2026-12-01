# Modeli normalize eder (boy 1, x/y merkezde, taban z=0, tek mesh) ve kemik yerleştirmek için
# önden (-Y'den) ve yandan (+X'ten) 0.1 ızgaralı ortografik görüntü alır.
# blender -b --python Tools/blender/normalize_view.py -- <girdi.glb> <çıktı.glb> <görüntü_öneki> [yaw_derece]
import bpy, sys, math
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index("--") + 1:]
src, dst, pre = a[0], a[1], a[2]
yaw = float(a[3]) if len(a) > 3 else 0.0
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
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
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
if yaw: m.data.transform(Matrix.Rotation(math.radians(yaw), 4, 'Z'))
vs = [v.co for v in m.data.vertices]
mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
s = 1.0 / (mx.z - mn.z)
m.data.transform(Matrix.Translation(Vector((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z))))
m.data.transform(Matrix.Scale(s, 4))
vs = [v.co for v in m.data.vertices]
print("BB x", round(min(v.x for v in vs), 3), round(max(v.x for v in vs), 3), "y", round(min(v.y for v in vs), 3), round(max(v.y for v in vs), 3), "TRIS", len(m.data.polygons))
# Kafa nerede: en üst %8'in y ortalaması (ön yön işareti)
top = [v for v in vs if v.z > 0.92]
print("HEAD y", round(sum(v.y for v in top) / len(top), 3), "x", round(sum(v.x for v in top) / len(top), 3))
bpy.ops.export_scene.gltf(filepath=dst, export_format='GLB')
# Görüntü: düz renkli malzeme + ızgara çizgileri
mat = bpy.data.materials.new("g"); mat.use_nodes = True
mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.75, 0.7, 0.65, 1)
m.data.materials.clear(); m.data.materials.append(mat)
lm = bpy.data.materials.new("l"); lm.use_nodes = True
lm.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (1, 0, 0, 1)
lm.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 5
def line(p, q, w=0.003):
    d = q - p; c = (p + q) / 2
    bpy.ops.mesh.primitive_cube_add(size=1, location=c)
    o = bpy.context.active_object; o.scale = (max(abs(d.x), w), max(abs(d.y), w), max(abs(d.z), w)); o.data.materials.append(lm)
for i in range(-4, 15):
    t = i / 10.0
    if 0 <= t <= 1.0001:
        line(Vector((-0.95, -0.95, t)), Vector((0.95, -0.95, t)))      # yatay z çizgileri (önde)
        line(Vector((0.95, -0.95, t)), Vector((0.95, 0.95, t)))         # yan duvarda
    xv = t - 0.5
    line(Vector((xv, -0.95, 0)), Vector((xv, -0.95, 1)))          # x dikeyleri (ön görünüm)
    line(Vector((0.95, xv, 0)), Vector((0.95, xv, 1)))            # y dikeyleri (yan görünüm)
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.resolution_x = sc.render.resolution_y = 900
w = bpy.data.worlds.new("w"); w.color = (0.2, 0.2, 0.22); sc.world = w
bpy.ops.object.light_add(type='SUN', location=(2, -3, 4)); bpy.context.active_object.data.energy = 4
cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = 1.9
co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
for name, loc, rot in (("front", (0, -5, 0.5), (math.radians(90), 0, 0)), ("side", (5, 0, 0.5), (math.radians(90), 0, math.radians(90)))):
    co.location = loc; co.rotation_euler = rot
    sc.render.filepath = pre + "_" + name + ".png"; bpy.ops.render.render(write_still=True)
print("OK")
