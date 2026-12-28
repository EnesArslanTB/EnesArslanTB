#!/bin/bash
# alle.sh <game folder> <log name> "tests of pair 1" "tests of pair 2" ... : every group on a fresh pair of pages, one after the other, short summary at the end. test:part:part gives parts to a test
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; export ROOT=$1; L=$S/regr/log/$2; mkdir -p $L; rm -f $L/*.txt; shift 2
for g in "$@"; do timeout 100 ./zwei.sh > $L/zwei.txt 2>&1; for t in $g; do n=${t%%:*}; p=""; [ "$n" != "$t" ] && p="${t#*:}"; if [ $n = c1 ]; then [ -d c ] && echo STOP > c/zz.js; sleep 0.5; [ -f c/pid ] && kill $(cat c/pid) 2>/dev/null; ./re.sh c "online=1&sunucu=ws://127.0.0.1:8787&q=low&tex=0.25&res=0.5&dil=tr" 960 540 > /dev/null; fi; timeout 170 node in/net/$n.mjs ${p//:/ } > $L/$t.txt 2>&1; echo "exit $?" >> $L/$t.txt; [ $n = c1 ] && echo STOP > c/zz.js; done; done
for g in "$@"; do for t in $g; do echo "== $t: $(grep -c '^ok' $L/$t.txt) ok, $(tail -1 $L/$t.txt)"; grep '^BAD' $L/$t.txt | cut -c1-700; done; done
