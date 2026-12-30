# region bit of every hero vertex on all three levels of detail: stored with the model
import numpy as np
S='/tmp/claude-0/s/501060920150/scratchpad/'; d=np.load(S+'out/char/hero.npz'); r={f'r{l}':d[f'rg{l}'].astype(np.uint8) for l in range(3)}; np.savez(S+'out/wear/region.npz',**r); print({k:np.unique(v,return_counts=True) for k,v in r.items()})
