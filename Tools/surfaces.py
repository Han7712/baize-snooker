"""Tileable surface maps with the marks of use. numpy + scipy, no downloads.
   python3 Tools/surfaces.py            writes PNGs into Game/Surface
Every map is a height-derived normal in RG (128 = flat) plus two data channels."""
import numpy as np, zlib, struct, sys
from pathlib import Path
from scipy.ndimage import gaussian_filter as blur, map_coordinates
from scipy.spatial import cKDTree
out=Path(__file__).resolve().parent.parent/'Game'/'Surface';out.mkdir(exist_ok=True)
N=2048
def png(name,a):
    a=np.clip(a,0,255).astype(np.uint8);h,w,c=a.shape
    raw=np.zeros((h,1+w*c),np.uint8);raw[:,1:]=a.reshape(h,-1)
    def chunk(k,d):return struct.pack('>I',len(d))+k+d+struct.pack('>I',zlib.crc32(k+d))
    (out/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,{1:0,3:2,4:6}[c],0,0,0))+chunk(b'IDAT',zlib.compress(raw.tobytes(),6))+chunk(b'IEND',b''))
    print(name,a.shape,flush=True)
def G(seed,sy,sx,n=N):
    a=blur(np.random.default_rng(seed).standard_normal((n,n)).astype(np.float32),(sy,sx),mode='wrap');return a/a.std()
def unit(a):return (a-a.min())/(a.max()-a.min())
def pack(h,strength,b,a):
    dx=(np.roll(h,1,1)-np.roll(h,-1,1))*.5*strength;dy=(np.roll(h,1,0)-np.roll(h,-1,0))*.5*strength
    return np.dstack((128+dx*127,128+dy*127,np.clip(b,0,1)*255,np.clip(a,0,1)*255))
def strokes(seed,count,length,bend,angle,spread,width=1,n=N):
    """Thousands of thin curved marks, splatted with sub-pixel weights, wrapping at the edges."""
    r=np.random.default_rng(seed);acc=np.zeros(n*n,np.float32)
    L=r.uniform(*length,count);a=r.normal(angle,spread,count);k=r.normal(0,bend,count);x=r.uniform(0,n,count);y=r.uniform(0,n,count);w=r.uniform(.35,1,count)
    for t in np.linspace(0,1,int(max(length)*1.15)):
        s=(t-.5)*L;ang=a+k*s;px=x+np.cos(ang)*s;py=y+np.sin(ang)*s;f=w*np.sin(np.pi*t)**.5
        ix=np.floor(px).astype(int);iy=np.floor(py).astype(int);fx=px-ix;fy=py-iy
        for ox,oy,q in ((0,0,(1-fx)*(1-fy)),(1,0,fx*(1-fy)),(0,1,(1-fx)*fy),(1,1,fx*fy)):
            np.add.at(acc,((iy+oy)%n)*n+(ix+ox)%n,f*q)
    return acc.reshape(n,n)
def wood():
    y,x=np.mgrid[0:N,0:N].astype(np.float32)
    # Growth rings seen on a flat-sawn face: close lines that swell and wander along the board.
    warp=G(1,760,120)*1.15+G(2,330,46)*.30+G(3,120,14)*.07
    phase=x/N*31+warp*1.7;f=phase%1
    ring=np.where(f<.86,(f/.86)**2.1,1-(f-.86)/.14);ring=blur(ring.astype(np.float32),(3,.7),mode='wrap')
    fine=G(4,70,.8)*.5+G(5,26,.55)*.35+G(6,9,.5)*.2
    ribbon=unit(G(7,300,36)+.35*G(8,40,30))
    pore=np.clip(G(9,8.5,.62)-1.25,0,None);pore=np.clip(pore*.9,0,1)*(0.45+.55*ring)
    tone=.54+.17*(ring-.42)+.090*fine+.12*(ribbon-.5)-.36*pore+.075*G(10,200,120)
    height=.55*fine*.2-1.5*blur(pore,.5,mode='wrap')+.10*ring
    png('Wood',pack(height,.85,tone,ribbon))
