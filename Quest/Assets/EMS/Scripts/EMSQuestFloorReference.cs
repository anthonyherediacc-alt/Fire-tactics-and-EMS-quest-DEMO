using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace EMS.Training
{
    // Uses the headset's calibrated floor reference, never a guessed camera height.
    public sealed class EMSQuestFloorReference : MonoBehaviour
    {
        XROrigin origin;
        void Awake() { origin = FindAnyObjectByType<XROrigin>(); }
        public bool Available => origin && origin.CurrentTrackingOriginMode == TrackingOriginModeFlags.Floor &&
            Vector3.Dot(origin.Origin.transform.up, Vector3.up) > .99f;

        public bool TryHit(Ray ray, out Pose pose)
        {
            pose = default;
            if (!Available) return false;
            return TryIntersect(ray, origin.Origin.transform.position, origin.Origin.transform.up, out pose);
        }

        public static bool TryIntersect(Ray ray, Vector3 floorPoint, Vector3 floorNormal, out Pose pose)
        {
            pose = default;
            if (ray.direction.sqrMagnitude < .0001f || floorNormal.sqrMagnitude < .9f) return false;
            var normal = floorNormal.normalized;
            if (Vector3.Dot(ray.direction.normalized, normal) > -.08f) return false;
            var plane = new Plane(normal, floorPoint);
            if (!plane.Raycast(ray, out float distance) || distance < .15f || distance > 6f ||
                float.IsNaN(distance) || float.IsInfinity(distance)) return false;
            pose = new Pose(ray.GetPoint(distance), Quaternion.identity);
            return true;
        }
    }
}
