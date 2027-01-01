"""Tournament table cabinetry. All dimensions in metres."""
mat('Foot',(.13,.039,.015),.26)
# Subframe: the slate rest and the eight major leg blocks are continuous.
block('Foot',(0,0,-.164),(1.806,3.514,.115),.014,3)
for x in [-.788,.788]:
    block('WalnutLong',(x,0,-.235),(.192,3.435,.116),.011,3)
for y in [-1.615,-.54,.54,1.615]:
    block('Walnut',(0,y,-.244),(1.765,.195,.10),.012,3)
for s in (-1,1):
    for long in [False,True]:
        d=.788 if long else 1.615
        v=[-1.615,-.54,.54,1.615] if long else [-.788,.788]
        def pl(a,b,z):return (s*(d+b),a,z) if long else (a,s*(d+b),z)
        def panel(m,a,w,b,h,z,t,bevel=0,n=2):
            block(m,pl(a,b,z),(h,w,t) if long else (w,h,t),bevel,n)
        def stud(m,a,b,z,r,th,n=12):
            rod(m,pl(a,b,z),pl(a,b+th,z),r,n,r*.83)
        length=2*v[-1]+.218
        wood='WalnutLong' if long else 'Walnut'
        panel(wood,0,length,.09,.06,-.209,.148,.006,3)
        panel('Brass',0,length,.118,.009,-.224,.007,.002)
        panel('Pocket',0,length,.118,.008,-.235,.007,.002)
        # Three raised panels running between adjacent capitals.
        for a,b in zip(v,v[1:]):
            u=(a+b)/2; w=b-a-.258
            panel('Pocket',u,w,.118,.027,-.276,.102,.008)
            panel(wood,u,w-.021,.133,.014,-.275,.086,.006,3)
            panel(wood,u,w-.054,.142,.018,-.275,.055,.007,3)
            for sign in (-1,1):
                panel('Brass',u,w-.043,.14,.004,-.275+sign*.034,.003)
                panel('Brass',u+sign*(w-.045)*.5,.003,.14,.004,-.275,.067)
            panel(wood,u,w+.027,.12,.061,-.329,.036,.008,3)
            panel('Brass',u,w-.012,.148,.006,-.331,.004,.001)
            panel('Foot',u,w+.037,.078,.082,-.343,.023,.005,3)
            # Scalloped apron brackets and skived brass tracery.
            for side in (-1,1):
                def wp(t,dep,z):return pl(u+side*(w*.5-t),dep,z)
                shape=[(-.008,-.339),(.215,-.339)]
                for i in range(15):
                    q=i/14
                    shape.append((.207*(1-q),-.354-.088*q**3.2))
                loft('Foot',[[wp(t,dep,z) for t,z in shape] for dep in [.045,.128]],.003)
                rod('Brass',wp(.028,.130,-.374),wp(.028,.137,-.374),.012,10,.010)
                tube('Brass',[wp(.192*(1-i/12),.1285,-.345-.073*(i/12)**3.2) for i in range(13)],.002,5,(1,0,0) if long else (0,1,0))
            # Engraved navette center hardware with a three dimensional starburst.
            for side in [-1,1]:
                stud('Brass',u+w*.40*side,.146,-.275,.011,.009)
                stud('Pocket',u+w*.40*side,.155,-.275,.004,.002)
                for k in (-1,1):
                    rod('Brass',pl(u,.153,-.275+k*.022),pl(u+side*.108,.153,-.275),.00185,6)
                rod('Brass',pl(u+.108*side,.153,-.275),pl(u+.175*side,.153,-.275),.002,6)
            stud('Brass',u,.149,-.275,.024,.007,24)
            stud('Pocket',u,.156,-.275,.017,.002,24)
            for k in range(8):
                t=k*pi/4
                rod('Brass',pl(u,.158,-.275),pl(u+.015*cos(t),.158,-.275+.015*sin(t)),.004,5,.0006)
        for a in v:
            panel('Foot',a,.218,.116,.07,-.277,.127,.014,3)
            panel('Brass',a,.171,.152,.007,-.277,.095,.002)
            panel('Foot',a,.157,.158,.013,-.277,.086,.005)
            stud('Brass',a,.161,-.277,.035,.010,20)
            stud('Iron',a,.171,-.277,.028,.004,20)
            for j in range(8):
                t=j*pi*.25
                stud('Brass',a+.018*cos(t),.173,-.277+.018*sin(t),.007,.009,8)
            stud('Brass',a,.174,-.277,.01,.014)
        # Upper cushion rail frieze and captive bolt hardware.
        dep=.226 if long else .2945
        for k in ([-.90,.90] if long else [0]):
            L=1.633 if long else 1.565
            panel('Pocket',k,L,dep,.008,-.097,.071,.003)
            panel(wood,k,L-.011,dep+.006,.011,-.097,.061,.004)
            for sign in (-1,1):
                panel('Brass',k,L-.032,dep+.012,.003,-.097+.024*sign,.0025)
            for j in range(-2,3):
                x=k+j*.33
                stud('Brass',x,dep+.012,-.097,.015,.007,16)
                stud('Iron',x,dep+.019,-.097,.010,.006,16)
                stud('Brass',x,dep+.025,-.097,.006,.002,8)

