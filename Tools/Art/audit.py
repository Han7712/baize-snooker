"""Numerical UV-independent GLB audit. Run under a NumPy host interpreter."""
from pathlib import Path
import struct, json
import numpy as np
p=Path('Club.glb') if Path('Club.glb').exists() else Path('../../Game/Art/Club.glb')
p=p.read_bytes()
n=struct.unpack('<I',p[12:16])[0]; root=json.loads(p[20:20+n])
def fetch(i):
    a=root['accessors'][i];view=root['bufferViews'][a['bufferView']]
    return np.frombuffer(p, {5126:'<f4',5125:'<u4',5123:'<u2',5121:'<u1'}[a['componentType']],offset=28+n+view.get('byteOffset',0)+a.get('byteOffset',0),count=a['count']*{'VEC3':3,'SCALAR':1,'VEC4':4}[a['type']]).reshape((a['count'],-1))
counts=[]
footprints=set()
for m in root['meshes']:
 a=m['primitives'][0]
 p0=fetch(a['attributes']['POSITION'])
 nm=fetch(a['attributes']['NORMAL'])
 ix=fetch(a['indices']).reshape((-1,3))
 v=p0[ix]
 nrm=nm[ix].mean(axis=1)
 nf=np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0])
 vol=(nf*v[:,0]).sum()/6
 neg=((nf*nrm).sum(axis=1)<0).sum()
 print(m['name'],round(float(vol),6),len(ix),neg, a['attributes'].keys())
 assert vol>0 and neg==0 and np.all(np.isfinite(nm))
 counts.append(len(ix))
 x,y,z=p0.T
 inside=(np.abs(x)<.887)&(np.abs(z)<1.7825)&(y>.001)&(y<1.21)
 assert not np.any(inside), ('Unexpected protrusion inside the playing area',m['name'])
 if m['name']=='Brass':
    for cx in [-.788,.788]:
      for b in [-1.615,-.54,.54,1.615]:
        near=((x-cx)**2+(z-b)**2 < .15**2) & (y<-.8175)
        assert np.count_nonzero(near)>20,(cx,b)
        footprints.add((cx,b))
 if m['name']=='Diffuser':
    assert abs(y.min()-1.34)<.0001
    assert np.isclose(z.max(),1.46)

 if neg: print(v[(nf*nrm).sum(axis=1)<0].mean(axis=1)[:10])
 for key in a['attributes']:
    if 'COLOR' in key:
        a0=fetch(a['attributes'][key])
        print(key,a0.min(),a0.max(),a0.mean())
 if m['name']=='Baize':print('Top normals',nm[np.where(p0[:,1]>=-.00001)[0]].mean(axis=0))

print('Checked',len(footprints),'foot plates.',len(counts),'meshes.',sum(counts),'triangles.')
