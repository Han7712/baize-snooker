"""Menu furniture drawn from the same surface maps as the room: walnut frames with brass inlay,
green leather, brushed brass plates.   python3 Tools/panels.py"""
import numpy as np, zlib, struct
from pathlib import Path
from scipy.ndimage import gaussian_filter as blur, zoom
root=Path(__file__).resolve().parent.parent/'Game';out=root/'Ui';out.mkdir(exist_ok=True)
def read(p):
    d=open(p,'rb').read();w,h=struct.unpack('>II',d[16:24]);c={2:3,6:4}[d[25]];i=33;z=b''
    while i<len(d):
        n=struct.unpack('>I',d[i:i+4])[0]
        if d[i+4:i+8]==b'IDAT':z+=d[i+8:i+8+n]
        i+=12+n
    return np.frombuffer(zlib.decompress(z),np.uint8).reshape(h,1+w*c)[:,1:].reshape(h,w,c).astype(np.float32)/255
def write(name,a):
    a=np.clip(a*255+.5,0,255).astype(np.uint8);h,w,c=a.shape;raw=np.zeros((h,1+w*c),np.uint8);raw[:,1:]=a.reshape(h,-1)
    ch=lambda k,d:struct.pack('>I',len(d))+k+d+struct.pack('>I',zlib.crc32(k+d))
    (out/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,{3:2,4:6}[c],0,0,0))+ch(b'IDAT',zlib.compress(raw.tobytes(),6))+ch(b'IEND',b''));print(name,a.shape)
S=root/'Surface';WOOD,LEATHER,DAMASK,WEAR=(read(S/(n+'.png')) for n in ('Wood','Leather','Damask','Wear'))
def tile(t,y,x):return t[np.mod(y,t.shape[0]).astype(int),np.mod(x,t.shape[1]).astype(int)]
def ramp(v,a,b,c):
    v=np.clip(v,0,1)[...,None];a,b,c=map(np.array,(a,b,c));return np.where(v<.5,a+(b-a)*v*2,b+(c-b)*(v*2-1))
BR=np.array([.80,.60,.30])
def line(img,mask,light=1.):img[:]=img*(1-mask[...,None])+BR*light*mask[...,None]
def panel(name,w,h,f):
    """w x h pixels, f = frame width."""
    y,x=np.mgrid[0:h,0:w].astype(np.float32);l,r,t,b=x,w-1-x,y,h-1-y
    dx=np.minimum(l,r);dy=np.minimum(t,b);d=np.minimum(dx,dy);side=dx<dy     # mitred corners
    g=np.where(side[...,None],tile(WOOD,y*1.1+np.where(l<r,0,700),x*2.2+np.where(l<r,0,500)),tile(WOOD,x*1.1+np.where(t<b,300,1100),y*2.2+np.where(t<b,900,200)))
    wood=ramp(g[...,2],(.050,.022,.012),(.205,.092,.044),(.36,.19,.095))
    # Moulding: rounded outer edge, flat face, cove into the leather. Lit from above left.
    u=d/f;slope=np.where(u<.16,1-u/.16,np.where(u>.84,-(u-.84)/.16,0));facing=np.where(side,np.where(l<r,.55,-.55),np.where(t<b,1.,-1.))
    light=1+.62*slope*facing+.10*facing*(u<.84);sc=tile(WEAR,y,x);wood=wood*light[...,None]+sc[...,2:3]*.05
    mit=np.abs(dx-dy);wood*=(1-.35*np.exp(-(mit/1.4)**2)*(d<f))[...,None]
    # Leather field with a woven-in pattern and a worn centre.
    L=tile(LEATHER,y*1.25,x*1.25);P=tile(DAMASK,y*1.55,x*1.55)[...,2]
    sh=((L[...,0]-.5)*-.8+(L[...,1]-.5)*-.8)
    base=np.array([.040,.112,.086])*(.66+.52*L[...,2:3])*(1+1.15*sh[...,None])*(1+.16*(P[...,None]-.45))
    cx=(x/w-.5)*2;cy=(y/h-.5)*2;base*=(1.14-.44*np.clip(cx*cx*.7+cy*cy*.6,0,1))[...,None]
    inner=np.clip((d-f)/(f*.85),0,1);base*=(.32+.68*inner**.6)[...,None]
    img=np.where((d<f)[...,None],wood,base)
    # Brass: two inlaid lines in the walnut, a fillet at the leather, then a fine ruled border.
    def rule(at,th,k=1.):line(img,np.clip(th/2+.5-np.abs(d-at),0,1),1)
    shine=.82+.30*np.sin((x+y)*.0042)+.10*np.sin((x-y)*.019)
    for at,th in ((f*.30,2.2),(f*.38,1.2),(f*.985,4.2)):line(img,np.clip(th/2+.5-np.abs(d-at),0,1),1.);
    m=np.clip(1.1-np.abs(d-f*1.42),0,1);corner=(dx<f*3.0)&(dy<f*3.0);line(img,m*(~corner)*.75)
    # Deco corners: a fan of rays in a stepped quarter circle.
    for sx,sy in ((0,0),(1,0),(0,1),(1,1)):
        ox=f*1.42 if not sx else w-1-f*1.42;oy=f*1.42 if not sy else h-1-f*1.42
        ax=(x-ox)*(1 if not sx else -1);ay=(y-oy)*(1 if not sy else -1);R=np.hypot(ax,ay);A=np.arctan2(ay,ax);q=(ax>=-1)&(ay>=-1);rad=f*1.58
        for rr,th in ((rad,2.0),(rad*.90,1.0),(rad*.36,1.6)):line(img,np.clip(th/2+.5-np.abs(R-rr),0,1)*q*.9)
        for k in range(1,8):
            ang=k*np.pi/16;off=np.abs(-np.sin(ang)*ax+np.cos(ang)*ay);line(img,np.clip((1.25 if k%2 else .9)+.5-off,0,1)*q*(R>rad*.36)*(R<rad*.90)*(.85 if k%2 else .5))
        for dist,th in ((0,1.4),):line(img,np.clip(th/2+.5-np.abs(ax),0,1)*q*(ay<rad)+np.clip(th/2+.5-np.abs(ay),0,1)*q*(ax<rad)*(np.abs(ax)>1),1)
    img=np.clip(img*np.where((d<f)[...,None],1.,1.),0,1)
    grain=np.random.default_rng(3).normal(0,.006,(h,w,1));a=np.clip(d+1,0,1)
    write(name,np.dstack([np.clip(img+grain,0,1),a]))
def brass():
    w,h=1024,192;y,x=np.mgrid[0:h,0:w].astype(np.float32);r=np.random.default_rng(5)
    hair=blur(r.normal(size=(h,w)),(.45,46),mode='wrap');hair/=hair.std();cloud=blur(r.normal(size=(h,w)),(30,90),mode='wrap');cloud/=cloud.std()
    v=.66+.030*hair+.045*cloud+.16*np.cos((y/h-.18)*np.pi)+.07*np.sin(x/w*np.pi*3+.6)
    img=ramp(v,(.30,.19,.075),(.70,.51,.24),(.99,.87,.60));img*=1-.25*tile(WEAR,y*1.5,x*1.5)[...,3:4]*.8;img-=tile(WEAR,y*2,x*2)[...,2:3]*.10
    write('Brass',np.dstack([np.clip(img,0,1),np.ones((h,w))]))
panel('Panel',2112,1280,72);panel('PanelSmall',1216,896,62);brass()
