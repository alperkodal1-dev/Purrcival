import bpy, sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[-1])
o=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
vs=[o.matrix_world@v.co for v in o.data.vertices]
def avg(l): return sum(l)/len(l) if l else float('nan')
low=[v for v in vs if v.z<0.08]
print("FOOT L x",avg([v.x for v in low if v.x>0]),"y",avg([v.y for v in low if v.x>0]),"R x",avg([v.x for v in low if v.x<0]))
for zz in (0.1,0.14,0.18):
  b=[v for v in vs if abs(v.z-zz)<0.01 and v.y<0.05]
  print("legband",zz,"Lx",avg([v.x for v in b if v.x>0]),"Rx",avg([v.x for v in b if v.x<0]),"y",avg([v.y for v in b]))
for xx in (0.2,0.25,0.3,0.35,0.4,0.43):
  b=[v for v in vs if abs(v.x-xx)<0.01]
  if b: print("arm x",xx,"z",min(v.z for v in b),max(v.z for v in b),"y",min(v.y for v in b),max(v.y for v in b))
for zz in (0.5,0.56,0.6,0.62):
  b=[v for v in vs if abs(v.z-zz)<0.008 and abs(v.x)<0.15]
  print("neck",zz,"y",min(v.y for v in b) if b else 0,max(v.y for v in b) if b else 0)
back=[v for v in vs if v.y>0.12]
print("back verts",len(back),"z",min(v.z for v in back),max(v.z for v in back))
front=[v for v in vs if v.y<-0.2]
print("front verts",len(front),"z",min(v.z for v in front) if front else 0,max(v.z for v in front) if front else 0)
