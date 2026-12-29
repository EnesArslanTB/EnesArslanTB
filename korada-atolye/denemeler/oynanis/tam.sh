#!/bin/bash
# the first hour from the beginning on a fresh page: tam.sh <page>; one line per step
cd /tmp/claude-0/s/501060920150/scratchpad/stu; p=$1; ./re.sh $p "q=low&tex=0.25&res=0.4&dil=tr&new=1" 1280 720 | tail -1
for f in ilk0 ilk1 ilk2 ilk3; do echo "== $f"; bash do.sh $p $f 100 < in/$f.js | cut -c1-900; done
echo "== yer"; (echo "K.inv.give('odun', 200);"; cat in/yer0.js) | bash do.sh $p yer0 20; echo "== ilk4"; bash do.sh $p ilk4 100 < in/ilk4.js | cut -c1-900; echo "== cik"; bash do.sh $p cik 30 < in/cik.js; echo "== ilk5"; bash do.sh $p ilk5 100 < in/ilk5.js | cut -c1-1200; echo "== zarar"; echo "return HURT;" | bash do.sh $p zarar 20 | cut -c1-1500
