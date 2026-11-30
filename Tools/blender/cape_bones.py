# Pelerin kemikleri: karakterin sırtındaki pelerine 2 zincir (sol/sağ) × 2 kemik ekler ve pelerin köşelerini
# omuzdan eteğe yumuşak geçişle bu kemiklere ağırlıklandırır. Unity'de CapeWind bu kemikleri rüzgârla döndürür.
# (Unity Cloth ölçeklenmiş modelde bütün mesh'i bozuyordu.) Mevcut animasyonlar korunur; yeni kemiklerin eğrisi yoktur.
#
# Seçim kuralı (Blender'da renkle denendi): gövde ekseninin %10'undan fazla arkada ve Spine2 hizasının altındaki köşeler.
# Kullanım: blender -b --python cape_bones.py -- <girdi.fbx> <cikti.fbx> [onizleme.png]
import bpy, sys, math
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
in_fbx, out_fbx = args[0], args[1]
preview = args[2] if len(args) > 2 else None
P = "mixamorig:"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
for a in bpy.data.actions: a.name = a.name.split('|')[-1]; a.use_fake_user = True
arm.animation_data_create(); arm.animation_data.action = None
for pb in arm.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
bpy.context.view_layer.update()

AW = arm.matrix_world; AWi = AW.inverted()
MW = mesh.matrix_world
vs = [MW @ v.co for v in mesh.data.vertices]
zmin = min(v.z for v in vs); H = max(v.z for v in vs) - zmin
def bw(n): return AW @ arm.data.bones[P + n].head_local
hips, neck, spine2 = bw("Hips"), bw("Neck"), bw("Spine2")
top = spine2.z + 0.02 * H

# Pelerin köşeleri ve sınırları
cape = []
for i, v in enumerate(vs):
    t = min(1, max(0, (v.z - hips.z) / max(1e-4, neck.z - hips.z)))
    ax = hips.lerp(neck, t)
    behind = (v.y - ax.y) / H          # karakter -Y'ye bakar: arka = +Y
    if v.z < top and behind > 0.10:
        cape.append(i)
if not cape: raise SystemExit("pelerin bulunamadı")
cz = [vs[i].z for i in cape]; bottom = min(cz)
cy = sum(vs[i].y for i in cape) / len(cape)
mid = top - (top - bottom) * 0.5
print(f"CAPE {len(cape)} köşe, top={top:.3f} bottom={bottom:.3f}")

# Kemikler (Spine2'nin çocuğu): sol (+X) ve sağ (-X) zincir
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
parent = eb[P + "Spine2"]
names = {}
for side, sx in (("L", 1), ("R", -1)):
    x = sx * 0.07 * H
    p0 = Vector((x, cy, top)); p1 = Vector((x * 1.2, cy + 0.03 * H, mid)); p2 = Vector((x * 1.35, cy + 0.06 * H, bottom))
    b1 = eb.new(P + "Cape" + side + "1"); b1.head = AWi @ p0; b1.tail = AWi @ p1; b1.parent = parent; b1.use_connect = False
    b2 = eb.new(P + "Cape" + side + "2"); b2.head = AWi @ p1; b2.tail = AWi @ p2; b2.parent = b1; b2.use_connect = True
    names[side] = (b1.name, b2.name)
bpy.ops.object.mode_set(mode='OBJECT')

# Ağırlıklar: omuzda eski ağırlıklar, aşağı indikçe pelerin kemiklerine geçiş
groups = {n: (mesh.vertex_groups.get(n) or mesh.vertex_groups.new(name=n)) for pair in names.values() for n in pair}
for i in cape:
    v = vs[i]
    k = min(1.0, max(0.0, (top - v.z) / (0.45 * H))) ** 1.2       # 0 omuz → 1 etek
    if k <= 0.001: continue
    u = min(1.0, max(0.0, (mid - v.z) / max(1e-4, mid - bottom)))  # üst kemik → alt kemik
    side_w = min(1.0, max(0.0, 0.5 + v.x / (0.18 * H)))            # 1 = sol, 0 = sağ (ortada karışır)
    vert = mesh.data.vertices[i]
    for g in vert.groups:                                          # eski ağırlıklar (1-k) ile küçülür
        mesh.vertex_groups[g.group].add([i], g.weight * (1 - k), 'REPLACE')
    for side, sw in (("L", side_w), ("R", 1 - side_w)):
        if sw <= 0.001: continue
        n1, n2 = names[side]
        groups[n1].add([i], k * sw * (1 - u), 'ADD')
        groups[n2].add([i], k * sw * u, 'ADD')
print("AGIRLIK OK")

if preview:
    # Önizleme: pelerin kemiklerini geriye/yana savurup render al (ağırlıklar doğru mu?)
    bpy.ops.object.mode_set(mode='POSE')
    for side, sx in (("L", 1), ("R", -1)):
        arm.pose.bones[names[side][0]].rotation_mode = 'XYZ'
        arm.pose.bones[names[side][0]].rotation_euler = (math.radians(-35), 0, math.radians(10 * sx))
        arm.pose.bones[names[side][1]].rotation_mode = 'XYZ'
        arm.pose.bones[names[side][1]].rotation_euler = (math.radians(-25), 0, 0)
    bpy.ops.object.mode_set(mode='OBJECT')
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.render.resolution_x = 320; sc.render.resolution_y = 380
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.15
    cam.location = (4, 0, 0.5); cam.rotation_euler = (math.radians(90), 0, math.radians(90))
    sc.render.filepath = preview; bpy.ops.render.render(write_still=True)
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (1, 0, 0, 0)

bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True); mesh.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, path_mode='COPY', embed_textures=True, axis_forward='-Z', axis_up='Y',
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', primary_bone_axis='Y', secondary_bone_axis='X',
    mesh_smooth_type='FACE')
print("DONE", out_fbx)
