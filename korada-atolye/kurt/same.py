# looks for other uploads of the same mesh: same.py (all search hits whatever the licence, compared by face counts)
import json,urllib.request,urllib.parse,time,sys
UA={'User-Agent':'model-search/1.0'}
def g(u):
    for k in range(3):
        try: return json.loads(urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=30).read())
        except Exception as e: err=str(e); time.sleep(1.5)
    return {'err':err}
H={}
for q in sys.argv[1:]:
    u='https://api.sketchfab.com/v3/search?type=models&count=24&q='+urllib.parse.quote(q); n=0
    while u and n<12:
        d=g(u); n+=1
        for m in d.get('results',[]): H[m['uid']]=dict(name=m['name'],user=m['user']['username'],face=m.get('faceCount'),vert=m.get('vertexCount'),lic=(m.get('license') or {}).get('label') if isinstance(m.get('license'),dict) else m.get('license'),date=(m.get('publishedAt') or '')[:10],anim=m.get('animationCount'))
        u=d.get('next')
json.dump(H,open('same.json','w')); print(len(H))
W={'e96c':(11646,5950),'9e7a':(10156,None),'c6ba':(3880,2327),'6e3e':(10978,None),'1de9':(30484,None)}
for u,m in H.items():
    f=m['face'] or 0
    for k,(a,b) in W.items():
        if a and (abs(f-a)<=max(40,a*.004) or abs(f*2-a)<=40 or (b and m['vert'] and abs(m['vert']-b)<=20)): print(k,u,m)
