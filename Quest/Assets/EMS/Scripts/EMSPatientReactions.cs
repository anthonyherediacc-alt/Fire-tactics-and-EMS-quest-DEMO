using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    public enum EMSDemoReaction { WoundStartle, WrongToolContact, LimbMovement }

    /// <summary>Short protective response layered over the patient's current presentation.</summary>
    public sealed class EMSPatientReactions
    {
        struct Joint { public Transform bone; public Vector3 axis; public float degrees; public Quaternion baseline; }
        readonly List<Joint> joints = new List<Joint>();
        bool applied;
        float clock = Duration, cooldown, strength;
        readonly Transform body;
        EMSPatientHandling handling;
        public float Intensity => Active ? Envelope(clock)*strength : 0;
        public const float Duration = 1.3f;
        public bool Active => clock < Duration;
        public float Seconds => clock;
        public int Count { get; private set; }
        public EMSDemoReaction Last { get; private set; }
        public int JointCount => joints.Count;

        public EMSPatientReactions(Transform patient, Transform rig)
        {
            body=patient;
            if (!rig) return;
            foreach (var bone in rig.GetComponentsInChildren<Transform>(true))
            {
                Vector3 worldAxis; float angle;
                if (bone.name == "head") { worldAxis = patient.forward; angle = 6; }
                else if (bone.name == "neck01") { worldAxis = patient.right; angle = -3; }
                else if (bone.name.StartsWith("lowerarm01") && bone.childCount>0) { worldAxis = Vector3.Cross(bone.GetChild(0).position-bone.position,patient.up); angle = bone.name.EndsWith(".L")?8:4; }
                else if (bone.name.StartsWith("wrist")) { worldAxis = patient.forward; angle = bone.name.EndsWith(".L") ? 3 : -2; }
                else continue;
                joints.Add(new Joint { bone = bone, axis = bone.InverseTransformDirection(worldAxis).normalized, degrees = angle });
            }
        }
        public bool TryStart(EMSDemoReaction kind)
        {
            if (Active || cooldown > 0 || joints.Count == 0) return false;
            Last = kind; strength = kind == EMSDemoReaction.WoundStartle ? 1 : kind == EMSDemoReaction.LimbMovement ? .65f : .45f;
            clock = 0; cooldown = 1.8f; Count++; return true;
        }
        public void Advance(float seconds) { clock = Mathf.Min(Duration, clock + seconds); cooldown = Mathf.Max(0, cooldown - seconds); }
        // Restore our previous offsets before the manual graph samples its base clips.
        public void RemoveOverlay()
        {
            if (!applied) return;
            foreach (var joint in joints) if (joint.bone) joint.bone.localRotation = joint.baseline;
            applied = false;
        }
        public void Apply(float responsiveness)
        {
            if (!Active) return;
            float amount = Intensity * responsiveness;
            if(!handling)handling=body.GetComponent<EMSPatientHandling>();
            for (int i = 0; i < joints.Count; i++)
            {
                var joint = joints[i]; if (!joint.bone) continue;
                joint.baseline = joint.bone.localRotation; joints[i] = joint;
                if(!handling||!handling.IsPosed(joint.bone))joint.bone.localRotation = joint.baseline * Quaternion.AngleAxis(joint.degrees * amount, joint.axis);
            }
            applied = true;
        }
        // A fast onset and brief protective hold release more slowly.
        static float Envelope(float t)
        {
            if (t < .16f) return Smooth(t / .16f);
            if (t < .43f) return Mathf.Lerp(1,.86f,Smooth((t-.16f)/.27f));
            return .86f*(1-Smooth((t-.43f)/(Duration-.43f)));
        }
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t*t*t*(t*(t*6-15)+10); }
        public void Reset() { RemoveOverlay(); clock = Duration; cooldown = 0; Count = 0; }
    }
}
