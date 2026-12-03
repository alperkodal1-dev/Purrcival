# Arena silah ikonları: oyundaki silah modellerinden (Resources/Models/Sword_*.glb) şeffaf zeminli 256x256 ikon.
# blender -b --python Tools/blender/arena_icons.py -- <Resources klasörü> <çıktı klasörü>
# Kedi silahları: iki hançer çapraz; Aldric: tek büyük kılıç çapraz duruşta. Bıçak, silahın renginde parlar (emisyon + renkli kenar ışığı).
import bpy, sys, os, math, mathutils
a = sys.argv[sys.argv.index("--") + 1:]
res, out = a[0], a[1]
os.makedirs(out, exist_ok=True)

ICONS = [
    # id, model, çift hançer mi, renk (lineer)
    # id, model, çift hançer mi, renk, renk değiştirme oranı (0 = modelin kendi rengi)
    ("rogue_default", "Sword_dagger", True, (0.66, 0.38, 1.0), 0.0),
    ("crescent_fangs", "Sword_dagger", True, (0.45, 0.75, 1.0), 0.9),
    ("venomstrike_fangs", "Sword_dagger", True, (0.36, 1.0, 0.22), 0.95),
    ("eclipse_fangs", "Sword_dagger", True, (1.0, 0.3, 0.45), 0.9),
    ("emberclaw_fangs", "Sword_dagger", True, (1.0, 0.4, 0.1), 0.95),
    ("gladiator_moonfangs", "Sword_dagger", True, (1.0, 0.78, 0.3), 0.9),
    ("warrior_default", "Sword_aldric", False, (1.0, 0.45, 0.15), 0.0),
    ("lunar_greatblade", "Sword_oathblade", False, (0.56, 0.82, 1.0), 0.0),
    ("eclipse_reaver", "Sword_volkan", False, (0.68, 0.38, 1.0), 0.85),
    ("gladiator_moonbrand", "Sword_aldric", False, (1.0, 0.8, 0.3), 0.85),
]

def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in engines else 'BLENDER_EEVEE'
    sc.render.resolution_x = sc.render.resolution_y = 256
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    try:
        sc.eevee.use_bloom = True; sc.eevee.bloom_intensity = 0.08
    except Exception: pass
    sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.05, 0.07, 1)
    sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    return sc

def import_weapon(model, color, hue=0.0):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(res, "Models", model + ".glb"))
    objs = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    tex = os.path.join(res, "Models", "Tex", model + "_Base.jpg")
    img = bpy.data.images.load(tex) if os.path.exists(tex) else None
    m = bpy.data.materials.new(model + "_ikon"); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Metallic"].default_value = 0.6; bsdf.inputs["Roughness"].default_value = 0.35
    if img:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img
        # Renk değiştirme: dokunun parlaklığı korunur, tonu silahın rengine döner (efsanevi silahlar ayırt edilsin)
        tint = nt.nodes.new("ShaderNodeMix"); tint.data_type = 'RGBA'; tint.blend_type = 'COLOR'
        tint.inputs["Factor"].default_value = hue
        nt.links.new(t.outputs["Color"], tint.inputs["A"]); tint.inputs["B"].default_value = (*color, 1)
        nt.links.new(tint.outputs["Result"], bsdf.inputs["Base Color"])
        # Açık renkli yerler (bıçak, rünler) silahın renginde parlar
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
        mix.inputs["Factor"].default_value = 1.0
        nt.links.new(tint.outputs["Result"], mix.inputs["A"]); mix.inputs["B"].default_value = (*color, 1)
        key = "Emission Color" if "Emission Color" in bsdf.inputs else "Emission"
        nt.links.new(mix.outputs["Result"], bsdf.inputs[key])
        if "Emission Strength" in bsdf.inputs: bsdf.inputs["Emission Strength"].default_value = 0.9
    for o in objs: o.data.materials.clear(); o.data.materials.append(m)
    # Tek obje altında topla, boyunu 2'ye ölçekle, merkeze al
    root = bpy.data.objects.new("silah", None); bpy.context.scene.collection.objects.link(root)
    for o in objs:
        if o.parent is None or o.parent not in objs: o.parent = root
    bpy.context.view_layer.update()
    mn = mathutils.Vector((1e9,) * 3); mx = mathutils.Vector((-1e9,) * 3)
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ mathutils.Vector(c); mn = mathutils.Vector(map(min, mn, w)); mx = mathutils.Vector(map(max, mx, w))
    size = max((mx - mn)); ctr = (mn + mx) / 2
    s = 2.0 / max(size, 1e-4)
    root.scale = (s, s, s); root.location = -ctr * s
    holder = bpy.data.objects.new("tutucu", None); bpy.context.scene.collection.objects.link(holder)
    root.parent = holder
    return holder

for icon_id, model, pair, col, hue in ICONS:
    sc = setup_scene()
    w1 = import_weapon(model, col, hue)
    # Uzun ekseni bul ve çapraz (45°) yatır
    w1.rotation_euler = (0, math.radians(-40), 0)
    if pair:
        w2 = import_weapon(model, col, hue)
        # İki hançer X şeklinde çapraz (ikincisi aynalı)
        w1.rotation_euler = (0, math.radians(-34), 0); w1.location = (-0.18, 0, 0); w1.scale = (0.92, 0.92, 0.92)
        w2.rotation_euler = (0, math.radians(34), 0); w2.location = (0.18, 0.08, 0); w2.scale = (-0.92, 0.92, 0.92)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.3 if pair else 2.15
    cam.location = (0, -6, 0); cam.rotation_euler = (math.radians(90), 0, 0)
    for loc, en, c in (((2.5, -4, 3), 3.5, (1, 1, 1)), ((-3, -2, -1), 2.0, col), ((0, 3, 2), 3.0, col)):
        L = bpy.data.objects.new("isik", bpy.data.lights.new("isik", 'SUN')); L.data.energy = en; L.data.color = c
        L.location = loc; L.rotation_euler = (mathutils.Vector((0, 0, 0)) - mathutils.Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        sc.collection.objects.link(L)
    sc.render.filepath = os.path.join(out, icon_id + ".png")
    bpy.ops.render.render(write_still=True)
    print("IKON", icon_id)
