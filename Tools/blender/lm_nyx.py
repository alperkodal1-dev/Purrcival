import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[-1])
o=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
vs=[o.matrix_world@v.co for v in o.data.vertices]
xs=[v.x for v in vs];ys=[v.y for v in vs];zs=[v.z for v in vs]
print("BB x",min(xs),max(xs),"y",min(ys),max(ys),"z",min(zs),max(zs))
for zz in [0.02,0.08,0.15,0.22,0.3,0.38,0.46,0.54,0.62,0.7,0.78,0.86,0.94]:
    b=[v for v in vs if abs(v.z-zz)<0.012]
    if not b: continue
    c=[v for v in b if abs(v.x)<0.12]
    print(f"z{zz:.2f} x[{min(v.x for v in b):.2f},{max(v.x for v in b):.2f}] y[{min(v.y for v in b):.2f},{max(v.y for v in b):.2f}] center-y[{min((v.y for v in c),default=0):.2f},{max((v.y for v in c),default=0):.2f}]")
def avg(l): return round(sum(l)/len(l),3) if l else None
feet=[v for v in vs if v.z<0.06]
print("FEET Lx",avg([v.x for v in feet if v.x>0]),"Rx",avg([v.x for v in feet if v.x<0]),"y",avg([v.y for v in feet if v.y<0.1]))
arms=[v for v in vs if v.y<-0.1 and abs(v.x)>0.12 and 0.25<v.z<0.6]
for zz in (0.3,0.36,0.42,0.48,0.54):
    a=[v for v in arms if abs(v.z-zz)<0.02 and v.x>0]
    print("ARMz",zz,"x",avg([v.x for v in a]),"y",avg([v.y for v in a]),len(a))
tail=[v for v in vs if v.y>0.15]; print("TAIL ymax",max(v.y for v in tail) if tail else None)
