#!/bin/bash
# only the mesh of the castaway -> the test game folder
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/pipe && $S/bl/bin/python kadin_paket.py hero > $S/yk/lgp.txt 2>&1 && OLD=$S/yk/paket/data/ OUT=$S/yk/paket/son/ node repack.mjs hero > $S/yk/lgr.txt 2>&1 && cp $S/yk/paket/son/hero.png $S/yk/oyun/data/; tail -n 1 $S/yk/lgr.txt | cut -c1-240
