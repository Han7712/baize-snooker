"""Coffered clubroom, suspension fixture, ceiling and woven rug."""
mat('Roof',(.055,.024,.012),.38)
mat('Rig',(.51,.30,.10),.32,.76)
mat('Diffuser',(1,.912,.795),.3,0,2.8)
mat('Rug',(.10,.019,.021),.9)
mat('Indigo',(.014,.043,.043),.89)
mat('Marquetry',(.29,.164,.068),.86)
# Upper crown, coffered ceiling and narrow stepped cornices.
block('Roof',(0,0,3.305),(8.51,10.45,.13))
def frame(m,cx,cy,x,y,w,z,h,f=0,k=1):
    for s in (-1,1):
        block(m,(cx+x*s,cy,z),(w,2*y-w,h),f,k)
        block(m,(cx,cy+y*s,z),(x*2+w,w,h),f,k)
for x in range(-3,4,2):
    for y in range(-4,5,2):
        frame('Roof',x,y,.884,.884,.11,3.165,.19,.013)
        frame('Rig',x,y,.82,.82,.018,3.123,.047,.004)
        frame('Roof',x,y,.77,.77,.08,3.189,.094,.008)
        frame('Rig',x,y,.694,.694,.011,3.23,.021)
        lathe('Roof',x,y,[(3.192,.19),(3.202,.224),(3.218,.224),(3.243,.237)],20)
        lathe('Rig',x,y,[(3.178,.145),(3.189,.157),(3.201,.166)],20)
        lathe('Roof',x,y,[(3.164,.09),(3.176,.132),(3.189,.132)],20)
for k in range(-4,5,2):
    block('Roof',(k,0,3.11),(.184,10.19,.271),.023,2)
    block('Rig',(k,0,2.978),(.046,10.18,.011),.004)
for k in range(-5,6,2):
    block('Roof',(0,k,3.11),(8.16,.189,.277),.023,2)
    block('Rig',(0,k,2.974),(8.137,.043,.01),.003)
for d,z,height,w,m in [(.19,2.797,.124,.18,'Roof'),(.28,2.853,.054,.067,'Rig'),(.30,2.927,.127,.221,'Roof'),(.365,3.014,.127,.153,'Roof'),(.46,3.083,.082,.064,'Rig')]:
    frame(m,0,0,4.15-d,5.1-d,w,z,height,.012)
frame('Strip',0,0,4.15-.335,5.1-.335,.018,2.752,.012)
frame('Roof',0,0,4.15-.362,5.1-.362,.014,2.764,.052,.002)
# Brass-framed opal tournament light. Suspension rods attach to crossbars.
block('Roof',(0,0,1.468),(1.311,3.218,.213),.048,4)
block('Roof',(0,0,1.562),(1.221,3.141,.068),.026,2)
for x in [-.42,0,.42]:
    block('Diffuser',(x,0,1.357),(.242,2.92,.034),.009,3)
    frame('Rig',x,0,.134,1.471,.024,1.36,.029,.005,2)
    for j in range(-3,4):
        block('Rig',(x,j*.374,1.337),(.259,.006,.007),.002)
for x,y,w,z,h in [(.632,1.59,.05,1.364,.037),(.656,1.614,.012,1.403,.011),(.661,1.619,.013,1.492,.017),(.64,1.596,.022,1.543,.031),(.608,1.561,.021,1.58,.024)]:
    frame('Rig',0,0,x,y,w,z,h,.003,2)
for s in (-1,1):
    for k in range(-13,14):
        x=k*.111
        if abs(k)>1:
            block('Rig',(s*.657,x,1.449),(.014,.011,.073),.003)
    for k in range(-5,6):
        block('Rig',(k*.105,s*1.61,1.449),(.011,.012,.073),.003)
    for z,r,m in [(1.44,.061,'Rig'),(1.44,.055,'Roof')]:
        rod(m,(s*.649,0,z),(s*(.673 if m=='Rig' else .678),0,z),r,24)
    for j in range(12):
        t=j*pi/6
        rod('Rig',(s*.68,.048*cos(t),1.44+.048*sin(t)),(s*.68,.018*cos(t),1.44+.018*sin(t)),.005,5,.001)
    for y in [-1,1]:
        x=s*.441
        for z,t,r,m in [(1.583,1.63,.077,'Rig'),(1.623,1.68,.041,'Roof'),(1.675,1.724,.032,'Rig'),(1.72,2.91,.013,'Rig'),(2.88,2.94,.041,'Rig'),(2.941,2.982,.081,'Rig')]:
            lathe(m,x,y,[(z,r*.92),(z+.006,r),(t-.006,r),(t,r*.83)],16)
        for z in [1.736,2.367,2.853]:
            lathe('Rig',x,y,[(z-.022,.017),(z-.008,.028),(z+.008,.028),(z+.022,.017)],12)
        tube('Rig',[(x,y,1.835),(x,y*1.025,1.733),(x,y*1.081,1.673),(x,y*1.154,1.63),(x,y*1.253,1.594)],.011,8,(1,0,0))
        tube('Rig',[(x,y,1.856),(x*.91,y,1.723),(x*.766,y,1.644),(x*.57,y,1.591)],.011,8,(0,1,0))

