using System;
using UnityEngine;

namespace EMS.Training
{
    public enum PlayerRole { Fire, EMS }
    public enum ScenarioRoleVisibility { FireInteractable, EMSInteractable, SharedClue }

    [Serializable]
    public sealed class ScenarioRoleDefinition
    {
        public string id, callSign, briefing, stageAnchor;
        public Vector3 stageOffset, vehicleOffset;
    }

    // The role changes ownership of interactions, never the incident clock or patient.
    public sealed class ScenarioRoleManager
    {
        ScenarioRoleDefinition fire, ems;
        public PlayerRole StartingRole { get; private set; }
        public PlayerRole ActiveRole { get; private set; }
        public PlayerRole SupportingRole => ActiveRole == PlayerRole.Fire ? PlayerRole.EMS : PlayerRole.Fire;
        public ScenarioRoleDefinition CurrentDefinition => ActiveRole == PlayerRole.Fire ? fire : ems;

        internal void Reset(PlayerRole startingRole, ScenarioRoleDefinition fireRole, ScenarioRoleDefinition emsRole)
        {
            StartingRole = ActiveRole = startingRole;
            fire = fireRole;
            ems = emsRole;
        }

        internal void SetLead(PlayerRole role)
        {
            ActiveRole = role;
        }

        public bool Allows(ScenarioRoleVisibility visibility) => visibility switch
        {
            ScenarioRoleVisibility.FireInteractable => ActiveRole == PlayerRole.Fire,
            ScenarioRoleVisibility.EMSInteractable => ActiveRole == PlayerRole.EMS,
            ScenarioRoleVisibility.SharedClue => true,
            _ => false,
        };
    }
}
