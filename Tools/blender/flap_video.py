# Kanat çırpma önizleme videosu: oyundaki WingSpread çırpışının aynısı (ön eksen etrafında kaldırma, uç kemiği geriden gelir)
# blender -b --python Tools/blender/flap_video.py -- <ejder.fbx> <Base.jpg> <klip> <kare_klasörü>
import bpy, sys, math
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index("--") + 1:]
fbx, tex, clip, outdir = a[0], a[1], a[2], a[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
act = [x for x in bpy.data.actions if x.name.split("|")[-1] == clip]
arm.animation_data_create(); arm.animation_data.action = act[0] if act else None
img = bpy.data.images.load(tex)
mat = bpy.data.materials.new("T"); mat.use_nodes = True
t = mat.node_tree.nodes.new("ShaderNodeTexImage"); t.image = img
mat.node_tree.links.new(t.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs[0])
for m in ms: m.data.materials.clear(); m.data.materials.append(mat)
P = "mixamorig:"
sc = bpy.context.scene
sc.render.resolution_x = 960; sc.render.resolution_y = 600
eng = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in eng else 'BLENDER_EEVEE'
w = bpy.data.worlds.new("w"); w.color = (0.12, 0.11, 0.16); sc.world = w
bpy.ops.object.light_add(type='SUN', location=(2, 3, 4)); bpy.context.active_object.data.energy = 3.5
bpy.ops.object.light_add(type='SUN', location=(-3, -2, 2)); bpy.context.active_object.data.energy = 1.5
ainv = arm.matrix_world.to_3x3().inverted(); fwd_a = (ainv @ Vector((0, 1, 0))).normalized()
up_a = (ainv @ Vector((0, 0, 1))).normalized()
sc.frame_set(1); bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()
pts = [o.matrix_world @ v.co for o in ms for v in o.evaluated_get(dg).to_mesh().vertices]
c = sum(pts, Vector()) / len(pts); H = max(p.z for p in pts) - min(p.z for p in pts)
cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = H * 1.9
co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
co.location = c + Vector((H * 0.9, H * 1.6, H * 0.7)); co.rotation_euler = (c - co.location).to_track_quat('-Z', 'Y').to_euler()   # arkadan-çapraz
beat = 18   # kare/çırpış (30 fps'de 0.6 sn)
N = beat * 4
for f in range(N):
    sc.frame_set(1 + f % max(1, int(act[0].frame_range[1]) if act else 1))
    for pb in arm.pose.bones:
        if "Wing" in pb.name: pb.matrix_basis.identity()
    bpy.context.view_layer.update()
    ph = f / beat * 2 * math.pi
    stroke = math.sin(ph); lag = math.sin(ph - 0.9)
    lift = 40 + 45 * stroke; tip = 18 + 26 * lag; sweep = -24 + 14 * math.cos(ph)
    for side, sg in (("Left", -1), ("Right", 1)):
        for n, ang, swp in (("1", lift, sweep), ("2", tip, 0)):
            pb = arm.pose.bones.get(P + "Wing" + side + n)
            if pb is None: continue
            bpy.context.view_layer.update()
            M = pb.matrix.copy(); h = M.to_translation()
            R = Matrix.Translation(h) @ Matrix.Rotation(math.radians(ang * sg), 4, fwd_a) @ Matrix.Rotation(math.radians(swp * sg), 4, up_a) @ Matrix.Translation(-h)
            pb.matrix = R @ M
    bpy.context.view_layer.update()
    sc.render.filepath = "%s/f_%03d.png" % (outdir, f); bpy.ops.render.render(write_still=True)
print("DONE", N)
