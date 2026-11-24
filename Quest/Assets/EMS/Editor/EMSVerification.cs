using System;
using System.Collections.Generic;
using System.Linq;
using EMS.Training;
using UnityEditor;
using UnityEngine;

public static class EMSVerification
{
    static void Check(bool condition,string message) {if(!condition)throw new Exception(message);}
    [MenuItem("EMS/Run Scenario Checks")]
    public static string Run()
    {
        var passed=new List<string>();
        var c=new EMSCase(); c.Settings.timedEvents=true; c.Tick(100); Check(c.Elapsed==0,"Unstarted timer advanced");
        c.Start();c.Tick(4);c.Pause();c.Tick(100);Check(c.Elapsed==4,"Paused timer advanced");passed.Add("Pause freezes event clock");
        c.Start();c.Act(CareAction.BleedingControl);Check(!c.BleedingControlled,"Safety gate bypassed");
        c.Act(CareAction.Safety);c.Act(CareAction.BleedingControl);c.Tick(100);Check(!c.Worsened,"Controlled bleeding still auto-deteriorated");passed.Add("Safety gate and early bleeding control");
        c.TriggerDeterioration();c.Act(CareAction.BleedingControl);Check(c.Worsened,"Bleeding control instantly cured shock");passed.Add("Hemorrhage control preserves existing shock");
        int logs=c.Log.Count;c.TriggerDeterioration();Check(c.Log.Count==logs,"Duplicate deterioration event");passed.Add("Deterioration fires once");
        c.Reset(Encounter.DelayedInfection);Check(c.Log.Count>logs&&!c.Running&&!c.Actions.Any(),"Encounter reset/log retention failed");
        c.Start();c.Act(CareAction.Safety);c.Act(CareAction.BleedingControl);Check(!c.BleedingControlled&&!c.Actions.Contains(CareAction.BleedingControl),"Delayed phase accepts nonexistent major bleeding");
        c.Tick(91);Check(c.Worsened&&c.Temperature>39,"Delayed shock cues missing");passed.Add("Separate infection encounter and indication checks");
        var once=c.Log.Count(e=>e.kind=="event");c.Tick(1);Check(c.Log.Count(e=>e.kind=="event")==once,"Repeated timeline event");passed.Add("One-shot timeline events");
        var elapsed=c.Elapsed;c.Tick(float.NaN);c.Tick(float.PositiveInfinity);c.Tick(-1);Check(c.Elapsed==elapsed,"Invalid time accepted");
        c.Settings.deteriorationAt=float.NaN;c.Settings.reassessmentAt=-4;c.Settings.Validate();Check(c.Settings.deteriorationAt>=20&&c.Settings.reassessmentAt>=30,"Invalid settings retained");passed.Add("Invalid timing rejected");
        c.Act(CareAction.Transport);elapsed=c.Elapsed;c.Tick(20);c.Start();Check(c.Complete&&!c.Running&&c.Elapsed==elapsed,"Completed case restarted");
        Check(c.Debrief().Contains("MeasureVitals"),"Missing observations omitted from debrief");passed.Add("Handoff closes encounter and flags omissions");
        var clean=new EMSCase();clean.Start();foreach(CareAction a in Enum.GetValues(typeof(CareAction)))clean.Act(a);Check(clean.Debrief().Count==0,"Complete pathway still marked missing");passed.Add("Complete acute pathway");
        var json=JsonUtility.ToJson(new CaseReport{createdUtc=DateTime.UtcNow.ToString("O"),settings=clean.Settings,entries=clean.Log});
        var restored=JsonUtility.FromJson<CaseReport>(json);Check(restored.entries.Count==clean.Log.Count&&restored.scenario=="GSW-01","Report roundtrip failed");passed.Add("Report JSON roundtrip");
        string result=string.Join("\n",passed);Debug.Log("EMS checks passed: "+passed.Count+"\n"+result);return result;
    }
    public static string PlayChecks()
    {
        Check(Application.isPlaying,"Enter Play mode first");
        var c=UnityEngine.Object.FindAnyObjectByType<EMSTrainingController>();
        Check(c&&c.patient&&c.wound&&c.raycasts&&c.anchors&&c.viewCamera,"Scene references missing");
        c.Begin();Check(!c.Case.Running,"Started before calibration");c.Place();c.LockCalibration();
        Check(c.Calibrated,"Desktop calibration failed");c.ConfirmSceneClear();c.Begin();Check(c.Case.Running,"Start failed after calibration");
        c.RecordAction(CareAction.Safety);c.RecordAction(CareAction.MeasureVitals);c.Case.TriggerDeterioration();
        var label=GameObject.Find("Vital snapshot").GetComponent<UnityEngine.UI.Text>();
        c.RecordAction(CareAction.Reassess);c.Case.Pause();
        c.ExportReport();Check(System.IO.File.Exists(c.LastExport),"Export file missing");
        c.Recalibrate();Check(!c.Calibrated&&!c.Case.Running,"Recalibration did not pause/reset alignment");
        c.NewEncounter(Encounter.AcuteTrauma);
        return "Scene references, calibration gate, start, actions, export and recalibration passed; report: "+c.LastExport;
    }
}
