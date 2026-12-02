# Mixamo ile (önden) riglenmiş ejdere SIRTTAN kanat zinciri ekler: WingLeft1 (omuz→kanat eklemi), WingLeft2 (eklem→uç), sağ da.
# Mixamo kanat zarını el/parmak kemiklerine bağlıyor; burada zarın TAMAMI (sırtta, kol hizasının arkasında kalan köşeler)
# kanat zinciri + Spine2 arasında uzaklığa göre yumuşak ağırlıklanır (kısmi aktarım zarı yırtıyordu).
# blender -b --python Tools/blender/wing_rig.py -- <mixamo_birlesik.fbx> <çıktı.fbx> [önizleme.png]
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]
src, out = a[0], a[1]; prev = a[2] if len(a) > 2 else None
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src, automatic_bone_orientation=False)
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
for x in bpy.data.actions: x.name = x.name.split("|")[-1]; x.use_fake_user = True
arm.animation_data.action = None
for pb in arm.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
P = "mixamorig:"
W = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
def bw(n): return arm.matrix_world @ arm.data.bones[P + n].head_local
spine2 = bw("Spine2"); neck = bw("Neck")
xs = [p.x for p in W]; ys = [p.y for p in W]; zs = [p.z for p in W]
H = max(zs) - min(zs); z0 = min(zs)
# Gövdenin önü -Y (Mixamo): kanat zarı gövde ekseninin ARKASINDA (y büyük) ve omuzdan yukarıda/yanda
gnames = {g.index: g.name.replace(P, "") for g in mesh.vertex_groups}
HAND = ("Hand", "Thumb", "Index", "Middle", "Ring", "Pinky")
def dominant(v):
    if not v.groups: return ""
    g = max(v.groups, key=lambda g: g.weight); return gnames[g.group]
shoulderL = bw("LeftArm"); shoulderR = bw("RightArm")
def armchain(side):
    names = [side + "Arm", side + "ForeArm", side + "Hand"]
    pts = [bw(n) for n in names]
    hb = arm.data.bones.get(P + side + "Hand")
    pts.append(arm.matrix_world @ hb.tail_local if hb else pts[-1])
    return pts
chains = {"Left": armchain("Left"), "Right": armchain("Right")}
def dist_chain(p, pts):
    return min(segd0(p, pts[i], pts[i + 1]) for i in range(len(pts) - 1))
def segd0(p, a_, b_):
    ab = b_ - a_; t = max(0.0, min(1.0, (p - a_).dot(ab) / max(1e-9, ab.length_squared))); return (p - (a_ + ab * t)).length
ARMG = ("Arm", "Hand", "Thumb", "Index", "Middle", "Ring", "Pinky", "Shoulder")
wing = {"Left": [], "Right": []}
for v, p in zip(mesh.data.vertices, W):
    d = dominant(v)
    side = "Left" if p.x > spine2.x else "Right"
    sh = shoulderL if side == "Left" else shoulderR
    lateral = abs(p.x - spine2.x) > abs(sh.x - spine2.x) * 1.15
    if not (any(k in d for k in ARMG) or lateral): continue
    # gerçek kol/pençeye yakınsa (kalın kol + pençe) kanat değildir
    ch = chains[side]
    if dist_chain(p, ch[:3]) < 0.045 * H: continue                                   # kolun kendisi (ince)
    if (p - ch[2]).length < 0.11 * H and p.y < ch[2].y + 0.02 * H: continue          # pençe (elin önünde)
    if any(k in d for k in ("UpLeg", "Leg", "Foot", "Toe", "Hips", "Spine", "Neck", "Head")) and not (lateral and p.z > z0 + 0.4 * H): continue
    if p.z < z0 + 0.12 * H: continue
    wing[side].append(v.index)
from collections import Counter
dbg = Counter()
for v, p in zip(mesh.data.vertices, W):
    d = dominant(v); side = "L" if p.x > spine2.x else "R"
    if abs(p.x - spine2.x) > 0.12 * H and p.z > z0 + 0.4 * H and v.index not in set(wing["Left"]) | set(wing["Right"]): dbg[side + ":" + d] += 1
print("MISSED", dbg.most_common(12))
print("CHAINS", {k: [tuple(round(c, 2) for c in q) for q in v] for k, v in chains.items()})
print("WING VERTS", {k: len(v) for k, v in wing.items()})
# Zincir noktaları her taraf için zar köşelerinden: kök (gövdeye en yakın, sırtta), eklem (en yüksek), uç (en dıştaki)
chain = {}
for side, idx in wing.items():
    pts = [W[i] for i in idx]
    sgn = 1 if side == "Left" else -1
    root = Vector((spine2.x + sgn * 0.06 * H, spine2.y + 0.05 * H, spine2.z + 0.06 * H))
    joint = max(pts, key=lambda p: p.z)
    tip = max(pts, key=lambda p: sgn * (p.x - spine2.x) - 0.3 * (p.z - joint.z))
    chain[side] = (root, joint, tip)
    print(side, "root", [round(c, 3) for c in root], "joint", [round(c, 3) for c in joint], "tip", [round(c, 3) for c in tip])
