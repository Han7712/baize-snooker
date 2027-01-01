"""Upholstery / braided cord / formed leather for the second-generation table."""
from math import exp
def tube(m, path,r,n=6,ref=(0,0,1)):
    levels=[]
    for i,pos in enumerate(path):
        delta=(Vector(path[min(i+1,len(path)-1)])-Vector(path[max(0,i-1)])).normalized()
        u=delta.cross(Vector(ref)).normalized()
        v=delta.cross(u)
        levels.append([tuple(Vector(pos)+r*(u*cos(k*2*pi/n)+v*sin(k*2*pi/n))) for k in range(n)])
    loft(m,levels)
def pocket_trim(middle,pt,r,ang):
    # Cross sectional loft: folded leather wrapping a raised iron, with thumbed
    # edges, seam grooves, screw recesses and subtle binding compression.
    def span(rho):
        if middle:return asin(min(.795,.0538/rho))
        return pi*.25+asin(min(.996,.0758/rho)) if rho>.076 else pi*.75-.09
    def crown(rho,alpha):
        base=.0404 + .0014*sin((rho-r)*36)
        crease=sum(.00061*exp(-((rho-r-d)/.00115)**2) for d in (.008,.015))
        rivet=.00115*exp(-((abs(alpha)-(.282 if middle else 1.15))/.098)**2-((rho-.119)/.008)**2)
        fold=(.00034*sin(27*alpha+.73*sin(alpha*11))+.00013*sin(61*alpha))*exp(-((rho-r)/.012)**2)
        return base-crease-rivet+fold
    section=[(r+.0002,.008),(r+.0002,.031),(r+.0006,.0354),(r+.0013,.0376),(r+.0025,.0391),(r+.0038,.040)]
    section.extend((r+d,None) for d in [.005,.0069,.008,.0091,.0118,.014,.015,.016,.019,.024,.032,.042,.05,.053,.057,.066,.073])
    section.extend([(.1415,.0412),(.1447,.0402),(.1465,.0383),(.1479,.0356),(.1486,.031),(.1482,.005),(.146,-.006),(r+.004,-.006),(r+.0005,-.002)])
    profile=[]
    steps=48 if middle else 96
    for i in range(steps+1):
        f=i*2/steps-1
        row=[]
        for rho,z in section:
            a=span(rho)*f
            height=crown(rho,a) if z is None else z
            row.append(pt(ang+a,rho,height))
        profile.append(row)
    # A closed perimeter surface with triangulated end faces.
    loft('Leather',profile)
    for rad,offset,width,material in [(r+.0044,.00006,.00083,'Leather'),(.142,.00033,.00108,'Leather'),(.140,-.0002,.00062,'Pocket')]:
        d=span(rad)*.985
        tube(material,[pt(ang+a,rad,crown(rad,a)+offset) for a in [d*(i*2/steps-1) for i in range(steps+1)]],width,7)
    # Two rows of locking stitch. Ends burrow beneath the hide.
    for row,rho in enumerate([r+.008,r+.015]):
        d=span(rho)*.978
        count=int(2*d*rho/.0061)
        for j in range(count):
            def stitch(t):
                a=d*((j+t)*2/count-1)
                return pt(ang+a,rho,crown(rho,a)+.00032-.00082*(t-.47)**2*5)
            tube('Net',[stitch(t) for t in (.09,.3,.68,.87)],.00039,5)
    for side in (-1,1):
        tx,ty,_=pt(ang+side*(.282 if middle else 1.15),.119,.039)
        lathe('Pocket',tx,ty,[(.0391,.0078),(.0411,.0078)],24)
        lathe('Brass',tx,ty,[(.0398,.0071),(.0414,.0071),(.0423,.0062),(.04299,.0044),(.04333,.0015)],24)
        for k in range(6):
            t=pi*k/3
            rod('Pocket',(tx,ty,.04333),(tx+.0022*cos(t),ty+.0022*sin(t),.04315),.00032,5)
