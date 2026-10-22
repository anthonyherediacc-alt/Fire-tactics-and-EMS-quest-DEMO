import argparse,json,struct
from pathlib import Path
parser=argparse.ArgumentParser(description='Validate a cleaned patient GLB; compare prior exports when available.')
parser.add_argument('--folder',type=Path,default=Path(__file__).resolve().parents[2]/'Builds'/'Patient')
folder=parser.parse_args().folder
assert (folder/'TeamPatient_AnimationReady.glb').is_file(),'Cleaned export not found'
for filename in ['TeamPatient.glb','TeamPatient_Rigged.glb','TeamPatient_AnimationReady.glb']:
 if not (folder/filename).is_file():continue
 data=(folder/filename).read_bytes()
 n=struct.unpack_from('<I',data,12)[0]
 doc=json.loads(data[20:20+n])
 print(filename,json.dumps({'meshes':[{ 'name':m.get('name'),'vertices':sum(doc['accessors'][p['attributes']['POSITION']]['count'] for p in m['primitives']),'triangles':sum(doc['accessors'][p['indices']]['count']//3 for p in m['primitives']),'has_skin':all('JOINTS_0' in p['attributes'] and 'WEIGHTS_0' in p['attributes'] for p in m['primitives']),'morph_targets':sum(len(p.get('targets',[])) for p in m['primitives'])} for m in doc['meshes']],'skins':len(doc.get('skins',[])),'skin_joints':[len(s['joints']) for s in doc.get('skins',[])]}))
 if filename.endswith('AnimationReady.glb'):
  assert len(doc['meshes'])==8 and len(doc['skins'])==1 and len(doc['skins'][0]['joints'])==160
  assert all('JOINTS_0' in p['attributes'] and 'WEIGHTS_0' in p['attributes'] and not p.get('targets') for m in doc['meshes'] for p in m['primitives'])
print('PASS: cleaned output retains all eight skinned meshes, one 160-joint skeleton, and no unbaked proportion morphs.')
