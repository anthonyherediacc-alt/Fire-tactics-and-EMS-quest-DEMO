using System;
using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    public enum MissionPhase { ArrivalSizeUp, PrimaryObjective, VictimHandoff, IncidentStabilized }
    public enum MissionChoiceEffect { None, ProtectExposures, PrioritizeStock, RequestSupport, WarmZoneReady }

    [Serializable]
    public sealed class MissionChoiceDefinition
    {
        public string id, label, feedback, effect;
        public bool safetyCheck;
    }

    [Serializable]
    public sealed class MissionPhaseDefinition
    {
        public string id, label;
        public MissionChoiceDefinition[] choices;
    }

    [Serializable]
    public sealed class VictimTransferDefinition
    {
        public float reach, rayReach, rayTolerance, maxCarry, liftLimit;
        public float carryDamping, carrySpeed, settleSeconds, returnSeconds, assistSeconds, crewReadySeconds;
        public Vector3[] matOffsets;

        internal bool IsValid => Positive(reach) && Positive(rayReach) && Positive(rayTolerance) &&
            Positive(maxCarry) && Positive(liftLimit) && Positive(carryDamping) && Positive(carrySpeed) &&
            Positive(settleSeconds) && Positive(returnSeconds) && Positive(assistSeconds) &&
            Positive(crewReadySeconds) && matOffsets!=null && matOffsets.Length>0 && matOffsets.Length<=8 &&
            Array.TrueForAll(matOffsets,offset=>float.IsFinite(offset.sqrMagnitude) &&
                offset.sqrMagnitude>0 && offset.sqrMagnitude<=maxCarry*maxCarry);

        static bool Positive(float value)=>float.IsFinite(value) && value>0 && value<=10;
    }

    [Serializable]
    public sealed class MissionFlowDefinition
    {
        public int schemaVersion;
        public string missionId;
        public ScenarioRoleDefinition fire, ems;
        public MissionPhaseDefinition[] phases;
        public VictimTransferDefinition transfer;
        public float emsSizeUpSeconds, aiFireStartsAt, aiFireWaterRate, aiEmsCareDelay, aiEmsTransportDelay;
        public float protectedSpreadDelay, reinforcementSeconds, reinforcementWaterRate;

        public static bool TryRead(string json, out MissionFlowDefinition definition, out string issue)
        {
            definition = null;
            try
            {
                var data = JsonUtility.FromJson<MissionFlowDefinition>(json);
                if (data == null || data.schemaVersion != 1 || string.IsNullOrWhiteSpace(data.missionId) ||
                    !ValidRole(data.fire, "Fire") || !ValidRole(data.ems, "EMS"))
                    throw new FormatException("Role flow needs a mission ID, version 1 and two valid staging definitions.");
                if (data.phases == null || data.phases.Length != 4)
                    throw new FormatException("Author all four mission pockets in sequence.");
                if(data.transfer==null || !data.transfer.IsValid)
                    throw new FormatException("Author a valid rescue-sheet reach, motion and mat placements.");
                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < data.phases.Length; ++i)
                {
                    var phase = data.phases[i];
                    if (phase == null || phase.id != ((MissionPhase)i).ToString() || string.IsNullOrWhiteSpace(phase.label) ||
                        phase.choices == null || phase.choices.Length < 2 || phase.choices.Length > 3)
                        throw new FormatException("Each mission pocket needs two or three choices.");
                    foreach (var choice in phase.choices)
                    {
                        if (choice == null || string.IsNullOrWhiteSpace(choice.id) || !ids.Add(choice.id) ||
                            string.IsNullOrWhiteSpace(choice.label) || string.IsNullOrWhiteSpace(choice.feedback) ||
                            !TryEffect(choice.effect, out _))
                            throw new FormatException("Choices need unique IDs, feedback and recognized outcomes.");
                    }
                }
                if (!ValidTime(data.emsSizeUpSeconds) || !ValidTime(data.aiFireStartsAt) ||
                    data.emsSizeUpSeconds > data.aiFireStartsAt || !ValidTime(data.aiFireWaterRate) ||
                    !ValidTime(data.aiEmsCareDelay) || !ValidTime(data.aiEmsTransportDelay) ||
                    data.aiEmsTransportDelay <= data.aiEmsCareDelay || !ValidTime(data.reinforcementSeconds) ||
                    !ValidTime(data.reinforcementWaterRate) || !ValidTime(data.protectedSpreadDelay))
                    throw new FormatException("Role flow contains invalid simulator timing.");
                definition = data;
                issue = null;
                return true;
            }
            catch (Exception error) when (error is ArgumentException || error is FormatException)
            {
                issue = error.Message;
                return false;
            }
        }

        static bool ValidTime(float value) => float.IsFinite(value) && value > 0 && value <= 120;

        static bool ValidRole(ScenarioRoleDefinition role, string id) => role != null && role.id == id &&
            !string.IsNullOrWhiteSpace(role.callSign) && !string.IsNullOrWhiteSpace(role.briefing) &&
            !string.IsNullOrWhiteSpace(role.stageAnchor) && float.IsFinite(role.stageOffset.sqrMagnitude) &&
            float.IsFinite(role.vehicleOffset.sqrMagnitude);

        internal static bool TryEffect(string text, out MissionChoiceEffect effect)
        {
            switch (text)
            {
                case "None": effect = MissionChoiceEffect.None; return true;
                case "ProtectExposures": effect = MissionChoiceEffect.ProtectExposures; return true;
                case "PrioritizeStock": effect = MissionChoiceEffect.PrioritizeStock; return true;
                case "RequestSupport": effect = MissionChoiceEffect.RequestSupport; return true;
                case "WarmZoneReady": effect = MissionChoiceEffect.WarmZoneReady; return true;
                default: effect = MissionChoiceEffect.None; return false;
            }
        }
    }

    public readonly struct MissionMetrics
    {
        public readonly float ResponseSeconds;
        public readonly int SafetyChecksCompleted, PatientSurvivalScore;
        public readonly bool Stabilized;

        public MissionMetrics(float responseSeconds, int checks, int simulationScore, bool stabilized)
        {
            ResponseSeconds = responseSeconds;
            SafetyChecksCompleted = checks;
            PatientSurvivalScore = simulationScore;
            Stabilized = stabilized;
        }
    }

    public sealed class MissionFlowController
    {
        static readonly MissionChoiceDefinition[] NoChoices = Array.Empty<MissionChoiceDefinition>();
        readonly MissionChoiceDefinition[] selected = new MissionChoiceDefinition[4];
        MissionFlowDefinition definition;
        float responseAt, exposure, supportRequestedAt;
        int safetyChecks;
        int choiceFlags;

        public ScenarioRoleManager Roles { get; } = new ScenarioRoleManager();
        public MissionPhase Phase { get; private set; }
        public string PhaseLabel => definition?.phases[(int)Phase].label ?? "";
        public IReadOnlyList<MissionChoiceDefinition> Choices => definition?.phases[(int)Phase].choices ?? NoChoices;
        public string SelectedChoiceId => selected[(int)Phase]?.id;
        public string Feedback => selected[(int)Phase]?.feedback ?? "";
        public bool HasSelection => selected[(int)Phase] != null;
        public MissionFlowDefinition Definition => definition;
        public event Action<MissionPhase> PhaseChanged;
        public event Action<MissionChoiceDefinition> ChoiceAccepted;

        public void Reset(MissionFlowDefinition profile, PlayerRole role)
        {
            definition = profile;
            Roles.Reset(role, profile?.fire, profile?.ems);
            Phase = MissionPhase.ArrivalSizeUp;
            responseAt = supportRequestedAt = -1;
            exposure = 0;
            safetyChecks = 0;
            choiceFlags = 0;
            Array.Clear(selected, 0, selected.Length);
        }

        public void Observe(float elapsed, bool arrived, bool fireOut, bool transferred, bool closed, float patientExposure)
        {
            if (definition == null || !float.IsFinite(elapsed) || elapsed < 0) return;
            if (float.IsFinite(patientExposure)) exposure = Mathf.Clamp01(patientExposure);
            bool ready = arrived && (Roles.StartingRole == PlayerRole.Fire || elapsed >= definition.emsSizeUpSeconds);
            if (responseAt < 0 && ready) responseAt = elapsed;
            var next = closed ? MissionPhase.IncidentStabilized :
                ready && (fireOut || transferred) ? MissionPhase.VictimHandoff :
                ready ? MissionPhase.PrimaryObjective : MissionPhase.ArrivalSizeUp;
            // Once entered, a pocket remains available until the next incident milestone.
            if (next > Phase)
            {
                Phase = next;
                PhaseChanged?.Invoke(next);
            }
        }

        public bool TryChoose(string id, float at)
        {
            if (definition == null || string.IsNullOrEmpty(id) || !float.IsFinite(at) || at < 0 || HasSelection) return false;
            foreach (var choice in definition.phases[(int)Phase].choices)
            {
                if (choice.id != id) continue;
                selected[(int)Phase] = choice;
                if (choice.safetyCheck) safetyChecks++;
                if (MissionFlowDefinition.TryEffect(choice.effect, out var effect) && effect != MissionChoiceEffect.None)
                {
                    choiceFlags |= 1 << (int)effect;
                    if (effect == MissionChoiceEffect.RequestSupport && supportRequestedAt < 0) supportRequestedAt = at;
                }
                ChoiceAccepted?.Invoke(choice);
                return true;
            }
            return false;
        }

        public bool Chose(MissionChoiceEffect effect) => (choiceFlags & (1 << (int)effect)) != 0;
        public float SpreadDelayBonus => Chose(MissionChoiceEffect.ProtectExposures) ? definition.protectedSpreadDelay : 0;
        public float SupportStartsAt => supportRequestedAt >= 0 ? supportRequestedAt + definition.reinforcementSeconds : -1;
        public MissionMetrics Snapshot()
        {
            // Deterministic simulator rubric derived only from the authored exposure state.
            int score = Mathf.RoundToInt(100f * (1f - exposure));
            return new MissionMetrics(responseAt, safetyChecks, score, Phase == MissionPhase.IncidentStabilized);
        }
    }
}
