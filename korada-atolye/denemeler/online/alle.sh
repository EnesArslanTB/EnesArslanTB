#!/bin/bash
# alle.sh <game folder> <log name> "tests of pair 1" "tests of pair 2" ... : every group on a fresh pair of pages, one after the other, short summary at the end
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; export ROOT=$1; L=$S/regr/log/$2; mkdir -p $L; rm -f $L/*.txt; shift 2
for g in "$@"; do timeout 100 ./zwei.sh > $L/zwei.txt 2>&1; for t in $g; do timeout 130 node in/net/$t.mjs > $L/$t.txt 2>&1; echo "exit $?" >> $L/$t.txt; done; done
for g in "$@"; do for t in $g; do echo "== $t: $(grep -c '^ok' $L/$t.txt) ok, $(tail -1 $L/$t.txt)"; grep '^BAD' $L/$t.txt | cut -c1-260; done; done
