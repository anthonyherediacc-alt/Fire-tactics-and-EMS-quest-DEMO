using UnityEngine;

namespace EMS.Training
{
    public partial class EMSTrainingController
    {
        public VictimHandoffZone VictimHandoff { get; private set; }
        public Pose IncidentOrigin => VictimHandoff && VictimHandoff.SceneLocked ? VictimHandoff.ScenePose :
            new Pose(patient.position,patient.rotation);

        void InitializeVictimHandoff()
        {
            VictimHandoff=gameObject.AddComponent<VictimHandoffZone>();
            VictimHandoff.Initialize(this);
        }
    }
}

