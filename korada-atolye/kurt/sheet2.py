# contact sheets of search hits: sheet2.py outprefix
import sys,json,io,re,urllib.request,concurrent.futures as cf
from PIL import Image, ImageDraw
D='/tmp/claude-0/s/501060920150/scratchpad/free/sf/'; UA={'User-Agent':'model-search/1.0'}; A=json.load(open(D+'ask.json')); BAD=re.compile(r'mask|roxanne|fnaf|sonic|minecraft|anthro|furry|avatar|vrc|gravestone|headbase|skull|logo|voxel|gromit|snoopy|pug|sword|weapon|helmet|amulet|robot|pendant|hotdog|hot dog|dogecoin|tag|house|toy|bone|chihua|dachs|corgi|bulldog|poodle|beagle|dalmat|watch dogs|statue|sculpt|print|base from',re.I); ids=[u for u in open(D+'new.txt').read().split() if not BAD.search(A[u]['name'])]; W,H=192,140; N=8; K=56
def th(u):
    try: return u,Image.open(io.BytesIO(urllib.request.urlopen(urllib.request.Request(A[u]['th'],headers=UA),timeout=30).read())).convert('RGB').resize((W-4,106))
    except Exception: return u,None
print(len(ids))
for s in range(0,len(ids),K):
    I=ids[s:s+K]; sh=Image.new('RGB',(W*N,H*((len(I)+N-1)//N)),(30,30,34)); d=ImageDraw.Draw(sh)
    with cf.ThreadPoolExecutor(8) as ex:
        for i,(u,im) in enumerate(ex.map(th,I)):
            x,y=(i%N)*W,(i//N)*H; m=A[u]
            if im: sh.paste(im,(x+2,y+2))
            d.text((x+3,y+109),f"{u[:8]} {m['name'][:21]}".encode('ascii','replace').decode(),fill=(255,240,120)); d.text((x+3,y+121),f"{m['user'][:12]} {m['lic']} f{(m['faces'] or 0)//1000}k a{m['anim']} L{m['like']}".encode('ascii','replace').decode(),fill=(190,210,230))
    sh.save(f'{sys.argv[1]}{s//K}.jpg',quality=86)
