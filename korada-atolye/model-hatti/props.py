# converts Poly Haven models to light game meshes + texture tiles.  props.py id...   (no args: all)
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
import json
from PIL import Image
OUT=S+'out/props/'; TIL=S+'out/tiles/'
# id: (model, node filters (include|!exclude), tris0, tris1, texture size, options)
P={
 'crate_s':('wooden_crate_01','',900,220,512,{}),
 'crate_b':('wooden_crate_02','',900,220,512,{}),
 'crate_m':('wooden_military_crate','',1500,300,512,{'close':('lid',)}),
 'crate_a':('old_military_crate','_a',1200,260,512,{}),
 'chest':('treasure_chest','',2400,450,512,{}),
 'drum':('barrel_03','',800,180,512,{'tint':'ochre'}),
 'keg':('wine_barrel_01','',1000,220,512,{}),
 'toolbox':('metal_toolbox','',1300,220,512,{}),
 'medbox':('medical_box','',1000,200,512,{}),
 'cardbox':('cardboard_box_01','',500,130,512,{}),
 'suitcase':('vintage_suitcase','01',900,180,512,{}),
 'firepit':('stone_fire_pit','',1500,320,512,{}),
 'stove':('barrel_stove','',1500,320,512,{}),
 'vice':('bench_vice_01','',1100,200,512,{}),
 'drill':('old_drill_press','!cable',2400,450,512,{}),
 'compressor':('old_military_compressor','',2600,500,512,{}),
 'bed':('old_bed_frame','',2000,420,512,{}),
 'table1':('WoodenTable_01','',500,130,512,{}),
 'bench':('painted_wooden_bench','',460,130,512,{}),
 'bucket':('wooden_bucket_02','',900,180,512,{}),
 'planter':('planter_box_01','',800,160,512,{}),
 'ladder':('wooden_ladder','',700,200,512,{}),
 'radio':('vintage_radio_transceiver','!antenna&!cable&!plug',2600,450,512,{}),
 'lantern':('Lantern_01','',2200,350,512,{}),
 'wlantern':('wooden_lantern_01','',1400,260,512,{}),
 'searchlight':('portable_searchlight','',1600,300,512,{}),
 'pipe1':('modular_industrial_pipes_01','pipe01',420,110,512,{}),
 'pipe2':('modular_industrial_pipes_01','pipe02',520,130,512,{}),
 'pipe3':('modular_industrial_pipes_01','pipe03',520,130,512,{}),
 'pipe4':('modular_industrial_pipes_01','pipe04',900,200,512,{}),
 'pipe5':('modular_industrial_pipes_01','pipe05',520,130,512,{}),
 'pipe6':('modular_industrial_pipes_01','pipe06',620,150,512,{}),
 'pipe7':('modular_industrial_pipes_01','pipe07',620,150,512,{}),
 'pipe8':('modular_industrial_pipes_01','pipe08',520,130,512,{}),
 'buoy':('ocean_buoy','',2000,400,512,{}),
 'marker':('lateral_sea_marker','',1700,320,512,{}),
 'crane':('overhead_crane','',4200,900,512,{}),
 'lamp1':('street_lamp_01','',1500,280,512,{}),
 'lamp2':('street_lamp_02','',1500,280,512,{}),
 'lifebuoy':('lifebuoy','',900,160,512,{}),
 'lifevest':('life_jacket','',900,160,512,{}),
 'drawer':('vintage_wooden_drawer_01','',1000,180,512,{}),
 'rack':('worn_metal_rack','',800,200,512,{}),
 'shelf':('wooden_bookshelf_worn','',500,140,512,{}),
 'stool':('wooden_stool_01','',600,130,512,{}),
 'table2':('wooden_table_02','',196,96,512,{}),
 'daybed':('vintage_day_bed','',1400,280,512,{}),
 'cannon':('cannon_01','!ball',2800,500,512,{}),
 'tyre':('old_tyre','',600,120,512,{}),
 'handtruck':('hand_truck','',900,200,512,{}),
 'gate':('large_iron_gate','',1800,420,512,{}),
 'hanglight':('caged_hanging_light','',1100,200,512,{}),
 'ubox':('utility_box_02','',700,140,512,{}),
 'jerrycan':('metal_jerrycan','',900,150,512,{'tint':'olive'}),
 'basket':('wicker_basket_01','',1000,200,512,{}),
 'oilcan':('small_oil_can_01','',600,120,512,{}),
 'boots':('rubber_boots','dirt',1100,200,512,{}),
 'tape':('medical_tape','',300,80,512,{}),
 'ammobox':('ammo_box','',900,160,512,{}),
 'flask':('modified_thermos','',1300,220,512,{}),
 'can_tom':('long_life_food','tomatoes',360,90,512,{}),
 'can_bean':('long_life_food','beans',360,90,512,{}),
 'can_sard':('long_life_food','sardines',360,90,512,{}),
 'can_cond':('russian_food_cans_01','cond',360,90,512,{}),
 'can_fish':('russian_food_cans_01','fish',360,90,512,{}),
 'saltbox':('russian_food_cans_01','salt',160,60,512,{}),
 'can_rust':('can_rusted','',420,90,512,{}),
 'compass':('seadogs_compass','',1400,250,512,{}),
 'binocular':('vintage_binocular','',2200,300,1024,{}),
 'torchlight':('signal_flashlight','',1500,250,512,{}),
 # held items keep more detail
 'axe':('wooden_axe_03','',2600,350,1024,{}),
 'pick':('picke_dirty_01','',2600,350,1024,{}),
 'hammer':('cross_pein_hammer','',1800,250,1024,{}),
 'machete':('machete','',2000,250,1024,{}),
 'rifle':('bolt_action_rifle_7_62','!scope&!bullet&!wrap',7500,900,1024,{}),
 'pistol':('service_pistol','_b',4500,500,1024,{'extra':'magazine_loaded'}),
 'grenade':('stick_grenade','',2200,220,1024,{}),
 'crowbar':('crowbar_01','',1600,200,1024,{}),
 'spade':('rusted_spade_01','',2200,300,1024,{}),
 'mask':('old_gas_mask','',4200,500,1024,{}),
 'hat':('fishermans_hat','',1600,250,512,{}),
 'gloves':('garden_gloves_01','',2000,250,512,{}),
 # nature
 'stump1':('tree_stump_01','',1500,300,512,{}),
 'stump2':('tree_stump_02','',1500,300,512,{}),
 'log1':('dead_tree_trunk','',900,200,512,{}),
 'log2':('dead_tree_trunk_02','',1500,320,512,{}),
 'stick1':('dry_branches_medium_01','_a',420,110,512,{}),
 'stick2':('dry_branches_medium_01','_b',320,90,512,{}),
 'stick3':('dry_branches_medium_01','_c',320,90,512,{}),
}
def match(name,flt):
    if not flt: return True
    inc=[f for f in flt.split('&') if not f.startswith('!')]; exc=[f[1:] for f in flt.split('&') if f.startswith('!')]
    return (not inc or any(i in name for i in inc)) and not any(e in name for e in exc)
