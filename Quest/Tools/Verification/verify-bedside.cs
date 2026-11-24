System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
var log=new System.Collections.Generic.List<string>();
void Check(bool ok,string label)=>log.Add((ok?"PASS ":"FAIL ")+label);
var c=UnityEngine.Object.FindAnyObjectByType<EMS.Training.EMSTrainingController>();var s=c.QuestTools.Physical;
var hs=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(FindObjectsSortMode.None);
var r=hs.First(x=>x.name.Contains("Right"));var l=hs.First(x=>x.name.Contains("Left"));
var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>();var states=drivers.ToDictionary(x=>x,x=>x.enabled);
var originals=hs.ToDictionary(x=>x,x=>(x.selectInput,x.activateInput,new Pose(x.transform.position,x.transform.rotation)));
async System.Threading.Tasks.Task Wait(int ms=200)=>await System.Threading.Tasks.Task.Delay(ms);
void Capture(string file,Vector3 aim){
 var camera=new GameObject("Bedside interaction inspection").AddComponent<Camera>();camera.CopyFrom(c.viewCamera);camera.enabled=false;
 var rt=new RenderTexture(1080,780,24);var pic=new Texture2D(1080,780,TextureFormat.RGB24,false);var old=RenderTexture.active;
 try{camera.stereoTargetEye=StereoTargetEyeMask.None;camera.fieldOfView=38;camera.nearClipPlane=.025f;
 camera.transform.position=aim+c.patient.TransformDirection(new Vector3(.44f,.54f,-.24f));camera.transform.LookAt(aim,c.patient.up);
 rt.Create();camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,1080,780),0,0);pic.Apply();
 System.IO.File.WriteAllBytes((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+""+file+".png",pic.EncodeToPNG());}
 finally{RenderTexture.active=old;camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(camera.gameObject);UnityEngine.Object.Destroy(pic);UnityEngine.Object.Destroy(rt);}
}
async System.Threading.Tasks.Task Grip(UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor h,EMS.Training.EMSPhysicalTool tool){
 h.transform.SetPositionAndRotation(tool.transform.position,tool.transform.rotation);Physics.SyncTransforms();await Wait(300);h.selectInput.QueueManualState(true,1);await Wait(320);
 Check(tool.Held,"Side grip selects "+tool.Kind+" ("+h.name+")");}
async System.Threading.Tasks.Task Drop(UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor h){h.selectInput.QueueManualState(false,0);await Wait(350);}
async System.Threading.Tasks.Task Carry(UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor h,Vector3 dst,Quaternion rot){
 float y=Mathf.Max(s.Tray.position.y+.36f,dst.y+.30f);h.transform.position=new Vector3(h.transform.position.x,y,h.transform.position.z);await Wait(325);
 h.transform.SetPositionAndRotation(new Vector3(dst.x,y,dst.z),rot);await Wait(325);h.transform.position=dst;await Wait(450);}