def braided(pt,r):
    # Two strands cross with a controlled radial offset and wrap at each knot.
    n=16
    for k in range(n):
        for sign in (-1,1):
            path=[]
            for j in range(25):
                t=j/3;phi=(k+sign*t*.5)*2*pi/n
                off=(.00127*sign*cos(pi*t)+.00039*sin(2.7*pi*t))*exp(-t*.15)
                path.append(pt(phi,r-.0033-t*.0036+off,-.032-t*.020))
            tube('Net',path,.00146,5)
        for j in range(3):
            phi=(k+.5*j)*2*pi/n
            rho=r-.0033-j*.0036
            z=-.032-j*.02
            rod('Net',pt(phi,rho-.002,z),pt(phi,rho+.001,z),.00236,6)
    for n in (64,):
        for strand in (-1,1):
            path=[pt(2*pi*j/n,r-.003+.00082*cos(pi*j*.5)*strand,-.032+.00082*sin(pi*j*.5)*strand) for j in range(n+1)]
            tube('Net',path,.00113,5)
        for i in range(16):
            t=2*pi*i/16
            rod('Net',pt(t,r-.004,-.033),pt(t,r+.003,-.022),.00135,6)
def mill(wood,point,lo,hi):
    # Rail cross section includes a dropped reveal and ogee undercut.
    cross=[(.053,-.022),(.053,.033),(.0534,.035),(.0543,.0366),(.056,.0381),(.058,.0388),(.061,.039),
        (.126,.039),(.129,.0387),(.131,.038),(.133,.0367),(.1348,.0348),(.136,.032),(.1367,.029),
        (.137,.019),(.136,.016),(.134,.014),(.133,.013),(.133,.009),(.1345,.008),(.136,.006),
        (.1365,.002),(.136,-.012),(.135,-.014),(.132,-.016),(.129,-.018),(.128,-.022)]
    loft(wood,[[(*point(d,v),z) for v,z in cross] for d in [lo,hi]])
    for depth,z,r,m in [(.133,.011,.00165,'Brass'),(.134,-.015,.0017,'Pocket'),(.126,.039,.00052,'Brass')]:
        rod(m,(*point(lo,depth),z),(*point(hi,depth),z),r,12)
    for c in (lo+.028,hi-.028):
        for offset in (-.003,.003):
            rod('Brass',(*point(c+offset,.067),.03894),(*point(c+offset,.123),.03894),.0005,8)
def pillow(m,wp,u,v,z,a,b,c,e=.30,crown=.12,nu=40,nv=20):
    """Stuffed cushion: a superellipsoid, slightly domed, with piping round both edges."""
    sg=lambda t,p:(1 if t>=0 else -1)*abs(t)**p
    rows=[]
    for j in range(1,nv):
        ph=-pi/2+pi*j/nv;row=[]
        for i in range(nu):
            th=2*pi*i/nu;r=sg(cos(ph),e);x=r*sg(cos(th),e);y=r*sg(sin(th),e);h=sg(sin(ph),e)
            dome=1+crown*(1-min(1,x*x))*(1-min(1,y*y)) if h>0 else 1
            row.append(wp(u+x*a/2,v+y*b/2,z+h*c/2*dome))
        rows.append(row)
    loft(m,rows)
    for side in (-1,1):
        path=[wp(u+.965*a/2*sg(cos(2*pi*i/56),.34),v+.965*b/2*sg(sin(2*pi*i/56),.34),z+side*c*.385) for i in range(57)]
        tube(m,path,.0055,6)
