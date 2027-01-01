"""Turns the accumulated solids into meshes, bakes the room's real light into them, exports.
COLOR_0.rgb  light from the room lamps, sqrt(value/ROOM)     COLOR_0.a  light from the canopy, sqrt(value/TABLE)
TEXCOORD_0   octahedral direction the light mostly comes from
TEXCOORD_1   x = grain axis (0,1,2) + random offset, y = edge wear 0..1.  Print: x = 4 + u, y = v"""
import numpy as np, time
from mathutils.bvhtree import BVHTree
ROOM,TABLE=4.0,3.0
t_=time.time()
def say(*a):print('[%.0fs]'%(time.time()-t_),*a,flush=True)
def reach(p):
    x,y,z=abs(p[0]),abs(p[1]),p[2]
    if x<1.3 and y<2.25 and -.79<z<.12:return .10 if z>-.05 else .14
    if z>2.5:return .40
    if z<-.78:return .17
    return .19
STEPS=[1,2,3,4,6,8,11,15,20,27,36,48,64]
objs=defaultdict(list)
for (material,bevel,steps),(verts,faces,tags) in groups.items():
    me=b.data.meshes.new(material);me.from_pydata(verts,[],faces);me.validate();me.update()
    for k,name in enumerate(('tag','wear')):
        me.attributes.new(name,'FLOAT','POINT').data.foreach_set('value',np.array([q[k] for q in tags],np.float32))
    bm=bmesh.new();bm.from_mesh(me)
    if steps!=9:bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    thin=2.2 if material in ('Brass','Iron','Net','Rig') else 1
    if steps!=9:
        # One direction at a time, so panels end up as full grids with points in the middle of the face.
        for axis in (0,0,0,1,1,1,2,2,2):   # large cut counts fail silently in Blender, so go in rounds
            want=defaultdict(list)
            for e in bm.edges:
                d=e.verts[1].co-e.verts[0].co;L=d.length
                if L<.02 or max(range(3),key=lambda k:abs(d[k]))!=axis:continue
                lim=reach((e.verts[0].co+e.verts[1].co)/2)*thin
                if L>lim*1.25:
                    n=L/lim-1;want[min((1,2,3,4,6,8),key=lambda q:abs(q-n))].append(e)
            for c,ed in sorted(want.items()):
                ed=[e for e in ed if e.is_valid]
                if ed:bmesh.ops.subdivide_edges(bm,edges=ed,cuts=c,use_grid_fill=True)
    bm.normal_update()
    for f in bm.faces:f.smooth=True
    for e in bm.edges:e.smooth=e.calc_face_angle(4)<(.95 if steps==9 else .78)
    bm.to_mesh(me);bm.free()
    ob=b.data.objects.new(material,me);scene.collection.objects.link(ob)
    me.materials.append(materials[material]);objs[material].append(ob)
    if bevel:
        mod=ob.modifiers.new('Mill','BEVEL');mod.width=bevel;mod.segments=steps;mod.harden_normals=True;mod.angle_limit=.61
        mod=ob.modifiers.new('Area','WEIGHTED_NORMAL');mod.keep_sharp=True
b.context.view_layer.update()
b.ops.object.select_all(action='SELECT');b.context.view_layer.objects.active=b.data.objects[0];b.ops.object.convert(target='MESH');b.ops.object.select_all(action='DESELECT')
final=[]
for name,items in objs.items():
    for ob in items:ob.select_set(True)
    b.context.view_layer.objects.active=items[0]
    if len(items)>1:b.ops.object.join()
    items[0].name=name;items[0].data.name=name;items[0].select_set(False);final.append(items[0])
say('solids',sum(len(o.data.vertices) for o in final),'vertices')
import hashlib
sig=hashlib.md5()
for o in final:
    v=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get('co',v);sig.update(v.round(3).tobytes())
    e=np.empty(len(o.data.edges)*2,np.int32);o.data.edges.foreach_get('vertices',e);v=v.reshape(-1,3);e=e.reshape(-1,2)
    if o.name not in ('Baize','Cushion','Chalk','Diffuser','WallLamp','Lamp','Strip'):
        L=np.linalg.norm(v[e[:,0]]-v[e[:,1]],axis=1);assert L.max()<1.6,(o.name,L.max(),v[e[L.argmax()]])
# ---- lights and bounce colours for the bake
def setmat(n,col,em=(0,0,0),k=0):
    p=materials[n].node_tree.nodes['Principled BSDF'].inputs
    p['Base Color'].default_value=(*col,1);p['Metallic'].default_value=0;p['Roughness'].default_value=.6;p['Specular IOR Level'].default_value=.2
    p['Emission Color'].default_value=(*em,1);p['Emission Strength'].default_value=k;materials[n].use_backface_culling=False
