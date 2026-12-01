# Tripo prop önizlemesi: GLB'yi yükler, dokusunu (Models/Tex/{Ad}_Base.jpg) uygular, 3/4 açıdan render alır.
# blender -b --python Tools/blender/preview_prop.py -- <prop.glb> <Base.jpg veya -> <çıktı.png>
import bpy, sys, math, mathutils
a = sys.argv[sys.argv.index("--") + 1:]
glb, tex, out = a[0], a[1], a[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
if tex != "-":
    img = bpy.data.images.load(tex)
    mat = bpy.data.materials.new("m"); mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    t = mat.node_tree.nodes.new("ShaderNodeTexImage"); t.image = img
    mat.node_tree.links.new(t.outputs[0], bsdf.inputs[0])
    for o in objs:
        o.data.materials.clear(); o.data.materials.append(mat)
mn = mathutils.Vector((1e9,)*3); mx = mathutils.Vector((-1e9,)*3)
for o in objs:
    for c in o.bound_box:
        w = o.matrix_world @ mathutils.Vector(c)
        mn = mathutils.Vector(map(min, mn, w)); mx = mathutils.Vector(map(max, mx, w))
ctr = (mn + mx) / 2; size = (mx - mn).length
print("SIZE", tuple(round(v, 3) for v in (mx - mn)))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.scene.collection.objects.link(cam)
cam.location = ctr + mathutils.Vector((size * 0.9, -size * 0.9, size * 0.8))
cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
bpy.context.scene.camera = cam
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN')); sun.data.energy = 4
sun.rotation_euler = (math.radians(50), 0, math.radians(30)); bpy.context.scene.collection.objects.link(sun)
w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
s = bpy.context.scene; s.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
s.render.resolution_x = 800; s.render.resolution_y = 600; s.render.filepath = out
bpy.ops.render.render(write_still=True)
