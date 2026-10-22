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
  public bool Editing {get;private set;}=true;
  public bool ValidPreview {get;private set;}
  public bool Fits {get;private set;}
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
   return owner.DesktopPreview || (ARSession.state==ARSessionState.SessionTracking && activeAnchor && owner.anchors.GetAnchor(activeAnchor.trackableId)==activeAnchor && activeAnchor.trackingState==TrackingState.Tracking);
   }
  }
  public bool Busy => Phase==PlacementPhase.CreatingAnchor;
  public float Heading, Height, OffsetX, OffsetZ, Scale=1;
  ARAnchor activeAnchor;
  ARPlane selectedPlane;
  ARPlaneManager planes;
  GameObject ghost;
  LineRenderer footprint;
  readonly List<Material> ghostMaterials=new List<Material>();
  readonly List<ARRaycastHit> hits=new List<ARRaycastHit>();
  readonly List<RaycastResult> uiHits=new List<RaycastResult>();
  Pose candidate;
  Vector3 authoredScale;
  public Vector3 AuthoredScale=>authoredScale;
  bool registered;
  int generation;
  bool pointerHeld, failed;
  public void Initialize(EMSTrainingController controller)
  {
   owner=controller;planes=owner.raycasts.GetComponent<ARPlaneManager>();authoredScale=owner.patient.localScale;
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
   if(!owner.DesktopPreview&&ARSession.state!=ARSessionState.SessionTracking){ghost.SetActive(false);ValidPreview=false;return;}
   if(Phase==PlacementPhase.Recovering)Phase=ValidPreview?PlacementPhase.Preview:PlacementPhase.Scanning;
   var p=Pointer.current;
   if(p!=null)
   {
    if(p.press.wasPressedThisFrame)pointerHeld=!OverUI(p.position.ReadValue());
    if(pointerHeld&&p.press.isPressed)PreviewAt(p.position.ReadValue());
    if(p.press.wasReleasedThisFrame)pointerHeld=false;
   }
   if(!ValidPreview)PreviewAt(new Vector2(Screen.width*.5f,Screen.height*.5f));
   if(ValidPreview)
   {
    ghost.transform.SetPositionAndRotation(candidate.position+Vector3.up*(Mode==PlacementMode.DummyAlignment?Height:0)+new Vector3(OffsetX,0,OffsetZ),candidate.rotation*Quaternion.Euler(0,Heading,0));
    ghost.transform.localScale=authoredScale*(Mode==PlacementMode.DummyAlignment?Scale:1);
    Fits=registered||owner.DesktopPreview||FootprintFits();footprint.startColor=footprint.endColor=Fits?Color.cyan:new Color(1,.65f,.1f);footprint.sharedMaterial.color=footprint.startColor;
    if(!failed&&!registered)Message=(Mode==PlacementMode.GroundPlacement?"Ground preview. ":"Dummy setup: manual alignment; no automatic recognition. ")+(Fits?"Detected area fits the body. ":"Ground patch is smaller than the body. Scan a larger area. ")+"Drag outside UI to move; adjust heading, then Place Patient.";
   }
  }
  public void PreviewAt(Vector2 screen)
  {
   if(Busy||!Editing)return;failed=false;registered=false;
   if(owner.DesktopPreview){candidate=new Pose(Vector3.zero,Quaternion.identity);ValidPreview=true;}
   else
   {
    if(ARSession.state!=ARSessionState.SessionTracking)return;
    ValidPreview=false;
    if(owner.raycasts.Raycast(screen,hits,TrackableType.PlaneWithinPolygon))foreach(var hit in hits)
    {
     var plane=planes.GetPlane(hit.trackableId);
     if(!plane||plane.alignment!=PlaneAlignment.HorizontalUp||plane.trackingState!=TrackingState.Tracking)continue;
     selectedPlane=plane;candidate=hit.pose;ValidPreview=true;break;
    }
   }
   ghost.SetActive(ValidPreview);Phase=ValidPreview?PlacementPhase.Preview:PlacementPhase.Scanning;
   if(!ValidPreview)Message="No upward-facing ground at this point. Move slowly and scan a larger floor area.";
  }
  bool FootprintFits()
  {
   if(!selectedPlane)return false;
   while(selectedPlane.subsumedBy)selectedPlane=selectedPlane.subsumedBy;
   foreach(var p in new[]{new Vector3(-.6f,0,-.9f),new Vector3(.6f,0,-.9f),new Vector3(.6f,0,.9f),new Vector3(-.6f,0,.9f)})
   {
    var q=selectedPlane.transform.InverseTransformPoint(ghost.transform.TransformPoint(p));bool inside=false;var b=selectedPlane.boundary;
    for(int i=0,j=b.Length-1;i<b.Length;j=i++)if((b[i].y>q.z)!=(b[j].y>q.z)&&q.x<(b[j].x-b[i].x)*(q.z-b[i].y)/(b[j].y-b[i].y)+b[i].x)inside=!inside;
    if(!inside)return false;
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
   if(!owner.DesktopPreview&&(ARSession.state!=ARSessionState.SessionTracking||(!registered&&(!selectedPlane||selectedPlane.trackingState!=TrackingState.Tracking)))){Message="Tracking or preview surface unavailable. Scan again.";return false;}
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
     if(Mode==PlacementMode.GroundPlacement&&owner.anchors.subsystem?.subsystemDescriptor.supportsTrackableAttachments==true)next=owner.anchors.AttachAnchor(selectedPlane,pose);
     if(!next){var result=await owner.anchors.TryAddAnchorAsync(pose);if(!result.status.IsError())next=result.value;}
     if(!next)throw new InvalidOperationException("Provider could not create anchor. Previous placement retained; retry.");
    }
    if(!this||request!=generation){Release(next);return false;}
    if(next)next.destroyOnRemoval=false; // preserve the patient if the provider removes this anchor
    var old=activeAnchor;
    owner.patient.SetParent(next?next.transform:null,false);owner.patient.SetPositionAndRotation(pose.position,pose.rotation);owner.patient.localScale=scale;
    activeAnchor=next;HasPlacement=true;Editing=false;Phase=PlacementPhase.Locked;ghost.SetActive(false);owner.patient.gameObject.SetActive(true);Release(old);
    owner.Case.Record("placement",Mode+" anchor confirmed; session-only. No treatment measured.");return true;
   }
   catch(Exception e){if(next)Release(next);if(this&&request==generation){failed=true;Phase=PlacementPhase.Preview;Message="Placement failed: "+e.Message;}return false;}
  }
  void Release(ARAnchor a){if(!a)return;a.destroyOnRemoval=true;if(owner&&owner.anchors&&owner.anchors.enabled&&owner.anchors.subsystem!=null&&owner.anchors.TryRemoveAnchor(a))return;Destroy(a.gameObject);}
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
