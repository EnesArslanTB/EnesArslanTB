# <program> <letter>: paints the three rows side by side as a draft and puts them under one another
cd /tmp/claude-0/s/501060920150/scratchpad/sandik; B=/tmp/claude-0/s/501060920150/scratchpad/bl/bin/python
for n in ${3:-A B C}; do SS=${SS:-1} OMP_NUM_THREADS=1 timeout 110 $B $1.py $n & done; wait
$B - $2 $(echo ${3:-A B C} | tr -d ' ') <<'PY'
import sys
from PIL import Image
D='/tmp/claude-0/s/501060920150/scratchpad/sandik/'; l=sys.argv[1]; I=[Image.open(D+f'{l}_{n}.jpg') for n in (sys.argv[2] if len(sys.argv)>2 else 'ABC')]; o=Image.new('RGB',(2048,sum(i.height for i in I)+20)); y=0
for i in I: o.paste(i,(0,y)); y+=i.height+10
o.save(D+l+(sys.argv[2] if len(sys.argv)>2 and sys.argv[2]!='ABC' else '')+'.jpg',quality=92)
PY
