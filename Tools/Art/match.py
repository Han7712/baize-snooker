"""Every cushion-nose vertex in Club.glb must lie on the outline the physics collides with."""
from pathlib import Path
import re, struct, json, sys
import numpy as np
here=Path(__file__).resolve().parent
T={k:float(v) for k,v in re.findall(r'const double (\w+) = (-?[\d.]+);',(here.parent.parent/'Game/Core/Table.cs').read_text())}
p=here/'Club.glb'
p=(p if p.exists() else here.parent.parent/'Game/Art/Club.glb').read_bytes()
n=struct.unpack('<I',p[12:16])[0];root=json.loads(p[20:20+n])
def pos(name):
    return np.concatenate([grab(m) for m in root['meshes'] if m['name'].split('.')[0]==name])
def grab(m):
    a=root['accessors'][m['primitives'][0]['attributes']['POSITION']];v=root['bufferViews'][a['bufferView']]
    return np.frombuffer(p,'<f4',offset=28+n+v.get('byteOffset',0)+a.get('byteOffset',0),count=a['count']*3).reshape(-1,3)
W,H=T['W'],T['H']
c=pos('Cushion');nose=c[np.abs(c[:,1]-.0335)<1e-4];x,y=np.abs(nose[:,0]),np.abs(nose[:,2])
def gap(px,py):
    best=abs(px-W) if T['MiddleGap']-1e-4<=py<=H-T['CornerGap']+1e-4 else 9
    if px<=W-T['CornerGap']+1e-4: best=min(best,abs(py-H))
    for cx,cy,j in [(W+T['CornerJaw'],H-T['CornerGap'],T['CornerJaw']),(W-T['CornerGap'],H+T['CornerJaw'],T['CornerJaw']),(W+T['MiddleJaw'],T['MiddleGap'],T['MiddleJaw'])]:
        best=min(best,abs(np.hypot(px-cx,py-cy)-j))
    return best
err=np.array([gap(a,b) for a,b in zip(x,y) if min(W+.064-a if a>W else 9,H+.064-b if b>H else 9)>0])
print(f'{len(err)} nose vertices, worst offset from physics {err.max()*1000:.3f} mm')
b=pos('Baize');top=b[np.abs(b[:,1])<2e-4];x,y=np.abs(top[:,0]),np.abs(top[:,2])
hc=np.hypot(x-W-T['CornerDropOut'],y-H-T['CornerDropOut'])-T['CornerDrop'];hm=np.hypot(x-W-T['MiddleDropOut'],y)-T['MiddleDrop']
print(f'bed edge clears the holes by {min(hc.min(),hm.min())*1000:.2f} mm (bevel 1.7)')
assert err.max()<5e-4 and min(hc.min(),hm.min())>-5e-4
print('Mesh and physics agree.')
