import bpy, sys, os, math, mathutils, tempfile
from mathutils import Vector, Quaternion
args=sys.argv[sys.argv.index('--')+1:]
src_glb,out_fbx,prev=args[0],args[1],args[2]
LEAN=float(args[3]) if len(args)>3 else 0
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src_glb)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
mw=mesh.matrix_world.copy(); mesh.parent=None; mesh.matrix_world=mw
for o in list(bpy.context.scene.objects):
    if o.type!='MESH': bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); mesh.name="Nyxmaw"
for img in list(bpy.data.images):
    if img.size[0]==0: continue
    ext='.png' if img.name.lower().endswith('.png') else '.jpg'
    path=os.path.join(tempfile.gettempdir(),'ks_n_'+os.path.splitext(img.name)[0]+ext)
    img.filepath_raw=path; img.file_format='PNG' if ext=='.png' else 'JPEG'; img.save(); img.filepath=path; img.reload(); img.pack()
P="mixamorig:"; B={}
def L(n,h,t,p=None): B[n]=(Vector(h),Vector(t),p)
L("Hips",(0,-0.12,0.36),(0,-0.22,0.42))
L("Spine",(0,-0.22,0.42),(0,-0.32,0.48),"Hips")
L("Spine1",(0,-0.32,0.48),(0,-0.40,0.52),"Spine")
L("Spine2",(0,-0.40,0.52),(0,-0.46,0.56),"Spine1")
L("Neck",(0,-0.46,0.58),(0,-0.58,0.70),"Spine2")
L("Head",(0,-0.58,0.70),(0,-0.80,0.66),"Neck")
for side,s in (("Left",1),("Right",-1)):
    L(side+"Shoulder",(0.06*s,-0.44,0.52),(0.18*s,-0.46,0.47),"Spine2")
    L(side+"Arm",(0.18*s,-0.46,0.47),(0.24*s,-0.52,0.27),side+"Shoulder")
    L(side+"ForeArm",(0.24*s,-0.52,0.27),(0.27*s,-0.58,0.08),side+"Arm")
    L(side+"Hand",(0.27*s,-0.58,0.08),(0.27*s,-0.66,0.02),side+"ForeArm")
    L(side+"UpLeg",(0.14*s,-0.14,0.34),(0.22*s,-0.16,0.20),"Hips")
    L(side+"Leg",(0.22*s,-0.16,0.20),(0.25*s,-0.12,0.07),side+"UpLeg")
    L(side+"Foot",(0.25*s,-0.12,0.07),(0.25*s,-0.20,0.02),side+"Leg")
    L(side+"ToeBase",(0.25*s,-0.20,0.02),(0.25*s,-0.27,0.01),side+"Foot")
    L("Wing"+side+"1",(0.10*s,-0.30,0.62),(0.42*s,-0.05,0.88),"Spine2")
    L("Wing"+side+"2",(0.42*s,-0.05,0.88),(0.50*s,0.45,0.60),"Wing"+side+"1")
L("Tail1",(0,-0.06,0.35),(0,0.23,0.25),"Hips")
L("Tail2",(0,0.23,0.25),(0,0.53,0.17),"Tail1")
L("Tail3",(0,0.53,0.17),(0,0.74,0.27),"Tail2")
L("Tail4",(0,0.74,0.27),(0,0.72,0.48),"Tail3")
ad=bpy.data.armatures.new("NyxmawRig"); arm=bpy.data.objects.new("NyxmawRig",ad); bpy.context.scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT'); eb={}
for n,(h,t,p) in B.items(): b=ad.edit_bones.new(P+n); b.head=h; b.tail=t; eb[n]=b
for n,(h,t,p) in B.items():
    if p: eb[n].parent=eb[p]
bpy.ops.object.mode_set(mode='OBJECT')
def segd(p,a,b):
    ab=b-a; t=max(0,min(1,(p-a).dot(ab)/max(1e-9,ab.length_squared))); return (p-(a+ab*t)).length