def wear():
    hair=strokes(21,2600,(60,520),.0009,0,1.6);deep=blur(strokes(22,70,(120,700),.0012,.3,1.2),.7,mode='wrap')
    swirl=strokes(23,5200,(40,150),.011,0,3)
    scratch=np.clip(hair*.34+deep*1.3+swirl*.10,0,1)
    smear=unit(G(24,70,60)+.7*G(25,26,40)+.3*G(26,9,14));smear=np.clip((smear-.45)*2.6,0,1)
    r=np.random.default_rng(27);dent=np.zeros((N,N),np.float32)
    for _ in range(190):
        cx,cy=r.integers(0,N,2);s=r.uniform(2,8);q=int(s*4);yy,xx=np.mgrid[-q:q+1,-q:q+1];dent[np.ix_((cy+np.arange(-q,q+1))%N,(cx+np.arange(-q,q+1))%N)]+=np.exp(-(xx**2*r.uniform(.5,1.5)+yy**2)/(2*s*s))*r.uniform(.3,1)
    dust=np.zeros((N,N),np.float32);p=r.integers(0,N,(2,9000));dust[p[0],p[1]]=r.uniform(.3,1,9000);dust=blur(dust,.75,mode='wrap')*4
    png('Wear',pack(-scratch*.55-dent*1.6,1.0,scratch,np.clip(smear*.8+dust*.5,0,1)))
    png('Dents',np.dstack([np.clip(v,0,1)*255 for v in (dent,dust,smear)]))
def leather():
    r=np.random.default_rng(31);pts=r.uniform(0,N,(15500,2));yy,xx=np.mgrid[0:N,0:N]
    jitter=(G(32,6,6)*2.2,G(33,6,6)*2.2)
    q=np.stack([(yy+jitter[0]).ravel()%N,(xx+jitter[1]).ravel()%N],1)
    d,_=cKDTree(pts,boxsize=N).query(q,k=2,workers=-1);edge=(d[:,1]-d[:,0]).reshape(N,N).astype(np.float32)
    pebble=1-np.exp(-np.maximum(edge,0)/2.9);pebble=blur(pebble,.8,mode='wrap')
    fold=np.clip(blur(strokes(34,300,(80,360),.0013,.6,.8),1.4,mode='wrap')*1.5,0,1)
    h=pebble*1.15-fold*1.9+G(35,30,30)*.16+G(36,1.1,1.1)*.05
    tone=.55+.20*(pebble-.7)-.30*fold+.075*G(37,60,60)+.05*G(38,14,14)
    rub=np.clip(unit(G(39,120,120)+.4*G(40,30,30))*1.9-.95,0,1)
    png('Leather',pack(h,.80,tone,rub*(.4+.6*pebble)))
def felt():
    # Brushed wool: a woven ground nearly hidden under combed, curling fibres. 12 cm tile.
    y,x=np.mgrid[0:N,0:N].astype(np.float32)
    weave=np.sin(x*2*np.pi/16)*np.sin(y*2*np.pi/16)
    a=strokes(41,90000,(14,46),.020,np.pi/2,.55);b=strokes(42,26000,(30,95),.016,np.pi/2,.95)
    fib=blur(a,.55,mode='wrap')*.36+blur(b,.5,mode='wrap')*.46
    pill=np.clip(G(43,5,4)-1.7,0,None)*.5
    h=fib+.10*weave+pill+.16*G(44,14,10)
    tone=unit(blur(fib,.6,mode='wrap')+.10*weave+.25*G(45,22,15)*fib.std()*1.2)
    lint=np.clip(blur(strokes(46,34,(40,150),.022,.4,1.7),.6,mode='wrap')*1.1,0,1)
    png('Felt',pack(h,.62,(tone-tone.mean())/tone.std()*.16+.5,lint))