def images_of(mat):
    r={}
    if not mat or not mat.use_nodes: return r
    for n in mat.node_tree.nodes:
        if n.type=='TEX_IMAGE' and n.image:
            f=os.path.basename(bpy.path.abspath(n.image.filepath) or n.image.name).lower()
            k='n' if '_nor_' in f else 'arm' if '_arm_' in f else 'a' if ('_diff' in f or '_col_' in f) else 'rough' if '_rough_' in f else 'metal' if '_metal' in f else 'x'
            r.setdefault(k,bpy.path.abspath(n.image.filepath))
    return r
def tint(im,mode):
    a=np.asarray(im.convert('RGB')).astype(np.float32)/255; l=(a@np.array([.3,.59,.11]))[...,None]
    if mode=='ochre': c=np.array([.62,.40,.17]); a=np.clip(l*0.35+l*c*1.9,0,1)
    if mode=='olive': c=np.array([.36,.40,.24]); a=np.clip(l*0.2+l*c*1.9,0,1)
    return Image.fromarray((a*255).astype(np.uint8))
def tiles(tex,ims,size,opt):
    pa,pn=TIL+tex+'_a.png',TIL+tex+'_n.png'
    if os.path.exists(pa) and os.path.exists(pn): return
    A=Image.open(ims['a']).convert('RGB').resize((size,size),Image.LANCZOS)
    if opt.get('tint'): A=tint(A,opt['tint'])
    N=np.asarray(Image.open(ims['n']).convert('RGB').resize((size,size),Image.LANCZOS)) if 'n' in ims else np.full((size,size,3),(128,128,255),np.uint8)
    if 'arm' in ims: M=np.asarray(Image.open(ims['arm']).convert('RGB').resize((size,size),Image.LANCZOS))
    else: M=np.dstack([np.full((size,size),255,np.uint8),np.full((size,size),180,np.uint8),np.zeros((size,size),np.uint8)])
    ao=M[...,0].astype(np.float32)/255; me=M[...,2].astype(np.float32)/255
    a=np.dstack([np.asarray(A),np.clip(127.5+127.5*ao,0,255).astype(np.uint8)])
    n=np.dstack([N[...,0],N[...,1],M[...,1],np.clip(255-127.5*me,0,255).astype(np.uint8)])
    Image.fromarray(a,'RGBA').save(pa); Image.fromarray(n,'RGBA').save(pn)
