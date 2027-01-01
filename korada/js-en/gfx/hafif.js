// The drawing for phones: the same world with a small part of the calculations per point. LITE (core/settings.js) chooses it; without that nothing of this file is used.
// Why it exists: on the graphics chip of an ordinary phone one point of ground cost more than five hundred steps; some drivers gave up on it and left the ground out altogether.
import * as THREE from 'three';

export const NEAR_MIP = 1007; // LinearMipmapNearest: half the work of blending two sizes, good enough for everything that is smooth anyway
const rnd = (s) => () => { s = (s + 0x6d2b79f5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
// noise read from a picture instead of calculated: red = one random number per point, green and blue = four octaves of smooth noise, 32 cells across
export function noiseMap() {
  const n = 512, d = new Uint8Array(n * n * 4), R = rnd(4711), oct = (cells) => { const l = new Float32Array(cells * cells); for (let i = 0; i < l.length; i++) l[i] = R(); return [cells, l]; };
  for (const c of [1, 2]) { const O = [32, 64, 128, 256].map(oct); for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { let s = 0, a = 0.5; for (const [cells, l] of O) { const u = (x / n) * cells, v = (y / n) * cells, i = Math.floor(u), j = Math.floor(v); let f = u - i, g = v - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g); const i1 = (i + 1) % cells, j1 = (j + 1) % cells, p = l[j * cells + i], q = l[j * cells + i1], r = l[j1 * cells + i], t = l[j1 * cells + i1]; s += a * ((p + (q - p) * f) * (1 - g) + (r + (t - r) * f) * g); a *= 0.5; } d[(y * n + x) * 4 + c] = s * 255; } }
  for (let i = 0; i < n * n; i++) { d[i * 4] = R() * 256; d[i * 4 + 3] = 255; }
  const t = new THREE.DataTexture(d, n, n, THREE.RGBAFormat); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.minFilter = NEAR_MIP; t.magFilter = THREE.LinearFilter; t.generateMipmaps = true; t.needsUpdate = true; return t;
}
export const swap = (t, l) => { l.forEach(([a, b], i) => { if (!t.includes(a)) throw new Error('HAFIF' + i); t = t.split(a).join(b); }); return t; }; // texts of the computer's drawing with some parts changed
const NOISE = `uniform mediump sampler2D uNz;
#ifdef NZ0
#define NZ(u) textureLod(uNz,u,0.)
#else
#define NZ(u) texture(uNz,u)
#endif
mediump float vnoise(vec2 p){vec2 i=floor(p),f=p-i;f=f*f*(3.-2.*f);return NZ((i+f+.5)/512.).r;}
mediump float fbm(vec2 p){return NZ(p/32.).g;}
mediump vec2 fbm2(vec2 p){return NZ(p/32.).gb;}
`;
export const lightHead = (h) => '\n#define LITE' + h.replace(/float vnoise[^\n]*\nfloat fbm[^\n]*\n/, NOISE);

// The light. Same functions as LIGHT in glsl.js, but: two shadow maps with four fixed taps, no random numbers that change every frame (there is no smoothing over time on phones), four lamps without glints, simple gloss.
// A shader may say before this text: FARSH = the shadow of far hills and clouds as already known, FOGV = haze (rgb light, a what is left of the colour) as already known, NOCSM = no near shadows, NOSKY = nothing overhead.
export const LIGHT_L = /* glsl */`
#ifndef FARSH
#define FARSH farShadow(s.P)
#endif
#ifndef FOGV
#define FOGV fogV(s.P)
#endif
float shP(vec2 u,float z){return textureLod(uShTex,vec3(u,z),0.);}
float shadowCsm(vec3 P,vec3 N,float vd){
#ifdef NOCSM
  return 1.;
#else
  if(uShInf.x<.5)return 1.; vec4 a=uShPar[0]; vec3 c=(uShMat[0]*vec4(P+N*a.w*1.8,1.)).xyz; float b=.0005,f=1.; vec2 e=abs(c.xy-.5);
  if(max(e.x,e.y)>.485){ a=uShPar[1]; c=(uShMat[1]*vec4(P+N*a.w*1.8,1.)).xyz; b=.0011; e=abs(c.xy-.5); f=max(e.x,e.y); if(f>.485)return 1.; f=smoothstep(.485,.43,f); }
  if(c.z>=1.)return 1.; vec2 u=a.xy+c.xy*a.z; float z=c.z-b,s;
#ifdef VERT
  s=shP(u,z);
#else
  float w=uShInf.y*a.z*.55; s=.25*(shP(u+vec2(w,w*.4),z)+shP(u-vec2(w,w*.4),z)+shP(u+vec2(-w*.4,w),z)+shP(u+vec2(w*.4,-w),z));
#endif
  return mix(1.,s,f);
#endif
}
#ifdef TREE
#define LIFT .35
#else
#define LIFT .35*smoothstep(.72,.95,N.y)
#endif
float skyVis(vec3 P,vec3 N){ // what hangs over this point, from a small map seen from above that is soft by itself
#ifdef NOSKY
  return 1.;
#else
  if(uShInf.z<.5)return 1.; vec4 a=uShPar[3]; vec3 c=(uShMat[3]*vec4(P+N*.25+vec3(0.,LIFT,0.),1.)).xyz; vec2 e=abs(c.xy-.5); float f=max(e.x,e.y); if(f>.48)return 1.; vec2 u=a.xy+c.xy*a.z; float s;
#ifdef VERT
  s=shP(u,c.z);
#else
  float w=uShInf.w*a.z; s=.25*(shP(u+vec2(w,w*.35),c.z)+shP(u-vec2(w,w*.35),c.z)+shP(u+vec2(-w*.35,w),c.z)+shP(u+vec2(w*.35,-w),c.z));
#endif
  return mix(s,1.,smoothstep(.40,.48,f));
#endif
}
float farShadow(vec3 P){ vec2 u=(P.xz+1024.)/2048.; vec4 t=textureLod(uTShadow,u,0.); float s=1.; if(all(lessThan(abs(u-.5),vec2(.498))))s=sat((P.y-t.r)*t.g+.5);
  vec2 q=P.xz-uSunDir.xz/max(uSunDir.y,.12)*(P.y-900.); float c=textureLod(uCloudSh,q/uCloudPar.x+uCloudPar.yz,0.).r; return s*mix(1.,c,uCloudPar.w); }
vec3 irrad(vec3 n){return textureLod(uIrr,octE(n)*.875+.0625,0.).rgb;}
vec3 envMap(vec3 r,float rough){float l=rough*(1.7-.7*rough)*6.;return textureLod(uEnv,octE(r),l).rgb;}
vec3 fogApply(vec3 col,vec3 P,out float T){ vec3 v=P-uCam; float d=length(v); v/=max(d,1e-3); if(uFogB.w>.5){ T=exp(-d*.045); return col*T+uFogCol*(textureLod(uIrr,vec2(.5),0.).rgb+uSunCol*max(uSunDir.y,0.)*.55)*mix(.42,1.35,smoothstep(-.75,.55,v.y))*(1.-T); } /* under water */ d*=d/(d+110.); float k=max(abs(v.y),.002)*(v.y<0.?-1.:1.); float h0=max(uCam.y,0.)*uFogA.y; float od=uFogA.x*exp(-h0)*(1.-exp(-min(k*uFogA.y*d,40.)))/(k*uFogA.y); od=clamp(od,0.,40.)+uFogB.x*d;
  T=exp(-od); vec3 in_=textureLod(uEnv,octE(normalize(vec3(v.x,max(v.y,.03)+.05,v.z))),3.5).rgb*uFogB.y; float g=max(dot(v,uSunDir),0.); g*=g;g*=g;g*=g; float g2=g*g;g2*=g2*g2; in_+=uSunCol*uFogA.z*(g*.35+g2*.6); in_=mix(in_,uFogCol,uFogB.z); return col*T+in_*(1.-T); }
uniform vec4 uLk; /* the lake: middle x and z, level */ float lakeK(vec2 p){ vec2 q=p-uLk.xy; return smoothstep(3844.,2916.,dot(q,q)); } float under(vec3 P){ return P.y<0.?-P.y:P.y<uLk.z?(uLk.z-P.y)*lakeK(P.xz):0.; } // metres of sea or lake above a point
vec4 fogV(vec3 P){ float T,w=uFogB.w<.5?under(P):0.; vec3 c=fogApply(vec3(0.),w>0.?mix(uCam,P,sat((uCam.y-P.y-w)/max(uCam.y-P.y,.01))):P,T); // the haze ends where the look enters the water
#ifndef DRY
 T*=exp(-.18*w); // what lies in the water is darker, seen from above
#endif
 return vec4(c,T); }
struct Surf{vec3 P,N,V,alb,emis;float rough,metal,ao,trans,vd,sky,spec;};
vec3 lamps(vec3 P,vec3 N){ vec3 c=vec3(0.); int n=min(uNL,4); for(int i=0;i<n;i++){ vec4 l=uLp[i]; vec3 d=l.xyz-P; float q=dot(d,d),k=1.-q/(l.w*l.w); if(k>0.){ k*=1.+q/(l.w*l.w); c+=uLc[i].rgb*(k*k*.3183/(q+.25)*sat((dot(N,d)*inversesqrt(q+1e-4)+.18)/1.18)); } }
  if(uSpC.w>0.){ vec3 d=uSpP.xyz-P; float q=dot(d,d),l=sqrt(q); vec3 ld=d/l; float cn=dot(-ld,uSpD.xyz); float k=smoothstep(uSpD.w,mix(uSpD.w,1.,.55),cn)+.12*smoothstep(uSpD.w-.25,1.,cn),m=sat(1.-l/uSpP.w); c+=uSpC.rgb*(k*m*m*sat(dot(N,ld))*.3183/(q*.06+1.)); } return c; }
#ifndef NOSHADE
vec4 shade(Surf s){
  float r=clamp(s.rough,.08,1.),ns=dot(s.N,uSunDir),nl=sat(ns),nv=sat(dot(s.N,s.V)); vec3 F0=mix(vec3(.04),s.alb,s.metal),dif=s.alb*(1.-s.metal),col=vec3(0.); float fs=FARSH,sh=fs;
  if(nl>0.||s.trans>0.){ sh=min(fs,shadowCsm(s.P,s.N,s.vd)); vec3 L=uSunCol*sh; float w=nl; if(s.trans>0.){ float b=sat(-ns*.8+.2),f=sat(-dot(s.V,uSunDir)); f*=f;f*=f; col+=dif*vec3(1.05,1.12,.55)*L*((b*.55+f*.9)*s.trans*.3183); w=sat((ns+.35)/1.35); }
    vec3 H=normalize(s.V+uSunDir); float nh=sat(dot(s.N,H)),lh=dot(uSunDir,H),a=r*r,a2=a*a,d=nh*nh*(a2-1.)+1.; col+=(dif*(w*.3183)+F0*(min(a2/(12.57*d*d*max(.1,lh*lh)*(r+.5)),40.)*nl*s.spec))*L; }
  float sky=s.sky*skyVis(s.P,s.N),ao=s.ao*mix(.22,1.,sky); vec3 ir=irrad(s.N);
  col+=(ir*(ao+.10*s.ao)+uSunCol*vec3(.050,.045,.030)*(fs*max(uSunDir.y,0.)*(.5-.5*s.N.y)*s.ao*mix(.30,1.,sky)))*dif;
  vec4 q=r*vec4(-1.,-.0275,-.572,.022)+vec4(1.,.0425,1.04,-.04); float a=min(q.x*q.x,exp2(-9.28*nv))*q.x+q.y; vec2 ab=vec2(-1.04,1.04)*a+q.zw; vec3 en=ir*ao;
  if(r<.62||s.metal>.2)en=envMap(reflect(-s.V,s.N),r)*(ao*mix(.12,1.,sky)); col+=en*(F0*ab.x+ab.y);
  if(uNL>0||uSpC.w>0.)col+=dif*lamps(s.P,s.N);
  col+=s.emis; vec4 g=FOGV; return vec4(col*g.a+g.rgb,1.); }
#endif
// all light of a leaf at once, for the corners of its card: the colour of the leaf times this is the picture
vec3 lightV(vec3 P,vec3 N,vec3 V,float ao0,float tr,float vd){
  float ns=dot(N,uSunDir),fs=farShadow(P),sh=fs; if(vd<46.)sh=min(fs,mix(shadowCsm(P,N,vd),1.,smoothstep(34.,46.,vd))); float b=sat(-ns*.8+.2),f=sat(-dot(V,uSunDir)); f*=f;f*=f;
  vec3 c=uSunCol*sh*.3183*(sat((ns+.35)/1.35)+vec3(1.05,1.12,.55)*((b*.55+f*.9)*tr)); float sky=vd<60.?skyVis(P,N):1.,ao=ao0*mix(.22,1.,sky);
  c+=irrad(N)*(ao+.10*ao0)+uSunCol*vec3(.050,.045,.030)*(fs*max(uSunDir.y,0.)*(.5-.5*N.y)*ao0*mix(.30,1.,sky)); if(uNL>0||uSpC.w>0.)c+=lamps(P,N); return c; }
#ifndef VERT
vec3 perturb(vec3 N,vec3 P,vec2 uv,vec2 nxy){ vec3 p1=dFdx(P),p2=dFdy(P); vec2 u1=dFdx(uv),u2=dFdy(uv); vec3 a=cross(p2,N),b=cross(N,p1); vec3 T=a*u1.x+b*u2.x,B=a*u1.y+b*u2.y; float m=max(dot(T,T),dot(B,B)); if(m<1e-20)return N; m=inversesqrt(m); vec2 q=nxy*2.-1.; return normalize(T*(m*q.x)+B*(m*q.y)+N*sqrt(max(1.-dot(q,q),.05))); }
#endif
void weather(inout vec3 alb,inout float rough,inout float metal,vec3 P,vec3 N,float sky){ float up=smoothstep(.35,.85,N.y)*sky; if(uAshOn>.01){ float n=vnoise(P.xz*3.1)+.5*vnoise(P.xz*11.); float a=smoothstep(1.35-uAshOn*1.3,1.55-uAshOn*1.1,n*.67+up*.75); alb=mix(alb,vec3(.105,.098,.095),a*.92); rough=mix(rough,.95,a); metal*=1.-a; }
  if(uWet>.01){ float w=uWet*mix(.35,1.,up)*sky; alb*=mix(1.,.55,w*(1.-metal)); rough=mix(rough,max(.12,rough*.42),w*.85); } }
`;

// The ground. Same rules as in terrain.js for what lies where, but only the two strongest kinds are looked up, and no list of twelve numbers has to be kept in memory.
// uGL: tint and 1/size of every kind, uTs: size of its pictures in points (log2). vS: shadow of the clouds, vF: haze, both from the corners.
// TRY keeps the two greatest of all shares together with their numbers: whole part = share, sixteenths = kind.
export const STEP = '\n#define ST(a,b,x) sat(((x)-(a))*(1./((b)-(a))))\n'; // a straight slope instead of a rounded one: a third of the work
export const GROUND_FS = /* glsl */`in vec3 vP; layout(location=0) out vec4 o; uniform mediump sampler2DArray uTA,uTN; uniform mediump sampler2D uRd; uniform vec4 uGL[13]; uniform float uTs;
#define TRY(v,i) { float q_=(v); q_=floor(q_*512.)+i*.0625; kb=max(kb,min(ka,q_)); ka=max(ka,q_); }
mediump vec3 gt=vec3(1.); // tint of the grass at this point
void kind(int l,bool first,vec3 P,mediump float ny,bool us,float lm,float vd,mediump float gy,mediump float su,out mediump vec4 A,out mediump vec4 B,out mediump vec3 D){ vec4 K=uGL[l]; mediump vec3 kc=K.rgb; bool side=l==6||(ny<.8&&(l==7||l==11)); vec2 u=(side?(us?vec2(P.z,-P.y):vec2(P.x,-P.y)):P.xz)*K.w; float ld=lm+log2(K.w)+uTs,fl=float(l); A=textureLod(uTA,vec3(u,fl),ld); B=vec4(.5); D=vec3(0.); if(vd<70.){ B=textureLod(uTN,vec3(u,fl),ld); mediump vec2 t=B.xy*2.-1.; D=side?(us?vec3(0.,t.y,t.x):vec3(t.x,t.y,0.)):vec3(t.x,0.,-t.y); }
 if(first){ vec2 q=(l==6?vec2(P.x+P.z,-P.y):vec2(P.x*.8-P.z*.6,P.x*.6+P.z*.8))*(K.w*.21); mediump vec3 f=textureLod(uTA,vec3(q,fl),ld-2.25).rgb; mediump float k=.35+.45*ST(12.,70.,vd); A.rgb=mix(A.rgb,f*.6+A.rgb*.4,k); }
 A.rgb*=kc; if(l==2)A.rgb*=gt; else if(l==4)A.rgb*=vec3(1.)+vec3(.15,-.09,-.3)*gy; else if(l==10){ A.rgb=mix(vec3(dot(A.rgb,vec3(.3,.5,.2)))*vec3(1.16,1.,.80),A.rgb,.45+.55*su); A.rgb=mix(A.rgb,A.rgb*vec3(1.95,1.78,1.2)+vec3(.03,.028,.008),su); }
 else if(l==6){ mediump vec2 wv=fbm2(P.xz*.02); float hy=P.y+dot(P.xz,vec2(.11,-.07)); mediump vec2 st=fbm2(vec2(hy*.31+wv.x*10.,dot(P.xz,vec2(.043,.031)))); A.rgb*=mix(.58,1.42,st.x)*mix(.86,1.14,st.y); A.rgb*=vec3(1.)+vec3(.21,-.01,-.1)*ST(.50,.68,wv.y); } }
// light of the ground: dry earth has no gloss worth its price; only what is wet or smooth gets the whole of it
vec4 lightG(vec3 P,vec3 N,vec3 V,mediump vec3 al,mediump float ru,mediump float ao0,mediump float sp,mediump float em,float vd){
  mediump float nl=sat(dot(N,uSunDir)),fs=farG(P),sh=fs; if(nl>0.)sh=min(fs,shadowCsm(P,N,vd)); mediump float sky=skyVis(P,N),ao=ao0*mix(.22,1.,sky); mediump vec3 ir=irrad(N),L=uSunCol*(sh*nl);
  mediump vec3 c=L*.3183+ir*(ao+.10*ao0)+uSunCol*vec3(.050,.045,.030)*(fs*max(uSunDir.y,0.)*(.5-.5*N.y)*ao0*mix(.30,1.,sky)); if(uNL>0||uSpC.w>0.)c+=lamps(P,N); c*=al;
  if(ru<.62||sp>.25){ float r=clamp(ru,.08,1.),nv=sat(dot(N,V)),a=r*r,a2=a*a; vec3 H=normalize(V+uSunDir); float nh=sat(dot(N,H)),lh=dot(uSunDir,H),d=nh*nh*(a2-1.)+1.; vec3 gl=L*(.04*sp*min(a2/(12.57*d*d*max(.1,lh*lh)*(r+.5)),40.)); vec4 q=r*vec4(-1.,-.0275,-.572,.022)+vec4(1.,.0425,1.04,-.04); float e=min(q.x*q.x,exp2(-9.28*nv))*q.x+q.y; gl+=(r<.62?envMap(reflect(-V,N),r)*mix(.12,1.,sky):ir)*(ao*(e*.9984+.04*q.z+q.w)); c+=mix(ir*(ao*.026),gl,max(ST(.62,.42,ru),ST(.25,.40,sp))); } /* it sets in gently: a hard border showed as white dashes on dry roads */
  else c+=ir*(ao*.026);
  mediump vec4 g=FOGV; return vec4((c+uLava*em)*g.a+g.rgb,1.); }
void main(){ vec3 P=vP; vec2 p=P.xz; mediump vec4 wn=texture(uWN,(p+1024.5)/2048.),m1=texture(uM1,(p+1024.)/2048.),m2=texture(uM2,(p+1024.)/2048.); mediump vec3 N; N.xz=(wn.xy*255.-128.)/127.; N.y=sqrt(max(1.-dot(N.xz,N.xz),.02));
 vec3 dx=dFdx(P),dy=dFdy(P); float la=log2(dot(dx,dx)+1e-9),lb=log2(dot(dy,dy)+1e-9),lm=max(.25*(la+lb)+.15*abs(la-lb),.5*max(la,lb)-.75); /* log2 of the metres in one point: a little less than its long side, more would shimmer */ mediump vec4 g=gInfo(p); float vd=distance(uCam,P),h=P.y; mediump float cav=wn.z-.5,sl=1.-N.y,nz=(g.z-.5)*.8+(fbm(p*1.6)-.47)*1.15;
 float ka=0.,kb=0.; mediump float cl=ST(.235,.33,sl+nz*.07-cav*.05),ro=ST(.10,.21,sl+nz*.08+cav*.10+(g.x-.5)*.06)*(1.-cl),land=(1.-cl)*(1.-ro),sand=0.,bed=0.;
 mediump float pa=ST(.25,.75,m2.r+nz*.35),ash=ST(.35,.62,m1.b+nz*.4),su=ST(.35,.7,m2.g+nz*.45),fo=ST(.30,.72,m1.r+nz*.5),bi=ST(.28,.66,m1.g+nz*.5);
 if(h<5.||m2.b>.5||m2.a<.95){ mediump vec2 fq=fbm2(p*.083+11.); mediump float up=ST(2.,4.5,h),pe=ST(.55,.8,fq.x+nz*.3)*.9,silt=ST(.70,.25,m2.a)*ST(.50,.64,fq.y+nz*.12)*up*land; sand=1.-smoothstep(1.9,2.8,h+nz*.9); bed=max(ST(.55,.95,m2.b),ST(.75,.3,m2.a+nz*.3))*up*(1.-.8*ro); TRY(sand*(1.-pe)*(1.-cl)*(1.-.6*ro)+silt*land*.95,0.) TRY(sand*pe*(1.-cl)+bed*land*.9*(1.-silt*.9),1.) } /* beach, and the bottom of lake and streams */
 mediump float li=land*(1.-sand)*(1.-bed*.9),un=li*(1.-ash)*(1.-su)*(1.-pa),f2=ST(.45,.6,g.y),rs=1.-.75*sand,mo=ST(.45,.75,m2.b*.8+m1.r*.5+g.x*.35-N.z*.2)*(1.-ash)*ST(130.,70.,h),ub=un*(1.-bi),uf=ub*fo;
 TRY(ub-uf,2.) TRY(uf*(1.-f2),3.) TRY(un*bi,4.) TRY(uf*f2,5.) TRY(cl*(1.-mo*.45),6.) TRY(ro*(1.-mo)*rs*(1.-ash*.5),7.) TRY(li*ash*(1.-pa)+ro*ash*.5,8.) TRY(li*pa,9.) TRY(li*su*(1.-ash)*(1.-pa),10.) TRY((ro*rs+cl*.45)*mo,11.)
 int ia=int(fract(ka)*16.+.5),ib=int(fract(kb)*16.+.5); mediump float wa=floor(ka)*.001953125,wb=floor(kb)*.001953125; bool us=abs(N.x)+nz*.12>abs(N.z); if(ia==2||ib==2)gt=grassTint(p,g,m1,m2,h);
 /* what the rest needs of the maps, boiled down before the costly parts: a phone has few places to keep numbers in, and what does not fit goes through its slow memory */
 mediump float tone=.80+.42*g.x+.22*(g.y-.5),mz=m1.r+m2.b*.4+g.x*.3,gy=g.y,wet=sat((h<3.?ST(1.15,.25,h+nz*.6):0.)+bed*.5),gd=0.; if(vd<80.)gd=.46*grassDen(p,g,m1,m2,h,N.y)*grassMask(p)*ST(80.,20.,vd);
 mediump vec4 A,B; mediump vec3 D; kind(ia,true,P,N.y,us,lm,vd,gy,su,A,B,D); if(wb>.05){ mediump vec4 A2,B2; mediump vec3 D2; kind(ib,false,P,N.y,us,lm,vd,gy,su,A2,B2,D2); mediump float ha=wa+B.a*.8,hb=wb+B2.a*.8,mx=max(ha,hb)-.30,qa=max(ha-mx,0.),qb=max(hb-mx,0.),k=qb/(qa+qb+1e-4); A=mix(A,A2,k); D=mix(D,D2,k); }
 mediump vec3 al=A.rgb,nn=D; mediump float ru=A.a,asph=0.; mediump vec4 rd=texture(uRd,(p+1024.)/2048.); mediump float rk=rd.r*12.; if(rk<6.){ mediump vec2 lo=fbm2(p*.19+7.); mediump float n1=vnoise(p*.55),n2=vnoise(p*2.3),n3=vnoise(p*7.1),ed=2.78+(n1-.5)*.7+(n2-.5)*.34+(n3-.5)*.12-(1.-rd.a)*(1.2+2.4*n1),ho=lo.x+(n2-.5)*.16+(n3-.5)*.05; asph=ST(ed+.05,ed-.07,rk)*(1.-ST(.60,.64,ho+(1.-rd.a)*.16));
  if(asph>.004){ vec4 K=uGL[12]; mediump vec3 kc=K.rgb; vec3 u=vec3(p*K.w,12.); float ld=lm+log2(K.w)+uTs; mediump float rim=ST(.12,.02,abs(rk-ed))*.5+ST(.55,.60,ho)*.35; mediump vec4 R=textureLod(uTA,u,ld); mediump vec2 t=textureLod(uTN,u,ld).xy*2.-1.; mediump vec3 R2=textureLod(uTA,vec3(vec2(p.y,-p.x)*K.w*.37+.3,12.),ld-1.43).rgb; mediump float fk=.4+.3*ST(8.,50.,vd); mediump vec3 c=mix(R.rgb,R2*.55+R.rgb*.45,fk)*kc*(.74+.5*lo.x+.16*n1); mediump float sd=(rd.g-.5)*8.,q=abs(abs(sd)-1.38)-.72; c*=mix(1.,.80,exp2(-q*q*13.));
   mediump vec2 cf=1.-abs(fbm2(p*.62+3.)*2.-1.); cf*=cf;cf*=cf;cf*=cf;cf*=cf*cf; mediump float cr=cf.x+cf.y*.7; c*=1.-.72*sat(cr*ST(.36,.56,lo.x+(n2-.5)*.2)); mediump float ds=ST(.085,.055,abs(sd+(n1-.5)*.04))*ST(.40,.52,rd.b)*rd.a*ST(.40,.72,n3*.5+n2*.4+n1*.3)*.55; c=mix(c,vec3(.50,.475,.41),ds);
   mediump float di=sat(ST(1.7,3.,rk+(n2-.5)*1.1)*.75+ST(.50,.66,lo.y)*.55); c=mix(c,al*1.02,di*.72); c=mix(c,c*.55+vec3(.030,.036,.013),ST(.45,.85,mz)*ST(1.5,2.9,rk+(n1-.5)*1.4)*ST(.42,.62,n2*.5+n3*.3+n1*.25)*.75); c*=1.-rim*.35; al=mix(al,c,asph); nn=mix(nn,vec3(t.x,0.,-t.y)*.9,asph); ru=mix(ru,mix(R.a*.92,.95,di),asph); cav*=1.-asph; } }
 al*=tone*(1.+cav*.5)*mix(1.,.5,wet); ru=mix(ru,.28,wet*.85);
 mediump float em=0.; if(h>120.){ float cd=distance(p,vec2(-70.,-300.)),crg=ST(95.,55.,cd); if(crg>0.){ float cr=pow(1.-abs(fbm(p*.13)*2.-1.),30.)+pow(1.-abs(fbm(p*.41+5.)*2.-1.),44.)*.5; cr*=ST(.42,.62,fbm(p*.05+3.)); em=cr*crg*(.17+.45*ST(30.,5.,cd))*(.75+.25*sin(uTime*.7+dot(p,vec2(.37,.23)))); al*=mix(1.,.4,crg); } }
 mediump float ao=sat(.86+cav*.9)*(1.-gd*(1.-asph)); vec3 Nn=normalize(N+nn*mix(.95,.45,ST(20.,160.,vd))); mediump float sp=mix(.16,1.,sat(wet+uWet*.8))*ST(-.30,.02,P.y),me=0.; if(uWet>.01||uAshOn>.01)weather(al,ru,me,P,N,1.);
 if(uWet>.3){ mediump float pd=ST(.52,.44,fbm(p*.5))*ST(.94,1.,N.y)*ST(.3,1.,uWet); ru=mix(ru,.05,pd); Nn=normalize(mix(Nn,vec3(0.,1.,0.),pd*.9)); al*=1.-.35*pd; }
 vec3 V=(uCam-P)/vd; if(P.y<uLk.z&&uFogB.w<.5){ float w=under(P); if(w>0.){ al*=exp(-(h<0.?vec3(.42,.085,.062):vec3(.36,.095,.085))*(w/max(V.y,.16))); ru=1.; sp=0.; } } o=lightG(P,Nn,V,al,ru,ao,sp,em,vd); o=vec4(clamp(o.rgb,0.,80.),1.); }`;
// The last resort, should a phone leave out even that: everything at the corners of the triangles, one look at the noise per point.
const MEAN = [[0.05, 0.05, 0.055], [0.11, 0.11, 0.115], [0.085, 0.095, 0.05], [0.07, 0.055, 0.035], [0.13, 0.085, 0.045], [0.07, 0.06, 0.035], [0.13, 0.125, 0.125], [0.11, 0.108, 0.11], [0.045, 0.042, 0.042], [0.12, 0.09, 0.065], [0.13, 0.115, 0.085], [0.085, 0.09, 0.07]];
export const PLAIN_VS = /* glsl */`{ vec2 uw=(vP.xz+1024.)/2048.; vec4 wn=textureLod(uWN,uw+.5/2048.,0.),m1=textureLod(uM1,uw,0.),m2=textureLod(uM2,uw,0.); vec3 N; N.xz=(wn.xy*255.-128.)/127.; N.y=sqrt(max(1.-dot(N.xz,N.xz),.02)); float sl=1.-N.y,h=vP.y; vec3 c=mix(MEAN2,MEAN3,smoothstep(.3,.7,m1.r)); c=mix(c,MEAN4,smoothstep(.3,.66,m1.g)); c=mix(c,MEAN8,smoothstep(.35,.62,m1.b)); c=mix(c,MEAN9,smoothstep(.25,.75,m2.r)); c=mix(c,MEAN7,smoothstep(.10,.21,sl)); c=mix(c,MEAN6,smoothstep(.235,.33,sl)); c=mix(MEAN0,c,smoothstep(1.9,2.8,h)); vF=fogV(vP); vC=c*lightV(vP,N,normalize(uCam-vP),.9,0.,99.)*vF.a+vF.rgb; }`.replace(/MEAN(\d)/g, (_, i) => `vec3(${MEAN[i].join()})`);
export const PLAIN_FS = `in vec3 vC; in vec3 vP; in vec4 vF; layout(location=0) out vec4 o; void main(){ o=vec4(clamp(vC*(.62+.8*fbm(vP.xz*1.6)),0.,80.),1.); }`;

// Water on phones: laid over the finished ground half transparent instead of bending a copy of it. How deep it is comes from the map of heights.
export const WATER_FS = /* glsl */`in vec3 vP; in vec4 vA; in vec4 vR; in vec3 vN; in vec4 vF; in float vS; in vec3 vI; layout(location=0) out vec4 o; uniform sampler2D uWvN; uniform float uSea,uAmp,uLev; uniform mat4 uBt[2];
void main(){ for(int i=0;i<2;i++){ if(uBt[i][3].w<.5)continue; vec4 l=uBt[i]*vec4(vP,1.); if(abs(l.z)>2.2||l.y>.95||l.y<-.2)continue; float v=.6,u=0.; for(int j=0;j<3;j++){ u=l.z/(2.2*(1.-.1*(1.-v)*(l.z>0.?1.:.3))); float y=max((l.y-pow(abs(u),2.4)*.2856*(.4+.6*v))/.68,0.); v=min((-.18+sqrt(.0324+3.28*y))/1.64,1.); } if(v>.01&&abs(l.x)<.745*(1.-pow(abs(u)*(u>0.?1.:.8),2.6))*pow(sin(v*1.5708),.62))discard; }
 vec3 V=uCam-vP; float vd=length(V); V/=vd; bool und=uCam.y<vP.y-.02&&!gl_FrontFacing,sea=uSea>.5; if(und&&!sea&&abs(vP.y-uLev)>2.6)discard; vec2 q=vP.xz,a1,a2,a3; float fs=0.;
 if(sea){ a1=texture(uWvN,q*.031+uTime*vec2(.011,.007)).xy; a2=texture(uWvN,q*.083-uTime*vec2(.014,-.017)).xy; a3=texture(uWvN,q*.31+uTime*vec2(.05,.03)).xy; } else { vec2 fl=vA.xy; fs=length(fl); float t0=fract(uTime*.45),t1=fract(uTime*.45+.5),w=abs(t0*2.-1.); vec2 f=fl*1.6; a1=mix(texture(uWvN,(q-f*t0)*.23).xy,texture(uWvN,(q-f*t1)*.23+.37).xy,w); a2=texture(uWvN,q*.071+uTime*.008).xy; a3=mix(texture(uWvN,(q-f*t0)*.71).xy,texture(uWvN,(q-f*t1)*.71+.21).xy,w); if(vR.z>.5){ vec2 D=fl/max(fs,.01),c=vec2((vR.z-uTime)*.42,vR.w*.34); vec2 b1=texture(uWvN,c).xy-.5,b3=texture(uWvN,c*vec2(2.6,2.9)+.37).xy-.5; a1=.5+D*b1.x+vec2(-D.y,D.x)*b1.y; a3=.5+D*b3.x+vec2(-D.y,D.x)*b3.y; } }
 vec2 dn=(a1-.5)*1.1+(a2-.5)*.9+(a3-.5)*.55*exp(-vd*.012); dn*=(sea?mix(.35,1.,sat(uAmp))*mix(.55,1.,vA.z):.35+fs*.55+vA.z*.5)*mix(1.,.5,sat(vd*.01)); if(uWet>.05){ vec2 c=q*3.,i=floor(c); vec3 r=h32(i); float t=fract(uTime*1.3+r.z); vec2 e=c-i-.5-(r.xy-.5)*.5; float l=length(e); dn+=e/(l+.01)*sin((l-t*.5)*42.)*smoothstep(.09,.0,abs(l-t*.5))*(1.-t)*uWet*.9*exp(-vd*.06); }
 vec3 N=normalize(vec3(vN.x+dn.x,vN.y,vN.z+dn.y)),wcol=sea?vec3(.012,.066,.074):vec3(.020,.056,.048); if(und){ float nv=sat(-dot(N,V)),cr=smoothstep(.58,.72,nv); vec3 r=refract(-V,-N,1.33); if(dot(r,r)<.01)r=vec3(0.,1.,0.); vec3 c=mix(wcol*vI*1.15,envMap(normalize(vec3(r.x,abs(r.y)+.05,r.z)),.15)*.8,cr); o=vec4(c*vF.a+vF.rgb,1.); return; }
 float dep=max(vP.y-hm(q),0.); float dist=dep/max(V.y,.16); vec3 ab=sea?vec3(.42,.085,.062):vec3(.36,.095,.085),tr=exp(-ab*dist); float nv=sat(dot(N,V)),F=1.-nv; F*=F*F*F*F; F=.02+.98*F; vec3 R=reflect(-V,N); R.y=abs(R.y)+.01; vec3 rc=envMap(normalize(R),mix(.06,.22,sat(vd/500.)));
 vec3 c=wcol*vI*(1.-tr)*1.35; if(sea)c+=vec3(.02,.16,.13)*uSunCol*(vS*.07*sat(vA.y*.9+.15)*sat(dot(-V,normalize(uSunDir*vec3(1.,.2,1.)))*.5+.5)); c=c*(1.-F)+rc*F; float al=1.-(1.-F)*mix(dot(tr,vec3(.25,.45,.30)),smoothstep(0.,.06,max(tr.g,tr.b)),sea?1.:vR.z>.5?0.:lakeK(q)); /* the ground below has taken its share of the light already */
 { vec3 H=normalize(V+uSunDir); float nl=sat(dot(N,uSunDir)),nh=sat(dot(N,H)),lh=1.-sat(dot(uSunDir,H)),a2=.0011+.004*sat(vd/300.),d=nh*nh*(a2-1.)+1.,k=(a2+.02)*.5; lh*=lh*lh*lh*lh; c+=min(uSunCol*(vS*nl*(.02+.94*lh)*min(a2/(PI*d*d)*.25/((nl*(1.-k)+k)*(nv*(1.-k)+k)),60.)),vec3(60.)); }
 vec2 fq=q+dn*1.4; float ft=vnoise(fq*1.7+uTime*.12)*.5+vnoise(fq*4.3-uTime*.2)*.32+vnoise(fq*11.)*.18,fm=0.; if(sea){ if(vA.x<4.5||dep<.8){ float ed=smoothstep(.62,.0,dep),ln=.5+.5*sin(vA.x*5.2-uTime*1.15+fbm(q*.13)*7.),l1=abs(vnoise(fq*.85+uTime*.06)-.5)*2.,l2=abs(vnoise(fq*2.1-uTime*.09)-.5)*2.,l3=abs(vnoise(fq*5.3+uTime*.13)-.5)*2.,lace=1.-smoothstep(.03,.46,min(l1,l2*1.15)+l3*.22-.10); fm=max(max(ed*lace*smoothstep(.0,.35,ed),smoothstep(.20,.02,dep)*smoothstep(.30,.62,ft+.12)*.85),smoothstep(3.4,.3,vA.x)*ln*ln*lace*.75); } fm=max(fm,smoothstep(.30,.62,vA.y/max(uAmp,.2)*.8)*smoothstep(.55,.85,ft+vA.y*.22)*sat(uAmp-.45)*1.4); }
 else { if(vR.z>.5){ vec2 k=vec2((vR.z-uTime)*2.1,vR.w*2.3)+dn*.5; ft=vnoise(k)*.32+vnoise(k*vec2(2.3,2.7)+3.)*.31+vnoise(k*vec2(5.1,6.3))*.23+vnoise(k*vec2(11.,13.7)+9.)*.14; } fm=max(smoothstep(.13,.0,dep)*smoothstep(.42,.72,ft)*(.18+fs*.42),smoothstep(.72-.62*vA.z,.94-.42*vA.z,ft)*sat(vA.z*1.6)); }
 vec3 fc=vec3(.82,.88,.88)*vI*.9; if(!sea)fc*=.52+.62*smoothstep(.22,.78,ft); fm=sat(fm); c=mix(c,fc,fm); al=mix(al,1.,fm); float e=sea?sat(dep*14.):sat(dep*9.)*sat(sat(vA.w)+smoothstep(0.,.10,dep)*sat(1.+vA.w)); o=vec4(clamp(c*vF.a+vF.rgb*(1.-(1.-al)*exp(-.18*dep)),0.,80.),al)*e; }`;
