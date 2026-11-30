import bpy, sys, os, math, mathutils, tempfile
from mathutils import Vector, Quaternion
args=sys.argv[sys.argv.index('--')+1:]
src_glb,ual,out_fbx,prev=args
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src_glb)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
mw=mesh.matrix_world.copy(); mesh.parent=None; mesh.matrix_world=mw
for o in list(bpy.context.scene.objects):
    if o.type!='MESH': bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
mesh.name="Shadewing"
for img in list(bpy.data.images):
    if img.size[0]==0: continue
    if img.size[0]>2048: img.scale(2048,2048)
    ext='.png' if img.name.lower().endswith('.png') else '.jpg'
    path=os.path.join(tempfile.gettempdir(),'ks_w_'+os.path.splitext(img.name)[0]+ext)
    img.filepath_raw=path; img.file_format='PNG' if ext=='.png' else 'JPEG'; img.save(); img.filepath=path; img.reload(); img.pack()
P="mixamorig:"
B={}
def L(n,h,t,p=None): B[n]=(Vector(h),Vector(t),p)
L("Hips",(0,-0.16,0.30),(0,-0.16,0.36))
L("Spine",(0,-0.16,0.36),(0,-0.17,0.43),"Hips")
L("Spine1",(0,-0.17,0.43),(0,-0.17,0.51),"Spine")
L("Spine2",(0,-0.17,0.51),(0,-0.17,0.60),"Spine1")
L("Neck",(0,-0.17,0.62),(0,-0.20,0.74),"Spine2")
L("Head",(0,-0.20,0.74),(0,-0.28,0.86),"Neck")
for side,s in (("Left",1),("Right",-1)):
    L(side+"Shoulder",(0.03*s,-0.16,0.60),(0.11*s,-0.16,0.61),"Spine2")
    L(side+"Arm",(0.11*s,-0.16,0.61),(0.18*s,-0.17,0.50),side+"Shoulder")
    L(side+"ForeArm",(0.18*s,-0.17,0.50),(0.22*s,-0.18,0.42),side+"Arm")
    L(side+"Hand",(0.22*s,-0.18,0.42),(0.24*s,-0.19,0.36),side+"ForeArm")
    L(side+"UpLeg",(0.09*s,-0.15,0.30),(0.10*s,-0.12,0.16),"Hips")
    L(side+"Leg",(0.10*s,-0.12,0.16),(0.10*s,-0.17,0.06),side+"UpLeg")
    L(side+"Foot",(0.10*s,-0.17,0.06),(0.10*s,-0.22,0.02),side+"Leg")
    L(side+"ToeBase",(0.10*s,-0.22,0.02),(0.10*s,-0.27,0.01),side+"Foot")
    L("Wing"+side+"1",(0.10*s,-0.12,0.64),(0.36*s,-0.11,0.79),"Spine2")
    L("Wing"+side+"2",(0.36*s,-0.11,0.79),(0.50*s,-0.10,0.42),"Wing"+side+"1")
L("Tail1",(0,-0.10,0.30),(0,0.05,0.22),"Hips")
L("Tail2",(0,0.05,0.22),(0,0.18,0.17),"Tail1")
L("Tail3",(0,0.18,0.17),(0,0.30,0.17),"Tail2")
L("Tail4",(0,0.30,0.17),(0,0.35,0.23),"Tail3")
ad=bpy.data.armatures.new("ShadewingRig"); arm=bpy.data.objects.new("ShadewingRig",ad); bpy.context.scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT')
eb={}
for n,(h,t,p) in B.items(): b=ad.edit_bones.new(P+n); b.head=h; b.tail=t; eb[n]=b
for n,(h,t,p) in B.items():
    if p: eb[n].parent=eb[p]
bpy.ops.object.mode_set(mode='OBJECT')
def segd(p,a,b):
    ab=b-a; t=max(0,min(1,(p-a).dot(ab)/max(1e-9,ab.length_squared))); return (p-(a+ab*t)).length
G={n:mesh.vertex_groups.new(name=P+n) for n in B}
for v in mesh.data.vertices:
    p=v.co; side="Left" if p.x>0 else "Right"
    if p.z>0.74 and abs(p.x)<0.2: cand=["Head","Neck"]
    elif p.y>-0.08 and p.z<0.34: cand=["Hips","Tail1","Tail2","Tail3","Tail4"]
    elif p.z<0.28: cand=["Hips",side+"UpLeg",side+"Leg",side+"Foot",side+"ToeBase"]
    elif (abs(p.x)>0.28 and p.z>0.3) or (p.z>0.62 and abs(p.x)>0.12): cand=["Wing"+side+"1","Wing"+side+"2","Spine2"]   # kanat zarı: sadece kanat
    elif abs(p.x)>0.13 and p.z>0.3: cand=[side+"Arm",side+"ForeArm",side+"Hand",side+"Shoulder","Spine2"]
    else: cand=["Hips","Spine","Spine1","Spine2","Neck",side+"Shoulder"]
    ws=sorted(((1.0/(segd(p,B[n][0],B[n][1])**4+1e-8),n) for n in cand),reverse=True)[:2]
    tot=sum(w for w,_ in ws)
    for w,n in ws: G[n].add([v.index],w/tot,'REPLACE')
