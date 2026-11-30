import bpy,sys,math,mathutils
from mathutils import Vector
src,out=sys.argv[-2],sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
arm=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'][0]
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='POSE')
P="mixamorig:"
def rot(n,axis,deg):
    b=arm.pose.bones[P+n]; b.rotation_mode='QUATERNION'
    m=(arm.matrix_world.to_3x3()@b.bone.matrix_local.to_3x3()).inverted()
    q=mathutils.Quaternion((m@Vector(axis)).normalized(),math.radians(deg)); b.rotation_quaternion=q@b.rotation_quaternion
rot("LeftArm",(0,1,0),65);rot("RightArm",(0,1,0),-65);rot("LeftForeArm",(1,0,0),-40);rot("RightForeArm",(1,0,0),-40)
rot("LeftUpLeg",(1,0,0),-35);rot("RightUpLeg",(1,0,0),25);rot("LeftLeg",(1,0,0),45);rot("Spine1",(0,0,1),20)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=mesh;mesh.select_set(True)
for m in mesh.modifiers:
    if m.type=='ARMATURE': bpy.ops.object.modifier_apply(modifier=m.name)
mesh.parent=None
for img in list(bpy.data.images): bpy.data.images.remove(img)
bpy.ops.export_scene.gltf(filepath=out,use_selection=True,export_skins=False,export_animations=False)
print("DONE")
