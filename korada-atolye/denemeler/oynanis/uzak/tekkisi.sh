#!/bin/bash
# tekkisi.sh <page> <result folder>: jumping, chests, the earlier complaint places and the body tests on one page; the answers go into the folder, to be compared between two games
S=/tmp/claude-0/s/501060920150/scratchpad
cd $S/stu
p=$1
o=$2
mkdir -p $o
for l in lib lib2 lib4; do bash do.sh $p $l 40 < in/itch/$l.js > /dev/null; done
for z in zip2 zip3 zip4; do cat in/_on.js in/_n2.js in/zip1.js in/$z.js | bash do.sh $p $z 80 > $o/$z.txt; done
cat in/_on.js in/otur2.js | bash do.sh $p otur2 80 > $o/otur2.txt
for z in z1 z2 z4; do bash do.sh $p $z 60 < in/$z.js > $o/$z.txt; done
for q in "govde1 5" "govde1 1234" "govde1 98765" "govde2 11" "govde2 4242"; do set -- $q; { echo "window.SD = $2;"; cat in/$1.js; } | bash do.sh $p $1 90 > $o/$1-$2.txt; done
for q in 31 77; do { echo "window.SD = $q; window.AIR = 1;"; cat in/govde3.js; } | bash do.sh $p govde3 90 > $o/govde3-$q.txt; done
echo "$p bitti"
