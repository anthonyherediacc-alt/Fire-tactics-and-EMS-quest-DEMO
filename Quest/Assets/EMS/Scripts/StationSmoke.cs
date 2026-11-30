using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    // Nine puffs share one bounded mesh and one texture. The shader advances them on case time.
    sealed class StationSmoke
    {
        const int PuffsPerZone = 3;
        static readonly int ClockProperty = Shader.PropertyToID("_Clock");
        static readonly int HeatProperty = Shader.PropertyToID("_ZoneHeat");
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer renderer;
        float previousClock = -1;
        Vector3 previousHeat = Vector3.one * -1;

        public StationSmoke(Transform parent, Vector3[] sources)
        {
            var root = new GameObject("Station fire smoke");
            root.transform.SetParent(parent, false);
            material = new Material(Resources.Load<Shader>("StationSmoke")) { name = "Station fire smoke" };
            material.SetTexture("_SmokeAtlas", Resources.Load<Texture2D>("StationSmokeAtlas"));
            mesh = BuildMesh(sources);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
        }

        public void Refresh(bool enabled, float clock, Vector3 heat)
        {
            renderer.enabled = enabled && (heat.x > 0 || heat.y > 0 || heat.z > 0);
            if (!renderer.enabled) return;
            if (clock != previousClock)
            {
                material.SetFloat(ClockProperty, clock);
                previousClock = clock;
            }
            if (heat != previousHeat)
            {
                material.SetVector(HeatProperty, new Vector4(heat.x, heat.y, heat.z, 0));
                previousHeat = heat;
            }
        }

        static Mesh BuildMesh(Vector3[] sources)
        {
            int count = sources.Length * PuffsPerZone;
            var vertices = new Vector3[count * 4];
            var corners = new Vector2[count * 4];
            var seeds = new Vector2[count * 4];
            var triangles = new int[count * 6];
            var bounds = new Bounds(sources[0], Vector3.zero);
            for (int zone = 0; zone < sources.Length; zone++)
            {
                bounds.Encapsulate(sources[zone]);
                for (int puff = 0; puff < PuffsPerZone; puff++)
                {
                    int card = zone * PuffsPerZone + puff;
                    int vertex = card * 4;
                    for (int i = 0; i < 4; i++)
                    {
                        vertices[vertex + i] = sources[zone];
                        seeds[vertex + i] = new Vector2(zone, puff);
                    }
                    corners[vertex] = Vector2.zero;
                    corners[vertex + 1] = Vector2.right;
                    corners[vertex + 2] = Vector2.up;
                    corners[vertex + 3] = Vector2.one;
                    int index = card * 6;
                    triangles[index] = vertex;
                    triangles[index + 1] = vertex + 2;
                    triangles[index + 2] = vertex + 1;
                    triangles[index + 3] = vertex + 1;
                    triangles[index + 4] = vertex + 2;
                    triangles[index + 5] = vertex + 3;
                }
            }
            bounds.Encapsulate(bounds.max + new Vector3(1.2f, 2.9f, 1.2f));
            bounds.Encapsulate(bounds.min - new Vector3(.75f, 0, .75f));
            var smokeMesh = new Mesh
            {
                name = "Station smoke cards",
                vertices = vertices,
                uv = corners,
                uv2 = seeds,
                triangles = triangles,
                bounds = bounds
            };
            smokeMesh.UploadMeshData(true);
            return smokeMesh;
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