def chesterfield(mid,width,wp,tile):
    """Buttoned back. The lattice runs along the folds, so every crease is a clean edge."""
    left=mid-width*.5;Z0=-.338;Z1=.263;nz=4;step=(Z1-Z0)/nz;nx=max(4,round(width/.20));K=10
    def depth(u,v):
        s,t=u+v,u-v
        ds,dt=abs(s-round(s)),abs(t-round(t))
        puff=(1-(1-min(1,2*ds))**2.6)**.62*(1-(1-min(1,2*dt))**2.6)**.62
        near=min(((u-round(u*2)/2)**2+(v-round(v*2)/2)**2)**.5,1)
        knot=.020*exp(-(near/.085)**2) if (round(u*2)+round(v*2))%2==0 else 0
        pleat=.0022*sin(10*pi*(s-t))*(1-min(1,2*min(ds,dt)))**3
        return .330+.064*puff-knot+pleat+.060*(1-v/nz)
    verts=[];faces=[];index={}
    def node(i,j):
        if (i,j) not in index:
            s,t=i/K,j/K;u=min(nx,max(0,(s+t)/2));v=min(nz,max(0,(s-t)/2))
            index[i,j]=len(verts);verts.append(wp(left+width*u/nx,depth(u,v),Z0+(Z1-Z0)*v/nz))
        return index[i,j]
    for i in range(0,(nx+nz)*K):
        for j in range(-nz*K,nx*K):
            s,t=(i+.5)/K,(j+.5)/K;u,v=(s+t)/2,(s-t)/2
            if -.05<u<nx+.05 and -.05<v<nz+.05:
                q=(node(i,j),node(i+1,j),node(i+1,j+1),node(i,j+1))
                if len({verts[k] for k in q})>2:faces.append(q)
    poly('Velvet',verts,faces,0,9)
    for j in range(1,nz*2):
        for k in range(1,2*nx):
            if (j+k)%2:continue
            u,v=k/2,j/2;x=left+width*u/nx;z=Z0+(Z1-Z0)*v/nz;d=depth(u,v)
            lathe_h('Velvet',wp,x,d,z,[(0,.0125),(.005,.0118),(.0085,.008),(.0098,.0025)])
    # Rolled top, its piping, and the carved spine behind.
    rod('Velvet',wp(left,.322,.262),wp(left+width,.322,.262),.066,28)
    for off in (-.004,):rod('Velvet',wp(left,.384,.236),wp(left+width,.384,.236),.0055,8)
    for z,d,r,m in [(.318,.36,.005,'Brass')]:rod(m,wp(left,d,z),wp(left+width,d,z),r,8)
    P=PARTS
    plinth,base,cush,arm,panel=P['Plinth'],P['Base'],P['Cushion'],P['Arm'],P['ArmPanel']
    tile('Oak',mid,plinth['center'][1],plinth['center'][2],width-.04,plinth['size'][1],plinth['size'][2],.008,2)
    tile('Brass',mid,plinth['center'][1]+.281,plinth['center'][2]-.035,width-.05,.004,.022,.001)
    tile('Velvet',mid,base['center'][1],base['center'][2],width,base['size'][1],base['size'][2],.030,4)
    n=max(1,round(width/.60));each=width/n
    for i in range(n):
        pillow('Velvet',wp,left+each*(i+.5),cush['at'][0][1],cush['at'][0][2],each-.006,cush['size'][1],cush['size'][2])
    for h in (-1,1):
        x=mid+h*(width*.5+.04);r=arm['r'];v0=arm['at'][0][1]-arm['h']/2;v1=v0+arm['h'];z=arm['at'][0][2]
        # Scroll arm: a roll with a softly stuffed shoulder, face disc, nail heads.
        rings=[]
        for k in range(13):
            q=k/12;v_=v0+(v1-v0)*q;rr=r*(1-.10*(2*q-1)**8-(.28 if k==12 else 0)*.35)
            rings.append([wp(x+rr*cos(2*pi*i/36)*1.06,v_,z+rr*sin(2*pi*i/36)) for i in range(36)])
        loft('Velvet',rings)
        tile('Velvet',x,panel['at'][0][1],panel['at'][0][2],panel['size'][0],panel['size'][1],panel['size'][2],.018,3)
        lathe_h('Oak',wp,x,v1-.004,z,[(0,.062),(.010,.062),(.014,.056),(.016,.040)],28)
        lathe_h('Brass',wp,x,v1+.012,z,[(0,.013),(.005,.012),(.008,.006)],16)
        for i in range(18):
            t=2*pi*i/18;lathe_h('Brass',wp,x+.073*cos(t),v1-.006,z+.071*sin(t),[(0,.0050),(.003,.0044),(.0045,.002)],8)
        for i in range(9):lathe_h('Brass',wp,x+h*0,v1-.011,z-.13-.043*i,[(0,.0050),(.003,.0044),(.0045,.002)],8)
