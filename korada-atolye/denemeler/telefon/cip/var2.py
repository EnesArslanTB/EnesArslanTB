# what a usual point of the picture really costs: branches that are not taken there are cut out
D='/tmp/claude-0/s/501060920150/scratchpad/mali/'; import sys
src=sys.argv[1]; dst=sys.argv[2]
f=open(D+src+'/yer.fs').read(); v=open(D+src+'/yer.vs').read()
def off(t,l):
    for c in l:
        assert c in t, c
        t=t.replace(c,'if(false)')
    return t
land=off(f,['if(h<5.||m2.b>.5||m2.a<.95)','if(rk<6.)','if(h>120.)','if(uWet>.3)','if(uWet>.01||uAshOn>.01)','if(P.y<uLk.z&&uFogB.w<.5)','if(uNL>0||uSpC.w>0.)c+=lamps(P,N); c*=al;'.split(')c+=')[0]+')','if(l==4)','if(l==10)','if(ru<.62||sp>.25)'])
land=land.replace('else if(l==6){','else if(false){')
out={'cim1':land.replace('if(wb>.05)','if(false)'),'cim2':land}
yol=off(f,['if(h<5.||m2.b>.5||m2.a<.95)','if(h>120.)','if(uWet>.3)','if(uWet>.01||uAshOn>.01)','if(P.y<uLk.z&&uFogB.w<.5)','if(uNL>0||uSpC.w>0.)','if(l==4)','if(l==10)','if(ru<.62||sp>.25)']).replace('else if(l==6){','else if(false){')
out['yol']=yol.replace('if(wb>.05)','if(false)')
s=open(D+src+'/son.fs').read(); sv=open(D+src+'/son.vs').read()
s=off(s,['if(uUnder>.01)','if(uBlur>.01)','if(uHurt>.005)','if(uCold>.005)','if(uDim>.005)','if(uDark>.01)','if(abs(uGam-1.)>.004)'])
if 'if(abs(uSat-1.)>.004)' in s: s=s.replace('if(abs(uSat-1.)>.004)','if(false)')
i=s.index(' else { vec2 d=vec2('); j=s.index('/* steps along'); s2=s[:i]+s[j:]
for k,t in out.items(): open(D+dst+'/'+k+'.fs','w').write(t); open(D+dst+'/'+k+'.vs','w').write(v)
open(D+dst+'/son1.fs','w').write(s2); open(D+dst+'/son1.vs','w').write(sv)