def bed():
    # The whole playing surface, 1.90 x 3.70 m. Chalk, tracks and brushing, not tiled.
    W_,H_=1024,2048;r=np.random.default_rng(51)
    def at(x,y):return (x/1.90+.5)*W_,(.5-y/3.70)*H_
    def line(acc,x0,y0,x1,y1,amp,bow=0):
        n=int(np.hypot(x1-x0,y1-y0)*1.3)+2;t=np.linspace(0,1,n);nx,ny=(y1-y0),(x0-x1);l=np.hypot(nx,ny)+1e-6
        px=x0+(x1-x0)*t+nx/l*bow*np.sin(np.pi*t);py=y0+(y1-y0)*t+ny/l*bow*np.sin(np.pi*t);f=amp*np.minimum(1,np.minimum(t,1-t)*9+.15)
        ok=(px>0)&(px<W_-1)&(py>0)&(py<H_-1);np.add.at(acc,(py[ok].astype(int),px[ok].astype(int)),f[ok])
    track=np.zeros((H_,W_),np.float32);holes=[(sx*.889,sy*1.7845) for sx in(-1,1) for sy in(-1,1)]+[(-.889,0),(.889,0)]
    for _ in range(420):
        px,py=holes[r.integers(0,6)];x0=r.normal(px*.35,.35);y0=r.normal(.55 if py>=0 else -.5,.6);line(track,*at(x0,y0),*at(px+r.normal(0,.02),py+r.normal(0,.02)),r.uniform(.15,.8),r.normal(0,2))
    for _ in range(150):line(track,*at(r.normal(0,.16),-1.19+r.normal(0,.07)),*at(r.normal(0,.35),r.uniform(.4,1.2)),r.uniform(.2,.9),r.normal(0,2))
    track=blur(track,(1.5,1.3));track=np.clip(track*1.9,0,1)
    chalk=np.zeros((H_,W_),np.float32)
    def dab(x,y,s,a):
        cx,cy=at(x,y);q=int(s*4)+1;X=np.arange(int(cx)-q,int(cx)+q+1);Y=np.arange(int(cy)-q,int(cy)+q+1);X=X[(X>=0)&(X<W_)];Y=Y[(Y>=0)&(Y<H_)]
        if len(X)and len(Y):chalk[np.ix_(Y,X)]+=a*np.exp(-((X-cx)[None]**2+(Y-cy)[:,None]**2)/(2*s*s))
    for _ in range(1500):
        k=r.random();x,y=(r.normal(0,.24),r.normal(-1.2,.16)) if k<.3 else (r.normal(0,.3),r.normal(.95,.42)) if k<.62 else (r.uniform(-.88,.88),r.uniform(-1.77,1.77))
        dab(x,y,r.uniform(.5,1.1),r.uniform(.12,.7))
    for _ in range(60):dab(r.normal(0,.3),r.normal(.2,1.0),r.uniform(3,8),r.uniform(.03,.10))
    for sx,sy in ((0,.89225),(0,1.4605),(0,0),(0,-1.0475),(.292,-1.0475),(-.292,-1.0475)):dab(sx,sy,5,.18)
    brush=unit(G(52,120,16)[:H_,:W_]+.8*G(53,200,60)[:H_,:W_]+.25*G(54,18,14)[:H_,:W_])
    png('Bed',np.dstack([np.clip(v,0,1)*255 for v in (chalk,track,brush)]))
def damask():
    # Deco shells in a half-drop repeat, woven in satin on a matt ground.
    n=1024;y,x=np.mgrid[0:n,0:n]/n;m=np.zeros((n,n))
    for cx,cy in [(i*.25+(j%2)*.125,j*.125) for j in range(-1,10) for i in range(-1,6)][::-1]:
        dx=x-cx;dy=y-cy;r_=np.hypot(dx,dy)/.125;a=np.arctan2(dx,-dy)
        fan=(np.abs(np.sin(a*9))>.42)*(r_>.30)*(r_<.84);rim=((r_>.89)&(r_<.97))|((r_>.19)&(r_<.26))
        inside=r_<1;m=np.where(inside,np.maximum(fan*.8,rim*1.),m)
    m=blur(m,1.1,mode='wrap');thread=(np.sin(x*n*np.pi/2.0)*.5+np.sin(y*n*np.pi/1.6)*.5)*.06+G(61,.7,2.2,n)*.05
    png('Damask',pack(m*.9+thread,.9,m,.5+thread*3))
