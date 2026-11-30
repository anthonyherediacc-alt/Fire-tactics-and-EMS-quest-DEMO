using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    // The team's station moves between authored route stops. Surface detail stays in station space.
    public sealed class StationArtDirection : MonoBehaviour
    {
        static readonly int WorldToStation = Shader.PropertyToID("_WorldToStation");
        static readonly int Grain = Shader.PropertyToID("_Grain");
        static readonly int Identity = Shader.PropertyToID("_Identity");
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int AtlasRect = Shader.PropertyToID("_LabelRect");
        static readonly int Finish = Shader.PropertyToID("_Finish");
        readonly List<Material> materials = new List<Material>();
        readonly List<Material> surfaces = new List<Material>();
        Shader shader;
        Texture2D grain, identity;
        Mesh signs, stockMesh;
        Matrix4x4 lastMatrix;

        public static StationArtDirection Apply(Transform station)
        {
            var shader = Resources.Load<Shader>("StationSurface");
            var identity = Resources.Load<Texture2D>("StationIdentity");
            var grain = Resources.Load<Texture2D>("StationAsphalt");
            if (!shader || !shader.isSupported || !identity || !grain) return null;

            var direction = station.gameObject.AddComponent<StationArtDirection>();
            direction.shader = shader;
            direction.identity = identity;
            direction.grain = grain;
            direction.Build();
            return direction;
        }

        void Build()
        {
            var road=Surface("Stone aggregate asphalt",new Color32(98,98,92,255),1);
            var concrete=Surface("Weathered curb concrete",new Color32(152,148,137,255),1);
            var tile=Surface("Shop porcelain tile",new Color32(188,179,158,255),2);
            var charcoal=Surface("Slate powder coat",new Color32(81,101,111,255));
            var chalk=Surface("Warm mineral paint",new Color32(195,185,166,255));
            var steel=Surface("Matte stone cladding",new Color32(145,153,151,255));
            var safety=Surface("Ochre impact rail",new Color32(180,126,57,255));
            var rubber=Surface("Graphite rubber",new Color32(54,62,63,255));
            var fixture=Surface("White fixture diffuser",new Color32(224,226,215,255),4);

            var replacement=new Dictionary<string,Material>{
                {"asphalt",road},{"concrete",concrete},{"floor",tile},
                {"gray walls",steel},{"walls",charcoal},{"Material.001",chalk},
                {"Material.002",charcoal},{"Material.004",steel},{"Material.011",steel},
                {"obudowa",chalk},{"obudowa.001",steel},{"obudowa.002",steel},
                {"obudowa.003",steel},{"obudowa.005",steel},
                {"czarny mat",rubber},{"Material.010",rubber},{"Material.022",rubber},
                {"glowin",fixture},{"glowin.001",fixture},{"glowin.002",fixture},
                {"glowin.003",fixture},{"glowin.005",fixture},
                {"barierki",charcoal},
                {"Material.035",Surface("Olive bin powder coat",new Color32(112,128,103,255))},
                {"Material.033",Surface("Blue bin powder coat",new Color32(91,114,129,255))},
                {"Material.034",Surface("Olive-gray powder coat",new Color32(119,116,89,255))},
                {"95fuel",Label("87 Regular",0,0,256)},
                {"95+fuel",Label("89 Plus",256,0,256)},
                {"LPG",Label("91 Premium",512,0,256)},
                {"disel",Label("Diesel",768,0,256)},
                {"milesad",Label("Payment kiosk",0,128,1024)}
            };
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots=renderer.sharedMaterials;
                bool changed=false;
                bool frontGrading=renderer.name is "Cube.003" or "Cube.031" or "Cube.033" or "Cube.035";
                for(int index=0;index<slots.Length;index++)
                {
                    Material original=slots[index];
                    if (!original || !replacement.TryGetValue(original.name,out var styled)) continue;
                    // The small hose buttons reuse these names with a different UV cut.
                    if ((original.name is "95fuel" or "95+fuel" or "disel" or "LPG") && !frontGrading) continue;
                    if (original.name=="barierki" && (renderer.name is "Cube.010" or "Cube.012" or "Cube.027"))
                        styled=safety;
                    slots[index]=styled;
                    changed=true;
                }
                if(changed)renderer.sharedMaterials=slots;
            }
            BuildForecourt();
            BuildShelves();
            BuildWayfinding();
            SyncStationSpace();
        }

        Material Create(string label)
        {
            var material=new Material(shader){name=label};
            materials.Add(material);
            return material;
        }

        Material Surface(string label,Color32 pigment,int finish=0)
        {
            var material=Create(label);
            material.SetTexture(Grain,grain);
            material.SetVector(Tint,((Color)pigment).linear);
            material.SetFloat(Finish,finish);
            material.SetFloat("_Cull",(float)CullMode.Off);
            surfaces.Add(material);
            return material;
        }

        Material Label(string label,int x,int y,int width)
        {
            var material=Create(label);
            material.EnableKeyword("STATION_IDENTITY");
            material.SetTexture(Identity,identity);
            material.SetVector(AtlasRect,new Vector4((x+2)/1024f,1-(y+126)/512f,(width-4)/1024f,124/512f));
            return material;
        }

        void BuildShelves()
        {
            var atlas=Resources.Load<Texture2D>("StationStock");
            if(!atlas)return;
            var legacy=new List<MeshRenderer>();
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>(true))
                if(renderer.name is "Cube.006" or "Cube.038")legacy.Add(renderer);
            if(legacy.Count==0)return;
            stockMesh=StationStoreRacks.Build();
            var material=Label("Grocer shelves and packaged stock",0,0,1024);
            material.SetTexture(Identity,atlas);
            material.SetVector(AtlasRect,new Vector4(0,0,1,1));
            material.SetFloat(Finish,6);
            surfaces.Add(material);
            foreach(var source in legacy)
            {
                var section=new GameObject("Market shelving");
                section.transform.SetParent(source.transform,false);
                section.AddComponent<MeshFilter>().sharedMesh=stockMesh;
                var renderer=section.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                source.enabled=false;
            }
        }

        void BuildForecourt()
        {
            var asset=Resources.Load<GameObject>("StationForecourtProduction");
            if(!asset)return;
            var original=GetComponentsInChildren<MeshRenderer>(true);
            var kit=Instantiate(asset,transform,false);
            kit.name="Station forecourt production";
            var dispensers=kit.GetComponentsInChildren<Transform>(true)
                .Where(node=>node.name is "Dispenser 1" or "Dispenser 2" or "Dispenser 3" or "Dispenser 4")
                .ToArray();
            if(dispensers.Length!=4)
            {
                Destroy(kit);
                return;
            }
            foreach(var dispenser in dispensers)
            {
                var tiers=dispenser.GetComponentsInChildren<Renderer>(true);
                var level0=tiers.Where(r=>r.name.EndsWith("LOD 0")).ToArray();
                var level1=tiers.Where(r=>r.name.EndsWith("LOD 1")).ToArray();
                var level2=tiers.Where(r=>r.name.EndsWith("LOD 2")).ToArray();
                if(level0.Length==0||level1.Length==0||level2.Length==0)
                {
                    Destroy(kit);
                    return;
                }
                var lod=dispenser.gameObject.AddComponent<LODGroup>();
                lod.fadeMode=LODFadeMode.None;
                lod.SetLODs(new[]{new LOD(.23f,level0),new LOD(.095f,level1),new LOD(.024f,level2)});
                lod.RecalculateBounds();
            }
            foreach(var renderer in kit.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            foreach(var renderer in original)
            {
                if(renderer.name is not ("Cube.003" or "Cube.031" or "Cube.033" or "Cube.035" or "Plane.003" or "Plane.004"))continue;
                foreach(var child in renderer.GetComponentsInChildren<Renderer>(true))child.enabled=false;
            }
        }

        void BuildWayfinding()
        {
            // Physical signs use one quad pair, one atlas and one opaque pass for both locations.
            var carrier=new GameObject("Station market and delivery signs");
            carrier.transform.SetParent(transform,false);
            var vertices=new Vector3[8];
            var uv=new Vector2[8];

            void Plate(int start,Vector3 centre,Vector3 right,float width,int row)
            {
                Vector3 horizontal=right*(width/2), vertical=Vector3.up*(width/16);
                vertices[start]=centre-horizontal-vertical;
                vertices[start+1]=centre-horizontal+vertical;
                vertices[start+2]=centre+horizontal+vertical;
                vertices[start+3]=centre+horizontal-vertical;
                float bottom=1-(row+126)/512f,top=1-(row+2)/512f;
                uv[start]=new Vector2(.002f,bottom);
                uv[start+1]=new Vector2(.002f,top);
                uv[start+2]=new Vector2(.998f,top);
                uv[start+3]=new Vector2(.998f,bottom);
            }

            Plate(0,new Vector3(4.005f,3.28f,0),Vector3.back,4.8f,256);
            Plate(4,new Vector3(7.32f,2.84f,8.20f),Vector3.left,3.45f,384);
            signs=new Mesh{name="Station wayfinding signs",vertices=vertices,uv=uv};
            signs.triangles=new[]{0,1,2,0,2,3,4,5,6,4,6,7};
            signs.RecalculateNormals();
            signs.RecalculateBounds();
            carrier.AddComponent<MeshFilter>().sharedMesh=signs;
            var renderer=carrier.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Label("Station sign atlas",0,0,1024);
            renderer.sharedMaterial.SetVector(AtlasRect,new Vector4(0,0,1,1));
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        public void SyncStationSpace()
        {
            var matrix=transform.worldToLocalMatrix;
            if (matrix==lastMatrix) return;
            lastMatrix=matrix;
            foreach (var surface in surfaces) surface.SetMatrix(WorldToStation,matrix);
        }

        void OnDestroy()
        {
            foreach (var material in materials) Destroy(material);
            if(signs) Destroy(signs);
            if(stockMesh) Destroy(stockMesh);
        }
    }
}