# Kemikler
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones; inv = arm.matrix_world.inverted()
for side, (root, joint, tip) in chain.items():
    b1 = eb.new(P + "Wing" + side + "1"); b1.head = inv @ root; b1.tail = inv @ joint; b1.parent = eb[P + "Spine2"]
    b2 = eb.new(P + "Wing" + side + "2"); b2.head = inv @ joint; b2.tail = inv @ tip; b2.parent = b1; b2.use_connect = True
bpy.ops.object.mode_set(mode='OBJECT')
# Ağırlıklar: segment uzaklığı^-4 ile Wing1, Wing2, Spine2 arasında (kök yakınında gövdeyle yumuşak geçiş)
def segd(p, a_, b_):
    ab = b_ - a_; t = max(0.0, min(1.0, (p - a_).dot(ab) / max(1e-9, ab.length_squared))); return (p - (a_ + ab * t)).length
gW = {}
for side in chain:
    for k in ("1", "2"): gW[side + k] = mesh.vertex_groups.new(name=P + "Wing" + side + k)
gS = mesh.vertex_groups[P + "Spine2"]
BODY = {}
for n in ("Hips", "Spine", "Spine1", "Spine2"):
    b = arm.data.bones[P + n]; BODY[n] = (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local)
gB = {n: mesh.vertex_groups[P + n] for n in BODY}
for side, idx in wing.items():
    root, joint, tip = chain[side]
    for i in idx:
        p = W[i]
        d1 = segd(p, root, joint); d2 = segd(p, joint, tip)
        # Gövde: kalça→boyun ekseninde en yakın omur (böğre yapışan zar gövdeyle kalsın, gerilmesin)
        bn, ds = min(((n, segd(p, BODY[n][0], BODY[n][1])) for n in BODY), key=lambda x: x[1])
        w1 = 1 / (d1 ** 4 + 1e-8); w2 = 1 / (d2 ** 4 + 1e-8); ws = 1 / ((ds * 1.25) ** 4 + 1e-8)
        tot = w1 + w2 + ws
        v = mesh.data.vertices[i]
        for g in list(v.groups): mesh.vertex_groups[g.group].remove([i])
        gW[side + "1"].add([i], w1 / tot, 'REPLACE'); gW[side + "2"].add([i], w2 / tot, 'REPLACE'); gB[bn].add([i], ws / tot, 'REPLACE')
# Önizleme: oyundaki WingSpread gibi — kanat kökü ejderin ön ekseni (Y) etrafında kaldırılır/indirilir
if prev:
    from mathutils import Matrix
    arm.animation_data.action = bpy.data.actions["Idle"]
    sc = bpy.context.scene; sc.render.resolution_x = 600; sc.render.resolution_y = 450; sc.render.engine = 'BLENDER_WORKBENCH'
    ainv = arm.matrix_world.to_3x3().inverted(); fwd_a = (ainv @ Vector((0, 1, 0))).normalized()
    shots = 0
    for lift in (45, -30):
        sc.frame_set(20)
        for side, sg in (("Left", -1), ("Right", 1)):
            pb = arm.pose.bones[P + "Wing" + side + "1"]
            bpy.context.view_layer.update()
            M = pb.matrix.copy(); h = M.to_translation()
            R = Matrix.Translation(h) @ Matrix.Rotation(math.radians(lift * sg), 4, fwd_a) @ Matrix.Translation(-h)
            pb.matrix = R @ M
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get(); em = mesh.evaluated_get(dg).to_mesh()
        pts = [mesh.matrix_world @ v.co for v in em.vertices]; c = sum(pts, Vector()) / len(pts)
        for off in (Vector((0.2, 2.0, 0.5)), Vector((1.4, -1.6, 0.6))):
            cam = bpy.data.cameras.new("c%d" % shots); cam.type = 'ORTHO'; cam.ortho_scale = H * 1.6
            co = bpy.data.objects.new("c%d" % shots, cam); sc.collection.objects.link(co); sc.camera = co
            co.location = c + off * H; co.rotation_euler = (c - co.location).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = prev.replace(".png", "_%d.png" % shots); bpy.ops.render.render(write_still=True); shots += 1
        for side in ("Left", "Right"): arm.pose.bones[P + "Wing" + side + "1"].matrix_basis.identity()
    arm.animation_data.action = None
# Dışa aktar (tüm klipler)
arm.animation_data_create()
for act in list(bpy.data.actions):
    tr = arm.animation_data.nla_tracks.new(); tr.name = act.name
    st = tr.strips.new(act.name, int(act.frame_range[0]), act); st.name = act.name; tr.mute = True
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); mesh.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, axis_forward='-Z', axis_up='Y',
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', primary_bone_axis='Y', secondary_bone_axis='X', mesh_smooth_type='FACE')
print("DONE", [x.name for x in bpy.data.actions])
