# Builds the sound pack: CC0 recordings cut into single hits, plus sounds made from scratch. python -I sounds.py oga/raw out.json wavdir
import sys,os,json,base64,subprocess,glob,wave,concurrent.futures as cf,numpy as np
from scipy import signal as sg
RAW,OUT,WAV=sys.argv[1:4]; SR=32000; os.makedirs(WAV,exist_ok=True); rng=np.random.default_rng(11); PI2=2*np.pi
_c={}
def L(k,name,ch=1):
    key=(k,name)
    if key in _c: return _c[key]
    c=[f for f in glob.glob(f'{RAW}/{glob.escape(k)}/**/*',recursive=True) if '/x_t/' not in f and os.path.basename(f).startswith(name) and f.lower().endswith(('.wav','.ogg','.mp3','.flac'))]
    if not c: raise Exception('no '+k+'/'+name)
    r=subprocess.run(['ffmpeg','-v','error','-i',sorted(c)[0],'-ac','1','-ar',str(SR),'-f','f32le','-'],capture_output=True); x=np.frombuffer(r.stdout,'f4').astype(float); _c[key]=x; return x
def cut(x,a,d,fo=.04,fi=.002):
    s=x[max(0,int(a*SR)):int((a+d)*SR)].copy(); n=min(len(s),int(fo*SR)); m=min(len(s),int(fi*SR)); s[len(s)-n:]*=np.linspace(1,0,n)**1.5; s[:m]*=np.linspace(0,1,m); return s
def trim(x,th=.012):
    m=np.abs(x).max()*th; i=np.flatnonzero(np.abs(x)>m); return x[max(0,i[0]-60):i[-1]+200] if len(i) else x
def rate(x,r): n=int(len(x)/r); return np.interp(np.arange(n)*r,np.arange(len(x)),x)
def flt(x,t,f,o=2,q=None): return sg.sosfilt(sg.butter(o,np.array(f)/(SR/2),t,output='sos'),x)
def lp(x,f,o=2): return flt(x,'lowpass',f,o)
def hp(x,f,o=2): return flt(x,'highpass',f,o)
def bp(x,a,b,o=2): return flt(x,'bandpass',[a,b],o)
def pk(x,f,q,g): # one resonance added
    b,a=sg.iirpeak(f/(SR/2),q); return x+g*sg.lfilter(b,a,x)
def T(d): return np.arange(int(d*SR))/SR
def N(d): return rng.standard_normal(int(d*SR))
def env(t,a,d): return np.minimum(1,t/max(a,1e-4))*np.exp(-np.maximum(0,t-a)/d)
def mix(*l): # (signal, gain, at)
    n=max(int(a*SR)+len(x) for x,g,a in l); o=np.zeros(n)
    for x,g,a in l: i=int(a*SR); o[i:i+len(x)]+=x*g
    return o
def nrm(x): return x/(np.abs(x).max()+1e-9)
def room(x,d=.5,w=.25,f=3500): n=N(d)*np.exp(-T(d)/(d*.22)); n=lp(n,f); y=sg.fftconvolve(x,n/np.sqrt((n**2).sum()))[:len(x)+len(n)]; o=np.zeros(len(y)); o[:len(x)]=x; return o+y*w
def out(x,d=2.4,w=.35): # open air: a few late, dull echoes from the hills
    y=[(x,1,0)]
    for k in range(7): t=.16+k*.21+rng.random()*.12; y.append((lp(x,max(260,1700-k*230)),w*np.exp(-k*.42),t))
    n=N(d)*np.exp(-T(d)/(d*.25)); y.append((lp(sg.fftconvolve(x,lp(n,700)),900)*.02,w,.05)); return mix(*y)
