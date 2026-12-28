# free models by search word; keeps those the open archive holds: ask.py pages "query" ...
import sys,json,time,urllib.request,urllib.parse,concurrent.futures as cf,os
D='/tmp/claude-0/s/501060920150/scratchpad/free/sf/'; UA={'User-Agent':'model-search/1.0'}; P=json.load(open('/tmp/claude-0/s/501060920150/scratchpad/sf/oja/paths.json')); F=D+'ask.json'; A=json.load(open(F)) if os.path.exists(F) else {}
def get(u):
    for t in range(4):
        try: return json.loads(urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=30).read())
        except Exception as e: time.sleep(2+3*t)
    return None
def job(a):
    q,lic,sb,an=a; r=[]; u='https://api.sketchfab.com/v3/search?'+urllib.parse.urlencode({k:v for k,v in {'type':'models','downloadable':'true','license':lic,'q':q,'count':24,'sort_by':sb,'animated':an}.items() if v})
    for p in range(int(sys.argv[1])):
        d=get(u)
        if not d: break
        for m in d['results']: r.append(dict(uid=m['uid'],name=m['name'],user=m['user'].get('displayName') or m['user']['username'],lic=lic,faces=m.get('faceCount'),anim=m.get('animationCount'),like=m.get('likeCount'),inn=m['uid'] in P,date=(m.get('publishedAt') or '')[:10],q=q,th=sorted(m['thumbnails']['images'],key=lambda i:abs(i['width']-256))[0]['url'],url=m['viewerUrl']))
        u=d.get('next')
        if not u: break
    return a,r
J=[(q,l,s,an) for q in sys.argv[2:] for l in('cc0','by') for s in('-likeCount','') for an in('','true')]
with cf.ThreadPoolExecutor(4) as ex:
    for a,r in ex.map(job,J):
        for m in r: A.setdefault(m['uid'],m)
json.dump(A,open(F,'w')); print(len(A),'known, in archive',sum(m['inn'] for m in A.values()))
