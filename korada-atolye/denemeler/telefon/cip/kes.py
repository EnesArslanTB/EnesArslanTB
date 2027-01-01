# kes.py <folder> : the whole ground program of that folder with one branch at a time cut out -> <folder>_k/kes_<name>
import sys,os,shutil
D='/tmp/claude-0/s/501060920150/scratchpad/mali/'; a=sys.argv[1]; b=a+'_k'; os.makedirs(D+b,exist_ok=True); f=open(D+a+'/yer.fs').read()
C={'kumsal':['if(h<5.||m2.b>.5||m2.a<.95)'],'lav':['if(h>120.)'],'islak':['if(uWet>.3)','if(uWet>.01||uAshOn>.01)'],'sualti':['if(P.y<uLk.z&&uFogB.w<.5)'],'ucurum':['else if(l==6){'],'parlak':['if(ru<.62||sp>.25)'],'yolsuz':['if(rk<6.)'],'lamba':['if(uNL>0||uSpC.w>0.)c+=lamps(P,N);']}
for n,l in C.items():
    t=f
    for c in l:
        if c not in t: print(n,'yok:',c); continue
        t=t.replace(c,'else if(false){' if c.startswith('else') else '' if 'lamps' in c else 'if(false)')
    open(D+b+'/kes_'+n+'.fs','w').write(t); shutil.copy(D+a+'/yer.vs',D+b+'/kes_'+n+'.vs')
