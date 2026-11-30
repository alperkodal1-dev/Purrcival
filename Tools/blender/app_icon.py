# Uygulama simgesi: Purrcival'ın gerçek modelinden yakın plan (Eevee), arkasında hilal ve gece göğü.
# Karakter saydam arka planla render alınır, numpy ile arka plan + ay + yıldız + ışık halkası üzerine bindirilir.
#
# Kullanım: blender -b --python app_icon.py -- <proje_kökü> <çıktı.png> [boyut=1024]
import bpy, sys, os, math
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
root, out = args[0], args[1]
N = int(args[2]) if len(args) > 2 else 1024
M = os.path.join(root, "Assets", "KediSovalye", "Resources", "Models")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(M, "CatKnight.fbx"))
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
act = [a for a in bpy.data.actions if a.name.endswith("Idle")][0]
arm.animation_data_create(); arm.animation_data.action = act
if act.slots: arm.animation_data.action_slot = act.slots[0]
sc = bpy.context.scene
sc.frame_set(1)

# Materyal: oyundaki gibi Base + Normal dokuları
mat = bpy.data.materials.new("KS_CatKnight"); mat.use_nodes = True
nt = mat.node_tree; bsdf = nt.nodes["Principled BSDF"]
tb = nt.nodes.new("ShaderNodeTexImage"); tb.image = bpy.data.images.load(os.path.join(M, "Tex", "CatKnight_Base.jpg"))
nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = bpy.data.images.load(os.path.join(M, "Tex", "CatKnight_Normal.jpg")); tn.image.colorspace_settings.name = 'Non-Color'
nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
bsdf.inputs["Roughness"].default_value = 0.55
mesh.data.materials.clear(); mesh.data.materials.append(mat)

# Kadraj: kafa ve omuzlar, hafif alttan 3/4 açı (karakter -Y'ye bakar)
def bone(n): return arm.matrix_world @ arm.pose.bones["mixamorig:" + n].head
head = bone("Head"); neck = bone("Neck")
vs = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
top = max(v.z for v in vs)
focus = Vector((head.x, head.y, (neck.z + top) * 0.5 - (top - neck.z) * 0.05))
H = top - neck.z
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 85
d = H * 3.9
cam.location = focus + Vector((-0.42, -1.0, -0.12)).normalized() * d
cam.rotation_euler = (focus - cam.location).to_track_quat('-Z', 'Y').to_euler()

# Işıklar: sıcak ana ışık (ön-sol), güçlü mavi kenar ışığı (arka-sağ), yumuşak dolgu
def light(name, kind, loc, energy, color, size=1.0):
    l = bpy.data.lights.new(name, kind); l.energy = energy; l.color = color
    if kind == 'AREA': l.size = size
    o = bpy.data.objects.new(name, l); sc.collection.objects.link(o)
    o.location = loc; o.rotation_euler = (focus - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
key = light("key", 'AREA', focus + Vector((-0.9, -1.2, 0.7)) * H * 3, 260 * H * H * 9, (1.0, 0.86, 0.7), H * 2)
rim = light("rim", 'AREA', focus + Vector((1.0, 1.1, 0.6)) * H * 3, 520 * H * H * 9, (0.55, 0.7, 1.0), H * 1.5)
rim2 = light("rim2", 'AREA', focus + Vector((-1.1, 0.9, 0.3)) * H * 3, 220 * H * H * 9, (0.5, 0.65, 1.0), H * 1.2)
fill = light("fill", 'AREA', focus + Vector((0.6, -1.3, -0.2)) * H * 3, 70 * H * H * 9, (0.7, 0.8, 1.0), H * 3)
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.05, 0.07, 0.14, 1); w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6

for eng in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try: sc.render.engine = eng; break
    except Exception: pass
sc.render.film_transparent = True
sc.render.resolution_x = sc.render.resolution_y = N
sc.view_settings.view_transform = 'AgX' if 'AgX' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'
sc.view_settings.look = 'None'
tmp = os.path.splitext(out)[0] + "_karakter.png"
sc.render.filepath = tmp
bpy.ops.render.render(write_still=True)

# ------------------------------------------------------------------ arka plan ve birleştirme
ch = bpy.data.images.load(tmp)
fg = np.array(ch.pixels[:], dtype=np.float32).reshape(N, N, 4)[::-1]
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N
# gece göğü: üstte koyu lacivert, altta mor-lacivert, merkezde hafif aydınlık
r = np.sqrt((xx - 0.5) ** 2 + (yy - 0.42) ** 2)
sky_top = np.array([0.04, 0.06, 0.16]); sky_bot = np.array([0.16, 0.08, 0.22]); glow = np.array([0.22, 0.30, 0.55])
bg = sky_top * (1 - yy[..., None]) + sky_bot * yy[..., None]
bg += glow * np.clip(1 - r / 0.55, 0, 1)[..., None] ** 2 * 0.9
# yıldızlar
rng = np.random.default_rng(3)
for _ in range(90):
    sx, sy = rng.random(2); sr = rng.uniform(0.0012, 0.0035)
    d2 = np.sqrt((xx - sx) ** 2 + (yy - sy) ** 2)
    bg += (np.clip(1 - d2 / sr, 0, 1) ** 2 * rng.uniform(0.5, 1.0))[..., None] * np.array([0.9, 0.95, 1.0])
# hilal: büyük, karakterin arkasında sağ-üstte; dış hale
mc = np.array([0.70, 0.27]); mR = 0.26
d1 = np.sqrt((xx - mc[0]) ** 2 + (yy - mc[1]) ** 2)
d2 = np.sqrt((xx - mc[0] - 0.11) ** 2 + (yy - mc[1] + 0.06) ** 2)
moon = np.clip((mR - d1) / 0.006, 0, 1) * np.clip((d2 - mR * 0.86) / 0.006, 0, 1)
halo = np.clip(1 - np.abs(d1 - mR * 0.8) / 0.22, 0, 1) ** 3 * (1 - moon) * np.clip((d2 - mR * 0.6) / 0.2, 0, 1)
moon_col = np.array([0.80, 0.92, 1.0])
bg = bg * (1 - moon[..., None]) + moon_col * moon[..., None] + np.array([0.35, 0.55, 1.0]) * halo[..., None] * 0.55
# karakterin arkasında sıcak-mavi kenar parıltısı (alfanın bulanık hali)
a = fg[..., 3]
P = 48
blur = np.pad(a, P)   # kenardan taşma olmasın (np.roll sarmalar)
for _ in range(6):
    blur = (np.roll(blur, 6, 0) + np.roll(blur, -6, 0) + np.roll(blur, 6, 1) + np.roll(blur, -6, 1) + blur * 2) / 6
blur = blur[P:-P, P:-P]
bg += np.array([0.35, 0.55, 1.0]) * (np.clip(blur - a, 0, 1) * 0.8)[..., None]
# karakteri bindir (renk zaten AgX ile tonlanmış, sRGB)
img = bg * (1 - a[..., None]) + fg[..., :3] * a[..., None]
# kenar kararması (vinyet)
img *= (1 - np.clip((r - 0.45) / 0.45, 0, 1) ** 2 * 0.55)[..., None]
img = np.clip(img, 0, 1)
rgba = np.ones((N, N, 4), np.float32); rgba[..., :3] = img
o = bpy.data.images.new("icon", N, N); o.pixels = rgba[::-1].ravel()
o.filepath_raw = out; o.file_format = 'PNG'; o.save()
print("SIMGE", out)