bounce=dict(Baize=(.015,.14,.047),Cushion=(.015,.14,.047),Walnut=(.16,.065,.025),WalnutLong=(.16,.065,.025),Foot=(.15,.06,.022),Oak=(.13,.058,.026),Brass=(.55,.38,.17),Gilt=(.5,.34,.14),Rig=(.45,.28,.11),Iron=(.08,.07,.06),
  Leather=(.14,.06,.025),Velvet=(.17,.022,.018),Panel=(.03,.085,.065),Parquet=(.17,.085,.038),Rug=(.14,.022,.022),Indigo=(.02,.06,.065),Marquetry=(.36,.22,.10),Roof=(.09,.045,.022),Chalk=(.5,.55,.42),Net=(.4,.33,.2),Pocket=(.01,.008,.007),
  Shadow=(.015,.013,.012),Slate=(.03,.035,.034),Print=(.55,.50,.38),Ivory=(.65,.6,.48),Glass=(.10,.12,.12),Whisky=(.45,.17,.03),Carpet=(.02,.02,.02))
LIGHT=dict(table=dict(Diffuser=((1,.935,.83),7.6)),room=dict(WallLamp=((1,.60,.29),9.5),Lamp=((1,.62,.32),6.5),Strip=((1,.60,.30),13)))
def light(group):
    for n in materials:
        em=LIGHT[group].get(n) if group else None
        setmat(n,bounce.get(n,(.3,.25,.2)),*(em or ((0,0,0),0)))
w_=b.data.worlds.new('dark');w_.use_nodes=True;w_.node_tree.nodes['Background'].inputs[1].default_value=0;scene.world=w_
scene.render.engine='CYCLES';c_=scene.cycles;c_.max_bounces=5;c_.diffuse_bounces=5;c_.caustics_reflective=c_.caustics_refractive=False;c_.sample_clamp_indirect=6
try:
    pr=b.context.preferences.addons['cycles'].preferences;pr.compute_device_type='METAL';pr.get_devices()
    for d in pr.devices:d.use=True
    c_.device='GPU';say('devices',[(d.name,d.type,d.use) for d in pr.devices])
except Exception as e:say('CPU bake',e)
skip={'Baize','Cushion','Chalk','Diffuser','WallLamp','Lamp','Strip'}
targets=[o for o in final if o.name not in skip]
data={}
fast='--fast' in sys.argv
sig.update(repr((LIGHT,bounce)).encode());sig=sig.hexdigest()
cache=src/'light.npz';store=dict(np.load(cache)) if cache.exists() else {}
reuse='sig' in store and str(store['sig'])==sig and (fast or int(store['samples'])>=256)
if reuse:
    for o in targets:
        for g in ('room','table'):data[o.name,g]=store[o.name+'|'+g]
    say('light reused from cache')
for group,samples in (() if reuse else (('room',48 if fast else 320),('table',48 if fast else 224))):
    light(group);c_.samples=samples
    b.ops.object.select_all(action='DESELECT')
    for o in targets:
        me=o.data
        if 'Light' not in me.color_attributes:me.color_attributes.new('Light','FLOAT_COLOR','POINT')
        me.color_attributes.active_color=me.color_attributes['Light'];o.select_set(True)
    b.context.view_layer.objects.active=targets[0]
    b.ops.object.bake(type='DIFFUSE',pass_filter={'DIRECT','INDIRECT'},target='VERTEX_COLORS')
    for o in targets:
        a=np.empty(len(o.data.vertices)*4,np.float32);o.data.color_attributes['Light'].data.foreach_get('color',a);data[o.name,group]=a.reshape(-1,4)[:,:3].copy()
    say('baked',group)
if not reuse:np.savez(cache,sig=sig,samples=48 if fast else 320,**{k[0]+'|'+k[1]:v for k,v in data.items()})
say('cache',sig)
# ---- vertices that ended up inside another solid see no light: fill them from their neighbours
allv=[];allf=[];n0=0
for o in final:
    me=o.data;v=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',v);v=v.reshape(-1,3);me.calc_loop_triangles()
    t=np.empty(len(me.loop_triangles)*3,np.int32);me.loop_triangles.foreach_get('vertices',t);allv.append(v);allf.append(t.reshape(-1,3)+n0);n0+=len(v)