P={}
def add(name,clips,lev,tr=True,fade=.02):
    o=[]
    if name[:2] in ('l_','d_') or name in ('zeplin','motor'): LP[name]=len(clips[0])/SR-.4
    for x in clips:
        x=np.asarray(x,float); x=hp(x,28)
        if tr: x=trim(x)
        n=0 if name in LP else min(len(x)//3,int(fade*SR)); x[len(x)-n:]*=np.linspace(1,0,n); h=int(.05*SR); r=np.sqrt(np.convolve(x*x,np.ones(h)/h,'same').max()); x=x*(10**(lev/20)/(r+1e-9)); p=np.abs(x).max(); x=x if p<.94 else np.tanh(x/p*1.6)/np.tanh(1.6)*.94; o.append(x)
    P[name]=o
LP={}
def loop(x,f): # crossfades the end into the start
    n=int(f*SR); y=x[:len(x)-n].copy(); w=np.sqrt(np.linspace(0,1,n)); y[:n]=y[:n]*w+x[len(x)-n:]*w[::-1]; return np.r_[y,y[:int(.4*SR)]]
A='100-cc0-sfx'; B='100-cc0-sfx-2'; C='75-cc0-breaking-falling-hit-sfx'; D='different-steps-on-wood-stone-leaves-gravel-and-mud'; F='fantozzis-footsteps-grasssand-stone'; W='35-wooden-crackshitsdestructions'; RP='80-cc0-rpg-sfx'; CR='80-cc0-creature-sfx'; SP='40-cc0-water-splash-slime-sfx'; SN='42-snow-and-gravel-footsteps'
# ---- steps
st=[L(F,f'Fantozzi-Stone{s}{i}') for s in 'LR' for i in (1,2,3)]; sa=[L(F,f'Fantozzi-Sand{s}{i}') for s in 'LR' for i in (1,2,3)]; wd=[L(D,f'wood0{i}') for i in (1,2,3)]+[L(B,f'sfx100v2_footstep_wood_0{i}') for i in (1,2,4)]; lv=[L(D,'leaves01'),L(D,'leaves02')]; sn=sorted(glob.glob(f'{RAW}/{SN}/x/*'))
snw=[]
for f in sn[::3][:6]:
    r=subprocess.run(['ffmpeg','-v','error','-i',f,'-ac','1','-ar',str(SR),'-f','f32le','-'],capture_output=True); snw.append(np.frombuffer(r.stdout,'f4').astype(float))
met=[L(C,f'bfh1_metal_hit_0{i}') for i in (1,3,5)]
add('s_tahta',[pk(x,140,2,.8) for x in wd],-23); add('s_tas',st,-25); add('s_rock',[mix((s,1,0),(lp(snw[i],2600),.35,.01)) for i,s in enumerate(st)],-25); add('s_sand',[lp(x,4200) for x in sa],-27); add('s_ash',[lp(x,5200) for x in snw],-27); add('s_dirt',[mix((lp(nrm(st[i]),1500),1,0),(lp(nrm(sa[i]),3000),.5,.01)) for i in range(5)],-26)
add('s_grass',[mix((lp(nrm(sa[i]),2600),.8,0),(rate(nrm(lv[i%2]),1.15+i*.06),.35,.015)) for i in range(5)],-28); add('s_leaves',[mix((rate(nrm(lv[i%2]),.85+i*.09),1,0),(lp(nrm(st[i]),900),.6,0)) for i in range(5)],-25); add('s_metal',[mix((nrm(wd[i]),1,0),(lp(nrm(met[i]),5200),.3,0)) for i in range(3)],-24); add('s_water',[lp(L(SP,f'splash_{i}'),5500) for i in ('09','10')]+[lp(L(SP,'splash_02'),4500)],-24)
# ---- work and impacts
wi=[L(W,f'impactwood{i:02d}') for i in (1,3,7,12,14,15,24)]; ck=[L(W,f'crack{i:02d}') for i in range(1,11)]
def first(x,d,fo=.12): i=np.argmax(np.abs(x)>np.abs(x).max()*.3); return cut(x,max(0,i/SR-.006),d,fo)
th=lambda f,d=.09: np.sin(PI2*f*T(.3)*(1+.5*np.exp(-T(.3)/.02)))*np.exp(-T(.3)/d)
chop=cut(L('tree-chop-fall-thud','chop-tree-fall'),.03,.55,.2)
add('balta',[mix((nrm(first(x,.34)),.8,0),(th(128+i*9),.7,0),(lp(nrm(rate(chop,.92+i*.05)),3800),.55,0)) for i,x in enumerate(wi[:5])],-15)
add('odun',[mix((nrm(L(C,f'bfh1_wood_hit_0{i}')),1,0),(th(150),.4,0)) for i in (1,2,3)]+[L(B,f'sfx100v2_wood_hit_0{i}') for i in (1,2)],-17)
mn=L('mining-sample','mining_1'); on=[.13,2.12,4.12,6.12,8.12,10.12,16.12,17.13]; add('kazma',[mix((cut(mn,t-.01,.7,.3),1,0),(hp(nrm(st[i%6]),1800),.16,0)) for i,t in enumerate(on)],-14)
add('tas',[L(RP,f'item_stone_0{i}') for i in (1,2)]+[L(C,f'bfh1_rock_falling_0{i}') for i in (2,4,8)],-17); add('demir',[L(A,f'metal_{i:02d}') for i in (1,5,6,9)]+[L(C,'bfh1_metal_hit_02')],-17); add('toprak',[mix((lp(nrm(snw[i]),3500),1,0),(th(95,.05),.5,0)) for i in range(4)],-20)
add('et',[mix((lp(nrm(L(C,f'bfh1_hit_{i:02d}')),2400),1,0),(lp(nrm(L(SP,f'slime_{j:02d}')),3800),.35,.012),(th(90,.06),.7,0)) for i,j in ((1,2),(4,7),(8,12),(13,16))],-15)
add('carpma',[lp(L(C,f'bfh1_rock_falling_0{i}'),5000) for i in (6,7,8)],-18); add('kirik',[L(C,f'bfh1_breaking_0{i}') for i in (1,2,3)],-15); add('onar',[mix((nrm(first(wi[i],.22,.08)),.7,0),(hp(nrm(met[i%3]),1500),.22,0)) for i in range(4)],-18)
add('yerlestir',[mix((nrm(L(A,'slam_03')),1,0),(lp(nrm(wd[0]),2500),.6,.05)),mix((nrm(L(A,'slam_02')),1,0),(nrm(wd[1]),.5,.07))],-17)
add('yikodun',[mix((cut(ck[i],0,1.7,.4),1,0),(cut(wi[(i*2)%7],0,1.2,.3),.7,.1),(th(70,.12),.8,0)) for i in (0,3,6)],-12); add('yiktas',[mix((L(C,'bfh1_rock_breaking_01'),1,0),(L(RP,'stones_03'),.9,.12),(th(62,.15),.8,0)),mix((L(C,'bfh1_rock_breaking_02'),1,0),(L(C,'bfh1_rock_falling_03'),.9,.15),(L(RP,'stones_02'),.6,.3),(th(58,.15),.8,0))],-12); add('yikdemir',[mix((L(C,'bfh1_metal_falling_01'),1,0),(L(A,'gong_02'),.4,0),(th(66,.14),.7,0)),mix((L(C,'bfh1_metal_falling_02'),1,0),(L(A,'metal_12'),.7,.1))],-13)
tap=lambda l,g: mix(*[(nrm(x),g*(.8+.2*rng.random()),i*.19+rng.random()*.03) for i,x in enumerate(l)])
add('gelisodun',[mix((tap([first(wi[1],.25,.1),first(wi[2],.25,.1),first(wi[4],.3,.1)],1),1,0),(th(110),.6,.38))],-14); add('gelistas',[mix((nrm(L(RP,'stones_02')),.8,0),(tap([L(RP,'item_stone_01'),L(C,'bfh1_rock_falling_08'),L(RP,'item_stone_01')],1),1,.1),(th(80),.8,.45))],-14); add('gelisdemir',[mix((tap([L(A,'metal_05'),L(A,'metal_09'),L(A,'metal_05')],1),1,0),(L(C,'bfh1_metal_hit_02'),.6,.42),(th(85),.7,.4))],-14)
fall=cut(L('tree-chop-fall-thud','chop-tree-fall'),.62,2.05,.4); cr=L('tree-creaking','tree_creak_0')
add('agacdus',[mix((lp(nrm(cut(cr,.15,2.2,.4)),4200),.5,0),(nrm(cut(ck[1],0,2,.5)),.6,.5),(nrm(cut(ck[7],0,2,.5)),.5,1.2))],-14); add('devril',[mix((nrm(fall[int(.75*SR):]),.9,0),(th(48,.2),1.2,.0),(nrm(cut(ck[4],0,1.6,.4)),.6,.02),(rate(nrm(lv[0]),.5),.7,.05),(rate(nrm(lv[1]),.45),.7,.25))],-11); add('gerilme',[lp(cut(cr,3.35,.9,.3),3800),lp(cut(cr,.48,.9,.3),3800)],-22)
# ---- hands, bags, doors
add('al',[L(RP,'item_misc_01'),L(RP,'item_misc_02'),L(RP,'item_wood_02')],-24); add('dus',[mix((lp(nrm(sa[2]),2400),1,0),(th(120,.04),.5,0))],-22); add('topla',[rate(nrm(lv[0]),1.35),rate(nrm(lv[1]),1.25),rate(nrm(lv[0]),1.1)],-23); add('canta',[mix((lp(nrm(L(RP,'book_04')),3600),.8,0),(lp(nrm(rate(lv[1],.7)),2600),.5,.1))],-22); add('kagit',[L(A,'paper_02'),L(A,'paper_03'),L(RP,'book_01')],-24); add('tik',[L(A,'switch_01')],-28)
add('giy',[lp(nrm(rate(lv[0],.6)),3000),lp(nrm(rate(lv[1],.65)),3000)],-22); add('sandik',[mix((L(A,'wooded_box_open'),1,0),(lp(nrm(cut(L(A,'door_01'),.2,.9,.3)),3000),.35,.05))],-19); DS='door-open-door-close-set'; add('kapiac',[L(DS,'qubodup-DoorOpen01'),L(DS,'qubodup-DoorOpen06'),L(DS,'qubodup-DoorOpen08')],-17); add('kapikapa',[L(DS,'qubodup-DoorClose04'),L(DS,'qubodup-DoorClose06'),L(DS,'qubodup-DoorClose09')],-15)
add('sicra',[L(SP,f'splash_{i}') for i in ('02','06','14')],-22); add('dalis',[mix((L(SP,'splash_07'),1,0),(L(SP,'splash_01'),.8,.05),(th(70,.1),.4,0))],-14); add('doldur',[cut(L(SP,'loop_water_01'),.2,1.4,.3)],-22); add('yuz',[lp(L(SP,'splash_12'),3000),lp(L(SP,'splash_13'),3000)],-24)
add('ye',[mix((L(CR,'eat_01'),1,0),(L(CR,'eat_02'),.8,.35)),mix((L(CR,'eat_04'),1,0),(L(CR,'eat_01'),.8,.3))],-22); g1=lambda f: np.sin(PI2*np.cumsum(f*(1+.9*(T(.12)/.12)**2))/SR)*np.sin(np.pi*T(.12)/.12)**2
add('ic',[mix((g1(210),1,0),(g1(190),.9,.34),(g1(230),.8,.66),(lp(L(SP,'bubble_01'),1800),.25,.1))],-22); tear=lambda: bp(N(.42),1500,7000)*(np.abs(np.interp(T(.42),np.linspace(0,.42,40),rng.random(40)**2)))*np.minimum(1,T(.42)/.02); add('sar',[mix((tear(),1,0),(lp(nrm(lv[0]),2600),.5,.45),(lp(nrm(lv[1]),2600),.5,.8))],-23)
# ---- voices
fg=L('female-hurt-grunts-groans','female_hurt_grunts_groans_1'); add('acı',[cut(fg,t-.02,d,.12) for t,d in ((.54,.75),(2.1,.8),(3.73,.75),(5.02,.5),(5.58,.8),(7.34,.8))],-17); add('olum',[cut(fg,9.86-.02,1.8,.4),cut(fg,11.7-.02,1.2,.3)],-17)
VM='15-vocal-male-strainhurtpainjump-sounds'; mask=lambda x: lp(pk(pk(x,420,3,.8),950,4,.6),2300)*1.; add('bagir',[mask(rate(L(VM,f'slightscream-{i:02d}'),.88)) for i in (5,7,10,15,4,9)],-15); dg=L('grunts-male-death-and-pain','death_pain_grunts'); add('inilti',[mask(cut(L(VM,f'slightscream-{i:02d}'),0,.5,.1)) for i in (1,3,8,12)],-17); add('olumses',[mask(cut(dg,t-.02,1.35,.35)) for t in (3.96,14.46,29.86,35.98)],-15)
# ---- animals
ds='dog-snarl-grunt-grumble'; d9=L('dog-sounds','Dog Bark.wav'); add('havla',[lp(rate(L(ds,'dog-snarl'),.78),5200),lp(rate(L(ds,'dog-growl'),.74),5200),lp(rate(cut(L('dog-sounds','Dog 2'),.4,1.6,.4),.85),5200)],-15); add('isir',[mix((rate(L(ds,'dog-snarl'),.95),1,0),(L(CR,'eat_02'),.6,.12)),mix((rate(L(ds,'dog-growl'),1.05),1,0),(L(CR,'eat_04'),.6,.1))],-14); add('agla',[rate(cut(L('dog-sounds','Sad Dog 1'),1.75,1.0,.3),.9)],-18)
br=[L('bear-growls','bear_01'),L('bear-growls','bear_02')]; gr=L('animal-or-beast-sounds','Growl.wav'); add('kukre',[mix((rate(nrm(br[0]),.8),1,0),(rate(nrm(cut(gr,0,2.2,.6)),1),.5,0)),mix((rate(nrm(br[1]),.76),1,0),(rate(nrm(cut(gr,.3,2,.6)),1.1),.5,0)),rate(nrm(br[1]),.88)],-12); add('homur',[rate(L(CR,'grunt_01'),.9),rate(L(CR,'grunt_03'),.95),L(CR,'grunt_02')],-16)
def voc(f,am,fm,noise=.03,tilt=1.1,h=26): # harmonic voice through formants fm=[(freq,bw,gain)]
    ph=PI2*np.cumsum(f)/SR; o=np.zeros(len(f))
    for k in range(1,h):
        fk=f*k; g=sum(a*np.exp(-((fk-c)/b)**2) for c,b,a in fm)+.03; g=np.where(fk<SR*.45,g,0); o+=np.sin(ph*k+k*k*.3)*g/k**tilt
    o+=bp(rng.standard_normal(len(f)),300,3500)*noise; return o*am
def ip(t,p): a=np.array(p,float); return np.interp(t,a[:,0],a[:,1])
from scipy.ndimage import gaussian_filter1d as gf
def howl(p,d,up=1): t=T(d); f=gf(ip(t,p),900)*up*(1+.008*np.sin(PI2*5.2*t)*np.minimum(1,t/1.2)); a=np.minimum(1,t/.35)*np.minimum(1,(d-t)/.9)*(1+.12*np.sin(PI2*4.1*t)); return out(voc(f,a,[(520,190,1),(1000,260,.45),(2300,500,.12)],.012,.9),3,.5)
add('ulu',[howl([(0,300),(.5,470),(1.2,540),(2.6,520),(3.4,430),(4,330)],4),howl([(0,340),(.7,600),(2,610),(2.4,520),(3.3,500),(4.2,380)],4.2),mix((howl([(0,280),(.6,450),(2.5,470),(3.6,360)],3.6),1,0),(howl([(0,330),(.7,570),(2.4,560),(3.4,430)],3.4),.7,1.1))],-15)
def bark(f0,d): t=T(d); f=ip(t,[(0,f0*.8),(.05,f0*1.25),(d,f0*.62)]); a=np.minimum(1,t/.012)*np.exp(-t/(d*.4))*np.minimum(1,(d-t)/.06); return room(voc(f*(1+.06*gf(rng.standard_normal(len(t)),30)*6),a,[(620,260,1),(1500,400,.6),(2700,600,.3)],.25,.7),.6,.3)
add('geyik',[bark(430,.42),bark(470,.36),mix((bark(440,.4),1,0),(bark(400,.4),.8,.75))],-16)
def bleat(f0,d): t=T(d); f=ip(t,[(0,f0*.9),(.12,f0*1.05),(d,f0*.85)]); a=np.minimum(1,t/.05)*np.minimum(1,(d-t)/.12)*(.62+.38*np.sin(PI2*8.5*t)); return room(voc(f,a,[(700,220,1),(1750,300,.8),(2600,400,.4)],.03,.55,30),.4,.2)
add('mele',[bleat(330,.85),bleat(360,.65),bleat(300,1.05)],-17)
def gull(n,f0): 
    l=[]; t0=0
    for i in range(n): d=.32-.02*i; t=T(d); f=ip(t,[(0,f0*.72),(.07,f0*1.12),(d*.6,f0),(d,f0*.66)]); l.append((voc(f,np.sin(np.pi*np.minimum(1,t/d))**.7,[(1500,500,1),(2900,600,.7),(4300,800,.35)],.02,.5,12),1-.09*i,t0)); t0+=d+.07+.05*rng.random()
    return out(mix(*l),1.6,.25)
add('marti',[gull(5,900),gull(3,1020),gull(7,840)],-20)
def owl(): h=lambda d,f: (lambda t: np.sin(PI2*f*t+.4*np.sin(PI2*5*t))*np.sin(np.pi*t/d)**.8)(T(d)); return out(mix((h(.42,392),1,0),(h(.14,398),.5,1.0),(h(.7,372),1,1.22)),2.4,.4)
add('baykus',[owl()],-24)
# ---- weapons
GS='gunshot-sounds'; GN='gunshots'
def shot(x,body,f,d,lev=1): x=nrm(x); t=T(.5); b=np.sin(PI2*np.cumsum(f*(1+2.2*np.exp(-t/.018)))/SR)*np.exp(-t/body); return out(np.tanh(mix((x,1.15,0),(b,.9*lev,.0),(lp(N(.35)*np.exp(-T(.35)/.05),900),.5*lev,0))*1.5),d,.4)
mo=L(GS,'mosin'); sk=L(GS,'sks'); cz=L(GS,'cz'); add('tabanca',[shot(cut(cz,t-.004,.55,.3),.05,95,1.6) for t in (.28,2.82,4.05)],-9); add('mavzer',[shot(cut(mo,t-.004,.8,.5),.09,62,2.8,1.2) for t in (.43,3.56,12.18)],-7); add('zimba',[shot(cut(sk,t-.004,.55,.3),.06,80,2) for t in (.34,2.29,6.0)],-9); add('cifte',[shot(mix((nrm(cut(L(GS,'shotty'),.13,.56,.3)),1,0),(nrm(cut(L(GN,'Black_Powder'),t,.6,.4)),.6,0)),.12,54,2.6,1.4) for t in (.13,.83)],-7)
add('mekanizma',[mix((cut(mo,1.93,.33,.05),1,0),(cut(mo,2.28,.4,.1),1,.36)),mix((cut(mo,7.25,.34,.05),1,0),(cut(mo,7.6,.3,.1),1,.36))],-19); add('sarjor',[mix((cut(L('gun-reload-sounds','gunreload1'),.06,.6,.1),1,0),(cut(L('gun-reload-sounds','gunreload1'),1.26,.31,.1),.6,.72))],-19); add('fisektak',[cut(L('shotgun-reload-sound-effects','Shell in'),.5,.5,.15)],-20); add('bos',[L(RP,'lock_01')],-24); add('pim',[mix((L(RP,'chain_01'),.5,0),(L(RP,'lock_02'),1,.12))],-22)
add('cakmak',[mix((L(RP,'lock_03'),1,0),(hp(N(.12)*np.exp(-T(.12)/.03),2500)*.25,1,.03),(L(RP,'lock_03'),.9,.32),(lp(N(.5),900)*np.sin(np.pi*T(.5)/.5)*.12,1,.36))],-23)
sw='swishes-sound-pack'; add('savur',[rate(L(sw,f'swish-{i}'),r) for i,r in ((1,.8),(3,.75),(7,.8),(9,.75),(10,.7),(13,.8))],-19)
def twang(f,d): t=T(d); return sum(np.sin(PI2*f*k*t*(1+.0008*k*k))*np.exp(-t*(9+5*k))/k for k in range(1,9))
add('yay',[mix((twang(118,.4),.8,0),(rate(L(sw,'swish-7'),1.1),1.2,.01),(nrm(wd[1]),.25,0)),mix((twang(126,.4),.8,0),(rate(L(sw,'swish-9'),1.2),1.2,.01))],-17); add('zipkin',[mix((twang(84,.45),1,0),(nrm(L(A,'spring_05')),.4,0),(rate(L(sw,'swish-9'),.9),1.2,.01),(nrm(L(A,'slam_04')),.4,0))],-15)
def whizz(f): t=T(.34); w=bp(N(.34),500,6000); m=np.exp(-((t-.13)/.045)**2); return mix((w*m,1,0),(np.sin(PI2*np.cumsum(ip(t,[(0,f),(.13,f*.94),(.34,f*.5)]))/SR)*m,.25,0))
add('vizilti',[whizz(f) for f in (1900,2400,1500)],-17)
def ric(f,d): t=T(d); fr=f*np.exp(-t*1.1)*(1+.02*np.sin(PI2*31*t)); return mix((np.sin(PI2*np.cumsum(fr)/SR)*np.exp(-t/(d*.35))*(1+.4*np.sin(PI2*27*t)),.8,0),(np.sin(PI2*np.cumsum(fr*2.41)/SR)*np.exp(-t/(d*.2)),.35,0),(hp(N(.05)*np.exp(-T(.05)/.01),1500),.8,0))
add('sek',[ric(f,.6) for f in (2300,2900,1800)],-19); add('seker',[mix((ric(3300,.4),.6,0),(nrm(L(C,'bfh1_metal_hit_01')),1,0)),mix((ric(2700,.45),.6,0),(nrm(L(C,'bfh1_metal_hit_03')),1,0))],-17); add('saplan',[mix((nrm(L(C,'bfh1_wood_hit_01')),1,0),(twang(190,.35),.35,.005)),mix((nrm(L(C,'bfh1_wood_hit_02')),1,0),(twang(172,.35),.35,.005))],-17)
mu=L('muffled-distant-explosion','NenadSimic'); boom=lambda d,f: np.sin(PI2*np.cumsum(f*(1+1.6*np.exp(-T(d)/.05)))/SR)*np.exp(-T(d)/(d*.22)); add('patla',[out(np.tanh(mix((nrm(L(A,'explosion')),1,0),(lp(N(1.6)*np.exp(-T(1.6)/.28),1700),.42,0),(boom(1.2,44),1.2,0),(nrm(cut(mu,.1,3,1)),.7,.05),(L(RP,'stones_03'),.4,.5))*1.4),3,.4),out(np.tanh(mix((nrm(L(A,'shot_01')),1,0),(lp(N(1.4)*np.exp(-T(1.4)/.24),1400),.45,0),(boom(1.2,48),1.2,0),(L(RP,'stones_02'),.4,.45))*1.4),3,.4)],-6)
# ---- fire
fr=L('fireplace-sound-loop','fire'); add('l_ates',[loop(cut(fr,3,10.5,.01),1)],-24,False,0); add('citirti',[cut(L('fire-crackling','fire-1.wav'),t,.7,.2) for t in (.1,1.0,1.9)],-22); add('tutus',[mix((L(RP,'spell_fire_05'),.8,0),(lp(N(1.2),700)*env(T(1.2),.18,.3),.25,0)),mix((L(RP,'spell_fire_02'),.8,0),(lp(N(1),700)*env(T(1),.15,.25),.25,0))],-17); add('sonus',[lp(L(B,'sfx100v2_air_02'),6500)],-22)
# ---- nature
wv=[L('beach-ocean-waves',f'wave_0{i}') for i in (1,2,3,4)]+[L('water-waves',f'wave_0{i}') for i in (2,3)]
def swell(i): x=wv[i%6]; x=rate(x,.62+.05*(i%3)); n=len(x); a=np.minimum(1,np.arange(n)/(n*.3))*np.minimum(1,(n-np.arange(n))/(n*.45)); u=lp(N(n/SR+1.5),1100); u=u[:n+SR]*np.interp(np.arange(n+SR),[0,n*.35,n+SR],[0,1,0])**1.6; return mix((nrm(x)*a,1,0),(nrm(u),.4,0))
add('dalga',[swell(i) for i in range(6)],-20,False,.5); w1=L('wind1','wind2'); add('l_ruzgar',[loop(cut(w1,8,17,.01),2.5)],-22,False,0); add('l_kus',[loop(cut(L('ambient-bird-sounds','birds-isaiah658_0'),.2,30.3,.01),1.2)],-27,False,0); add('l_circir',[loop(cut(L('crickets-ambient-noise-loopable','crickets_1'),0,11.3,.01),.6)],-30,False,0); add('l_dere',[loop(lp(cut(L(B,'sfx100v2_loop_water_03'),0,9.6,.01),6500),.8)],-26,False,0)
rb=lambda d: lp(N(d),90,3); add('l_krater',[loop(mix((rb(12),1,0),(bp(N(12),120,420)*(.4+.6*gf(np.abs(rng.standard_normal(12*SR)),2200)*1.2),.12,0)),1.5)],-20,False,0); add('l_buhar',[loop(bp(N(7),900,6000)*(1+.35*gf(rng.standard_normal(7*SR),900)*20),1)],-26,False,0)
def engine(f,d,k): t=T(d); o=sum(np.sin(PI2*f*h*t+h*h)*(1/h**.75)*(1+.25*np.sin(PI2*f/2*t+h)) for h in range(1,k)); return np.tanh(o*.6)+lp(N(d),1800)*.18
add('zeplin',[loop(mix((engine(41.0,7,14),1,0),(engine(41.7,7,14),.8,0)),1)],-20,False,0); add('motor',[loop(mix((engine(27.5,5,22),1,0),(lp(nrm(cut(L(B,'sfx100v2_loop_machine_04'),0,4.5,.1)),2600),.5,0)),1)],-19,False,0)
add('gurleme',[(lambda d: mix((lp(N(d),70,3)*np.sin(np.pi*T(d)/d)**1.2*2.2,1,0),(boom(3,31),.5,2),(boom(3,28),.8,6),(boom(3,33),.9,9.5),(lp(L(RP,'stones_03'),2200),.12,7),(lp(L(RP,'stones_02'),2200),.12,10)))(14)],-11,False,.8); add('patlama_dag',[mix((nrm(cut(mu,.05,5,1.5)),1,0),(boom(4,27),1.2,0),(boom(4,24),.9,.5),(lp(N(9)*np.exp(-T(9)/2.6),260),.5,.1),(lp(L(B,'sfx100v2_thunder_01'),1800),.5,.4))],-7,False,1.5)
add('islik',[(lambda t: (np.sin(PI2*np.cumsum(ip(t,[(0,1500),(1.6,520)])*(1+.01*np.sin(PI2*23*t)))/SR)*.6+bp(N(1.7),500,2600)*.5)*np.minimum(1,t/1.3)**2*np.minimum(1,(1.7-t)/.08))(T(1.7))],-17)
def horn(p,d,g=.35,b=9): t=T(d); f=gf(ip(t,p),700)*(1+.004*np.sin(PI2*5.6*t)); a=np.minimum(1,t/.12)*np.minimum(1,(d-t)/.35); ph=PI2*np.cumsum(f)/SR; o=sum(np.sin(ph*k)*np.exp(-k/(b*(.35+.65*a)))/k**.35 for k in range(1,28)); return np.tanh(o*g)*a+bp(N(d),200,1400)*.03*a
add('boru',[out(mix((horn([(0,146),(.12,196),(1.5,196),(1.7,220),(3,218)],3),1,0),(horn([(0,98),(.2,130),(3,130)],3),.4,.05)),3.4,.5),out(horn([(0,130),(.15,174),(2.4,172)],2.4),3.4,.5)],-14); add('dudu',[out(mix((horn([(0,86),(.3,92),(4,92)],4,.3,12),1,0),(horn([(0,116),(.3,123),(4,123)],4,.3,12),.8,0),(horn([(0,86),(.3,92),(5,92)],5,.3,12),1,5),(horn([(0,116),(.3,123),(5,123)],5,.3,12),.8,5)),4,.5)],-14)
def radio(d): t=T(d); n=bp(N(d),400,3200)*.22; v=voc(150*(1+.12*gf(rng.standard_normal(len(t)),1500)*50),(gf((rng.random(len(t)//1600+1)>.42).repeat(1600)[:len(t)].astype(float),300)),[(550,160,1),(1250,250,.8),(2300,300,.4)],.02,.6); return bp(np.tanh(mix((n,1,0),(v,.5,0))*2),420,2900,3)*np.minimum(1,t/.02)
add('telsizses',[radio(1.5),radio(2.2),radio(1.1)],-20)
# ---- strings, reed and drum for the music
def ks(f,d,bright=.55,pos=.17,g=None,seed=0): # doubled course, plucked near the bridge
    r=np.random.default_rng(seed+int(f*7)); n=int(d*SR); o=np.zeros(n)
    for det,am in ((1,1),(1.0021,.8),(.9983,.5)):
        P0=SR/(f*det); Dl=P0-1.0; D0=int(Dl); fr=Dl-D0; dc=g or .9965**(110/f)**.0; k0=.5*(1-bright)*.5; a=np.array([k0,1-2*k0,k0]); a=np.convolve(a,[1-fr,fr]); T60=5.2*(110/f)**.45; dec=10**(-3*P0/SR/T60); a*=dec; m=int(P0)+1; ex=r.uniform(-1,1,m); ex=np.convolve(np.r_[ex,ex],[.25,.5,.25],'same')[:m]; c=int(m*pos); ex=ex-np.roll(ex,c); y=np.zeros(n+D0+8); y[D0+5:D0+5+m]=ex*am; B=D0-1; i=D0+5
        while i<len(y):
            j=min(i+B,len(y)); s=np.zeros(j-i)
            for q in range(4): s+=a[q]*y[i-D0-q:j-D0-q]
            y[i:j]+=s; i=j
        o+=y[D0+5:D0+5+n]
    for fq,q,am in ((178,4,.5),(318,5,.45),(530,5,.35),(930,6,.3),(1700,5,.25)): o=pk(o,fq,q,am)
    k=np.exp(-T(.02)/.004)*np.random.default_rng(3).standard_normal(int(.02*SR)); o[:len(k)]+=bp(k,700,4000)*np.abs(o).max()*.35; return room(o*np.minimum(1,(n-np.arange(n))/(.5*SR)),.9,.22,4200)
NT={'A2':110,'D3':146.83,'G3':196,'C4':261.63,'F4':349.23,'A4':440,'D5':587.33}
for k,f in NT.items(): add('t_'+k,[ks(f,4.2 if f<200 else 3.2)],-17,False,.4)
def reed(f,d): t=T(d); vb=1+.006*np.sin(PI2*5.1*t)*np.clip((t-.5)/.8,0,1); fr=f*vb*(1-.02*np.exp(-t/.05)); a=np.minimum(1,t/.16)*np.minimum(1,(d-t)/.5)*(1+.08*gf(rng.standard_normal(len(t)),2500)*60); ph=PI2*np.cumsum(fr)/SR; o=sum(np.sin(ph*k)*w for k,w in ((1,1),(2,.42),(3,.3),(4,.1),(5,.07))); br=sg.lfilter(*sg.iirpeak(f*2/(SR/2),6),rng.standard_normal(len(t)))*.55+sg.lfilter(*sg.iirpeak(f/(SR/2),8),rng.standard_normal(len(t)))*.5; return room((o+br)*a,2,.35,3200)
for k,f in (('A3',220),('D4',293.66),('A4',440)): add('n_'+k,[reed(f,3.2)],-20,False,.4)
def pad(f,d): t=T(d); o=np.zeros(len(t))
_=0
def drone(f,d=11): 
    t=T(d); o=np.zeros(len(t))
    for det in (1,1.0031,.9972,2.001):
        for k in range(1,14): o+=np.sin(PI2*f*det*k*t+rng.random()*6.28)*np.exp(-k/3.6)/k**.4*(1+.5*np.sin(PI2*(.05+rng.random()*.2)*t+rng.random()*6))*(.6 if det>1.9 else 1)
    return loop(lp(o+bp(N(d),180,900)*.35,1500),2.5)
add('d_D',[drone(73.42)],-20,False,0); add('d_A',[drone(55)],-20,False,0)
def drum(f,d,b): t=T(d); o=sum(np.sin(PI2*np.cumsum(f*m*(1+.35*np.exp(-t/.03)))/SR)*np.exp(-t*(b*(1+.6*i)))*a for i,(m,a) in enumerate(((1,1),(1.59,.5),(2.14,.3),(2.65,.2)))); return room(o+bp(N(d),900,5200)*np.exp(-t*22)*.22*(1+np.sin(PI2*f*t)),.8,.25,3000)
add('b_dum',[drum(74,.9,6),drum(70,.9,6)],-14); add('b_tek',[drum(240,.35,24),drum(262,.3,26)],-19); add('b_ka',[drum(205,.25,34)],-24)
def pl(f,a): return (ks(f,2.2,seed=5),.8,a)
add('gorev',[mix(pl(293.66,0),pl(349.23,.11),pl(440,.22),pl(587.33,.36))],-19); add('ogren',[mix((L(A,'paper_03'),.5,0),pl(440,.2),pl(523.25,.33),pl(659.25,.46))],-20); add('bitti',[mix(pl(440,0),pl(587.33,.12))],-23); add('uret',[mix((nrm(first(wi[4],.2,.08)),.6,0),(nrm(first(wi[2],.2,.08)),.5,.16))],-24); add('olmaz',[mix((lp(nrm(wd[0]),900),1,0),(lp(nrm(wd[1]),800),1,.13))],-23)
# ---- write
def enc(a):
    k,i,x=a; f=f'{WAV}/{k}_{i}'; w=wave.open(f+'.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x,-1,1)*32767).astype('<i2').tobytes()); w.close(); q='7' if k[1]=='_' and k[0] in 'ld' else '6'; subprocess.run(['ffmpeg','-v','error','-y','-i',f+'.wav','-c:a','libmp3lame','-q:a',q,'-ac','1',f+'.mp3'],check=True); return k,i,open(f+'.mp3','rb').read(),len(x)/SR
J=[(k,i,x) for k,l in P.items() for i,x in enumerate(l)]; R={}; sz={}
with cf.ThreadPoolExecutor(4) as ex:
    for k,i,b,d in ex.map(enc,J): R.setdefault(k,[]).append(base64.b64encode(b).decode()); sz[k]=sz.get(k,0)+len(b)
M={k:v for k,v in R.items() if k[:2] in ('t_','n_','d_','b_')}; json.dump({'loops':{k:round(v,4) for k,v in LP.items()},'clips':{k:v for k,v in R.items() if k not in M}},open(OUT,'w'),separators=(',',':')); json.dump({'loops':{k:round(v,4) for k,v in LP.items()},'clips':M},open(OUT.replace('snd.json','music.json'),'w'),separators=(',',':')); print(len(R),'names',len(J),'clips',round(os.path.getsize(OUT)/1e6,2),'MB'); print(' '.join(f'{k}:{v//1024}' for k,v in sorted(sz.items(),key=lambda a:-a[1])[:40]))
