"""The Practice Room - production geometry.
Run Blender -b --factory-startup --python-exit-code 1 -P Tools/Art/club.py
Coordinates in metres. Default export is staged in Tools/Art, use -- --publish for game.
"""
import bpy as b, bmesh, os, sys
from math import pi, sin, cos, asin, sqrt
from mathutils import Vector
from pathlib import Path
from collections import defaultdict
src=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
scene.unit_settings.system='METRIC'
materials={}
def mat(name, color, rough=.42, metal=0, emit=0):
    ma=b.data.materials.new(name); ma.use_nodes=True
    ma.diffuse_color=(*color,1);ma.use_backface_culling=True
    p=ma.node_tree.nodes.get('Principled BSDF').inputs
    p['Base Color'].default_value=(*color,1);p['Roughness'].default_value=rough;p['Metallic'].default_value=metal
    if emit:
        p['Emission Color'].default_value=(*color,1);p['Emission Strength'].default_value=emit
    materials[name]=ma
mat('Baize',(.004,.106,.036),.945)
mat('Cushion',(.003,.087,.026),.912)
mat('Chalk',(.28,.447,.27),.92)
for m in ('Walnut','WalnutLong'):mat(m,(.08,.026,.014),.24)
mat('Brass',(.51,.31,.105),.27,.8)
mat('Leather',(.29,.141,.056),.47)
mat('Net',(.326,.277,.183),.8)
mat('Pocket',(.009,.005,.003),.92)
mat('Panel',(.013,.031,.029),.58)
mat('Oak',(.054,.016,.01),.33)
mat('Velvet',(.093,.012,.01),.74)
mat('Iron',(.042,.041,.036),.31,.64)
mat('Shadow',(.005,.004,.005),.78)
mat('Carpet',(.018,.017,.019),.83)
mat('Lamp',(1,.396,.105),.25,0,1.3)
mat('WallLamp',(1,.47,.192),.25,0,3.2)
mat('Glass',(.04,.087,.071),.13,.65)
mat('Strip',(1,.6,.3),.25,0,2)
mat('Parquet',(.10,.045,.02),.4)
mat('Slate',(.03,.034,.034),.7)
mat('Print',(.5,.46,.38),.6)
mat('Gilt',(.45,.30,.12),.35)
mat('Whisky',(.35,.12,.02),.1)
mat('Ivory',(.62,.57,.46),.4)

# Accumulate solids in batches. Different profiles retain their own bevel widths.
groups=defaultdict(lambda: ([],[],[]))
import random,json
rnd=random.Random(4)
PARTS={i['id']:i for s in json.loads((src/'parts.json').read_text())['sections'].values() for i in s['items']}
def poly(m,verts,faces,w=0,steps=2,uv=None):
    # Every solid is its own piece of timber: a random offset into the figure, and grain along its length.
    vv,ff,tag=groups[(m,w,steps)]; n=len(vv)
    span=[max(v[k] for v in verts)-min(v[k] for v in verts) for k in range(3)]
    axis=max(range(3),key=lambda k:span[k]);r=rnd.random()*.98+.01
    if steps==9:
        # Single-sided sheet on a wall: face the middle of the room.
        t=Vector((0,0,0))
        for f in faces:
            p0=Vector(verts[f[0]])
            for i in range(1,len(f)-1):t+=(Vector(verts[f[i]])-p0).cross(Vector(verts[f[i+1]])-p0)
        mid_=sum((Vector(v) for v in verts),Vector((0,0,0)))/len(verts)
        if t.x*-mid_.x+t.y*-mid_.y<0:faces=[tuple(reversed(f)) for f in faces]
    tag.extend(uv if uv else [(axis+r,0)]*len(verts))
    vv.extend(verts);ff.extend(tuple(n+i for i in row) for row in faces)
def loft(m,levels,w=0,steps=2):
    n=len(levels[0]);L=len(levels)
    assert all(len(a)==n for a in levels)
    ff=[list(range(n))[::-1],list(range(n*(L-1),n*L))]
    for j in range(L-1):
        for i in range(n):
            a=j*n+i;c=j*n+(i+1)%n
            ff.append((a,c,c+n,a+n))
    poly(m,[v for row in levels for v in row],ff,w,steps)
