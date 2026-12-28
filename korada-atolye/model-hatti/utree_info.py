import bpy, sys
S='/tmp/claude-0/s/501060920150/scratchpad/'
def rep(tag):
    print('=====',tag)
    for o in bpy.context.scene.objects:
        x=''
        if o.type=='MESH':
            me=o.data; me.calc_loop_triangles(); x=f"v={len(me.vertices)} tris={len(me.loop_triangles)} uv={[u.name for u in me.uv_layers]} mats={[m.name if m else None for m in me.materials]} groups={len(o.vertex_groups)} keys={len(me.shape_keys.key_blocks) if me.shape_keys else 0} mods={[m.type for m in o.modifiers]} col={[c.name for c in me.color_attributes]}"
        if o.type=='ARMATURE': x=f"bones={len(o.data.bones)}"
        print(o.type,o.name,'dim',[round(v,3) for v in o.dimensions],'loc',[round(v,2) for v in o.matrix_world.translation],'scale',[round(v,3) for v in o.matrix_world.to_scale()],x)
    print('actions',[(a.name,[round(v,1) for v in a.frame_range]) for a in bpy.data.actions]); print('images',[(i.name,i.size[:]) for i in bpy.data.images])
    for m in bpy.data.materials:
        if m.use_nodes: print('mat',m.name,[(n.type,n.image.name if n.type=='TEX_IMAGE' and n.image else '') for n in m.node_tree.nodes][:14])
bpy.ops.wm.read_factory_settings(use_empty=True)
if sys.argv[1]=='1': bpy.ops.import_scene.fbx(filepath=S+'src/usertree1/source/Tree.fbx'); rep('pine')
else:
    import glob; f=glob.glob(S+'src/usertree2/source/*.blend')[0]; bpy.ops.wm.open_mainfile(filepath=f,load_ui=False,use_scripts=False); rep('anim')
