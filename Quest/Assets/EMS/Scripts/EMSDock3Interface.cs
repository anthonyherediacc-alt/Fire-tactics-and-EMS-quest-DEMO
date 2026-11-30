using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EMS.Training
{
    public partial class EMSTrainingController
    {
        static readonly Color StationSurface = new Color32(24, 34, 41, 255);
        static readonly Color StationText = new Color32(245, 246, 241, 255);
        static readonly Color StationMuted = new Color32(193, 206, 210, 255);
        static readonly Color StationControl = new Color32(55, 69, 77, 255);
        static readonly Color StationAmber = new Color32(244, 194, 111, 255);
        static readonly Color StationTeal = new Color32(149, 220, 206, 255);

        public Dock3FireField DockFire { get; private set; }
        public Dock3Approach Approach { get; private set; }
        GameObject missionDrawer, choices, liveMission, fireDispatch, missionAccess;
        Button missionEntry, roleSwitch, handoff, leave, siteView, showMissionAccess;
        TextMeshProUGUI siteViewLabel;
        Button[] crewChoices;
        int reportedEncounter = -1;
        int responsePanelEncounter = -1, responsePanelStop = -1, responsePanelMoveFrame = -1;
        bool compactFireLayout, liveDrawerLayout;
        Color appliedAccent;
        TextMeshProUGUI entryLabel, dispatchStatus, dispatchTitle, dispatchObjective;
        TextMeshProUGUI missionEyebrow, missionTitle, missionBrief, missionGuide, handoffLabel, switchLabel;

        void BuildDock3Controls()
        {
            var source = Resources.Load<TextAsset>("Station3Mission");
            if (!ResponseMissionDefinition.TryRead(source.text, out var definition, out string issue))
                throw new System.InvalidOperationException(issue);
            var roleSource = Resources.Load<TextAsset>("Station3RoleFlow");
            if (!roleSource)
                throw new System.InvalidOperationException("Station 3 role flow is missing.");
            if (!MissionFlowDefinition.TryRead(roleSource.text, out var roleFlow, out string roleIssue))
                throw new System.InvalidOperationException(roleIssue);
            Case.Dock3.Definition = definition;
            Case.Dock3.RoleFlowDefinition = roleFlow;
            Approach = gameObject.AddComponent<Dock3Approach>();
            Approach.Initialize(this);
            InitializeVictimHandoff();
            gameObject.AddComponent<StationBurnPresentation>().Initialize(this);
            DockFire = gameObject.AddComponent<Dock3FireField>();
            DockFire.Initialize(this);

            missionEntry = RoomButton("Dock 3 mission", content, "Station 3", 148, 370, 146, ToggleMissionDrawer);
            entryLabel = missionEntry.GetComponentInChildren<TextMeshProUGUI>();

            // The working panel uses only the bottom of the existing world-space canvas.
            fireDispatch = StationCard("Fire dispatch", content, 24, 193, 592, 225);
            fireDispatch.transform.SetAsFirstSibling();
            dispatchStatus = DemoLabel("Response status", fireDispatch.transform, "", 22, 12, 548, 25, 16, StationAmber);
            dispatchStatus.fontStyle = FontStyles.Bold;
            dispatchTitle = DemoLabel("Response title", fireDispatch.transform, "", 22, 36, 548, 40, 29, StationText);
            dispatchTitle.fontStyle = FontStyles.Bold;
            dispatchObjective = DemoLabel("Response objective", fireDispatch.transform, "", 22, 75, 548, 48, 19, StationMuted);
            fireDispatch.SetActive(false);

            missionDrawer = StationCard("Dock 3 briefing", content, 24, 23, 592, 334);
            var card = missionDrawer.transform;
            missionEyebrow = DemoLabel("Incident phase", card, "", 22, 12, 548, 25, 16, StationAmber);
            missionEyebrow.fontStyle = FontStyles.Bold;
            missionTitle = DemoLabel("Incident title", card, "", 22, 37, 548, 39, 30, StationText);
            missionTitle.fontStyle = FontStyles.Bold;
            missionTitle.textWrappingMode = TextWrappingModes.NoWrap;
            missionBrief = DemoLabel("Incident message", card, "", 22, 83, 548, 46, 20, StationMuted);
            missionGuide = DemoLabel("Station controls", card, "", 22, 137, 548, 24, 17, StationMuted);

            choices = Rect("Crew choices", card, 0, 0, 592, 334).gameObject;
            StationButton("Start combined", choices.transform, "New mission · play both roles", 22, 166, 548, 52,
                () => StartDock3(Dock3Mode.Combined), StationAmber);
            StationButton("Start Fire", choices.transform, "Fire only · " + roleFlow.fire.callSign, 22, 228, 268, 46,
                () => StartDock3(Dock3Mode.FireOnly), StationControl);
            StationButton("Start EMS", choices.transform, "EMS only · " + roleFlow.ems.callSign, 302, 228, 268, 46,
                () => StartDock3(Dock3Mode.EMSOnly), StationControl);
            crewChoices = choices.GetComponentsInChildren<Button>();

            liveMission = Rect("Incident actions", card, 0, 0, 592, 334).gameObject;
            handoff = StationButton("Incident handoff", liveMission.transform, "Give handoff", 22, 221, 548, 48,
                GiveDock3Handoff, StationAmber);
            handoffLabel = handoff.GetComponentInChildren<TextMeshProUGUI>();
            roleSwitch = StationButton("Change lead", liveMission.transform, "Switch to EMS", 22, 221, 548, 48,
                ChangeDock3Lead, StationAmber);
            switchLabel = roleSwitch.GetComponentInChildren<TextMeshProUGUI>();
            BuildStationTactics();

            StationButton("Close mission", card, "Back", 22, 282, 100, 42, () =>
            {
                if (missionAccess.activeSelf) missionAccess.SetActive(false);
                else if (reviewingStationDebrief) reviewingStationDebrief = false;
                else missionDrawer.SetActive(false);
            }, StationControl);
            showMissionAccess = StationButton("Mission accessibility", card, "Accessibility", 134, 282, 165, 42,
                () => missionAccess.SetActive(true), StationControl);
            siteView = StationButton("Station view", card, "Full-size gas station", 311, 282, 259, 42,
                () => PracticeEnvironment.Toggle(), StationControl);
            siteViewLabel = siteView.GetComponentInChildren<TextMeshProUGUI>();
            leave = StationButton("Leave mission", card, "Free practice", 311, 282, 259, 42, () =>
            {
                Case.Record("dock3-exit", Case.Dock3.Objective);
                ExportReport();
                QuestControls.SuspendInput();
                NewEncounter(Encounter.AcuteTrauma);
                missionDrawer.SetActive(false);
            }, StationControl);

            BuildMissionAccessibility(card);
            missionDrawer.SetActive(false);
        }

        GameObject StationCard(string name, Transform parent, float x, float y, float width, float height)
        {
            var card = Rect(name, parent, x, y, width, height).gameObject;
            var surface = card.AddComponent<EMSRoundedImage>();
            surface.color = StationSurface;
            surface.Radius = 14;
            surface.raycastTarget = false;
            return card;
        }

        Button StationButton(string name, Transform parent, string label, float x, float y, float width, float height,
            UnityEngine.Events.UnityAction action, Color fill)
        {
            var button = RoomButton(name, parent, label, x, y, width, action, height);
            ((EMSRoundedImage)button.targetGraphic).Radius = 9;
            StyleStationButton(button, fill, fill == StationControl ? StationText : StationSurface);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.fontSize = 19;
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        static void StyleStationButton(Button button, Color fill, Color text)
        {
            button.targetGraphic.color = fill;
            button.GetComponentInChildren<TextMeshProUGUI>(true).color = text;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.91f, .94f, .97f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.77f, .81f, .85f);
            colors.disabledColor = new Color(.68f, .70f, .72f, 1);
            colors.fadeDuration = .08f;
            button.colors = colors;
        }

        static void LayoutMissionButton(Button button, float x, float y, float width, float height)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true).rectTransform;
            label.anchoredPosition = new Vector2(8, -3);
            label.sizeDelta = new Vector2(width - 16, height - 6);
        }

        void ToggleMissionDrawer()
        {
            if (roomDrawer.activeSelf) ShowRoom(false);
            var mission = Case.Dock3;
            if (mission.Active && !mission.AtIncident && Case.Running && !missionDrawer.activeSelf)
            {
                mission.AdvanceRoute();
                return;
            }
            if (mission.CanSwitch && Case.Running && !missionDrawer.activeSelf)
            {
                ChangeDock3Lead();
                return;
            }
            missionAccess.SetActive(false);
            reviewingStationDebrief = false;
            missionDrawer.SetActive(!missionDrawer.activeSelf);
            RefreshDock3Controls();
        }

        public void StartDock3(Dock3Mode mode)
        {
            if (!Calibrated || Placement.Editing || mode == Dock3Mode.Practice) return;
            QuestControls.SuspendInput();
            NewEncounter(Encounter.AcuteTrauma, mode);
            if (QuestTools.ReviewOpen) QuestTools.SetReview(false);
            missionAccess.SetActive(false);
            reviewingStationDebrief = false;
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
            if (mission.CanTransferVictim && VictimHandoff)
            {
                if (!VictimHandoff.AssistTransfer()) return;
            }
            else if (mission.Lead == Dock3Role.Fire) mission.ReleasePatient();
            else mission.Finish();
            missionDrawer.SetActive(false);
        }

        void RefreshDock3Controls()
        {
            if (!missionDrawer) return;
            var mission = Case.Dock3;
            if (mission.Active && Case.Complete && reportedEncounter != Case.EncounterNumber)
            {
                reportedEncounter = Case.EncounterNumber;
                ExportReport();
                missionAccess.SetActive(false);
                reviewingStationDebrief = false;
                missionDrawer.SetActive(true);
            }

            bool drawerOpen = missionDrawer.activeSelf;
            bool compact = mission.Active && !mission.Bedside && !Case.Complete && Calibrated && !Placement.Editing
                && !drawerOpen && !roomDrawer.activeSelf;
            Color accent = neutralMissionColors ? StationText : mission.Lead == Dock3Role.Fire ? StationAmber : StationTeal;
            bool liveDrawer = drawerOpen && mission.Active && !Case.Complete;
            if (compactFireLayout != compact || liveDrawerLayout != liveDrawer || appliedAccent != accent)
            {
                appliedAccent = accent;
                compactFireLayout = compact;
                liveDrawerLayout = liveDrawer;
                LayoutMissionButton(missionEntry, compact ? 46 : 148, compact ? 312 : 370, compact ? 330 : 146, compact ? 50 : 38);
                if (liveDrawer) LayoutMissionButton(demoButton, 148, 370, 146, 38);
                else LayoutMissionButton(demoButton, compact ? 388 : 34, compact ? 312 : 220, compact ? 206 : 572, compact ? 50 : 58);
                StyleStationButton(missionEntry, compact ? accent : EMSUIStyle.Secondary, compact ? StationSurface : DemoInk);
                StyleStationButton(demoButton, compact || liveDrawer ? StationControl : DemoBlue, compact || liveDrawer ? StationText : Color.white);
                entryLabel.fontSize = compact ? 21 : 18;
                demoButtonLabel.fontSize = compact || liveDrawer ? 20 : 25;
                missionEyebrow.color = dispatchStatus.color = accent;
                StyleStationButton(crewChoices[0], accent, StationSurface);
                StyleStationButton(roleSwitch, accent, StationSurface);
                StyleStationButton(handoff, accent, StationSurface);
            }

            fireDispatch.SetActive(compact);
            tacticalEntry.gameObject.SetActive(compact);
            demoReadings.gameObject.SetActive(!compact && !drawerOpen);
            missionEntry.gameObject.SetActive(!liveDrawer);
            demoButton.gameObject.SetActive(!drawerOpen || liveDrawer);
            entryLabel.text = MissionActionLabel(mission, compact);
            if (compact) RefreshFireResponse(mission);
            PlaceResponsePanel(mission);
            RefreshMissionCaption(mission, compact, drawerOpen || roomDrawer.activeSelf);
            if (!drawerOpen) return;

            bool accessibility = missionAccess.activeSelf;
            bool starting = !mission.Active || Case.Complete;
            bool reviewDecision = Case.Complete && reviewingStationDebrief;
            missionEyebrow.gameObject.SetActive(!accessibility);
            missionTitle.gameObject.SetActive(!accessibility);
            missionBrief.gameObject.SetActive(!accessibility);
            bool showGuide = !accessibility && !mission.Active && Calibrated && PracticeEnvironment.FullSizeSelected;
            bool showMetrics = !accessibility && mission.Active && Case.Complete && !reviewDecision;
            missionGuide.gameObject.SetActive(showGuide);
            if (showGuide) missionGuide.text = QuestControls.StationSticksLabel;
            stationMetrics.gameObject.SetActive(showMetrics);
            if (showMetrics) RefreshStationMetrics(mission);
            showMissionAccess.gameObject.SetActive(!accessibility);
            choices.SetActive(!accessibility && starting && !reviewDecision);
            liveMission.SetActive(!accessibility && (!starting || reviewDecision));
            leave.gameObject.SetActive(!accessibility && mission.Active && (!Case.Running || Case.Complete));
            siteView.gameObject.SetActive(!accessibility && !mission.Active);
            if (accessibility)
            {
                RefreshMissionAccessibility();
                return;
            }
            siteView.interactable = PracticeEnvironment.CanToggle && !PracticeEnvironment.Transitioning;
            siteViewLabel.text = PracticeEnvironment.Transitioning ? "Entering scene..." :
                PracticeEnvironment.FullSizeSelected ? "Use passthrough" : "Full-size gas station";
            missionEyebrow.text = Case.Complete && mission.Active ? "RESPONSE COMPLETE" :
                !mission.Active ? "DISPATCH" : StationRolePhase(mission);
            missionTitle.text = Case.Complete && mission.Active ? "Station 3 debrief" : mission.Definition.title;
            if (reviewDecision)
            {
                missionBrief.text = "Choose a debrief focus for this completed incident.";
                handoff.gameObject.SetActive(false);
                roleSwitch.gameObject.SetActive(false);
                RefreshStationTactics(mission);
                return;
            }
            if (starting)
            {
                missionBrief.text = !Calibrated ? "Place the patient, then select a crew." :
                    mission.Outcome != null ? mission.Outcome + "\n" + mission.HandoffSummary : mission.Definition.dispatch;
                foreach (var button in crewChoices)
                    button.interactable = Calibrated && !Placement.Editing && !PracticeEnvironment.Transitioning;
                debriefReviewButton.gameObject.SetActive(Case.Complete);
                var combinedRect = (RectTransform)crewChoices[0].transform;
                float combinedWidth = Case.Complete ? 268 : 548;
                if (combinedRect.sizeDelta.x != combinedWidth)
                    LayoutMissionButton(crewChoices[0], 22, 166, combinedWidth, 52);
                crewChoices[0].GetComponentInChildren<TextMeshProUGUI>(true).text = Case.Complete ? "Replay both roles" : "New mission · play both roles";
                return;
            }

            missionBrief.text = mission.Released && mission.Bedside && !Case.Trauma.BleedingStopped ?
                mission.Definition.handoff : mission.Objective;
            RefreshStationTactics(mission);
            bool transferring = VictimHandoff && VictimHandoff.Carrying;
            bool canTransfer = mission.CanTransferVictim && !transferring;
            bool canHandoff = canTransfer || (mission.Lead == Dock3Role.Fire
                ? mission.AtIncident && mission.FireOut && !mission.Released && !VictimHandoff : mission.Ready);
            handoffLabel.text = transferring ? "Patient transfer in progress" :
                canTransfer ? "Assist transfer to triage" : mission.Lead == Dock3Role.Fire ?
                mission.Released ? "Handoff given" : canHandoff ? "Release patient to EMS" : "Handoff after suppression" :
                canHandoff ? "Hand off for transport" : !mission.Released ? "Waiting for safe transfer" : "Handoff after transport request";
            handoff.interactable = Case.Running && canHandoff;
            roleSwitch.gameObject.SetActive(mission.CanSwitch);
            roleSwitch.interactable = Case.Running;
            handoff.gameObject.SetActive(!mission.CanSwitch);
            switchLabel.text = "Switch to EMS";
        }

        string MissionActionLabel(Dock3Incident mission, bool compact)
        {
            if (!mission.Active) return "Station 3";
            if (Case.Complete) return "Debrief";
            if (!Case.Running) return "Briefing";
            if (!mission.AtIncident)
                return compact ? mission.Definition.route[mission.RouteStop + 1].label : "Next location";
            if (mission.CanSwitch) return compact ? "Switch to EMS" : "Switch role";
            if ((mission.FireOut && !mission.Released) || mission.Ready) return "Handoff";
            return compact ? "View briefing" : "Mission";
        }

        void RefreshFireResponse(Dock3Incident mission)
        {
            string role = mission.Lead == Dock3Role.Fire ? "FIRE CREW" : "EMS CREW";
            dispatchStatus.text = Case.Running ? role : role + "  ·  PAUSED";
            dispatchTitle.text = !mission.AtIncident ? mission.Definition.route[mission.RouteStop].label :
                mission.Lead == Dock3Role.EMS && !mission.Bedside ? "Ambulance staging" :
                !mission.FireOut ? "Vehicle fire" :
                VictimHandoff && VictimHandoff.Carrying ? "Moving patient to triage" :
                mission.CanTransferVictim ? "Move driver to triage" :
                mission.Released ? "Patient released" : "Fire under control";
            dispatchObjective.text = !Case.Running ? "Resume when ready." :
                mission.AtIncident && !mission.FireOut && mission.Lead == Dock3Role.Fire && !QuestControls.BareHandsActive ?
                QuestControls.StationSprayInstruction :
                VictimHandoff && (VictimHandoff.CanTransfer || VictimHandoff.Carrying) ? VictimHandoff.Hint : mission.Objective;
        }

        void PlaceResponsePanel(Dock3Incident mission)
        {
            bool virtualApproach = mission.Active && !mission.Bedside && Approach.Immersive &&
                (!mission.AtIncident || mission.Lead == Dock3Role.EMS);
            if (!virtualApproach)
            {
                if (responsePanelEncounter >= 0 && Calibrated && !Placement.Editing)
                    spatialUI.ReturnToPatient();
                responsePanelEncounter = responsePanelStop = responsePanelMoveFrame = -1;
                return;
            }
            if (responsePanelEncounter != Case.EncounterNumber || responsePanelStop != mission.RouteStop)
            {
                responsePanelEncounter = Case.EncounterNumber;
                responsePanelStop = mission.RouteStop;
                // The approach aligns its new location in LateUpdate after this refresh.
                responsePanelMoveFrame = Time.frameCount + 1;
                return;
            }
            if (responsePanelMoveFrame < 0 || responsePanelMoveFrame > Time.frameCount ||
                !Approach.Visible || !Calibrated || Placement.Editing)
                return;

            responsePanelMoveFrame = -1;
            if (QuestControls.MovingPanel) return;
            var eye = viewCamera.transform;
            var forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) return;
            var side = Vector3.Cross(Vector3.up, forward);
            var right = forward * 1.20f + side * .62f;
            var left = forward * 1.20f - side * .62f;
            bool ClearPath(Vector3 delta)
            {
                var step = delta / 8f;
                for (int i = 0; i < 8; i++)
                    if ((Approach.WalkDelta(eye.position + step * i, step) - step).sqrMagnitude > .0001f) return false;
                var edge = Vector3.Cross(Vector3.up, delta.normalized) * spatialUI.PhysicalWidth * .50f;
                var center = eye.position + delta;
                return (Approach.WalkDelta(center, edge) - edge).sqrMagnitude < .0001f &&
                    (Approach.WalkDelta(center, -edge) + edge).sqrMagnitude < .0001f;
            }
            Vector3 placement = ClearPath(right) ? right : ClearPath(left) ? left : Vector3.zero;
            if (placement == Vector3.zero) return;
            // Stage transitions can re-site the rail. Ordinary head and stick motion leave it anchored.
            QuestControls.SuspendInput();
            spatialUI.SetExternalPose(eye.position + placement + Vector3.down * .18f,
                Quaternion.LookRotation(placement, Vector3.up));
        }
    }
}
