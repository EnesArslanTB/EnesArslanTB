#!/bin/bash
# everything of the new castaway again, from the draped cloth to the packed arrays
S=/tmp/claude-0/s/501060920150/scratchpad; PY=$S/bl/bin/python; cd $S/yk; rm -f hepsi.tamam
for l in 0 1 2; do $PY sacbak.py kur $l > ls$l.txt 2>&1 & done; $PY sacbak.py doku > ls3.txt 2>&1 & wait
$PY $S/pipe/kadin_beden.py v > log_parca.txt 2>&1 || { echo parca bozuk > hepsi.tamam; exit 1; }
$PY $S/pipe/kadin_kumasboya.py 0 > lb0.txt 2>&1 & $PY $S/pipe/kadin_kumasboya.py 1 > lb1.txt 2>&1 & wait
$PY -c "
import sys; sys.path.insert(0,'$S/pipe'); from kadin_boya import *; lashes()" > lb2.txt 2>&1
$PY $S/pipe/kadin_son.py > lson.txt 2>&1 && echo tamam > hepsi.tamam || echo son bozuk > hepsi.tamam
