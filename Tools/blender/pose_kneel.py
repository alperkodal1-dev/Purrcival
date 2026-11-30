# Aldric için "Kneel" klibi: şövalye diz çökmesi (sol diz yerde, sağ ayak önde basılı), dik gövde, kalkık baş,
# sağ kol kalkık dizin üstünde, sol kol yanda. Her kemik dünya uzayında hedef bir yöne çevrilir (karakter -Y'ye bakar,
# Z yukarı, karakterin solu +X). Kalça yüksekliği kemik boylarından hesaplanır. 60 karelik hafif nefes döngüsü olarak
# FBX'e eklenir; diğer klipler korunur.
#
# Kullanım: blender -b --python pose_kneel.py -- <girdi.fbx> <cikti.fbx> [onizleme_klasoru]
import bpy, sys, math
from mathutils import Matrix, Vector, Euler

args = sys.argv[sys.argv.index('--') + 1:]
in_fbx, out_fbx = args[:2]
preview = args[2] if len(args) > 2 else None
P = "mixamorig:"

def V(x, y, z): return Vector((x, y, z)).normalized()

# Hedef yönler (dünya). Bacaklar aşağıda kemik boyuna göre ayrıca hesaplanır.
TARGET = {
    "Spine":  V(0, -0.10, 1),
    "Spine1": V(0, -0.08, 1),
    "Spine2": V(0, -0.04, 1),
    "Neck":   V(0, -0.12, 1),
    "Head":   V(0, 0.02, 1),
    # sağ kol (−X): üst kol aşağı-öne, ön kol öne → dizin üstünde dinlenir
    "RightArm":     V(-0.18, -0.42, -0.89),
    "RightForeArm": V(-0.10, -0.90, -0.42),
    "RightHand":    V(-0.05, -0.72, -0.69),
    # sol kol (+X): yanda sarkık, el uyluk hizasında
    "LeftArm":      V(0.30, -0.10, -0.95),
    "LeftForeArm":  V(0.12, -0.35, -0.93),
    "LeftHand":     V(0.05, -0.25, -0.97),
    "LeftFoot":     V(0, 0.35, -0.94),    # yerdeki diz: ayak ucu aşağıda, parmaklar zemine basar
    "LeftToeBase":  V(0, -0.2, -0.98),
    "RightFoot":    V(0, -0.86, -0.51),
    "RightToeBase": V(0, -1, -0.05),
}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for a in bpy.data.actions: a.name = a.name.split('|')[-1]; a.use_fake_user = True
if "Kneel" in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions["Kneel"])

MW = arm.matrix_world
TW = MW.to_quaternion().to_matrix()
order = []
def walk(b):
    order.append(b)
    for c in b.children: walk(c)
for b in arm.data.bones:
    if b.parent is None: walk(b)
def short(n): return n[len(P):] if n.startswith(P) else n
B = {short(b.name): b for b in order}
rest_w = {b.name: TW @ b.matrix_local.to_3x3() for b in order}
def wpos(n): return MW @ B[n].head_local
def blen(a, b): return (wpos(b) - wpos(a)).length

# Bacak boyları (dünya) ve kalça yüksekliği
Lt = blen("LeftUpLeg", "LeftLeg"); Ls = blen("LeftLeg", "LeftFoot")
ankle_h = wpos("LeftFoot").z - min(v.co.z for m in meshes for v in m.data.vertices[:1]) if False else 0.0
hip_rest = wpos("Hips").z
hipjoint_rest = wpos("LeftUpLeg").z
hip_off = hip_rest - hipjoint_rest               # kalça kemiği, kalça ekleminin ne kadar üstünde
knee_ground = 0.045 * (Lt + Ls)                   # yerdeki dizin yüksekliği (diz kapağı kalınlığı)
hipjoint_kneel = knee_ground + Lt * 0.985         # sol uyluk neredeyse dik
hips_drop = (hipjoint_kneel + hip_off) - hip_rest
# Sağ bacak: baldır dik, ayak bileği yerden ankle yüksekliğinde → uyluğun dikey düşüşü
ankle_rest = wpos("RightFoot").z
knee_h = ankle_rest + Ls * 0.99
drop = max(0.05, hipjoint_kneel - knee_h)
fwd = math.sqrt(max(0.0, Lt * Lt - drop * drop))
TARGET["RightUpLeg"] = V(-0.10, -fwd, -drop)
TARGET["RightLeg"] = V(0, 0.06, -1)
TARGET["LeftUpLeg"] = V(0.04, 0.12, -0.99)
TARGET["LeftLeg"] = V(0, 0.985, -0.17)          # baldır zeminde geriye uzanır
print(f"Lt={Lt:.3f} Ls={Ls:.3f} hipDrop={hips_drop:.3f}")

def basis(name, dw):
    b = arm.data.bones[name]
    if b.parent:
        Rp = rest_w[b.parent.name]; Rt = rest_w[name]
        return ((Rp.inverted() @ Rt).inverted() @ dw[b.parent.name].inverted() @ dw[name]).to_quaternion()
    return (rest_w[name].inverted() @ dw[name]).to_quaternion()

def solve(extra):
    dw = {}
    for b in order:
        n = short(b.name)
        if b.parent: D = dw[b.parent.name] @ rest_w[b.parent.name].inverted() @ rest_w[b.name]
        else: D = rest_w[b.name]
        tgt = extra.get(n, TARGET.get(n))
        if tgt is not None:
            cur = (D @ Vector((0, 1, 0))).normalized()
            D = cur.rotation_difference(tgt).to_matrix() @ D
        dw[b.name] = D
    return {b.name: basis(b.name, dw) for b in order}

hb = B["Hips"]
loc_hips = (rest_w[hb.name].inverted() @ Vector((0, 0.02, hips_drop))) / MW.to_scale()[0]

arm.animation_data_create()
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
act = bpy.data.actions.new("Kneel"); act.use_fake_user = True
arm.animation_data.action = act
for f in (1, 16, 31, 46, 61):
    br = math.sin((f - 1) / 60 * 2 * math.pi)     # nefes: göğüs ve omuzlar hafifçe kalkar
    extra = {"Spine2": V(0, -0.04 - 0.025 * br, 1), "Head": V(0, 0.02 + 0.012 * br, 1)}
    qs = solve(extra)
    for b in order:
        pb = arm.pose.bones[b.name]
        pb.rotation_quaternion = qs[b.name]; pb.keyframe_insert("rotation_quaternion", frame=f)
    hp = arm.pose.bones[hb.name]
    hp.location = loc_hips + (rest_w[hb.name].inverted() @ Vector((0, 0, 0.004 * br))) / MW.to_scale()[0]
    hp.keyframe_insert("location", frame=f)
print("KNEEL OK")

if preview:
    sc = bpy.context.scene
    sc.frame_set(1)
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.render.resolution_x = 320; sc.render.resolution_y = 360
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.1
    bpy.ops.mesh.primitive_plane_add(size=3, location=(0, 0, 0))
    for v, (l, r) in {"front": ((0, -4, 0.45), (math.radians(90), 0, 0)),
                      "side": ((4, 0, 0.45), (math.radians(90), 0, math.radians(90))),
                      "q34": ((2.6, -2.9, 0.75), (math.radians(82), 0, math.radians(42)))}.items():
        cam.location = l; cam.rotation_euler = r
        sc.render.filepath = f"{preview}/kneel_{v}.png"; bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(bpy.context.scene.objects["Plane"])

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
