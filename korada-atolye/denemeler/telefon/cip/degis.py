# degis.py <source folder> <new folder> : the ground program of a dump with the present text of hafif.js put in, and its usual points (var2.py)
import sys,os,shutil,subprocess
D='/tmp/claude-0/s/501060920150/scratchpad/mali/'; a,b=sys.argv[1:3]; os.makedirs(D+b,exist_ok=True)
js=open('/home/user/EnesArslanTB/korada/js/gfx/hafif.js').read(); i=js.index('export const GROUND_FS = /* glsl */`')+len('export const GROUND_FS = /* glsl */`'); new=js[i:js.index('`;',i)]
f=open(D+a+'/yer.fs').read(); k=f.index(new[:50]); f=f[:k]+new+'\n' if f[k:].rstrip().endswith('}') else None
assert f; open(D+b+'/yer.fs','w').write(f); shutil.copy(D+a+'/yer.vs',D+b+'/yer.vs'); shutil.copy(D+a+'/son.fs',D+b+'/son.fs'); shutil.copy(D+a+'/son.vs',D+b+'/son.vs')
os.makedirs(D+b+'_v',exist_ok=True); print(subprocess.run(['python3','-I',D+'var2.py',b,b+'_v'],capture_output=True,text=True))
