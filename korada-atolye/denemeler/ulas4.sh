#!/bin/bash
# ulas4.sh <page> <log> <place…> : each place by itself, at most 85 s each
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; P=$1; L=$2; shift 2; : > $L; for n in "$@"; do { echo "window.PLACES=['$n']; window.MAXT=85000; window.RAD=48;"; cat in/ulas3.js; } | nice -n 15 bash do.sh $P ulas3 120 | grep -v "^(" | cut -c1-3000 >> $L; done; echo done >> $L
