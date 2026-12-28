#!/bin/bash
# runs the simulation: run.sh prepare|run ...
cd /tmp/claude-0/s/501060920150/scratchpad/gpu/sim; export DOTNET_GCHeapHardLimit=0x140000000 DOTNET_gcServer=0 DXVK_LOG_LEVEL=none DXVK_LOG_PATH=none DXVK_STATE_CACHE_PATH=/tmp/claude-0/s/501060920150/scratchpad/gpu/sim/cache VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json LD_LIBRARY_PATH=/tmp/claude-0/s/501060920150/scratchpad/gpu/d3d/lib
exec timeout ${T:-110} dotnet bin/sim.dll "$@"
