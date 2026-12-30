#!/bin/bash
# hair again -> into the test game folder yk/oyun ; $1 = "doku" when the picture has changed too
S=/tmp/claude-0/s/501060920150/scratchpad; PY=$S/bl/bin/python; cd $S/yk; rm -f sac.tamam
for l in 0 1 2; do $PY sacbak.py kur $l > ls$l.txt 2>&1 & done; [ "$1" = doku ] && { $PY sacbak.py doku > ls3.txt 2>&1 & }; wait
$PY sacdeg.py > lsd.txt 2>&1 || { echo bozuk > sac.tamam; tail -n 5 lsd.txt; exit 1; }
$PY - > lsp.txt 2>&1 <<'E2'
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); sys.argv=['x','hero']
from kadin_paket import *
small.OUT='/tmp/claude-0/s/501060920150/scratchpad/yk/oyun/tex/'; a=small.im(O+'char/hero2_a.png'); n=small.im(O+'char/hero2_n.png'); small.save(('hero_a2','hero_n2'),a,small.M(n),80,50,40)
E2
cd $S/pipe && OLD=$S/yk/paket/data/ OUT=$S/yk/paket/son/ node repack.mjs hero > $S/yk/lsr.txt 2>&1 && cp $S/yk/paket/son/hero.png $S/yk/oyun/data/hero.png; cat $S/yk/ls0.txt $S/yk/lsd.txt $S/yk/lsp.txt $S/yk/lsr.txt | grep -v "^Info\|^$" | tail -n 14; echo tamam > $S/yk/sac.tamam
