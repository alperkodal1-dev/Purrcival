# FBX karakterin bir klibinden kare render'ı: blender -b --python preview_anim.py -- <fbx> <Klip> <kare> <çıktı.png>
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=a[0])
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
act = [x for x in bpy.data.actions if x.name.split("|")[-1] == a[1]]
if act: arm.animation_data_create(); arm.animation_data.action = act[0]
bpy.context.scene.frame_set(int(a[2]))
ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
pts = [o.matrix_world @ v.co for o in ms for v in o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh().vertices]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
c = (lo + hi) / 2; s = max(hi - lo)
sc = bpy.context.scene; sc.render.resolution_x = 500; sc.render.resolution_y = 500
w = bpy.data.worlds.new("w"); w.color = (0.2, 0.2, 0.22); sc.world = w
bpy.ops.object.light_add(type='SUN', location=(2, -3, 4)); bpy.context.active_object.data.energy = 4
cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = s * 1.15
co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
co.location = c + Vector((s * 1.4, -s * 2.2, s * 0.3)); d = c - co.location
co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
sc.render.filepath = a[3]; bpy.ops.render.render(write_still=True)
