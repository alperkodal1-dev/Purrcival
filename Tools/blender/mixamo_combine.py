# Mixamo indirmelerini tek karakter FBX'inde birleştirir: Idle.fbx (deriyle) + diğer klipler (derisiz) → Resources/Models/{Ad}.fbx
# blender -b --python Tools/blender/mixamo_combine.py -- <klasör (Builds/mixamo/Ad)> <çıktı.fbx>
# Klip adı = dosya adı (Idle, Run, Attack, Cast, Hit, Death, Victory, Interact, Spin, Dash...). Kemik adları Mixamo'nun (mixamorig:*),
# oyun kodu (silah soketi, kas katmanı) bu adları zaten kullanıyor. Dokular gömülmez: oyun Models/Tex/{Ad}_Base'den okur.
import bpy, sys, os, glob
a = sys.argv[sys.argv.index("--") + 1:]
folder, out = a[0], a[1]
bpy.ops.wm.read_factory_settings(use_empty=True)

def imp(path):
    before = set(bpy.data.objects); acts = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=path, automatic_bone_orientation=False)
    new = [o for o in bpy.data.objects if o not in before]
    return new, [x for x in bpy.data.actions if x not in acts]

# Skin.fbx varsa model (deri) ondan gelir, animasyonu atılır; Idle de derisiz sıradan bir klip olarak eklenir
# (kullanıcı Mixamo'dan sadece derisiz klip gönderdiğinde: eski derili indirme Skin.fbx olarak konur).
skin = os.path.join(folder, "Skin.fbx")
base_objs, base_acts = imp(skin if os.path.exists(skin) else os.path.join(folder, "Idle.fbx"))
arm = [o for o in base_objs if o.type == 'ARMATURE'][0]
meshes = [o for o in base_objs if o.type == 'MESH']
made = []
if os.path.exists(skin):
    for x in base_acts: bpy.data.actions.remove(x)
else:
    for x in base_acts: x.name = "Idle"; x.use_fake_user = True
    made = ["Idle"]
for f in sorted(glob.glob(os.path.join(folder, "*.fbx"))):
    clip = os.path.splitext(os.path.basename(f))[0]
    if clip == "Skin" or (clip == "Idle" and not os.path.exists(skin)): continue
    objs, acts = imp(f)
    if not acts: print("KLIPSIZ", clip); continue
    act = acts[0]; act.name = clip; act.use_fake_user = True
    # Hareket klipleri "In Place" indirilmemişse kalça yatayda ilerler (model karakterin önüne kaçar, sonra geri sıçrar):
    # Hips konumunun yatay eksenleri (0 ve 2) ilk değerine sabitlenir, dikey zıplama (1) kalır.
    if clip in ("Run", "Walk", "Strafe", "Sneak", "RunCalm", "Dash", "Roll", "Jump", "Tempest"):
        fcs = [fc for L in act.layers for st in L.strips for cb in st.channelbags for fc in cb.fcurves] if hasattr(act, "layers") else list(act.fcurves)
        for fc in fcs:
            if "Hips" in fc.data_path and fc.data_path.endswith("location") and fc.array_index in (0, 2) and len(fc.keyframe_points):
                v0 = fc.keyframe_points[0].co[1]
                for k in fc.keyframe_points: k.co[1] = v0; k.handle_left[1] = v0; k.handle_right[1] = v0
        print("INPLACE", clip)
    for extra in acts[1:]: bpy.data.actions.remove(extra)
    for o in objs: bpy.data.objects.remove(o, do_unlink=True)
    made.append(clip)

# NLA: her klip ayrı şerit (FBX dışa aktarımı hepsini ayrı animasyon yığını olarak yazar)
arm.animation_data_create()
arm.animation_data.action = None
for name in made:
    tr = arm.animation_data.nla_tracks.new(); tr.name = name
    act = bpy.data.actions[name]
    st = tr.strips.new(name, int(act.frame_range[0]), act); st.name = name
    tr.mute = True
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
for m in meshes: m.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, axis_forward='-Z', axis_up='Y',
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', primary_bone_axis='Y', secondary_bone_axis='X', mesh_smooth_type='FACE')
print("DONE", made)
