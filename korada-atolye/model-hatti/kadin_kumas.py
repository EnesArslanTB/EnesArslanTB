# trousers and top of the castaway: the own body grown, remeshed and draped as cloth so that the creases come by themselves; cut into sewing panels
import sys,time,pickle; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin import *; import bmesh
FACE_B=[('head/head-oval',.30),('head/head-scale-vert-decr',.20),('chin/chin-triangle',.55),('chin/chin-width-decr',.55),*both('cheek/*-cheek-bones-incr',.55),*both('cheek/*-cheek-volume-decr',.20),('nose/nose-scale-horiz-decr',.6),('nose/nose-point-width-decr',.6),('nose/nose-point-up',.25),('nose/nose-volume-decr',.5),('nose/nose-curve-concave',.1),('nose/nose-nostrils-width-decr',.4),*both('eyes/*-eye-scale-incr',.75),*both('eyes/*-eye-height2-incr',.05),*both('eyes/*-eye-corner2-up',.35),*both('eyes/*-eye-bag-decr',.7),*both('eyes/*-eye-trans-out',.15),('mouth/mouth-lowerlip-volume-incr',.35),('mouth/mouth-upperlip-volume-incr',.30),('mouth/mouth-lowerlip-height-incr',.20),('mouth/mouth-upperlip-height-incr',.25),('mouth/mouth-scale-horiz-decr',.10),('mouth/mouth-angles-down',.20),('mouth/mouth-cupidsbow-incr',.4),('forehead/forehead-nubian-incr',.10),('forehead/forehead-scale-vert-decr',.35),('forehead/forehead-temple-incr',.2),('neck/neck-scale-horiz-decr',.2)]
BUST=[('breast/breast-point-decr',.7),('breast/nipple-point-decr',1.),('breast/nipple-size-decr',1.),('breast/breast-trans-up',.35),('breast/breast-volume-vert-up',.35)]
LID=[(EX_+'eye-left-closure',.05),(EX_+'eye-right-closure',.05)]
def kadin(): return Kadin(BODY+BUST+FACE_B+LID)
gy=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1); by=lambda a: np.stack([a[:,0],-a[:,2],a[:,1]],1)
def getv(o): v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); return gy(v.reshape(-1,3).astype(float))
def setv(o,P): o.data.vertices.foreach_set('co',by(np.asarray(P)).astype(np.float32).ravel()); o.data.update()
def getn(o): n=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('normal',n); return gy(n.reshape(-1,3).astype(float))
def mk(name,P,F): me=bpy.data.meshes.new(name); me.from_pydata(by(np.asarray(P)).tolist(),[],[list(map(int,f)) for f in F]); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); me.update(); return o
def faces(o): return [list(p.vertices) for p in o.data.polygons]
def solid(name,p,sub=1):  # closed body with capped ends, finer
    o=mk(name,p.P,p.F); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0); bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free()
    if sub: m=o.modifiers.new('s','SUBSURF'); m.levels=sub; m.render_levels=sub; apply_mod(o,m)
    return o
def rm(o,v): m=o.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=v; apply_mod(o,m)
def relax(o,k,n): m=o.modifiers.new('s','SMOOTH'); m.factor=k; m.iterations=n; apply_mod(o,m)
def longer(y,*k):  # cloth that is longer than the way it has to cover: new heights from local factors
    g=np.linspace(0,1.7,1701); f=np.interp(g,[a for a,_ in k],[b for _,b in k]); c=np.r_[0,np.cumsum((f[1:]+f[:-1])/2*np.diff(g))]; return np.interp(y,g,c)
