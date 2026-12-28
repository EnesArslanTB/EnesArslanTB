#!/bin/sh
cd /tmp/claude-0/s/501060920150/scratchpad/dom/T && dotnet build -c Release -v q --nologo 2>&1 | grep -E "error|warn" | sort -u | head -20
