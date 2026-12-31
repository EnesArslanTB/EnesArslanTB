#!/bin/bash
# cift.sh : the looks of yerbul1.js on both pages at the same time (c: the present code, c2: the game of before), answers into yk/uzak/yeni.json and eski.json
S=/tmp/claude-0/s/501060920150/scratchpad
O=$S/yk/uzak
cd $S/stu
echo "window.YT=null;window.YN=null;window.YH=null;window.YO='$O/yeni.json';" > in/_yb_c.js
cat in/yerbul1.js >> in/_yb_c.js
echo "window.YT=null;window.YN=null;window.YH=null;window.YO='$O/eski.json';" > in/_yb_c2.js
cat in/yerbul1.js >> in/_yb_c2.js
timeout 100 bash do.sh c yb 90 < in/_yb_c.js &
timeout 100 bash do.sh c2 yb 90 < in/_yb_c2.js &
wait
