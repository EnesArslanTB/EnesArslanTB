#!/bin/bash
# clothes and castaway together -> the test game folder yk/oyun
S=/tmp/claude-0/s/501060920150/scratchpad; PY=$S/bl/bin/python; cd $S/yk; rm -f giysi.tamam
cd $S/pipe && $PY kadin_paket.py hero wear > $S/yk/lgp.txt 2>&1 && OLD=$S/yk/paket/data/ OUT=$S/yk/paket/son/ node repack.mjs hero,wear > $S/yk/lgr.txt 2>&1 && cp $S/yk/paket/son/hero.png $S/yk/paket/son/wear.png $S/yk/oyun/data/; tail -n 2 $S/yk/lgr.txt | cut -c1-300; echo tamam > $S/yk/giysi.tamam
