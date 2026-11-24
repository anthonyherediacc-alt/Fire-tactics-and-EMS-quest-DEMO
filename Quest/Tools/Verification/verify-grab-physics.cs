System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
 var log=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>log.Add((b?"PASS ":"FAIL ")+s);
 var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var station=c.QuestTools.Physical;
 var hands=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>(UnityEngine.FindObjectsSortMode.None);
 var right=hands.First(x=>x.name.Contains("Right"));var left=hands.First(x=>x.name.Contains("Left"));
 var manager=UnityEngine.Object.FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
 var driverStates=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>().ToDictionary(d=>d,d=>d.enabled);
 UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable Selectable(EMS.Training.EMSPhysicalTool i)=>i.Grab;
 void Grab(UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor h,EMS.Training.EMSPhysicalTool i){h.transform.parent.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>().enabled=false;h.transform.position=i.transform.position;UnityEngine.Physics.SyncTransforms();h.StartManualInteraction(Selectable(i));}
 void Drop(UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor h,EMS.Training.EMSPhysicalTool i){if(h.hasSelection)h.EndManualInteraction();}
 try{
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.Case.Start();await System.Threading.Tasks.Task.Delay(250);
 Check(station.Tools.All(t=>t.LastReading<0),"New practice clears diagnostic timestamps from the previous encounter");
 foreach(var i in station.Tools)Check(i.Grab.colliders.All(col=>col)&&i.Grab.colliders.Count>0,"No deleted collider references: "+i.Kind);
 var cuff=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.BloodPressureCuff);var clip=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.PulseOximeter);
 var arm=station.Targets.First(t=>t.Tool==EMS.Training.EMSAssessmentTool.BloodPressureCuff);var finger=station.Targets.First(t=>t.Tool==EMS.Training.EMSAssessmentTool.PulseOximeter);
 Grab(right,cuff);Grab(left,clip);Check(cuff.Held&&clip.Held,"Both hands select independent props through native XRI");
 cuff.transform.position=arm.transform.position;Drop(right,cuff);clip.transform.position=finger.transform.position;Drop(left,clip);Check(cuff.Attached&&clip.Attached,"Cuff and finger clip attach on grip release");
 await System.Threading.Tasks.Task.Delay(4600);Check(cuff.Display.Content.Contains("mmHg"),"Cuff completes while clip remains attached");Check(clip.Display.Content.Contains("%"),"Finger clip independently records oxygenation");
 Check(cuff.Attached&&clip.Attached,"Equipment stays attached after reading");
 var before=c.QuestTools.Readings.Count;c.Case.Pause();await System.Threading.Tasks.Task.Delay(600);Check(c.QuestTools.Readings.Count==before,"Pause suppresses new observations");c.Case.Start();
 await System.Threading.Tasks.Task.Delay(120);var pen=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Penlight);Grab(right,pen);Check(pen.Held,"Penlight grabs");Drop(right,pen);pen.Body.isKinematic=false;pen.transform.position=station.Tray.position+UnityEngine.Vector3.up*.45f;pen.Body.position=pen.transform.position;pen.Body.linearVelocity=UnityEngine.Vector3.zero;
 await System.Threading.Tasks.Task.Delay(1200);var local=station.Tray.InverseTransformPoint(pen.transform.position);Check(local.y>.02f&&local.y<.16f,"Dropped tool settles on tray: "+local);
 var handling=c.patient.GetComponent<EMS.Training.EMSPatientHandling>();var limb=handling.Handles.First(h=>h.name.StartsWith("Wrist"));var anchor=c.patient.position;var start=limb.transform.position;
 right.transform.position=start;right.StartManualInteraction((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)limb);
 right.transform.position+=UnityEngine.Vector3.up*.25f;await System.Threading.Tasks.Task.Delay(400);Check(UnityEngine.Vector3.Distance(start,limb.transform.position)>.1f,"Wrist handle follows held hand");Check(UnityEngine.Vector3.Distance(anchor,c.patient.position)<.00001f,"Limb grab preserves patient floor anchor");
 if(right.hasSelection)right.EndManualInteraction();
 await System.Threading.Tasks.Task.Delay(300);Check(cuff.Attached&&clip.Attached,"Attached diagnostics survive limb posing");
 }catch(System.Exception e){log.Add("FAIL "+e);}
 finally{if(right.hasSelection)right.EndManualInteraction();if(left.hasSelection)left.EndManualInteraction();foreach(var d in driverStates)if(d.Key)d.Key.enabled=d.Value;c.Case.Pause();}
 System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"grab-physics-test.txt",log);
}
Verify();return "Native grab / physics checks running";


