# Grok's three skill signs. usage: python icons_grok.py <output folder>
import sys,numpy as np
from PIL import Image
S=192*4; y,x=np.mgrid[0:S,0:S]; x=(x+.5)/4; y=(y+.5)/4
def save(m,n): Image.fromarray(np.dstack([np.full((S,S,3),255,np.uint8),(m*255).astype(np.uint8)])).resize((192,192),Image.LANCZOS).save(f'{sys.argv[1]}/{n}.png')
def stroke(P,w):  # polyline with varying half width
    d=np.zeros((S,S),bool)
    for (a,b,wa),(c,e,wc) in zip([(*p,q) for p,q in zip(P,w)][:-1],[(*p,q) for p,q in zip(P,w)][1:]):
        ex,ey=c-a,e-b; t=np.clip(((x-a)*ex+(y-b)*ey)/(ex*ex+ey*ey+1e-9),0,1); d|=np.hypot(x-a-ex*t,y-b-ey*t)<wa+(wc-wa)*t
    return d
def poly(P):
    ins=np.zeros((S,S),bool)
    for i in range(len(P)):
        (ax,ay),(bx,by)=P[i-1],P[i]
        if ay!=by: ins^=((ay>y)!=(by>y))&(x<(bx-ax)*(y-ay)/(by-ay)+ax)
    return ins
# the hook: ring, shaft, sharp curve with a barb
a=np.linspace(0,1,60); th=np.radians(0+a*205); cx,cy,r=82,118,46; P=[(128,58),(128,88)]+[(cx+r*np.cos(t),cy+r*np.sin(t)) for t in th]; w=[11,12]+list(13.5*(1-.55*a**3)+0*a)
tip=P[-1]; m=stroke(P,w); m|=poly([(tip[0]-19,tip[1]+6),(tip[0]+3,tip[1]-42),(tip[0]+13,tip[1]+4)]); m|=poly([(tip[0]+4,tip[1]-4),(tip[0]+32,tip[1]+13),(tip[0]+6,tip[1]+20)])
ring=np.hypot(x-128,y-34); m|=(ring<26)&(ring>12); save(m,'hak')
# the stench: a low cloud and three curling fumes
def fume(x0,y0,y1,k,wd): u=np.linspace(0,1,50); return stroke([(x0+k*np.sin(q*2*np.pi*1.05)*(.55+.5*q),y0+(y1-y0)*q) for q in u],list(wd*np.clip(1.25-u*.95,0,1)*np.clip(.35+u*5,0,1)))
m=np.zeros((S,S),bool)
for X,Y0,Y1,k,wd in ((44,138,42,14,13),(96,132,8,16,15),(148,138,42,14,13)): m|=fume(X,Y0,Y1,k,wd)
for X,Y,R in ((36,166,11),(70,172,8),(98,162,13),(128,174,7),(156,164,11)): m|=np.hypot(x-X,y-Y)<R
save(m,'rot')
# the feast: two jaws with pointed teeth
cx=96; w=np.clip(np.abs(x-cx)/84,0,1); up=96-74*(1-w**2)**.75; lo=96+74*(1-w**2)**.75; lens=(np.abs(x-cx)<84)&(y>up)&(y<lo)
u2=96-50*np.clip(1-(np.abs(x-cx)/66)**2,0,1)**.75; l2=96+50*np.clip(1-(np.abs(x-cx)/66)**2,0,1)**.75; gap=(np.abs(x-cx)<66)&(y>u2)&(y<l2); m=lens&~gap
U=lambda X,sg: 96+sg*50*max(1-(abs(X)/66)**2,0)**.75
for i,X in enumerate((-46,-23.5,0,23.5,46)): b=U(X,-1); L=(26,44,34,44,26)[i]; m|=poly([(cx+X-11.5,U(X-11.5,-1)-3),(cx+X+11.5,U(X+11.5,-1)-3),(cx+X,b+L)])
for i,X in enumerate((-35,-12,12,35)): b=U(X,1); L=(36,30,30,36)[i]; m|=poly([(cx+X-11.5,U(X-11.5,1)+3),(cx+X+11.5,U(X+11.5,1)+3),(cx+X,b-L)])
save(m,'zeby')
# portrait: python portret/grok.py models_grok.blend grok.png "near=.06/-.50/.72,far=.40/.12/1.12,team=2461b4,lean=.14,hn=0/-1.62/0,aim=1.72,hf=0/-.25/.25,hk=1.35,hy=-.42,hp=.02,jaw=.24,az=34,el=4,h=1.98,t=.08/0/.815,asp=.8,alpha=1,px=2048,spp=56"
# face: python portret/grok.py models_grok.blend grok_face.png "team=2461b4,lean=.14,hy=-.62,hp=.02,jaw=.26,gun=0,hook=0,az=40,el=2,h=.60,t=.13/0/1.31,asp=1,alpha=1,px=512,spp=160"
