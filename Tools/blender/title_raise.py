# title_raise.py: title_stand.py'den türetildi. "TitleRaise" klibi: 1. kare TitleStand duruşu, 18. karede iki el
# göğüs önünde birleşip kılıcı dik kaldırır, 60. kareye kadar nefesle tutar (döngüsüz). Diğer kliplere dokunmaz.
# Giriş ekranı duruşu: "TitleStand" klibi (60 kare nefes döngüsü). Her kemik dünya uzayında hedef yöne çevrilir
# (karakter -Y'ye bakar, Z yukarı, karakterin solu +X). Kalça hiç oynamaz → ayaklar sabit kalır, kayma olmaz.
#
# Kullanım: blender -b --python title_stand.py -- <aldric|cat> <girdi.fbx> <cikti.fbx> [onizleme_klasoru]
import bpy, sys, math
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
preset, in_fbx, out_fbx = args[:3]
preview = args[3] if len(args) > 3 else None
P = "mixamorig:"
def V(x, y, z): return Vector((x, y, z)).normalized()

POSES = {
    # Aldric: geniş duruş, göğüs önde, iki el önünde bel hizasında kabzanın üstünde birleşir
    "aldric": {
        "LeftUpLeg": V(0.13, 0.0, -1), "LeftLeg": V(0.05, 0.03, -1),
        "RightUpLeg": V(-0.13, 0.0, -1), "RightLeg": V(-0.05, 0.03, -1),
        "Spine": V(0, 0.02, 1), "Spine1": V(0, 0.05, 1), "Spine2": V(0, 0.04, 1),
        "Neck": V(0, -0.06, 1), "Head": V(0, 0.0, 1),
        "RightArm": V(-0.16, -0.38, -0.91), "RightForeArm": V(0.5, -0.72, -0.48), "RightHand": V(0.3, -0.55, -0.78),
        "LeftArm": V(0.16, -0.38, -0.91), "LeftForeArm": V(-0.5, -0.72, -0.48), "LeftHand": V(-0.3, -0.55, -0.78),
    },
    # Purrcival: geniş duruş, sol yumruk belde, sağ kol rahat yanda (kılıç sırtta)
    "cat": {
        "LeftUpLeg": V(0.16, 0.0, -1), "LeftLeg": V(0.06, 0.02, -1),
        "RightUpLeg": V(-0.16, 0.0, -1), "RightLeg": V(-0.06, 0.02, -1),
        "Spine": V(0, 0.02, 1), "Spine1": V(0, 0.05, 1), "Spine2": V(0, 0.05, 1),
        "Neck": V(0, -0.02, 1), "Head": V(0, -0.04, 1),
        "LeftArm": V(0.78, 0.12, -0.62), "LeftForeArm": V(-0.62, 0.12, -0.77), "LeftHand": V(-0.5, 0.0, -0.86),
        "RightArm": V(-0.38, -0.08, -0.92), "RightForeArm": V(-0.18, -0.28, -0.94), "RightHand": V(-0.1, -0.2, -0.97),
    },
}
RAISE = dict(POSES["aldric"])
RAISE.update({
    "Spine1": V(0, 0.02, 1), "Spine2": V(0, -0.02, 1), "Head": V(0, -0.03, 1),
    "RightArm": V(-0.30, -0.62, -0.72), "RightForeArm": V(0.52, -0.55, 0.65), "RightHand": V(0.25, -0.30, 0.92),
    "LeftArm": V(0.30, -0.62, -0.72), "LeftForeArm": V(-0.52, -0.55, 0.65), "LeftHand": V(-0.25, -0.30, 0.92),
})
# Nefes: bu kemiklerin hedefi döngüde hafifçe geriye/yukarı eğilir (kalça ve bacaklar sabit)
BREATH = {"Spine2": 0.03, "Neck": -0.015, "Head": 0.012}
TARGET = POSES["aldric"]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for a in bpy.data.actions: a.name = a.name.split('|')[-1]; a.use_fake_user = True
if "TitleRaise" in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions["TitleRaise"])
MW = arm.matrix_world; TW = MW.to_quaternion().to_matrix()
order = []
def walk(b):
    order.append(b)
    for c in b.children: walk(c)
for b in arm.data.bones:
    if b.parent is None: walk(b)
def short(n): return n[len(P):] if n.startswith(P) else n
rest_w = {b.name: TW @ b.matrix_local.to_3x3() for b in order}

