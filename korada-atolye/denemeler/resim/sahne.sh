#!/bin/bash
# sahne.sh <page> scene… : runs the store picture scenes one after the other
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; p=$1; shift; for f in "$@"; do echo "== $f"; timeout 400 bash do.sh $p $f 390 < in/itch/$f.js | cut -c1-900; done
