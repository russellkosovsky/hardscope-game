"""Paint and wear of the steel targets on the practice range: chalky white, dirt that ran down, and what bullets leave, lead smears round bare spots. Our own work, no source.
  <venv>/python Tools/maps/range_steel.py     writes Assets/Game/Trackpad/Range/Textures/T_RangeSteel_BC.jpg, one metre a tile, centred on the corner"""
import os
import numpy as np
from PIL import Image, ImageFilter
N=1024; r=np.random.default_rng(7)
def noise(cell,seed,ax=1,ay=1):
    g=np.random.default_rng(seed); nx=max(1,int(round(1/(cell*ax)))); ny=max(1,int(round(1/(cell*ay)))); a=g.random((ny,nx)); a=np.pad(a,((0,1),(0,1)),mode='wrap')
    y=np.arange(N)/N*ny; x=np.arange(N)/N*nx; j=y.astype(int); i=x.astype(int); fy=(y-j)[:,None]; fx=(x-i)[None,:]; fy=fy*fy*(3-2*fy); fx=fx*fx*(3-2*fx)
    return (a[j][:,i]*(1-fy)*(1-fx)+a[j+1][:,i]*fy*(1-fx)+a[j][:,i+1]*(1-fy)*fx+a[j+1][:,i+1]*fy*fx)*2-1
yy,xx=np.mgrid[0:N,0:N]; u=(xx+.5)/N; v=1-(yy+.5)/N          # v up, as Unity counts
fine=.5*noise(.012,1)+.3*noise(.03,2)+.2*noise(.005,3); big=.6*noise(.33,4)+.4*noise(.125,5); run=.6*noise(.02,6,1,9)+.4*noise(.05,8,1,6)
paint=np.array([.71,.685,.62]); col=paint[None,None]*(1+.055*big+.045*fine+.06*np.minimum(run,0))[...,None]
def d(cx,cy): dx=(u-cx+.5)%1-.5; dy=(v-cy+.5)%1-.5; return dx,dy
W=np.zeros((N,N)); D=np.zeros((N,N)); warp=.5*noise(.018,11)+.3*noise(.008,12)+.2*noise(.004,13); drip=np.zeros((N,N))
# Hits crowd round the middle of a disc, the chest of the man and the head of a popper; a few go anywhere. One sheet serves all plates, so the crowds lie where the shapes have them.
for cx,cy,s,n in [(0,0,.075,70),(0,.4,.08,60),(0,.8,.05,40),(.5,.5,.3,34)]:
    for _ in range(n):
        dx,dy=d((cx+r.normal(0,s))%1,(cy+r.normal(0,s*1.05))%1); q=r.uniform(.003,.0075); e=r.uniform(.75,1.3); R=np.hypot(dx*e,dy/e)*(1+.55*warp)
        D+=np.exp(-(R/(q*2.6))**2)*r.uniform(.5,1); W+=np.exp(-(R/q)**4)*r.uniform(.7,1.3)
        if r.random()<.16: drip+=np.exp(-(dx/(q*.55))**2)*np.clip(1+dy/(q*14),0,1)*(dy<0)*r.uniform(.2,.5)
lead=np.array([.205,.20,.195]); bare=np.array([.33,.32,.30]); rust=np.array([.36,.21,.10])
a=(1-np.exp(-D*(.75+.35*noise(.02,14))))*.82; col=col*(1-a[...,None])+lead*a[...,None]
b=np.clip((W-.55-.25*fine)*4,0,1)*.9; col=col*(1-b[...,None])+(bare*(1+.25*fine[...,None]))*b[...,None]
t=np.clip(drip,0,.55); col=col*(1-t[...,None])+rust*t[...,None]
srgb=np.where(col<=.0031308,col*12.92,1.055*np.clip(col,0,1)**(1/2.4)-.055); im=Image.fromarray((np.clip(srgb,0,1)*255+.5).astype('uint8')).filter(ImageFilter.GaussianBlur(.6)); out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Game/Trackpad/Range/Textures/T_RangeSteel_BC.jpg'); im.save(out, quality=92)
print(os.path.normpath(out))