G={n:mesh.vertex_groups.new(name=P+n) for n in B}
for v in mesh.data.vertices:
    p=v.co; side="Left" if p.x>0 else "Right"
    if p.y<-0.5 and p.z>0.45 and abs(p.x)<0.2: cand=["Head","Neck"]
    elif abs(p.x)>0.22 and p.z>0.5: cand=["Wing"+side+"1","Wing"+side+"2","Spine2","Spine1"]
    elif p.z>0.6 and p.y>-0.4: cand=["Wing"+side+"1","Wing"+side+"2","Spine2","Spine1"]
    elif p.y>0.0 and abs(p.x)<0.22 and p.z<0.55: cand=["Hips","Tail1","Tail2","Tail3","Tail4"]
    elif p.y<-0.38 and p.z<0.5: cand=[side+"Arm",side+"ForeArm",side+"Hand",side+"Shoulder","Spine2"]
    elif p.y>=-0.38 and p.z<0.34: cand=["Hips",side+"UpLeg",side+"Leg",side+"Foot",side+"ToeBase"]
    else: cand=["Hips","Spine","Spine1","Spine2","Neck",side+"Shoulder"]
    ws=sorted(((1.0/(segd(p,B[n][0],B[n][1])**4+1e-8),n) for n in cand),reverse=True)[:2]
    tot=sum(w for w,_ in ws)
    for w,n in ws: G[n].add([v.index],w/tot,'REPLACE')
mod=mesh.modifiers.new("Armature",'ARMATURE'); mod.object=arm; mesh.parent=arm
# ---------- Elle yapılmış dört ayaklı animasyonlar
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='POSE')
pb=arm.pose.bones
for b in pb: b.rotation_mode='QUATERNION'
X,Y,Z=(1,0,0),(0,1,0),(0,0,1)
def wq(n,axis,deg):
    m=pb[P+n].bone.matrix_local.to_3x3().inverted()
    return Quaternion((m@Vector(axis)).normalized(),math.radians(deg))
def pose(r,up=0.0,fw=0.0):
    for b in pb: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    for n,lst in r.items():
        q=Quaternion()
        for ax,d in lst: q=wq(n,ax,d)@q
        pb[P+n].rotation_quaternion=q
    pb[P+"Hips"].location=(0,up,fw)
def key(f):
    for b in pb: b.keyframe_insert("rotation_quaternion",frame=f); b.keyframe_insert("location",frame=f)
def M(*ds):
    r={}
    for d in ds:
        for k,v in d.items(): r.setdefault(k,[]).extend(v)
    return r
def make(name,frames):
    act=bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action=act
    for f,(r,up,fw) in frames: pose(r,up,fw); key(f)
    act.use_fake_user=True; tr=arm.animation_data.nla_tracks.new(); tr.name=name; tr.strips.new(name,1,act); tr.mute=True
def quad(lean=LEAN,breath=0,tail=0,wing=0,legs=0,arms=0,head=0):
    # Gövde öne eğilir, bacaklar dik kalır, ön kollar yere uzanır, boyun ve kafa ileri bakar
    return {"Hips":[(X,lean)],
            "LeftUpLeg":[(X,-lean+legs)],"RightUpLeg":[(X,-lean-legs)],
            "Spine1":[(X,breath)],
            "LeftArm":[(X,-lean*0.75+arms),(Y,22)],"RightArm":[(X,-lean*0.75-arms),(Y,-22)],
            "LeftForeArm":[(X,-10)],"RightForeArm":[(X,-10)],
            "Neck":[(X,-lean*0.75+head)],"Head":[(X,-lean*0.3-head*0.5)],
            "Tail1":[(Z,tail),(X,-lean*0.85)],"Tail2":[(Z,tail*1.4)],"Tail3":[(Z,tail*1.7)],
            "WingLeft1":[(Y,wing)],"WingRight1":[(Y,-wing)]}
