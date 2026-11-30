var results = new System.Collections.Generic.List<string>();
void Check(bool pass, string description)
{
    results.Add((pass ? "PASS " : "FAIL ") + description);
}
var roleAsset = Resources.Load<TextAsset>("Station3RoleFlow");
var missionAsset = Resources.Load<TextAsset>("Station3Mission");
if (!EMS.Training.MissionFlowDefinition.TryRead(roleAsset.text, out var profile, out var roleError))
    throw new System.InvalidOperationException(roleError);
if (!EMS.Training.ResponseMissionDefinition.TryRead(missionAsset.text, out var mission, out var missionError))
    throw new System.InvalidOperationException(missionError);
Check(profile.missionId == mission.scenarioId && profile.phases.All(p => p.choices.Length is 2 or 3),
    "Every pocket has two or three explicit decisions for the matching Station 3 case");
Check(!EMS.Training.MissionFlowDefinition.TryRead("{}", out _, out _), "Empty role definitions are invalid");

EMS.Training.EMSCase Start(EMS.Training.Dock3Mode mode)
{
    var scene = new EMS.Training.EMSCase { PhysicalTraumaEnabled = true };
    scene.Dock3.Definition = mission;
    scene.Dock3.RoleFlowDefinition = profile;
    scene.Reset(EMS.Training.Encounter.AcuteTrauma, mode);
    scene.Start();
    return scene;
}
void Arrive(EMS.Training.EMSCase scene)
{
    for (int i = 0; i < mission.route.Length - 1; ++i)
    {
        scene.Tick(.4f);
        if (!scene.Dock3.AdvanceRoute()) throw new System.InvalidOperationException("Route did not advance.");
    }
}
void Suppress(EMS.Training.Dock3Incident fire)
{
    for (int i = 0; i < 3; ++i) fire.Suppress(i, 12);
}
var combined = Start(EMS.Training.Dock3Mode.Combined);
var incident = combined.Dock3;
var flow = incident.Flow;
Check(flow.Phase == EMS.Training.MissionPhase.ArrivalSizeUp &&
    flow.Roles.ActiveRole == EMS.Training.PlayerRole.Fire &&
    flow.Roles.Allows(EMS.Training.ScenarioRoleVisibility.FireInteractable) &&
    !flow.Roles.Allows(EMS.Training.ScenarioRoleVisibility.EMSInteractable) &&
    flow.Roles.Allows(EMS.Training.ScenarioRoleVisibility.SharedClue), "Fire start filters interactions while retaining shared clues");
Check(incident.TryChoose("confirm-perimeter") && !incident.TryChoose("hold-warm-zone") &&
    flow.SpreadDelayBonus == profile.protectedSpreadDelay && flow.Snapshot().SafetyChecksCompleted == 1,
    "Size-up logs one choice and one safety check with its authored consequence");
Arrive(combined);
Check(flow.Phase == EMS.Training.MissionPhase.PrimaryObjective && Mathf.Approximately(flow.Snapshot().ResponseSeconds, combined.Elapsed),
    "Arriving records response time and opens the primary objective");
var baseCase = Start(EMS.Training.Dock3Mode.Combined);
Arrive(baseCase);
combined.Tick(mission.spreadDelay + .05f);
baseCase.Tick(mission.spreadDelay + .05f);
Check(incident.Heat(2) == 0 && baseCase.Dock3.Heat(2) > 0, "Protecting exposures delays adjacent stock involvement");
incident.RequiresPhysicalHandoff = true;
Check(!incident.ConfirmVictimTransfer(false), "Physical handoff remains blocked during active fire");
Suppress(incident);
Check(flow.Phase == EMS.Training.MissionPhase.VictimHandoff && !incident.ReleasePatient() &&
    incident.CanTransferVictim && !incident.Bedside, "Fire out exposes a physical transfer gate and keeps assessment unavailable");
Check(incident.TryChoose("readback-scene-status") && incident.ConfirmVictimTransfer(true) &&
    !incident.ConfirmVictimTransfer(true), "Confirmed triage placement completes handoff once");
float clock = combined.Elapsed;
float exposure = combined.Trauma.Exposure;
int session = combined.EncounterNumber;
Check(incident.Switch() && !incident.Switch() && incident.Bedside && flow.Roles.ActiveRole == EMS.Training.PlayerRole.EMS &&
    flow.Roles.Allows(EMS.Training.ScenarioRoleVisibility.EMSInteractable) &&
    !flow.Roles.Allows(EMS.Training.ScenarioRoleVisibility.FireInteractable) &&
    combined.EncounterNumber == session && clock == combined.Elapsed &&
    exposure == combined.Trauma.Exposure, "Changing the lead preserves the incident, elapsed time and patient condition");
