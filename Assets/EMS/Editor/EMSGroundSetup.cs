using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using EMS.Training;
public static class EMSGroundSetup
{
 const string Folder="Assets/EMS/GroundDemo";
 static T Asset<T>(string file,Func<T> factory) where T:UnityEngine.Object
 {var path=Folder+"/"+file;var a=AssetDatabase.LoadAssetAtPath<T>(path);if(a)return a;a=factory();AssetDatabase.CreateAsset(a,path);return a;}
 [MenuItem("EMS/Update Ground Demo")]
 public static string Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Exit Play mode before applying saved scene setup.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.isDirty)throw new Exception("Scene has unsaved changes. Save them before running setup; nothing was discarded.");
  var c=UnityEngine.Object.FindFirstObjectByType<EMSTrainingController>();
  if(!c||!c.patient)throw new Exception("Open Assets/EMS/Scenes/EMS_GSW_Training.unity first.");
  System.IO.Directory.CreateDirectory(Folder);
  var renderer=Asset("EMSRenderer.asset",()=>ScriptableObject.CreateInstance<UniversalRendererData>());
  if(!renderer.rendererFeatures.Any(f=>f is ARBackgroundRendererFeature))
  {var f=ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();f.name="AR camera background";AssetDatabase.AddObjectToAsset(f,renderer);renderer.rendererFeatures.Add(f);EditorUtility.SetDirty(renderer);}
  var pipeline=Asset("EMSUniversal.asset",()=>UniversalRenderPipelineAsset.Create(renderer));
  pipeline.msaaSampleCount=2;pipeline.supportsHDR=false;pipeline.renderScale=1;pipeline.shadowDistance=5;
  GraphicsSettings.defaultRenderPipeline=pipeline;
  int q=QualitySettings.GetQualityLevel();for(int i=0;i<QualitySettings.names.Length;i++){QualitySettings.SetQualityLevel(i,false);QualitySettings.renderPipeline=pipeline;}QualitySettings.SetQualityLevel(q,false);
  var cam=c.viewCamera.GetComponent<UniversalAdditionalCameraData>()??c.viewCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();cam.renderPostProcessing=false;cam.SetRenderer(0);
  c.viewCamera.GetComponent<ARCameraManager>().requestedLightEstimation=LightEstimation.AmbientIntensity|LightEstimation.AmbientColor;
  var lighting=c.GetComponent<EMSRoomLighting>()??c.gameObject.AddComponent<EMSRoomLighting>();lighting.cameraManager=c.viewCamera.GetComponent<ARCameraManager>();lighting.key=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
  var placement=c.GetComponent<EMSPlacement>()??c.gameObject.AddComponent<EMSPlacement>();
  placement.previewMaterial=Asset("Preview.mat",()=>new Material(Shader.Find("Universal Render Pipeline/Unlit")));
  placement.previewMaterial.SetFloat("_Surface",1);placement.previewMaterial.SetFloat("_SrcBlend",5);placement.previewMaterial.SetFloat("_DstBlend",10);placement.previewMaterial.SetFloat("_ZWrite",0);
  placement.previewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");placement.previewMaterial.renderQueue=3000;EditorUtility.SetDirty(placement.previewMaterial);
  placement.footprintMaterial=Asset("Footprint.mat",()=>new Material(Shader.Find("Universal Render Pipeline/Unlit")));
  c.scenarioProfile=Asset("Scenario.asset",()=>ScriptableObject.CreateInstance<EMSScenarioProfile>());
  var capabilities=c.GetComponent<EMSCapabilities>()??c.gameObject.AddComponent<EMSCapabilities>();capabilities.occlusion=c.viewCamera.GetComponent<AROcclusionManager>();
  var dummy=c.GetComponent<EMSDummyCalibration>()??c.gameObject.AddComponent<EMSDummyCalibration>();dummy.controller=c;
  dummy.profile=Asset("DummyProfile.asset",()=>ScriptableObject.CreateInstance<EMSDummyProfile>());
  var meshObject=c.raycasts.transform.Find("Dummy surface sampling");if(!meshObject){meshObject=new GameObject("Dummy surface sampling").transform;meshObject.SetParent(c.raycasts.transform,false);}
  var manager=meshObject.GetComponent<ARMeshManager>()??meshObject.gameObject.AddComponent<ARMeshManager>();manager.enabled=false;manager.density=.5f;manager.normals=false;manager.textureCoordinates=false;
  var meshPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/ScannedSurface.prefab");
  if(!meshPrefab){var temp=new GameObject("Scanned surface",typeof(MeshFilter),typeof(MeshCollider));meshPrefab=PrefabUtility.SaveAsPrefabAsset(temp,Folder+"/ScannedSurface.prefab");UnityEngine.Object.DestroyImmediate(temp);}
  manager.meshPrefab=meshPrefab.GetComponent<MeshFilter>();dummy.meshes=manager;
  var profile=Asset("Patient.asset",()=>ScriptableObject.CreateInstance<EMSPatientProfile>());
  var presentation=c.patient.GetComponent<EMSPatientPresentation>()??c.patient.gameObject.AddComponent<EMSPatientPresentation>();presentation.profile=profile;
  c.patient.name="PatientRoot";
  EMSRigSetup.Install(c);
  foreach(var anim in c.patient.GetComponentsInChildren<Animator>(true))anim.applyRootMotion=false;
  if(c.wound)c.wound.gameObject.SetActive(false); // replaced by a material wound and clothing opening
  foreach(var r in c.patient.GetComponentsInChildren<Renderer>())
  {
   if(r.transform==c.wound||r.name=="Development wound surface"||r.name=="Ground contact shading")continue;
   var mats=r.sharedMaterials;
   for(int i=0;i<mats.Length;i++)
   {
    var source=mats[i];string name=r.gameObject.name.Replace("/","_")+"-"+i;
    var color=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.color:Color.gray;
    var mat=Asset(name+".mat",()=>new Material(Shader.Find("EMS/PatientSurface")));
    if(mat.shader.name!="EMS/PatientSurface")mat.shader=Shader.Find("EMS/PatientSurface");
    if(r.name=="Human")color=new Color(.55f,.32f,.22f);else if(r.name.Contains("casualsuit"))color=new Color(.12f,.17f,.23f);else if(r.name.Contains("shoes")||r.name.Contains("short")||r.name.Contains("eyebrow"))color=new Color(.04f,.025f,.015f);
    mat.SetColor("_BaseColor",color);mat.SetFloat("_Clothing",r.name.Contains("casualsuit")?1:0);mat.SetFloat("_Skin",r.name=="Human"?1:0);mats[i]=mat;EditorUtility.SetDirty(mat);
   }
   r.sharedMaterials=mats;
  }
  // Author a localized chest blend shape on copied meshes; all ground contacts and the root remain fixed.
  foreach(var mf in c.patient.GetComponentsInChildren<MeshFilter>())
  {
   if(!(mf.name=="Human"||mf.name.Contains("casualsuit")))continue;
   if(mf.GetComponent<SkinnedMeshRenderer>())continue;
   string filename=mf.name+"-breathing.asset";
   var mesh=Asset(filename,()=>{
    var copy=UnityEngine.Object.Instantiate(mf.sharedMesh);var delta=new Vector3[copy.vertexCount];var v=copy.vertices;
    for(int i=0;i<v.Length;i++){
     var p=c.patient.InverseTransformPoint(mf.transform.TransformPoint(v[i]));
     float w=Mathf.Exp(-Mathf.Pow(p.x/.19f,4)-Mathf.Pow((p.z-.26f)/.19f,4))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.22f,p.y));
     delta[i]=mf.transform.InverseTransformVector(c.patient.TransformVector(Vector3.up*(.004f*w)));
    }
    copy.AddBlendShapeFrame("EMS_Breath",100,delta,new Vector3[v.Length],new Vector3[v.Length]);return copy;
   });
   var old=mf.GetComponent<MeshRenderer>();var materials=old.sharedMaterials;UnityEngine.Object.DestroyImmediate(old);var skin=mf.gameObject.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.sharedMaterials=materials;skin.localBounds=mesh.bounds;skin.updateWhenOffscreen=true;
   UnityEngine.Object.DestroyImmediate(mf);
  }
  if(!c.patient.Find("Development wound surface"))
  {
   var clothes=c.patient.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r=>r.name.Contains("casualsuit"));
   if(clothes){var patch=new GameObject("Development wound surface");patch.transform.SetParent(c.patient,false);patch.transform.position=clothes.transform.position;patch.transform.rotation=clothes.transform.rotation;patch.transform.localScale=clothes.transform.lossyScale;
    var r=patch.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=clothes.sharedMesh;r.bones=clothes.bones;r.rootBone=clothes.rootBone;r.localBounds=clothes.localBounds;r.updateWhenOffscreen=false;r.quality=SkinQuality.Bone4;
    var m=Asset("ExposedSurface.mat",()=>new Material(Shader.Find("EMS/PatientSurface")));m.SetFloat("_Skin",1);m.SetFloat("_Patch",1);m.SetColor("_BaseColor",new Color(.55f,.32f,.22f));r.sharedMaterial=m;EditorUtility.SetDirty(m);
   }
  }
  if(!c.patient.Find("Ground contact shading")){
   var shade=GameObject.CreatePrimitive(PrimitiveType.Quad);shade.name="Ground contact shading";shade.transform.SetParent(c.patient,false);
   shade.transform.localPosition=new Vector3(0,.002f,0);shade.transform.localRotation=Quaternion.Euler(90,0,0);shade.transform.localScale=new Vector3(1.4f,2,1);
   UnityEngine.Object.DestroyImmediate(shade.GetComponent<Collider>());
   shade.GetComponent<Renderer>().sharedMaterial=Asset("ContactShadow.mat",()=>new Material(Shader.Find("EMS/ContactShadow")));
   shade.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
  }
  // Only the preview floor uses an opaque floor material; it is disabled on iPhone.
  if(c.previewEnvironment)foreach(var r in c.previewEnvironment.GetComponentsInChildren<Renderer>())
  {var m=Asset("PreviewFloor.mat",()=>new Material(Shader.Find("Universal Render Pipeline/Lit")));m.SetColor("_BaseColor",new Color(.035f,.05f,.065f));r.sharedMaterial=m;}
  PrefabUtility.SaveAsPrefabAsset(c.patient.gameObject,Folder+"/Patient.prefab");
  PlayerSettings.iOS.cameraUsageDescription="View the room and place an EMS training patient on detected ground.";
  PlayerSettings.bundleVersion="0.4.1";
  EditorUtility.SetDirty(c);EditorUtility.SetDirty(profile);EditorUtility.SetDirty(pipeline);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return "Ground demo updated without recreating scene objects. URP 17.6, rigged patient prefab and restrained animation saved.";
 }
 [MenuItem("EMS/Export Ground Demo for iPhone")]
 public static void ExportIOS()
 {
  if(EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save the scene and exit Play before export.");
  var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/EMS/Scenes/EMS_GSW_Training.unity"},locationPathName="Builds/iOS-GroundDemo",target=BuildTarget.iOS,options=BuildOptions.None});
  if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("iOS export failed: "+r.summary.totalErrors+" errors");
 }
}



