import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=sys.argv[-1])
o=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
vs=[o.matrix_world@v.co for v in o.data.vertices]
c=sorted(v.z for v in vs if abs(v.x)<0.15 and abs(v.y)<0.15); print("FLOOR",c[len(c)//2],c[0],c[-1])
r=[(v.x**2+v.y**2)**0.5 for v in vs if v.z<c[len(c)//2]+0.02]; print("FLATR",sorted(r)[int(len(r)*0.6)])
