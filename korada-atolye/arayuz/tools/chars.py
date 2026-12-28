import glob,collections,re,json,html
c=collections.Counter(); w={}
for f in glob.glob('/home/user/EnesArslanTB/korada/js/**/*.js',recursive=True)+['/home/user/EnesArslanTB/korada/index.html']:
    s=open(f,encoding='utf8').read()
    for m,ch in enumerate(s):
        if ord(ch)>126: c[ch]+=1; w.setdefault(ch,set()).add(f.split('/js/')[-1])
for ch,n in c.most_common(): print(repr(ch),hex(ord(ch)),n,sorted(w[ch])[:4])
u=collections.Counter()
for f in glob.glob('snap/*.json'):
    h=json.load(open(f))['html']; t=html.unescape(re.sub(r'<[^>]+>',' ',h))
    for ch in t:
        if ord(ch)>126 or ord(ch)<32: u[ch]+=1
print('SNAPS',''.join(sorted(u)))
