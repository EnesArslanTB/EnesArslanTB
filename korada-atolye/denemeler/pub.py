# pub.py init <commit> | diff | done : which files of the game differ from the live version of the artifact
import sys,os,json,hashlib,subprocess
R='/home/user/EnesArslanTB/'; G=R+'korada/'; F='/tmp/claude-0/s/501060920150/scratchpad/live_sha.json'; h=lambda b: hashlib.sha256(b).hexdigest()
def local(): return {os.path.relpath(os.path.join(d,f),G):h(open(os.path.join(d,f),'rb').read()) for d,_,fs in os.walk(G) for f in fs if not f.endswith('.md')}
c=sys.argv[1]
if c=='init':
    n=subprocess.run(['git','-C',R,'ls-tree','-r','--name-only',sys.argv[2],'korada/'],capture_output=True,text=True).stdout.split('\n'); m={x[7:]:h(subprocess.run(['git','-C',R,'show',f'{sys.argv[2]}:{x}'],capture_output=True).stdout) for x in n if x and not x.endswith('.md')}; json.dump(m,open(F,'w')); print(len(m),m['js/main.js'],m['tex/t_n0.webp'])
elif c=='done': json.dump(local(),open(F,'w')); print('stored')
else:
    a=json.load(open(F)); b=local(); ch=sorted(k for k in b if a.get(k)!=b[k]); rm=sorted(k for k in a if k not in b); print(json.dumps([{'as':k,'path':G+k} for k in ch])); print('remove',json.dumps(rm)); print(sum(os.path.getsize(G+k) for k in ch)//1024,'KB in',len(ch),'files; total',sum(os.path.getsize(G+k) for k in b)//1024,'KB',len(b),'files')
