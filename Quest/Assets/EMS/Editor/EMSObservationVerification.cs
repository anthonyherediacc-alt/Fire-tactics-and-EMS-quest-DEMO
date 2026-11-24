using System;
using System.Linq;
using EMS.Training;
using UnityEngine;

public static class EMSObservationVerification
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static string Run()
    {
        var c=new EMSCase();c.Act(CareAction.MeasureVitals);Check(c.Observations.Count==0,"Unstarted assessment captured data");
        c.Start();c.Act(CareAction.MeasureVitals);Check(c.Observations.Count==0,"Assessment bypassed scene-safety action");
        c.Act(CareAction.Safety);c.Tick(10);c.Act(CareAction.MeasureVitals);var first=c.LatestObservation;
        Check(first!=null&&first.pulseBpm==c.Pulse&&first.seconds==10&&first.encounterNumber==1,"Initial observation data or clock incorrect");
        Check(first.recordedUtc==c.Log[first.eventSequence-1].recordedUtc&&c.Log[first.eventSequence-1].kind=="observation","Observation is not linked to its timeline event");
        c.SetPatientState(DemoPatientState.LessResponsive);c.Tick(8);
        Check(c.LatestObservation==first&&first.pulseBpm!=c.Pulse,"Hidden state overwrote the recorded observation");
        Check(!EMSObservationText.Format(c).Contains("HR "+c.Pulse+" bpm"),"Unmeasured live vital signs leaked into observations");
        c.Act(CareAction.Reassess);var second=c.LatestObservation;
        Check(second!=first&&c.PreviousObservation==first&&second.seconds==18&&second.pulseBpm==c.Pulse,"Reassessment did not preserve both snapshots");
        string comparison=EMSObservationText.Format(c);Check(comparison.Contains("LATEST")&&comparison.Contains("PREVIOUS")&&comparison.Contains("HR "+first.pulseBpm+" bpm"),"Comparison is missing recorded values");
        c.Pause();c.Act(CareAction.Reassess);Check(c.Observations.Count==2,"Paused assessment was recorded");
        var report=c.CreateReport("0.5.2");c.Settings.deteriorationAt=431;Check(report.settings.deteriorationAt!=431,"Report retained live settings reference");
        var roundtrip=JsonUtility.FromJson<CaseReport>(JsonUtility.ToJson(report));
        Check(roundtrip.schemaVersion=="1.2"&&roundtrip.observations.LengthOrCount()==2&&roundtrip.observations[0].pulseBpm==first.pulseBpm&&roundtrip.sessionId==c.SessionId,"Structured observation JSON round-trip failed");
        var session=c.SessionId;c.Reset(Encounter.AcuteTrauma);
        Check(c.EncounterNumber==2&&c.LatestObservation==null&&c.PreviousObservation==null&&c.Observations.Count==2,"Reset either leaked previous observations or erased session evidence");
        Check(EMSObservationText.Format(c).StartsWith("No observations"),"Reset display reveals previous encounter values");
        c.Start();c.Act(CareAction.Safety);c.Act(CareAction.MeasureVitals);
        Check(c.LatestObservation.encounterNumber==2&&c.PreviousObservation==null,"Repeated scenario confused encounter boundaries");
        Check(c.SessionId==session&&c.Log.Select(e=>e.eventId).Distinct().Count()==c.Log.Count,"Session/event identifiers are not stable and unique");
        Check(c.Log.Select(e=>e.sequence).SequenceEqual(Enumerable.Range(1,c.Log.Count)),"Timeline sequence is discontinuous");
        return "PASS: assessment gates; immutable recorded values; hidden-state separation; current/previous comparison; exercise and UTC timestamps; event links; pause; report JSON and settings snapshot; encounter reset isolation with retained history; stable session and event IDs.";
    }
    static int LengthOrCount(this System.Collections.Generic.List<ObservationSnapshot> values)=>values==null?0:values.Count;
}
