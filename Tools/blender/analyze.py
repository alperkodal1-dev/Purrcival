import bpy, sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH']
o=objs[0]; print("OBJ",o.name,len(objs))
import mathutils
vs=[o.matrix_world@v.co for v in o.data.vertices]
xs=[v.x for v in vs];ys=[v.y for v in vs];zs=[v.z for v in vs]
print("X",min(xs),max(xs),"Y",min(ys),max(ys),"Z",min(zs),max(zs))
H=max(zs)-min(zs);z0=min(zs)
for f in [0.02,0.05,0.1,0.15,0.2,0.25,0.3,0.35,0.4,0.45,0.5,0.55,0.6,0.7,0.8,0.9,0.97]:
    band=[v for v in vs if abs((v.z-z0)/H-f)<0.012]
    if not band: continue
    bx=[v.x for v in band]; by=[v.y for v in band]
    L=[v.x for v in band if v.x<0]; R=[v.x for v in band if v.x>0]
    print(f"{f:.2f} n={len(band)} x[{min(bx):.3f},{max(bx):.3f}] y[{min(by):.3f},{max(by):.3f}]")
