"""Load actual exported GLB and render critical camera views using temporary lights."""
import bpy as b,sys
from pathlib import Path
from mathutils import Vector
src=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
staged=src/'Club.glb'
if not staged.is_file():staged=src.parent.parent/'Game'/'Art'/'Club.glb'
b.ops.import_scene.gltf(filepath=str(staged))
S=b.context.scene;S.render.engine='CYCLES';S.cycles.samples=5
print('Roundtrip',len(S.objects),len(b.data.materials),sum(len(o.data.polygons) for o in S.objects if o.type=='MESH'))
for o in S.objects:print(o.name,tuple(round(q,5) for q in o.dimensions),len(o.data.polygons))
P=b.context.preferences.addons['cycles'].preferences;P.compute_device_type='METAL';P.refresh_devices()
for d in P.devices:d.use=(d.type=='METAL')
S.cycles.device='GPU';S.cycles.max_bounces=3;S.cycles.use_denoising=True
S.world=b.data.worlds.new("Room");S.world.color=(.075,.082,.1)
S.view_settings.view_transform='AgX';S.view_settings.look='AgX - Medium High Contrast'
S.render.resolution_percentage=100;S.render.image_settings.file_format="PNG"
S.view_settings.exposure=-1.72
def light(p,t,e,x,y,col=(1,.972,.92)):
    b.ops.object.light_add(type='AREA',location=p)
    o=b.context.object;o.data.energy=e;o.data.shape='RECTANGLE';o.data.size=x;o.data.size_y=y;o.data.color=col
    o.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler()
for p in [(1.7,-2.45,.845),(-1.7,2.45,.845),(-1.7,-2.45,.845),(1.7,2.45,.845)]:
    light(p,(0,0,-.438),58,1.5,1.5,(1,.692,.495))
for x in [-.41,.41]:light((x,0,1.28),(x,0,0),103,.17,3.28)
light((-2,1.5,1.45),(0,.4,0),38,.45,2,(.58,.74,1))
light((2.22,2.44,1.3),(0,.6,0),40,.31,1,(1,.56,.29))
light((0,-1,.8),(0,.3,0),22,2,.6,(1,.88,.78))
for x in [-3,-1,1,3]:
    light((x,-4.54,1),(x,-5.1,.79),16,.25,.5,(1,.37,.115))
    light((x,4.59,1),(x,5.1,.79),16,.25,.5,(1,.37,.115))
    light((x,4.57,1),(x,4.39,0),5,.25,.25,(1,.37,.115))
for y in [-4,-2,0,2,4]:
    light((-3.65,y,1),(-4.15,y,.79),16,.25,.5,(1,.37,.115))
    light((3.67,y,1),(4.15,y,.79),16,.25,.5,(1,.37,.115))
    light((3.57,y,1),(3.4,y,0),5,.25,.25,(1,.37,.115))
def preview(name,pos,target,f=42):
    b.ops.object.camera_add(location=pos);o=b.context.object;o.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    o.data.lens=f;o.data.clip_start=.005
    S.render.resolution_x,S.render.resolution_y=996,634
    S.camera=o;S.render.filepath=str(src/('review-'+name+'.png'));b.ops.render.render(write_still=True)
preview('orbit',(2.7,-3,.55),(0,0,-.092),25)
preview('plinth',(2.21,-2.76,-.495),(.74,-.85,-.363),30)
preview('ceiling',(2.56,-2.98,-.233),(0,0,1.312),25)
preview('look',(.07,-.43,.158),(.465,.6,.02),33)
preview('wide',(-2.45,-3.85,1.18),(0,0,.30),27)
for name in ['Roof','Rig','Diffuser']:b.data.objects[name].hide_render=True
preview('full',(0,-4.71,3.61),(0,-.31,0),39)
preview('corner',(.71,1.448,.419),(.889,1.7845,.006),45)
preview('side',(.42,-.20,.37),(.889,0,.02),57)
