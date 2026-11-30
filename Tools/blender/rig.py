import bpy, sys, math, mathutils
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
src,out_fbx,test_png=args
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
# Mesh dönüşümünü uygula (pozisyon/rotasyon/ölçek sıfırlansın)
for o in list(bpy.context.scene.objects):
    if o!=mesh and o.type!='MESH': pass
bpy.context.view_layer.objects.active=mesh
mesh.select_set(True)
mw=mesh.matrix_world.copy()
mesh.parent=None; mesh.matrix_world=mw
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for o in list(bpy.context.scene.objects):
    if o.type=='EMPTY': bpy.data.objects.remove(o)
mesh.name="Purrcival"
# Tripo'nun kendi iskeletini sök
for m in list(mesh.modifiers): mesh.modifiers.remove(m)
mesh.vertex_groups.clear()
for o in list(bpy.context.scene.objects):
    if o.type=='ARMATURE': bpy.data.objects.remove(o)
HSCALE=max((v.co.z for v in mesh.data.vertices))
# RECOLOR: dokuları 2K'ya indir, sarı kumaşı koyu altına boya
import numpy as np, colorsys
for img in list(bpy.data.images):
    if img.size[0]==0:
        base=bpy.data.images.get(img.name.rsplit('.',1)[0]) if img.name[-4:-3]=='.' else None
        if base and base!=img and base.size[0]>0: img.user_remap(base); bpy.data.images.remove(img)
        continue
    if img.size[0]>2048: img.scale(2048,2048)
    if 'basecolor' in img.name.lower():
        a=np.array(img.pixels[:],dtype=np.float32).reshape(-1,4)
        r,g,b=a[:,0],a[:,1],a[:,2]
        mx=np.max(a[:,:3],1); mn=np.min(a[:,:3],1); d=mx-mn+1e-6
        h=np.where(mx==r,((g-b)/d)%6,np.where(mx==g,(b-r)/d+2,(r-g)/d+4))/6.0
        sat=d/(mx+1e-6)
        m=(h>0.12)&(h<0.19)&(sat>0.45)&(mx>0.45)
        # Görüntü pikselleri lineer olabilir; oransal karartma yeterli
        lum=(r+g+b)/3
        tgt=np.stack([lum*0.78,lum*0.62,lum*0.38],1)
        a[m,:3]=tgt[m]*0.9
        img.pixels[:]=a.ravel()
        print("RECOLOR",int(m.sum()))
    # Diske yaz + paketle: FBX'e gömülebilsin
    import os, tempfile
    ext='.png' if img.name.lower().endswith('.png') else '.jpg'
    path=os.path.join(tempfile.gettempdir(),'ks_'+img.name.replace('.jpg','').replace('.png','')+ext)
    img.filepath_raw=path; img.file_format='PNG' if ext=='.png' else 'JPEG'
    try:
        img.save(); img.filepath=path; img.reload(); img.pack()
    except Exception as e: print('pack skip',img.name,e)
print("HSCALE",HSCALE)

P="mixamorig:"
B={}
def L(name,h,t,parent=None): B[name]=(Vector(h)*HSCALE,Vector(t)*HSCALE,parent)
L("Hips",(0,-0.02,0.24),(0,-0.02,0.30))
L("Spine",(0,-0.02,0.30),(0,-0.03,0.37),"Hips")
L("Spine1",(0,-0.03,0.37),(0,-0.04,0.44),"Spine")
L("Spine2",(0,-0.04,0.44),(0,-0.05,0.52),"Spine1")
L("Neck",(0,-0.05,0.52),(0,-0.06,0.60),"Spine2")
L("Head",(0,-0.06,0.60),(0,-0.07,0.82),"Neck")
L("HeadTop_End",(0,-0.07,0.82),(0,-0.07,1.0),"Head")
for side,s in (("Left",1),("Right",-1)):
    L(side+"Shoulder",(0.05*s,-0.06,0.52),(0.17*s,-0.08,0.535),"Spine2")
    L(side+"Arm",(0.17*s,-0.08,0.535),(0.30*s,-0.09,0.535),side+"Shoulder")
    L(side+"ForeArm",(0.30*s,-0.09,0.535),(0.39*s,-0.09,0.535),side+"Arm")
    L(side+"Hand",(0.39*s,-0.09,0.535),(0.445*s,-0.09,0.535),side+"ForeArm")
    L(side+"UpLeg",(0.10*s,-0.03,0.24),(0.12*s,-0.03,0.12),"Hips")
    L(side+"Leg",(0.12*s,-0.03,0.12),(0.14*s,-0.03,0.05),side+"UpLeg")
    L(side+"Foot",(0.14*s,-0.03,0.05),(0.15*s,-0.10,0.015),side+"Leg")
    L(side+"ToeBase",(0.15*s,-0.10,0.015),(0.15*s,-0.16,0.01),side+"Foot")