def prints():
    # Six framed plates: positional routes on a plan of the table, ink on old paper.
    w,h=384,512;sheet=np.zeros((h*2,w*3,3));r=np.random.default_rng(71)
    col={'r':(150,34,30),'k':(38,34,32),'b':(38,70,120),'p':(196,120,128),'g':(40,98,66),'y':(190,148,52),'w':(238,230,210)}
    for i in range(6):
        im=np.ones((h,w,3))*np.array([214,199,166])*(1+.028*G(72+i,26,26,512)[:h,:w,None]+.02*G(80+i,1.2,1.2,512)[:h,:w,None])
        yy,xx=np.mgrid[0:h,0:w];edge=np.minimum(np.minimum(xx,w-xx),np.minimum(yy,h-yy));im*=(1-.20*np.exp(-edge/26))[...,None]
        def ink(mask,c,a=.9):im[:]=im*(1-(mask*a)[...,None])+np.array(c)*(mask*a)[...,None]
        def seg(x0,y0,x1,y1,t=1.,dash=0):
            dx,dy=x1-x0,y1-y0;L=np.hypot(dx,dy);u=((xx-x0)*dx+(yy-y0)*dy)/L;v=np.abs((xx-x0)*dy-(yy-y0)*dx)/L;m=np.clip(t+.5-v,0,1)*(u>=0)*(u<=L)
            return m*((u%dash)<dash*.58) if dash else m
        L,Rr,Tt,B=92,292,62,450
        def P(x,y):return (L+Rr)/2+x/.889*(Rr-L)/2,(Tt+B)/2-y/1.7845*(B-Tt)/2
        field=(xx>L)&(xx<Rr)&(yy>Tt)&(yy<B);ink(field*1.,(96,122,88),.30)
        for a in ((L,Tt,Rr,Tt),(L,B,Rr,B),(L,Tt,L,B),(Rr,Tt,Rr,B)):ink(seg(*a,1.5),col['k'])
        for a in ((L-9,Tt-9,Rr+9,Tt-9),(L-9,B+9,Rr+9,B+9),(L-9,Tt-9,L-9,B+9),(Rr+9,Tt-9,Rr+9,B+9)):ink(seg(*a,.8),col['k'])
        for px,py in ((L,Tt),(Rr,Tt),(L,B),(Rr,B),(L,(Tt+B)/2),(Rr,(Tt+B)/2)):ink(np.clip(8.5-np.hypot(xx-px,yy-py),0,1),col['k'])
        x0,y0=P(-.889,-1.0475);x1,_=P(.889,-1.0475);ink(seg(x0,y0,x1,y0,.6),col['k'],.7);dx_,dy_=P(0,-1.0475);rr=.292/.889*(Rr-L)/2;ink(np.clip(1.2-np.abs(np.hypot(xx-dx_,yy-dy_)-rr),0,1)*(yy>dy_),col['k'],.7)
        pts=[P(r.uniform(-.5,.5),r.uniform(-1.3,-.3)),P(r.uniform(-.6,.6),r.uniform(.3,1.3)),P(.84*(-1)**i,r.uniform(-.3,.9)),P(r.uniform(-.5,.5),r.uniform(-.2,1.1))]
        for a,b in zip(pts,pts[1:]):ink(seg(*a,*b,.9,9),col['k'],.85)
        def ball(x,y,c):ink(np.clip(7.5-np.hypot(xx-x,yy-y),0,1),col[c]);ink(np.clip(1.1-np.abs(np.hypot(xx-x,yy-y)-7),0,1),col['k'])
        for c,(bx,by) in zip('kpbgy',((0,1.4605),(0,.892),(0,0),(-.292,-1.0475),(.292,-1.0475))):ball(*P(bx,by),c)
        ball(*pts[1],'r');ball(*pts[0],'w')
        ry,rx=divmod(i,3);sheet[ry*h:(ry+1)*h,rx*w:(rx+1)*w]=im
    png('Prints',sheet)
def ash():
    """The cue's own piece of ash, unwrapped: around it in u (0 = underneath), 1.10 m from the tip in v.
    Growth rings are flat sheets through the blank, so the taper itself cuts them into arrows that
    point at the tip on top and leaves straight lines down the sides. Radii match Stage.BuildCue."""
    H,W=8192,512;r=np.random.default_rng(71);mm=1100/H
    def g(sv,su):
        a=blur(r.standard_normal((H,W)).astype(np.float32),(sv,su),mode='wrap');return a/a.std()
    v,u=np.mgrid[0:H,0:W].astype(np.float32);z=(v+.5)*mm;phi=(u+.5)/W*2*np.pi
    rad=4.9+(z-14.5)/(1020-14.5)*(11.7-4.9)
    wander=g(900,400)*.55+g(260,60)*.10+g(70,12)*.022
    s=-np.cos(phi)*rad+.16*np.sin(phi)*rad+z*.0066+wander+20+g(26,1.6)*.035
    width=r.uniform(1.25,2.35,40);edge=np.r_[0,np.cumsum(width)];k=np.searchsorted(edge,s.ravel(),'right').reshape(s.shape)-1
    f=(s-edge[k])/width[k];heavy=r.uniform(.65,1.,41)[k]
    # Early wood opens abruptly with a belt of large vessels and closes gradually into dense late wood.
    early=np.clip(f/.07,0,1)*np.exp(-np.maximum(f-.07,0)*3.4)*heavy
    late=np.clip((f-.55)/.45,0,1)**2*heavy
    vessel=np.clip((g(15,.62)-(2.7-2.3*early))*1.4,0,1)*.7+np.clip((g(34,.85)-(3.2-2.5*early))*1.5,0,1)
    vessel=np.clip(blur(vessel,(1.2,.35),mode='wrap'),0,1)
    fibre=g(190,.8)*.5+g(55,.55)*.35+g(18,.5)*.18
    tone=.70-.36*early-.13*late+.045*fibre+.055*g(1100,60)+.02*g(120,40)
    height=-1.25*vessel+.10*fibre-.16*early
    png('Ash',pack(height,.95,tone,vessel))
jobs=dict(ash=ash,wood=wood,wear=wear,leather=leather,felt=felt,bed=bed,damask=damask,prints=prints)
for j in (sys.argv[1:] or jobs):jobs[j]()
