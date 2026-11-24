System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
 var log=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>log.Add((b?"PASS ":"FAIL ")+s);
 var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var station=c.QuestTools.Physical;
 var h=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(UnityEngine.FindObjectsSortMode.None).First(x=>x.name.Contains("Right"));
 var select=h.selectInput;var activate=h.activateInput;
 var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>();var driverStates=drivers.ToDictionary(d=>d,d=>d.enabled);
 async System.Threading.Tasks.Task Wait(int ms=180)=>await System.Threading.Tasks.Task.Delay(ms);
 async System.Threading.Tasks.Task Grab(EMS.Training.EMSPhysicalTool t){h.selectInput.QueueManualState(false,0);await Wait();h.transform.SetPositionAndRotation(t.transform.position,t.transform.rotation);UnityEngine.Physics.SyncTransforms();await Wait(250);h.selectInput.QueueManualState(true,1);await Wait(300);Check(t.Held,"Near-contact grip input selects "+t.Kind);}
 async System.Threading.Tasks.Task Release(){h.selectInput.QueueManualState(false,0);h.activateInput.QueueManualState(false,0);await Wait();}
 async System.Threading.Tasks.Task HoldAt(System.Func<UnityEngine.Vector3> point,UnityEngine.Quaternion rotation,int milliseconds,bool carry=true){
  // Lift above the solid tray, carry across, then lower. Teleporting below the tray correctly gets blocked by physics.
  if(carry){float clearance=UnityEngine.Mathf.Max(station.Tray.position.y+.35f,h.transform.position.y+.15f,point().y+.35f);
  h.transform.position=new UnityEngine.Vector3(h.transform.position.x,clearance,h.transform.position.z);await Wait(350);
  h.transform.SetPositionAndRotation(new UnityEngine.Vector3(point().x,clearance,point().z),rotation);await Wait(350);}
  float start=c.Case.Elapsed;double deadline=UnityEditor.EditorApplication.timeSinceStartup+2*milliseconds/1000.0+4;
  while((c.Case.Elapsed-start)*1000<milliseconds&&UnityEditor.EditorApplication.timeSinceStartup<deadline){h.transform.SetPositionAndRotation(point(),rotation);await Wait(16);}}
 try{
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);c.Case.Start();c.QuestAudio.RestoreOutput();await Wait(200);
 foreach(var driver in UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>())driver.enabled=false;
 h.selectInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);
 h.activateInput=new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader(inputSourceMode:UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue);
 var stetho=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Stethoscope);var chest=station.Targets.First(t=>t.Tool==EMS.Training.EMSAssessmentTool.Stethoscope);
 await Grab(stetho);await HoldAt(()=>chest.transform.position+c.patient.up*.035f,c.patient.rotation,3500);Check(c.QuestTools.ListeningAudioActive,"Direct chest contact starts audible cue source; pos="+stetho.transform.position+" target="+chest.transform.position+" upDot="+UnityEngine.Vector3.Dot(stetho.transform.up,c.patient.up)+" held="+stetho.Held+" active="+station.Active+" headDistance="+UnityEngine.Vector3.Distance(stetho.transform.position,c.viewCamera.transform.position));Check(c.QuestTools.Readings.Any(r=>r.Tool=="Stethoscope"&&r.EncounterNumber==c.Case.EncounterNumber),"Listening records authored snapshot");
 h.transform.position+=UnityEngine.Vector3.up*.4f;await Wait(250);Check(!c.QuestTools.ListeningAudioActive,"Lifting chestpiece stops sound");await Release();
 var pen=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Penlight);await Grab(pen);bool before=pen.LightOn;h.activateInput.QueueManualState(true,1);await Wait();Check(pen.LightOn!=before,"Trigger toggles held penlight");h.activateInput.QueueManualState(false,0);await Wait();h.activateInput.QueueManualState(true,1);await Wait();h.activateInput.QueueManualState(false,0);
 var eye=station.Targets.First(t=>t.Tool==EMS.Training.EMSAssessmentTool.Penlight);var p=eye.transform.position+eye.Bone.up*.20f;var rotation=UnityEngine.Quaternion.LookRotation(eye.transform.position-p,c.patient.forward);await HoldAt(()=>eye.transform.position+eye.Bone.up*.20f,rotation,3200);Check(c.QuestTools.Readings.Any(r=>r.Tool=="Penlight"&&r.EncounterNumber==c.Case.EncounterNumber),"Aimed eye illumination records visual inspection");await Release();
 var gauze=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Dressing);await Grab(gauze);await HoldAt(()=>c.wound.position+c.patient.up*.04f,c.patient.rotation,500);Check(c.Case.Trauma.Pressure,"Gauze contact maintains virtual pressure; distance="+UnityEngine.Vector3.Distance(gauze.transform.position,c.wound.position)+" held="+gauze.Held);h.activateInput.QueueManualState(true,1);await HoldAt(()=>c.wound.position+c.patient.up*.04f,c.patient.rotation,2400,false);await Release();Check(!c.Case.Trauma.Dressing&&gauze.Attached&&!gauze.Completed,"Trigger alone leaves placed gauze unfastened; distance="+UnityEngine.Vector3.Distance(gauze.transform.position,c.wound.position)+" pressed="+gauze.Pressed);await Release();
 var mask=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.OxygenMask);var head=c.patient.GetComponentsInChildren<UnityEngine.Transform>().First(t=>t.name=="head");await Grab(mask);await HoldAt(()=>EMS.Training.EMSTreatmentFit.FacePose(head).position+c.patient.up*.025f,c.patient.rotation,400);await Release();Check(mask.Attached&&c.Case.Trauma.Oxygen,"Mask release attaches at face");
 var radio=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Radio);await Grab(radio);h.activateInput.QueueManualState(true,1);await Wait();Check(c.Case.Trauma.TransportRequested,"Radio trigger requests transport");await Release();
 station.ReturnLooseTools();Check(gauze.Attached&&mask.Attached,"Dropped-tool recovery preserves treatments");var patient=c.patient.position;station.BringTrayWithinReach();Check(UnityEngine.Vector3.Distance(patient,c.patient.position)<.00001f,"Tray recall preserves patient anchor");
 }catch(System.Exception e){log.Add("FAIL "+e);}
 finally{h.selectInput=select;h.activateInput=activate;foreach(var d in driverStates)if(d.Key)d.Key.enabled=d.Value;c.Case.Pause();}
 System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"direct-treatment-test.txt",log);
}
Verify();return "Testing native near-grab and trigger treatment routes";


