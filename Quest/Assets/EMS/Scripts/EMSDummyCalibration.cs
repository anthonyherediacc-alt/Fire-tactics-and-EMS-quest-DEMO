using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
namespace EMS.Training {
 public sealed class EMSDummyCalibration:MonoBehaviour {
  public EMSTrainingController controller;
  public ARMeshManager meshes;
  public EMSDummyProfile profile;
  public string Status {get;private set;}="Assisted registration needs reviewed model landmarks and a meshing-capable device. Manual fit remains available.";
  readonly List<Vector3> captured=new List<Vector3>();
  PlacementMode previous;
  void Update(){if(controller&&controller.DemoMode)return;bool active=!Application.isEditor&&controller.Placement!=null&&controller.Placement.Mode==PlacementMode.DummyAlignment&&controller.Placement.Editing;
   if(meshes){active=active&&meshes.subsystem!=null;if(meshes.enabled!=active){meshes.enabled=active;if(!active)meshes.DestroyAllMeshes();}}
   if(controller.Placement!=null&&previous!=controller.Placement.Mode){Clear();previous=controller.Placement.Mode;}
  }
  public void Clear(){captured.Clear();Status="Aim at each named surface landmark; capture four fit points, then an independent sternum check. No floor-plane substitution.";}
  public void CaptureNext(){
   if(controller.Placement.Mode!=PlacementMode.DummyAlignment||!controller.Placement.Editing){Status="Enter Dummy Alignment preview first.";return;}
   if(!profile||!profile.modelLandmarksReviewed){Status="Review the digital model landmark coordinates in DummyProfile before assisted registration. Trainer measurements remain pending.";return;}
   if(profile.modelPoints==null||profile.modelPoints.Length!=5||profile.labels.Length!=5){Status="Profile needs four fit landmarks and one independent check.";return;}
   if(Application.isEditor||ARSession.state!=ARSessionState.SessionTracking||!meshes||meshes.subsystem==null){Status="Live surface meshing unavailable. Use manual fit; assisted calibration is not validated.";return;}
   var ray=controller.viewCamera.ViewportPointToRay(new Vector3(.5f,.5f));float nearest=4;Vector3 point=Vector3.zero;bool found=false;
   foreach(var mesh in meshes.meshes){var collider=mesh?mesh.GetComponent<MeshCollider>():null;if(collider&&collider.Raycast(ray,out var hit,nearest)){nearest=hit.distance;point=hit.point;found=true;}}
   if(!found){Status="No scanned 3D surface under reticle. Scan the actual landmark; a floor hit is not a body measurement.";return;}
   if(captured.Count==5)captured.Clear();captured.Add(point);
   if(captured.Count<5){Status=$"Captured {captured.Count}/5. Next: {profile.labels[captured.Count]}. Confirm the reticle is on the named body surface.";return;}
   var model=new Vector3[4];var world=new Vector3[4];for(int i=0;i<4;i++){model[i]=Vector3.Scale(profile.modelPoints[i],controller.Placement.AuthoredScale);world[i]=captured[i];}
   if(!EMSLandmarkFit.Solve(model,world,profile.fitMeasuredUniformScale,out var pose,out var scale,out var rms,out var max,out var error)){Status=error+". Clear and recapture.";return;}
   var independent=Vector3.Scale(profile.modelPoints[4],controller.Placement.AuthoredScale);
   float check=Vector3.Distance(captured[4],pose.position+pose.rotation*(independent*scale));
   Status=$"Fit RMS {rms*1000:0} mm · maximum {max*1000:0} mm · independent {check*1000:0} mm.";
   if(max>profile.maximumErrorMeters||check>profile.maximumErrorMeters||scale<.8f||scale>1.2f||Vector3.Dot(pose.rotation*Vector3.up,Vector3.up)<.5f){Status+=" Rejected: check labels, pose and measurements. One transform cannot fix limb proportions.";return;}
   controller.Placement.SetRegisteredPreview(pose,scale);Status+=" Preview ready. Inspect fit, then Place Patient. Physical validation still pending.";
  }
 }
}
