using System;
using System.Collections.Generic;

namespace EMS.Training
{
    public enum Encounter { AcuteTrauma, DelayedInfection }
    public enum CareAction { Safety, PrimarySurvey, BleedingControl, MeasureVitals, History, AirwaySupport, RecognizeShock, RequestALS, Reassess, NotifyHospital, Transport }
    [Serializable] public class ScenarioSettings
    {
        public float distractionAt = 30, deteriorationAt = 90, reassessmentAt = 150;
        public bool distractions = true;
        public bool timedEvents = false;
        public void Validate()
        {
            distractionAt = Clamp(distractionAt, 5, 600);
            deteriorationAt = Clamp(deteriorationAt, 20, 900);
            reassessmentAt = Clamp(reassessmentAt, 30, 900);
        }
        static float Clamp(float x,float min,float max) { return float.IsNaN(x)||float.IsInfinity(x)?min:Math.Max(min,Math.Min(max,x)); }
    }
    [Serializable] public class LogEntry { public float seconds; public string encounter, kind, detail; }
    [Serializable] public class CaseReport { public string scenario="GSW-01", createdUtc; public ScenarioSettings settings; public List<LogEntry> entries; }
    public sealed class EMSCase
    {
        public EMSScenarioProfile Profile;
        AuthoredVitals Findings => Profile?Profile.Findings(PatientState):null;
        public int Saturation=>Findings?.saturation ?? (Worsened?92:96);
        public ScenarioSettings Settings = new ScenarioSettings();
        public Encounter Encounter { get; private set; }
        public bool Running { get; private set; }
        public bool Complete { get; private set; }
        public bool Worsened { get; private set; }
        public DemoPatientState PatientState {get;private set;}
        public bool BleedingControlled { get; private set; }
        public bool VitalsTaken { get; private set; }
        public float Elapsed { get; private set; }
        public string Cue { get; private set; }
        public readonly HashSet<CareAction> Actions = new HashSet<CareAction>();
        public readonly List<LogEntry> Log = new List<LogEntry>();
        bool distractionFired, reassessFired;
        public int Pulse => Findings?.pulse ?? (Encounter==Encounter.AcuteTrauma ? (Worsened?138:118) : (Worsened?132:122));
        public int Systolic => Findings?.systolic ?? (Encounter==Encounter.AcuteTrauma ? (Worsened?82:102) : (Worsened?78:88));
        public int Diastolic => Findings?.diastolic ?? (Encounter==Encounter.AcuteTrauma ? (Worsened?50:66) : (Worsened?44:54));
        public int Respirations => Findings?.respirations ?? (Worsened?30:26);
        public float Temperature => Findings?.temperature ?? (Encounter==Encounter.AcuteTrauma?36.5f:39.2f);
        public string Brief => Encounter==Encounter.AcuteTrauma
            ? "Reported road-rage shooting. Adult male with a thigh wound. Await the instructor scene-clear event before approaching. Findings and responses are authored training cues, pending instructor review."
            : "NEW ENCOUNTER: four days after the injury. The patient reports missed follow-up, fever and worsening wound pain. The wound is red with drainage. No active major bleeding. Suspect infection with shock.";
        public EMSCase() { Reset(Encounter.AcuteTrauma); }
        public void Reset(Encounter encounter)
        {
            Encounter=encounter; Running=false; Complete=false; Worsened=false; BleedingControlled=false; VitalsTaken=false;
            PatientState=DemoPatientState.ResponsiveDistressed;Elapsed=0; Actions.Clear(); distractionFired=false; reassessFired=false;
            Cue="Briefing ready. Place and lock the patient, confirm scene clear, then start when the instructor is ready.";
            Record("encounter", Brief);
        }
        public void Start() { if(Complete)return; Settings.Validate(); if(Elapsed<=0)Cue="Encounter underway. Assess the patient and record care actions."; Running=true;Record("control","Started/resumed"); }
        public void Pause() { if(!Running)return;Running=false;Record("control","Paused"); }
        public void Tick(float dt)
        {
            if(!Running || Complete || dt<=0 || float.IsNaN(dt)||float.IsInfinity(dt))return;
            Elapsed+=dt;
            if(!Settings.timedEvents)return;
            if(Settings.distractions&&!distractionFired&&Elapsed>=Settings.distractionAt)
            { distractionFired=true; Cue="A bystander interrupts: 'Why are you taking so long?' Delegate communication and continue assessment.";Record("event",Cue); }
            if(!Worsened&&Elapsed>=Settings.deteriorationAt && (Encounter==Encounter.DelayedInfection||!BleedingControlled)) TriggerDeterioration();
            if(!reassessFired&&Elapsed>=Settings.reassessmentAt)
            { reassessFired=true;Cue="Reassessment prompt: repeat observations and compare with the previous findings.";Record("event",Cue); }
        }
        public void TriggerDeterioration()
        {
            if(!Running||Complete||Worsened)return;
            PatientState=DemoPatientState.LessResponsive;Worsened=true;Cue=Encounter==Encounter.AcuteTrauma?"Patient becomes pale, confused and more hypotensive. Reassess hemorrhage and perfusion.":"Patient becomes more confused and hypotensive. Escalate suspected sepsis/shock care and transport.";
            Record("event",Cue);
        }
        public void SetPatientState(DemoPatientState state)
        {
            if(Complete)return;PatientState=state;Worsened=state==DemoPatientState.LessResponsive;
            Cue="Instructor selected "+state+". Scripted cues; confirm findings against the approved scenario.";
            Record("instructor-state",Cue);
        }
        public void Act(CareAction action)
        {
            if(!Running||Complete)return;
            if(action!=CareAction.Safety&&!Actions.Contains(CareAction.Safety))
            { Cue="Confirm scene safety and PPE before patient contact.";Record("sequence",action+" attempted before safety");return; }
            if(action==CareAction.BleedingControl)
            {
                if(Encounter==Encounter.DelayedInfection){Cue="No major external bleeding in this encounter. Investigate infection and perfusion.";Record("not-indicated",Cue);return;}
                BleedingControlled=true;
            }
            Actions.Add(action); Record("instructor-confirmation",action+"; manually recorded, not sensor-measured");
            switch(action)
            {
                case CareAction.Safety: Cue="Instructor confirms scene secure and PPE in use."; break;
                case CareAction.PrimarySurvey: Cue="Assess airway, breathing, circulation, responsiveness and exposure. Address immediate threats."; break;
                case CareAction.BleedingControl: Cue="Instructor records effective bleeding control per local protocol. Recheck effectiveness. Existing shock does not instantly resolve."; break;
                case CareAction.MeasureVitals: VitalsTaken=true; Cue="Vital signs measured. Monitor shows a snapshot; repeat assessment after changes.";break;
                case CareAction.History: Cue=Encounter==Encounter.AcuteTrauma?"Witness reports one shot minutes ago. Obtain SAMPLE history and inspect for other injuries.":"Patient reports fever, worsening pain and drainage over several days. Gather history and evaluate possible infection sources.";break;
                case CareAction.AirwaySupport: Cue="Instructor records airway/breathing support as indicated by assessment and local protocol.";break;
                case CareAction.RecognizeShock: Cue=Encounter==Encounter.AcuteTrauma?"Traumatic hemorrhagic shock suspected. Continue hemorrhage management and expedite appropriate transport.":"Suspected sepsis with shock. Notify receiving hospital and follow local sepsis/shock guidance.";break;
                case CareAction.RequestALS: Cue="ALS/medical direction requested. Scope-specific treatment is instructor-led; do not delay transport for unsuccessful procedures.";break;
                case CareAction.Reassess: VitalsTaken=true;Cue="Repeat observations and treatment response recorded.";break;
                case CareAction.NotifyHospital: Cue="Pre-arrival notification recorded. Include mechanism/history, findings, trends and interventions.";break;
                case CareAction.Transport: Complete=true;Running=false;Cue="Encounter ended at transport handoff. Review the log and omitted actions with your instructor.";break;
            }
        }
        public List<string> Debrief()
        {
            var missing=new List<string>();
            foreach(CareAction a in new[]{CareAction.Safety,CareAction.PrimarySurvey,CareAction.MeasureVitals,CareAction.History,CareAction.RecognizeShock,CareAction.Reassess,CareAction.NotifyHospital,CareAction.Transport})
                if(!Actions.Contains(a))missing.Add(a.ToString());
            if(Encounter==Encounter.AcuteTrauma&&!BleedingControlled)missing.Add("Effective bleeding control");
            if(Encounter==Encounter.DelayedInfection&&!Actions.Contains(CareAction.RequestALS))missing.Add("ALS / medical direction");
            return missing;
        }
        public void Record(string kind,string text) { Log.Add(new LogEntry{seconds=Elapsed,encounter=Encounter.ToString(),kind=kind,detail=text}); }
    }
}
