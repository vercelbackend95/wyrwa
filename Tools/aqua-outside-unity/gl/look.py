import sys,subprocess,time
A=sys.argv; J={'day':1,'cave':1,'face':1,'front':1}
if len(A)>2 and A[2] not in J:
    pass
which=A[2].split(',') if len(A)>2 else list(J)
if len(which)>1:
    ps=[subprocess.Popen([sys.executable,A[0],A[1],w]) for w in which]; [p.wait() for p in ps]
    from PIL import Image
    im=[Image.open(f'/home/user/w/out/v_{w}.png') for w in which]; W=Image.new('RGB',(sum(i.width for i in im),max(i.height for i in im))); x=0
    for i in im: W.paste(i,(x,0)); x+=i.width
    W.save('/home/user/w/out/all.png'); sys.exit()
import view,pose
w=which[0]; H=int(A[3]) if len(A)>3 else 720; r=view.Rig(int(H*.72),H,2)
if w=='day': i=r.shot([pose.stand().mesh(40)],(.0,1.15,-7.6),(.0,1.13,0),fov=18.5)
if w=='cave': i=r.shot([pose.stand(True).mesh(40)],(.12,1.15,-7.6),(.12,1.13,0),fov=18.5,sky=0,lamps=view.TUN,team=1,aqua={'_Surge':[1.]},t=11.3)
if w=='face': i=r.shot([pose.stand().mesh(40)],(.03,1.62,-5),(-.03,1.62,0),fov=11.5)
if w=='front': i=r.shot([pose.stand().mesh(80)],(.05,1.5,-5),(.02,1.42,0),fov=13)
i.save(f'/home/user/w/out/v_{w}.png')
