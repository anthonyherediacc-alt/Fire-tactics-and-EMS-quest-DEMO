using TMPro;
using UnityEngine;

namespace EMS.Training
{
    public partial class EMSTrainingController
    {
        const string StationAccessPrefix = "EMS.Station.Access.";
        const float LargeMissionPanelScale = 1.25f;
        const float AuthoredCaptionSeconds = 9;

        bool largeMissionPanel, largeMissionCaptions, dimMissionCaptions, neutralMissionColors;
        bool missionCaptionsEnabled;
        TextMeshProUGUI panelScaleLabel, captionToggleLabel, captionScaleLabel, captionSurfaceLabel, roleColorLabel;
        TextMeshProUGUI stickOptionsLabel, vignetteOptionsLabel, sprayOptionsLabel;
        GameObject missionCaption;
        RectTransform captionRect;
        EMSRoundedImage captionSurface;
        TextMeshProUGUI captionSpeaker, captionLine;
        int captionEncounter = -1;
        bool captionReleased, captionTransport;
        float captionUntil;

        void BuildMissionAccessibility(Transform card)
        {
            largeMissionPanel = PlayerPrefs.GetInt(StationAccessPrefix + "LargePanel", 0) != 0;
            largeMissionCaptions = PlayerPrefs.GetInt(StationAccessPrefix + "LargeCaptions", 0) != 0;
            dimMissionCaptions = PlayerPrefs.GetInt(StationAccessPrefix + "DimCaptions", 0) != 0;
            neutralMissionColors = PlayerPrefs.GetInt(StationAccessPrefix + "NeutralColors", 0) != 0;
            missionCaptionsEnabled = PlayerPrefs.GetInt(StationAccessPrefix + "Captions", 1) != 0;
            spatialUI.SetPanelScale(largeMissionPanel ? LargeMissionPanelScale : 1f);

            missionAccess = Rect("Mission accessibility options", card, 0, 0, 592, 276).gameObject;
            var options = missionAccess.transform;
            DemoLabel("Accessibility title", options, "Accessibility", 22, 17, 548, 43, 30, StationText).fontStyle = FontStyles.Bold;
            TextMeshProUGUI Setting(string name, float x, float y, UnityEngine.Events.UnityAction changed) =>
                StationButton(name, options, "", x, y, 268, 47, changed, StationControl).GetComponentInChildren<TextMeshProUGUI>();

            panelScaleLabel = Setting("Mission panel size", 22, 63, () =>
            {
                largeMissionPanel = !largeMissionPanel;
                QuestControls.SuspendInput();
                spatialUI.SetPanelScale(largeMissionPanel ? LargeMissionPanelScale : 1f);
                SaveAccessOption("LargePanel", largeMissionPanel);
            });
            roleColorLabel = Setting("Mission role color", 302, 63, () =>
            {
                neutralMissionColors = !neutralMissionColors;
                SaveAccessOption("NeutralColors", neutralMissionColors);
            });
            captionToggleLabel = Setting("Mission captions", 22, 117, () =>
            {
                missionCaptionsEnabled = !missionCaptionsEnabled;
                SaveAccessOption("Captions", missionCaptionsEnabled);
            });
            captionScaleLabel = Setting("Mission caption size", 302, 117, () =>
            {
                largeMissionCaptions = !largeMissionCaptions;
                SaveAccessOption("LargeCaptions", largeMissionCaptions);
                ApplyCaptionStyle();
            });
            captionSurfaceLabel = Setting("Mission caption backing", 22, 171, () =>
            {
                dimMissionCaptions = !dimMissionCaptions;
                SaveAccessOption("DimCaptions", dimMissionCaptions);
                ApplyCaptionStyle();
            });
            sprayOptionsLabel = Setting("Fire trigger mode", 302, 171, QuestControls.ToggleStationSprayMode);
            stickOptionsLabel = Setting("Station stick layout", 22, 225, QuestControls.SwapStationSticks);
            vignetteOptionsLabel = Setting("Station comfort vignette", 302, 225, QuestControls.CycleStationVignette);
            missionAccess.SetActive(false);

            missionCaption = StationCard("Authored mission caption", content, 24, 65, 592, 116);
            captionRect = (RectTransform)missionCaption.transform;
            captionSurface = missionCaption.GetComponent<EMSRoundedImage>();
            captionSpeaker = DemoLabel("Caption speaker", captionRect, "", 22, 10, 548, 23, 16, StationAmber);
            captionSpeaker.fontStyle = FontStyles.Bold;
            captionLine = DemoLabel("Caption text", captionRect, "", 22, 36, 548, 72, 19, StationText);
            ApplyCaptionStyle();
            missionCaption.SetActive(false);
        }

        void RefreshMissionAccessibility()
        {
            panelScaleLabel.text = largeMissionPanel ? "Panel size · Large" : "Panel size · Standard";
            roleColorLabel.text = neutralMissionColors ? "Role accents · Neutral" : "Role accents · Color";
            captionToggleLabel.text = missionCaptionsEnabled ? "Mission captions · On" : "Mission captions · Off";
            captionScaleLabel.text = largeMissionCaptions ? "Caption text · Large" : "Caption text · Standard";
            captionSurfaceLabel.text = dimMissionCaptions ? "Caption backing · Dimmed" : "Caption backing · Solid";
            stickOptionsLabel.text = QuestControls.StationSticksShortLabel;
            vignetteOptionsLabel.text = QuestControls.StationVignetteLabel;
            sprayOptionsLabel.text = QuestControls.StationSprayLabel;
        }

        static void SaveAccessOption(string name, bool enabled)
        {
            PlayerPrefs.SetInt(StationAccessPrefix + name, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        void ApplyCaptionStyle()
        {
            captionSurface.color = dimMissionCaptions ? new Color32(24, 34, 41, 232) : StationSurface;
            captionLine.fontSize = largeMissionCaptions ? 22 : 19;
        }

        void SetMissionCaption(string speaker, string line)
        {
            captionSpeaker.text = speaker;
            captionLine.text = line;
            captionUntil = Case.Elapsed + AuthoredCaptionSeconds;
        }

        void RefreshMissionCaption(Dock3Incident mission, bool compact, bool drawerOpen)
        {
            if (!mission.Active || Case.Complete)
            {
                captionEncounter = -1;
                missionCaption.SetActive(false);
                return;
            }
            if (captionEncounter != Case.EncounterNumber)
            {
                captionEncounter = Case.EncounterNumber;
                captionReleased = mission.Released;
                captionTransport = false;
                if (mission.Released) SetMissionCaption("Fire crew", mission.Definition.handoff);
                else SetMissionCaption("Dispatch", mission.Definition.dispatch);
            }
            if (mission.Released && !captionReleased)
                SetMissionCaption("Fire crew", mission.Definition.handoff);
            if (mission.Ready && !captionTransport)
                SetMissionCaption("Transport crew", "Ready to receive the patient.");
            captionReleased = mission.Released;
            captionTransport = mission.Ready;

            bool visible = missionCaptionsEnabled && !drawerOpen && Calibrated && !Placement.Editing &&
                Case.Elapsed < captionUntil;
            missionCaption.SetActive(visible);
            if (!visible) return;
            captionSpeaker.color = neutralMissionColors ? StationText :
                captionSpeaker.text == "Fire crew" ? StationAmber :
                captionSpeaker.text == "Transport crew" ? StationTeal : StationMuted;
            var position = new Vector2(24, compact ? -65 : 124);
            if (captionRect.anchoredPosition != position) captionRect.anchoredPosition = position;
        }
    }
}
