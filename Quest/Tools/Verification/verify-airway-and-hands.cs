System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
var log=new System.Collections.Generic.List<string>();void Check(bool ok,string msg)=>log.Add((ok?"PASS ":"FAIL ")+msg);
var c=UnityEngine.Object.FindAnyObjectByType<EMS.Training.EMSTrainingController>();var station=c.QuestTools.Physical;
var all=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(FindObjectsSortMode.None);
var right=all.First(x=>x.name.Contains("Right"));var left=all.First(x=>x.name.Contains("Left"));
var xr=typeof(EMS.Training.EMSOpticalHand);var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var inject=xr.GetMethod("SetSample",flags);var lose=xr.GetMethod("Lose",flags);
var ro=right.GetComponentInParent<EMS.Training.EMSOpticalHand>();var lo=left.GetComponentInParent<EMS.Training.EMSOpticalHand>();
var driver=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>().ToDictionary(d=>d,d=>d.enabled);
var initial=all.ToDictionary(x=>x,x=>(x.selectInput,x.activateInput,x.transform.localPosition,x.transform.localRotation));
var rp=Pose.identity;var lp=rp;var rayPose=rp;float pinch=0,curl=0,lc=0;bool send=false,aim=false;
var head=c.patient.GetComponentsInChildren<Transform>(true).First(t=>t.name=="head");var bvm=station.BagMask;var tool=bvm.GetComponent<EMS.Training.EMSPhysicalTool>();
async System.Threading.Tasks.Task Wait(int ms=200)=>await System.Threading.Tasks.Task.Delay(ms);
Pose Local(EMS.Training.EMSOpticalHand h,Pose world){var origin=h.transform.parent;return new Pose(origin.InverseTransformPoint(world.position),Quaternion.Inverse(origin.rotation)*world.rotation);}
void Capture(string name,Vector3 focus){
 var cam=new GameObject("Airway QA view").AddComponent<Camera>();cam.CopyFrom(c.viewCamera);cam.enabled=false;cam.stereoTargetEye=StereoTargetEyeMask.None;
 cam.transform.position=focus+c.patient.TransformDirection(new Vector3(.42f,.52f,-.40f));cam.transform.LookAt(focus,c.patient.up);cam.fieldOfView=44;cam.nearClipPlane=.02f;
 var rt=new RenderTexture(1100,760,24);var tex=new Texture2D(1100,760,TextureFormat.RGB24,false);var old=RenderTexture.active;
 try{rt.Create();cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1100,760),0,0);tex.Apply();
 System.IO.File.WriteAllBytes((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+""+name+".png",tex.EncodeToPNG());}
 finally{RenderTexture.active=old;cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(cam.gameObject);UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);}
}
void Feed(){
 if(!send||UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType!=UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic)return;
 inject.Invoke(ro,new object[]{Local(ro,rp),Local(ro,rayPose),aim,pinch,curl});inject.Invoke(lo,new object[]{Local(lo,lp),Local(lo,lp),false,0f,lc});
}
try{
 if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
 foreach(var d in driver.Keys)d.enabled=false;
 foreach(var h in all){h.selectInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);h.transform.position=c.patient.position+c.patient.up*1.25f;}
 var rig=c.patient.GetComponent<EMS.Training.EMSPatientHandling>();var bones=c.patient.GetComponentsInChildren<Transform>();
 var body=c.patient.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.name=="AvatarBody");var anchor=c.patient.position;
 Vector3[] Bake(SkinnedMeshRenderer skin){var m=new Mesh();skin.BakeMesh(m);var vs=m.vertices.Select(v=>skin.transform.TransformPoint(v)).ToArray();UnityEngine.Object.Destroy(m);return vs;}
 foreach(var spec in new[]{("lowerarm01.L","wrist.L",false),("upperarm01.R","lowerarm01.R",true),("lowerleg01.L","foot.L",false),("upperleg01.R","lowerleg01.R",true)}){
   c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);if(spec.Item1!="lowerarm01.L")c.Case.Start();await Wait(300);
   var h=spec.Item1.EndsWith(".L")?right:left;var a=bones.First(t=>t.name==spec.Item1);var b=bones.First(t=>t.name==spec.Item2);
   Vector3 contact=Vector3.Lerp(a.position,b.position,.6f);Vector3 start=b.position;var before=Bake(body);
   h.transform.position=contact+c.patient.up*.033f;Physics.SyncTransforms();await Wait(280);
   var nearest=rig.Handles.OrderBy(x=>x.colliders.Min(z=>(z.ClosestPoint(h.transform.position)-h.transform.position).sqrMagnitude)).First();
   log.Add("TRACE "+spec.Item1+" direct="+h.enabled+" handling="+nearest.enabled+" calibrated="+c.Calibrated+" active="+station.Active+" eligible="+c.QuestControls.CanHandlePatient+" blocked="+c.StationInputBlocked+" hover="+string.Join(",",h.interactablesHovered.Select(o=>o.transform.name))+" count="+nearest.colliders.Count+" distance="+nearest.colliders.Min(z=>(z.ClosestPoint(h.transform.position)-h.transform.position).magnitude)+" desired="+contact+" palm="+h.transform.position+" kinematic="+nearest.GetComponent<Rigidbody>().isKinematic);
   Check(rig.Handles.Any(x=>x.isHovered&&x.GetComponentInChildren<LineRenderer>().enabled),"Visible contact cue at "+spec.Item1);
   h.selectInput.QueueManualState(true,1);await Wait(220);
   Check(rig.Handles.Any(x=>x.isSelected),"Real near-grip input acquires "+spec.Item1+(c.Case.Running?" in Play":" before Play"));
   var handStart=h.transform.position;
   for(int i=1;i<=6;i++){h.transform.position=handStart+c.patient.up*(i*.025f);await Wait(55);}
   await UnityEngine.Awaitable.EndOfFrameAsync();
   var moved=Vector3.Distance(start,b.position);int verticesMoved=Bake(body).Zip(before,(x,y)=>(x-y).magnitude).Count(d=>d>.025f);
   Check(moved>.075f&&verticesMoved>30,"Grasp moves actual skin and bone at "+spec.Item1+"; "+moved.ToString("F3")+" m, "+verticesMoved+" vertices");
   h.selectInput.QueueManualState(false,0);await Wait(130);var held=b.position;await Wait(180);Check(Vector3.Distance(held,b.position)<.045f,"Release retains "+spec.Item1);
   h.transform.position+=c.patient.up*.55f;
 }
 Check((c.patient.position-anchor).magnitude<.0001f,"Limb work preserves floor anchor");
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.Case.Start();await Wait(700);
 ro.enabled=false;lo.enabled=false;send=true;rp=new Pose(c.patient.position+c.patient.up*.85f,c.patient.rotation);lp=new Pose(rp.position+c.patient.right*.45f,rp.rotation);
 UnityEngine.InputSystem.InputSystem.onAfterUpdate+=Feed;await Wait();
 Check(c.QuestControls.BareHandsActive&&ro.Optical&&lo.Optical,"Optical pose samples take over both hands");
 var cfg=UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(UnityEditor.BuildTargetGroup.Android);
 Check(cfg.GetFeature<UnityEngine.XR.Hands.OpenXR.HandTracking>().enabled&&cfg.GetFeature<UnityEngine.XR.Hands.OpenXR.MetaHandTrackingAim>().enabled,"Quest build enables joint tracking and Meta aim");
 var opticalPrefab=Resources.Load<GameObject>("ArticulatedHands/Right Hand Tracking");Check(opticalPrefab&&opticalPrefab.GetComponentInChildren<UnityEngine.XR.Hands.XRHandSkeletonDriver>(true),"Warehouse uses package articulated-hand skeleton");
 var target=rig.Handles.First(x=>x.name.Contains("foot.R"));rp=new Pose(target.transform.position,target.transform.rotation);await Wait(320);curl=.88f;await Wait(220);
 Check(target.isSelected&&right.hasSelection,"Optical finger curl grabs through the same XRI limb target");
 rp.position+=c.patient.up*.15f;await Wait(220);send=false;lose.Invoke(ro,null);lose.Invoke(lo,null);await Wait(120);
 Check(!target.isSelected&&!c.QuestControls.BareHandsActive,"Tracking loss cancels the grip and restores Touch inputs");
 rp=new Pose(tool.transform.position,tool.transform.rotation);lp.position=c.patient.position+c.patient.up*.75f;curl=0;send=true;await Wait(330);
 pinch=.90f;await Wait(320);log.Add("TRACE optical pinch="+ro.Pinching+" grasp="+ro.Grabbing+" direct="+right.enabled+" eligible="+c.QuestControls.CanHandlePatient+" read="+right.selectInput.ReadIsPerformed()+" hover="+string.Join(",",right.interactablesHovered.Select(o=>o.transform.name))+" actual="+right.transform.position+" tool="+tool.transform.position);
 Check(tool.Held&&right.hasSelection,"Bare-hand pinch picks up the ventilator at its facepiece");
 var maskAtGrab=tool.transform.position;var handAtGrab=rp;
 rp.position+=c.patient.up*.40f;await Wait(550);lp=new Pose(bvm.Bulb.position,rp.rotation);await Wait(200);lc=.95f;await Wait(280);
 log.Add("TRACE squeeze="+bvm.Compression+" rise="+bvm.Rise+" lc="+lo.Curl+" leftEmpty="+!left.hasSelection+" rightHeld="+right.hasSelection+" leftPalm="+left.transform.position+" bulb="+bvm.Bulb.position+" within="+bvm.NearBulb(left.transform.position)+" owner="+(tool.Held?tool.Grab.interactorsSelecting[0].transform.name:"none"));
 Check(bvm.Compression>.7f&&bvm.Rise<.02f,"Squeezing in free air collapses the bag without chest rise");
 Check(right.hasSelection&&!left.hasSelection,"Supporting hand keeps the mask while the opposite hand squeezes the bulb");
 lc=0;await Wait(520);Check(bvm.WithoutRise==1&&bvm.Compression<.05f,"Releasing the bulb refills it and records one missed stroke");
 async System.Threading.Tasks.Task FollowFace(float seconds, float separation, bool followBulb)
 {
   float deadline=Time.realtimeSinceStartup+seconds;
   do {
     await UnityEngine.Awaitable.NextFrameAsync();
     var fitted=EMS.Training.EMSTreatmentFit.FacePose(head);
     rp=new Pose(fitted.position+fitted.rotation*Vector3.up*separation,fitted.rotation);
     if(followBulb)lp=new Pose(bvm.Bulb.position,rp.rotation);
   }while(Time.realtimeSinceStartup<deadline);
 }
 await FollowFace(.60f,.23f,false);
 await FollowFace(.76f,.014f,true);
 var face=EMS.Training.EMSTreatmentFit.FacePose(head);
 Check(bvm.Contact>.55f,"Mask at face registers aligned contact, contact="+bvm.Contact+" delta="+(tool.transform.position-face.position));
 Capture("Bag at face",Vector3.Lerp(face.position,bvm.Bulb.position,.4f));
 float maxRise=0;for(int i=1;i<=6;i++){lc=i/6f;await FollowFace(.055f,.014f,true);maxRise=Mathf.Max(maxRise,bvm.Rise);}
 Capture("Bag squeezed",Vector3.Lerp(face.position,bvm.Bulb.position,.4f));
 var skin=c.patient.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.name=="outfit_top");
 int shape=skin.sharedMesh.GetBlendShapeIndex("Bag-mask chest rise");
 Check(maxRise>.40f&&shape>=0&&skin.GetBlendShapeWeight(shape)>12,"Aligned optical squeeze lifts rendered shirt proportionally; rise="+maxRise);
 if(shape>=0){float weight=skin.GetBlendShapeWeight(shape);var raised=Bake(skin);skin.SetBlendShapeWeight(shape,0);var flat=Bake(skin);skin.SetBlendShapeWeight(shape,weight);Check(raised.Zip(flat,(a,b)=>Vector3.Dot(a-b,c.patient.up)).Max()>.006f,"Actual garment vertices lift over the chest");}
 lc=0;await FollowFace(.70f,.014f,true);Check(bvm.WithRise==1&&bvm.WithoutRise==1,"One squeeze and refill creates one debrief entry per attempt; "+bvm.WithRise+"/"+bvm.WithoutRise);
 pinch=0;await Wait(200);c.Case.Pause();await Wait(180);Check(bvm.Rise==0&&bvm.Compression==0,"Pause clears chest response and bag deformation");
 c.Case.Start();await Wait(180);var review=c.QuestTools.Palette.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b=>b.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t=>t.text.Contains("Pause & review")));
 var rect=(RectTransform)review.transform;var pos=rect.TransformPoint(rect.rect.center);var normal=rect.forward;
 rp=new Pose(pos-normal*.38f,Quaternion.LookRotation(normal,rect.up));rayPose=rp;lp.position=c.patient.position+c.patient.up*.65f;aim=true;await Wait(550);
 var ray=right.transform.parent.parent.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>(true).First(x=>x.name.Contains("Right"));
 bool hit=ray.TryGetCurrentUIRaycastResult(out var ui);Check(hit&&ui.gameObject.GetComponentInParent<UnityEngine.UI.Button>()==review,"Native hand aim ray targets existing review button; hit="+(hit?ui.gameObject.name:"none"));
 pinch=.95f;await Wait(175);pinch=0;await Wait(320);
 Check(c.QuestTools.ReviewOpen,"Air pinch clicks the floating review through XR UI");
 var logs=c.Case.Log;Check(logs.Any(e=>e.kind=="bvm-visible-rise")&&logs.Any(e=>e.kind=="bvm-little-rise"),"Debrief retains timestamped successful and missed bag strokes");
 c.QuestTools.SetReview(false);c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await Wait();Check(bvm.WithRise==0&&bvm.WithoutRise==0,"New encounter clears bag-mask observations");
 c.Placement.Reposition();rp=new Pose(c.patient.position+c.patient.right*1.3f+c.patient.up,Quaternion.LookRotation(Vector3.down,c.patient.forward));rayPose=rp;await Wait(400);
 pinch=.93f;await Wait(350);pinch=0;await Wait(480);
 Check(c.Calibrated&&!c.Placement.Editing,"Hand aim and pinch confirm the Editor floor through the normal placement path");
 var play=c.GetComponentsInChildren<UnityEngine.UI.Button>(true).Concat(UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)).FirstOrDefault(b=>b.gameObject.activeInHierarchy&&b.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t=>t.text=="Play"));
 if(play){
   var br=(RectTransform)play.transform;var bp=br.TransformPoint(br.rect.center);rp=new Pose(bp-br.forward*.40f,Quaternion.LookRotation(br.forward,br.up));rayPose=rp;await Wait(480);
   pinch=.93f;await Wait(170);pinch=0;await Wait(320);
 }
 Check(c.Case.Running,"Hand ray starts the placed scenario using the floating Play button");
}catch(Exception e){log.Add("FAIL "+e);}
finally{
 send=false;UnityEngine.InputSystem.InputSystem.onAfterUpdate-=Feed;lose.Invoke(ro,null);lose.Invoke(lo,null);ro.enabled=true;lo.enabled=true;
 foreach(var h in all){if(h.hasSelection)h.interactionManager.CancelInteractorSelection((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)h);var z=initial[h];h.selectInput=z.Item1;h.activateInput=z.Item2;h.transform.SetLocalPositionAndRotation(z.Item3,z.Item4);}
 foreach(var d in driver)if(d.Key)d.Key.enabled=d.Value;c.QuestTools.SetReview(false);c.Case.Pause();
}
System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"airway-and-hands.txt",log);
}Verify();return "Testing physical limb grips, hand-driven equipment, ventilation and floating UI";
