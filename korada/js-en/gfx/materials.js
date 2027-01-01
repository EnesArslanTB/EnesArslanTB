// Lit materials for everything that is not ground, sky or water. One shader source, switched by defines.
import * as THREE from 'three';
import { early, U } from './gfx.js';
import { lit } from './uniforms.js';
import { HEAD, WORLD, LIGHT } from './glsl.js';
import { GROUND, HM } from './terrain.js';
import { SKIN0 } from './chest.js';
import { LITE } from '../core/settings.js';
import { swap } from './hafif.js';

export const AUTUMN = `vec3 autumn(vec3 c,float au,float h){ if(au<.02)return c; float isL=smoothstep(-.012,.02,c.g-c.r*.94)*smoothstep(.0,.03,c.g-c.b); float gr=dot(c,vec3(.34,.5,.16)); vec3 e=mix(vec3(2.7,.70,.12),vec3(3.1,1.45,.20),h); e=mix(e,vec3(2.2,.33,.09),smoothstep(.72,.95,au)*step(.45,h)); return mix(c,e*(gr*1.05+.012),isL*sat(au*1.6)); }`;
const VS = `
in vec3 position; in vec4 normal; in vec2 uv; in float layer; in vec4 color;
#ifdef INST
in vec4 iA,iQ,iT,iM;
#endif
#ifdef SKIN
in vec4 skinI,skinW; uniform highp sampler2D uBones; uniform mat4 modelMatrix;
#ifdef FUR
uniform float uShells;
#endif
#endif
uniform mat4 viewMatrix,projectionMatrix; uniform float uTime; uniform vec3 uWind,uCam;
#ifdef VIEWMODEL
uniform mat4 uVmProj;
#endif
#ifndef SKIN
uniform vec4 uObjA,uObjQ;
#endif
#ifdef HIDE
flat out float vHide;
#endif
#ifdef BEAST
flat out float vCoat;
#endif
#ifdef DYE
flat out vec2 vDye;
#endif
out vec3 vP,vN; out vec2 vUv; flat out float vL; out vec4 vC,vT; flat out vec4 vM; out vec3 vR; out float vSh;
${HEAD.includes('qrot') ? '' : ''}
void main(){ vec3 p=position,n=normal.xyz; vUv=uv; vL=layer; vC=color; vT=vec4(.5,.5,.5,1.); vM=vec4(1.,0.,0.,0.); vR=p; vSh=0.;
#ifdef SKIN
 vec3 q=vec3(0.),m=vec3(0.); int row=int(modelMatrix[3].x+.5); float deep=0.; // metres that this point is drawn deeper than it is
#ifdef BEAST
 vCoat=modelMatrix[3].z;
#endif
#ifdef DYE
 vDye=vec2(modelMatrix[3].z,color.g*255.);
#endif
#ifdef HIDE
 int hb=int(modelMatrix[3].y+.5),rg=int(color.g*255.+.5); vHide=(hb&rg)!=0?1.:0.; vC.g=0.; if((hb&256)!=0&&(rg&44)!=0)deep=.08*smoothstep(.66,.78,p.y); // below a cloak: trunk, arms and thighs
#endif
#ifdef STRAP
 if(STRAP)deep=-.02; else if(color.g>.02)deep=.08; vC.g=0.; // straps and bags lie on the cloth, the wrappings of the arms are below the cloak with them
#endif
#ifdef FUR
 float sh=float(gl_InstanceID+1)/uShells; vSh=sh; float fl=color.a*.06; p+=normalize(n)*fl*sh+vec3(0.,-.35,0.)*fl*sh*sh;
#endif
 for(int k=0;k<4;k++){ float w=skinW[k]; if(w<=0.)continue; int b=int(skinI[k]+.5)*3; vec4 a=texelFetch(uBones,ivec2(b,row),0),c=texelFetch(uBones,ivec2(b+1,row),0),d=texelFetch(uBones,ivec2(b+2,row),0); q+=w*vec3(dot(a.xyz,p)+a.w,dot(c.xyz,p)+c.w,dot(d.xyz,p)+d.w); m+=w*vec3(dot(a.xyz,n),dot(c.xyz,n),dot(d.xyz,n)); }
 vec3 P=q; vec3 N=m;
#else
#ifdef INST
 vec4 A=iA,Q=iQ; vT=iT; vM=iM;
#else
 vec4 A=uObjA,Q=uObjQ;
#endif
#ifdef WIND
 { float ph=dot(A.xz,vec2(.13,.17)); float gu=.55+.45*sin(uTime*.9+ph*1.3)+.35*sin(uTime*2.3+ph*3.1); float hh=max(p.y,0.); float bend=hh*hh*.00042*uWind.z*gu*color.b*4.; vec3 wl=qrot(vec4(-Q.xyz,Q.w),vec3(uWind.x,0.,uWind.y)); p+=wl*bend; float fl=color.a*uWind.z; p+=(wl*.6+vec3(0.,.5,0.))*fl*.11*sin(uTime*(3.1+color.g*2.)+dot(position,vec3(2.1,1.7,2.6))+ph*5.)+vec3(.0,1.,.0)*fl*.03*sin(uTime*7.3+dot(position,vec3(9.1,5.3,7.7))); }
#endif
 vec3 P=A.xyz+qrot(Q,p*A.w),N=qrot(Q,n);
#endif
 vP=P; vN=N;
#ifdef VIEWMODEL
 vec4 c=uVmProj*viewMatrix*vec4(P,1.); c.z=(c.z/c.w*.5+.5)*.09*c.w-c.w; gl_Position=c;
#else
 gl_Position=projectionMatrix*viewMatrix*vec4(P,1.);
#ifdef SKIN
 if(deep!=0.){ float z=(viewMatrix*vec4(P,1.)).z-deep; gl_Position.z=(projectionMatrix[2][2]*z+projectionMatrix[3][2])/(projectionMatrix[2][3]*z+projectionMatrix[3][3])*gl_Position.w; } // so that a moving elbow does not come through the cloth
#endif
#endif
}`;
const FS = `
#ifdef BAKE
#define FBIAS 1.
#else
#define FBIAS .52
#endif
#ifdef HIDE
flat in float vHide;
#endif
#ifdef BEAST
flat in float vCoat;
#endif
#ifdef DYE
flat in vec2 vDye; uniform vec3 uDye[40]; // the colours somebody has chosen for themselves (three bits each) and the part of the body
#endif
in vec3 vP,vN; in vec2 vUv; flat in float vL; in vec4 vC,vT; flat in vec4 vM; in vec3 vR; in float vSh; layout(location=0) out vec4 o;
#ifdef BAKE
layout(location=1) out vec4 o2;
#endif
uniform sampler2DArray uA,uB; uniform vec3 uGlow;
#ifdef PROP
uniform vec3 uPal[42];
#endif
#ifdef CRATE
uniform sampler2DArray uKA,uKB; // the painted chests: colour + glow, normal + roughness + metal
#endif
#ifdef TREE
uniform sampler2DArray uFA,uFB;
#endif
#ifdef DYE
vec3 dyed(vec3 a){ int q=int(vDye.x+.5),rg=int(vDye.y+.5),i=0; if(q==0)return a; float mx=max(a.r,max(a.g,a.b)),mn=min(a.r,min(a.g,a.b)),lu=dot(a,vec3(.30,.55,.15));
#ifndef VIEWMODEL
 if(vL>1.5){ i=(q>>3)&7; if(i==0)return a; return uDye[8+i]*mix(vec3(lu/.082),a/uDye[8],.3); } // hair
 if(vL>.5){ float st=(mx-mn)/max(mx,1e-4); if((rg&32)!=0){ i=(q>>12)&7; if(i>0)a=mix(a,uDye[32+i]*mix(vec3(lu/.078),a/uDye[32],.25),smoothstep(.22,.32,st)); } // the trousers, but for the grey plate and the knitted sleeve on the knees
  else if((rg&4)!=0){ i=(q>>9)&7; if(i>0)a=mix(a,uDye[24+i]*lu/.32,(1.-smoothstep(.36,.50,st))*smoothstep(.06,.14,mx)); } return a; } // what is white of the top
 float bl=smoothstep(1.15,1.5,a.b/max(a.r,1e-4)); if(bl>0.){ i=(q>>6)&7; if(i>0)a=mix(a,uDye[16+i]*lu/.123,bl); return a; } // ear muffs
#endif
 i=q&7; if(i>0)a*=mix(vec3(1.),uDye[i]/uDye[0],smoothstep(1.12,1.4,a.r/max(a.g,1e-4))*smoothstep(.03,.10,a.r)); return a; } // skin
#endif
void main(){
#ifdef HIDE
 if(vHide>.5)discard;
#endif
 if(vM.x<.995){ float d=ign(gl_FragCoord.xy+uFrame*3.1); if(vM.x>.5?d>(vM.x-.5)*2.:d<1.-vM.x*2.)discard; }
 vec2 t=vec2(vUv.x,1.-vUv.y); vec2 gx=dFdx(t)*uMip,gy=dFdy(t)*uMip; vec3 N=normalize(vN),V=normalize(uCam-vP); float vd=distance(uCam,vP); Surf s; s.spec=1.; s.trans=0.; s.emis=vec3(0.); s.metal=0.; s.sky=1.; float ao=1.-vC.r; vec4 A,B;
#ifdef TREE
 if(vL>199.5){
#ifndef BAKE
 if(vd<1.7&&vd<.45+1.25*ign(gl_FragCoord.yx+uFrame*2.3))discard; // branches right in front of the eye give way
#endif
 vec3 tc=vec3(t,vL-200.); A=textureGrad(uFA,tc,gx*FBIAS,gy*FBIAS); if(A.a<.34+.22*ign(gl_FragCoord.xy+uFrame*2.7))discard; B=textureGrad(uFB,tc,gx,gy); vec3 Ng=N; if(!gl_FrontFacing)N=-N; s.N=normalize(mix(normalize(perturb(N,vP,vUv,B.xy)),normalize(vN),.45)); vec3 c=A.rgb*vT.rgb*2.; if(vL<200.5){ c=c*1.25+vec3(.004,.006,.0); 
#ifndef BAKE
 c=autumn(c,vT.a,vC.g); if(vT.a<.02)c*=mix(vec3(.50,.74,.62),vec3(.92,.94,.66),vC.g);
#endif
 } else c*=mix(vec3(1.),vec3(1.12,1.04,.72),sat(vC.g)); s.alb=c*mix(1.,.72,vC.r); s.rough=clamp(B.z,.45,.95); s.spec=.45; s.trans=.75*(1.-vC.r*.7); ao=mix(1.,.32,vC.r); }
 else
#endif
 { vec3 tc=vec3(t,vL);
#ifdef BEAST
 if(abs(vL-5.)<.5){ float kb=vC.b*.034; gx+=vec2(kb,0.); gy+=vec2(0.,kb); } // the horse's side photo is stretched over its front and back: soft there
#endif
 A=textureGrad(uA,tc,gx,gy); B=textureGrad(uB,tc,gx,gy);
#ifdef CUT
 if(CUTL&&A.a<.4)discard; float ro=CUTL?.62:A.a;
#else
 float ro=A.a;
#endif
#ifdef TWOSIDE
 if(!gl_FrontFacing&&!(OUTL))N=-N; // hair keeps the light of the head it lies on, whichever side of it is seen
#endif
#ifdef BEAST
 s.rough=B.z; if(abs(vL-5.)<.5)B.xy=mix(vec2(.5),B.xy,.5);
#else
 s.rough=ro; s.metal=B.z;
#endif

#ifdef CRATE
 if(vL>${SKIN0 - 0.5}){ tc.z-=${SKIN0}.; A=textureGrad(uKA,tc,gx,gy); B=textureGrad(uKB,tc,gx,gy); s.rough=B.z; s.metal=B.w; s.emis=A.rgb*A.a*CRATE; }
#endif
 s.N=perturb(N,vP,vUv,B.xy); s.alb=A.rgb;
#ifdef DYE
 s.alb=dyed(s.alb);
#endif
 }
#ifdef BEAST
 if(abs(vL-5.)<.5){ // the horses' coats: chestnut, bay, grey, black
  float hr=step(.77,t.y)*step(t.x,.502),bd=step(t.y,.765)*step(t.x,.885),lu=dot(s.alb,vec3(.35,.5,.15)),lg=vC.g; vec3 c=s.alb,h=s.alb,sk=vec3(.026,.018,.015); s.rough=mix(max(s.rough,.6),.85,max(hr,vC.r)); s.spec=mix(.8,.25,max(hr,vC.r));
  if(vCoat<.5)c*=vec3(.70,.60,.56);
  else if(vCoat<1.5){ c=mix(c*vec3(.46,.38,.33),vec3(.010)+c*.07,smoothstep(.2,.85,lg)); h=s.alb*.30; sk=vec3(.008); }
  else if(vCoat<2.5){ float dp=smoothstep(.30,.62,vnoise(vR.zy*vec2(17.,19.)+vR.x*5.)); c=vec3(lu*1.32+.045)*vec3(1.,.985,.97)*mix(.60,1.12,dp)*mix(1.,.34,smoothstep(.1,.9,lg)); h=vec3(lu*3.4+.012)*vec3(1.,.97,.93); sk=vec3(.085,.082,.078); }
  else { c=c*vec3(.125,.115,.13)+.0025; h=s.alb*.26; sk=vec3(.006); }
  c=mix(c,sk,smoothstep(.15,.6,vC.r));
  s.alb=mix(mix(s.alb,c,bd),h,hr); }
 if(vL>250.){ s.alb=vC.rgb*vC.rgb; s.rough=.85; s.N=N; ao=1.; } else { ao=1.; }
#ifdef FUR
 if(vC.a<.02)discard; { vec3 rp=vR*230.; vec3 ap=abs(normalize(vN)); vec2 cu=rp.xz; if(ap.x>ap.y&&ap.x>ap.z)cu=rp.zy; else if(ap.z>ap.y)cu=rp.xy; cu+=vec2(0.,-vSh*1.1); vec2 ci=floor(cu),cf=cu-ci-.5; float h=h12(ci); float r=length(cf-.35*(h22(ci)-.5)); float th=(1.-vSh)*.62; if(vSh>h*.55+.45||r>th)discard; float dk=mix(.42,1.12,vSh); s.alb*=dk*(.82+.36*h); ao*=mix(.45,1.,vSh); s.rough=.72; s.trans=.25*vSh; }
#else
 s.alb*=mix(1.,.62,smoothstep(.0,.3,vC.a));
#endif
#else
#ifdef REED
 { float m=abs(vUv.x-.5)*2.; vec3 c=mix(vec3(.085,.30,.03),vec3(.34,.80,.10),vC.g); c=mix(c,vec3(.60,.95,.28),smoothstep(.30,.0,m)*.50+smoothstep(.80,1.,m)*.30); if(vUv.y>9.)c=vec3(.80,.90,.52); s.alb=c*(.84+.32*vnoise(vec2(vUv.x*19.,vUv.y*2.+vT.a*9.))); s.rough=.5; s.metal=0.; s.spec=.6; s.trans=.9*(1.-vC.r); s.N=N; ao=1.-vC.r*.8; }
#endif
#ifndef TREE
 s.alb*=vT.rgb*2.;
#else
 if(vL<199.5)s.alb*=vT.rgb*2.;
#endif
#endif
#ifdef PROP
 if(vC.a>.002){ int pi=int(vC.a*255.+.5); float lu=dot(s.alb,vec3(.3,.6,.1)); s.alb=uPal[pi]*(.28+lu*1.7); }
 if(vC.g>0.){ s.alb=mix(s.alb,s.alb*1.45+.02,vC.g*.6*(1.-s.metal)); s.rough=mix(s.rough,s.rough*.85,vC.g); }
 if(vM.y>0.){ float cr=abs(vnoise(vP.xz*2.3+vP.y*1.7)-.5)*2.; float k=smoothstep(.02+vM.y*.10,.0,cr)*step(.12,vM.y); s.alb*=mix(1.,.12,k); s.alb*=1.-vM.y*.35*vnoise(vP.xy*3.+vP.z*2.); }
 if(vM.z>0.){ float m=smoothstep(.25,.7,N.y*.8+fbm(vP.xz*1.3+vP.y)*.9-.55)*vM.z; vec3 mc=mix(vec3(.055,.075,.022),vec3(.12,.13,.035),vnoise(vP.xz*7.)); s.alb=mix(s.alb,mc,m); s.rough=mix(s.rough,.95,m); s.metal*=1.-m; }
 { float g=vC.b*vT.a; if(g>0.)s.emis=(vC.a>.01&&vC.a<.014?vec3(1.,.16,.025)*2.6:uGlow*7.)*g*g*(.25+A.r); }
#endif
 s.P=vP; s.V=V; s.ao=ao; s.vd=vd; s.N=normalize(s.N);
#if !defined(VIEWMODEL)&&!defined(BEAST)
 weather(s.alb,s.rough,s.metal,vP,N,1.);
#endif
#ifdef VIEWMODEL
 s.sky=1.;
#endif
#ifdef BAKE
 o=vec4(sqrt(sat(s.alb)),1.); o2=vec4(s.N*.5+.5,s.ao); return;
#endif
 o=shade(s); 
#ifdef GHOST
 o=vec4(uGlow*(.35+.65*pow(1.-abs(dot(N,V)),2.))*(.7+.3*sin(uTime*5.)),.42);
#endif
}`;
const DFS = `
#ifdef HIDE
flat in float vHide;
#endif
in vec2 vUv; flat in float vL; flat in vec4 vM; uniform sampler2DArray uA; 
#ifdef TREE
uniform sampler2DArray uFA;
#endif
void main(){
#ifdef HIDE
 if(vHide>.5)discard;
#endif
#ifdef TREE
 if(vL>199.5&&texture(uFA,vec3(vUv.x,1.-vUv.y,vL-200.)).a<.4)discard;
#endif
#ifdef CUT
 if(CUTL&&texture(uA,vec3(vUv.x,1.-vUv.y,vL)).a<.4)discard;
#endif
}`;
export const PAL = { ore: 1, sulphur: 2, ember: 3, raw: 4, cooked: 5, berry: 6, leaf: 7, straw: 8, cloth: 9, leather: 10, fat: 11, bone: 12, coal: 13, powder: 14, steel: 15, brass: 16, red: 17, green: 18, paper: 19, ink: 20, copper: 21, orange: 22, glass: 23, white: 24, fish: 25, root: 26, herb: 27, dark: 28, cel: 29, wood: 30, soil: 31, blue: 32, pale: 33, chalk: 34, stone: 35, oak: 36, walnut: 37, ochre: 38, oxide: 39, petrol: 40, lime: 41 }; // recolours for plain materials
const PALC = [[1, 1, 1], [0.30, 0.13, 0.065], [0.72, 0.52, 0.06], [0.95, 0.2, 0.03], [0.42, 0.05, 0.045], [0.16, 0.062, 0.026], [0.05, 0.06, 0.24], [0.1, 0.2, 0.04], [0.42, 0.33, 0.15], [0.44, 0.39, 0.29], [0.19, 0.095, 0.045], [0.7, 0.64, 0.48], [0.6, 0.54, 0.4], [0.014, 0.014, 0.016], [0.05, 0.05, 0.055], [0.33, 0.35, 0.38], [0.55, 0.38, 0.12], [0.36, 0.03, 0.02], [0.05, 0.125, 0.065], [0.6, 0.54, 0.4], [0.12, 0.27, 0.28], [0.6, 0.26, 0.13], [0.82, 0.25, 0.05], [0.28, 0.5, 0.5], [0.74, 0.74, 0.7], [0.33, 0.4, 0.43], [0.44, 0.29, 0.13], [0.12, 0.27, 0.1], [0.04, 0.042, 0.045], [0.16, 0.2, 0.26], [0.24, 0.115, 0.045], [0.06, 0.042, 0.028], [0.018, 0.095, 0.25], [0.12, 0.28, 0.48], [0.95, 0.97, 1], [0.33, 0.32, 0.3], [0.172, 0.074, 0.029], [0.085, 0.036, 0.016], [0.24, 0.124, 0.032], [0.128, 0.027, 0.014], [0.03, 0.065, 0.067], [0.29, 0.243, 0.168]];
// The colours a castaway can choose, up to eight for each part; the first is the one they came with. Six figures: the mean colour of that part on the body, as on a screen.
export const DYES = [
  ['ten', 'Skin', ['e2ae98', 'c58d68', '95603f', '5e3a28']],
  ['sac', 'Hair', ['6b4726', '1e1c1f', '3a281b', 'c9a05a', '97381b', '9c9b99', '2c5fa3', 'bb5282']],
  ['kulaklik', 'Ear muffs', ['4f6183', 'a5281f', '3f7a3c', 'd6a021', '26262b', 'd9d4c8', 'cf6a24', 'c0608f']],
  ['ust', 'Top', ['9f9c8c', '2b2b30', '9c2f23', '2d5791', '4a763b', 'c8962a', 'bf5a22', '65488a']],
  ['pantolon', 'Trousers', ['535140', '26272a', '9a8056', '2b3a5a', '573f2c', 'a3a8a6', '652430', '2b4a35']],
];
const linear = (h) => new THREE.Vector3(...[0, 2, 4].map((i) => { const c = parseInt(h.slice(i, i + 2), 16) / 255; return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4; }));
export const shared = { uDye: { value: DYES.flatMap(([, , l]) => Array.from({ length: 8 }, (_, i) => linear(l[i] || l[0]))) }, uPal: { value: PALC.map((c) => new THREE.Vector3(...c)) }, uVmProj: { value: new THREE.Matrix4() }, uBones: { value: null }, uKA: { value: null }, uKB: { value: null } };
const CRATE = '2.5'; // how strongly the glowing parts of a chest shine
export const LOOK = { // every kind of surface in the game
  prop: { inst: true, defines: { PROP: 1 } }, two: { inst: true, defines: { PROP: 1, TWOSIDE: 1, CRATE }, side: 2 }, one: { defines: { PROP: 1, TWOSIDE: 1, CRATE }, side: 2 }, ghost: { defines: { PROP: 1, GHOST: 1, TWOSIDE: 1 }, side: 2, ghost: true, noDepth: true }, paint: { inst: true, defines: { PROP: 1, CUT: 1, CUTL: '(true)' } },
  tree: { inst: true, defines: { WIND: 1, TREE: 1 }, side: 2 }, reed: { inst: true, defines: { WIND: 1, REED: 1, TWOSIDE: 1 }, side: 2 }, bake: { defines: { TREE: 1, BAKE: 1 }, side: 2, noDepth: true },
  hero: { skin: true, side: 2, defines: { CUT: 1, CUTL: '(vL>1.5)', OUTL: '(vL>1.5)', TWOSIDE: 1, HIDE: 1, DYE: 1 } }, folk: { skin: true, side: 2, defines: { CUT: 1, CUTL: '(vL>1.5)', TWOSIDE: 1 } }, man: { skin: true }, cloth: { skin: true, side: 2, defines: { TWOSIDE: 1, STRAP: '(layer>2.5)' } },
  beast: { skin: true, side: 2, defines: { BEAST: 1, CUT: 1, CUTL: '(abs(vL-1.)<.5||abs(vL-5.)<.5)', TWOSIDE: 1 } }, fur: { skin: true, noDepth: true, defines: { BEAST: 1, FUR: 1 } },
  arm: { skin: true, side: 2, noDepth: true, defines: { VIEWMODEL: 1, TWOSIDE: 1, DYE: 1 } }, held: { side: 2, noDepth: true, defines: { VIEWMODEL: 1, TWOSIDE: 1, PROP: 1, CRATE } },
};
// Phones: haze and the shadow of far hills are worked out at the corners of the triangles; leaves, bark and reed get all of their light there.
const VS_L = LITE && HEAD + '#define VERT\n' + WORLD + LIGHT + swap(VS, [['uniform mat4 viewMatrix,projectionMatrix; uniform float uTime; uniform vec3 uWind,uCam;', 'uniform mat4 viewMatrix,projectionMatrix; out vec4 vF; out float vS;\n#if defined(TREE)||defined(REED)\nout vec3 vLi;\n#endif'], [' vP=P; vN=N;', ` vP=P; vN=N; vF=fogV(P);
#if defined(TREE)||defined(REED)
 vS=distance(P,uCam); { float lf=step(199.5,layer);
#ifdef REED
 float a0=1.-color.r*.8,tr=.9*(1.-color.r);
#else
 float a0=mix(1.-color.r,mix(1.,.32,color.r),lf),tr=lf*.75*(1.-color.r*.7);
#endif
 vLi=lightV(P,normalize(N),(uCam-P)/max(vS,1e-3),a0,tr,vS); }
#else
 vS=farShadow(P);
#endif`]]);
const FS_L = LITE && HEAD + WORLD + 'in vec4 vF; in float vS;\n#define FARSH vS\n#define FOGV vF\n' + LIGHT + swap(FS, [['+uFrame*3.1', ''], ['vec2 gx=dFdx(t)*uMip,gy=dFdy(t)*uMip;', ''], ['A=textureGrad(uA,tc,gx,gy); B=textureGrad(uB,tc,gx,gy);', '\n#ifdef BEAST\n A=texture(uA,tc,hb); B=texture(uB,tc,hb);\n#else\n A=texture(uA,tc); B=texture(uB,tc); if(vL>62.5&&vL<82.5&&(vL<67.5||vL>79.5)){ vec3 k=vec3(t*6.,36.); A.rgb*=texture(uA,k).g*32.; B.xy+=texture(uB,k).xy-.5; } // one small picture covers a whole boulder: the cracks of dark_rock_02 over it, finer\n#endif\n'], ['if(abs(vL-5.)<.5){ float kb=vC.b*.034; gx+=vec2(kb,0.); gy+=vec2(0.,kb); }', 'float hb=abs(vL-5.)<.5?vC.b*4.5:0.;'], ['A=textureGrad(uKA,tc,gx,gy); B=textureGrad(uKB,tc,gx,gy);', 'A=texture(uKA,tc); B=texture(uKB,tc);'], [FS.slice(FS.indexOf(' if(vL>199.5){\n#ifndef BAKE'), FS.indexOf(' { vec3 tc=vec3(t,vL);\n')), '#endif\n']]);
const LEAF_L = LITE && HEAD + WORLD + AUTUMN + `in vec2 vUv; flat in float vL; in vec4 vC,vT; flat in vec4 vM; in vec3 vLi; in vec4 vF; in float vS; layout(location=0) out vec4 o; uniform sampler2DArray uA,uFA;
void main(){ if(vM.x<.995){ float d=ign(gl_FragCoord.xy); if(vM.x>.5?d>(vM.x-.5)*2.:d<1.-vM.x*2.)discard; } vec2 t=vec2(vUv.x,1.-vUv.y); vec3 c;
#ifdef REED
 float m=abs(vUv.x-.5)*2.; c=mix(vec3(.085,.30,.03),vec3(.34,.80,.10),vC.g); c=mix(c,vec3(.60,.95,.28),smoothstep(.30,.0,m)*.50+smoothstep(.80,1.,m)*.30); if(vUv.y>9.)c=vec3(.80,.90,.52); c*=vT.rgb*2.;
#else
 if(vL>199.5){ if(vS<1.7&&vS<.45+1.25*ign(gl_FragCoord.yx))discard; vec4 A=texture(uFA,vec3(t,vL-200.),-.6); if(A.a<.42)discard; c=A.rgb*vT.rgb*2.; if(vL<200.5){ c=c*1.25+vec3(.004,.006,.0); c=autumn(c,vT.a,vC.g); if(vT.a<.02)c*=mix(vec3(.50,.74,.62),vec3(.92,.94,.66),vC.g); } else c*=mix(vec3(1.),vec3(1.12,1.04,.72),sat(vC.g)); c*=mix(1.,.72,vC.r); }
 else c=texture(uA,vec3(t,vL)).rgb*vT.rgb*2.;
#endif
 if(uWet>.01)c*=1.-.25*uWet; o=vec4(c*vLi*vF.a+vF.rgb,1.); }`;
