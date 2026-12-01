# Otomatik insansı iskelet: T-pozdaki Tripo modelinden eklem noktalarını bulur, Mixamo adlı kemikler kurar,
# bölgesel ağırlık verir ve Quaternius UAL animasyonlarını aktarır.
import bpy, sys, os, math, tempfile
from mathutils import Vector, Quaternion
args=sys.argv[sys.argv.index('--')+1:]
src_glb,ual,out_fbx,prev,anims=args[0],args[1],args[2],args[3],args[4]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src_glb)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
mw=mesh.matrix_world.copy(); mesh.parent=None; mesh.matrix_world=mw
for o in list(bpy.context.scene.objects):
    if o.type!='MESH': bpy.data.objects.remove(o)
for m in list(mesh.modifiers): mesh.modifiers.remove(m)
mesh.vertex_groups.clear()
bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for img in list(bpy.data.images):
    if img.size[0]==0: continue
    if img.size[0]>2048: img.scale(2048,2048)
    ext='.png' if img.name.lower().endswith('.png') else '.jpg'
    path=os.path.join(tempfile.gettempdir(),'ks_a_'+os.path.splitext(img.name)[0].replace(' ','_')+ext)
    img.filepath_raw=path; img.file_format='PNG' if ext=='.png' else 'JPEG'; img.save(); img.filepath=path; img.reload(); img.pack()
V=[v.co.copy() for v in mesh.data.vertices]
H=max(v.z for v in V); maxX=max(abs(v.x) for v in V)
def avg(l,d=0.0): return sum(l)/len(l) if l else d
# Kollar: en dış noktaların yüksekliği
armV=[v for v in V if abs(v.x)>0.75*maxX]
armZ=avg([v.z for v in armV]); armY=avg([v.y for v in armV])
# Gövde yarı genişliği: kolların biraz altında
band=[v for v in V if abs(v.z-(armZ-0.12*H))<0.02*H and abs(v.x)<0.6*maxX]
tw=max((abs(v.x) for v in band),default=0.12*H)
tw=min(tw,0.45*maxX)
# Ön/arka: gövdenin y aralığı (kuyruk hariç)
body=[v for v in V if abs(v.x)<tw and armZ-0.25*H<v.z<armZ]
by0=min(v.y for v in body); by1=max(v.y for v in body); bodyY=(by0+by1)/2
# Kasık: bacak arası boşluğun kapandığı yükseklik
crotch=0.3*H
for k in range(5,60):
    z=k/100*H
    c=[v for v in V if abs(v.z-z)<0.01*H and abs(v.x)<0.025*H and v.y<by1]
    if len(c)>3: crotch=z; break
hipsZ=crotch+0.06*H
legV=[v for v in V if v.z<crotch*0.8 and v.y<by1]
lx=avg([v.x for v in legV if v.x>0],0.08*H); rx=avg([v.x for v in legV if v.x<0],-0.08*H)
footY=min((v.y for v in V if v.z<0.06*H),default=bodyY-0.05*H)
neckZ=armZ+0.05*H
headV=[v for v in V if v.z>neckZ+0.05*H]
headY=avg([v.y for v in headV],bodyY); headTop=H
tailV=[v for v in V if v.y>by1+0.02*H and v.z<hipsZ+0.1*H and abs(v.x)<0.12*H]
print("LM H",round(H,3),"armZ",round(armZ,3),"tw",round(tw,3),"crotch",round(crotch,3),"legs",round(lx,3),round(rx,3),"tail",len(tailV))
P="mixamorig:"; B={}
def L(n,h,t,p=None): B[n]=(Vector(h),Vector(t),p)
sz=armZ-0.02*H
L("Hips",(0,bodyY,hipsZ),(0,bodyY,hipsZ+0.06*H))
sp=[hipsZ+0.06*H+(sz-0.03*H-hipsZ-0.06*H)*i/3 for i in range(4)]
L("Spine",(0,bodyY,sp[0]),(0,bodyY,sp[1]),"Hips"); L("Spine1",(0,bodyY,sp[1]),(0,bodyY,sp[2]),"Spine"); L("Spine2",(0,bodyY,sp[2]),(0,bodyY,sp[3]),"Spine1")
L("Neck",(0,bodyY,sp[3]),(0,headY,neckZ+0.04*H),"Spine2")
L("Head",(0,headY,neckZ+0.04*H),(0,headY,headTop),"Neck")
for side,s in (("Left",1),("Right",-1)):
    hand=maxX
    L(side+"Shoulder",(0.03*H*s,armY,sz),(tw*s,armY,armZ),"Spine2")
    L(side+"Arm",(tw*s,armY,armZ),((tw+(hand-tw)*0.48)*s,armY,armZ),side+"Shoulder")
    L(side+"ForeArm",((tw+(hand-tw)*0.48)*s,armY,armZ),((tw+(hand-tw)*0.85)*s,armY,armZ),side+"Arm")
    L(side+"Hand",((tw+(hand-tw)*0.85)*s,armY,armZ),(hand*s,armY,armZ),side+"ForeArm")
    x=lx if s>0 else rx
    L(side+"UpLeg",(x,bodyY,hipsZ),(x,bodyY,crotch*0.5),"Hips")
    L(side+"Leg",(x,bodyY,crotch*0.5),(x,bodyY,0.05*H),side+"UpLeg")
    L(side+"Foot",(x,bodyY,0.05*H),(x,footY+0.04*H,0.015*H),side+"Leg")
    L(side+"ToeBase",(x,footY+0.04*H,0.015*H),(x,footY,0.01*H),side+"Foot")