def basis(name, dw):
    b = arm.data.bones[name]
    if b.parent:
        Rp = rest_w[b.parent.name]; Rt = rest_w[name]
        return ((Rp.inverted() @ Rt).inverted() @ dw[b.parent.name].inverted() @ dw[name]).to_quaternion()
    return (rest_w[name].inverted() @ dw[name]).to_quaternion()

def solve(br):
    dw = {}
    for b in order:
        n = short(b.name)
        D = dw[b.parent.name] @ rest_w[b.parent.name].inverted() @ rest_w[b.name] if b.parent else rest_w[b.name]
        tgt = TARGET.get(n)
        if tgt is not None:
            if n in BREATH: tgt = (tgt + Vector((0, BREATH[n] * br, 0))).normalized()
            cur = (D @ Vector((0, 1, 0))).normalized()
            D = cur.rotation_difference(tgt).to_matrix() @ D
        dw[b.name] = D
    return {b.name: basis(b.name, dw) for b in order}

# Bacaklar açılınca kalça çok az iner (ayak tabanı zeminde kalsın)
def wpos(n): return MW @ arm.data.bones[P + n].head_local
L = (wpos("LeftLeg") - wpos("LeftUpLeg")).length + (wpos("LeftFoot") - wpos("LeftLeg")).length
lt = TARGET["LeftUpLeg"]
drop = L * (1 - abs(lt.z))
hb = arm.data.bones[P + "Hips"]
loc_hips = (rest_w[hb.name].inverted() @ Vector((0, 0, -drop))) / MW.to_scale()[0]

arm.animation_data_create()
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
act = bpy.data.actions.new("TitleRaise"); act.use_fake_user = True
arm.animation_data.action = act
STAND = POSES["aldric"]
for f in (1, 6, 12, 18, 30, 45, 60):
    k = min(1.0, (f - 1) / 17.0); k = k * k * (3 - 2 * k)
    TARGET = {n: (STAND[n].lerp(RAISE[n], k)).normalized() for n in RAISE}
    br = math.sin((f - 1) / 42 * 2 * math.pi) * (1 if f >= 18 else 0)
    qs = solve(br)
    for b in order:
        pb = arm.pose.bones[b.name]; pb.rotation_quaternion = qs[b.name]; pb.keyframe_insert("rotation_quaternion", frame=f)
    hp = arm.pose.bones[hb.name]; hp.location = loc_hips; hp.keyframe_insert("location", frame=f)
print("POSE OK", preset)

sc = bpy.context.scene
sc.frame_set(60)
hands = {}
for n in ("LeftHand", "RightHand"):
    pb = arm.pose.bones.get(P + n)
    if pb: hands[n] = arm.matrix_world @ pb.head
feet = [ (arm.matrix_world @ arm.pose.bones[P + n].head).z for n in ("LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase") if (P + n) in arm.pose.bones ]
print("HANDS", {k: tuple(round(x, 3) for x in v) for k, v in hands.items()}, "FEET_MIN", round(min(feet), 3) if feet else None)

if preview:
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.render.resolution_x = 320; sc.render.resolution_y = 380
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.15
    bpy.ops.mesh.primitive_plane_add(size=3, location=(0, 0, 0))
    if preset == "aldric" and len(hands) == 2:
        # Önizleme kılıcı: iki elin ortası kabza, ucu yerde
        g = (hands["LeftHand"] + hands["RightHand"]) / 2
        bpy.ops.mesh.primitive_cylinder_add(radius=0.008, depth=0.6, location=(g.x, g.y, g.z + 0.3))
    for v, (l, r) in {"front": ((0, -4, 0.5), (math.radians(90), 0, 0)),
                      "side": ((4, 0, 0.5), (math.radians(90), 0, math.radians(90))),
                      "q34": ((2.4, -3.1, 0.75), (math.radians(82), 0, math.radians(38)))}.items():
        cam.location = l; cam.rotation_euler = r
        sc.render.filepath = f"{preview}/{preset}_{v}.png"; bpy.ops.render.render(write_still=True)
    for o in list(sc.objects):
        if o.type == 'MESH' and o not in meshes: bpy.data.objects.remove(o)

arm.animation_data.action = None
for pb in arm.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
for m in meshes: m.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, path_mode='COPY', embed_textures=True, axis_forward='-Z', axis_up='Y',
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', primary_bone_axis='Y', secondary_bone_axis='X',
    mesh_smooth_type='FACE')
print("DONE", out_fbx)
