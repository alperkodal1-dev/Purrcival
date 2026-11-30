import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
for o in bpy.context.scene.objects:
    info=o.type
    if o.type=='MESH':
        me=o.data; vs=[o.matrix_world@v.co for v in me.vertices]
        info+=f" verts={len(me.vertices)} tris~{sum(len(p.vertices)-2 for p in me.polygons)} z[{min(v.z for v in vs):.3f},{max(v.z for v in vs):.3f}] x[{min(v.x for v in vs):.3f},{max(v.x for v in vs):.3f}] mats={[m.name for m in me.materials]}"
    if o.type=='ARMATURE': info+=f" bones={len(o.data.bones)} {[b.name for b in o.data.bones][:8]}"
    print("OBJ",o.name,info)
print("IMGS",[(i.name,tuple(i.size)) for i in bpy.data.images]); print("ACTS",[a.name for a in bpy.data.actions])
