import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
def flat(mode='albedo'):
    # emission-only materials so the render is the raw texture colour
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        nt=m.node_tree; b=[n for n in nt.nodes if n.type=='BSDF_PRINCIPLED']
        if not b: continue
        b=b[0]; out=[n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'][0]
        e=nt.nodes.new('ShaderNodeEmission')
        if mode=='albedo':
            if b.inputs['Base Color'].links: nt.links.new(b.inputs['Base Color'].links[0].from_socket,e.inputs[0])
            else: e.inputs[0].default_value=b.inputs['Base Color'].default_value
        else:
            g=nt.nodes.new('ShaderNodeNewGeometry'); v=nt.nodes.new('ShaderNodeVectorTransform'); v.vector_type='NORMAL'; v.convert_from='WORLD'; v.convert_to='CAMERA'
            src=b.inputs['Normal'].links[0].from_socket if b.inputs['Normal'].links else g.outputs['Normal']
            nt.links.new(src,v.inputs[0]); a=nt.nodes.new('ShaderNodeVectorMath'); a.operation='MULTIPLY_ADD'; a.inputs[1].default_value=(.5,.5,-.5); a.inputs[2].default_value=(.5,.5,.5)
            nt.links.new(v.outputs[0],a.inputs[0]); nt.links.new(a.outputs[0],e.inputs[0])
        al=b.inputs['Alpha']
        if al.links:
            t=nt.nodes.new('ShaderNodeBsdfTransparent'); mx=nt.nodes.new('ShaderNodeMixShader'); nt.links.new(al.links[0].from_socket,mx.inputs[0]); nt.links.new(t.outputs[0],mx.inputs[1]); nt.links.new(e.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],out.inputs['Surface'])
        else: nt.links.new(e.outputs[0],out.inputs['Surface'])
if __name__=='__main__':
    src,node,out,w,h=sys.argv[1],sys.argv[2],sys.argv[3],int(sys.argv[4]),int(sys.argv[5])
    reset(); obs=import_gltf(PH+f'{src}/{src}.gltf')
    for o in list(meshes(obs)):
        if node not in o.name: bpy.data.objects.remove(o)
    ms=[o for o in bpy.data.objects if o.type=='MESH']
    for o in ms: bake_xf(o)
    o=join(ms); lo,hi=bbox(o); c=(lo+hi)/2; print(node,ntris(o),np.round(lo,2),np.round(hi,2))
    flat(); s=max((hi-lo)[2],(hi-lo)[0]*h/w)*1.02
    cam_look((c[0],c[1]-50,c[2]),c,ortho=s if h>w else s*w/h); sc=bpy.context.scene; sc.cycles.transparent_max_bounces=64
    render(out,w,h,samples=16,transparent=True,denoise=False,sky=None,sun=0,view='Raw')