def lathe_h(m,wp,u,v,z,pr,n=14):
    """A turned boss standing out from the wall: profile of (depth, radius)."""
    loft(m,[[wp(u+r*cos(2*pi*i/n),v+d,z+r*sin(2*pi*i/n)) for i in range(n)] for d,r in pr])
def picture(u,wp,tile,which):
    P=PARTS;dx=u-P['Backing']['center'][0]
    for name in ('Backing','FrameSide','FrameEnd'):
        q=P[name]
        for c in q.get('at',[q.get('center')]):
            tile('Shadow' if name=='Backing' else 'Gilt',c[0]+dx,c[1],c[2],*q['size'],0 if name=='Backing' else .006,3)
    # Inner slip and a small brass plate.
    q=P['Sheet'];x,v,z=q['center'][0]+dx,q['center'][1]+.0012,q['center'][2];w,h=q['size'][0]/2,q['size'][2]/2
    for sx in (-1,1):tile('Brass',x+sx*(w-.002),v+.002,z,.004,.004,2*h,.0008)
    for sz in (-1,1):tile('Brass',x,v+.002,z+sz*(h-.002),2*w,.004,.004,.0008)
    col,row=which%3,which//3;mm=.004
    K=6;pts=[];uvs=[];fs=[]
    for j in range(K+1):
        for i in range(K+1):
            a_=-w+2*w*i/K;b_=-h+2*h*j/K;pts.append(wp(x+a_,v,z+b_))
            e=mirror(wp);uvs.append((4+(col+(.5+e*a_/w*.5)*(1-2*mm)+mm)/3,(row+(.5-b_/h*.5)*(1-2*mm)+mm)/2))
            if i<K and j<K:q=j*(K+1)+i;fs.append((q,q+1,q+K+2,q+K+1))
    poly('Print',pts,fs,0,9,uvs)
def mirror(wp):
    """+1 when u runs left to right for someone facing this wall."""
    a=Vector(wp(1,0,0))-Vector(wp(0,0,0));out_=Vector(wp(0,1,0))-Vector(wp(0,0,0))
    return 1 if Vector((0,0,1)).cross(out_).dot(a)>0 else -1
def scoreboard(wp,tile):
    P=PARTS
    for name,m,bev in (('Board','Slate',.001),('StileL','Oak',.006),('StileR','Oak',.006),('RailTop','Oak',.006),('RailLow','Oak',.006),('Cornice','Oak',.010),('Track','Brass',.0015),('Slider','Brass',.003)):
        q=P[name]
        for c in q.get('at',[q.get('center')]):tile(m,*c,*q['size'],bev,3)
    def text(t,u,z,size,m='Ivory'):
        cu=b.data.curves.new('t','FONT');cu.body=t;cu.size=size;cu.align_x='CENTER';cu.align_y='CENTER';cu.extrude=.0006;cu.resolution_u=3
        ob=b.data.objects.new('t',cu);me=ob.to_mesh();e=mirror(wp)
        poly(m,[wp(e*(u+v.co.x),.1602+v.co.z,z+v.co.y) for v in me.vertices],[tuple(f.vertices) for f in me.polygons],0,9);ob.to_mesh_clear();b.data.objects.remove(ob)
    for z in (1.50,1.28):
        for i in range(20):text(str(i+1),-.532+i*.056,z,.042)
    for z in (1.625,1.155):
        for i in range(7):text(str((i+1)*20),-.48+i*.16,z,.040)
    text('PLAYER',-.44,1.681,.026);text('BREAK',.45,1.681,.026)