tree=BVHTree.FromPolygons(np.concatenate(allv).tolist(),np.concatenate(allf).tolist(),all_triangles=True)
say('bvh')
lamps=[((s*.42,j*.584,1.34),1.07,True) for s in (-1,0,1) for j in (-2,-1,0,1,2)]
for sx in (-1,1):
    for i in (-4,-2,0,2,4):lamps+=[((sx*3.88,i,z),.42,False) for z in (.75,1.25)]
    for i in (-3,-1,1,3):lamps+=[((i,sx*4.83,z),.42,False) for z in (.75,1.25)]
    for i in (-2,2):lamps.append(((sx*2.858,i,.04),.10,False))
    for i in (-3,-1,1,3):lamps.append(((i,sx*3.808,.04),.10,False))
def octa(d):
    d=d/np.abs(d).sum(1,keepdims=True);f=d[:,2]<0;xy=d[:,:2].copy();s=np.where(xy>=0,1,-1);xy[f]=(1-np.abs(xy[f][:,::-1]))*s[f];return xy*.5+.5
def where(c):
    x,y,z=c[:,0],c[:,1],c[:,2];r=np.full(len(c),9)
    r[z>2.55]=1;r[(z>1.2)&(np.abs(x)<1.1)&(np.abs(y)<1.9)&(z<=3.0)]=2;r[z<-.79]=3;r[(np.abs(x)<1.3)&(np.abs(y)<2.3)&(z<.12)&(z>=-.822)]=4
    wall=r==9;ax=(4.15-np.abs(x))<(5.10-np.abs(y));r[wall&ax&(x>0)]=5;r[wall&ax&(x<0)]=6;r[wall&~ax&(y>0)]=7;r[wall&~ax&(y<0)]=8;return r
