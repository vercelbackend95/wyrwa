# Makes frost_body.npz, the human figure under the ice sorceress:   python frost_body.py <folder "data" of the package anny>          (pip download --no-deps anny, then unzip the wheel)
# Base mesh and shape targets: MakeHuman / MPFB2 and the "Face Units" pack by Mika Suominen, all CC0 1.0 (free for any use, no credit needed). Her features are the numbers in FT.
import sys, os
DATA = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else 'data')
import numpy as np, gzip, os, json
D=DATA+'/mpfb2/'
V0=[];FACES=[];GR=[];g=None
for l in open(D+'3dobjs/base.obj'):
    p=l.split()
    if not p: continue
    if p[0]=='v': V0.append([float(x) for x in p[1:4]])
    elif p[0]=='g': g=p[1]
    elif p[0]=='f': FACES.append([int(x.split('/')[0])-1 for x in p[1:]]);GR.append(g)
V0=np.array(V0);GR=np.array(GR)
def tgt(n):
    f=D+'targets/'+n+'.target.gz'
    if not os.path.exists(f): f=DATA+'/faceunits01/targets/faceunits/'+n+'.target'; op=open
    else: op=gzip.open
    I=[];X=[]
    for l in op(f,'rt'):
        if l[0] in '#"\n': continue
        p=l.split()
        if len(p)<4: continue
        I.append(int(p[0]));X.append([float(x) for x in p[1:4]])
    if not I: print("EMPTY",n,os.path.getsize(f))
    return np.array(I,int),np.array(X).reshape(-1,3)
def build(T):
    V=V0.copy()
    for n,w in T.items():
        for m in ([n.replace('*','l'),n.replace('*','r')] if '*' in n else [n]):
            i,x=tgt(m);V[i]+=x*w
    return V
def tozup(V): return np.stack([V[:,2],V[:,0],V[:,1]],1)*.1   # MH: y up, z front, x to her left -> x front, y left, z up, metres
T={'macrodetails/caucasian-female-young':1,'macrodetails/proportions/female-young-averagemuscle-averageweight-idealproportions':1}
B={'macrodetails/universal-female-young-averagemuscle-minweight':.35}
FT={'head/head-oval':.45,'head/head-diamond':.35,'cheek/*-cheek-bones-incr':.75,'cheek/*-cheek-volume-decr':.6,'cheek/*-cheek-inner-decr':.35,'chin/chin-width-decr':.35,'chin/chin-triangle':.35,'chin/chin-prominent-incr':.25,'chin/chin-height-decr':.10,
'eyes/*-eye-scale-incr':1.05,'eyes/*-eye-corner2-up':.75,'eyes/*-eye-corner1-down':.25,'eyes/*-eye-height2-incr':.05,'eyes/*-eye-eyefold-up':.25,
'nose/nose-scale-horiz-decr':.55,'nose/nose-width3-decr':.45,'nose/nose-width2-decr':.35,'nose/nose-point-width-decr':.4,'nose/nose-hump-decr':.15,'nose/nose-volume-decr':.25,'nose/nose-scale-vert-decr':.12,'nose/nose-scale-depth-decr':.15,
'mouth/mouth-upperlip-volume-incr':.35,'mouth/mouth-lowerlip-volume-incr':.4,'mouth/mouth-upperlip-height-incr':.35,'mouth/mouth-lowerlip-height-incr':.25,'mouth/mouth-cupidsbow-incr':.5,'mouth/mouth-angles-up':.12,'mouth/mouth-trans-up':.10,
'eyebrows/eyebrows-angle-up':1.0,'eyebrows/eyebrows-trans-down':.25,'neck/neck-scale-horiz-decr':.35,'neck/neck-scale-depth-decr':.25,
'browDownLeft':.2,'browDownRight':.2,'browOuterUpLeft':.35,'browOuterUpRight':.35,'eyeSquintLeft':.3,'eyeSquintRight':.3,'mouthSmileRight':.10}
def go(over={}):
    V=tozup(build({**T,**B,**FT,**over}))
    b=[FACES[i] for i in np.where(GR=='body')[0]];u=np.unique(np.concatenate(b));re=np.full(len(V),-1);re[u]=np.arange(len(u))
    ev=[np.unique(np.concatenate([FACES[i] for i in np.where(GR==f'helper-{s}-eye')[0]])) for s in 'rl'];J={g[6:]:V[np.unique(np.concatenate([FACES[k] for k in np.where(GR==g)[0]]))].mean(0) for g in np.unique(GR) if g.startswith('joint-r') or g in('joint-neck','joint-head','joint-pelvis','joint-spine-4','joint-mouth')}
    eyes=np.array([[*((V[e].min(0)+V[e].max(0))/2),(V[e].max(0)-V[e].min(0)).max()/2] for e in ev])
    np.savez_compressed(os.path.join(os.path.dirname(os.path.abspath(__file__)),'frost_body.npz'),V=V[u].astype(np.float32),Q=re[np.array([f if len(f)==4 else f+[f[2]] for f in b])].astype(np.int32),eyes=eyes.astype(np.float32),jn=np.array(list(J)),jp=np.array(list(J.values())).astype(np.float32));return J,eyes
if __name__=='__main__': 
    J,e=go();print({k:v.round(3).tolist() for k,v in J.items() if 'finger' not in k and 'toe' not in k});print(e)
