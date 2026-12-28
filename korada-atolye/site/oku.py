import sys,re,html
s=open(sys.argv[1],encoding='utf-8',errors='replace').read(); m=re.search(r'<article.*?</article>|<main.*?</main>',s,re.S); s=m.group(0) if m else s
s=re.sub(r'<(script|style|nav|svg).*?</\1>',' ',s,flags=re.S); s=re.sub(r'<(li|p|h\d|tr|div|br)[^>]*>','\n',s); s=re.sub(r'<[^>]+>','',s); s=html.unescape(s); s=re.sub(r'[ \t]+',' ',s); s=re.sub(r'\n\s*\n+','\n',s); print(s[:int(sys.argv[2])])
