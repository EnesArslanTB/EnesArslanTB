#!/bin/bash
# everything of the hero (mesh, clips, three sheets) -> the test game folder yk/oyun
S=/tmp/claude-0/s/501060920150/scratchpad; PY=$S/bl/bin/python; cd $S/yk; rm -f paket.tamam
$PY - > lsp.txt 2>&1 <<'E2'
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); sys.argv=['x','hero']
from kadin_paket import *
small.OUT='/tmp/claude-0/s/501060920150/scratchpad/yk/oyun/tex/'
for l in range(3): a=small.im(O+f'char/hero{l}_a.png'); n=small.im(O+f'char/hero{l}_n.png'); small.save((f'hero_a{l}',f'hero_n{l}'),a if l==2 else a[...,:3],small.M(n),80,50,40)
E2
cd $S/pipe && OLD=$S/yk/paket/data/ OUT=$S/yk/paket/son/ node repack.mjs hero > $S/yk/lsr.txt 2>&1 && cp $S/yk/paket/son/hero.png $S/yk/oyun/data/hero.png; tail -n 2 $S/yk/lsr.txt; echo tamam > $S/yk/paket.tamam