arm_data=bpy.data.armatures.new("PurrcivalRig")
arm=bpy.data.objects.new("PurrcivalRig",arm_data)
bpy.context.scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='EDIT')
eb={}
for n,(h,t,p) in B.items():
    b=arm_data.edit_bones.new(P+n); b.head=h; b.tail=t
    eb[n]=b
for n,(h,t,p) in B.items():
    if p: eb[n].parent=eb[p]; eb[n].use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')

# ---- Ağırlıklar: bölge kurallı, segment mesafesine göre
def segd(p,a,b):
    ab=b-a; t=max(0,min(1,(p-a).dot(ab)/max(1e-9,ab.length_squared))); return (p-(a+ab*t)).length
groups={n:mesh.vertex_groups.new(name=P+n) for n in B}
torso=["Hips","Spine","Spine1","Spine2","Neck"]
for v in mesh.data.vertices:
    p=v.co/HSCALE
    pw=v.co
    side="Left" if p.x>0 else "Right"
    if p.z>0.62: cand=["Head"]
    elif p.z>0.56 and abs(p.x)<0.22: cand=["Neck","Head","Spine2"]
    elif p.y>0.09 and p.z<0.52: cand=["Hips","Spine","Spine2"] if p.z>0.44 else ["Hips","Spine"]   # pelerin + kuyruk
    elif abs(p.x)>0.19 and p.z>0.44: cand=[side+"Shoulder",side+"Arm",side+"ForeArm",side+"Hand","Spine2"]
    elif p.z<0.25: cand=["Hips",side+"UpLeg",side+"Leg",side+"Foot",side+"ToeBase"]
    else: cand=torso+[side+"Shoulder"]
    if len(cand)==1:
        groups[cand[0]].add([v.index],1.0,'REPLACE'); continue
    ws=[]
    for n in cand:
        h,t,_=B[n]; d=segd(pw,h,t)/HSCALE; ws.append((1.0/(d**4+1e-7),n))
    ws.sort(reverse=True); ws=ws[:3]; tot=sum(w for w,_ in ws)
    for w,n in ws: groups[n].add([v.index],w/tot,'REPLACE')
mod=mesh.modifiers.new("Armature",'ARMATURE'); mod.object=arm
mesh.parent=arm

# ---- Animasyonlar (Mixamo isimli kemiklere anahtar kareler)
bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='POSE')
pb=arm.pose.bones
for b in pb: b.rotation_mode='QUATERNION'
def world_q(n,axis,deg):
    m=pb[P+n].bone.matrix_local.to_3x3().inverted()
    return mathutils.Quaternion((m@Vector(axis)).normalized(),math.radians(deg))
def apply_pose(rots,hips_up=0.0,hips_fwd=0.0):
    for b in pb: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    for n,lst in rots.items():
        q=mathutils.Quaternion()
        for axis,deg in lst: q=world_q(n,axis,deg)@q
        pb[P+n].rotation_quaternion=q
    pb[P+"Hips"].location=(0,hips_up,hips_fwd)
def key(frame):
    for b in pb:
        b.keyframe_insert("rotation_quaternion",frame=frame)
        b.keyframe_insert("location",frame=frame)
X,Y,Z=(1,0,0),(0,1,0),(0,0,1)
def arms_down(extra_l=0,extra_r=0,bend=25):
    return {"LeftArm":[(Y,68+extra_l)],"RightArm":[(Y,-68-extra_r)],"LeftForeArm":[(X,-bend)],"RightForeArm":[(X,-bend)]}
def make(name,frames):
    act=bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action=act
    for f,(rots,up,fw) in frames:
        apply_pose(rots,up,fw); key(f)
    act.use_fake_user=True
    tr=arm.animation_data.nla_tracks.new(); tr.name=name; tr.strips.new(name,1,act); tr.mute=True
    return act
