#!/bin/bash
# only the strands of level $1 and the drawing of them
cd /tmp/claude-0/s/501060920150/scratchpad/yk; export OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1; timeout 110 ../bl/bin/python sacbak.py kur ${1:-0} > ls${1:-0}.txt 2>&1; tail -n 2 ls${1:-0}.txt; timeout 60 python3 sacciz.py ${1:-0}