NAMES={1:'ceiling',2:'rig',3:'floor',4:'table',5:'east',6:'west',7:'top',8:'baulk'}
export=[];stats=[0,0];cut=0
for o in final:
    me=o.data;nv=len(me.vertices);co=np.empty(nv*3,np.float32);me.vertices.foreach_get('co',co);co=co.reshape(-1,3)
    no=np.empty(nv*3,np.float32);me.vertex_normals.foreach_get('vector',no);no=no.reshape(-1,3)
    tag=np.empty(nv,np.float32);me.attributes['tag'].data.foreach_get('value',tag);tv=np.empty(nv,np.float32);me.attributes['wear'].data.foreach_get('value',tv)
    e=np.empty(len(me.edges)*2,np.int32);me.edges.foreach_get('vertices',e);e=e.reshape(-1,2)
    d=co[e[:,1]]-co[e[:,0]];L=np.linalg.norm(d,axis=1)+1e-9;d/=L[:,None]
    bend=np.zeros(nv);cnt=np.zeros(nv);wt=np.clip(.03/L,0,1)
    np.add.at(bend,e[:,0],-(d*no[e[:,0]]).sum(1)*wt);np.add.at(bend,e[:,1],(d*no[e[:,1]]).sum(1)*wt);np.add.at(cnt,e[:,0],wt);np.add.at(cnt,e[:,1],wt)
    wear_=np.clip(bend/np.maximum(cnt,1e-6)*2.4,0,1)
    buried=np.zeros(nv,bool)
    if o.name in skip:rgb=np.zeros((nv,3));tab=np.zeros(nv)
    else:
        A=data[o.name,'room'].astype(np.float64);B=data[o.name,'table'].astype(np.float64)
        hid=np.zeros(nv,bool);cast=tree.ray_cast
        for i in range(nv):
            n=no[i];p=co[i]+n*6e-4;h=cast(p,n,.6)
            if h[0] is not None and h[1].x*n[0]+h[1].y*n[1]+h[1].z*n[2]>0:hid[i]=True
        stats[0]+=hid.sum();stats[1]+=nv;buried=hid.copy()
        both=np.concatenate([A,B],1);ok=(~hid).astype(float)
        same=((no[e[:,0]]*no[e[:,1]]).sum(1)>.5).astype(float)
        for _ in range(7):
            sm=np.zeros_like(both);w=np.zeros(nv)
            for a_,b_ in ((0,1),(1,0)):
                q=ok[e[:,b_]]*(.15+.85*same);np.add.at(sm,e[:,a_],both[e[:,b_]]*q[:,None]);np.add.at(w,e[:,a_],q)
            fix=(ok==0)&(w>0);both[fix]=sm[fix]/w[fix,None];ok[fix]=1
        sm=np.zeros_like(both);w=np.zeros(nv)
        for a_,b_ in ((0,1),(1,0)):np.add.at(sm,e[:,a_],both[e[:,b_]]*same[:,None]);np.add.at(w,e[:,a_],same)
        g=w>0;both[g]=both[g]*.6+.4*sm[g]/w[g,None]
        rgb=both[:,:3];tab=both[:,3:]@np.array([.3,.5,.2])/.9335
    # main light direction
    dirs=np.zeros((nv,3));amt=np.maximum(tab,0)
    for group in (True,False):
        acc=np.zeros((nv,3))
        for pos,k,is_table in lamps:
            if is_table!=group:continue
            v=np.array(pos,np.float32)-co;d2=(v*v).sum(1)+.01;v/=np.sqrt(d2)[:,None];f=k*np.maximum((v*no).sum(1),.02)/d2
            if group:f*=np.maximum(v[:,2],0)
            acc+=v*f[:,None]
        ln=np.linalg.norm(acc,axis=1)+1e-9;dirs+=acc/ln[:,None]*(amt if group else rgb.max(1))[:,None]
    dirs+=no*(1e-4+.15*(amt+rgb.max(1)))[:,None];dirs/=np.linalg.norm(dirs,axis=1)[:,None]
    # Blender (x,y,z) is game (x,z,-y)
    uv0=octa(np.stack([dirs[:,0],dirs[:,2],-dirs[:,1]],1))
    uv1=np.stack([tag,tv if o.name=='Print' else wear_],1)
    col=np.concatenate([np.sqrt(np.clip(rgb/ROOM,0,1)),np.sqrt(np.clip(tab/TABLE,0,1))[:,None]],1).astype(np.float32)
    me.calc_loop_triangles();m=len(me.loop_triangles);tri=np.empty(m*3,np.int32);me.loop_triangles.foreach_get('vertices',tri);lo=np.empty(m*3,np.int32);me.loop_triangles.foreach_get('loops',lo)
    cn=np.empty(len(me.loops)*3,np.float32);me.corner_normals.foreach_get('vector',cn);cn=cn.reshape(-1,3)[lo];tri=tri.reshape(-1,3)
    reg=where(co[tri].mean(1))
    # Drop a face only when its middle is buried as well, seen from both sides.
    for k in np.where(buried[tri].all(1))[0]:
        q=co[tri[k]];c=q.mean(0);g=np.cross(q[1]-q[0],q[2]-q[0]);g=g/(np.linalg.norm(g)+1e-12);inside=True
        for w_ in ((c*.98+q[0]*.02),(c*.3+q[0]*.7),(c*.3+q[1]*.7),(c*.3+q[2]*.7)):
            h=tree.ray_cast(w_+g*5e-4,g,.6)
            if h[0] is None or h[1].x*g[0]+h[1].y*g[1]+h[1].z*g[2]<=0:inside=False;break
        if inside:reg[k]=0;cut+=1
    for r in np.unique(reg):
        if r==0:continue
        pick=reg==r;f=tri[pick];used,inv=np.unique(f,return_inverse=True);inv=inv.reshape(-1,3)
        nm=b.data.meshes.new(o.name+'.'+NAMES.get(r,'x'));nm.from_pydata(co[used],[],inv);nm.materials.append(materials[o.name])
        nm.normals_split_custom_set(cn.reshape(-1,3,3)[pick].reshape(-1,3))
        fl=used[inv.ravel()]
        for nme,uv in (('Dir',uv0),('Tag',uv1)):
            q=uv[fl].copy();q[:,1]=1-q[:,1];nm.uv_layers.new(name=nme).data.foreach_set('uv',q.astype(np.float32).ravel())
        ca=nm.color_attributes.new('Light','FLOAT_COLOR','CORNER');ca.data.foreach_set('color',col[fl].ravel());nm.color_attributes.active_color=ca
        ob=b.data.objects.new(nm.name,nm);scene.collection.objects.link(ob);export.append(ob)
say('inside other solids: %d of %d vertices'%tuple(stats),'dropped',cut,'faces')
b.ops.object.select_all(action='DESELECT')
for o in export:o.select_set(True)
say('TRIANGLES',sum(len(o.data.polygons) for o in export),'meshes',len(export))
staged=src/'Club.glb'
b.ops.export_scene.gltf(filepath=str(staged),export_format='GLB',use_selection=True,export_vertex_color='ACTIVE',export_all_vertex_colors=False,export_active_vertex_color_when_no_material=True,export_yup=True,export_animations=False,export_cameras=False,export_lights=False,export_tangents=False)
light(None)
for n,(q,k) in {**LIGHT['table'],**LIGHT['room']}.items():setmat(n,bounce.get(n,(.3,.25,.2)),q,k)
for o in export:b.data.objects.remove(o)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(src/'Club.blend'),compress=True)
if '--publish' in sys.argv:os.replace(staged,src.parent.parent/'Game'/'Art'/'Club.glb')
say('done')
