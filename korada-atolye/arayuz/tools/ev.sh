#!/bin/sh
# ev.sh 'js' : run in the page
curl -s -m 100 --data-binary "$1" http://127.0.0.1:7801/eval
