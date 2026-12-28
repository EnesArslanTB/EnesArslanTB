#!/bin/sh
# run.sh : writes the game as C# and compiles it; shows the errors with their code
cd /tmp/claude-0/s/501060920150/scratchpad/port; (cd npm; timeout 60 node --stack-size=4000 tr/go.mjs /tmp/claude-0/s/501060920150/scratchpad/port/out/Game 2>&1 | tail -${2:-2} | cut -c1-600); ./comp.sh ${1:-6}; python3 -I errs.py ${3:-2}