# Three-tone carpet. Stepped key border, fine piping, woven lozenge frieze and
# star rosettes. The top pile remains under the foot plates.
block('Rug',(0,0,-.823),(4.434,6.234,.011),.004,2)
for a,w,m in [(2.174,.072,'Indigo'),(2.198,.009,'Marquetry'),(2.145,.009,'Marquetry'),(2.029,.17,'Indigo'),(1.931,.009,'Marquetry'),(1.89,.018,'Indigo'),(1.851,.006,'Marquetry')]:
    frame(m,0,0,a,a+.9,w,-.8167,.0015)
def star(x,y,r,m,z,phase=0):
    pts=[]
    for i in range(16):
        a=i*pi/8+phase
        s=r*(.54 if i%2 else 1)
        pts.append((x+s*cos(a),y+s*sin(a)))
    solid(m,pts,z-.0007,z)
def field_strip(a,b,w,m,z):
    x,y=a;u,v=b
    scale=w*.5/sqrt((u-x)**2+(v-y)**2)
    dx=(y-v)*scale;dy=(u-x)*scale
    solid(m,[(x-dx,y-dy),(x+dx,y+dy),(u+dx,v+dy),(u-dx,v-dy)],z-.0008,z)
for sx in [-1,1]:
    for sy in [-1,1]:
        x=sx*2.027;y=sy*2.927
        star(x,y,.100,'Marquetry',-.8149)
        star(x,y,.072,'Rug',-.8144)
        star(x,y,.038,'Marquetry',-.8136)
    for end in (0,1):
        steps=20 if end else 30
        L=1.934 if end else 2.836
        def rugpoint(u,v):return (u,sx*(2.027+v+.9)) if end else (sx*(2.027+v),u)
        for j in range(steps):
            p=-L+j*2*L/steps;q=-L+(j+1)*2*L/steps
            for h in [-1,1]:
                tm=rugpoint((p+q)/2,h*.064)
                field_strip(rugpoint(p,0),tm,.008,'Marquetry',-.8146)
                field_strip(tm,rugpoint(q,0),.008,'Marquetry',-.8146)
            x,y=rugpoint((p+q)*.5,0)
            star(x,y,.046,'Rug',-.8148)
            star(x,y,.025,'Marquetry',-.8140)
# Four broad symmetrical rosettes mark shooting positions.
for s in (-1,1):
    for x,y in [(1.5*s,0),(0,2.411*s)]:
        for r,d,m,z in [(.284,.014,'Indigo',-.8161),(.271,.006,'Marquetry',-.8159),(.239,.007,'Indigo',-.816)]:
            arc(m,(x,y),r,d,0,2*pi-.0008,z-.001,z+.001-z,64)
        for j in range(16):
            t=j*pi/8
            star(x+.209*cos(t),y+.209*sin(t),.025,'Marquetry',-.8163)
        star(x,y,.197,'Indigo',-.8164)
        star(x,y,.145,'Marquetry',-.8156)
        star(x,y,.133,'Rug',-.8151)
        star(x,y,.072,'Indigo',-.8144)
        star(x,y,.037,'Marquetry',-.8139)
# High-level wall frieze.
for s in (-1,1):
    for xwall in (False,True):
        def pos(u,z,v):return (s*(4.15-v),u,z) if xwall else (u,s*(5.10-v),z)
        ext=5 if xwall else 4
        for z,v,w,h,m in [(2.415,.107,.103,.068,'Oak'),(2.462,.132,.012,.014,'Brass'),(2.672,.127,.03,.012,'Brass'),(2.722,.124,.084,.06,'Oak')]:
            block(m,pos(0,z,v),(w,ext*2,h) if xwall else (ext*2,w,h),.003)
        for j in range(-ext*3,ext*3):
            u=(j+.5)/3
            for k in [-1,1]:
                for f in [-1,1]:
                    rod('Brass',pos(u+.128*k,2.567,.09),pos(u,2.567+.076*f,.09),.004,5)
            rod('Oak',pos(u,2.567,.04),pos(u,2.567,.104),.04,8,.031)
            rod('Brass',pos(u,2.567,.104),pos(u,2.567,.119),.021,10,.016)
# Mechanical clock set into the central timber pilaster of the baulk wall.
def watch(u,v,z):return (u,-5.10+v,z+1.555)
for r,v0,v1,m in [(.458,.018,.149,'Oak'),(.431,.149,.165,'Rig'),(.414,.165,.177,'Iron'),(.405,.177,.201,'Brass'),(.384,.201,.208,'Oak'),(.373,.208,.212,'Panel')]:
    rod('Brass' if m=='Rig' else m,watch(0,v0,0),watch(0,v1,0),r,64)
for k in range(60):
    t=2*pi*k/60
    r=.288 if k%5==0 else .334
    rod('Brass',watch(r*sin(t),.217,r*cos(t)),watch(.355*sin(t),.217,.355*cos(t)),.009 if k%5==0 else .0035,6)
for a,r,w in [(-.98,.204,.016),(.843,.294,.011),(-2.76,.331,.003)]:
    rod('Brass',watch(-.041*sin(a),.23,-.041*cos(a)),watch(r*sin(a),.23,r*cos(a)),w,8,w*.55)
rod('Brass',watch(0,.224,0),watch(0,.253,0),.024,20)
# Gold geometric fans on either side of the clock.
for s in [-1,1]:
    for j in range(8):
        rod('Brass',watch(.392*s,.147,.024*j),watch((.656-.026*j)*s,.147,.094*j-.255),.005,6)
