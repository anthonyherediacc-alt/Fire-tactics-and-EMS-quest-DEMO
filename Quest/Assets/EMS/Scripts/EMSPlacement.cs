using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
namespace EMS.Training
{
 public enum PlacementMode { GroundPlacement, DummyAlignment }
 public enum PlacementPhase { Scanning, Preview, CreatingAnchor, Locked, Recovering, PlacementRequired }
 // Owns placement only. Scenario reset deliberately never calls this component.
 public sealed class EMSPlacement : MonoBehaviour
 {
  public EMSTrainingController owner;
  public Material previewMaterial,footprintMaterial;
  public PlacementMode Mode {get;private set;}
  public PlacementPhase Phase {get;private set;}=PlacementPhase.Scanning;
  public string Message {get;private set;}="Scan a flat ground area. No dummy is required.";
  public bool HasPlacement {get;private set;}
  public int Revision {get;private set;}
  public bool Editing {get;private set;}=true;
  public bool ValidPreview {get;private set;}
  public bool Fits {get;private set;}
  public bool FloorClassified {get;private set;}
  public string SurfaceSource {get;private set;}="Scanning floor";
  public Vector2 MeasuredFloorMeters {get;private set;}
  public bool CanPlace=>ValidPreview&&!Busy&&(owner.DemoMode||registered||Fits)&&(!owner.HeadsetMode||!owner.QuestRoom||owner.QuestRoom.CanPreview)&&(owner.DesktopPreview||ARSession.state==ARSessionState.SessionTracking)&&(!floors||floors.MetricScale);
  public bool UsingFloorReference=>floorReferencePreview;
  public string MeasurementText=>owner.DesktopPreview?"Editor preview · no room measurement":floorReferencePreview?"Headset-calibrated floor · room extent not measured":MeasuredFloorMeters.x>0?$"{(owner.HeadsetMode?"Mapped floor":"Scanned floor")} ~{MeasuredFloorMeters.x:0.0} x {MeasuredFloorMeters.y:0.0} m":"Floor extent not measured yet";
  public bool Ready => HasPlacement&&!Editing&&Tracking;
  #if UNITY_EDITOR
  public Func<Task<ARAnchor>> AnchorFactoryForTests;
  public bool? TrackingForTests;
  #endif
  public bool Tracking {
   get {
   #if UNITY_EDITOR
    if(TrackingForTests.HasValue)return TrackingForTests.Value;
   #endif
   return (!owner.HeadsetMode||!owner.QuestControls||owner.QuestControls.HasFocus) && (owner.DesktopPreview || (ARSession.state==ARSessionState.SessionTracking && activeAnchor && owner.anchors.GetAnchor(activeAnchor.trackableId)==activeAnchor && activeAnchor.trackingState==TrackingState.Tracking));
   }
  }
  public bool Busy => Phase==PlacementPhase.CreatingAnchor;
  public float Heading, Height, OffsetX, OffsetZ, Scale=1;
  ARAnchor activeAnchor;
  ARPlane selectedPlane;
  ARPlaneManager planes;
  EMSFloorDetection floors;
  GameObject ghost;
  LineRenderer footprint;
  readonly List<Material> ghostMaterials=new List<Material>();
  readonly List<ARRaycastHit> hits=new List<ARRaycastHit>();
  readonly List<RaycastResult> uiHits=new List<RaycastResult>();
  readonly Vector2[] footprintCorners=new Vector2[4];
  static readonly Vector3[] bodyCorners={new Vector3(-.6f,0,-.9f),new Vector3(.6f,0,-.9f),new Vector3(.6f,0,.9f),new Vector3(-.6f,0,.9f)};
  Pose candidate;
  Vector3 authoredScale;
  public Vector3 AuthoredScale=>authoredScale;
  bool registered;
  int generation;
  bool pointerHeld, failed;
  bool meshPreview,floorReferencePreview;
  float nextScan;
  public void Initialize(EMSTrainingController controller)
  {
   owner=controller;planes=owner.raycasts.GetComponent<ARPlaneManager>();floors=owner.GetComponent<EMSFloorDetection>();authoredScale=owner.patient.localScale;
   ghost=Instantiate(owner.patient.gameObject);ghost.name="Placement preview";ghost.transform.SetParent(null);
   foreach(var b in ghost.GetComponentsInChildren<MonoBehaviour>(true))b.enabled=false;
   foreach(var c in ghost.GetComponentsInChildren<Collider>(true))c.enabled=false;
   foreach(var r in ghost.GetComponentsInChildren<Renderer>(true))
   {
    if(r.name=="Ground contact shading"||r.name=="Development wound surface"){r.enabled=false;continue;}
    var mats=r.sharedMaterials;
    for(int i=0;i<mats.Length;i++)
    {
     var m=new Material(previewMaterial);
     m.color=new Color(.15f,.8f,.7f,.25f);
     if(m.HasProperty("_Surface")){m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;}
     ghostMaterials.Add(m);mats[i]=m;
    }
    r.sharedMaterials=mats;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   footprint=new GameObject("Patient footprint").AddComponent<LineRenderer>();footprint.transform.SetParent(ghost.transform,false);
   footprint.useWorldSpace=false;footprint.loop=true;footprint.positionCount=4;footprint.widthMultiplier=.008f;
   footprint.SetPositions(new[]{new Vector3(-.6f,.004f,-.9f),new Vector3(.6f,.004f,-.9f),new Vector3(.6f,.004f,.9f),new Vector3(-.6f,.004f,.9f)});
   var line=new Material(footprintMaterial);line.color=Color.cyan;ghostMaterials.Add(line);footprint.sharedMaterial=line;
   ghost.SetActive(false);owner.patient.gameObject.SetActive(false);
   if(owner.DesktopPreview)PreviewAt(new Vector2(Screen.width*.5f,Screen.height*.5f));
  }
  bool OverUI(Vector2 point)
  {
   if(!EventSystem.current)return false;
   uiHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},uiHits);return uiHits.Count>0;
  }
  void Update()
  {
   if(!owner)return;
   if(HasPlacement)
   {
    if(!Tracking){owner.Case.Pause();owner.patient.gameObject.SetActive(false);if(!Busy)Phase=PlacementPhase.Recovering;Message="Tracking limited. Slowly rescan the original area; placement is retained. Reposition explicitly if recovery fails.";}
    else {owner.patient.gameObject.SetActive(true);if(!Editing&&!Busy){Phase=PlacementPhase.Locked;Message=Mode==PlacementMode.GroundPlacement?"Placed / Locked — current AR session only.":"Manual dummy alignment locked. Fit and selective occlusion require physical validation.";}}
   }
   if(!Editing||Busy)return;
   if(owner.StationInputBlocked){pointerHeld=false;return;}
   if(!owner.DesktopPreview&&ARSession.state!=ARSessionState.SessionTracking){ghost.SetActive(false);ValidPreview=false;MeasuredFloorMeters=Vector2.zero;Message=TrackingInstruction();SurfaceSource=ARSession.state.ToString();return;}
   if(!owner.DesktopPreview&&floors&&!floors.MetricScale){ValidPreview=false;ghost.SetActive(false);Message="AR scale is invalid. A meter-scale XR origin is required.";return;}
   if(Phase==PlacementPhase.Recovering)Phase=ValidPreview?PlacementPhase.Preview:PlacementPhase.Scanning;
   var p=owner.HeadsetMode?null:Pointer.current;
   if(p!=null)
   {
    if(p.press.wasPressedThisFrame)pointerHeld=!OverUI(p.position.ReadValue());
    if(pointerHeld&&p.press.isPressed)PreviewAt(p.position.ReadValue());
    if(p.press.wasReleasedThisFrame)pointerHeld=false;
   }
   if(!owner.HeadsetMode&&(!ValidPreview||owner.DemoMode)&&!pointerHeld&&(p==null||!p.press.isPressed)&&Time.unscaledTime>=nextScan)
   {nextScan=Time.unscaledTime+.12f;PreviewAt(new Vector2(Screen.width*.5f,Screen.height*.5f));}
   RefreshPreviewPose();
  }
  void RefreshPreviewPose()
  {
   if(!ValidPreview)return;
   {
    ghost.transform.SetPositionAndRotation(candidate.position+Vector3.up*(Mode==PlacementMode.DummyAlignment?Height:0)+new Vector3(OffsetX,0,OffsetZ),candidate.rotation*Quaternion.Euler(0,Heading,0));
    ghost.transform.localScale=authoredScale*(Mode==PlacementMode.DummyAlignment?Scale:1);
    Fits=registered||owner.DesktopPreview||(!meshPreview&&FootprintFits());
    string clearance=null;if(owner.HeadsetMode&&owner.QuestRoom&&!owner.QuestRoom.FootprintClear(new Pose(ghost.transform.position,ghost.transform.rotation),out clearance))Fits=false;
    footprint.startColor=footprint.endColor=Fits?Color.cyan:new Color(1,.65f,.1f);footprint.sharedMaterial.color=footprint.startColor;
    if(owner.HeadsetMode&&owner.QuestControls&&owner.QuestControls.BareHandsActive)Message=Fits?"Pinch to place the patient.":"Aim at clear floor, then pinch to place.";
    else if(owner.HeadsetMode)Message=Fits?"Pull index trigger to place. Thumbstick turns the patient.":floorReferencePreview?"Headset floor height. Check clear space, then pull index trigger.":clearance!=null&&clearance.StartsWith("Patient overlaps")?"Mapped obstacle nearby. Choose clear space; trigger confirms.":"Body extends beyond mapped area. Check clear space; trigger confirms.";
    else if(!failed&&!registered)Message=(Mode==PlacementMode.GroundPlacement?"Ground preview. ":"Dummy setup: manual alignment; no automatic recognition. ")+(Fits?"Detected area fits the body. ":"Ground patch is smaller than the body. Scan a larger area. ")+"Drag outside UI to move; adjust heading, then Place Patient.";
   }
  }
  public void PreviewAt(Vector2 screen)=>PreviewRay(owner.viewCamera.ScreenPointToRay(screen));
  public void PreviewRay(Ray ray)
  {
   if(Busy||!Editing)return;failed=false;registered=false;
   FloorClassified=false;meshPreview=floorReferencePreview=false;selectedPlane=null;MeasuredFloorMeters=Vector2.zero;
   if(owner.DesktopPreview){candidate=new Pose(Vector3.zero,Quaternion.identity);ValidPreview=true;SurfaceSource=owner.HeadsetMode?"Editor floor · room scan requires Quest":"Editor floor · LiDAR requires iPhone";}
   else
   {
    if(ARSession.state!=ARSessionState.SessionTracking)return;
    ValidPreview=false;
    int bestRank=int.MaxValue;
    
    if(owner.raycasts.Raycast(ray,hits,TrackableType.PlaneWithinPolygon))foreach(var hit in hits)
    {
     var plane=planes.GetPlane(hit.trackableId);
     if(!plane||plane.alignment!=PlaneAlignment.HorizontalUp||plane.trackingState!=TrackingState.Tracking)continue;
     if(!EMSFloorDetection.MayBeFloor(plane.classifications))continue;
     if(owner.HeadsetMode&&!EMSFloorDetection.IsFloor(plane.classifications))continue;
     bool classified=EMSFloorDetection.IsFloor(plane.classifications),lidarFloor=false;
     if(floors&&floors.TryClassifySurface(ray,hit.distance+.12f,out var label,out var meshHit))
     {
      if(EMSFloorDetection.IsKnownNonFloor(label))continue;
      lidarFloor=label==XRMeshClassification.Floor&&Vector3.Distance(meshHit.point,hit.pose.position)<.12f&&Vector3.Dot(meshHit.normal,Vector3.up)>.85f;
      classified|=lidarFloor;
     }
     int rank=classified?0:1;if(rank>=bestRank)continue;bestRank=rank;
     selectedPlane=plane;candidate=hit.pose;ValidPreview=true;FloorClassified=classified;
     MeasuredFloorMeters=plane.size;
     SurfaceSource=owner.HeadsetMode?(classified?"Quest mapped floor":"Quest plane · confirm this is floor"):lidarFloor?"LiDAR floor + tracked plane":classified?"ARKit classified floor":"Camera plane · confirm this is the floor";
    }
    // A classified LiDAR floor point is usable before ARKit has consolidated a
    // large plane polygon. It receives its own world anchor on confirmation.
    if(!ValidPreview&&!owner.HeadsetMode&&floors&&floors.TryClassifySurface(ray,6f,out var floorLabel,out var floorHit)&&floorLabel==XRMeshClassification.Floor&&Vector3.Dot(floorHit.normal,Vector3.up)>.85f)
    {
     selectedPlane=null;candidate=new Pose(floorHit.point,Quaternion.identity);meshPreview=true;ValidPreview=FloorClassified=true;SurfaceSource="LiDAR classified floor";
    }
    if(!ValidPreview&&owner.HeadsetMode&&owner.QuestRoom&&owner.QuestRoom.TryFloorReference(ray,out var floorPose))
    {
     candidate=floorPose;floorReferencePreview=ValidPreview=true;SurfaceSource="Quest calibrated floor reference";
    }
    if(ValidPreview&&owner.DemoMode)
    {
     var forward=Vector3.ProjectOnPlane(owner.viewCamera.transform.forward,Vector3.up);
     if(owner.HeadsetMode)candidate.rotation=Quaternion.identity;
     else if(forward.sqrMagnitude>.01f)candidate.rotation=Quaternion.LookRotation(forward,Vector3.up);
     if(meshPreview&&floors.TryGetMeasuredFloorSpan(candidate,out var span))MeasuredFloorMeters=span;
    }
   }
   RefreshPreviewPose();ghost.SetActive(ValidPreview);Phase=ValidPreview?PlacementPhase.Preview:PlacementPhase.Scanning;
   if(!ValidPreview)Message=owner.HeadsetMode?(owner.QuestControls?owner.QuestControls.FloorMessage:"Point a controller at the mapped floor."):"No upward-facing ground at this point. Move slowly and scan a larger floor area.";
  }
  string TrackingInstruction()
  {
   if(owner.HeadsetMode)return owner.QuestControls?owner.QuestControls.FloorMessage:"Starting headset tracking.";
   if(!Application.HasUserAuthorization(UserAuthorization.WebCam))return "Allow camera access for EMS AR Preview in iPhone Settings.";
   if(ARSession.state==ARSessionState.Unsupported)return "AR tracking is unavailable on this device.";
   switch(ARSession.notTrackingReason)
   {
    case NotTrackingReason.InsufficientLight:return "More light is needed. Scan a well-lit floor edge.";
    case NotTrackingReason.InsufficientFeatures:return "Scan a floor edge or textured area to establish tracking.";
    case NotTrackingReason.ExcessiveMotion:return "Move the phone more slowly to establish tracking.";
    case NotTrackingReason.CameraUnavailable:return "The camera is unavailable. Return to the app and allow access.";
    case NotTrackingReason.Relocalizing:return "Rescan the original area to recover tracking.";
    default:return "Starting AR tracking. Hold the phone steady, then scan the floor.";
   }
  }
  bool FootprintFits()
  {
   if(!selectedPlane)return false;
   while(selectedPlane.subsumedBy)selectedPlane=selectedPlane.subsumedBy;
   for(int n=0;n<4;n++)
   {
    var q=selectedPlane.transform.InverseTransformPoint(ghost.transform.TransformPoint(bodyCorners[n]));footprintCorners[n]=new Vector2(q.x,q.z);
   }
   return BoundaryContainsFootprint(selectedPlane.boundary,footprintCorners);
  }
  public static bool BoundaryContainsFootprint(Unity.Collections.NativeArray<Vector2> boundary,Vector2[] corners)
  {
   if(!boundary.IsCreated||boundary.Length<3||corners==null||corners.Length!=4)return false;
   float Cross(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
   foreach(var q in corners)
   {
    bool inside=false,onEdge=false;
    for(int i=0,j=boundary.Length-1;i<boundary.Length;j=i++)
    {
     var a=boundary[j];var b=boundary[i];
     if(Mathf.Abs(Cross(a,b,q))<.00001f&&Vector2.Dot(q-a,q-b)<=.00001f)onEdge=true;
     if((a.y>q.y)!=(b.y>q.y)&&q.x<(b.x-a.x)*(q.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
    }
    if(!inside&&!onEdge)return false;
   }
   // Corner-only tests miss concave notches crossing the patient's side.
   for(int n=0;n<4;n++)for(int i=0,j=boundary.Length-1;i<boundary.Length;j=i++)
   {
    var a=corners[n];var b=corners[(n+1)%4];var c=boundary[j];var d=boundary[i];
    if(Cross(a,b,c)*Cross(a,b,d)<-.00000001f&&Cross(c,d,a)*Cross(c,d,b)<-.00000001f)return false;
   }
   return true;
  }
  public void SetRegisteredPreview(Pose pose,float scale)
  {
   if(Mode!=PlacementMode.DummyAlignment||Busy||!Editing)return;
   candidate=pose;Scale=scale;Heading=Height=OffsetX=OffsetZ=0;registered=true;ValidPreview=Fits=true;Phase=PlacementPhase.Preview;
   ghost.transform.SetPositionAndRotation(pose.position,pose.rotation);ghost.transform.localScale=authoredScale*scale;ghost.SetActive(true);
   Message="Measured registration preview. Inspect fit, then Place Patient. Independent physical validation pending.";
  }
  public async void Confirm(){await ConfirmAsync();}
  public async Task<bool> ConfirmAsync()
  {
   if(Busy||!Editing||!ValidPreview)return false;
   RefreshPreviewPose();
   if(owner.HeadsetMode&&!owner.DemoMode&&owner.QuestRoom&&!owner.QuestRoom.FootprintClear(new Pose(ghost.transform.position,ghost.transform.rotation),out var reason)){Fits=false;Message=reason;return false;}
   if(!CanPlace)return false;
   if(!owner.DesktopPreview&&(ARSession.state!=ARSessionState.SessionTracking||(!registered&&(floorReferencePreview?(!owner.QuestRoom||!owner.QuestRoom.HasFloorReference):meshPreview?(!floors||!floors.HasFloorAt(candidate.position)):(!selectedPlane||selectedPlane.trackingState!=TrackingState.Tracking))))){Message="Tracking or preview surface unavailable. Scan again.";return false;}
   failed=false;Phase=PlacementPhase.CreatingAnchor;int request=++generation;
   var pose=new Pose(ghost.transform.position,ghost.transform.rotation);var scale=ghost.transform.localScale;
   ARAnchor next=null;
   try
   {
    #if UNITY_EDITOR
    if(AnchorFactoryForTests!=null)next=await AnchorFactoryForTests();
    else
    #endif
    if(!owner.DesktopPreview)
    {
     if(selectedPlane&&Mode==PlacementMode.GroundPlacement&&owner.anchors.subsystem?.subsystemDescriptor.supportsTrackableAttachments==true)next=owner.anchors.AttachAnchor(selectedPlane,pose);
     if(!next){var result=await owner.anchors.TryAddAnchorAsync(pose);if(!result.status.IsError())next=result.value;}
     if(!next)throw new InvalidOperationException("Provider could not create anchor. Previous placement retained; retry.");
    }
    if(!this||request!=generation){Release(next);return false;}
    if(next)next.destroyOnRemoval=false; // preserve the patient if the provider removes this anchor
    var old=activeAnchor;
    owner.patient.SetParent(next?next.transform:null,false);owner.patient.SetPositionAndRotation(pose.position,pose.rotation);owner.patient.localScale=scale;
    activeAnchor=next;HasPlacement=true;Revision++;Editing=false;Phase=PlacementPhase.Locked;ghost.SetActive(false);owner.patient.gameObject.SetActive(true);Release(old);
    owner.Case.Record("placement",Mode+" anchor confirmed; "+SurfaceSource+"; "+MeasurementText+". Full footprint mapped="+Fits+". Session-only; no scene clearance or treatment inferred.");return true;
   }
   catch(Exception e){if(next)Release(next);if(this&&request==generation){failed=true;Phase=PlacementPhase.Preview;Message="Placement failed: "+e.Message;}return false;}
  }
  void Release(ARAnchor a){if(!a)return;a.destroyOnRemoval=true;if(owner&&owner.anchors&&owner.anchors.enabled&&owner.anchors.subsystem!=null&&owner.anchors.TryRemoveAnchor(a))return;Destroy(a.gameObject);}
  public void InvalidatePreview(){if(Busy)return;ValidPreview=false;Fits=false;ghost.SetActive(false);}
  public void Reposition()
  {
   if(Busy)return;owner.Case.Pause();Editing=true;ValidPreview=false;Phase=PlacementPhase.Scanning;Message="Choose replacement ground; previous placement is retained until confirmation.";
  }
  public void Cancel()
  {
   if(Busy||!HasPlacement)return;Editing=false;ghost.SetActive(false);Phase=Tracking?PlacementPhase.Locked:PlacementPhase.Recovering;
  }
  public void Clear()
  {
   ++generation;registered=false;owner.Case.Pause();owner.patient.SetParent(null,true);owner.patient.gameObject.SetActive(false);Release(activeAnchor);activeAnchor=null;
   HasPlacement=false;Editing=true;ValidPreview=false;ghost.SetActive(false);Phase=PlacementPhase.PlacementRequired;Message="Placement cleared. Scan the ground to start again.";
  }
  public void NewSession()
  {
   Clear();var session=UnityEngine.Object.FindFirstObjectByType<ARSession>();if(session&&!owner.DesktopPreview)session.Reset();
   Message="New AR session. Previous placement discarded by explicit request. Scan ground again.";
  }
  public void SetMode(PlacementMode mode)
  {
   if(mode==Mode)return;Clear();Mode=mode;Height=OffsetX=OffsetZ=Heading=0;Scale=1;
   var occ=owner.viewCamera.GetComponent<AROcclusionManager>();
   if(occ&&!owner.DesktopPreview){occ.enabled=true;occ.requestedEnvironmentDepthMode=EnvironmentDepthMode.Fastest;}
   Message=mode==PlacementMode.GroundPlacement?"Scan ground. No dummy required.":"Dummy setup pending measurements. Depth may hide coincident virtual skin; selective dummy occlusion is not validated.";
  }
  void OnDestroy(){++generation;if(owner&&owner.patient)owner.patient.SetParent(null,true);Release(activeAnchor);if(ghost)Destroy(ghost);foreach(var m in ghostMaterials)if(m)Destroy(m);}
 }
}
