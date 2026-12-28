# contact sheet of models already in meta.json: sheet.py out.jpg uid ...
import sys,json,io,urllib.request,concurrent.futures as cf
from PIL import Image, ImageDraw
D='/tmp/claude-0/s/501060920150/scratchpad/free/sf/'; UA={'User-Agent':'model-search/1.0'}; M=json.load(open(D+'meta.json')); ids=[u for u in sys.argv[2:] if u in M and not M[u].get('gone')]; W,H=256,190; N=6
def th(u):
    try: return u,Image.open(io.BytesIO(urllib.request.urlopen(urllib.request.Request(M[u]['th'],headers=UA),timeout=30).read())).convert('RGB').resize((W-4,142))
    except Exception: return u,None
sh=Image.new('RGB',(W*N,H*((len(ids)+N-1)//N)),(30,30,34)); d=ImageDraw.Draw(sh)
with cf.ThreadPoolExecutor(8) as ex:
    for i,(u,im) in enumerate(ex.map(th,ids)):
        x,y=(i%N)*W,(i//N)*H; m=M[u]
        if im: sh.paste(im,(x+2,y+2))
        d.text((x+4,y+146),f"{u[:8]} {m['name'][:30]}".encode('ascii','replace').decode(),fill=(255,240,120)); d.text((x+4,y+160),f"{m['user'][:20]} {m['lic']} f{m['faces']} a{m['anim']} L{m['like']}".encode('ascii','replace').decode(),fill=(190,210,230))
sh.save(sys.argv[1],quality=88); print(len(ids))