mod=mesh.modifiers.new("Armature",'ARMATURE'); mod.object=arm; mesh.parent=arm
# ---------- Animasyon aktarımı (A-poz düzeltmeli)
before=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=ual)
src=[o for o in bpy.data.objects if o not in before and o.type=='ARMATURE'][0]; junk=[o for o in bpy.data.objects if o not in before]
MAP={"Hips":"DEF-hips","Spine":"DEF-spine.001","Spine1":"DEF-spine.002","Spine2":"DEF-spine.003","Neck":"DEF-neck","Head":"DEF-head"}
for side,sx in (("Left","L"),("Right","R")):
    MAP.update({side+"Shoulder":"DEF-shoulder."+sx,side+"Arm":"DEF-upper_arm."+sx,side+"ForeArm":"DEF-forearm."+sx,side+"Hand":"DEF-hand."+sx,
                side+"UpLeg":"DEF-thigh."+sx,side+"Leg":"DEF-shin."+sx,side+"Foot":"DEF-foot."+sx,side+"ToeBase":"DEF-toe."+sx})
SW=src.matrix_world.to_quaternion().to_matrix()
order=[]
def walk(b):
    order.append(b); [walk(c) for c in b.children]
for b in arm.data.bones:
    if b.parent is None: walk(b)
ALIGN={}
for tb in order:
    n=tb.name[len(P):]
    if n in MAP:
        sb=src.data.bones[MAP[n]]
        sd=(SW@(sb.tail_local-sb.head_local)).normalized(); td=(tb.tail_local-tb.head_local).normalized()
        ALIGN[n]=td.rotation_difference(sd).to_matrix()   # hedef rest yönünü kaynağın rest yönüne çevir
ratio=B["Hips"][0].z/(src.matrix_world@src.data.bones["DEF-hips"].head_local).z
arm.animation_data_create()
for b in arm.pose.bones: b.rotation_mode='QUATERNION'
def retarget(name,sa,speed=1.0,in_place=True,flap=1.0):
    src.animation_data_create(); src.animation_data.action=bpy.data.actions[sa]
    act=bpy.data.actions.new(name); arm.animation_data.action=act
    f0,f1=bpy.data.actions[sa].frame_range; f=f0; tf=1
    rest_h=src.matrix_world@src.data.bones["DEF-hips"].head_local
    while f<=f1+0.001:
        bpy.context.scene.frame_set(int(f),subframe=f-int(f))
        des={}
        for tb in order:
            n=tb.name[len(P):]; Rt=tb.matrix_local.to_3x3()
            if n in MAP:
                sb=src.data.bones[MAP[n]]
                delta=(SW@src.pose.bones[MAP[n]].matrix.to_3x3())@(SW@sb.matrix_local.to_3x3()).inverted()
                D=delta@ALIGN[n]@Rt
            elif tb.parent: D=des[tb.parent.name]@tb.parent.matrix_local.to_3x3().inverted()@Rt
            else: D=Rt
            # Kanat çırpma ve kuyruk sallama (ek hareket)
            ph=tf*0.35
            if n.startswith("Wing"):
                sgn=1 if "Left" in n else -1
                amp=(18 if n.endswith("1") else 12)*flap
                D=Quaternion((0,1,0),math.radians(sgn*amp*math.sin(ph))).to_matrix()@D
            if n.startswith("Tail"):
                k=int(n[-1])
                D=Quaternion((0,0,1),math.radians(6*k*math.sin(ph*0.6-k*0.7))).to_matrix()@D
            des[tb.name]=D
            if tb.parent:
                rr=tb.parent.matrix_local.to_3x3().inverted()@Rt
                basis=rr.inverted()@des[tb.parent.name].inverted()@D
            else: basis=Rt.inverted()@D
            pb=arm.pose.bones[tb.name]; pb.rotation_quaternion=basis.to_quaternion(); pb.keyframe_insert("rotation_quaternion",frame=tf)
        dp=(src.matrix_world@src.pose.bones["DEF-hips"].head-rest_h)*ratio
        if in_place: dp.x=0; dp.y=0
        hb=arm.data.bones[P+"Hips"]; arm.pose.bones[P+"Hips"].location=hb.matrix_local.to_3x3().inverted()@dp
        arm.pose.bones[P+"Hips"].keyframe_insert("location",frame=tf)
        tf+=1; f+=speed
    act.use_fake_user=True
    tr=arm.animation_data.nla_tracks.new(); tr.name=name; tr.strips.new(name,1,act); tr.mute=True
    print("RETARGET",name,tf-1)
retarget("Idle","Idle_Loop_Rig",flap=0.35)
retarget("Run","Walk_Loop_Rig",flap=0.45)
retarget("Attack","Punch_Cross_Rig",speed=0.9,flap=0.4)
retarget("Cast","Spell_Simple_Shoot_Rig",flap=0.5)
retarget("Hit","Hit_Head_Rig")
retarget("Death","Death01_Rig",in_place=False,flap=0.3)
arm.animation_data.action=None
def bake(an,fr,out):
    arm.animation_data.action=bpy.data.actions[an]; bpy.context.scene.frame_set(fr)
    bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
    bpy.ops.object.duplicate(); d=bpy.context.active_object
    bpy.ops.object.modifier_apply(modifier="Armature"); m2=d.matrix_world.copy(); d.parent=None; d.matrix_world=m2
    bpy.ops.object.select_all(action='DESELECT'); d.select_set(True)
    bpy.ops.export_scene.gltf(filepath=out,use_selection=True,export_skins=False,export_animations=False)
    bpy.data.objects.remove(d)
for an,fr in (("Idle",1),("Run",8),("Attack",12),("Cast",6)): bake(an,fr,prev+"_"+an+".glb")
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