early.push(() => Object.values(LOOK).flatMap((k) => { const m = makeMat(k); return [m, m.userData.depth]; }));
export function makeMat(o) { // {a,n, fa,fn, inst, skin, defines:{}, side}
  const d = { OUTL: '(false)', ...(o.defines || {}) }; if (o.inst) d.INST = 1; if (o.skin) d.SKIN = 1; const u = { uA: { value: o.a }, uB: { value: o.n }, uFA: { value: o.fa || null }, uFB: { value: o.fn || null }, uGlow: { value: o.glow || new THREE.Vector3(1, 0.62, 0.28) }, uObjA: { value: new THREE.Vector4(0, 0, 0, 1) }, uObjQ: { value: new THREE.Vector4(0, 0, 0, 1) }, uRow: { value: 0 }, uShells: { value: 10 }, uBones: shared.uBones, uVmProj: shared.uVmProj, uPal: shared.uPal, uDye: shared.uDye, uKA: shared.uKA, uKB: shared.uKB };
  const vs = HEAD + VS.replace('uniform float uTime; uniform vec3 uWind,uCam;', 'uniform float uTime; uniform vec3 uWind,uCam;'), side = o.side ?? THREE.FrontSide, lite = LITE && !d.BAKE; const m = new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, vertexShader: lite ? VS_L : vs, fragmentShader: lite ? (d.TREE || d.REED ? LEAF_L : FS_L) : HEAD + WORLD + LIGHT + AUTUMN + FS, uniforms: lit(u), defines: d, side, ...(o.ghost ? { transparent: true, depthWrite: false } : {}) });
  const depth = o.noDepth ? null : new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, vertexShader: vs, fragmentShader: HEAD + DFS, uniforms: { ...u, uTime: U.uTime, uWind: U.uWind, uCam: U.uCam }, defines: d, side: o.shadowSide ?? THREE.DoubleSide, colorWrite: false }); for (const x of [m, depth]) if (x) x.defaultAttributeValues = { color: [0, 0, 0, 0], layer: [0], uv: [0, 0] }; m.userData.depth = depth; return m;
}
void GROUND; void HM;
