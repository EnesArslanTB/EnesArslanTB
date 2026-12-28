#!/bin/sh
# ucheck.sh out.dll file.cs... : compiles files the way the user's Unity (6000.7.1f1) does; prints errors and warnings only. No output means it is fine.
S=/tmp/claude-0/s/501060920150/scratchpad/un; D=$S/u63/Editor/Data; E=$S/u67/Editor/Data; O=$1; shift
R=""; for f in $E/NetStandard/ref/*/netstandard.dll $E/NetStandard/ref/*/*.dll; do case "$f" in */netstandard.dll) R="$R -r:$f";; esac; done
for f in $E/Managed/UnityEngine/*.dll; do R="$R -r:$f"; done
exec $D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -noconfig -nostdlib+ -target:library -langversion:9.0 -warn:4 -nowarn:0162,0168,0219,0649,0169,0414 -define:UNITY_EDITOR\;UNITY_EDITOR_WIN\;UNITY_6000_7_OR_NEWER\;UNITY_STANDALONE_WIN -optimize+ $R $EXTRA -out:$O "$@"
