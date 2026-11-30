using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    public sealed class StationExterior : MonoBehaviour
    {
        Material sky, asphalt;
        Mesh panel;
        public static StationExterior Create(Transform incident)
        {
            var root=new GameObject("Station exterior");
            root.transform.SetParent(incident,false);
            var result=root.AddComponent<StationExterior>();
            result.Build();
            return result;
        }

        void Build()
        {
            var shader=Resources.Load<Shader>("StationExterior");
            sky=new Material(shader){name="Late morning desert horizon",renderQueue=(int)RenderQueue.AlphaTest+49};
            sky.EnableKeyword("STATION_SKY");
            sky.SetTexture("_Daylight",Resources.Load<Texture2D>("StationDaylight"));
            asphalt=new Material(shader){name="Weathered service asphalt"};
            asphalt.SetTexture("_Aggregate",Resources.Load<Texture2D>("StationAsphalt"));
            panel=new Mesh{name="Station surface quad"};
            panel.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            panel.triangles=new[]{0,1,2,0,2,3};panel.RecalculateBounds();
            var shell=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name="Desert horizon";
            shell.transform.SetParent(transform,false);
            shell.transform.localScale=Vector3.one*96;
            var collider=shell.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            Configure(shell.GetComponent<Renderer>(),sky);
            Ground("Service pad",new Vector3(-.35f,-.006f,.45f),new Vector3(9.2f,1,10.4f));
            Ground("Outer forecourt",new Vector3(0,-.205f,0),new Vector3(90,1,90));
        }

        void Ground(string label,Vector3 centre,Vector3 size)
        {
            var surface=new GameObject(label);
            surface.transform.SetParent(transform,false);
            surface.transform.localPosition=centre;surface.transform.localScale=size;
            surface.AddComponent<MeshFilter>().sharedMesh=panel;
            Configure(surface.AddComponent<MeshRenderer>(),asphalt);
        }

        static void Configure(Renderer renderer,Material material)
        {
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        void OnDestroy(){if(sky)Destroy(sky);if(asphalt)Destroy(asphalt);if(panel)Destroy(panel);}
    }
}
