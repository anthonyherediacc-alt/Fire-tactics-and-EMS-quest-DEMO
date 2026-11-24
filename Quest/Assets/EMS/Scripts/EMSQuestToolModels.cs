using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    // Original simplified equipment geometry informed by the reference notes.
    // Dimensions are prototype choices, not validated equipment specifications.
    public sealed class EMSQuestToolMeshOwner : MonoBehaviour
    {
        public readonly List<Mesh> Meshes=new List<Mesh>();
        void OnDestroy(){foreach(var mesh in Meshes)if(mesh)Destroy(mesh);}
    }
    public static class EMSQuestToolModels
    {
        static Mesh RoundedShell(Vector3 size)
        {
            var half=size*.5f;float radius=Mathf.Min(size.x,size.y,size.z)*.23f;var inner=half-Vector3.one*radius;
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var indices=new List<int>();
            void Face(Vector3 normal,Vector3 u,Vector3 v)
            {
                float h=Mathf.Abs(Vector3.Dot(half,normal)),a=Mathf.Abs(Vector3.Dot(half,u)),b=Mathf.Abs(Vector3.Dot(half,v));
                var xs=new[]{-a,-a+radius,a-radius,a};var ys=new[]{-b,-b+radius,b-radius,b};int start=vertices.Count;
                for(int y=0;y<4;y++)for(int x=0;x<4;x++)
                {
                    var p=normal*h+u*xs[x]+v*ys[y];var q=new Vector3(Mathf.Clamp(p.x,-inner.x,inner.x),Mathf.Clamp(p.y,-inner.y,inner.y),Mathf.Clamp(p.z,-inner.z,inner.z));
                    var n=(p-q).normalized;vertices.Add(q+n*radius);normals.Add(n);
                }
                for(int y=0;y<3;y++)for(int x=0;x<3;x++){int i=start+y*4+x;indices.Add(i);indices.Add(i+1);indices.Add(i+4);indices.Add(i+1);indices.Add(i+5);indices.Add(i+4);}
            }
            Face(Vector3.forward,Vector3.right,Vector3.up);Face(Vector3.back,Vector3.left,Vector3.up);Face(Vector3.right,Vector3.back,Vector3.up);
            Face(Vector3.left,Vector3.forward,Vector3.up);Face(Vector3.up,Vector3.right,Vector3.back);Face(Vector3.down,Vector3.right,Vector3.forward);
            var mesh=new Mesh{name="Rounded equipment shell"};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();return mesh;
        }
        public static GameObject Create(EMSAssessmentTool tool,List<Material> ownedMaterials)
        {
            string authoredName=tool==EMSAssessmentTool.PulseOximeter?"BlenderPulseOximeter":tool==EMSAssessmentTool.Penlight?"BlenderPenlight":null;
            var authored=authoredName==null?null:Resources.Load<GameObject>("Equipment/"+authoredName);
            if(authored){var model=Object.Instantiate(authored);model.name=tool+" virtual equipment";return model;}
            var root=new GameObject(tool+" virtual equipment");
            var resources=root.AddComponent<EMSQuestToolMeshOwner>();
            Material Material(string name,Color color,float metal=0,float smooth=.35f)
            {
                var template=Resources.Load<Material>("Materials/OccludedEquipment");
                var m=template?new Material(template):new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.name=name;m.color=color;m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);ownedMaterials.Add(m);return m;
            }
            var dark=Material("Medical rubber",new Color32(26,37,45,255));
            var white=Material("Equipment shell",new Color32(228,234,231,255));
            var metal=Material("Brushed metal",new Color32(155,173,178,255),.8f,.55f);
            var blue=Material("Equipment blue",new Color32(30,98,140,255));
            var glass=Material("Display glass",new Color32(9,26,30,255),.1f,.6f);
            Transform Part(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material,Quaternion? rotation=null)
            {
                var part=GameObject.CreatePrimitive(type);part.name=name;part.transform.SetParent(root.transform,false);
                part.transform.localPosition=position;part.transform.localScale=scale;part.transform.localRotation=rotation??Quaternion.identity;
                var collider=part.GetComponent<Collider>();collider.enabled=false;Object.Destroy(collider);
                if(name=="Lower finger clip"||name=="Upper finger clip"||name=="Automatic BP monitor")
                {var mesh=RoundedShell(scale);resources.Meshes.Add(mesh);part.GetComponent<MeshFilter>().sharedMesh=mesh;part.transform.localScale=Vector3.one;}
                part.GetComponent<Renderer>().sharedMaterial=material;return part.transform;
            }
            Transform Tube(string name,Vector3[] points,float radius,Material material)
            {
                const int sides=8;var vertices=new Vector3[points.Length*sides];var triangles=new int[(points.Length-1)*sides*6];
                int at=0;
                for(int i=0;i<points.Length;i++)
                {
                    var tangent=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;
                    var axis=Vector3.Cross(tangent,Vector3.forward);if(axis.sqrMagnitude<.01f)axis=Vector3.Cross(tangent,Vector3.up);axis.Normalize();var other=Vector3.Cross(tangent,axis).normalized;
                    for(int s=0;s<sides;s++)
                    {
                        float angle=s*Mathf.PI*2/sides;vertices[i*sides+s]=points[i]+radius*(Mathf.Cos(angle)*axis+Mathf.Sin(angle)*other);
                        if(i==points.Length-1)continue;
                        int a=i*sides+s,b=i*sides+(s+1)%sides,c=a+sides,d=b+sides;
                        triangles[at++]=a;triangles[at++]=b;triangles[at++]=c;triangles[at++]=b;triangles[at++]=d;triangles[at++]=c;
                    }
                }
                var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();resources.Meshes.Add(mesh);
                var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root.transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;
                return go.transform;
            }
            void Display(Vector3 position,Vector3 scale){Part("Screen",PrimitiveType.Cube,position,scale,glass);}
            if(tool==EMSAssessmentTool.Stethoscope)
            {
                Part("Chestpiece rim",PrimitiveType.Cylinder,new Vector3(0,.004f,0),new Vector3(.048f,.004f,.048f),metal);
                Part("Diaphragm",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.040f,.002f,.040f),dark);
                var tether=root.AddComponent<EMSStethoscopeTether>();tether.Tube=EMSFlexibleTube.Create(root.transform,dark,.0045f);
                tether.Earpiece=new GameObject("Wearable binaural assembly").transform;tether.Earpiece.SetParent(root.transform,false);
                foreach(float side in new[]{-1f,1f})
                {
                    Tube("Binaural tube",new[]{Vector3.zero,new Vector3(side*.035f,.06f,-.01f),new Vector3(side*.080f,.15f,-.10f),new Vector3(side*.073f,.18f,-.12f)},.003f,metal).SetParent(tether.Earpiece,false);
                    Part("Soft ear tip",PrimitiveType.Sphere,new Vector3(side*.073f,.18f,-.12f),new Vector3(.012f,.018f,.012f),dark).SetParent(tether.Earpiece,false);
                }
            }
            else if(tool==EMSAssessmentTool.PulseOximeter)
            {
                Part("Lower finger clip",PrimitiveType.Cube,new Vector3(0,-.018f,0),new Vector3(.036f,.010f,.060f),white);
                Part("Upper finger clip",PrimitiveType.Cube,new Vector3(0,.019f,0),new Vector3(.038f,.018f,.060f),blue);
                Part("Soft finger bed",PrimitiveType.Cube,new Vector3(0,-.011f,0),new Vector3(.026f,.004f,.045f),dark);
                Part("Clip hinge",PrimitiveType.Cylinder,new Vector3(0,0,-.026f),new Vector3(.014f,.019f,.014f),metal,Quaternion.Euler(0,0,90));
                Display(new Vector3(0,.029f,.004f),new Vector3(.028f,.002f,.032f));
                EMSInstrumentDisplay.Create(root.transform,new Vector3(0,.0306f,.004f),Quaternion.Euler(90,0,0),new Vector2(270,310));
                Part("Power button",PrimitiveType.Sphere,new Vector3(0,.029f,-.019f),new Vector3(.007f,.003f,.007f),white);
            }
            else if(tool==EMSAssessmentTool.BloodPressureCuff)
            {
                // Parallel loops plus longitudinal fabric form a hollow band around the upper arm.
                const int segments=40;float radius=.052f;
                // Separate inside/outside vertices: shared opposing triangles cancel normals,
                // producing a white surface instead of shaded blue fabric.
                int stride=(segments+1)*2;var vertices=new Vector3[stride*2];var normals=new Vector3[vertices.Length];var uv=new Vector2[vertices.Length];var triangles=new int[segments*12];
                for(int side=0;side<2;side++)for(int i=0;i<=segments;i++)
                {
                    float a=i*Mathf.PI*2/segments;var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));int v=side*stride+i*2;
                    vertices[v]=radial*(radius-side*.001f)-Vector3.up*.047f;vertices[v+1]=vertices[v]+Vector3.up*.094f;
                    normals[v]=normals[v+1]=radial*(side==0?1:-1);uv[v]=new Vector2(i/(float)segments,0);uv[v+1]=new Vector2(i/(float)segments,1);
                }
                int at=0;for(int side=0;side<2;side++)for(int i=0;i<segments;i++){int a=side*stride+i*2;int[] q=side==0?new[]{a,a+2,a+1,a+1,a+2,a+3}:new[]{a,a+1,a+2,a+1,a+3,a+2};foreach(int v in q)triangles[at++]=v;}
                var mesh=new Mesh{name="Fabric cuff"};mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateBounds();resources.Meshes.Add(mesh);
                var band=new GameObject("Upper-arm fabric cuff",typeof(MeshFilter),typeof(MeshRenderer));band.transform.SetParent(root.transform,false);band.GetComponent<MeshFilter>().sharedMesh=mesh;band.GetComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("Equipment/WovenCuff")??blue;
                var fit=root.AddComponent<EMSCuffFit>();fit.Band=band.GetComponent<MeshFilter>();
                fit.Tab=Part("Cuff fastening tab",PrimitiveType.Cube,new Vector3(0,0,.056f),new Vector3(.052f,.075f,.006f),dark);
                fit.Hose=EMSFlexibleTube.Create(root.transform,dark,.004f);
                fit.Monitor=new GameObject("Patient-side BP monitor").transform;fit.Monitor.SetParent(root.transform,false);
                Part("Automatic BP monitor",PrimitiveType.Cube,Vector3.zero,new Vector3(.10f,.08f,.04f),white).SetParent(fit.Monitor,false);
                Part("Screen",PrimitiveType.Cube,new Vector3(0,.01f,.022f),new Vector3(.073f,.043f,.003f),glass).SetParent(fit.Monitor,false);
                EMSInstrumentDisplay.Create(fit.Monitor,new Vector3(0,.01f,.024f),Quaternion.Euler(0,180,0),new Vector2(710,410));
                Part("Start button",PrimitiveType.Sphere,new Vector3(0,-.027f,.024f),new Vector3(.017f,.017f,.005f),blue).SetParent(fit.Monitor,false);
                var monitor=Resources.Load<GameObject>("Equipment/BlenderBPMonitor");
                if(monitor){foreach(Transform child in fit.Monitor){child.gameObject.SetActive(false);Object.Destroy(child.gameObject);}fit.MonitorConnection=Object.Instantiate(monitor,fit.Monitor,false).transform.Find("Hose connection");}
            }
            else if(tool==EMSAssessmentTool.Penlight)
            {
                var along=Quaternion.Euler(90,0,0);
                Part("Penlight body",PrimitiveType.Cylinder,new Vector3(0,0,-.055f),new Vector3(.014f,.058f,.014f),white,along);
                Part("Lens rim",PrimitiveType.Cylinder,new Vector3(0,0,.008f),new Vector3(.019f,.009f,.019f),metal,along);
                Part("Lens",PrimitiveType.Cylinder,new Vector3(0,0,.018f),new Vector3(.013f,.002f,.013f),glass,along);
                Part("Pocket clip",PrimitiveType.Cube,new Vector3(.009f,0,-.07f),new Vector3(.003f,.008f,.050f),metal);
                var light=new GameObject("Penlight beam",typeof(Light));light.transform.SetParent(root.transform,false);light.transform.localPosition=new Vector3(0,0,.022f);
                // Visual exposure tuned on the close target; not a calibrated clinical light.
                var spot=light.GetComponent<Light>();spot.type=LightType.Spot;spot.range=.6f;spot.spotAngle=26;spot.innerSpotAngle=16;spot.intensity=.08f;spot.color=new Color(1,.94f,.80f);spot.shadows=LightShadows.None;
            }
            if(tool==EMSAssessmentTool.Stethoscope)
            {
                // Original reference-modeled Blender parts; credited CC0 meshes remain a fallback.
                // Keep the dynamic tube and head-bound placement in both cases.
                var chest=Resources.Load<GameObject>("Equipment/BlenderStethoscopeChestpiece");
                var ears=Resources.Load<GameObject>("Equipment/BlenderStethoscopeHeadset");
                bool referenceModel=chest&&ears;
                if(!referenceModel){chest=Resources.Load<GameObject>("Equipment/StethoscopeChestpiece");ears=Resources.Load<GameObject>("Equipment/StethoscopeHeadset");}
                if(chest&&ears)
                {
                    foreach(var name in new[]{"Chestpiece rim","Diaphragm"}){var old=root.transform.Find(name);if(old){old.gameObject.SetActive(false);Object.Destroy(old.gameObject);}}
                    Object.Instantiate(chest,root.transform,false);
                    var tether=root.GetComponent<EMSStethoscopeTether>();
                    foreach(Transform child in tether.Earpiece){child.gameObject.SetActive(false);Object.Destroy(child.gameObject);}
                    Object.Instantiate(ears,tether.Earpiece,false);
                    if(referenceModel)
                    {
                        tether.ConnectionPoint=new GameObject("Tube connection").transform;
                        tether.ConnectionPoint.SetParent(root.transform,false);tether.ConnectionPoint.localPosition=new Vector3(0,0,.0578f);
                    }
                }
            }
            foreach(var renderer in root.GetComponentsInChildren<Renderer>()){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
            return root;
        }
    }
}
