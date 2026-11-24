import bpy,json,sys
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parent
face_names=['eyeBlinkLeft','eyeBlinkRight','browDownLeft','browDownRight']
report={'source_name':Path(bpy.data.filepath).name,'source_saved':False,'face_targets':{},'meshes':[]}
# Neutral materials keep this reference mesh independent of texture import settings.
for material in bpy.data.materials:
 material.use_nodes=True;material.node_tree.nodes.clear()
 p=material.node_tree.nodes.new('ShaderNodeBsdfPrincipled');o=material.node_tree.nodes.new('ShaderNodeOutputMaterial');material.node_tree.links.new(p.outputs['BSDF'],o.inputs['Surface'])
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
for obj in [o for o in bpy.data.objects if o.type=='MESH']:
 arm=next(m for m in obj.modifiers if m.type=='ARMATURE');arm.show_viewport=False;arm.show_render=False
 target=arm.object;volume=arm.use_deform_preserve_volume
 added=[]
 if obj.name=='Human':
  assert len(obj.data.vertices)==19158
  # MPFB targets use MakeHuman X/Y-up/Z coordinates; Blender is X/-Z/Y-up.
  for name in face_names:
   key=obj.shape_key_add(name=name,from_mix=False)
   basis=obj.data.shape_keys.key_blocks[0]
   for point,base in zip(key.data,basis.data):point.co=base.co
   for line in (root/(name+'.target')).read_text().splitlines():
    if not line or line.startswith('#'):continue
    index,x,y,z=line.split();i=int(index)
    # The source patient was converted from MakeHuman decimeters to Blender meters.
    key.data[i].co+=Vector((float(x),-float(z),float(y)))*0.1
   key.value=0;added.append(key)
 bpy.context.view_layer.update();graph=bpy.context.evaluated_depsgraph_get()
 mesh=bpy.data.meshes.new_from_object(obj.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph)
 morphs={}
 for key in added:
  key.value=1;bpy.context.view_layer.update();graph=bpy.context.evaluated_depsgraph_get()
  changed=bpy.data.meshes.new_from_object(obj.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph)
  assert len(changed.vertices)==len(mesh.vertices)
  morphs[key.name]=[v.co.copy() for v in changed.vertices]
  max_delta=max((a.co-b.co).length for a,b in zip(changed.vertices,mesh.vertices))
  report['face_targets'][key.name]={'max_local_delta':max_delta,'vertices':len(mesh.vertices),'target_unit_scale':0.1}
  assert 0<max_delta<.03
  bpy.data.meshes.remove(changed);key.value=0
 obj.modifiers.clear();obj.data=mesh;mesh.name=obj.name+'.FacialReference'
 if morphs:
  obj.shape_key_add(name='Basis')
  for name,positions in morphs.items():
   key=obj.shape_key_add(name=name)
   for v,p in zip(key.data,positions):v.co=p
   key.value=0
 # Preserve and normalize the original deformation weights.
 indices={g.index for g in obj.vertex_groups if g.name in rig.data.bones}
 for v in mesh.vertices:
  total=sum(g.weight for g in v.groups if g.group in indices);assert total>.99
  if abs(total-1)>1e-6:
   for group,weight in [(g.group,g.weight) for g in v.groups if g.group in indices]:obj.vertex_groups[group].add([v.index],weight/total,'REPLACE')
 a=obj.modifiers.new('Armature','ARMATURE');a.object=target;a.use_deform_preserve_volume=volume
 report['meshes'].append({'name':obj.name,'vertices':len(mesh.vertices),'shape_keys':list(morphs)})
bpy.context.view_layer.update();bpy.ops.object.select_all(action='DESELECT')
for obj in bpy.data.objects:
 if obj.type in {'MESH','ARMATURE'}:obj.select_set(True)
output=root/'TeamPatient_FacialReference.glb'
bpy.ops.export_scene.gltf(filepath=str(output),use_selection=True,export_animations=False,export_morph=True,export_skins=True,export_apply=False,export_all_influences=False)
report['bytes']=output.stat().st_size
(root/'facial-export-report.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report))
