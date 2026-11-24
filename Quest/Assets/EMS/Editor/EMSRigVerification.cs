using System;
using System.Collections.Generic;
using EMS.Training;
using UnityEngine;

/// <summary>Repeatable checks of the imported patient rig. Run against the live scene in Play mode.</summary>
public static class EMSRigVerification
{
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    static bool Finite(Quaternion q) => Finite(q.x) && Finite(q.y) && Finite(q.z) && Finite(q.w);

    public static string Run()
    {
        Check(Application.isPlaying, "Run patient rig verification in Play mode");
        var motion = UnityEngine.Object.FindFirstObjectByType<EMSTrainingController>().patient.GetComponent<EMSPatientRigMotion>();
        Check(motion && motion.IsConfigured && motion.RigRoot, "Animated patient rig was not configured");
        var transforms = motion.RigRoot.GetComponentsInChildren<Transform>(true);
        var rotations = new Quaternion[transforms.Length];
        var positions = new Vector3[transforms.Length];
        var scales = new Vector3[transforms.Length];
        for (int i = 0; i < transforms.Length; i++)
        { rotations[i] = transforms[i].localRotation; positions[i] = transforms[i].localPosition; scales[i] = transforms[i].localScale; }
        var rootPosition = motion.transform.position;
        var rootRotation = motion.transform.rotation;
        var rootScale = motion.transform.localScale;
        var rootParent = motion.transform.parent;
        bool paused = motion.MotionPaused;
        try
        {
            motion.MotionPaused = true;
            motion.RestorePose();
            var rest = new Quaternion[transforms.Length];
            for (int i = 0; i < transforms.Length; i++) rest[i] = transforms[i].localRotation;
            motion.Sample(4.2f, DemoPatientState.ResponsiveDistressed);
            var sample = new Quaternion[transforms.Length];
            float distressedMotion = 0;
            for (int i = 0; i < transforms.Length; i++)
            {
                sample[i] = transforms[i].localRotation;
                distressedMotion += Quaternion.Angle(rest[i], sample[i]);
            }
            Check(distressedMotion > 1, "Patient bones did not move");
            for (int sampleNumber = 0; sampleNumber < 100; sampleNumber++)
                motion.Sample(4.2f, DemoPatientState.ResponsiveDistressed);
            for (int i = 0; i < transforms.Length; i++)
                Check(Quaternion.Angle(sample[i], transforms[i].localRotation) < .05f, "Repeated sample accumulated rotation: " + transforms[i].name);

            motion.Sample(4.2f, DemoPatientState.LessResponsive);
            float quietMotion = 0;
            for (int i = 0; i < transforms.Length; i++) quietMotion += Quaternion.Angle(rest[i], transforms[i].localRotation);
            Check(quietMotion < distressedMotion * .3f, "Less-responsive cue did not reduce motion");
            motion.Sample(4.2f, DemoPatientState.InstructorImprovement);
            float improvementMotion = 0;
            for (int i = 0; i < transforms.Length; i++) improvementMotion += Quaternion.Angle(rest[i], transforms[i].localRotation);
            Check(improvementMotion > quietMotion && improvementMotion < distressedMotion, "Improvement cue is not distinct");

            for (int sampleNumber = 0; sampleNumber <= 50; sampleNumber++)
            {
                motion.Sample(sampleNumber * 3.7f, DemoPatientState.ResponsiveDistressed);
                for (int i = 0; i < transforms.Length; i++)
                {
                    var bone = transforms[i];
                    Check(Finite(bone.localRotation), "Nonfinite bone: " + bone.name);
                    Check(bone.localPosition == positions[i] && bone.localScale == scales[i], "Bone position/scale changed: " + bone.name);
                    Check(Quaternion.Angle(rest[i], bone.localRotation) <= (bone.name.StartsWith("finger") ? 16.1f : 5.6f), "Motion exceeded restrained angle: " + bone.name);
                    string name = bone.name.ToLowerInvariant();
                    if (name.Contains("pelvis") || name.Contains("thigh") || name.Contains("calf") || name.Contains("foot") || name.Contains("spine"))
                        Check(Quaternion.Angle(rest[i], bone.localRotation) < .05f, "Supporting body bone moved: " + bone.name);
                }
            }
            Check(motion.transform.position == rootPosition && Quaternion.Angle(motion.transform.rotation, rootRotation) < .05f &&
                motion.transform.localScale == rootScale && motion.transform.parent == rootParent, "Animation altered anchored patient root");
            float time = motion.ElapsedSeconds;
            motion.Advance(10, DemoPatientState.ResponsiveDistressed);
            Check(motion.ElapsedSeconds == time, "Paused animation advanced");
            motion.Sample(float.NaN, DemoPatientState.ResponsiveDistressed);
            for (int i = 0; i < transforms.Length; i++) Check(Finite(transforms[i].localRotation), "Invalid time corrupted a bone");
            motion.RestorePose();
            for (int i = 0; i < transforms.Length; i++)
                Check(Quaternion.Angle(rest[i], transforms[i].localRotation) < .05f, "Restore did not recover saved pose");

            int vertices = 0, meshes = 0;
            var weightedBones = new HashSet<Transform>();
            foreach (var skin in motion.RigRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Check(skin.sharedMesh, "Skinned renderer has no mesh: " + skin.name);
                var weights = skin.sharedMesh.boneWeights;
                var bones = skin.bones;
                Check(weights.Length == skin.sharedMesh.vertexCount && bones.Length > 0, "Missing vertex skinning: " + skin.name);
                foreach (var weight in weights)
                {
                    Check(Mathf.Abs(weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3 - 1) < .02f, "Unnormalized skin weights: " + skin.name);
                    AddWeight(bones, weight.boneIndex0, weight.weight0, weightedBones);
                    AddWeight(bones, weight.boneIndex1, weight.weight1, weightedBones);
                    AddWeight(bones, weight.boneIndex2, weight.weight2, weightedBones);
                    AddWeight(bones, weight.boneIndex3, weight.weight3, weightedBones);
                }
                vertices += weights.Length; meshes++;
            }
            Check(meshes > 0 && weightedBones.Count >= 20, "Patient mesh is not bound to a full skeleton");
            return "PASS: deterministic skeletal motion; no accumulated drift; three instructor state cues; restrained angles; unchanged pelvis/legs/spine and anchored root; pause; invalid-time guard; pose restoration; " + meshes + " skinned meshes, " + vertices + " weighted vertices, " + weightedBones.Count + " weighted bones.";
        }
        finally
        {
            for (int i = 0; i < transforms.Length; i++) if (transforms[i]) transforms[i].localRotation = rotations[i];
            motion.MotionPaused = paused;
        }
    }

    static void AddWeight(Transform[] bones, int index, float weight, HashSet<Transform> weighted)
    {
        if (weight <= 0) return;
        Check(Finite(weight) && index >= 0 && index < bones.Length && bones[index], "Invalid skin influence");
        weighted.Add(bones[index]);
    }
}