def sconce(i,wp,tile,pole):
    # Opaline tube sconce with staggered stems and a pierced grille.
    tile('Iron',i,.11,.916,.162,.15,.745,.017,2)
    tile('Brass',i,.149,.921,.083,.108,.858,.012,2)
    for u in [-.068,0,.068]:
        low=.655 if u else .548
        hi=1.85-low
        pole('WallLamp',i+u,.245,low,hi,.031,16)
        for z in (low-.038,hi):
            pole('Brass',i+u,.245,z,z+.038,.0326,12)
            pole('Iron',i+u,.245,z+.009,z+.012,.033,12)
        for side in (-1,1):
            pole('Brass',i+u+.024*side,.268,low-.013,hi+.013,.0037,6)
    for h in [-1,1]:
        tile('Brass',i,.232,.92+h*.216,.237,.113,.022,.006,2)
        for j in range(3):
            tile('Iron',i,.164,.92+h*(.308+j*.041),.32-j*.067,.036,.031,.004)
            tile('Brass',i,.177,.92+h*(.308+j*.041),.292-j*.067,.023,.008)
    # Concentric arched panelling and vertical bars give depth at eye level.
    for j in range(3):
        w=.456+j*.056
        arch=[wp(i-w,.089,.40),wp(i-w,.089,1.36)]
        for k in range(1,21):
            t=pi*(1-k/20)
            arch.append(wp(i+cos(t)*w,.089,1.36+sin(t)*w))
        arch.append(wp(i+w,.089,.40))
        tube('Brass' if j==1 else 'Oak',arch,.007 if j==1 else .018,6,(Vector(wp(0,1,0))-Vector(wp(0,0,0))))
    for h in [-1,1]:
        for j in range(3):
            x=i+h*(.205+j*.052)
            tile('Oak',x,.071,1.117,.035,.049,1.376,.008,2)
            tile('Brass',x,.098,.52,.008,.006,.161-j*.03)
def mushroom(i,wp,pole):
    # Pleated opaline reading lamp with a brass canopy, stone foot and glassware.
    x,y,_=wp(i,1.292,0)
    lathe('Brass',x,y,[(-.231,.077),(-.22,.077),(-.214,.068),(-.206,.064),(-.194,.04),(-.185,.023),(-.161,.018),(-.02,.013),(-.012,.034),(-.002,.036)],20)
    lathe('Iron',x,y,[(-.215,.074),(-.193,.067),(-.19,.035)],20)
    lathe('Lamp',x,y,[(.005,.108),(.015,.109),(.039,.105),(.057,.095),(.071,.08),(.085,.054),(.093,.026)],32)
    lathe('Brass',x,y,[(.0,.109),(.01,.111),(.015,.108)],32)
    lathe('Brass',x,y,[(.091,.035),(.1,.031),(.104,.013),(.121,.009)],16)
    for k in range(14):
        t=k*2*pi/14
        tube('Brass',[(x+cos(t)*r,y+sin(t)*r,z) for r,z in [(.109,.012),(.106,.04),(.094,.062),(.066,.082),(.027,.094)]],.0023,5,(sin(t),-cos(t),0))
    for du,d in [(.168,1.356),(-.145,1.417)]:
        qx,qy,_=wp(i+du,d,0)
        lathe('Glass',qx,qy,[(-.2298,.030),(-.226,.034),(-.205,.0355),(-.150,.0385),(-.1495,.0372),(-.170,.0362),(-.1705,.001)],28)
        lathe('Whisky',qx,qy,[(-.222,.0325),(-.205,.0345),(-.1930,.0352),(-.1925,.001)],28)
        lathe('Velvet',qx,qy,[(-.2305,.046),(-.2290,.047),(-.2275,.046)],28)
