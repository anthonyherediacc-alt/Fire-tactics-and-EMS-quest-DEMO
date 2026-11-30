System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
 var log=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>log.Add((b?"PASS ":"FAIL ")+s);
 var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var station=c.QuestTools.Physical;
 var h=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(UnityEngine.FindObjectsSortMode.None).First(x=>x.name.Contains("Right"));var select=h.selectInput;var activate=h.activateInput;
 var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>();var states=drivers.ToDictionary(x=>x,x=>x.enabled);
 var cam=new UnityEngine.GameObject("Treatment inspection camera").AddComponent<UnityEngine.Camera>();cam.CopyFrom(c.viewCamera);cam.enabled=false;cam.fieldOfView=40;var rt=new UnityEngine.RenderTexture(1400,1000,24);rt.Create();var tex=new UnityEngine.Texture2D(1400,1000,UnityEngine.TextureFormat.RGB24,false);var old=UnityEngine.RenderTexture.active;
 async System.Threading.Tasks.Task Wait(int ms=200)=>await System.Threading.Tasks.Task.Delay(ms);
 void Capture(string name,UnityEngine.Vector3 p,UnityEngine.Vector3 target){cam.transform.position=p;cam.transform.LookAt(target);cam.targetTexture=rt;cam.Render();UnityEngine.RenderTexture.active=rt;tex.ReadPixels(new UnityEngine.Rect(0,0,1400,1000),0,0);tex.Apply();System.IO.File.WriteAllBytes((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+""+name+".png",UnityEngine.ImageConversion.EncodeToPNG(tex));}
 async System.Threading.Tasks.Task Grab(EMS.Training.EMSPhysicalTool t){h.selectInput.QueueManualState(false,0);await Wait();h.transform.SetPositionAndRotation(t.transform.position,t.transform.rotation);UnityEngine.Physics.SyncTransforms();await Wait(250);h.selectInput.QueueManualState(true,1);await Wait(350);Check(t.Held,"Near grip selects "+t.Kind);}
 async System.Threading.Tasks.Task Release(){h.selectInput.QueueManualState(false,0);h.activateInput.QueueManualState(false,0);await Wait(300);}
 async System.Threading.Tasks.Task HoldAt(System.Func<UnityEngine.Vector3> point,UnityEngine.Quaternion rotation,int milliseconds,bool carry=true){
  if(carry){float clearance=UnityEngine.Mathf.Max(station.Tray.position.y+.35f,h.transform.position.y+.15f,point().y+.35f);h.transform.position=new UnityEngine.Vector3(h.transform.position.x,clearance,h.transform.position.z);await Wait(350);h.transform.SetPositionAndRotation(new UnityEngine.Vector3(point().x,clearance,point().z),rotation);await Wait(350);}
  double start=UnityEditor.EditorApplication.timeSinceStartup;while((UnityEditor.EditorApplication.timeSinceStartup-start)*1000<milliseconds){h.transform.SetPositionAndRotation(point(),rotation);await Wait(16);}}
 try{
 if(!c.Calibrated){c.Placement.SetRegisteredPreview(new UnityEngine.Pose(UnityEngine.Vector3.zero,UnityEngine.Quaternion.identity),1);await c.Placement.ConfirmAsync();}
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);c.Case.Start();foreach(var d in drivers)d.enabled=false;
 h.selectInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);h.activateInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);
 int frame=UnityEngine.Time.frameCount;await Wait(800);Check(UnityEngine.Time.frameCount>frame+5,"Player loop advances");Check(station.Active,"Placed practice is active");
 var mask=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.OxygenMask);var head=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="head");
 Check(mask.GetComponent<EMS.Training.EMSTreatmentFit>()&&mask.transform.Find("Transparent facial shell"),"Blender mask is the live prop");Capture("treatment-tray",station.Tray.TransformPoint(new UnityEngine.Vector3(0,1,-.7f)),station.Tray.position);
 await Grab(mask);await HoldAt(()=>EMS.Training.EMSTreatmentFit.FacePose(head).position+(EMS.Training.EMSTreatmentFit.FacePose(head).rotation*UnityEngine.Vector3.up)*.04f,EMS.Training.EMSTreatmentFit.FacePose(head).rotation,700);await Release();
 Check(mask.Attached&&c.Case.Trauma.Oxygen,"Mask attaches on front-face release");var face=EMS.Training.EMSTreatmentFit.FacePose(head);Check(UnityEngine.Vector3.Distance(mask.transform.position,face.position)<.004f&&UnityEngine.Vector3.Dot(mask.transform.up,(EMS.Training.EMSTreatmentFit.FacePose(head).rotation*UnityEngine.Vector3.up))>.99f,"Mask has fitted surface offset and outward orientation");
 var shell=mask.transform.Find("Transparent facial shell").GetComponent<UnityEngine.Renderer>();Check(shell.sharedMaterial.shader.name=="EMS/EquipmentPolymer"&&shell.sharedMaterial.color.a<.3f,"Mask uses translucent depth-aware shell");Check(!mask.transform.Find("Loose elastic strap").gameObject.activeSelf&&mask.transform.Find("Worn elastic strap").gameObject.activeSelf,"Mask changes to head-wrapping strap");
 Capture("mask-fitted-front",head.position+c.patient.TransformDirection(new UnityEngine.Vector3(.03f,.65f,-.1f)),head.position+c.patient.up*.09f-c.patient.forward*.06f);Capture("mask-fitted-side",head.position+c.patient.TransformDirection(new UnityEngine.Vector3(.45f,.32f,-.25f)),head.position+c.patient.up*.07f-c.patient.forward*.05f);
 // Both samples must follow the frame's LateUpdate attachment solve.
 await UnityEngine.Awaitable.EndOfFrameAsync();
 var maskOffset=head.InverseTransformPoint(mask.transform.position);
 await Wait(1000);
 await UnityEngine.Awaitable.EndOfFrameAsync();
 Check(UnityEngine.Vector3.Distance(maskOffset,head.InverseTransformPoint(mask.transform.position))<.001f,"Applied mask retains head-relative fit during animation");
 var tq=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Tourniquet);var hip=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="upperleg01.L");var knee=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="lowerleg01.L");
 UnityEngine.Vector3 Site(){var p=EMS.Training.EMSTreatmentFit.ThighPose(c.patient,c.wound,hip,knee);return p.position+(p.rotation*UnityEngine.Vector3.forward)*.13f;}
 await Grab(tq);await HoldAt(Site,c.patient.rotation,500);h.activateInput.QueueManualState(true,1);await HoldAt(Site,c.patient.rotation,2500,false);Check(tq.Pressed&&!tq.ReadyToSecure,"Holding a trigger on the loose strap cannot tighten it");await Release();
 Check(tq.StagedStrap&&!c.Case.Trauma.Tourniquet,"Strap is fitted but loose after release");await Grab(tq);
 var startRotation=h.transform.rotation;var axis=tq.transform.up;
 for(int n=1;n<=12;n++){h.transform.rotation=UnityEngine.Quaternion.AngleAxis(n*10,axis)*startRotation;await Wait(60);}
 Check(tq.ReadyToSecure,"Windlass follows a physical wrist turn");await Release();
 var tqFit=tq.GetComponent<EMS.Training.EMSTreatmentFit>();Check(tq.Attached&&c.Case.Trauma.Tourniquet&&tqFit.FittedSurface,"Tourniquet releases into a skinned thigh wrap");Check(!tq.Grab.enabled&&tqFit.FittedSurface&&tqFit.FittedSurface.sharedMesh.boneWeights.Length>0,"Secured strap follows patient rig and remains applied");
 Capture("tourniquet-fitted",c.wound.position+c.patient.TransformDirection(new UnityEngine.Vector3(.25f,.60f,-.25f)),tq.transform.position);
 var blanket=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Blanket);var torso=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="spine03");await Grab(blanket);await HoldAt(()=>torso.position+c.patient.up*.24f,c.patient.rotation,600);await Release();await Wait(900);
 var blanketFit=blanket.GetComponent<EMS.Training.EMSTreatmentFit>();Check(blanket.Attached&&c.Case.Trauma.Warmth&&blanketFit.FittedSurface,"Blanket unfolds on torso release");
 if(blanketFit.FittedSurface){var surface=blanketFit.FittedSurface;Check(surface.GetBlendShapeWeight(0)<.1f&&surface.sharedMesh.bounds.size.z>1.2f,"Deployed blanket is full-size cloth, not enlarged folded block");var baked=new UnityEngine.Mesh();surface.BakeMesh(baked);var bp=baked.vertices.Select(v=>c.patient.InverseTransformPoint(surface.transform.TransformPoint(v))).ToArray();var wound=c.patient.InverseTransformPoint(c.wound.position);Check(!bp.Any(v=>UnityEngine.Vector2.Distance(new UnityEngine.Vector2(v.x,v.z),new UnityEngine.Vector2(wound.x,wound.z))<.07f),"Blanket fold leaves wound access clear");UnityEngine.Object.Destroy(baked);}
 Capture("treatments-applied",c.patient.TransformPoint(new UnityEngine.Vector3(1.4f,2,-1.2f)),c.patient.TransformPoint(new UnityEngine.Vector3(0,.2f,0)));
 if(tqFit.FittedSurface){
  UnityEngine.Vector3[] BakeWrap(){var m=new UnityEngine.Mesh();tqFit.FittedSurface.BakeMesh(m);var points=m.vertices.Select(v=>tqFit.FittedSurface.transform.TransformPoint(v)).ToArray();UnityEngine.Object.Destroy(m);return points;}
  var before=BakeWrap();var ankle=c.patient.GetComponent<EMS.Training.EMSPatientHandling>().Handles.First(t=>t.name.Contains("foot.L"));h.transform.position=ankle.transform.position;h.StartManualInteraction((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)ankle);await Wait(150);h.transform.position+=c.patient.up*.25f;await Wait(450);var after=BakeWrap();
  Check(before.Zip(after,(a,b)=>UnityEngine.Vector3.Distance(a,b)).Count(d=>d>.008f)>30,"Tourniquet mesh follows actual grabbed-leg deformation");if(h.hasSelection)h.EndManualInteraction();await Wait();
 }
 await Grab(blanket);Check(!blanket.Attached&&!c.Case.Trauma.Warmth&&!blanketFit.FittedSurface,"Lifting blanket removes warming and restores folded prop");await Release();
 // An old readiness flag must not accept a remote release after leaving the thigh.
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.Case.Start();await Wait();tq.ReadyToSecure=true;tq.transform.position=c.patient.TransformPoint(new UnityEngine.Vector3(1,1,1));station.Release(tq,false);Check(!tq.Attached&&!c.Case.Trauma.Tourniquet,"Stale tourniquet readiness cannot secure away from thigh");
 mask.transform.position=head.position-(EMS.Training.EMSTreatmentFit.FacePose(head).rotation*UnityEngine.Vector3.up)*.08f;station.Release(mask,false);Check(!mask.Attached&&!c.Case.Trauma.Oxygen,"Mask behind head does not apply oxygen");
 Check(c.patient.position.sqrMagnitude<.000001f,"Treatment use preserves world anchor");
 }catch(System.Exception e){log.Add("FAIL "+e);}
 finally{h.selectInput=select;h.activateInput=activate;foreach(var pair in states)if(pair.Key)pair.Key.enabled=pair.Value;c.Case.Pause();UnityEngine.RenderTexture.active=old;UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(cam.gameObject);}
 System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"treatment-fit-test.txt",log);
}
Verify();return "Testing treatment geometry, native grip/release, anatomical fit and negative placement";


