# İskeletli karakter FBX → iskeletsiz, dokusu gömülü FBX (bağ pozunda): Mixamo / AccuRIG ile yeniden rig için.
# blender -b --python Tools/blender/export_for_rig.py -- <karakter.fbx> <Base.jpg> <çıktı.fbx>
import bpy, sys
a = sys.argv[sys.argv.index("--") + 1:]
fbx, tex, out = a[0], a[1], a[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
arms = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
for arm in arms:
    if arm.animation_data: arm.animation_data.action = None
    for pb in arm.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
img = bpy.data.images.load(tex); img.pack()
mat = bpy.data.materials.new("Body"); mat.use_nodes = True
nt = mat.node_tree; t = nt.nodes.new("ShaderNodeTexImage"); t.image = img
nt.links.new(t.outputs[0], nt.nodes["Principled BSDF"].inputs[0])
for m in meshes:
    bpy.context.view_layer.objects.active = m
    for mod in list(m.modifiers):
        if mod.type == 'ARMATURE': bpy.ops.object.modifier_apply(modifier=mod.name)
    mw = m.matrix_world.copy(); m.parent = None; m.matrix_world = mw
    m.data.materials.clear(); m.data.materials.append(mat)
    m.vertex_groups.clear()
for arm in arms: bpy.data.objects.remove(arm)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
bpy.ops.export_scene.fbx(filepath=out, object_types={'MESH'}, path_mode='COPY', embed_textures=True,
                         bake_anim=False, axis_forward='-Z', axis_up='Y')
print("EXPORTED", out, sum(len(m.data.polygons) for m in meshes))
