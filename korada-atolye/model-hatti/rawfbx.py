import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from ufbx import *
import addon_utils, importlib
def clusters(path):
    bpy.ops.preferences.addon_enable(module='io_scene_fbx') if 'io_scene_fbx' not in bpy.context.preferences.addons else None
    P=importlib.import_module('io_scene_fbx.parse_fbx'); root,ver=P.parse(path); ob=next(e for e in root.elems if e.id==b'Objects'); cn=next(e for e in root.elems if e.id==b'Connections'); nm={}; C={}
    for e in ob.elems:
        if e.id==b'Model': nm[e.props[0]]=e.props[1].split(b'\x00')[0].decode()
        if e.id==b'Deformer' and e.props[2]==b'Cluster':
            d={q.id:q.props[0] for q in e.elems if q.props}; C[e.props[0]]=(np.array(d.get(b'Transform')).reshape(4,4).T,np.array(d.get(b'TransformLink')).reshape(4,4).T,d.get(b'Indexes'),d.get(b'Weights'))
    out={}
    for c in cn.elems:
        a,b=c.props[1],c.props[2]
        if b in C and a in nm: out[nm[a]]=C[b]
    return out
if __name__=='__main__':
    for path,mesh in((S+'src/userbear/inner/04_Bear.fbx','bear'),(S+'src/userdeer/source/deer.fbx','deer')):
        u=U(path,mesh); C=clusters(path); V=u.bind(); co=np.empty(len(u.ob.data.vertices)*3,np.float32); u.ob.data.vertices.foreach_get('co',co); co=co.reshape(-1,3); print(mesh,'local box',co.min(0),co.max(0),'world rest box',V.min(0).round(4),V.max(0).round(4)); B=[]
        for n,(T,L,ix_,w) in list(C.items()): M=L@T; B.append(M); 
        print(' bind matrices agree',np.abs(np.array(B)-B[0]).max().round(5)); print(B[0].round(4)); b=co@B[0][:3,:3].T+B[0][:3,3]; print(' true bind box',b.min(0).round(3),b.max(0).round(3))
        for n in list(C)[:3]+[k for k in C if 'Head' in k]: print('  ',n,'link pos',C[n][1][:3,3].round(3),'blender rest',u.rest[u.names.index(n)][:3,3].round(4))
