System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
var rows=new System.Collections.Generic.List<string>();void Check(bool ok,string msg)=>rows.Add((ok?"PASS ":"FAIL ")+msg);
var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var p=c.patient;
var motion=p.GetComponent<EMS.Training.EMSPatientRigMotion>();var blood=c.GetComponent<EMS.Training.EMSWoundFlow>();
var wait= new System.Func<int,System.Threading.Tasks.Task>(ms=>System.Threading.Tasks.Task.Delay(ms));
var clips=motion.clips;
var folder=(UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"";
var camera=new GameObject("Active wound verification camera").AddComponent<Camera>();camera.CopyFrom(c.viewCamera);camera.enabled=false;camera.stereoTargetEye=StereoTargetEyeMask.None;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.28f,.29f,.29f);camera.nearClipPlane=.02f;
var rt=new RenderTexture(760,490,24);rt.Create();var tex=new Texture2D(760,490,TextureFormat.RGB24,false);var old=RenderTexture.active;
try{
 if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);await wait(250);await UnityEngine.Awaitable.EndOfFrameAsync();
 Check(blood.Falling==0&&blood.Deposits==0,"Fresh encounter has no airborne or newly deposited blood; "+blood.Falling+"/"+blood.Deposits+", running="+c.Case.Running);
 c.Case.Start();for(int n=0;n<40&&c.Case.Elapsed<1.1f;n++)await wait(100);await UnityEngine.Awaitable.EndOfFrameAsync();var group=p.Find("Active wound and deposited blood");
 var jet=group.Find("Pulsatile blood stream").GetComponent<MeshFilter>();var wet=group.Find("New blood on floor").GetComponent<MeshRenderer>();
 Check(blood.Flow>.95f&&jet.GetComponent<MeshRenderer>().enabled&&blood.Falling>=4,"Untreated injury emits a connected visible stream; flow="+blood.Flow+" airborne="+blood.Falling);
 Check(blood.Deposits>0&&wet.enabled&&wet.sharedMaterial.shader.name=="EMS/PatientBloodFilm","Impacts add a translucent wet deposit on the floor");
 var outlet=c.wound.InverseTransformPoint(blood.Outlet);var patch=blood.FirstDeposit;
 var dir=p.InverseTransformDirection(c.wound.right);
 float shortest=10,longest=0;
 var directory=System.IO.Path.Combine(folder,"flow-frames");System.IO.Directory.CreateDirectory(directory);
 var focus=blood.Outlet+p.right*.11f;camera.transform.position=focus+p.TransformVector(new Vector3(.28f,.52f,-.62f));camera.transform.LookAt(focus,p.up);camera.fieldOfView=38;
 for(int i=0;i<35;i++){await wait(48);await UnityEngine.Awaitable.EndOfFrameAsync();
    var local=p.InverseTransformPoint(blood.Outlet);var mesh=jet.sharedMesh;var vertices=mesh.vertices;var used=mesh.triangles;
    if(used.Length>0){float reach=used.Max(n=>Vector3.Dot(vertices[n]-local,dir));shortest=Mathf.Min(shortest,reach);longest=Mathf.Max(longest,reach);}
    camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,i.ToString("D3")+".png"),tex.EncodeToPNG());
 }
 Check(longest>.20f&&longest-shortest>.10f,"Pulse changes actual stream reach; range "+shortest.ToString("F2")+" to "+longest.ToString("F2")+" m");
 c.Case.Pause();await wait(130);var frozen=jet.sharedMesh.vertices;int deposits=blood.Deposits;await wait(230);
 Check(frozen.SequenceEqual(jet.sharedMesh.vertices)&&deposits==blood.Deposits,"Paused case freezes airborne blood and floor growth");
 var hip=c.wound.parent;var q=hip.localRotation;var original=blood.Outlet;hip.rotation=Quaternion.AngleAxis(32,p.forward)*hip.rotation;
 Check(Vector3.Distance(original,blood.Outlet)>.006f&&Vector3.Distance(outlet,c.wound.InverseTransformPoint(blood.Outlet))<.0001f,"Source stays registered when the injured thigh rotates");
 Check(Vector3.Distance(patch,blood.FirstDeposit)<.0001f,"Deposited blood stays on the floor when the leg moves");hip.localRotation=q;
 c.Case.Start();await wait(150);c.Case.ApplyVirtualTreatment("tourniquet");await wait(1050);
 Check(blood.Flow<.01f&&blood.Falling==0&&!jet.GetComponent<MeshRenderer>().enabled&&wet.enabled,"Accepted hemorrhage control ends new flow while the floor remains stained");
 c.Case.Pause();c.NewEncounter(EMS.Training.Encounter.DelayedInfection);c.Case.Start();await wait(500);
 Check(!group.gameObject.activeSelf&&blood.Deposits==0,"Delayed-infection encounter clears and suppresses the acute wound stream");
 c.Case.Pause();c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await wait(150);
 motion.clips=System.Array.Empty<AnimationClip>();motion.MotionPaused=false;var state=EMS.Training.DemoPatientState.ResponsiveDistressed;motion.Sample(6.1f,state);
 var t=motion.RigRoot.GetComponentsInChildren<Transform>();var head=t.First(b=>b.name=="head");var lower=t.First(b=>b.name=="lowerarm01.R");
 var h0=head.rotation;var e0=lower.rotation;var ankle=t.First(b=>b.name=="foot.L");var a0=ankle.position;
 Check(motion.Procedural&&motion.IsConfigured&&motion.TryReact(EMS.Training.EMSDemoReaction.WoundStartle),"Default patient responds with zero animation clips assigned");
 for(int i=1;i<=14;i++){motion.Reactions.Advance(.016f);motion.Sample(6.1f+.016f*i,state);}
 Check(motion.Recoil>.65f&&Quaternion.Angle(h0,head.rotation)>12&&Quaternion.Angle(e0,lower.rotation)>16,"Procedural recoil drives head and free arm sharply; head "+Quaternion.Angle(h0,head.rotation).ToString("F1")+"°, arm "+Quaternion.Angle(e0,lower.rotation).ToString("F1")+"°");
 Check(Vector3.Distance(a0,ankle.position)<.001f,"Forceful reaction preserves the injured ankle position");
 motion.Sample(6.36f,EMS.Training.DemoPatientState.LessResponsive);motion.Sample(7.36f,EMS.Training.DemoPatientState.LessResponsive);
 Check(motion.Recoil<.12f,"Reduced responsiveness limits procedural motor drive");
}catch(Exception e){rows.Add("FAIL "+e);}finally{motion.clips=clips;c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.Case.Pause();camera.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.Destroy(camera.gameObject);UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);}
System.IO.File.WriteAllLines(folder+"flow-and-recoil-test.txt",rows);}
Verify();return "Testing two-phase bleeding, treatment, world contact and clip-free reactive movement";
