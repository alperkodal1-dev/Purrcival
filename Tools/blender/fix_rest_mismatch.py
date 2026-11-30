# Rest-poz uyumsuzluğu düzeltici: retarget_char.py ile UAL'den aktarılmış karakter FBX'lerini onarır.
#
# Sorun: retarget_char.py kemik dönüşlerini "kaynak rest pozuna göre fark" olarak aktarır
#   D_eski = (Rs_kare · Rs_rest⁻¹) · Rt_rest
# Bu, kaynak (UAL, T-poz) ile hedefin rest pozu aynıysa doğrudur. Hedef A-pozdaysa (Aldric),
# bacakları açıksa veya ayakları dışa dönükse fark her kareye eklenir → kambur, çarpık yürüyüş.
#
# Düzeltme: her eşlenen kemik için A = hedef rest yönünü kaynak rest yönüne döndüren dönüş.
#   D_yeni = Rs_kare · Rs_rest⁻¹ · A · Rt_rest = D_eski · (Rt_rest⁻¹ · A · Rt_rest)
# Böylece hedef kemik her karede kaynak kemikle AYNI yönü gösterir. Klip seçimi, hız, kalça
# hareketi aynen korunur; sadece dönüş eğrileri yeniden yazılır.
#
# Kullanım:
#   blender -b --python fix_rest_mismatch.py -- <girdi.fbx> <ual.glb> <cikti.fbx> [atla=Kemik1,Kemik2]
import bpy, sys
from mathutils import Matrix, Quaternion

args = sys.argv[sys.argv.index('--') + 1:]
in_fbx, ual_glb, out_fbx = args[:3]
skip = set()
full = False
for a in args[3:]:
    if a.startswith('atla='): skip = set(x for x in a[5:].split(',') if x)
    if a == 'tam=1': full = True
# Uzuvlar: duruş farkı (A/T-poz, açık bacak) burada. Ayak sadece yatayda (dışa dönüklük) düzeltilir.
LIMBS = {"UpLeg", "Leg", "Foot", "Arm", "ForeArm", "Hand"}
# Gövde/boyun/omuz farkı çoğu zaman anatomidir (kambur fare, yaşlı kedi). Sadece tam=1 ile (A-pozdaki insan: Aldric).
CORE = {"Spine", "Spine1", "Spine2", "Neck", "Head", "Shoulder"}
MAX_DEG = 45.0   # daha büyük fark = ters/yanlış yerleşmiş kemik → dokunma

P = "mixamorig:"
MAP = {"Hips": "DEF-hips", "Spine": "DEF-spine.001", "Spine1": "DEF-spine.002", "Spine2": "DEF-spine.003",
       "Neck": "DEF-neck", "Head": "DEF-head"}
for side, sx in (("Left", "L"), ("Right", "R")):
    MAP.update({side + "Shoulder": "DEF-shoulder." + sx, side + "Arm": "DEF-upper_arm." + sx,
                side + "ForeArm": "DEF-forearm." + sx, side + "Hand": "DEF-hand." + sx,
                side + "UpLeg": "DEF-thigh." + sx, side + "Leg": "DEF-shin." + sx,
                side + "Foot": "DEF-foot." + sx, side + "ToeBase": "DEF-toe." + sx})

bpy.ops.wm.read_factory_settings(use_empty=True)

# 1) Kaynak (UAL) rest yönleri
bpy.ops.import_scene.gltf(filepath=ual_glb)
src = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
SW = src.matrix_world.to_3x3()
src_dir = {}
for n, sn in MAP.items():
    b = src.data.bones.get(sn)
    if b: src_dir[n] = (SW @ (b.tail_local - b.head_local)).normalized()
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)

# 2) Hedef karakter
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in bpy.context.scene.objects if o.type == 'MESH']
TW = arm.matrix_world.to_quaternion().to_matrix()

order = []
def walk(b):
    order.append(b)
    for c in b.children: walk(c)
for b in arm.data.bones:
    if b.parent is None: walk(b)

def short(name): return name[len(P):] if name.startswith(P) else name
rest_w = {b.name: TW @ b.matrix_local.to_3x3() for b in order}