def solid(m,xy,low,high,w=0,steps=2):
    loft(m,[[(x,y,z) for x,y in xy] for z in (low,high)],w,steps)
def block(m,p,d,w=0,steps=2):
    assert min(d)>0, (m,p,d)
    x,y,z=p;u,v,h=[a*.5 for a in d]
    solid(m,[(x-u,y-v),(x+u,y-v),(x+u,y+v),(x-u,y+v)],z-h,z+h,w,steps)
def lathe(m,x,y,pr,n=20):
    loft(m,[[(x+r*cos(i*2*pi/n),y+r*sin(i*2*pi/n),z) for i in range(n)] for z,r in pr])
def rod(m,p,q,r,n=8,r1=None):
    v=Vector(q)-Vector(p);u=v.orthogonal().normalized();t=v.normalized().cross(u)
    loft(m,[[tuple(Vector(pos)+R*(u*cos(i*2*pi/n)+t*sin(i*2*pi/n))) for i in range(n)] for pos,R in [(p,r),(q,r1 or r)]])
def arc(m,center,r,d,a,t,z,h,n=24,w=0):
    x,y=center
    pts=[(x+R*cos(a+(t-a)*i/n),y+R*sin(a+(t-a)*i/n)) for R,K in [(r,range(n+1)),(r+d,range(n,-1,-1))] for i in K]
    solid(m,pts,z,z+h,w)

exec((src/"finishing.py").read_text())
# Pocket and cushion sizes come from the physics source, never from numbers typed here.
import re
T={k:float(v) for k,v in re.findall(r'const double (\w+) = (-?[\d.]+);',(src.parent.parent/'Game'/'Core'/'Table.cs').read_text())}
W,H=T['W'],T['H']
M,C=T['MiddleBack'],T['CornerBack']
# Playable baize extends under cushion noses, clipped accurately to all six mouths.
skirt=.031
p=[]
for i,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
    x,y=W*sx,H*sy
    if i%2==0:
        o,r=T['MiddleDropOut'],T['MiddleDrop'];a=asin((skirt-o)/r)
        for j in range(49):
            t=1.5*pi+a-(pi+2*a)*j/48
            p.append((sx*(W+o+r*cos(t)),sx*r*sin(t)))
    o,r=T['CornerDropOut'],T['CornerDrop'];a=asin((skirt-o)/r)
    for j in range(49):
        t=1.5*pi+pi*i/2+a-(pi/2+2*a)*j/48
        p.append((x+sx*o+r*cos(t),y+sy*o+r*sin(t)))
solid('Baize',p,-.035,0,.0017,3)
block('Shadow',(0,0,-.113),(W*2-.102,H*2-.115,.154),.011)
baulk=.737-H
block('Chalk',(0,baulk,.00009),(2*W,.00145,.00016))
arc('Chalk',(0,baulk),.2913,.0014,pi,2*pi,.00003,.00013,120)
for x,y in [(0,H-.324),(0,H*.5),(0,0),(0,baulk),(.292,baulk),(-.292,baulk)]:
    lathe('Chalk',x,y,[(.00017,.0057),(.00024,.0057)],32)
