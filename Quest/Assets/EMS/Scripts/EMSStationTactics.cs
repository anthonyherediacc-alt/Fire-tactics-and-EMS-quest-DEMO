using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EMS.Training
{
    public partial class EMSTrainingController
    {
        Button tacticalEntry, debriefReviewButton;
        bool reviewingStationDebrief;
        readonly Button[] phaseButtons = new Button[3];
        readonly TextMeshProUGUI[] phaseLabels = new TextMeshProUGUI[3];
        readonly string[] phaseChoiceIds = new string[3];
        TextMeshProUGUI stationMetrics, stationTacticalFeedback;

        void BuildStationTactics()
        {
            tacticalEntry = StationButton("Station tactics", content, "Tactics", 148, 370, 146, 38, () =>
            {
                missionAccess.SetActive(false);
                missionDrawer.SetActive(true);
                RefreshDock3Controls();
            }, StationControl);
            tacticalEntry.gameObject.SetActive(false);
            debriefReviewButton = StationButton("Review Station debrief", choices.transform, "Review decision", 302, 166, 268, 52, () =>
            {
                reviewingStationDebrief = true;
                RefreshDock3Controls();
            }, StationControl);

            stationTacticalFeedback = DemoLabel("Tactical feedback", liveMission.transform,
                "",22,129,548,39,16,StationTeal);
            for (int i = 0; i < phaseButtons.Length; i++)
            {
                int slot = i;
                phaseButtons[i] = StationButton("Station tactical option " + (i + 1),
                    liveMission.transform, "", 22 + i * 186, 170, 176, 46,
                    () => ChooseStationTactic(slot), StationControl);
                var label = phaseButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                label.fontSize = 17;
                label.enableAutoSizing = true;
                label.fontSizeMin = 14;
                label.fontSizeMax = 17;
                phaseLabels[i] = label;
            }

            stationMetrics = DemoLabel("Station exercise metrics", missionDrawer.transform,
                "", 22, 136, 548, 28, 16, StationTeal);
            stationMetrics.fontStyle = FontStyles.Bold;
            stationMetrics.gameObject.SetActive(false);
        }

        static string StationRolePhase(Dock3Incident mission)
        {
            string role = mission.Lead == Dock3Role.Fire ? "FIRE" : "EMS";
            string phase;
            switch (mission.Flow.Phase)
            {
                case MissionPhase.ArrivalSizeUp: phase = "ARRIVAL & SIZE-UP"; break;
                case MissionPhase.PrimaryObjective: phase = "PRIMARY OBJECTIVE"; break;
                case MissionPhase.VictimHandoff: phase = "VICTIM HANDOFF"; break;
                default: phase = "INCIDENT STABILIZED"; break;
            }
            return role + "  /  " + phase;
        }

        void RefreshStationTactics(Dock3Incident mission)
        {
            var options = mission.Flow.Choices;
            int count = Mathf.Min(phaseButtons.Length, options.Count);
            var selected = mission.Flow.SelectedChoiceId;
            for (int i = 0; i < phaseButtons.Length; i++)
            {
                var button = phaseButtons[i];
                button.gameObject.SetActive(i < count);
                if (i >= count) { phaseChoiceIds[i] = null; continue; }
                var option = options[i];
                bool picked = selected == option.id;
                phaseChoiceIds[i] = option.id;
                phaseLabels[i].text = picked ? "Chosen: " + option.label : option.label;
                var color = picked ? appliedAccent : StationControl;
                if (button.targetGraphic.color != color) StyleStationButton(button, color, picked ? StationSurface : StationText);
                button.interactable = (Case.Running || Case.Complete) && string.IsNullOrEmpty(selected);
            }
            stationTacticalFeedback.text = mission.Flow.Feedback ?? "";
        }

        void ChooseStationTactic(int slot)
        {
            var choice = phaseChoiceIds[slot];
            if (string.IsNullOrEmpty(choice) || !Case.Dock3.TryChoose(choice)) return;
            QuestControls?.ConfirmStationChoice();
            if (Case.Complete) ExportReport();
            RefreshDock3Controls();
        }

        void RefreshStationMetrics(Dock3Incident mission)
        {
            var summary = mission.Flow.Snapshot();
            string time = System.TimeSpan.FromSeconds(summary.ResponseSeconds).ToString(@"m\:ss");
            stationMetrics.text = $"Time {time}    Safety checks {summary.SafetyChecksCompleted}    Simulated survival score {summary.PatientSurvivalScore}/100";
        }
    }
}
