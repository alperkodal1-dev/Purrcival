# Meshy otomatik iskeletli karakter (FBX) + Mixamo adlı kaynak (CatKnight.fbx / Aldric.fbx) → Unity FBX
# Kemikler mixamorig: adlarına çevrilir; her klip kare kare dünya uzayında aktarılır:
#   hedefDünya = kaynakPozDünya · kaynakDinlenme⁻¹ · hedefDinlenme   (dönüş), kalça konumu boy oranıyla.
# blender -b --python Tools/blender/retarget_meshy.py -- <meshy.fbx> <kaynak.fbx> <çıktı.fbx> <Klip1,Klip2,...>
import bpy, sys, os, tempfile
from mathutils import Matrix, Vector
a = sys.argv[sys.argv.index("--") + 1:]
tgt_fbx, src_fbx, out_fbx, clips = a[0], a[1], a[2], a[3].split(",")
embed = not (len(a) > 4 and a[4] == "noembed")   # oyun dokuyu Models/Tex'ten okur: noembed → küçük FBX
P = "mixamorig:"
bpy.ops.wm.read_factory_settings(use_empty=True)

# ---- Hedef (Meshy): FBX ya da sitede rig'lenip indirilmiş GLB
if tgt_fbx.lower().endswith(".glb"): bpy.ops.import_scene.gltf(filepath=tgt_fbx)
else: bpy.ops.import_scene.fbx(filepath=tgt_fbx)
tarm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
tmeshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for act in list(bpy.data.actions): bpy.data.actions.remove(act)   # Meshy'nin boş klibi
REN = {"Spine02": "Spine", "Spine01": "Spine1", "Spine": "Spine2", "neck": "Neck"}
# Önce çakışan adları geçici adlara al (Spine → Spine2 ile Spine02 → Spine çakışmasın)
for b in tarm.data.bones: b.name = "__" + b.name
for b in tarm.data.bones:
    n = b.name[2:]
    b.name = P + REN.get(n, n)
tgt = {b.name[len(P):]: b for b in tarm.data.bones}
# Dokuları paketle
for img in list(bpy.data.images):
    if img.size[0] == 0: continue
    ext = '.png' if img.name.lower().endswith('.png') else '.jpg'
    path = os.path.join(tempfile.gettempdir(), 'ks_m_' + os.path.splitext(img.name)[0].replace(' ', '_') + ext)
    img.filepath_raw = path; img.file_format = 'PNG' if ext == '.png' else 'JPEG'; img.save(); img.filepath = path; img.reload(); img.pack()

# ---- Kaynak
before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=src_fbx)
new = [o for o in bpy.data.objects if o not in before]
sarm = [o for o in new if o.type == 'ARMATURE'][0]
src_actions = {act.name.split("|")[-1]: act for act in bpy.data.actions}
print("KAYNAK KLIPLER", list(src_actions))

def rest_world(arm, bone):
    return arm.matrix_world @ bone.matrix_local

common = [n for n in tgt if (P + n) in sarm.data.bones]
print("ORTAK KEMIK", len(common), "/", len(tgt))
# Kemikleri hiyerarşi sırasına koy (ebeveyn önce)
def depth(b):
    d = 0
    while b.parent: b = b.parent; d += 1
    return d
order = sorted(common, key=lambda n: depth(tgt[n]))
srest = {n: rest_world(sarm, sarm.data.bones[P + n]) for n in common}
trest = {n: rest_world(tarm, tgt[n]) for n in common}
# Boy oranı (kalça yüksekliği)
s_h = srest["Hips"].translation.z if "Hips" in srest else 1.0
t_h = trest["Hips"].translation.z if "Hips" in trest else 1.0
ratio = t_h / max(1e-4, s_h)
print("BOY ORANI", round(ratio, 3))

tarm.animation_data_create(); sarm.animation_data_create()
bpy.context.view_layer.objects.active = tarm
bpy.ops.object.mode_set(mode='POSE')
for pb in tarm.pose.bones: pb.rotation_mode = 'QUATERNION'
made = []
for clip in clips:
    sact = src_actions.get(clip)
    if sact is None: print("YOK", clip); continue
    sarm.animation_data.action = sact
    f0, f1 = int(sact.frame_range[0]), int(sact.frame_range[1])
    tact = bpy.data.actions.new(clip); tarm.animation_data.action = tact
    for f in range(f0, f1 + 1):
        bpy.context.scene.frame_set(f)
        for pb in tarm.pose.bones: pb.matrix_basis = Matrix.Identity(4)
        for n in order:
            sp = sarm.matrix_world @ sarm.pose.bones[P + n].matrix
            rot = (sp.to_3x3() @ srest[n].to_3x3().inverted() @ trest[n].to_3x3()).to_4x4()
            if n == "Hips":
                d = (sp.translation - srest[n].translation) * ratio
                loc = Matrix.Translation(trest[n].translation + d)
            else:
                # Konumu ebeveyne göre dinlenmedeki gibi (sadece dönüş aktarılır)
                pb_t = tarm.pose.bones[P + n]
                par = pb_t.parent
                if par is not None:
                    local_rest = par.bone.matrix_local.inverted() @ pb_t.bone.matrix_local
                    loc = Matrix.Translation((tarm.matrix_world @ par.matrix @ local_rest).translation)
                else:
                    loc = Matrix.Translation(trest[n].translation)
            tarm.pose.bones[P + n].matrix = tarm.matrix_world.inverted() @ (loc @ rot)
            bpy.context.view_layer.update()
        for n in order:
            pb = tarm.pose.bones[P + n]
            pb.keyframe_insert("rotation_quaternion", frame=f - f0 + 1)
            if n == "Hips": pb.keyframe_insert("location", frame=f - f0 + 1)
    tact.use_fake_user = True
    tr = tarm.animation_data.nla_tracks.new(); tr.name = clip; tr.strips.new(clip, 1, tact); tr.mute = True
    made.append(clip)
    print("KLIP", clip, f1 - f0 + 1, "kare")
tarm.animation_data.action = None
for pb in tarm.pose.bones: pb.matrix_basis = Matrix.Identity(4)
bpy.ops.object.mode_set(mode='OBJECT')
for o in new: bpy.data.objects.remove(o)
for act in list(bpy.data.actions):
    if act.name not in made: bpy.data.actions.remove(act)
bpy.ops.object.select_all(action='DESELECT'); tarm.select_set(True)
for m in tmeshes: m.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
    path_mode='COPY' if embed else 'STRIP', embed_textures=embed, axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
    primary_bone_axis='Y', secondary_bone_axis='X', mesh_smooth_type='FACE')
print("DONE", made)
