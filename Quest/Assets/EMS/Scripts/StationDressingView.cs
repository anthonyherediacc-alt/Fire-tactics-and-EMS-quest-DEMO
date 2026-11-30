using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    // The authored shell supplies structure. Accessories share a cutout atlas and are
    // batched into one mesh per pass along the route. No dress prop creates a collider.
    public sealed class StationDressingView : MonoBehaviour
    {
        const int Kraft = 0, FluidLabel = 1, BoxLabel = 2, BoardLabel = 3, StockLabel = 4;
        const int DeliveryLabel = 5, TealCoat = 6, Paper = 7, Rub = 8, Repair = 9, Shelf = 10, Graphite = 11;
        static readonly int IncidentTime = Shader.PropertyToID("_IncidentTime");
        readonly List<Mesh> meshes = new List<Mesh>();
        Material material;
        bool hasKinetic;
        float lastTime = -1;

        public static StationDressingView Apply(Transform station, StationDressingPlan plan)
        {
            var atlas = Resources.Load<Texture2D>("StationDressingAtlas");
            var shader = Resources.Load<Shader>("StationDressing");
            if (plan==null || !atlas || !shader || !shader.isSupported) return null;
            var root = new GameObject("Station dressing");
            root.transform.SetParent(station, false);
            var view = root.AddComponent<StationDressingView>();
            view.material = new Material(shader) { name = "Station dressing shared atlas" };
            view.material.SetTexture("_Atlas", atlas);
            view.Build(plan);
            return view;
        }

        public void UpdatePresentation(bool immersive, float caseTime)
        {
            if (gameObject.activeSelf != immersive) gameObject.SetActive(immersive);
            if (!immersive || !hasKinetic || Mathf.Approximately(caseTime, lastTime)) return;
            lastTime = caseTime;
            material.SetFloat(IncidentTime, lastTime);
        }

        void Build(StationDressingPlan plan)
        {
            var builders = new Dictionary<StationDressingPass, Batch>();
            foreach (var placement in plan.Placements)
            {
                if (!builders.TryGetValue(placement.Pass, out var batch))
                    builders.Add(placement.Pass, batch = new Batch());
                batch.Position = placement.Position;
                batch.Yaw = Quaternion.Euler(0, placement.Yaw, 0);
                switch (placement.ContentId)
                {
                    case "bottled-stock": BuildBottles(batch); break;
                    case "boxed-stock": BuildBoxes(batch); break;
                    case "shift-board": BuildBoard(batch, true); break;
                    case "stock-check": BuildBoard(batch, false); break;
                    case "delivery-slips": BuildSlips(batch); break;
                    case "bollard-scuff": batch.Front(0, .075f, -.002f, .25f, .15f, Rub); break;
                    case "sill-repair": batch.Top(0, .004f, 0, .29f, .22f, Repair); break;
                    case "shelf-wear": batch.Front(0, .029f, -.002f, .45f, .058f, Shelf); break;
                    case "kinetic-notice":
                        bool flexPaper = !string.IsNullOrEmpty(placement.WindTag);
                        batch.Box(0, .195f, -.005f, .038f, .010f, .012f, Graphite, Graphite);
                        batch.Front(0, .097f, -.007f, .112f, .182f, DeliveryLabel, .9f, flexPaper);
                        hasKinetic |= flexPaper;
                        break;
                }
            }

            foreach (var pair in builders)
            {
                if (pair.Value.Count == 0) continue;
                var mesh = pair.Value.ToMesh("Station " + pair.Key + " props");
                meshes.Add(mesh);
                var group = new GameObject(mesh.name);
                group.transform.SetParent(transform, false);
                group.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = group.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
        }

        static void BuildBottles(Batch p)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -.132f + i * .087f;
                float z = i % 2 == 0 ? 0 : .027f;
                float y = i == 1 ? .012f : 0;
                p.Box(x, .068f, z, .075f, .132f, .071f, TealCoat, TealCoat, .9f - i * .028f);
                p.Box(x, .140f, z, .056f, .018f, .059f, TealCoat, TealCoat);
                p.Box(x-.013f, .159f+y*.25f, z, .029f, .023f, .034f, Graphite, Graphite);
                p.Front(x, .075f, z-.036f, .053f, .068f, FluidLabel);
            }
        }

        static void BuildBoxes(Batch p)
        {
            p.Box(-.073f, .054f, -.017f, .235f, .108f, .195f, Kraft, BoxLabel);
            p.Box(.104f, .041f, .052f, .108f, .081f, .155f, Kraft, BoxLabel, .91f);
            p.Box(-.085f, .127f, .008f, .15f, .038f, .114f, Paper, Kraft, .90f);
        }

        static void BuildBoard(Batch p, bool big)
        {
            float wide = big ? .464f : .228f;
            float height = big ? .368f : .260f;
            p.Box(0, height*.5f, -.013f, wide, height, .026f, Graphite, big ? BoardLabel : StockLabel);
            if (big) p.Box(0, .018f, -.034f, wide-.026f, .012f, .019f, Graphite, Graphite);
        }

        static void BuildSlips(Batch p)
        {
            p.Box(-.015f, .007f, .009f, .195f, .011f, .176f, Kraft, Paper, .84f);
            p.Box(.008f, .014f, -.003f, .158f, .009f, .174f, Paper, Paper);
            p.Top(.008f, .019f, -.003f, .155f, .166f, DeliveryLabel);
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }

        sealed class Batch
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Vector2> flex = new List<Vector2>();
            readonly List<int> indices = new List<int>();
            readonly List<Color> shade = new List<Color>();
            public Vector3 Position;
            public Quaternion Yaw;
            public int Count => vertices.Count;

            public Mesh ToMesh(string label)
            {
                var mesh = new Mesh { name = label };
                if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetUVs(1, flex);
                mesh.SetColors(shade);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var bounds = mesh.bounds;
                bounds.Expand(.016f);
                mesh.bounds = bounds;
                mesh.UploadMeshData(true);
                return mesh;
            }

            public void Front(float x,float y,float z,float w,float h,int tile,float tint=1,bool paperFlex=false)
            {
                Quad(new Vector3(x-w*.5f,y-h*.5f,z),new Vector3(x+w*.5f,y-h*.5f,z),
                    new Vector3(x+w*.5f,y+h*.5f,z),new Vector3(x-w*.5f,y+h*.5f,z),tile,tint,true,paperFlex);
            }

            public void Top(float x,float y,float z,float w,float d,int tile,float tint=1)
            {
                Quad(new Vector3(x-w*.5f,y,z-d*.5f),new Vector3(x+w*.5f,y,z-d*.5f),
                    new Vector3(x+w*.5f,y,z+d*.5f),new Vector3(x-w*.5f,y,z+d*.5f),tile,tint,true);
            }

            public void Box(float x,float y,float z,float w,float h,float d,int body,int front,float tint=1)
            {
                float l=x-w*.5f, r=x+w*.5f, b=y-h*.5f, t=y+h*.5f, n=z-d*.5f, f=z+d*.5f;
                var lbn=new Vector3(l,b,n); var rbn=new Vector3(r,b,n);
                var ltn=new Vector3(l,t,n); var rtn=new Vector3(r,t,n);
                var lbf=new Vector3(l,b,f); var rbf=new Vector3(r,b,f);
                var ltf=new Vector3(l,t,f); var rtf=new Vector3(r,t,f);
                Front(x,y,n,w,h,front,tint);
                Top(x,t,z,w,d,body,tint);
                Quad(lbf,rbf,rtf,ltf,body,tint*.91f,false);
                Quad(lbf,lbn,ltn,ltf,body,tint*.92f,true);
                Quad(rbn,rbf,rtf,rtn,body,tint*.95f,true);
                Quad(lbn,rbn,rbf,lbf,body,tint*.84f,false);
            }

            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tile,float tint,bool flip,bool paperFlex=false)
            {
                int start = vertices.Count;
                vertices.Add(Position + Yaw*a);
                vertices.Add(Position + Yaw*b);
                vertices.Add(Position + Yaw*c);
                vertices.Add(Position + Yaw*d);
                const float pad=.002f;
                float x=(tile%4)*.25f,y=.75f-(tile/4)*.25f;
                uv.Add(new Vector2(x+pad,y+pad));
                uv.Add(new Vector2(x+.25f-pad,y+pad));
                uv.Add(new Vector2(x+.25f-pad,y+.25f-pad));
                uv.Add(new Vector2(x+pad,y+.25f-pad));
                flex.Add(new Vector2(paperFlex?.78f:0,0));
                flex.Add(new Vector2(paperFlex?1:0,0));
                flex.Add(Vector2.zero);
                flex.Add(Vector2.zero);
                var color = new Color(tint,tint,tint);
                for(int i=0;i<4;i++) shade.Add(color);
                indices.Add(start); indices.Add(start+(flip?2:1)); indices.Add(start+(flip?1:2));
                indices.Add(start); indices.Add(start+(flip?3:2)); indices.Add(start+(flip?2:3));
            }
        }
    }
}
