// Shared GLSL. Every world material includes COMMON (uniforms + lighting). Phones get lighter versions of the same functions from hafif.js.
import { LITE } from '../core/settings.js';
import { lightHead, LIGHT_L } from './hafif.js';

const HEAD_PC = /* glsl */`
precision highp float; precision highp int; precision highp sampler2D; precision highp sampler2DArray; precision highp sampler2DShadow; precision highp sampler3D;
#define PI 3.14159265
#define sat(x) clamp(x,0.,1.)
float h11(float p){p=fract(p*.1031);p*=p+33.33;p*=p+p;return fract(p);}
float h12(vec2 p){vec3 q=fract(vec3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return fract((q.x+q.y)*q.z);}
vec2 h22(vec2 p){vec3 q=fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));q+=dot(q,q.yzx+33.33);return fract((q.xx+q.yz)*q.zy);}
vec3 h32(vec2 p){vec3 q=fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));q+=dot(q,q.yxz+33.33);return fract((q.xxy+q.yzz)*q.zyx);}
float vnoise(vec2 p){vec2 i=floor(p),f=p-i;f=f*f*(3.-2.*f);return mix(mix(h12(i),h12(i+vec2(1,0)),f.x),mix(h12(i+vec2(0,1)),h12(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float s=0.,a=.5;for(int i=0;i<4;i++){s+=a*vnoise(p);p=p*2.03+vec2(17.1,-9.7);a*=.5;}return s;}
vec3 qrot(vec4 q,vec3 v){vec3 t=2.*cross(q.xyz,v);return v+q.w*t+cross(q.xyz,t);}
vec2 octE(vec3 n){n/=abs(n.x)+abs(n.y)+abs(n.z);vec2 o=n.y>=0.?n.xz:(1.-abs(n.zx))*vec2(n.x>=0.?1.:-1.,n.z>=0.?1.:-1.);return o*.5+.5;}
vec3 octD(vec2 u){u=u*2.-1.;vec3 n=vec3(u.x,1.-abs(u.x)-abs(u.y),u.y);if(n.y<0.)n.xz=(1.-abs(n.zx))*vec2(n.x>=0.?1.:-1.,n.z>=0.?1.:-1.);return normalize(n);}
float ign(vec2 p){return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715))));}
`;
export const HEAD = LITE ? lightHead(HEAD_PC) : HEAD_PC;
// uniforms shared by all world materials (same objects, see uniforms.js)
export const WORLD = /* glsl */`
uniform float uTime,uFrame,uWet,uAshOn,uSnow,uStorm,uMip; uniform vec3 uCam,uSunDir,uSunCol,uWind; uniform vec4 uFogA,uFogB; uniform vec3 uFogCol,uLava;
uniform sampler2DShadow uShTex; uniform mat4 uShMat[4]; uniform vec4 uShPar[4]; uniform vec4 uShInf;
uniform sampler2D uTShadow,uCloudSh,uEnv,uIrr; uniform vec4 uCloudPar;
uniform int uNL; uniform vec4 uLp[8]; uniform vec4 uLc[8]; uniform vec4 uSpP,uSpD,uSpC;
uniform sampler2D uWN,uM1,uM2;
`;
const LIGHT_PC = /* glsl */`
#ifdef VERT
#define RNDA .37
#define RNDB .61
#else
#define RNDA ign(gl_FragCoord.xy+uFrame*5.588238)
#define RNDB ign(gl_FragCoord.yx+uFrame*3.7)
#endif
float shTap(vec3 c,int i){vec4 a=uShPar[i];return texture(uShTex,vec3(a.xy+c.xy*a.z,c.z));}
float shadowCsm(vec3 P,vec3 N,float vd){
  float r=RNDA*6.2831; vec2 rt=vec2(cos(r),sin(r));
  for(int i=0;i<3;i++){ if(float(i)>=uShInf.x)break;
    vec4 a=uShPar[i]; vec3 Q=P+N*a.w*1.8; vec3 c=(uShMat[i]*vec4(Q,1.)).xyz; vec2 e=abs(c.xy-.5);
    if(max(e.x,e.y)<.485&&c.z<1.){ c.z-=.0004+.0006*float(i);
      float s=0.; float w=uShInf.y*(i==0?1.7:i==1?1.25:1.); vec2 d=rt*w; vec2 n=vec2(-d.y,d.x);
      s+=shTap(c+vec3(d*.35,0.),i)+shTap(c-vec3(d*.55,0.),i)+shTap(c+vec3(n*.8,0.),i)+shTap(c-vec3(n,0.),i)+shTap(c+vec3((d+n)*.95,0.),i);
      return s*.2; } }
  return 1.; }
#ifdef TREE
#define LIFT .35
#else
#define LIFT .35*smoothstep(.72,.95,N.y)
#endif
float skyVis(vec3 P,vec3 N){ // soft occlusion from above: what hangs over this point; only level ground is lifted clear of itself, or walls would look through their own ceiling
  if(uShInf.z<.5)return 1.; vec3 c=(uShMat[3]*vec4(P+N*.25+vec3(0.,LIFT,0.),1.)).xyz; vec2 e=abs(c.xy-.5); float f=max(e.x,e.y); if(f>.49)return 1.;
  float r=RNDB*6.2831; float s=0.; for(int i=0;i<6;i++){float a=r+float(i)*2.4;float k=sqrt((float(i)+.5)/6.)*uShInf.w; s+=shTap(c+vec3(cos(a)*k,sin(a)*k,0.),3);}
  return mix(s/6.,1.,smoothstep(.40,.49,f)); }
float farShadow(vec3 P){ vec2 u=(P.xz+1024.)/2048.; vec4 t=texture(uTShadow,u); float s=1.; if(all(lessThan(abs(u-.5),vec2(.498))))s=sat((P.y-t.r)*t.g+.5); // t.r: height of the shadow edge, t.g: 1/softness
  vec2 q=P.xz-uSunDir.xz/max(uSunDir.y,.12)*(P.y-900.); float c=texture(uCloudSh,q/uCloudPar.x+uCloudPar.yz).r; return s*mix(1.,c,uCloudPar.w); }
vec3 irrad(vec3 n){return texture(uIrr,octE(n)*.875+.0625).rgb;}
vec3 envMap(vec3 r,float rough){float l=rough*(1.7-.7*rough)*6.;return textureLod(uEnv,octE(r),l).rgb;}
vec3 fogApply(vec3 col,vec3 P,out float T){ vec3 v=P-uCam; float d=length(v); v/=max(d,1e-3); d*=d/(d+110.); float k=max(abs(v.y),.002)*sign(v.y+1e-6); float h0=max(uCam.y,0.)*uFogA.y; float od=uFogA.x*exp(-h0)*(1.-exp(-min(k*uFogA.y*d,40.)))/(k*uFogA.y); od=clamp(od,0.,40.)+uFogB.x*d;
  T=exp(-od); vec3 in_=textureLod(uEnv,octE(normalize(vec3(v.x,max(v.y,.03)+.05,v.z))),3.5).rgb*uFogB.y; float g=max(dot(v,uSunDir),0.); in_+=uSunCol*uFogA.z*(pow(g,8.)*.35+pow(g,48.)*.6); in_=mix(in_,uFogCol,uFogB.z); return col*T+in_*(1.-T); }
vec3 ggx(vec3 N,vec3 V,vec3 L,float a2,vec3 F0,out float nl){ nl=sat(dot(N,L)); vec3 H=normalize(V+L); float nh=sat(dot(N,H)),lh=sat(dot(L,H)),nv=sat(dot(N,V))+.02; float d=nh*nh*(a2-1.)+1.; float D=a2/(PI*d*d); float k=(a2+.02)*.5; float G=.25/((nl*(1.-k)+k)*(nv*(1.-k)+k)); vec3 Fg=max(vec3(1.-sqrt(sqrt(a2))),F0); return (F0+(Fg-F0)*pow(1.-lh,5.))*min(D*G,60.); }
struct Surf{vec3 P,N,V,alb,emis;float rough,metal,ao,trans,vd,sky,spec;}; // spec: how much of the sun's glint the small gaps of the surface let through
vec4 shade(Surf s){
  float r=clamp(s.rough,.045,1.),a2=r*r*r*r; vec3 F0=mix(vec3(.04),s.alb,s.metal),dif=s.alb*(1.-s.metal); float nl; vec3 col=vec3(0.);
  float fs=farShadow(s.P),sh=min(shadowCsm(s.P,s.N,s.vd),fs); vec3 sp=ggx(s.N,s.V,uSunDir,a2,F0,nl)*s.spec;
  if(sh>0.){ vec3 L=uSunCol*sh; float w=nl; if(s.trans>0.){ float b=sat(-dot(s.N,uSunDir)*.8+.2); float f=pow(sat(-dot(s.V,uSunDir)),4.); col+=dif*vec3(1.05,1.12,.55)*L*(b*.55+f*.9)*s.trans/PI; w=sat((dot(s.N,uSunDir)+.35)/1.35); } col+=(dif/PI*w+sp*nl)*L; }
  float sky=s.sky*skyVis(s.P,s.N); float ao=s.ao*mix(.22,1.,sky); vec3 bnc=irrad(vec3(s.N.x,-abs(s.N.y),s.N.z));
  vec3 am=(irrad(s.N)*ao+bnc*.12*s.ao+uSunCol*vec3(.050,.045,.030)*fs*max(uSunDir.y,0.)*(.5-.5*s.N.y)*s.ao*mix(.30,1.,sky))*dif; float nv=sat(dot(s.N,s.V)); vec3 R=reflect(-s.V,s.N); float so=sat(pow(nv+ao,exp2(-8.*r-1.))-1.+ao); vec2 ab; { vec4 c0=vec4(-1.,-.0275,-.572,.022),c1=vec4(1.,.0425,1.04,-.04); vec4 q=r*c0+c1; float a=min(q.x*q.x,exp2(-9.28*nv))*q.x+q.y; ab=vec2(-1.04,1.04)*a+q.zw; }
  am+=envMap(R,r)*(F0*ab.x+ab.y)*so*mix(.12,1.,sky);
  for(int i=0;i<8;i++){ if(i>=uNL)break; vec3 d=uLp[i].xyz-s.P; float q=dot(d,d),rr=uLp[i].w; if(q<rr*rr){ float l=sqrt(q); float at=pow(sat(1.-pow(q/(rr*rr),2.)),2.)/(q+.25); vec3 ld=d/l; float n2; vec3 s2=ggx(s.N,s.V,ld,a2,F0,n2); float wr=sat((dot(s.N,ld)+.25)/1.25); col+=(dif/PI*mix(n2,wr,.5)+s2*n2)*uLc[i].rgb*at; } }
  if(uSpC.w>0.){ vec3 d=uSpP.xyz-s.P; float q=dot(d,d),l=sqrt(q); vec3 ld=d/l; float cn=dot(-ld,uSpD.xyz); float c=smoothstep(uSpD.w,mix(uSpD.w,1.,.55),cn)+.12*smoothstep(uSpD.w-.25,1.,cn); if(c>0.&&l<uSpP.w){ float n2; vec3 s2=ggx(s.N,s.V,ld,a2,F0,n2); col+=(dif/PI+s2)*n2*uSpC.rgb*c*pow(sat(1.-l/uSpP.w),2.)/(q*.06+1.); } }
  vec3 tot=col+am+s.emis; float T; float af=dot(am,vec3(.33))/max(dot(tot,vec3(.33)),1e-4); vec3 o=fogApply(tot,s.P,T); return vec4(o,sat(af)*T); }
#ifndef VERT
vec3 perturb(vec3 N,vec3 P,vec2 uv,vec2 nxy){ vec3 p1=dFdx(P),p2=dFdy(P); vec2 u1=dFdx(uv),u2=dFdy(uv); vec3 a=cross(p2,N),b=cross(N,p1); vec3 T=a*u1.x+b*u2.x,B=a*u1.y+b*u2.y; float m=max(dot(T,T),dot(B,B)); if(m<1e-20)return N; m=inversesqrt(m); vec2 q=nxy*2.-1.; return normalize(T*m*q.x+B*m*q.y+N*sqrt(max(1.-dot(q,q),.05))); }
#endif
// weather laid on any up facing surface
void weather(inout vec3 alb,inout float rough,inout float metal,vec3 P,vec3 N,float sky){ float up=smoothstep(.35,.85,N.y)*sky; if(uAshOn>.01){ float n=vnoise(P.xz*3.1)+.5*vnoise(P.xz*11.); float a=smoothstep(1.35-uAshOn*1.3,1.55-uAshOn*1.1,n*.67+up*.75); alb=mix(alb,vec3(.105,.098,.095),a*.92); rough=mix(rough,.95,a); metal*=1.-a; }
  if(uWet>.01){ float w=uWet*mix(.35,1.,up)*sky; alb*=mix(1.,.55,w*(1.-metal)); rough=mix(rough,max(.12,rough*.42),w*.85); } }
`;
export const LIGHT = LITE ? LIGHT_L : LIGHT_PC;
export const FULL_VS = /* glsl */`out vec2 vUv; void main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);vUv=p;gl_Position=vec4(p*2.-1.,0.,1.);}`;