try{
 if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);c.Case.Start();foreach(var d in drivers)d.enabled=false;
 foreach(var h in hs){h.selectInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);
 h.activateInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);h.transform.position=c.patient.position+c.patient.up*1.1f;}
 await Wait(600);
 var pad=s.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Dressing);var strap=s.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Tourniquet);
 var seat=c.wound.Find("Dressing seat");var padCue=GameObject.Find("Dressing placement outline").GetComponent<LineRenderer>();
 Check(!padCue.enabled,"Patient has no dressing outline while hands are empty");
 await Grip(r,pad);await Carry(r,seat.position+seat.up*.022f,seat.rotation);
 Check(padCue.enabled&&Vector3.Distance(padCue.transform.position,seat.position)<.002f,"Held pad shows its release outline at the authored dressing seat");
 Check(c.Case.Trauma.Pressure && pad.transform.Find("Compressible gauze").localScale.y<.8f,"Gauze compresses on contact");
 Check(pad.transform.Find("Compressible gauze").GetComponentsInChildren<MeshFilter>().Length>0,"Rendered pad geometry belongs to the compressing surface");
 Capture("Gauze placement",seat.position);
 await Drop(r);r.transform.position+=c.patient.up*.32f;await Wait();
 Check(pad.Attached&&s.RestingDressing==pad&&!pad.Completed&&!c.Case.Trauma.Dressing&&!c.Case.Trauma.Pressure,"Letting go rests gauze without granting bleeding control");
 Check(!padCue.enabled,"Release hides the placement outline");
 l.transform.position=pad.transform.position+pad.transform.up*.024f;await Wait(280);
 Check(c.Case.Trauma.Pressure,"Opposite free hand maintains pressure on the resting pad");
 Check(c.GetComponent<EMS.Training.EMSWoundFlow>().Flow<.23f,"Maintained pad pressure visibly attenuates the wound stream");
 r.transform.position=l.transform.position;l.transform.position+=c.patient.up*.30f;await Wait(260);
 Check(c.Case.Trauma.Pressure,"Right hand can take over contact from left");
 c.Case.Pause();await Wait();Check(!c.Case.Trauma.Pressure,"Pause clears virtual hand pressure");
 c.Case.Start();r.transform.position+=c.patient.up*.30f;await Wait();Check(!c.Case.Trauma.Pressure,"Lifting both hands releases pressure");
 var wrap=pad.transform.Find("Dressing wrap");var tab=wrap.Find("Pull tab");
 var patch=wrap.Find("Hook and loop closure");var strip=wrap.Find("Woven retention strip").GetComponent<MeshFilter>();
 var handle=tab.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
 var from=tab.localPosition;var to=patch.localPosition;
 Vector3 Route(float t){return wrap.TransformPoint(Vector3.Lerp(from,to,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.032f));}
 var fragment=c.patient.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.name=="Exposed femoral fragment");var boneMesh=new Mesh();fragment.BakeMesh(boneMesh);
 var overPad=boneMesh.vertices.Select(v=>pad.transform.InverseTransformPoint(fragment.transform.TransformPoint(v))).Any(v=>Mathf.Abs(v.x)<.043f&&Mathf.Abs(v.z)<.047f&&v.y>-.014f);UnityEngine.Object.Destroy(boneMesh);
 Check(!overPad,"Placed gauze clears the exposed fragment along the visible pad surface");
 var backing=c.patient.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(x=>x.name=="Fitted dressing wrap");
 Check(backing&&backing.sharedMaterial.name.Contains("Woven dressing")&&!pad.Completed,"Pre-routed fabric is visible against the jeans before the tab is drawn");
 Capture("Open dressing wrap",pad.transform.position);
 async System.Threading.Tasks.Task TakeTab(UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor hand){
   hand.transform.position=tab.position;Physics.SyncTransforms();await Wait(240);hand.selectInput.QueueManualState(true,1);await Wait(260);
   Check(handle.isSelected&&!pad.Held,"Near grip picks up the fabric tab independently of the pad");}
 await TakeTab(l);l.transform.position=Route(.42f);await Wait(200);
 Check(strip.sharedMesh.bounds.size.x>.05f,"Moving the tab unfurls visible fabric across the pad");
 await Drop(l);Check(!pad.Completed&&!c.Case.Trauma.Dressing&&Vector3.Distance(tab.position,Route(0))<.005f,"Letting go midway leaves the dressing unfastened and returns the tab");
 await TakeTab(l);l.transform.position=Route(.5f);await Wait(140);c.Case.Pause();await Wait(200);await Drop(l);
 c.Case.Start();await Wait(170);Check(!pad.Completed&&!c.Case.Trauma.Dressing,"Pausing a pull cannot fasten it on release");
 l.transform.position+=c.patient.up*.28f;
 await TakeTab(r);r.transform.position=Route(.5f)+wrap.up*.23f;await Wait(170);r.transform.position=patch.position;await Wait(150);await Drop(r);
 Check(!pad.Completed&&!c.Case.Trauma.Dressing,"Swinging the tab away from the patient and back cannot fasten the wrap");
 await TakeTab(r);
 for(int n=1;n<=10;n++){r.transform.position=Route(n/10f);await Wait(55);}
 Check(!c.Case.Trauma.Dressing&&Vector3.Distance(tab.position,patch.position)<.012f,"Drawing the tab across reaches the matching closure before treatment is committed");
 await Drop(r);var fitted=c.patient.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(x=>x.name=="Fitted dressing wrap");
 Check(pad.Completed&&c.Case.Trauma.Dressing&&fitted&&fitted.sharedMesh.boneWeights.Length>0,"Releasing on the patch fastens the dressing and skins the wrap to the moving jeans");
 Capture("Secured dressing wrap",pad.transform.position);
 r.transform.position+=c.patient.up*.20f;await Wait(200);
 await Grip(r,pad);await Carry(r,seat.position+seat.up*.21f,seat.rotation);Check(!padCue.enabled,"Hovering high above the injury gives no fit cue");
 Check(!c.Case.Trauma.Dressing&&!wrap.gameObject.activeSelf&&!fitted,"Lifting the dressing removes the band and clears the secured state");
 await Drop(r);Check(!pad.Attached,"Release away from the pad seat drops the gauze");
 var thigh=c.patient.GetComponentsInChildren<Transform>().First(b=>b.name=="upperleg01.L");var knee=c.patient.GetComponentsInChildren<Transform>().First(b=>b.name=="lowerleg01.L");
 var bandPose=EMS.Training.EMSTreatmentFit.ThighPose(c.patient,c.wound,thigh,knee);
 await Grip(l,strap);await Carry(l,bandPose.position+bandPose.rotation*Vector3.forward*.125f,c.patient.rotation);await Drop(l);
 Check(strap.StagedStrap&&strap.Grab.enabled&&!c.Case.Trauma.Tourniquet,"Release stages the wrap without applying treatment");
 Capture("Fitted strap",strap.transform.position);
 Check(strap.transform.Find("Windlass").Cast<Transform>().Any(t=>t.name.StartsWith("Windlass grip ribs")),"Modeled grip ribs follow the turning windlass");
 var pos=strap.transform.position;await Grip(r,strap);Check(strap.Turning,"Either hand can grasp the fitted windlass");
 r.activateInput.QueueManualState(true,1);await Wait(2200);Check(strap.Pressed&&!strap.ReadyToSecure,"Holding the trigger at the fitted handle adds no winding");r.activateInput.QueueManualState(false,0);await Wait(150);
 var start=r.transform.rotation;var axis=strap.transform.up;
 for(int i=1;i<=5;i++){r.transform.rotation=Quaternion.AngleAxis(i*10,axis)*start;await Wait(45);}
 await Drop(r);Check(strap.StagedStrap&&!strap.ReadyToSecure,"Partial turn holds without securing the strap");
 await Grip(l,strap);start=l.transform.rotation;
 for(int i=1;i<=9;i++){l.transform.rotation=Quaternion.AngleAxis(i*10,axis)*start;await Wait(45);}
 Check(strap.ReadyToSecure&&Vector3.Distance(pos,strap.transform.position)<.01f,"Turning the rod advances it while the strap stays on the thigh");
 await Drop(l);Check(c.Case.Trauma.Tourniquet&&strap.Completed&&!strap.Grab.enabled,"Release after turning secures the simulated tourniquet without a trigger");
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.Case.Start();await Wait(500);
 Check(!s.RestingDressing&&!strap.Turning&&!strap.Attached&&strap.Grab.enabled&&!c.Case.Trauma.Tourniquet,"New encounter clears staged tools and restores their grips");
 await Grip(l,strap);await Carry(l,bandPose.position+bandPose.rotation*Vector3.forward*.125f,c.patient.rotation);await Drop(l);
 await Grip(r,strap);r.transform.position+=strap.transform.up*.23f;await Wait(300);
 Check(strap.Held&&!strap.StagedStrap&&!strap.Attached&&!c.Case.Trauma.Tourniquet,"Pulling an unfinished wrap away returns it to the hand");await Drop(r);
 var cuff=s.Tools.First(t=>t.Kind==EMS.Training.EMSProp.BloodPressureCuff);var upper=s.Targets.First(t=>t.Tool==EMS.Training.EMSAssessmentTool.BloodPressureCuff);
 var armPose=EMS.Training.EMSCuffFit.ArmPose(upper,c.patient);var cuffCue=GameObject.Find("BP cuff placement outline").GetComponent<LineRenderer>();
 await Grip(l,cuff);
 Check(cuff.Cuff.IsOpen && cuff.Cuff.Band.sharedMesh.name=="Open fabric cuff","Loose cuff opens sideways on pickup");
 await Carry(l,armPose.position+armPose.rotation*Vector3.forward*.035f,armPose.rotation);
 var currentArm=EMS.Training.EMSCuffFit.ArmPose(upper,c.patient);
 Check(cuffCue.enabled&&Vector3.Distance(cuffCue.transform.position,currentArm.position)<.015f,"Cuff outline tracks the fitted upper-arm ring; tool="+cuff.transform.position+" hand="+l.transform.position+" ring="+currentArm.position+" marker="+upper.Bone.position+" outline="+cuffCue.transform.position+" enabled="+cuffCue.enabled);
 await Drop(l);Check(cuff.Attached&&cuff.Cuff.IsFitted,"Lowering the cuff over the arm and letting go fits it");
 if(cuff.Attached){
   var other=s.Targets.Last(t=>t.Tool==EMS.Training.EMSAssessmentTool.BloodPressureCuff);var otherPose=EMS.Training.EMSCuffFit.ArmPose(other,c.patient);
   var outside=c.patient.right*(other.Bone.name.EndsWith(".L")?1:-1);
   await Grip(l,cuff);await Carry(l,otherPose.position+outside*.22f+c.patient.up*.03f,Quaternion.LookRotation(outside,otherPose.rotation*Vector3.up));
   l.transform.position=otherPose.position+outside*.067f+c.patient.up*.015f;await Wait(620);await Drop(l);
   Check(cuff.Attached&&cuff.Site==other&&cuff.Cuff.IsFitted,"Side entry can wrap the opposite upper arm");
 }
 var clip=s.Tools.First(t=>t.Kind==EMS.Training.EMSProp.PulseOximeter);var finger=s.Targets.First(t=>t.Tool==EMS.Training.EMSAssessmentTool.PulseOximeter);
 var clipCue=GameObject.Find("Finger clip placement outline").GetComponent<LineRenderer>();
 await Grip(r,clip);await Carry(r,finger.transform.position+c.patient.up*.11f,c.patient.rotation);
 Check(!clipCue.enabled,"Finger clip does not offer a fit from a hand-width away");await Drop(r);Check(!clip.Attached,"Finger clip cannot attach across empty space");
 var radio=s.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Radio);await Grip(r,radio);await Carry(r,s.Tray.TransformPoint(radio.Dock)+s.Tray.up*.037f,s.Tray.rotation);await Drop(r);
 Check(radio.ReturnedToSlot&&!radio.Attached,"Letting go over the labeled home slot returns the radio");
}catch(System.Exception ex){log.Add("FAIL "+ex);}
finally{
 foreach(var h in hs){if(h.hasSelection)h.interactionManager.CancelInteractableSelection(h.interactablesSelected[0]);var pair=originals[h];h.selectInput=pair.Item1;h.activateInput=pair.Item2;h.transform.SetPositionAndRotation(pair.Item3.position,pair.Item3.rotation);}
 foreach(var pair in states)if(pair.Key)pair.Key.enabled=pair.Value;c.Case.Pause();
}
System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"bedside-test.txt",log);
}
Verify();return "Driving two-controller bedside interactions";
