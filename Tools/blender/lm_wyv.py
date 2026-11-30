import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[-1])
o=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
vs=[o.matrix_world@v.co for v in o.data.vertices]
def avg(l): return round(sum(l)/len(l),3) if l else None
for zz in [0.02,0.06,0.12,0.2,0.28,0.35,0.42,0.5,0.56,0.62,0.68,0.74,0.8,0.86]:
    b=[v for v in vs if abs(v.z-zz)<0.012]
    front=[v for v in b if v.y<-0.1]
    print(f"z{zz:.2f} all x[{min(v.x for v in b):.2f},{max(v.x for v in b):.2f}] front n={len(front)} x[{min((v.x for v in front),default=0):.2f},{max((v.x for v in front),default=0):.2f}] y[{min((v.y for v in front),default=0):.2f},{max((v.y for v in front),default=0):.2f}]")
# kollar: öndeki ve |x|>0.12 olan noktalar
arm=[v for v in vs if v.y<-0.12 and abs(v.x)>0.13 and 0.3<v.z<0.7]
print("ARM L z",avg([v.z for v in arm if v.x>0]),"x max",max((v.x for v in arm if v.x>0),default=0),"x by z",[(round(z,2),avg([v.x for v in arm if v.x>0 and abs(v.z-z)<0.02])) for z in (0.4,0.45,0.5,0.55,0.6,0.65)])
legs=[v for v in vs if v.z<0.25 and v.y<0.0]
print("LEG Lx",avg([v.x for v in legs if v.x>0]),"Rx",avg([v.x for v in legs if v.x<0]),"y",avg([v.y for v in legs]))
tail=[v for v in vs if v.y>0.1]
print("TAIL n",len(tail),"y max",max(v.y for v in tail),"z at ymax",[round(v.z,2) for v in tail if v.y>max(t.y for t in tail)-0.02][:3])
wing=[v for v in vs if abs(v.x)>0.3]
print("WING z",min(v.z for v in wing),max(v.z for v in wing),"y",min(v.y for v in wing),max(v.y for v in wing))
head=[v for v in vs if v.z>0.75]; print("HEAD y",min(v.y for v in head),max(v.y for v in head),"x",min(v.x for v in head),max(v.x for v in head))
