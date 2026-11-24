System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
var lines=new System.Collections.Generic.List<string>();void Check(bool ok,string msg)=>lines.Add((ok?"PASS ":"FAIL ")+msg);
var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var p=c.patient;var rig=p.GetComponent<EMS.Training.EMSPatientRigMotion>();
var directory=(UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"";var frames=System.IO.Path.Combine(directory,"performance-frames");System.IO.Directory.CreateDirectory(frames);
var camera=new GameObject("Patient performance verification").AddComponent<Camera>();camera.CopyFrom(c.viewCamera);camera.stereoTargetEye=StereoTargetEyeMask.None;camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.24f,.26f,.28f);
var rt=new RenderTexture(680,460,24);rt.Create();var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);var old=RenderTexture.active;
Transform Bone(string n)=>rig.RigRoot.GetComponentsInChildren<Transform>(true).First(b=>b.name==n);
var state=EMS.Training.DemoPatientState.ResponsiveDistressed;
void Shot(string name){camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();System.IO.File.WriteAllBytes(System.IO.Path.Combine(frames,name+".png"),tex.EncodeToPNG());}
var layers=p.GetComponentsInChildren<Renderer>(true).Select(r=>r.gameObject).Distinct().ToDictionary(g=>g,g=>g.layer);
var surface=GameObject.CreatePrimitive(PrimitiveType.Cube);surface.name="Preview floor";surface.layer=28;surface.transform.SetParent(p,false);
surface.transform.localScale=new Vector3(9,.012f,9);surface.transform.localPosition=Vector3.down*.008f;surface.GetComponent<Collider>().enabled=false;
var mat=new Material(Resources.Load<Material>("Materials/OccludedEquipment"));mat.SetColor("_BaseColor",new Color(.43f,.45f,.44f));surface.GetComponent<Renderer>().sharedMaterial=mat;
foreach(var g in layers.Keys)g.layer=28;camera.cullingMask=1<<28;
try{
 if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await System.Threading.Tasks.Task.Delay(350);rig.MotionPaused=false;
 var head=Bone("head");var wrist=Bone("wrist.L");var support=Bone("wrist.R");var elbow=Bone("lowerarm01.R");var ankle=Bone("foot.L");var knee=Bone("lowerleg01.L");var hip=Bone("upperleg01.L");
 var skin=Bone("AvatarHead").GetComponent<SkinnedMeshRenderer>();var brow=skin.sharedMesh.GetBlendShapeIndex("Guarded brow");var jaw=skin.sharedMesh.GetBlendShapeIndex("Retch jaw release");
 var guard=rig.Guarding;var episode=guard.Episode;var worldAnchor=p.position;
 rig.Sample(1.65f,state);var raised=wrist.position;var active=guard.GuardAmount;float expressive=guard.WinceAmount;
 Check(active>.62f&&expressive>.6f&&skin.GetBlendShapeWeight(brow)>55,"Distressed patient guards the injured side and tightens the brow");
 var m=new Mesh();skin.BakeMesh(m);var tense=m.vertices;guard.Remove();skin.BakeMesh(m);float browMotion=tense.Zip(m.vertices,(a,b)=>Vector3.Distance(a,b)).Max();UnityEngine.Object.Destroy(m);
 Check(Vector3.Distance(raised,wrist.position)>.025f&&browMotion>.001f,"Guarding moves the wrist and actual facial vertices beyond the underlying pose");
 rig.Sample(1.65f,EMS.Training.DemoPatientState.LessResponsive);Check(guard.GuardAmount<active*.15f,"Reduced responsiveness attenuates voluntary guarding");
 rig.Sample(1.65f,EMS.Training.DemoPatientState.InstructorImprovement);Check(guard.GuardAmount<active*.4f&&guard.GuardAmount>active*.2f,"Improving state has an intermediate guarding effort");
 rig.Sample(5,state);float baseline=guard.WinceAmount;rig.TryReact(EMS.Training.EMSDemoReaction.WoundStartle);rig.Reactions.Advance(.19f);rig.Sample(5,state);
 Check(guard.WinceAmount>baseline+.4f,"Direct contact intensifies the wince within the first fifth of a second");
 rig.Reactions.Advance(1.5f);rig.Sample(5,state);Check(Mathf.Abs(guard.WinceAmount-baseline)<.02f,"Contact reaction settles back into ongoing performance");
 rig.Sample(11.5f,state);Check(episode.Support>.95f&&episode.Heave==0,"Patient plants the supporting hand before retching");
 var refHip=hip.position;var refKnee=knee.position;var refAnkle=ankle.position;var refWound=c.wound.position;var anchor=p.position;
 float error=0,skate=0,leg=0,reach=0,minElbow=10,maxHead=0,minHand=10;bool air=false,mouthOpened=false;
 var baseHead=head.position;var shoulder=Bone("upperarm01.R");float upperLength=Vector3.Distance(shoulder.position,elbow.position),foreLength=Vector3.Distance(elbow.position,support.position);
 rig.MotionPaused=true;
 var camTarget=p.TransformPoint(new Vector3(-.008f,.12f,.00f));
 camera.transform.position=p.TransformPoint(new Vector3(-1.57f,1.35f,-.36f));camera.transform.LookAt(camTarget,p.up);camera.fieldOfView=42;camera.nearClipPlane=.025f;
 for(int i=0;i<=100;i++){
   float t=9.2f+i*.1f;rig.Sample(t,state);
   if(t>=12.8f&&t<=15.6f){
     skate=Mathf.Max(skate,Vector3.Distance(support.position,episode.Plant));leg=Mathf.Max(leg,Vector3.Distance(ankle.position,refAnkle),Vector3.Distance(knee.position,refKnee),Vector3.Distance(hip.position,refHip),Vector3.Distance(c.wound.position,refWound));
     minElbow=Mathf.Min(minElbow,p.InverseTransformPoint(elbow.position).y);minHand=Mathf.Min(minHand,p.InverseTransformPoint(support.position).y);
     error=Mathf.Max(error,Mathf.Abs(Vector3.Distance(shoulder.position,elbow.position)-upperLength),Mathf.Abs(Vector3.Distance(elbow.position,support.position)-foreLength));
     maxHead=Mathf.Max(maxHead,p.InverseTransformVector(head.position-baseHead).y);reach=Mathf.Max(reach,-p.InverseTransformVector(head.position-baseHead).x);
   }
   air|=episode.Expelling;mouthOpened|=jaw>=0&&skin.GetBlendShapeWeight(jaw)>70;
   // Unity uploads skinned vertices after Update, even when bone transforms are set synchronously.
   await System.Threading.Tasks.Task.Delay(48);
   Shot(i.ToString("D3"));
 }
 Check(skate<.018f,"Planted wrist stays within 18 mm of its floor contact; measured "+(skate*1000).ToString("F1")+" mm");
 Check(minElbow>=.012f&&minHand>=.015f,"Supporting elbow and wrist stay above the calibrated floor: "+minElbow.ToString("F3")+", "+minHand.ToString("F3")+" m");
 Check(error<.0015f,"Upper arm and forearm retain their lengths under load");
 Check(reach>.08f&&maxHead>.08f,"Head travels toward support and rises with the trunk: "+reach.ToString("F2")+" m sideways, "+maxHead.ToString("F2")+" m up");
 Check(leg<.006f,"Injured hip, knee, ankle and wound stay within 6 mm throughout the heaves: "+(leg*1000).ToString("F2")+" mm");
 Check(air&&mouthOpened,"Mouth opens and visible emesis leaves the turned face during expulsion");
 Check(episode.Support==0&&episode.Heave==0&&p.position==anchor,"Patient settles with the placement anchor unchanged");
 rig.Sample(14.84f,EMS.Training.DemoPatientState.LessResponsive);Check(episode.Support==0&&!episode.Expelling,"Less-responsive patient skips the voluntary push and emesis");
 rig.ResetPlayback();Check(!p.Find("Emesis on patient floor").gameObject.activeSelf,"Reset clears floor residue from the previous encounter");
}catch(Exception e){lines.Add("FAIL "+e);}finally{foreach(var kv in layers)if(kv.Key)kv.Key.layer=kv.Value;UnityEngine.Object.Destroy(surface);UnityEngine.Object.Destroy(mat);c.Case.Pause();rig.ResetPlayback();camera.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.Destroy(camera.gameObject);UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);}
System.IO.File.WriteAllLines(directory+"guarding-test.txt",lines);
}
Verify();return "Checking support, protective movement, injury stability, facial response and emesis";
