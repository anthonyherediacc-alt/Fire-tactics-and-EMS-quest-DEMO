System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
var log=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>log.Add((b?"PASS ":"FAIL ")+s);
var c=UnityEngine.Object.FindAnyObjectByType<EMS.Training.EMSTrainingController>();
var hands=UnityEngine.Object.FindObjectsByType<EMS.Training.EMSControllerHands>(UnityEngine.FindObjectsSortMode.None);
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var saved=new System.Collections.Generic.Dictionary<EMS.Training.EMSControllerHands,(UnityEngine.InputSystem.InputAction,UnityEngine.InputSystem.InputAction)>();
var poses=new System.Collections.Generic.Dictionary<UnityEngine.Transform,UnityEngine.Pose>();
var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>();var enabled=drivers.ToDictionary(x=>x,x=>x.enabled);
var gamepad=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
var grip=new UnityEngine.InputSystem.InputAction("Test grip",UnityEngine.InputSystem.InputActionType.Value,"<Gamepad>/leftTrigger");var trigger=new UnityEngine.InputSystem.InputAction("Test trigger",UnityEngine.InputSystem.InputActionType.Value,"<Gamepad>/rightTrigger");grip.Enable();trigger.Enable();
var type=typeof(EMS.Training.EMSControllerHands);var cam=new UnityEngine.GameObject("Hands and limbs evidence").AddComponent<UnityEngine.Camera>();cam.CopyFrom(c.viewCamera);cam.enabled=false;
var rt=new UnityEngine.RenderTexture(1400,1000,24);rt.Create();var tex=new UnityEngine.Texture2D(1400,1000,UnityEngine.TextureFormat.RGB24,false);var old=UnityEngine.RenderTexture.active;
async System.Threading.Tasks.Task Wait(int ms=200)=>await System.Threading.Tasks.Task.Delay(ms);
void Capture(string name,UnityEngine.Vector3 pos,UnityEngine.Vector3 look){cam.transform.position=pos;cam.transform.LookAt(look);cam.targetTexture=rt;cam.Render();UnityEngine.RenderTexture.active=rt;tex.ReadPixels(new UnityEngine.Rect(0,0,1400,1000),0,0);tex.Apply();System.IO.File.WriteAllBytes((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+""+name+".png",UnityEngine.ImageConversion.EncodeToPNG(tex));}
UnityEngine.Vector3[] Bake(UnityEngine.SkinnedMeshRenderer r){var m=new UnityEngine.Mesh();r.BakeMesh(m);var v=m.vertices.Select(p=>r.transform.TransformPoint(p)).ToArray();UnityEngine.Object.Destroy(m);return v;}
try{
c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);c.Case.Start();await Wait();
int frame=UnityEngine.Time.frameCount;foreach(var d in drivers)d.enabled=false;
foreach(var hand in hands){saved[hand]=((UnityEngine.InputSystem.InputAction)type.GetField("grip",flags).GetValue(hand),(UnityEngine.InputSystem.InputAction)type.GetField("trigger",flags).GetValue(hand));poses[hand.transform]=new UnityEngine.Pose(hand.transform.position,hand.transform.rotation);type.GetField("grip",flags).SetValue(hand,grip);type.GetField("trigger",flags).SetValue(hand,trigger);bool left=hand.name.Contains("Left");hand.transform.SetPositionAndRotation(c.patient.TransformPoint(new UnityEngine.Vector3(left?-.14f:.14f,.75f,0)),c.patient.rotation);}
UnityEngine.InputSystem.InputSystem.QueueStateEvent(gamepad,new UnityEngine.InputSystem.LowLevel.GamepadState());await Wait();
var open=hands.ToDictionary(h=>h,h=>Bake(h.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>()));
Capture("hands-open",c.patient.TransformPoint(new UnityEngine.Vector3(0,1.13f,-.36f)),c.patient.TransformPoint(new UnityEngine.Vector3(0,.75f,.06f)));
UnityEngine.InputSystem.InputSystem.QueueStateEvent(gamepad,new UnityEngine.InputSystem.LowLevel.GamepadState{leftTrigger=1,rightTrigger=1});await Wait();
foreach(var hand in hands){var closed=Bake(hand.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>());var delta=closed.Zip(open[hand],(a,b)=>UnityEngine.Vector3.Distance(a,b)).Max();Check(delta>.02f,"Visible finger mesh curls on "+hand.name+"; max displacement="+delta);}
Capture("hands-closed",c.patient.TransformPoint(new UnityEngine.Vector3(0,1.13f,-.36f)),c.patient.TransformPoint(new UnityEngine.Vector3(0,.75f,.06f)));
UnityEngine.InputSystem.InputSystem.QueueStateEvent(gamepad,new UnityEngine.InputSystem.LowLevel.GamepadState());await Wait();
// Use XRI selection to move the wrist, and inspect the actual end bone and baked garment vertices.
var handling=c.patient.GetComponent<EMS.Training.EMSPatientHandling>();var wrist=handling.Handles.First(h=>h.name.Contains("wrist.L"));
var bone=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="wrist.L");
var upper=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="upperarm01.L");var elbow=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="lowerarm01.L");
var body=c.patient.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>().First(r=>r.name=="AvatarBody");
var direct=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(UnityEngine.FindObjectsSortMode.None).First(h=>h.name.Contains("Right"));
var root=c.patient.position;var boneStart=bone.position;var poseStart=Bake(body);var lengthA=UnityEngine.Vector3.Distance(upper.position,elbow.position);var lengthB=UnityEngine.Vector3.Distance(elbow.position,bone.position);
Capture("limb-before",c.patient.TransformPoint(new UnityEngine.Vector3(1.6f,1.4f,-1.1f)),c.patient.TransformPoint(new UnityEngine.Vector3(0,.25f,.25f)));
direct.transform.position=wrist.transform.position;direct.StartManualInteraction((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)wrist);await Wait(100);direct.transform.position+=c.patient.up*.25f;await Wait(450);
await UnityEngine.Awaitable.EndOfFrameAsync();
var posed=Bake(body);Check(UnityEngine.Vector3.Distance(boneStart,bone.position)>.12f,"Patient wrist bone moves, not only interaction handle; "+boneStart+" to "+bone.position+" hand "+direct.transform.position+" selected "+direct.hasSelection);
Check(posed.Zip(poseStart,(a,b)=>UnityEngine.Vector3.Distance(a,b)).Count(d=>d>.025f)>40,"Visible patient mesh deforms during limb manipulation");
Check(UnityEngine.Mathf.Abs(UnityEngine.Vector3.Distance(upper.position,elbow.position)-lengthA)<.002f&&UnityEngine.Mathf.Abs(UnityEngine.Vector3.Distance(elbow.position,bone.position)-lengthB)<.002f,"Limb lengths preserved");
Check(UnityEngine.Vector3.Distance(root,c.patient.position)<.00001f,"Limb posing preserves world anchor");
Capture("limb-after",c.patient.TransformPoint(new UnityEngine.Vector3(1.6f,1.4f,-1.1f)),c.patient.TransformPoint(new UnityEngine.Vector3(0,.25f,.25f)));
if(direct.hasSelection)direct.EndManualInteraction();await UnityEngine.Awaitable.EndOfFrameAsync();var released=bone.position;await Wait(300);await UnityEngine.Awaitable.EndOfFrameAsync();Check(UnityEngine.Vector3.Distance(released,bone.position)<.05f,"Released wrist retains pose within animated-body tolerance");
c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await Wait(250);await UnityEngine.Awaitable.EndOfFrameAsync();
var resetPosition=bone.position;var motion=c.patient.GetComponent<EMS.Training.EMSPatientRigMotion>();motion.Sample(0,EMS.Training.DemoPatientState.ResponsiveDistressed);
Check(!handling.IsPosed(upper)&&Vector3.Distance(resetPosition,bone.position)<.01f&&Vector3.Distance(resetPosition,released)>.10f,"New encounter restores the time-zero animated wrist pose; "+resetPosition+" vs "+bone.position);
// Recall from a camera directly over the body must choose a patient-side location.
var originalCamera=new UnityEngine.Pose(c.viewCamera.transform.position,c.viewCamera.transform.rotation);c.viewCamera.transform.SetPositionAndRotation(c.patient.TransformPoint(new UnityEngine.Vector3(0,1.6f,-.7f)),c.patient.rotation);c.QuestTools.Physical.BringTrayWithinReach();
var tray=c.QuestTools.Physical.Tray;var local=c.patient.InverseTransformPoint(tray.position);var rot=UnityEngine.Quaternion.Inverse(c.patient.rotation)*tray.rotation;var right=rot*UnityEngine.Vector3.right;var forward=rot*UnityEngine.Vector3.forward;float hx=UnityEngine.Mathf.Abs(right.x)*.58f+UnityEngine.Mathf.Abs(forward.x)*.33f;
Check(UnityEngine.Mathf.Abs(local.x)-hx>=.50f,"Recall leaves patient clear of tray footprint: "+local);Check(UnityEngine.Vector3.Distance(root,c.patient.position)<.00001f,"Tray recall preserves patient anchor");
c.viewCamera.transform.SetPositionAndRotation(originalCamera.position,originalCamera.rotation);
Check(UnityEngine.Time.frameCount>frame+15,"Checks ran across advancing Play frames");
}catch(System.Exception e){log.Add("FAIL "+e);}
finally{foreach(var p in saved){type.GetField("grip",flags).SetValue(p.Key,p.Value.Item1);type.GetField("trigger",flags).SetValue(p.Key,p.Value.Item2);}foreach(var p in poses)p.Key.SetPositionAndRotation(p.Value.position,p.Value.rotation);foreach(var p in enabled)if(p.Key)p.Key.enabled=p.Value;grip.Dispose();trigger.Dispose();UnityEngine.InputSystem.InputSystem.RemoveDevice(gamepad);c.Case.Pause();UnityEngine.RenderTexture.active=old;UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(cam.gameObject);}
System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"hands-limbs-test.txt",log);
}
Verify();return "Checking controller hand deformation, patient limb mesh and recall clearance";