Check(combined.ApplyVirtualTreatment("dressing"), "Transfer unlocks simulated bedside assessment and treatment");
typeof(EMS.Training.Dock3Incident).GetMethod("Reassess", System.Reflection.BindingFlags.Instance |
    System.Reflection.BindingFlags.NonPublic).Invoke(incident, null);
Check(combined.ApplyVirtualTreatment("transport") && incident.Finish() &&
    flow.Phase == EMS.Training.MissionPhase.IncidentStabilized && flow.Snapshot().Stabilized &&
    flow.Snapshot().PatientSurvivalScore == Mathf.RoundToInt((1 - combined.Trauma.Exposure) * 100),
    "Incident closes with exposure-based simulator metrics");
Check(combined.Log.Count(x => x.kind == "dock3-exercise-metrics") == 1 &&
    incident.TryChoose("debrief-patient"), "Debrief and export expose metrics without re-opening the incident");
var reportData = combined.CreateReport("test").stationMetrics;
Check(reportData != null && reportData.incidentStabilized && reportData.safetyChecksCompleted == 2 &&
    reportData.patientSurvivalScore == flow.Snapshot().PatientSurvivalScore, "Case report exposes structured Station 3 exercise metrics");

var ems = Start(EMS.Training.Dock3Mode.EMSOnly);
var receiving = ems.Dock3;
Check(receiving.Flow.Roles.ActiveRole == EMS.Training.PlayerRole.EMS && !receiving.Released && !receiving.FireOut &&
    !receiving.Bedside && !receiving.CanTransferVictim &&
    receiving.Flow.Roles.CurrentDefinition.stageAnchor != profile.fire.stageAnchor,
    "EMS starts in a separate warm-zone stage with live hazards and assessment gated");
ems.Tick(2);
float heat = receiving.Heat(0);
receiving.Suppress(0, 8);
ems.Pause();
ems.Tick(60);
Check(heat == receiving.Heat(0) && Mathf.Approximately(ems.Elapsed, 2) &&
    receiving.Flow.Phase == EMS.Training.MissionPhase.ArrivalSizeUp, "EMS cannot run the hose and pause freezes engine work and size-up");
ems.Start();
ems.Tick(1);
Check(receiving.Flow.Phase == EMS.Training.MissionPhase.PrimaryObjective && receiving.TryChoose("request-engine-support"),
    "EMS can coordinate support after its brief staged size-up");
for (int step = 0; step < 400 && !receiving.FireOut; ++step) ems.Tick(.1f);
Check(receiving.FireOut && receiving.CanTransferVictim && !receiving.Bedside &&
    receiving.Flow.Phase == EMS.Training.MissionPhase.VictimHandoff &&
    ems.Log.Any(x => x.kind == "dock3-ai-fire") && ems.Log.Any(x => x.kind == "dock3-ai-fire-support"),
    "Scripted fire and requested support actually reduce heat on the shared clock");
Check(receiving.ConfirmVictimTransfer(true) && receiving.Bedside && ems.Trauma.Exposure > 0, "EMS can receive directly without a role reset");

var fireOnly = Start(EMS.Training.Dock3Mode.FireOnly);
Arrive(fireOnly);
Suppress(fireOnly.Dock3);
fireOnly.Dock3.ConfirmVictimTransfer(true);
fireOnly.Tick(profile.aiEmsCareDelay + .05f);
Check(fireOnly.Trauma.BleedingStopped && !fireOnly.Complete, "Fire-only starts staged EMS support after transfer");
fireOnly.Tick(profile.aiEmsTransportDelay - profile.aiEmsCareDelay);
Check(fireOnly.Complete && fireOnly.Dock3.Flow.Snapshot().Stabilized && !fireOnly.Dock3.CanSwitch,
    "Simulated EMS transports while the selected Fire role remains authoritative");

var report = System.IO.Path.GetFullPath("Temp/EMSVerification/Station3RoleFlow.txt");
System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(report));
System.IO.File.WriteAllLines(report, results);
return new { report, passed = results.Count(line => line.StartsWith("PASS")), failed = results.Where(line => line.StartsWith("FAIL")).ToArray() };
