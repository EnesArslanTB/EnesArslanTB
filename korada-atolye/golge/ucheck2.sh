#!/bin/bash
# compiles the Unity side as the user's editor does, both assemblies
K=/home/user/EnesArslanTB/korada-unity/Assets/Korada; G=/tmp/claude-0/s/501060920150/scratchpad/gpu
timeout 100 $G/../port/ucheck.sh $G/u.dll $K/Core/*.cs $K/Engine/Data/Json.cs $K/Engine/Three.cs $K/Engine/Renderer.cs $K/Engine/Unity/*.cs 2>&1 | grep -v "/Core/"
EXTRA="-r:$G/u.dll" timeout 100 $G/../port/ucheck.sh $G/e.dll $K/Engine/Unity/Editor/ShaderHook.cs
