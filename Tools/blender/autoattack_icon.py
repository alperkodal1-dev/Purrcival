# Auto Attack ikonu (4.12): oyundaki Aldric kılıcından iki kılıç X şeklinde çapraz, sıcak çelik + turuncu kenar ışığı,
# şeffaf zemin 512x512. Arka plan/kıvılcım/vinyet Tools/blender/autoattack_compose.py ile boyanır.
# blender -b --python Tools/blender/autoattack_icon.py -- <Resources> <çıktı.png>
import bpy, sys, os, math, mathutils
a = sys.argv[sys.argv.index("--") + 1:]
res, outp = a[0], a[1]
sys.argv = [sys.argv[0], "--", res, os.path.dirname(outp)]
src = open(os.path.join(os.path.dirname(__file__), "arena_icons.py"), encoding="utf-8").read()
src = src[:src.index("for icon_id, model, pair")]   # yalnız yardımcı fonksiyonlar
exec(src)
sc = setup_scene()
sc.render.resolution_x = sc.render.resolution_y = 512
col = (1.0, 0.55, 0.2)
MODEL = a[2] if len(a) > 2 else "Sword_oathblade"
w1 = import_weapon(MODEL, col, 0.0)
w2 = import_weapon(MODEL, col, 0.0)
w1.rotation_euler = (0, math.radians(180 - 42), 0); w1.location = (-0.05, 0, 0.02)
w2.rotation_euler = (0, math.radians(180 + 42), 0); w2.location = (0.05, 0.1, 0.02); w2.scale = (-1, 1, 1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.25
cam.location = (0, -6, 0); cam.rotation_euler = (math.radians(90), 0, 0)
for loc, en, c in (((2.5, -4, 3), 4.0, (1, 0.95, 0.88)), ((-3, -2, -1), 2.5, col), ((0, 3, 2), 3.5, (1.0, 0.4, 0.1))):
    L = bpy.data.objects.new("isik", bpy.data.lights.new("isik", 'SUN')); L.data.energy = en; L.data.color = c
    L.location = loc; L.rotation_euler = (mathutils.Vector((0, 0, 0)) - mathutils.Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    sc.collection.objects.link(L)
sc.render.filepath = outp
bpy.ops.render.render(write_still=True)
print("IKON autoattack")