def smooth(o,ang=40):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    try: bpy.ops.object.shade_smooth_by_angle(angle=math.radians(ang))
    except Exception: bpy.ops.object.shade_smooth()
def one(pid):
    src,flt,t0,t1,size,opt=P[pid]; reset()
    obs=import_gltf(PH+f'{src}/{src}.gltf')
    ms=[o for o in meshes(obs) if match(o.name,flt) or (opt.get('extra') and opt['extra'] in o.name)]
    if opt.get('close'):
        for o in ms:
            if any(c in o.name for c in opt['close']): print('  rot',o.name,[round(math.degrees(a),1) for a in o.rotation_euler])
    for o in ms: bake_xf(o)
    # drop glass faces: material names with glass
    o=join(ms); me=o.data
    mats=[m for m in me.materials]; names=[m.name if m else '' for m in mats]
    glass=[i for i,n in enumerate(names) if 'glass' in n]
    if glass:
        import bmesh
        b=bmesh.new(); b.from_mesh(me); bmesh.ops.delete(b,geom=[f for f in b.faces if f.material_index in glass],context='FACES'); b.to_mesh(me); b.free()
    texs=[]
    for i,m in enumerate(mats):
        if i in glass or m is None: texs.append(None); continue
        ims=images_of(m); base=m.name.split('.')[0]; 
        if 'a' not in ims: texs.append(None); continue
        t=os.path.basename(ims['a']).replace('_diff_1k.jpg','').replace('_diff_1k.png','')
        if opt.get('tint'): t+='_'+opt['tint']
        tiles(t,ims,size,opt); texs.append(t)
    n0=ntris(o); r={}
    lo,hi=bbox(o); c=(lo+hi)/2
    held=size==1024 and pid not in('binocular',)
    o.data.transform(Matrix.Translation((-c[0],-c[1],-lo[2])))
    for k,t in enumerate((t0,t1)):
        if k==1: pass
        decimate(o,t); smooth(o)
        d=arrays(o)
        for q in ('pos','nrm','uv','idx','mat'): r[f'{q}{k}']=d[q]
    lo,hi=bbox(o)
    np.savez_compressed(OUT+pid+'.npz',**r,tex=np.array([t or '' for t in texs]),size=size)
    print(pid,n0,'->',len(r['idx0'])//3,len(r['idx1'])//3,'verts',len(r['pos0']),'size',np.round(hi-lo,2),texs)
if __name__=='__main__':
    ids=sys.argv[1:] or list(P)
    for i in ids:
        try: one(i)
        except Exception as e: import traceback; print('FAIL',i,e); traceback.print_exc()
