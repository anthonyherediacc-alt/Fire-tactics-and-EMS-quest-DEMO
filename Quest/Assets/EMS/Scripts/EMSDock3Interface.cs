using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EMS.Training
{
    public partial class EMSTrainingController
    {
        public Dock3FireField DockFire { get; private set; }
        public Dock3Approach Approach { get; private set; }
        GameObject missionDrawer, choices, liveMission, fireDispatch;
        Button missionEntry, roleSwitch, handoff, leave, siteView;
        TextMeshProUGUI siteViewLabel;
        Button[] crewChoices;
        int reportedEncounter = -1;
        TextMeshProUGUI entryLabel;
        TextMeshProUGUI missionTitle, missionBrief, handoffLabel, switchLabel;

        void BuildDock3Controls()
        {
            var source=Resources.Load<TextAsset>("Station3Mission");
            if(!ResponseMissionDefinition.TryRead(source.text,out var definition,out string issue))throw new System.InvalidOperationException(issue);
            Case.Dock3.Definition=definition;
            Approach = gameObject.AddComponent<Dock3Approach>(); Approach.Initialize(this);
            gameObject.AddComponent<StationBurnPresentation>().Initialize(this);
            DockFire = gameObject.AddComponent<Dock3FireField>();
            DockFire.Initialize(this);
            missionEntry = RoomButton("Dock 3 mission", content, "Dock 3", 148, 370, 146, ToggleMissionDrawer);
            entryLabel = missionEntry.GetComponentInChildren<TextMeshProUGUI>();
            fireDispatch=Rect("Fire dispatch",content,28,77,584,136).gameObject;
            var dispatchPaper=fireDispatch.AddComponent<EMSRoundedImage>();
            dispatchPaper.color=DemoPaper; dispatchPaper.raycastTarget=false;
            DemoLabel("Dispatch location",fireDispatch.transform,"STATION 3  /  SERVICE LOT",8,6,550,29,17,DemoMuted);
            DemoLabel("Dispatch call",fireDispatch.transform,"Gas station crash",8,39,550,44,32,DemoInk).fontStyle=FontStyles.Bold;
            DemoLabel("Dispatch witness",fireDispatch.transform,"Vehicle fire. One injured driver.",8,91,550,35,20,DemoInk);
            fireDispatch.SetActive(false);
            missionDrawer = Rect("Dock 3 briefing",content,24,74,592,282).gameObject;
            var paper = missionDrawer.AddComponent<EMSRoundedImage>();
            paper.color = new Color32(240,244,249,255);
            paper.Radius = 16;
            missionTitle = DemoLabel("Incident title",missionDrawer.transform,"Dock 3",16,8,555,32,24,DemoInk);
            missionTitle.fontStyle = FontStyles.Bold;
            missionBrief = DemoLabel("Incident message",missionDrawer.transform,"",16,47,553,82,19,DemoInk);
            choices = Rect("Crew choices",missionDrawer.transform,0,0,592,282).gameObject;
            RoomButton("Start combined",choices.transform,"New mission · play both roles",16,135,555,()=>StartDock3(Dock3Mode.Combined));
            RoomButton("Start Fire",choices.transform,"Fire only",16,184,268,()=>StartDock3(Dock3Mode.FireOnly));
            RoomButton("Start EMS",choices.transform,"EMS only",302,184,269,()=>StartDock3(Dock3Mode.EMSOnly));
            liveMission = Rect("Incident actions",missionDrawer.transform,0,0,592,282).gameObject;
            handoff = RoomButton("Incident handoff",liveMission.transform,"Give handoff",16,137,555,GiveDock3Handoff);
            handoffLabel = handoff.GetComponentInChildren<TextMeshProUGUI>();
            roleSwitch = RoomButton("Change lead",liveMission.transform,"Switch role",16,186,555,ChangeDock3Lead);
            switchLabel = roleSwitch.GetComponentInChildren<TextMeshProUGUI>();
            crewChoices = choices.GetComponentsInChildren<Button>();
            RoomButton("Close mission",missionDrawer.transform,"Back",16,235,268,()=>missionDrawer.SetActive(false));
            siteView = RoomButton("Station view",missionDrawer.transform,"Full-size gas station",302,235,269,()=>PracticeEnvironment.Toggle());
            siteViewLabel=siteView.GetComponentInChildren<TextMeshProUGUI>();
            leave = RoomButton("Leave mission",missionDrawer.transform,"Free practice",302,235,269,()=>{
                Case.Record("dock3-exit",Case.Dock3.Objective); ExportReport();
                QuestControls.SuspendInput(); NewEncounter(Encounter.AcuteTrauma); missionDrawer.SetActive(false);
            });
            missionDrawer.SetActive(false);
        }

        void ToggleMissionDrawer()
        {
            if (roomDrawer.activeSelf) ShowRoom(false);
            if(Case.Dock3.Active && !Case.Dock3.AtIncident && Case.Running && !missionDrawer.activeSelf) { Case.Dock3.AdvanceRoute(); return; }
            if(Case.Dock3.CanSwitch && Case.Running && !missionDrawer.activeSelf) { ChangeDock3Lead(); return; }
            missionDrawer.SetActive(!missionDrawer.activeSelf);
            RefreshDock3Controls();
        }

        public void StartDock3(Dock3Mode mode)
        {
            if (!Calibrated || Placement.Editing || mode == Dock3Mode.Practice) return;
            QuestControls.SuspendInput();
            NewEncounter(Encounter.AcuteTrauma,mode);
            if (QuestTools.ReviewOpen) QuestTools.SetReview(false);
            missionDrawer.SetActive(false);
            StartDemoEncounter();
        }

        void ChangeDock3Lead()
        {
            if (!Case.Dock3.Switch()) return;
            QuestControls.SuspendInput();
            missionDrawer.SetActive(false);
        }

        void GiveDock3Handoff()
        {
            var mission = Case.Dock3;
            if (mission.Lead == Dock3Role.Fire) mission.ReleasePatient();
            else mission.Finish();
            missionDrawer.SetActive(false);
        }

        void RefreshDock3Controls()
        {
            if (!missionDrawer) return;
            var mission = Case.Dock3;
            fireDispatch.SetActive(mission.Active && mission.Lead==Dock3Role.Fire);
            if(mission.Active && Case.Complete && reportedEncounter != Case.EncounterNumber)
            {
                reportedEncounter = Case.EncounterNumber;
                ExportReport();
                missionDrawer.SetActive(true);
            }
            entryLabel.text = !mission.Active ? "Station 3" : Case.Complete ? "Debrief" : !mission.AtIncident ? "Go to " + (mission.RouteStop==0?"store":mission.RouteStop==1?"aisle":"crash") : mission.CanSwitch ? "Switch to EMS" : (mission.FireOut && !mission.Released) || mission.Ready ? "Handoff" : "Mission";
            if (!missionDrawer.activeSelf) return;
            leave.gameObject.SetActive(mission.Active && (!Case.Running || Case.Complete));
            siteView.gameObject.SetActive(!mission.Active);
            siteView.interactable=PracticeEnvironment.CanToggle && !PracticeEnvironment.Transitioning;
            siteViewLabel.text=PracticeEnvironment.Transitioning?"Entering scene…":PracticeEnvironment.WarehouseEnabled?"Use passthrough":"Full-size gas station";
            bool starting = !mission.Active || Case.Complete;
            choices.SetActive(starting);
            liveMission.SetActive(!starting);
            missionTitle.text = Case.Complete && mission.Active ? "Station 3 · debrief" : mission.Definition.title;
            if (starting)
            {
                missionBrief.text = !Calibrated ? "Place the patient, then select a crew." :
                    mission.Outcome != null ? mission.Outcome + "\n" + mission.HandoffSummary : mission.Definition.dispatch +
                    (PracticeEnvironment.WarehouseEnabled?"\nLeft stick moves · Right stick turns 30°":"");
                foreach (var button in crewChoices) button.interactable = Calibrated && !Placement.Editing && !PracticeEnvironment.Transitioning;
                return;
            }
            missionBrief.text = mission.Objective;
            if (mission.Released && mission.Bedside && !Case.Trauma.BleedingStopped)
                missionBrief.text = mission.Definition.handoff;
            handoffLabel.text = mission.Lead == Dock3Role.Fire ? (mission.Released ? "Handoff given" : "Release patient to EMS") : "Hand off for transport";
            handoff.interactable = Case.Running && (mission.Lead == Dock3Role.Fire ? mission.FireOut && !mission.Released : mission.Ready);
            roleSwitch.gameObject.SetActive(mission.CanSwitch);
            roleSwitch.interactable = Case.Running;
            handoff.gameObject.SetActive(!mission.CanSwitch);
            switchLabel.text = mission.Lead == Dock3Role.Fire ? "Switch to EMS" : "Switch to Fire";
        }
    }
}