# Deeply fluted balusters, with turned capitals and broad ogee feet.
for x in [-.788,.788]:
  for y in [-1.615,-.54,.54,1.615]:
    block('Foot',(x,y,-.277),(.267,.267,.163),.025,3)
    block('Foot',(x,y,-.35),(.278,.278,.028),.007,3)
    block('Brass',(x,y,-.363),(.255,.255,.008),.003,2)
    def ring(m,z,r,w):
        lathe(m,x,y,[(z-w*.5,r-.004),(z-w*.27,r),(z+w*.27,r),(z+w*.5,r-.004)],36)
    lathe('Foot',x,y,[(-.816,.132),(-.802,.138),(-.79,.138),(-.78,.132),(-.774,.126),
      (-.766,.124),(-.76,.127),(-.754,.13),(-.744,.129),(-.734,.117),(-.722,.099),
      (-.708,.085),(-.694,.081),(-.683,.081),(-.676,.086),(-.671,.094),(-.66,.098),(-.651,.093),(-.644,.082),
      (-.635,.078),(-.572,.072),(-.547,.076),(-.53,.084),(-.52,.096),(-.503,.111),
      (-.486,.117),(-.471,.116),(-.458,.11),(-.441,.094),(-.433,.094),(-.42,.103),(-.412,.12),
      (-.397,.125),(-.385,.121),(-.378,.107),(-.371,.108),(-.359,.127)],48)
    for z,r,w,m in [(-.81,.145,.018,'Brass'),(-.788,.139,.007,'Iron'),(-.764,.129,.008,'Brass'),(-.688,.089,.011,'Brass'),
                (-.651,.096,.008,'Iron'),(-.634,.083,.008,'Brass'),(-.532,.085,.007,'Brass'),(-.443,.101,.012,'Brass'),
                (-.416,.124,.010,'Iron'),(-.38,.124,.012,'Brass')]:
        ring(m,z,r,w)
    for j in range(20):
        t=j*pi/10
        def point(r,z):return (x+r*cos(t),y+r*sin(t),z)
        # Convex reeding pressed into the central drum and upper melon.
        def reed(points):
            rows=[]
            for z,r,w in points:
                rows.append([(x+(r+w*.56*cos(a))*cos(t)-w*sin(a)*sin(t),y+(r+w*.56*cos(a))*sin(t)+w*sin(a)*cos(t),z) for a in (i*pi/4 for i in range(8))])
            loft('Foot',rows)
        reed([(-.637,.076,.004),(-.628,.0778,.010),(-.576,.072,.0095),(-.549,.075,.010),(-.533,.082,.004)])
        reed([(-.524,.086,.006),(-.502,.111,.013),(-.482,.117,.0158),(-.466,.115,.014),(-.45,.102,.005)])
        rod('Brass',point(.105,-.729),point(.113,-.734),.0045,5)

# Six independent ball collectors, each with a pair of descending rails.
for sx in [-1,1]:
  for sy in [-1,0,1]:
    if sy:
        a=sx*.94; b=sy*1.827
        center=[(a,b,-.179),(sx*1.008,sy*1.83,-.195),(sx*1.058,sy*1.806,-.208),
          (sx*1.081,sy*1.75,-.217),(sx*1.081,sy*1.45,-.24),(sx*1.081,sy*1.229,-.257),
          (sx*1.081,sy*1.209,-.253),(sx*1.081,sy*1.201,-.234),(sx*1.081,sy*1.199,-.205)]
        ysign=sy
    else:
        center=[(sx*.935,0,-.179),(sx*1.008,0,-.195),(sx*1.058,-.023,-.208),
          (sx*1.081,-.081,-.217),(sx*1.081,-.364,-.24),(sx*1.081,-.579,-.257),
          (sx*1.081,-.599,-.253),(sx*1.081,-.607,-.234),(sx*1.081,-.61,-.205)]
        ysign=1
    for d in [-1,1]:
        path=[]
        for j,(x,y,z) in enumerate(center):
            t=min(1,j/3)*pi*.5
            path.append((x+sx*d*.021*sin(t),y+ysign*d*.021*cos(t),z))
        tube('Iron',path,.006,8,(1,.04,.14))
        rod('Brass',path[-2],path[-1],.0068,12)
    for j in (3,5):
        x,y,z=center[j]
        tube('Brass',[(x+sx*.029,y,z-.004),(x+sx*.029,y,z-.013),(x-sx*.113,y,z-.013),(x-sx*.117,y,z+.01),(x-sx*.117,y,-.159)],.0055,8,(0,1,0))
    # Net sleeve extends from the top lip to the bent runner entrance.
    x,y=sx*W,sy*H
    for j in range(20):
        for direction in [-1,1]:
            def cord(n):
                t=(j+direction*n*.5)*pi/10
                u=max(0,(n-4)/4)
                r=.078-.019*u+.001*direction*cos(n*pi)
                return (x+sx*.043*u+r*cos(t),y+.018*sy*u+r*sin(t),-.045-.0185*n)
            tube('Net',[cord(n) for n in range(9)],.0022,5,(0,1,0))
    for z,r in [(-.109,.079),(-.056,.079)]:
        tube('Net',[(x+r*cos(i*pi/16),y+r*sin(i*pi/16),z) for i in range(33)],.0022,5)
    for j in range(10):
        t=.2*pi*j
        r=.078
        rod('Leather',(x+r*cos(t),y+r*sin(t),-.038),(x+r*cos(t),y+r*sin(t),-.059),.004,6)
