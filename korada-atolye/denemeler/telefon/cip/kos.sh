#!/bin/bash
# kos.sh <mali|adreno> <gpu id> <folder of shaders> [name part] : builds the shaders with the driver of that phone chip (no hardware needed)
# mali ids: 7212 = G52, 9091 = G57 (Valhall), a867 = G610 ; adreno ids: 618, 630, 660, 740
M=/tmp/claude-0/s/501060920150/scratchpad/mali; R=$M/root; L=/usr/lib/aarch64-linux-gnu
if [ "$1" = mali ]; then SHIM=libpanfrost_noop_drm_shim.so; E="-E PAN_GPU_ID=$2 -E PAN_MESA_DEBUG=precompile -E BIFROST_MESA_DEBUG=shaderdb"; else SHIM=libfreedreno_noop_drm_shim.so; E="-E FD_GPU_ID=$2 -E FD_MESA_DEBUG=shaderdb -E IR3_SHADER_DEBUG=nocache"; fi
timeout ${ZAMAN:-100} qemu-aarch64-static -L $R -E LD_PRELOAD=$L/$SHIM -E LD_LIBRARY_PATH=$L -E LIBGL_DRIVERS_PATH=$L/dri -E __EGL_VENDOR_LIBRARY_DIRS=$R/usr/share/glvnd/egl_vendor.d -E MESA_SHADER_CACHE_DISABLE=true -E XDG_RUNTIME_DIR=/tmp $E $M/dene "$3" $4
