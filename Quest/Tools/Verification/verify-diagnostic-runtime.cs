System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
 var log=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>log.Add((b?"PASS ":"FAIL ")+s);
 var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var station=c.QuestTools.Physical;var h=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(UnityEngine.FindObjectsSortMode.None).First(x=>x.name.Contains("Right"));var select=h.selectInput;var activate=h.activateInput;
 var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>();var states=drivers.ToDictionary(x=>x,x=>x.enabled);
 var cam=new UnityEngine.GameObject("Diagnostic equipment evidence").AddComponent<UnityEngine.Camera>();cam.CopyFrom(c.viewCamera);cam.enabled=false;cam.fieldOfView=38;var rt=new UnityEngine.RenderTexture(1400,1000,24);rt.Create();var tex=new UnityEngine.Texture2D(1400,1000,UnityEngine.TextureFormat.RGB24,false);var old=UnityEngine.RenderTexture.active;
 async System.Threading.Tasks.Task Wait(int ms=200)=>await System.Threading.Tasks.Task.Delay(ms);
 void Capture(string name,UnityEngine.Vector3 p,UnityEngine.Vector3 target){cam.transform.position=p;cam.transform.LookAt(target);cam.targetTexture=rt;cam.Render();UnityEngine.RenderTexture.active=rt;tex.ReadPixels(new UnityEngine.Rect(0,0,1400,1000),0,0);tex.Apply();System.IO.File.WriteAllBytes((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+""+name+".png",UnityEngine.ImageConversion.EncodeToPNG(tex));}
 async System.Threading.Tasks.Task Grab(EMS.Training.EMSPhysicalTool t){h.selectInput.QueueManualState(false,0);await Wait();h.transform.SetPositionAndRotation(t.transform.position,t.transform.rotation);UnityEngine.Physics.SyncTransforms();await Wait(250);h.selectInput.QueueManualState(true,1);await Wait(300);Check(t.Held,"Native grip selects "+t.Kind);}
 async System.Threading.Tasks.Task Release(){h.selectInput.QueueManualState(false,0);h.activateInput.QueueManualState(false,0);await Wait(350);}
 async System.Threading.Tasks.Task Carry(UnityEngine.Vector3 p,UnityEngine.Quaternion q){float clearance=UnityEngine.Mathf.Max(station.Tray.position.y+.3f,p.y+.35f);h.transform.position=new UnityEngine.Vector3(h.transform.position.x,clearance,h.transform.position.z);await Wait(300);h.transform.SetPositionAndRotation(new UnityEngine.Vector3(p.x,clearance,p.z),q);await Wait(300);h.transform.position=p;await Wait(450);}
 try{
  if(!c.Calibrated){c.Placement.SetRegisteredPreview(new UnityEngine.Pose(UnityEngine.Vector3.zero,UnityEngine.Quaternion.identity),1);await c.Placement.ConfirmAsync();}
  c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);c.Case.Start();foreach(var d in drivers)d.enabled=false;
  h.selectInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);h.activateInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);
  int frame=UnityEngine.Time.frameCount;await Wait(700);Check(UnityEngine.Time.frameCount>frame+5,"Player frames advance");var anchor=c.patient.position;
  Capture("diagnostic-tray",station.Tray.TransformPoint(new UnityEngine.Vector3(0,.95f,-.68f)),station.Tray.position);
  var clip=station.Tools.First(x=>x.Kind==EMS.Training.EMSProp.PulseOximeter);var lid=clip.transform.Find("Upper finger clip");Check(lid&&clip.Display.transform.IsChildOf(lid),"Clip screen and label belong to hinged lid");var localScreen=clip.Display.transform.localPosition;
  await Grab(clip);Check(UnityEngine.Quaternion.Angle(lid.localRotation,UnityEngine.Quaternion.identity)>20,"Clip opens around its rear hinge on pickup");Check(clip.Display.transform.localPosition==localScreen,"Screen follows lid without changing local fit");
  Capture("finger-clip-open",clip.transform.TransformPoint(new UnityEngine.Vector3(.11f,.15f,.16f)),clip.transform.position);
  var finger=station.Targets.First(x=>x.Tool==EMS.Training.EMSAssessmentTool.PulseOximeter);await Carry(finger.transform.position+c.patient.up*.025f,c.patient.rotation);await Release();await Wait(3000);Check(clip.Attached&&clip.Completed&&clip.Display.Content.Contains("bpm"),"Clipped instrument acquires authored pulse and saturation");
  Check(UnityEngine.Quaternion.Angle(lid.localRotation,UnityEngine.Quaternion.identity)<.1f,"Clip closes on release");Capture("finger-clip-fitted",clip.transform.position+c.patient.TransformDirection(new UnityEngine.Vector3(.20f,.24f,-.12f)),clip.transform.position);
  var cuff=station.Tools.First(x=>x.Kind==EMS.Training.EMSProp.BloodPressureCuff);var initialTab=cuff.Cuff.Tab.localScale;var upperArm=station.Targets.First(x=>x.Tool==EMS.Training.EMSAssessmentTool.BloodPressureCuff);
  Check(cuff.Cuff.MonitorConnection&&cuff.Cuff.Monitor.GetComponentsInChildren<UnityEngine.MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3)>5000,"Referenced automatic monitor and hose port are active");
  await Grab(cuff);await Carry(upperArm.transform.position+c.patient.up*.03f,c.patient.rotation);await Release();await Wait(4500);Check(cuff.Attached&&cuff.Cuff.IsFitted&&cuff.Completed,"Cuff fits and reads after native placement");
  var surface=cuff.Cuff.FittedSurface;Check(surface&&surface.sharedMesh.uv.Length==surface.sharedMesh.vertexCount&&surface.sharedMesh.uv.Select(x=>x.x).Distinct().Count()>20,"Skinned cuff has nondegenerate wrapped fabric UVs");Check(surface&&surface.sharedMaterial.GetTexture("_BaseMap"),"Fitted cuff retains woven fabric texture");
  await UnityEngine.Awaitable.EndOfFrameAsync();
  Check(UnityEngine.Vector3.Distance(cuff.Cuff.Hose.End,cuff.Cuff.MonitorConnection.position)<.002f,"Dynamic hose ends at the modeled socket; gap "+Vector3.Distance(cuff.Cuff.Hose.End,cuff.Cuff.MonitorConnection.position).ToString("F4")+" m");
  float minY=cuff.Cuff.Monitor.GetComponentsInChildren<UnityEngine.MeshFilter>().SelectMany(f=>f.sharedMesh.vertices.Select(v=>c.patient.InverseTransformPoint(f.transform.TransformPoint(v)).y)).Min();Check(minY>=-.001f&&minY<.01f,"Monitor rubber feet sit on the actual patient floor");
  Capture("cuff-fitted-detail",cuff.transform.position+c.patient.TransformDirection(new UnityEngine.Vector3(.25f,.35f,-.20f)),cuff.transform.position);Capture("bp-monitor-detail",cuff.Cuff.Monitor.position+c.patient.TransformDirection(new UnityEngine.Vector3(.16f,.30f,-.20f)),cuff.Cuff.Monitor.position);
  await Grab(cuff);Check(!cuff.Cuff.IsFitted&&cuff.Cuff.Tab.localScale==initialTab,"Cuff removal restores loose fastening tab shape");await Release();
  foreach(var kind in new[]{EMS.Training.EMSProp.Penlight,EMS.Training.EMSProp.Dressing,EMS.Training.EMSProp.Radio}){var item=station.Tools.First(x=>x.Kind==kind);Check(item.GetComponentsInChildren<UnityEngine.MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3)>1000,kind+" uses detailed imported geometry");Capture("diagnostic-"+kind,item.transform.position+new UnityEngine.Vector3(.20f,.25f,.25f),item.transform.position);}
  Check(UnityEngine.Vector3.Distance(anchor,c.patient.position)<.00001f,"Equipment changes preserve the patient anchor");
 }catch(System.Exception e){log.Add("FAIL "+e);}
 finally{h.selectInput=select;h.activateInput=activate;foreach(var p in states)if(p.Key)p.Key.enabled=p.Value;c.Case.Pause();UnityEngine.RenderTexture.active=old;UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(cam.gameObject);}
 System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"diagnostic-runtime-test.txt",log);
}
Verify();return "Verifying diagnostic models, actual input, hinge/readouts, cuff texture and floor fit";