def drape(o,col,frames,pin,rest=None,**kw):
    sc=bpy.context.scene; sc.frame_start=1; sc.frame_end=frames; col.modifiers.new('c','COLLISION'); col.collision.thickness_outer=kw.pop('outer',.006); col.collision.cloth_friction=kw.pop('friction',6)
    if rest is not None:  # starts long and is pushed together: the pinned rings travel to their place
        P=getv(o); setv(o,rest); o.shape_key_add(name='Basis'); k=o.shape_key_add(name='end'); k.data.foreach_set('co',by(P).astype(np.float32).ravel()); k.value=0; k.keyframe_insert('value',frame=1); k.value=1; k.keyframe_insert('value',frame=int(frames*.62))
    m=o.modifiers.new('cloth','CLOTH'); s=m.settings; cs=m.collision_settings; m.point_cache.frame_start=1; m.point_cache.frame_end=frames; cs.distance_min=kw.pop('dist',.003); cs.collision_quality=3; cs.use_self_collision=kw.pop('selfc',False); cs.self_distance_min=.004; g=o.vertex_groups.new(name='pin'); [g.add([int(i)],float(w),'REPLACE') for i,w in enumerate(pin) if w>0]; s.vertex_group_mass='pin'; s.pin_stiffness=kw.pop('pins',1.)
    for k,v in kw.items(): setattr(s,k,v)
    for f in range(1,frames+1): sc.frame_set(f)
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); r=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',r); return gy(r.reshape(-1,3).astype(float))
CLOTH=dict(quality=7,mass=.25,tension_stiffness=20,compression_stiffness=20,shear_stiffness=7,bending_stiffness=.12,tension_damping=6,compression_damping=6,shear_damping=6,bending_damping=.4,air_damping=2)
ip=lambda y,*k: np.interp(y,[a for a,_ in k],[b for _,b in k])
def limb(s,W,*q): return W[:,[i for i,x in enumerate(s.names) if x.startswith(q)]].sum(1)
def calm(b):  # the body under tight cloth: no small forms on the chest
    P=b.P; c=np.array([.072,1.335,.085]); w=np.exp(-(((np.abs(P[:,0])-c[0])/.055)**4+((P[:,1]-c[1])/.055)**4))*(P[:,2]>.02); return smooth(P,b.F,8,.5,w)
def trousers(s,vox=.0080,frames=40):
    t=time.time(); reset(); b=weld(s.skinpart()); arm=limb(s,b.W,'upperarm','lowerarm','hand','clavicle','thumb','index','middle','ring','pinky'); p=b.copy().keep([(b.P[f][:,1]<1.24).all() and (b.P[f][:,1]>.27).all() and arm[f].max()<.3 for f in b.F]); p=split(p)[0]; o=solid('p',p); rm(o,.0095); P=getv(o); N=getn(o); y=P[:,1]
    sg=np.sign(P[:,0]); inner=np.clip(-N[:,0]*sg,0,1)  # towards the other leg
    k=ip(y,(.30,.006),(.40,.006),(.50,.007),(.532,.005),(.550,.007),(.575,.019),(.64,.020),(.74,.016),(.86,.0125),(.96,.0100),(1.03,.0090),(1.09,.0070),(1.135,.004),(1.25,.004)); k=k*(1-.45*inner*ss(.62,.80,y)); setv(o,P+N*k[:,None]); rm(o,vox); relax(o,.5,3); P=getv(o); y=P[:,1]
    pin=np.zeros(len(P)); pin[np.abs(y-.541)<.009]=1; pin[y>1.130]=1; pin[y<.385]=1; pin[(y>1.105)&(y<=1.130)]=.30; kl=((.0,1.),(.385,1.),(.40,1.16),(.52,1.16),(.545,1.),(.556,1.32),(.66,1.25),(.74,1.12),(.86,1.05),(.95,1.06),(1.05,1.06),(1.11,1.04),(1.135,1.)); col=mk('col',b.P,b.F); R=P.copy(); R[:,1]=longer(y,*kl); R[:,1]+=1.135-longer(np.array([1.135]),*kl)[0]; ax=np.stack([np.where(P[:,0]>0,1,-1)*.105*ss(1.0,.86,y),np.zeros(len(P)),np.full(len(P),-.025)],1); w=ip(y,(.385,1.),(.40,1.02),(.53,1.02),(.545,1.0),(.565,1.08),(.70,1.04),(.95,1.02),(1.07,1.02),(1.13,1.)); R[:,[0,2]]=ax[:,[0,2]]+(P-ax)[:,[0,2]]*w[:,None]; print('trousers',len(P),'verts',round(time.time()-t,1))
    F=faces(o); X=drape(o,col,frames,pin,R,**CLOTH); d=np.linalg.norm(X-P,axis=1); print('draped',round(time.time()-t,1),'s, moved',d.mean().round(4),d.max().round(3)); return X,F,P
