# Makes agent_body.npz, the head under the Agent's helmet:   python agent_body.py <folder "data" of the package anny>          (pip download --no-deps anny, then unzip the wheel)
# The same way and the same CC0 sources as frost_body.py; his features are the numbers here. Only head and neck are kept.
import os
import numpy as np, frost_body as B
B.T = {'macrodetails/caucasian-male-young': 1, 'macrodetails/universal-male-young-maxmuscle-averageweight': 1}
B.B = {}
B.FT = {'head/head-square': .35, 'cheek/*-cheek-bones-incr': .7, 'cheek/*-cheek-volume-decr': .5, 'chin/chin-width-incr': .3, 'chin/chin-prominent-incr': .4, 'eyes/*-eye-scale-incr': .35, 'eyes/*-eye-height2-decr': .15, 'nose/nose-hump-incr': .35, 'nose/nose-scale-vert-incr': .1,
        'eyebrows/eyebrows-trans-down': .5, 'browDownLeft': .8, 'browDownRight': .8, 'eyeSquintLeft': .45, 'eyeSquintRight': .45}
def save(path, V, Q, eyes, jn, jp):
    k = V[:, 2] > jp[list(jn).index('neck')][2] - .10; q = Q[k[Q].all(1)]; u = np.unique(q); re = np.full(len(V), -1); re[u] = np.arange(len(u))
    real(os.path.join(os.path.dirname(path), 'agent_body.npz'), V=V[u], Q=re[q].astype(np.int32), eyes=eyes, jn=jn, jp=jp)
real = np.savez_compressed; B.np.savez_compressed = save; J, e = B.go(); print({k: v.round(3).tolist() for k, v in J.items() if 'finger' not in k and 'toe' not in k}); print(e)