# Kemik başına sabit düzeltme C = Rt_rest⁻¹ · A · Rt_rest (dünya uzayında sağdan çarpılır)
corr = {}
for b in order:
    n = short(b.name)
    if n not in src_dir or n in skip or n == "Hips": continue
    kind = n.replace("Left", "").replace("Right", "")
    if kind not in LIMBS and not (full and kind in CORE): continue
    td = (TW @ (b.tail_local - b.head_local)).normalized()
    sd = src_dir[n].copy()
    if kind == "Foot":   # sadece yatay yön: ayak ucunun dışa/içe dönüklüğü
        td.z = 0; sd.z = 0
        if td.length < 1e-4 or sd.length < 1e-4: continue
        td.normalize(); sd.normalize()
    A = td.rotation_difference(sd).to_matrix()
    ang = td.angle(sd)
    if ang < 0.017: continue   # < 1°: dokunma
    if ang * 57.2958 > MAX_DEG:
        print(f"ATLA {n}: {ang * 57.2958:.1f}° (ters/yanlış kemik)"); continue
    corr[b.name] = rest_w[b.name].inverted() @ A @ rest_w[b.name]
    print(f"DUZELT {n}: {ang * 57.2958:.1f}°")

def fcurves_of(act):
    """Blender 4.4+ katmanlı aksiyonlar: eğriler layer → strip → channelbag içinde."""
    if hasattr(act, 'fcurves'): return act.fcurves
    out = []
    for layer in act.layers:
        for strip in layer.strips:
            for cb in strip.channelbags: out.extend(cb.fcurves)
    return out

def remove_fcurves(act, data_path):
    if hasattr(act, 'fcurves'):
        for fc in [fc for fc in act.fcurves if fc.data_path == data_path]: act.fcurves.remove(fc)
        return
    for layer in act.layers:
        for strip in layer.strips:
            for cb in strip.channelbags:
                for fc in [fc for fc in cb.fcurves if fc.data_path == data_path]: cb.fcurves.remove(fc)

for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
sc = bpy.context.scene
arm.animation_data_create()
acts = [a for a in bpy.data.actions]
for act in acts:
    act.name = act.name.split('|')[-1]
    arm.animation_data.action = act
    # Dönüş anahtarlarının olduğu kareler
    if hasattr(arm.animation_data, 'action_slot') and act.slots:
        arm.animation_data.action_slot = act.slots[0]
    frames = sorted({round(k.co.x) for fc in fcurves_of(act) if 'rotation_quaternion' in fc.data_path for k in fc.keyframe_points})
    if not frames: continue
    baked = {}
    for f in frames:
        sc.frame_set(f)
        old_w = {b.name: TW @ arm.pose.bones[b.name].matrix.to_3x3() for b in order}
        new_w = {}
        for b in order:
            if b.name in corr:
                new_w[b.name] = old_w[b.name] @ corr[b.name]
            elif b.parent:
                new_w[b.name] = new_w[b.parent.name] @ old_w[b.parent.name].inverted() @ old_w[b.name]
            else:
                new_w[b.name] = old_w[b.name]
        loc = {}
        for b in order:
            if b.parent:
                Rp = rest_w[b.parent.name]; Rt = rest_w[b.name]
                basis = (Rp.inverted() @ Rt).inverted() @ new_w[b.parent.name].inverted() @ new_w[b.name]
            else:
                basis = rest_w[b.name].inverted() @ new_w[b.name]
            loc[b.name] = basis.to_quaternion()
        baked[f] = loc
    # Quaternion işaret sürekliliği + eğrileri yeniden yaz
    for b in order:
        pb = arm.pose.bones[b.name]
        dp = pb.path_from_id("rotation_quaternion")
        remove_fcurves(act, dp)
        prev = None
        for f in frames:
            q = baked[f][b.name]
            if prev is not None and prev.dot(q) < 0: q.negate()
            prev = q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f)
    act.use_fake_user = True
    print("KLIP", act.name, len(frames))

arm.animation_data.action = acts[0] if acts else None
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
for m in mesh: m.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, path_mode='COPY', embed_textures=True, axis_forward='-Z', axis_up='Y',
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', primary_bone_axis='Y', secondary_bone_axis='X',
    mesh_smooth_type='FACE')
print("DONE", out_fbx)