def M(*ds):
    r={}
    for d in ds:
        for k,v in d.items(): r.setdefault(k,[]).extend(v)
    return r
# Bekleme (döngü)
make("Idle",[(1,(M(arms_down(),{"Spine1":[(X,2)],"Head":[(Z,3)]}),0,0)),
             (31,(M(arms_down(4,4,30),{"Spine1":[(X,-2)],"Head":[(Z,-3),(X,3)]}),0.012,0)),
             (61,(M(arms_down(),{"Spine1":[(X,2)],"Head":[(Z,3)]}),0,0))])
# Koşma (döngü)
def run(s):
    return M({"LeftArm":[(Y,70),(X,35*s)],"RightArm":[(Y,-70),(X,-35*s)],"LeftForeArm":[(X,-50)],"RightForeArm":[(X,-50)],
              "LeftUpLeg":[(X,-38*s)],"RightUpLeg":[(X,38*s)],"LeftLeg":[(X,30 if s<0 else 5)],"RightLeg":[(X,30 if s>0 else 5)],
              "Spine":[(X,10)],"Spine1":[(Z,8*s)],"Head":[(X,-6)]})
make("Run",[(1,(run(1),0.0,0)),(6,(run(0.0),0.03,0)),(11,(run(-1),0.0,0)),(16,(run(0.0),0.03,0)),(21,(run(1),0.0,0))])
# Saldırı: iki elle sağdan sola savuruş
up_pose=M({"LeftArm":[(Y,20),(X,60)],"RightArm":[(Y,-20),(X,60)],"LeftForeArm":[(X,-70)],"RightForeArm":[(X,-70)],"Spine1":[(Z,-30),(X,-8)]})
hit_pose=M({"LeftArm":[(Y,60),(X,-30)],"RightArm":[(Y,-60),(X,-30)],"LeftForeArm":[(X,-15)],"RightForeArm":[(X,-15)],"Spine1":[(Z,35),(X,14)],"LeftUpLeg":[(X,-20)]})
make("Attack",[(1,(M(arms_down()),0,0)),(7,(up_pose,0.01,0)),(11,(hit_pose,-0.01,0.02)),(19,(M(arms_down()),0,0))])
# Fırtına Dönüşü: kollar ileri, kılıç yatay, gövde kurulup savrulur, bacaklar açık
def spin_pose(tw,crouch):
    return M({"LeftArm":[(Z,-80),(Y,12)],"RightArm":[(Z,80),(Y,-12)],"LeftForeArm":[(Z,-8)],"RightForeArm":[(Z,8)],
              "Hips":[(Z,tw)],"Spine":[(X,6)],"LeftUpLeg":[(Y,-18),(Z,-tw*0.6)],"RightUpLeg":[(Y,18),(Z,-tw*0.6)],
              "LeftLeg":[(X,crouch)],"RightLeg":[(X,crouch)],"Head":[(Z,-tw*0.4)]})
make("Spin",[(1,(M(arms_down()),0,0)),(5,(spin_pose(45,20),-0.03,0)),(9,(spin_pose(-35,25),-0.04,0)),
             (17,(spin_pose(-35,25),-0.04,0)),(24,(spin_pose(-20,15),-0.03,0)),(30,(M(arms_down()),0,0))])
bake_test_frames=[("Spin",9)]
# Büyü / çağırma: kollar göğe
cast=M({"LeftArm":[(Y,-55)],"RightArm":[(Y,55)],"LeftForeArm":[(X,-10)],"RightForeArm":[(X,-10)],"Spine":[(X,-12)],"Head":[(X,-15)]})
make("Cast",[(1,(M(arms_down()),0,0)),(10,(cast,0.03,0)),(24,(cast,0.03,0)),(31,(M(arms_down()),0,0))])
# Darbe alma
make("Hit",[(1,(M(arms_down()),0,0)),(4,(M(arms_down(-15,-15,40),{"Spine":[(X,-18)],"Head":[(X,-15)]}),0,-0.02)),(11,(M(arms_down()),0,0))])
# Ölüm: geriye düşer
make("Death",[(1,(M(arms_down()),0,0)),(10,(M(arms_down(-30,-30,10),{"Spine":[(X,-15)],"Head":[(X,-20)],"LeftLeg":[(X,40)],"RightLeg":[(X,40)]}),-0.06,0)),
              (22,(M(arms_down(-60,-60,5),{"Hips":[(X,-85)],"Head":[(X,10)]}),-0.17,0.05)),(40,(M(arms_down(-60,-60,5),{"Hips":[(X,-85)],"Head":[(X,10)]}),-0.17,0.05))])
