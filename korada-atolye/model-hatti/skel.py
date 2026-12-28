import json,struct,sys,numpy as np
def load(p):
    b=open(p,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); o=20+n; bn=struct.unpack('<I',b[o:o+4])[0]; return j,b[o+8:o+8+bn]
def acc(j,b,i):
    a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; t={5126:'f4',5123:'u2',5121:'u1',5125:'u4',5122:'i2',5120:'i1'}[a['componentType']]; c={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
    o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride')
    if st and st!=np.dtype(t).itemsize*c:
        r=np.lib.stride_tricks.as_strided(np.frombuffer(b,np.uint8,offset=o)[:st*(a['count']-1)+np.dtype(t).itemsize*c],(a['count'],np.dtype(t).itemsize*c),(st,1)).copy(); return np.frombuffer(r.tobytes(),t).reshape(-1,c)
    return np.frombuffer(b,t,a['count']*c,o).reshape(-1,c)
if __name__=='__main__':
    for p in sys.argv[1:]:
        j,b=load(p); print('##',p.split('/')[-1],'nodes',len(j['nodes']),'skins',len(j.get('skins',[])),'anims',[(a['name'],len(a['channels'])) for a in j.get('animations',[])][:4], j.get('extensionsUsed'))
        if j.get('animations'):
            a=j['animations'][0]; s=a['samplers'][a['channels'][0]['sampler']]; T=acc(j,b,s['input']); print('  dur',float(T[-1][0]),'keys',len(T),'paths',sorted({c['target']['path'] for c in a['channels']}),s.get('interpolation'))
