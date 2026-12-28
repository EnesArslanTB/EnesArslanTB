#!/bin/bash
# re.sh dir "params" : closes the open page of that name and opens it again with the present code
cd /tmp/claude-0/s/501060920150/scratchpad/stu; [ -d $1 ] && { echo STOP > $1/zz.js; sleep 1; rm -rf $1; }; mkdir $1; (setsid nohup node stu.mjs "$2" ${3:-1280} ${4:-720} $1 > $1.log 2>&1 &); for i in $(seq 1 90); do grep -q ready $1/log.txt 2>/dev/null && break; sleep 0.5; done; cat $1/log.txt $1.log
