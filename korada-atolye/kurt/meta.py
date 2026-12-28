# model data straight from each model's own page data (licence, author, description), kept in meta.json: meta.py group ...   (groups are categories of the open archive) or uid ...
import sys,json,gzip,time,urllib.request,concurrent.futures as cf,os
D='/tmp/claude-0/s/501060920150/scratchpad/free/sf/'; UA={'User-Agent':'model-search/1.0'}; L=json.load(gzip.open(D+'lvis-annotations.json.gz')); M=json.load(open(D+'meta.json')) if os.path.exists(D+'meta.json') else {}
ids=[]
for a in sys.argv[1:]: ids+=L[a] if a in L else [a]
ids=[i for i in dict.fromkeys(ids) if i not in M or M[i].get('err')]
def one(u):
    for t in range(4):
        try:
            d=json.loads(urllib.request.urlopen(urllib.request.Request('https://api.sketchfab.com/v3/models/'+u,headers=UA),timeout=30).read()); l=d.get('license') or {}
            th=sorted(d['thumbnails']['images'],key=lambda i:abs(i['width']-256))[0]['url'] if d.get('thumbnails',{}).get('images') else ''
            return u,dict(uid=u,name=d['name'],user=d['user'].get('displayName') or d['user']['username'],uname=d['user']['username'],lic=l.get('slug') or l.get('label'),label=l.get('label'),lurl=l.get('url'),faces=d.get('faceCount'),verts=d.get('vertexCount'),anim=d.get('animationCount'),like=d.get('likeCount'),desc=(d.get('description') or '')[:1500],tags=[t['name'] for t in d.get('tags') or []],cats=[c['name'] for c in d.get('categories') or []],th=th,url=d['viewerUrl'],dl=d.get('isDownloadable'),date=(d.get('publishedAt') or '')[:10],arch=d.get('archives'))
        except urllib.error.HTTPError as e:
            if e.code in(404,403,410): return u,dict(uid=u,gone=e.code)
            time.sleep(4*(t+1))
        except Exception as e: time.sleep(2*(t+1)); err=str(e)
    return u,dict(uid=u,err=1)
n=0; t0=time.time()
with cf.ThreadPoolExecutor(4) as ex:
    for u,m in ex.map(one,ids):
        M[u]=m; n+=1
        if time.time()-t0>105: break
json.dump(M,open(D+'meta.json','w')); print('asked',n,'of',len(ids),'errors',sum(1 for i in ids if M.get(i,{}).get('err')),'gone',sum(1 for i in ids if M.get(i,{}).get('gone')))
