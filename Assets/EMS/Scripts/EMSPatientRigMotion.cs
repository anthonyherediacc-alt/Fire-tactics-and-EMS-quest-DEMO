using System;
using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    /// <summary>Small authored animation cues, layered on the saved patient pose.
    /// These movements illustrate instructor-selected states; they do not predict physiology.</summary>
    [DisallowMultipleComponent]
    public sealed class EMSPatientRigMotion : MonoBehaviour
    {
        const string AnimatedModelName = "Patient — animated team model";
        struct Joint
        {
            public Transform transform;
            public Quaternion rest;
            public Vector3 axis;
            public float degrees, frequency;
        }

        [SerializeField] Transform rigRoot;
        Joint[] joints = Array.Empty<Joint>();
        EMSPatientPresentation presentation;
        float elapsed;
        public bool MotionPaused = true;
        public bool IsConfigured => joints.Length >= 2;
        public int AnimatedJointCount => joints.Length;
        public float ElapsedSeconds => elapsed;
        public Transform RigRoot => rigRoot;

        void Awake()
        {
            presentation = GetComponent<EMSPatientPresentation>();
            Initialize(rigRoot);
        }

        public void Initialize(Transform root = null)
        {
            if (!root) root = transform.Find(AnimatedModelName);
            Bind(root);
        }

        /// <summary>Bind once after the saved pose is applied. Rebinding restores the old pose first.</summary>
        public void Bind(Transform root)
        {
            RestorePose();
            rigRoot = root;
            elapsed = 0;
            if (!root) { joints = Array.Empty<Joint>(); return; }
            var bones = root.GetComponentsInChildren<Transform>(true);
            var found = new List<Joint>();
            // MakeHuman's local Y runs along each head/neck bone. Turning about it
            // keeps the head near the support surface instead of lifting the shoulders.
            Add(found, bones, "head", Vector3.up, 1.15f, .29f);
            Add(found, bones, "neck01", Vector3.up, .55f, .29f);
            foreach (string side in new[] { ".L", ".R" })
            {
                float mirror = side == ".L" ? 1 : -1;
                Add(found, bones, "lowerarm01" + side, Vector3.up, mirror * 1.2f, .39f);
                Add(found, bones, "wrist" + side, Vector3.right, mirror * .8f, .49f);
                // Exclude the thumb: its curl axis differs from the other fingers.
                for (int finger = 2; finger <= 5; finger++)
                    for (int segment = 1; segment <= 3; segment++)
                        Add(found, bones, "finger" + finger + "-" + segment + side,
                            Vector3.right, 3.25f, .45f + finger * .025f);
            }
            joints = found.ToArray();
        }

        static void Add(List<Joint> destination, Transform[] bones, string name,
            Vector3 axis, float degrees, float frequency)
        {
            foreach (var bone in bones)
                if (bone.name == name)
                {
                    destination.Add(new Joint { transform = bone, rest = bone.localRotation,
                        axis = axis, degrees = degrees, frequency = frequency });
                    return;
                }
        }

        void Update()
        {
            Advance(Time.deltaTime, presentation ? presentation.State : DemoPatientState.ResponsiveDistressed);
        }

        /// <summary>Scenario time only advances while unpaused. No per-frame allocations.</summary>
        public void Advance(float deltaSeconds, DemoPatientState state)
        {
            if (MotionPaused || !IsConfigured || !Finite(deltaSeconds) || deltaSeconds <= 0) return;
            elapsed += deltaSeconds;
            Sample(elapsed, state);
        }

        /// <summary>Absolute sampling always starts from the cached pose, so repeated samples cannot drift.</summary>
        public void Sample(float seconds, DemoPatientState state)
        {
            if (!Finite(seconds)) return;
            float strength = state == DemoPatientState.LessResponsive ? .12f :
                state == DemoPatientState.InstructorImprovement ? .4f : 1f;
            for (int i = 0; i < joints.Length; i++)
            {
                var joint = joints[i];
                if (!joint.transform) continue;
                float angle = Mathf.Sin(seconds * joint.frequency) * joint.degrees * strength;
                joint.transform.localRotation = joint.rest * Quaternion.AngleAxis(angle, joint.axis);
            }
        }

        public void RestorePose()
        {
            for (int i = 0; i < joints.Length; i++)
                if (joints[i].transform) joints[i].transform.localRotation = joints[i].rest;
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        void OnDisable() { RestorePose(); }
    }
}
