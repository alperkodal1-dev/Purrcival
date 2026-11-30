# Genel karakter hazırlayıcı: Mixamo iskeletli Tripo GLB + Quaternius UAL animasyonları → Unity FBX
import bpy, sys, os, math, mathutils, tempfile
from mathutils import Vector, Matrix
args=sys.argv[sys.argv.index('--')+1:]
src_glb,ual,out_fbx,prev_prefix=args[:4]
anims=args[4].split(',')   # ör: Idle=Sword_Idle_Rig,Run=Walk_Loop_Rig
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src_glb)
arm=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'][0]
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
# Hiyerarşiyi düzleştir: ara boş objeleri kaldır, dönüş/ölçeği uygula (dünya = iskelet uzayı)
for o in (arm,mesh):
    mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
for o in list(bpy.context.scene.objects):
    if o.type=='EMPTY': bpy.data.objects.remove(o)
bpy.ops.object.select_all(action='DESELECT')
for o in (mesh,arm):
    bpy.context.view_layer.objects.active=o; o.select_set(True)
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    o.select_set(False)
mw=mesh.matrix_world.copy(); mesh.parent=arm; mesh.matrix_world=mw
print("ARMT",arm.matrix_world.to_euler(),arm.matrix_world.to_scale(),"bones z",max((b.head_local.z for b in arm.data.bones)))
# Dokular: 2K + paketle
for img in list(bpy.data.images):
    if img.size[0]==0: continue
    if img.size[0]>2048: img.scale(2048,2048)
    ext='.png' if img.name.lower().endswith('.png') else '.jpg'
    path=os.path.join(tempfile.gettempdir(),'ks_'+os.path.splitext(img.name)[0]+ext)
    img.filepath_raw=path; img.file_format='PNG' if ext=='.png' else 'JPEG'
    img.save(); img.filepath=path; img.reload(); img.pack()
# Kaynak animasyonlar
before=set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=ual)
src=[o for o in bpy.data.objects if o not in before and o.type=='ARMATURE'][0]
junk=[o for o in bpy.data.objects if o not in before]
P="mixamorig:"
MAP={"Hips":"DEF-hips","Spine":"DEF-spine.001","Spine1":"DEF-spine.002","Spine2":"DEF-spine.003","Neck":"DEF-neck","Head":"DEF-head"}
for side,sx in (("Left","L"),("Right","R")):
    MAP.update({side+"Shoulder":"DEF-shoulder."+sx,side+"Arm":"DEF-upper_arm."+sx,side+"ForeArm":"DEF-forearm."+sx,side+"Hand":"DEF-hand."+sx,
                side+"UpLeg":"DEF-thigh."+sx,side+"Leg":"DEF-shin."+sx,side+"Foot":"DEF-foot."+sx,side+"ToeBase":"DEF-toe."+sx})
def rotm(o): return o.matrix_world.to_quaternion().to_matrix()
TW,SW=rotm(arm),rotm(src)
order=[]
def walk(b):
    order.append(b)
    for c in b.children: walk(c)
for b in arm.data.bones:
    if b.parent is None: walk(b)
tgt_hips=arm.pose.bones[P+"Hips"]
tgt_h=(arm.matrix_world@arm.data.bones[P+"Hips"].head_local).z
src_h=(src.matrix_world@src.data.bones["DEF-hips"].head_local).z
ratio=tgt_h/src_h
print("HEIGHTS",tgt_h,src_h)
arm.animation_data_create()
for b in arm.pose.bones: b.rotation_mode='QUATERNION'
def retarget(name,sa_name,in_place=True,speed=1.0):
    sa=bpy.data.actions[sa_name]
    src.animation_data_create(); src.animation_data.action=sa
    act=bpy.data.actions.new(name); arm.animation_data.action=act
    f0,f1=sa.frame_range; f=f0; tf=1
    rest_hips_w=src.matrix_world@src.data.bones["DEF-hips"].head_local
    while f<=f1+0.001:
        bpy.context.scene.frame_set(int(f),subframe=f-int(f))
        desired={}
        for tb in order:
            n=tb.name[len(P):] if tb.name.startswith(P) else tb.name
            Rt_rest=TW@tb.matrix_local.to_3x3()
            if n in MAP:
                sb=src.data.bones[MAP[n]]
                Rs=SW@src.pose.bones[MAP[n]].matrix.to_3x3(); Rs_rest=SW@sb.matrix_local.to_3x3()
                D=(Rs@Rs_rest.inverted())@Rt_rest
            elif tb.parent:
                D=desired[tb.parent.name]@(TW@tb.parent.matrix_local.to_3x3()).inverted()@Rt_rest
            else: D=Rt_rest
            desired[tb.name]=D
            if tb.parent:
                Rp_rest=TW@tb.parent.matrix_local.to_3x3()
                basis=(Rp_rest.inverted()@Rt_rest).inverted()@desired[tb.parent.name].inverted()@D
            else:
                basis=Rt_rest.inverted()@D
            pb=arm.pose.bones[tb.name]; pb.rotation_quaternion=basis.to_quaternion(); pb.keyframe_insert("rotation_quaternion",frame=tf)
        dpw=(src.matrix_world@src.pose.bones["DEF-hips"].head-rest_hips_w)*ratio
        if in_place: dpw.x=0; dpw.y=0
        hb=arm.data.bones[P+"Hips"]
        loc=(TW@hb.matrix_local.to_3x3()).inverted()@dpw
        s=arm.matrix_world.to_scale()[0]
        tgt_hips.location=loc/s; tgt_hips.keyframe_insert("location",frame=tf)
        tf+=1; f+=speed
    act.use_fake_user=True
    tr=arm.animation_data.nla_tracks.new(); tr.name=name; tr.strips.new(name,1,act); tr.mute=True
    print("RETARGET",name,tf-1)
for spec in anims:
    name,rest=spec.split('=')
    parts=rest.split(':'); sa=parts[0]; sp=float(parts[1]) if len(parts)>1 else 1.0
    retarget(name,sa,in_place=(name!="Death"),speed=sp)
arm.animation_data.action=None
for b in arm.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
# Önizleme pozları
def bake(an,frame,out):
    arm.animation_data.action=bpy.data.actions[an]; bpy.context.scene.frame_set(frame)
    bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
    bpy.ops.object.duplicate(); d=bpy.context.active_object
    for m in list(d.modifiers):
        if m.type=='ARMATURE': bpy.ops.object.modifier_apply(modifier=m.name)
    mw=d.matrix_world.copy(); d.parent=None; d.matrix_world=mw
    bpy.ops.object.select_all(action='DESELECT'); d.select_set(True)
    bpy.ops.export_scene.gltf(filepath=out,use_selection=True,export_skins=False,export_animations=False)
    bpy.data.objects.remove(d)
for an,fr in (("Idle",1),("Run",6),("Attack",12),("Cast",6)):
    if an in bpy.data.actions: bake(an,fr,prev_prefix+"_"+an+".glb")
arm.animation_data.action=None
for b in arm.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
for o in junk: bpy.data.objects.remove(o,do_unlink=True)
for a in list(bpy.data.actions):
    if a.name.endswith("_Rig"): bpy.data.actions.remove(a)
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); mesh.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx,use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0,
    path_mode='COPY',embed_textures=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    primary_bone_axis='Y',secondary_bone_axis='X',mesh_smooth_type='FACE')
print("DONE")