arm.animation_data.action=None
for b in pb: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.scene.render.fps=30

# ---- Quaternius UAL (CC0) animasyonlarını kedinin iskeletine aktar (retarget)
import os
UAL=os.environ.get("UAL_PATH")
if UAL and os.path.exists(UAL):
    bpy.ops.object.mode_set(mode='OBJECT')
    before=set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=UAL)
    src=[o for o in bpy.data.objects if o not in before and o.type=='ARMATURE'][0]
    junk=[o for o in bpy.data.objects if o not in before]
    MAP={"Hips":"DEF-hips","Spine":"DEF-spine.001","Spine1":"DEF-spine.002","Spine2":"DEF-spine.003","Neck":"DEF-neck","Head":"DEF-head"}
    for side,sx in (("Left","L"),("Right","R")):
        MAP.update({side+"Shoulder":"DEF-shoulder."+sx,side+"Arm":"DEF-upper_arm."+sx,side+"ForeArm":"DEF-forearm."+sx,side+"Hand":"DEF-hand."+sx,
                    side+"UpLeg":"DEF-thigh."+sx,side+"Leg":"DEF-shin."+sx,side+"Foot":"DEF-foot."+sx,side+"ToeBase":"DEF-toe."+sx})
    order=[n for n in B]  # ebeveyn-önce sırası (B sözlüğü hiyerarşik eklendi)
    src_hips_h=src.data.bones["DEF-hips"].head_local.z
    tgt_hips_h=B["Hips"][0].z
    ratio=tgt_hips_h/src_hips_h
    def retarget(src_action,name,in_place=True,speed=1.0):
        # Aynı adlı eski (elle yapılmış) animasyonu sil
        old=bpy.data.actions.get(name)
        if old:
            for tr in list(arm.animation_data.nla_tracks):
                if tr.name==name: arm.animation_data.nla_tracks.remove(tr)
            bpy.data.actions.remove(old)
        sa=bpy.data.actions[src_action]
        src.animation_data_create(); src.animation_data.action=sa
        act=bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action=act
        f0,f1=int(sa.frame_range[0]),int(sa.frame_range[1])
        rest_hips=src.data.bones["DEF-hips"].head_local.copy()
        pbs=arm.pose.bones
        for b in pbs: b.rotation_mode='QUATERNION'
        tf=1
        f=f0
        while f<=f1+0.001:
            bpy.context.scene.frame_set(int(f),subframe=f-int(f))
            desired={}
            for n in order:
                tb=arm.data.bones[P+n]
                Rt_rest=tb.matrix_local.to_3x3()
                if n in MAP:
                    sb=src.data.bones[MAP[n]]
                    Rs=src.pose.bones[MAP[n]].matrix.to_3x3()
                    delta=Rs@sb.matrix_local.to_3x3().inverted()
                    D=delta@Rt_rest
                else:
                    par=tb.parent
                    D=(desired[par.name[len(P):]]@par.matrix_local.to_3x3().inverted()@Rt_rest) if par else Rt_rest
                desired[n]=D
                par=tb.parent
                if par:
                    rest_rel=par.matrix_local.to_3x3().inverted()@Rt_rest
                    basis=rest_rel.inverted()@desired[par.name[len(P):]].inverted()@D
                else:
                    basis=Rt_rest.inverted()@D
                pb=pbs[P+n]
                pb.rotation_quaternion=basis.to_quaternion()
                pb.keyframe_insert("rotation_quaternion",frame=tf)
            # Kalça hareketi (oranlanmış); döngülerde yerinde
            dp=(src.pose.bones["DEF-hips"].head-rest_hips)*ratio
            if in_place: dp.x=0; dp.y=0
            hb=arm.data.bones[P+"Hips"]
            loc=hb.matrix_local.to_3x3().inverted()@dp
            pbs[P+"Hips"].location=loc
            pbs[P+"Hips"].keyframe_insert("location",frame=tf)
            tf+=1; f+=speed
        act.use_fake_user=True
        tr=arm.animation_data.nla_tracks.new(); tr.name=name; tr.strips.new(name,1,act); tr.mute=True
        print("RETARGET",name,"<-",src_action,tf-1,"kare")
    retarget("Sword_Idle_Rig","Idle")
    retarget("Jog_Fwd_Loop_Rig","Run")
    retarget("Sword_Attack_Rig","Attack",speed=1.4)
    retarget("Spell_Simple_Shoot_Rig","Cast")
    retarget("Hit_Chest_Rig","Hit")
    retarget("Death01_Rig","Death",in_place=False)
    retarget("Roll_Rig","Dash",speed=1.3)
    retarget("Dance_Loop_Rig","Victory")
    retarget("Interact_Rig","Interact")
    arm.animation_data.action=None
    for b in arm.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    # Kaynak iskeleti ve animasyonlarını temizle (FBX'e girmesin)
    for o in junk: bpy.data.objects.remove(o,do_unlink=True)
    for a in list(bpy.data.actions):
        if a.name.endswith("_Rig"): bpy.data.actions.remove(a)