tailBones=[]
if len(tailV)>20:
    tailV.sort(key=lambda v:v.y)
    pts=[Vector((0,by1-0.02*H,hipsZ-0.04*H))]
    for f in (0.3,0.6,1.0):
        seg=tailV[:max(1,int(len(tailV)*f))][-max(5,len(tailV)//10):]
        pts.append(Vector((avg([v.x for v in seg]),avg([v.y for v in seg]),avg([v.z for v in seg]))))
    for i in range(3):
        L("Tail%d"%(i+1),tuple(pts[i]),tuple(pts[i+1]),"Hips" if i==0 else "Tail%d"%i); tailBones.append("Tail%d"%(i+1))
ad=bpy.data.armatures.new("AutoRig"); arm=bpy.data.objects.new("AutoRig",ad); bpy.context.scene.collection.objects.link(arm)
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
    if p.z>neckZ+0.03*H and abs(p.x)<tw*1.4: cand=["Head","Neck"]
    elif tailBones and p.y>by1+0.01*H and p.z<hipsZ+0.08*H: cand=["Hips"]+tailBones
    elif os.environ.get("NOARMS") and (abs(p.x)>tw*0.9 and p.z>crotch): cand=["Spine2","Spine1"]   # kanatlar gövdeye sabit
    elif abs(p.x)>tw*1.05 and abs(p.z-armZ)<0.16*H: cand=[side+"Shoulder",side+"Arm",side+"ForeArm",side+"Hand"]
    elif p.z<crotch*1.05: cand=["Hips",side+"UpLeg",side+"Leg",side+"Foot",side+"ToeBase"]
    else: cand=["Hips","Spine","Spine1","Spine2","Neck",side+"Shoulder"]
    ws=sorted(((1.0/(segd(p,B[n][0],B[n][1])**4+1e-9),n) for n in cand),reverse=True)[:2]
    tot=sum(w for w,_ in ws)
    for w,n in ws: G[n].add([v.index],w/tot,'REPLACE')
mod=mesh.modifiers.new("Armature",'ARMATURE'); mod.object=arm; mesh.parent=arm
# ---- Animasyon aktarımı
# Kaynak: UAL GLB (DEF- kemikleri) ya da projedeki Mixamo adlı bir FBX (ör. Aldric.fbx; aksiyon adları "Armature|Armature|Idle")
FBX_SRC=ual.lower().endswith(".fbx")
before=set(bpy.data.objects)
if FBX_SRC: bpy.ops.import_scene.fbx(filepath=ual)
else: bpy.ops.import_scene.gltf(filepath=ual)
src=[o for o in bpy.data.objects if o not in before and o.type=='ARMATURE'][0]; junk=[o for o in bpy.data.objects if o not in before]
MAP={"Hips":"DEF-hips","Spine":"DEF-spine.001","Spine1":"DEF-spine.002","Spine2":"DEF-spine.003","Neck":"DEF-neck","Head":"DEF-head"}
for side,sx in (("Left","L"),("Right","R")):
    MAP.update({side+"Shoulder":"DEF-shoulder."+sx,side+"Arm":"DEF-upper_arm."+sx,side+"ForeArm":"DEF-forearm."+sx,side+"Hand":"DEF-hand."+sx,
                side+"UpLeg":"DEF-thigh."+sx,side+"Leg":"DEF-shin."+sx,side+"Foot":"DEF-foot."+sx,side+"ToeBase":"DEF-toe."+sx})
if FBX_SRC:
    MAP={k:"mixamorig:"+k for k in MAP if "mixamorig:"+k in src.data.bones}
HIPS=MAP["Hips"]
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
        ALIGN[n]=td.rotation_difference(sd).to_matrix()
ratio=hipsZ/(src.matrix_world@src.data.bones[HIPS].head_local).z
arm.animation_data_create()
for b in arm.pose.bones: b.rotation_mode='QUATERNION'
def retarget(name,sa,speed=1.0,in_place=True):
    src.animation_data_create(); src.animation_data.action=bpy.data.actions[sa]
    act=bpy.data.actions.new(name); arm.animation_data.action=act
    f0,f1=bpy.data.actions[sa].frame_range; f=f0; tf=1
    rest_h=src.matrix_world@src.data.bones[HIPS].head_local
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
            if n.startswith("Tail"):
                k=int(n[-1]); D=Quaternion((0,0,1),math.radians(9*k*math.sin(tf*0.25-k*0.8))).to_matrix()@D
            des[tb.name]=D
            if tb.parent:
                rr=tb.parent.matrix_local.to_3x3().inverted()@Rt
                basis=rr.inverted()@des[tb.parent.name].inverted()@D
            else: basis=Rt.inverted()@D
            pb=arm.pose.bones[tb.name]; pb.rotation_quaternion=basis.to_quaternion(); pb.keyframe_insert("rotation_quaternion",frame=tf)
        dp=(src.matrix_world@src.pose.bones[HIPS].head-rest_h)*ratio
        if in_place: dp.x=0; dp.y=0
        hb=arm.data.bones[P+"Hips"]; arm.pose.bones[P+"Hips"].location=hb.matrix_local.to_3x3().inverted()@dp
        arm.pose.bones[P+"Hips"].keyframe_insert("location",frame=tf)
        tf+=1; f+=speed
    act.use_fake_user=True
    tr=arm.animation_data.nla_tracks.new(); tr.name=name; tr.strips.new(name,1,act); tr.mute=True
for spec in anims.split(','):
    name,rest=spec.split('='); parts=rest.split(':')
    retarget(name,parts[0],float(parts[1]) if len(parts)>1 else 1.0,name!="Death")
arm.animation_data.action=None
def bake(an,fr,out):
    arm.animation_data.action=bpy.data.actions[an]; bpy.context.scene.frame_set(fr)
    bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active=mesh; mesh.select_set(True)
    bpy.ops.object.duplicate(); d=bpy.context.active_object
    bpy.ops.object.modifier_apply(modifier="Armature"); m2=d.matrix_world.copy(); d.parent=None; d.matrix_world=m2
    bpy.ops.object.select_all(action='DESELECT'); d.select_set(True)
    bpy.ops.export_scene.gltf(filepath=out,use_selection=True,export_skins=False,export_animations=False)
    bpy.data.objects.remove(d)
for an,fr in (("Idle",1),("Run",8),("Attack",12)):
    if an in bpy.data.actions: bake(an,fr,prev+"_"+an+".glb")
arm.animation_data.action=None
for b in arm.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
for o in junk: bpy.data.objects.remove(o,do_unlink=True)
for a in list(bpy.data.actions):
    if a.name.endswith("_Rig"): bpy.data.actions.remove(a)
    elif FBX_SRC and "|" in a.name: bpy.data.actions.remove(a)   # kaynak FBX'in kendi klipleri dışa aktarılmasın
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); mesh.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx,use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0,
    path_mode='COPY',embed_textures=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    primary_bone_axis='Y',secondary_bone_axis='X',mesh_smooth_type='FACE')
print("DONE")