def top(s,vox=.0080,frames=32):
    t=time.time(); reset(); b=weld(s.skinpart()); b.P=calm(b); sh=np.abs(b.P[:,0]); p=b.copy(); ok=[(b.P[f][:,1]>.98).all() and (b.P[f][:,1]<1.640).all() and (sh[f]<.235).all() and not ((b.P[f][:,1]>1.575)&(b.P[f][:,2]>.015)).any() for f in b.F]; p=split(p.keep(ok))[0]; o=solid('t',p); rm(o,.0090); P=getv(o); N=getn(o); y=P[:,1]; k=ip(y,(1.0,.004),(1.150,.0045),(1.20,.0065),(1.26,.006),(1.32,.0045),(1.60,.0040)); setv(o,P+N*k[:,None]); rm(o,vox); relax(o,.5,4); P=getv(o); y=P[:,1]; N=getn(o)
    bust=np.exp(-((P[:,0]/.115)**4+((y-1.335)/.080)**4))*(P[:,2]>.0); A=adj(faces(o),len(P)); D=np.maximum(np.asarray(A.sum(1)).ravel(),1)[:,None]; Q=P.copy()
    for _ in range(90): Q=Q+((A@Q)/D-Q)*.5*bust[:,None]
    fw=((Q-P)*N).sum(1)*bust; P=P+N*np.clip(fw,-.0015,.018)[:,None]; setv(o,P)  # the cloth spans the hollow between the breasts
    pin=np.zeros(len(P)); pin[y>1.505]=1; pin[y<1.157]=1; pin[np.abs(P[:,0])>.150]=1; kl=((0,1.),(1.157,1.),(1.167,1.17),(1.215,1.12),(1.265,1.03),(1.32,.995),(1.42,.995),(1.50,1.),(1.7,1.)); col=mk('col',b.P,b.F); R=P.copy(); R[:,1]=longer(y,*kl); R[:,1]+=1.505-longer(np.array([1.505]),*kl)[0]; w=ip(y,(1.157,1.),(1.170,1.025),(1.22,1.025),(1.29,1.),(1.6,1.)); R[:,[0,2]]=(P[:,[0,2]]-[0,-.03])*w[:,None]+[0,-.03]; print('top',len(P),'verts',round(time.time()-t,1)); F=faces(o); X=drape(o,col,frames,pin,R,**{**CLOTH,'bending_stiffness':.2}); d=np.linalg.norm(X-P,axis=1); print('draped',round(time.time()-t,1),'s, moved',d.mean().round(4),d.max().round(3)); return X,F,P
ARMH=((1.355,.170),(1.372,.140),(1.41,.127),(1.46,.119),(1.53,.113),(1.60,.10))
def topcut(P): y=P[:,1]; a=np.where(y>1.355,ip(y,*ARMH)-np.abs(P[:,0]),1.); n=1.560+.30*np.clip(-P[:,2]-.06,-.10,.04)-y; return a,n
if __name__=='__main__':
    s=kadin(); w=sys.argv[1]; X,F,P=(trousers if w=='pantolon' else top)(s); pickle.dump((X,F,P),open(YK+f'out/{w}.pkl','wb')); reset(); b=s.skinpart(); b.P=calm(b) if w!='pantolon' else b.P; bl(b,imgmat('skin',MH+'skins/young_caucasian_female2/young_lightskinned_female_diffuse2.png',.5))
    m=bpy.data.materials.new('c'); m.use_nodes=True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.16,.17,.11,1) if w=='pantolon' else (.55,.55,.50,1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.85; q=Part(X,F,[np.zeros((len(f),2)) for f in F],np.zeros((len(X),1)),name='c'); q=clip(q,(q.P[:,1]-.385) if w=='pantolon' else (q.P[:,1]-1.132)); q=clip(q,1.160-q.P[:,1]) if w=='pantolon' else clip(clip(q,topcut(q.P)[0]),1.560+.30*np.clip(-clip(q,topcut(q.P)[0]).P[:,2]-.06,-.10,.04)-clip(q,topcut(q.P)[0]).P[:,1]); bl(q,m); show('kumas_'+w,None,((0,.74,2.1,50),(50,.74,2.1,50),(180,.74,2.1,50)) if w=='pantolon' else ((0,1.33,1.5,50),(50,1.33,1.5,50),(180,1.33,1.5,50)),430,640,12)