# ---- Dışa aktar (Unity için)
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True); mesh.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx,use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0,path_mode='COPY',embed_textures=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS',primary_bone_axis='Y',secondary_bone_axis='X',mesh_smooth_type='FACE')

# ---- Test pozu: kollar aşağı, bir bacak ileri, kafa eğik
bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='POSE')
pb=arm.pose.bones
def rot(n,axis,deg):
    b=pb[P+n]; b.rotation_mode='XYZ'
    # dünya ekseninde döndür
    m=b.bone.matrix_local.to_3x3().inverted()
    ax=(m@Vector(axis)).normalized()
    q=mathutils.Quaternion(ax,math.radians(deg))
    b.rotation_mode='QUATERNION'; b.rotation_quaternion=q@b.rotation_quaternion
rot("LeftArm",(0,1,0),-65); rot("RightArm",(0,1,0),65)
rot("LeftForeArm",(1,0,0),-40); rot("RightForeArm",(1,0,0),-40)
rot("LeftUpLeg",(1,0,0),-30); rot("RightUpLeg",(1,0,0),25)
rot("LeftLeg",(1,0,0),35)
rot("Head",(0,1,0),12); rot("Spine1",(0,0,1),15)
bpy.ops.object.mode_set(mode='OBJECT')
# Test pozları: koşma ve saldırı karelerini GLB'ye çıkar
def fix_images():
    print("IMGS",[(i.name,i.has_data,tuple(i.size),i.packed_file is not None,i.source) for i in bpy.data.images])
    for img in list(bpy.data.images):
        if not img.has_data:
            try: img.reload()
            except Exception: pass
        if not img.has_data or img.size[0]==0:
            base=None
            for o in bpy.data.images:
                if o!=img and o.size[0]>0 and (img.name.startswith(o.name) or o.name.startswith(img.name.split('.jpg')[0])): base=o;break
            print('fix',img.name,'->',base.name if base else None)
            if base is None:
                for o in bpy.data.images:
                    if o!=img and o.has_data and img.name.split('.')[0]==o.name.split('.')[0]: base=o;break
            if base: img.user_remap(base)
            bpy.data.images.remove(img)
def bake_test(action_name,frame,out):
    fix_images()
    arm.animation_data.action=bpy.data.actions[action_name]
    bpy.context.scene.frame_set(frame)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
    bpy.ops.object.duplicate(); dup=bpy.context.active_object
    bpy.ops.object.modifier_apply(modifier="Armature"); dup.parent=None
    bpy.ops.object.select_all(action='DESELECT'); dup.select_set(True)
    bpy.ops.export_scene.gltf(filepath=out,use_selection=True,export_skins=False,export_animations=False)
    bpy.data.objects.remove(dup)
bake_test("Idle",1,test_png.replace('.png','_idle.glb'))
bake_test("Run",1,test_png.replace('.png','_run.glb'))
bake_test("Attack",7,test_png.replace('.png','_atk.glb'))
bake_test("Attack",14,test_png.replace('.png','_atk2.glb'))
bake_test("Dash",12,test_png.replace('.png','_dash.glb'))
bake_test("Cast",6,test_png.replace('.png','_cast.glb'))
bake_test("Spin",9,test_png.replace('.png','_spin.glb'))
print("DONE")
