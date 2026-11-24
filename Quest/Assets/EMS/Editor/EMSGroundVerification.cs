using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using EMS.Training;
public static class EMSGroundVerification
{
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static async Task<string> Run()
 {
  Check(Application.isPlaying,"Run in Editor Play mode");
  var c=UnityEngine.Object.FindFirstObjectByType<EMSTrainingController>();var p=c.Placement;
  var passed=new List<string>();
  try {
   p.Clear();p.SetMode(PlacementMode.GroundPlacement);c.NewEncounter(Encounter.AcuteTrauma);
   c.Begin();Check(!c.Case.Running,"Unplaced encounter started");
   p.PreviewAt(Vector2.zero);p.SendMessage("Update");Check(await p.ConfirmAsync(),"Desktop placement failed");
   c.Begin();Check(!c.Case.Running,"Scene-clear gate bypassed");c.ConfirmSceneClear();c.Begin();Check(c.Case.Running,"Encounter did not start");
   passed.Add("Ground placement and instructor scene-clear gates");
   var position=c.patient.position;var rotation=c.patient.rotation;var parent=c.patient.parent;
   c.NewEncounter(Encounter.AcuteTrauma);Check(p.HasPlacement&&p.Ready&&c.patient.position==position&&c.patient.rotation==rotation&&c.patient.parent==parent,"Reset changed placement");
   passed.Add("Scenario reset preserves patient transform and parent");
   p.Reposition();p.Heading=125;p.PreviewAt(Vector2.zero);p.SendMessage("Update");
   Check(c.patient.position==position&&c.patient.rotation==rotation,"Preview moved locked patient");p.Cancel();Check(p.Ready&&c.patient.rotation==rotation,"Cancel lost placement");
   passed.Add("Replacement preview and cancel preserve old patient");
   p.Reposition();p.PreviewAt(Vector2.zero);p.SendMessage("Update");
   p.AnchorFactoryForTests=()=>Task.FromException<ARAnchor>(new Exception("Simulated provider refusal"));
   Check(!await p.ConfirmAsync()&&p.HasPlacement&&p.Editing&&c.patient.position==position&&c.patient.rotation==rotation,"Failed anchor lost old placement");
   Check(p.Message.Contains("failed"),"Failure feedback missing");passed.Add("Provider failure preserves old placement and offers retry");
   var pending=new TaskCompletionSource<ARAnchor>();int requests=0;
   p.AnchorFactoryForTests=()=>{requests++;return pending.Task;};
   var first=p.ConfirmAsync();Check(p.Busy,"Pending anchor did not lock input");Check(!await p.ConfirmAsync()&&requests==1,"Repeated taps created duplicate requests");
   pending.SetResult(null);Check(await first,"Serialized request did not complete");passed.Add("Repeated taps issue exactly one pending request");
   c.ConfirmSceneClear();c.Begin();p.TrackingForTests=false;p.SendMessage("Update");
   Check(!c.Case.Running&&p.HasPlacement&&!c.patient.gameObject.activeSelf&&p.Phase==PlacementPhase.Recovering,"Tracking loss failed to pause/hide while retaining logical placement");
   p.TrackingForTests=true;p.SendMessage("Update");Check(p.Ready&&c.patient.gameObject.activeSelf,"Tracking recovery did not reveal original placement");
   Check(!c.Case.Running,"Tracking recovery silently resumed clinical timeline");passed.Add("Tracking loss/recovery preserves placement and pauses encounter");
   p.Reposition();p.PreviewAt(Vector2.zero);p.SendMessage("Update");pending=new TaskCompletionSource<ARAnchor>();p.AnchorFactoryForTests=()=>pending.Task;
   var stale=p.ConfirmAsync();p.Clear();pending.SetResult(null);Check(!await stale&&!p.HasPlacement,"Late anchor result resurrected cleared placement");passed.Add("Clear invalidates in-flight anchor creation");
   p.AnchorFactoryForTests=null;p.SetMode(PlacementMode.DummyAlignment);Check(!p.HasPlacement&&!c.Case.Running,"Mode switch retained stale placement");
   p.PreviewAt(Vector2.zero);p.SendMessage("Update");await p.ConfirmAsync();p.SetMode(PlacementMode.GroundPlacement);
   Check(!p.HasPlacement&&p.Mode==PlacementMode.GroundPlacement&&!c.patient.gameObject.activeSelf,"Mode switch duplicated patient");passed.Add("Switching modes clears placement and pauses scenario");
   Check(UnityEngine.Object.FindObjectsByType<EMSTrainingController>(FindObjectsSortMode.None).Length==1,"Duplicate scenario controller");
   var events=new EMSCase();events.Start();events.Tick(300);Check(!events.Worsened,"Default demo auto-deteriorated");events.SetPatientState(DemoPatientState.LessResponsive);Check(events.Worsened,"Instructor state did not apply");passed.Add("Patient state is instructor controlled by default");
   return string.Join("\n",passed);
  }finally{p.AnchorFactoryForTests=null;p.TrackingForTests=null;p.Clear();p.SetMode(PlacementMode.GroundPlacement);c.NewEncounter(Encounter.AcuteTrauma);}
 }
}