# Rails. Nose begins at the physical boundary and is rounded in both planes.
for sx in [-1,1]:
  for sy in [-1,1]:
    for end in (False,True):
        if end and sx<0: continue
        point=lambda a,b:(a,sy*(H+b)) if end else (sx*(W+b),sy*a)
        def rail(m,l,r,d,bottom,top,width,w=0,k=2):
            x,y=point((l+r)*.5,d)
            block(m,(x,y,(bottom+top)*.5),(r-l,width,top-bottom) if end else (width,r-l,top-bottom),w,k)
        cg,cj,mg,mj=T['CornerGap'],T['CornerJaw'],T['MiddleGap'],T['MiddleJaw']
        lo,hi=(-W+cg,W-cg) if end else (mg,H-cg)
        jl,jh=(cj,cj) if end else (mj,cj)
        BACK=.066
        rows=[]
        for dz,inset in [(-.004,.015),(.027,.0012),(.0335,0),(.0350,.0005),(.0363,.0025),(.0371,.006),(.03765,.010)]:
            def tip(J):
                r=J-inset
                t0=asin((J-BACK)/r) if J>BACK else 0
                arc_=[(r*cos(t0+(pi/2-t0)*j/28),J-r*sin(t0+(pi/2-t0)*j/28)) for j in range(29)]
                return [(arc_[0][0],BACK)]+arc_
            pts=[(lo-u,d) for u,d in tip(jl)]+[(hi+u,d) for u,d in reversed(tip(jh))]
            rows.append([(*point(a,d),dz) for a,d in pts])
        loft('Cushion',rows)
        # Timber and leather keep their own joints, independent of the rubber.
        lo,hi=(-W+.076,W-.076) if end else (.054,H-.076)
        wood='Walnut' if end else 'WalnutLong'
        mill(wood,point,lo,hi)
        rail('Pocket',lo,hi,.054,-.012,.0376,.0022,.0006)
        rail('Brass',lo,hi,.065,.0389,.03916,.0015)
        rail('Brass',lo,hi,.069,.0389,.03914,.00067)
        rail('Brass',lo,hi,.125,.0389,.03914,.00097)
        rail('Brass',lo,hi,.094,-.027,-.021,.08,.0015)
        rail('Pocket',lo,hi,.093,-.041,-.027,.074,.002)
        rail(wood,lo,hi,.078,-.173,-.04,.094,.008,3)
        rail('Brass',lo,hi,.125,-.152,-.148,.0015)
        rail(wood,lo,hi,.07,-.194,-.173,.079,.005)
        rail('Pocket',lo,hi,.032,-.19,-.002,.028)
        for center in (lo+.065,hi-.065):
            x,y=point(center,.098)
            lathe('Brass',x,y,[(.0388,.0055),(.0396,.0055),(.0399,.005)],20)
            rail('Pocket',center-.0034,center+.0034,.098,.0399,.04005,.00085)
    # Leather caps, bevelled brass castings, seams, net threads, and lining.
    for middle in ([False,True] if sy>0 else [False]):
        x,y=sx*W,0 if middle else sy*H
        ang=0 if sx==1 else pi
        if not middle:ang+=sx*sy*pi/4
        r=M if middle else C
        def pt(t,R,z):return (x+R*cos(t),y+R*sin(t),z)
        # Trim to the ends of the adjoining outer rails.
        def cap(m,inner,extent,l,h,w=0):
            stop=.0538 if middle else .0758
            line=[]
            for rad,rev in [(inner,False),(extent,True)]:
                if middle:
                    d=asin(min(.76 if rad<.07 else .998,stop/rad)) if rad>stop else pi*.5
                else:d=pi*.25+asin(min(.998,stop/rad)) if rad>stop else pi*.75-.08
                for i in (range(40,-1,-1) if rev else range(41)):
                    u=ang-d+2*d*i/40
                    line.append(pt(u,rad,0)[:2])
            if not middle:
                for d,idx in ((1,41),(-1,0)):
                    # Rounded wings tie leather to the tapered ends of the cushion.
                    for j in range(3):
                        u=ang+d*(2.20-j*.104)
                        line.insert(idx+j if idx else 0,pt(u,.071+j*.0035,0)[:2])
            solid(m,line,l,h,w,3)
        if middle:
            arc('Pocket',(x,y),r,.018,ang-1.17,ang+1.17,-.058,.071,34)
        cap('Pocket',r-.0001,.119,-.059,.019,.001)
        pocket_trim(middle,pt,r,ang)
        cap('Brass',r+.003,.15,-.025,-.005,0)
        cap('Pocket',r+.001,.144,-.033,-.025,.0014)
        # Concave dark liner covering underside of pocket. Diamond cord pattern.
        arc('Pocket',(x,y),r+.002,.007,0,2*pi-.001,-.213,.179,44)
        lathe('Shadow',x,y,[(-.214,r+.005),(-.209,r+.005)],32)
        braided(pt,r)
exec((src/'cabinet.py').read_text(),globals().copy())
exec((src/'architecture.py').read_text(),globals().copy())
exec((src/'room.py').read_text())
exec((src/'bake.py').read_text())
