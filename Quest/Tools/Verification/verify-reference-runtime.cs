System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
var log=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>log.Add((b?"PASS ":"FAIL ")+s);
var c=UnityEngine.Object.FindAnyObjectByType<EMS.Training.EMSTrainingController>();var station=c.QuestTools.Physical;
var direct=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(UnityEngine.FindObjectsSortMode.None).First(x=>x.name.Contains("Right"));
var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>();var states=drivers.ToDictionary(x=>x,x=>x.enabled);
var headPose=new UnityEngine.Pose(c.viewCamera.transform.position,c.viewCamera.transform.rotation);
var cam=new UnityEngine.GameObject("Reference equipment camera").AddComponent<UnityEngine.Camera>();cam.CopyFrom(c.viewCamera);cam.enabled=false;var rt=new UnityEngine.RenderTexture(1400,1000,24);rt.Create();var tex=new UnityEngine.Texture2D(1400,1000,UnityEngine.TextureFormat.RGB24,false);var old=UnityEngine.RenderTexture.active;
async System.Threading.Tasks.Task Wait(int ms=250)=>await System.Threading.Tasks.Task.Delay(ms);
void Capture(string name,UnityEngine.Vector3 p,UnityEngine.Vector3 target){cam.transform.position=p;cam.transform.LookAt(target);cam.targetTexture=rt;cam.Render();UnityEngine.RenderTexture.active=rt;tex.ReadPixels(new UnityEngine.Rect(0,0,1400,1000),0,0);tex.Apply();System.IO.File.WriteAllBytes((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+""+name+".png",UnityEngine.ImageConversion.EncodeToPNG(tex));}
try{
c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);c.Case.Start();foreach(var d in drivers)d.enabled=false;await Wait();
var stetho=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Stethoscope);var tether=stetho.GetComponent<EMS.Training.EMSStethoscopeTether>();
Check(stetho.GetComponentsInChildren<UnityEngine.Transform>(true).Any(t=>t.name.Contains("BlenderStethoscopeChestpiece")),"Reference-modeled chestpiece is the live physical tool");
Check(stetho.GetComponentsInChildren<UnityEngine.Transform>(true).Any(t=>t.name.Contains("BlenderStethoscopeHeadset")),"Reference-modeled headset is used by the tether");
Check(tether.ConnectionPoint&&UnityEngine.Vector3.Distance(tether.ConnectionPoint.localPosition,new UnityEngine.Vector3(0,0,.0578f))<.0001f,"Flexible tube uses the modeled stem endpoint");
var cuff=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.BloodPressureCuff);var band=cuff.transform.Find("Upper-arm fabric cuff").GetComponent<UnityEngine.MeshFilter>();Check(band.sharedMesh.normals.All(n=>n.sqrMagnitude>.99f),"Cuff has valid inside/outside shading normals");
Capture("tray-revised",station.Tray.TransformPoint(new UnityEngine.Vector3(0,.7f,-.3f)),station.Tray.position);
direct.transform.position=stetho.transform.position;direct.StartManualInteraction((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)stetho.Grab);await Wait();
direct.transform.position+=UnityEngine.Vector3.up*.5f;await Wait(400);direct.transform.position=c.patient.TransformPoint(new UnityEngine.Vector3(.1f,1.3f,-.2f));await Wait(450);
Check(stetho.Held&&tether.enabled&&tether.Earpiece.gameObject.activeSelf,"Grabbing exposes the wearable headset and live tube");
Check(UnityEngine.Vector3.Distance(tether.Tube.Start,tether.Connection)<.004f&&UnityEngine.Vector3.Distance(tether.Tube.End,tether.Neck)<.004f,"Both flexible tube ends remain connected");
var offset=c.viewCamera.transform.InverseTransformPoint(tether.Earpiece.position);Check(UnityEngine.Vector3.Distance(offset,new UnityEngine.Vector3(0,-.19f,.06f))<.001f,"Earpiece stays head-bound, not controller-bound");
var before=tether.Earpiece.position;c.viewCamera.transform.position+=c.patient.right*.15f;await Wait();Check(UnityEngine.Vector3.Distance(tether.Earpiece.position-before,c.patient.right*.15f)<.003f,"Earpiece follows a head movement");
Capture("stethoscope-held",stetho.transform.position+c.patient.TransformDirection(new UnityEngine.Vector3(.12f,.16f,-.22f)),stetho.transform.position);
Capture("stethoscope-worn",c.viewCamera.transform.position+c.patient.TransformDirection(new UnityEngine.Vector3(.35f,.08f,.4f)),tether.Earpiece.position+c.patient.up*.08f);
if(direct.hasSelection)direct.EndManualInteraction();await Wait();Check(!tether.enabled&&!tether.Earpiece.gameObject.activeSelf,"Releasing hides the worn assembly");
// Trigger the same entry-contact path used by a bare controller hand at the wound.
var motion=c.patient.GetComponent<EMS.Training.EMSPatientRigMotion>();int count=motion.Reactions.Count;
direct.transform.position=c.wound.position;await Wait();Check(motion.Reactions.Count==count+1,"Bare hand entering wound volume triggers patient reaction");
await Wait(2100);Check(motion.Reactions.Count==count+1,"Sustained wound contact does not repeatedly retrigger");direct.transform.position+=c.patient.up*.4f;
}catch(System.Exception e){log.Add("FAIL "+e);}
finally{if(direct.hasSelection)direct.EndManualInteraction();c.viewCamera.transform.SetPositionAndRotation(headPose.position,headPose.rotation);foreach(var s in states)if(s.Key)s.Key.enabled=s.Value;c.Case.Pause();UnityEngine.RenderTexture.active=old;UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(cam.gameObject);}
System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"reference-runtime-test.txt",log);
}
Verify();return "Checking integrated Blender stethoscope, cuff normals and physical wound reactions";


