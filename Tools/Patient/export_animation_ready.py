import argparse,bpy,json,sys
from pathlib import Path
parser=argparse.ArgumentParser(description='Bake patient shape and mask modifiers while retaining the armature.')
parser.add_argument('--output',type=Path,default=Path(__file__).resolve().parents[2]/'Builds'/'Patient')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
out=args.output.resolve()
out.mkdir(parents=True,exist_ok=True)
report={'source':bpy.data.filepath,'original_saved':False,'meshes':[]}
colors={'body':(.55,.32,.22,1),'casual':(.12,.17,.23,1),'shoe':(.035,.03,.025,1),'short':(.035,.018,.01,1),'eyebrow':(.035,.018,.01,1),'teeth':(.75,.71,.6,1),'tongue':(.4,.08,.1,1),'high-poly':(.16,.09,.04,1)}
for material in bpy.data.materials:
 material.use_nodes=True
 material.node_tree.nodes.clear()
 principled=material.node_tree.nodes.new('ShaderNodeBsdfPrincipled')
 output=material.node_tree.nodes.new('ShaderNodeOutputMaterial')
 material.node_tree.links.new(principled.outputs['BSDF'],output.inputs['Surface'])
 principled.inputs['Base Color'].default_value=next((v for k,v in colors.items() if k in material.name),(.4,.3,.25,1))
 principled.inputs['Roughness'].default_value=.8
rigs=[o for o in bpy.data.objects if o.type=='ARMATURE']
assert len(rigs)==1,'Expected one patient armature'
rig=rigs[0]
rig_names=set(b.name for b in rig.data.bones)
report['skeleton']={'name':rig.name,'bones':len(rig.data.bones),'pose_position':rig.data.pose_position}
for obj in [o for o in bpy.data.objects if o.type=='MESH']:
 before={'name':obj.name,'source_vertices':len(obj.data.vertices),'source_shapes':len(obj.data.shape_keys.key_blocks) if obj.data.shape_keys else 0,'modifiers':[{'name':m.name,'type':m.type,'levels':getattr(m,'levels',None)} for m in obj.modifiers]}
 armatures=[m for m in obj.modifiers if m.type=='ARMATURE']
 assert len(armatures)==1, obj.name+' needs one armature'
 arm=armatures[0]
 target=arm.object
 preserve_volume=arm.use_deform_preserve_volume
 arm.show_viewport=False
 arm.show_render=False
 bpy.context.view_layer.update()
 graph=bpy.context.evaluated_depsgraph_get()
 evaluated=obj.evaluated_get(graph)
 # Evaluation bakes the shape keys and mask/subdivision stack. Armature is
 # disabled so vertices remain in bind space rather than being posed twice.
 mesh=bpy.data.meshes.new_from_object(evaluated,preserve_all_data_layers=True,depsgraph=graph)
 mesh.name=obj.name+'.AnimationReady'
 obj.modifiers.clear()
 obj.data=mesh
 assert obj.data.shape_keys is None
 # The evaluated deform layer keeps each vertex's group indices. Group names
 # remain on the original object, including groups used by the mask modifiers.
 weighted_indices={g.index for g in obj.vertex_groups if g.name in rig_names}
 weight_sums=[sum(g.weight for g in v.groups if g.group in weighted_indices) for v in mesh.vertices]
 assert weight_sums and min(weight_sums)>.99,obj.name+' has unweighted evaluated vertices'
 before['original_skin_weight_range']=[min(weight_sums),max(weight_sums)]
 for vertex,total in zip(mesh.vertices,weight_sums):
  if abs(total-1)>1e-6:
   for group_index,weight in [(g.group,g.weight) for g in vertex.groups if g.group in weighted_indices]:
    obj.vertex_groups[group_index].add([vertex.index],weight/total,'REPLACE')
 weight_sums=[sum(g.weight for g in v.groups if g.group in weighted_indices) for v in mesh.vertices]
 assert max(weight_sums)<1.01,obj.name+' has unnormalized evaluated skin weights'
 arm=obj.modifiers.new(name='Armature',type='ARMATURE')
 arm.object=target
 arm.use_deform_preserve_volume=preserve_volume
 arm.show_viewport=True
 arm.show_render=True
 mesh.calc_loop_triangles()
 before.update(evaluated_vertices=len(mesh.vertices),triangles=len(mesh.loop_triangles),groups=len(obj.vertex_groups),min_skin_weight=min(weight_sums),max_skin_weight=max(weight_sums),skin_bones=len({g.group for v in mesh.vertices for g in v.groups if g.group in weighted_indices and g.weight>0}))
 report['meshes'].append(before)
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT')
for obj in bpy.data.objects:
 if obj.type in {'MESH','ARMATURE'}:obj.select_set(True)
path=out/'TeamPatient_AnimationReady.glb'
bpy.ops.export_scene.gltf(filepath=str(path),use_selection=True,export_animations=False,export_morph=False,export_skins=True,export_apply=False,export_all_influences=False)
report['export']=str(path)
report['bytes']=path.stat().st_size
(out/'TeamPatient_AnimationReady.report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('ANIMATION_READY_REPORT='+json.dumps(report))

