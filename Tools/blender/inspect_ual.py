import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[-1])
arms=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
a=arms[0];print("ARM",a.name,a.matrix_world.to_euler(),a.scale)
for n in ["DEF-hips","DEF-spine.003","DEF-head","DEF-upper_arm.L","DEF-forearm.L","DEF-thigh.L","DEF-foot.L"]:
    b=a.data.bones[n];print("REST",n,tuple(round(x,3) for x in (a.matrix_world@b.head_local)),tuple(round(x,3) for x in (a.matrix_world@b.tail_local)))
act=bpy.data.actions.get("A_TPose");a.animation_data.action=act;bpy.context.scene.frame_set(0)
for n in ["DEF-upper_arm.L","DEF-forearm.L"]:
    pb=a.pose.bones[n];print("TPOSE",n,tuple(round(x,3) for x in (a.matrix_world@pb.head)),tuple(round(x,3) for x in (a.matrix_world@pb.tail)))
act=bpy.data.actions.get("Idle_Loop");a.animation_data.action=act;bpy.context.scene.frame_set(1)
pb=a.pose.bones["DEF-upper_arm.L"];print("IDLE",tuple(round(x,3) for x in (a.matrix_world@pb.tail)))
print("ACTIONS",[(x.name,tuple(x.frame_range)) for x in bpy.data.actions][:50])
