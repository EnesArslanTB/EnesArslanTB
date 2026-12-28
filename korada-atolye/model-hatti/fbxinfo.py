import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
p=sys.argv[-1]
try: bpy.ops.import_scene.fbx(filepath=p)
except Exception as e: print('IMPORT FAIL',str(e)[:300]); sys.exit()
for o in bpy.data.objects:
    print(o.type,o.name,'parent',o.parent.name if o.parent else None,'scale',[round(x,4) for x in o.scale],'rot',[round(x,2) for x in o.rotation_euler],'dim',[round(x,3) for x in o.dimensions])
    if o.type=='MESH': print('   verts',len(o.data.vertices),'polys',len(o.data.polygons),'uv',[u.name for u in o.data.uv_layers],'mats',[m.name if m else None for m in o.data.materials],'groups',len(o.vertex_groups),'shape',bool(o.data.shape_keys))
    if o.type=='ARMATURE': print('   bones',len(o.data.bones),[b.name for b in o.data.bones])
for a in bpy.data.actions: print('ACTION',a.name,[round(x,1) for x in a.frame_range],len(a.fcurves))
print('fps',bpy.context.scene.render.fps)
