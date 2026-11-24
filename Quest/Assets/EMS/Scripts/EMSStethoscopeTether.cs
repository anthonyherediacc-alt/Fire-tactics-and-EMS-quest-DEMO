using UnityEngine;

namespace EMS.Training
{
    [DefaultExecutionOrder(400)]
    public sealed class EMSStethoscopeTether : MonoBehaviour
    {
        // Extended virtual-demo reach; not the dimensions of a physical stethoscope.
        public const float TubeLength = 2.5f;
        public EMSFlexibleTube Tube;
        public Transform Earpiece;
        public Transform ConnectionPoint;
        Transform head, patient;
        public Vector3 Connection => ConnectionPoint ? ConnectionPoint.position : transform.TransformPoint(new Vector3(0, .012f, 0));
        public Vector3 Neck => head ? head.TransformPoint(new Vector3(0, -.19f, .06f)) : Connection;
        public bool ReachesHead(bool retaining) => head && Vector3.Distance(Connection, Neck) <= TubeLength + (retaining ? .01f : 0);
        public void Bind(Transform view, Transform floor) { head = view; patient = floor; Tube.Patient = floor; }
        void LateUpdate()
        {
            if (!head || !patient || !Tube || !Earpiece) return;
            var end = Neck;
            Earpiece.SetPositionAndRotation(end, head.rotation);
            // Keep a modest hanging curve rather than a large coil at short reach.
            // Endpoints never pull the earpieces away from the learner's head.
            float span=Vector3.Distance(Connection,end);
            Tube.Simulate(Connection,end,Mathf.Max(.75f,span+.14f),patient.position,patient.up);
        }
    }
}