DROP=0.0   # yeni model zaten dört ayakta: gövde indirilmez
make("Idle",[(1,(quad(breath=0,tail=8,wing=0),DROP,0)),(31,(quad(breath=-3,tail=-8,wing=6,head=4),DROP+0.008,0)),(61,(quad(breath=0,tail=8,wing=0),DROP,0))])
def walk(s): return quad(legs=24*s,arms=26*s,tail=10*s,wing=4,head=3*s)
make("Run",[(1,(walk(1),DROP,0)),(11,(walk(0),DROP+0.02,0)),(21,(walk(-1),DROP,0)),(31,(walk(0),DROP+0.02,0)),(41,(walk(1),DROP,0))])
# Arka ayaklara kalkıp kükreme / alev nefesi (uzun tutuş)
rear={"Hips":[(X,-32)],"LeftUpLeg":[(X,6)],"RightUpLeg":[(X,6)],"LeftArm":[(X,40),(Y,-25)],"RightArm":[(X,40),(Y,25)],
      "LeftForeArm":[(X,-35)],"RightForeArm":[(X,-35)],"Neck":[(X,-25)],"Head":[(X,15)],"Spine1":[(X,-8)],
      "WingLeft1":[(Y,-35)],"WingRight1":[(Y,35)],"WingLeft2":[(Y,-15)],"WingRight2":[(Y,15)],"Tail1":[(X,35)],"Tail2":[(X,15)]}
make("Cast",[(1,(quad(),DROP,0)),(14,(rear,0,0)),(150,(M(rear,{"Head":[(X,8)]}),0.01,0)),(165,(quad(),DROP,0))])
# Pençe savuruşu
swipe_up=M(quad(lean=LEAN-14),{"RightArm":[(X,55),(Y,30)],"Spine1":[(Z,-15)]})
swipe_hit=M(quad(lean=LEAN+10),{"RightArm":[(X,-35),(Y,-20)],"Spine1":[(Z,20)],"Head":[(X,-10)]})
make("Attack",[(1,(quad(),DROP,0)),(10,(swipe_up,DROP*0.5,0)),(15,(swipe_hit,DROP,0.02)),(30,(quad(),DROP,0))])
# Kuyruk savurma (yerinde dönüş, kod 720° döndürür)
def sweep(a): return M(quad(tail=a,wing=10),{"Hips":[(Z,a*0.4)]})
make("Spin",[(1,(quad(),DROP,0)),(8,(sweep(-45),DROP,0)),(18,(sweep(55),DROP,0)),(30,(quad(),DROP,0))])
make("Hit",[(1,(quad(),DROP,0)),(5,(quad(lean=LEAN-8,head=-15,wing=20),DROP+0.02,0)),(14,(quad(),DROP,0))])
dead=M(quad(lean=LEAN+5,head=25,wing=-30),{"Hips":[(Y,75)],"Tail1":[(Z,40)]})
make("Death",[(1,(quad(),DROP,0)),(15,(rear,0,0)),(40,(dead,-0.2,0)),(70,(dead,-0.2,0))])
arm.animation_data.action=None
for b in pb: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
bpy.ops.object.mode_set(mode='OBJECT')
def bake(an,fr,out):
    arm.animation_data.action=bpy.data.actions[an]; bpy.context.scene.frame_set(fr)
    bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
    bpy.ops.object.duplicate(); d=bpy.context.active_object
    bpy.ops.object.modifier_apply(modifier="Armature"); m2=d.matrix_world.copy(); d.parent=None; d.matrix_world=m2
    print("MINZ",an,round(min((d.matrix_world@v.co).z for v in d.data.vertices),3))
    bpy.ops.object.select_all(action='DESELECT'); d.select_set(True)
    bpy.ops.export_scene.gltf(filepath=out,use_selection=True,export_skins=False,export_animations=False)
    bpy.data.objects.remove(d)
for an,fr in (("Idle",1),("Run",11),("Cast",60),("Attack",15)): bake(an,fr,prev+"_"+an+".glb")
arm.animation_data.action=None
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); mesh.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx,use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0,
    path_mode='COPY',embed_textures=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    primary_bone_axis='Y',secondary_bone_axis='X',mesh_smooth_type='FACE')
print("DONE")
