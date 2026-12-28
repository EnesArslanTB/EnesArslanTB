#!/bin/bash
# do.sh dir name [wait s] : runs the script from stdin in the open page and prints its answer
d=/tmp/claude-0/s/501060920150/scratchpad/stu/$1; rm -f $d/$2.txt; n=$2_$RANDOM; cat > $d/.$n && mv $d/.$n $d/$n.js; for i in $(seq 1 $(( ${3:-50} * 4 ))); do [ -f $d/$n.txt ] && { cat $d/$n.txt; exit 0; }; sleep .25; done; echo "not finished yet: $d/$n.txt"
