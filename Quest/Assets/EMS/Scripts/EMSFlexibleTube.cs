using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    // Original bounded visual cable, informed by position-based constraint projection.
    // This models appearance, not measured material stiffness, force or acoustic contact.
    public sealed class EMSFlexibleTube : MonoBehaviour
    {
        const int Count = 28, Sides = 8;
        readonly Vector3[] points = new Vector3[Count];
        readonly Vector3[] previous = new Vector3[Count];
        readonly Vector3[] vertices = new Vector3[Count * Sides];
        readonly Vector3[] normals = new Vector3[Count * Sides];
        Mesh mesh;
        bool initialized;
        Vector3 lastA, lastB;
        float radius;
        public Transform Patient;
        // Optional visual sleeve envelope, updated by the fitted cuff after limb IK.
        // A zero radius leaves other cables unchanged.
        public Vector3 ClearanceA,ClearanceB;
        public float ClearanceRadius;
        public float ArcLength { get; private set; }
        public Vector3 Start => points[0];
        public Vector3 End => points[Count - 1];

        public static EMSFlexibleTube Create(Transform parent, Material material, float thickness)
        {
            var go = new GameObject("Flexible equipment tubing", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            var tube = go.AddComponent<EMSFlexibleTube>();
            tube.radius = thickness;
            tube.mesh = new Mesh { name = "Dynamic equipment tube" };
            tube.mesh.MarkDynamic();
            var indices = new int[(Count - 1) * Sides * 6];
            int at = 0;
            for (int i = 0; i < Count - 1; i++) for (int j = 0; j < Sides; j++)
            {
                int a = i * Sides + j, b = i * Sides + (j + 1) % Sides;
                indices[at++] = a; indices[at++] = b; indices[at++] = a + Sides;
                indices[at++] = b; indices[at++] = b + Sides; indices[at++] = a + Sides;
            }
            tube.mesh.vertices = tube.vertices;
            tube.mesh.triangles = indices;
            go.GetComponent<MeshFilter>().sharedMesh = tube.mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return tube;
        }

        public void Simulate(Vector3 a, Vector3 b, float length, Vector3 floorPoint, Vector3 floorNormal)
        {
            // Callers constrain endpoint separation; retain a defensive cap for tracking jumps.
            b = a + Vector3.ClampMagnitude(b - a, length);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30);
            if (!initialized || (a - lastA).sqrMagnitude > .1225f || (b - lastB).sqrMagnitude > .1225f)
            {
                float slack = Mathf.Sqrt(Mathf.Max(0, length * length - (a - b).sqrMagnitude)) * .4f;
                for (int i = 0; i < Count; i++)
                {
                    float t = i / (float)(Count - 1);
                    points[i] = previous[i] = Vector3.Lerp(a, b, t) - floorNormal * (Mathf.Sin(t * Mathf.PI) * slack);
                }
                initialized = true;
            }
            lastA = a; lastB = b;
            for (int i = 1; i < Count - 1; i++)
            {
                var p = points[i];
                points[i] += (p - previous[i]) * .92f - floorNormal * (4f * dt * dt);
                previous[i] = p;
            }
            float segment = length / (Count - 1);
            for (int iteration = 0; iteration < 32; iteration++)
            {
                points[0] = a; points[Count - 1] = b;
                for (int i = 0; i < Count - 2; i++)
                {
                    var delta = points[i + 2] - points[i];float distance = delta.magnitude;
                    if(distance < .00001f || distance >= segment * 1.94f) continue;
                    var correction = delta * ((distance - segment * 1.94f) / distance) * .5f;
                    if(i > 0) points[i] += correction;
                    if(i + 2 < Count - 1) points[i + 2] -= correction;
                }
                for (int i = 0; i < Count - 1; i++)
                {
                    var delta = points[i + 1] - points[i]; float distance = delta.magnitude;
                    if (distance < .00001f) continue;
                    var correction = delta * ((distance - segment) / distance);
                    if (i == 0) points[i + 1] -= correction;
                    else if (i == Count - 2) points[i] += correction;
                    else { points[i] += correction * .5f; points[i + 1] -= correction * .5f; }
                }
                for (int i = 1; i < Count - 1; i++)
                {
                    float height = Vector3.Dot(points[i] - floorPoint, floorNormal);
                    if (height < radius) points[i] += floorNormal * (radius - height);
                    if(ClearanceRadius>0)
                    {
                        var sleeveAxis=ClearanceB-ClearanceA;
                        float t=Mathf.Clamp01(Vector3.Dot(points[i]-ClearanceA,sleeveAxis)/Mathf.Max(.000001f,sleeveAxis.sqrMagnitude));
                        var center=ClearanceA+sleeveAxis*t;var delta=points[i]-center;float d=delta.magnitude;
                        float clear=ClearanceRadius+radius;
                        if(d<clear)points[i]=center+(d>.00001f?delta/d:floorNormal)*clear;
                    }
                    if(Patient)
                    {
                        // Model-specific visual torso envelope, not physical contact evidence.
                        var p = Patient.InverseTransformPoint(points[i]);var center = new Vector3(0,.12f,.39f);var extents = new Vector3(.25f,.205f,.36f);
                        var q = p-center;var normalized = new Vector3(q.x/extents.x,q.y/extents.y,q.z/extents.z);float d = normalized.magnitude;
                        if(d > .0001f && d < 1) points[i] = Patient.TransformPoint(center+q/d);
                    }
                }
            }
            points[0] = a; points[Count - 1] = b;
            ArcLength = 0;
            var axis = Vector3.right;
            for (int i = 0; i < Count; i++)
            {
                if (i > 0) ArcLength += Vector3.Distance(points[i - 1], points[i]);
                var tangent = (points[Mathf.Min(i + 1, Count - 1)] - points[Mathf.Max(0, i - 1)]).normalized;
                axis = Vector3.ProjectOnPlane(axis, tangent);
                if (axis.sqrMagnitude < .001f) axis = Vector3.Cross(tangent, Vector3.up);
                if (axis.sqrMagnitude < .001f) axis = Vector3.Cross(tangent, Vector3.forward);
                axis.Normalize(); var other = Vector3.Cross(tangent, axis).normalized;
                for (int side = 0; side < Sides; side++)
                {
                    float angle = side * Mathf.PI * 2 / Sides;
                    var normal = Mathf.Cos(angle) * axis + Mathf.Sin(angle) * other;
                    int index = i * Sides + side;
                    vertices[index] = transform.InverseTransformPoint(points[i] + normal * radius);
                    normals[index] = transform.InverseTransformDirection(normal);
                }
            }
            mesh.vertices = vertices; mesh.normals = normals; mesh.RecalculateBounds();
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}
