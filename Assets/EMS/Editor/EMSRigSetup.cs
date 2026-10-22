using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using EMS.Training;
// All scene/prefab changes go through Editor APIs. Original imported assets remain untouched.
public static class EMSRigSetup
{
 public const string ModelName="Patient — animated team model";
 const string Folder="Assets/EMS/GroundDemo/";
 public static void Install(EMSTrainingController c)
 {
  var model=c.patient.Find(ModelName);
  if(!model)
  {
   var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EMS/Models/TeamPatient/TeamPatient_AnimationReady.glb");
   if(!source)throw new Exception("Rigged team GLB must finish importing first.");
   var old=c.patient.Find("Patient — team model");if(old)old.gameObject.SetActive(false);
   var patch=c.patient.Find("Development wound surface");if(patch)UnityEngine.Object.DestroyImmediate(patch.gameObject);
   model=UnityEngine.Object.Instantiate(source,c.patient).transform;model.name=ModelName;
   model.localPosition=Vector3.zero;model.localRotation=Quaternion.Euler(0,180,0)*Quaternion.Euler(-90,0,0);model.localScale=Vector3.one;
   foreach(var a in model.GetComponentsInChildren<Animator>()){a.applyRootMotion=false;a.enabled=false;}
   // Aim the existing deformation bones; no replacement rig or automatic weight generation.
   foreach(string side in new[]{"L","R"})
   {
    float x=side=="L"?1:-1;
    Aim(model,c.patient,"upperarm01."+side,new Vector3(x*.24f,0,-1));
    Aim(model,c.patient,"lowerarm01."+side,new Vector3(x*.08f,.025f,-1));
    Aim(model,c.patient,"wrist."+side,new Vector3(x*.08f,0,-1));
   }
   var bounds=BoundsOf(model,c.patient);model.localScale=Vector3.one*(1.75f/bounds.size.z);
   bounds=BoundsOf(model,c.patient);model.localPosition+=new Vector3(-bounds.center.x,-bounds.min.y+.003f,-bounds.center.z);
   c.patientSurface=null; // The old static collider no longer describes the animated mesh.
  }
  foreach(var s in model.GetComponentsInChildren<SkinnedMeshRenderer>())
  {
   // Preserve weights and bind poses. Add localized breathing only to copied meshes.
   if(s.name=="Human"||s.name.Contains("casualsuit"))
   {
    string path=Folder+"RigClean-"+s.name+".asset";
    var copy=AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if(!copy){copy=UnityEngine.Object.Instantiate(s.sharedMesh);copy.name="Rigged "+s.name;
     var baked=new Mesh();s.BakeMesh(baked);var v=baked.vertices;var delta=new Vector3[v.Length];
     for(int i=0;i<v.Length;i++){
      var p=c.patient.InverseTransformPoint(s.transform.TransformPoint(v[i]));
      float w=Mathf.Exp(-Mathf.Pow(p.x/.19f,4)-Mathf.Pow((p.z-.26f)/.19f,4))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.22f,p.y));
      delta[i]=s.transform.InverseTransformVector(c.patient.TransformVector(Vector3.up*(.004f*w)));
     }
     copy.AddBlendShapeFrame("EMS_Breath",100,delta,new Vector3[v.Length],new Vector3[v.Length]);AssetDatabase.CreateAsset(copy,path);UnityEngine.Object.DestroyImmediate(baked);
    }
    s.sharedMesh=copy;
   }
   s.quality=SkinQuality.Bone4;s.updateWhenOffscreen=false;
   // Conservative local culling bounds include all restrained poses without per-frame bounds work.
   var boundMesh=new Mesh();s.BakeMesh(boundMesh);var b=boundMesh.bounds;b.Expand(.15f);s.localBounds=b;UnityEngine.Object.DestroyImmediate(boundMesh);
  }
  var motion=c.patient.GetComponent<EMSPatientRigMotion>()??c.patient.gameObject.AddComponent<EMSPatientRigMotion>();
  motion.Bind(model);
 }
 static void Aim(Transform model,Transform patient,string name,Vector3 direction)
 {
  var bone=model.GetComponentsInChildren<Transform>().First(t=>t.name==name);
  bone.rotation=Quaternion.FromToRotation(bone.up,patient.TransformDirection(direction.normalized))*bone.rotation;
 }
 static Bounds BoundsOf(Transform model,Transform root)
 {
  bool first=true;Bounds bounds=default;
  foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>()){
   var mesh=new Mesh();skin.BakeMesh(mesh);
   foreach(var v in mesh.vertices){var p=root.InverseTransformPoint(skin.transform.TransformPoint(v));if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}
   UnityEngine.Object.DestroyImmediate(mesh);
  }
  return bounds;
 }
}


