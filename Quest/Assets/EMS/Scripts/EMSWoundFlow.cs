using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;

namespace EMS.Training
{
    // Visual samples are in calibrated-floor space once emitted. Only the outlet follows the thigh.
    [DefaultExecutionOrder(550)]
    public sealed class EMSWoundFlow : MonoBehaviour
    {
        static readonly ProfilerMarker FluidStep=new ProfilerMarker("EMS.Patient.UpdateWoundFluid");
        const int Samples=80,Sides=7,Patches=48,Rim=16;
        const float Step=1f/90f;
        struct Sample {public Vector3 Position,Velocity;public float Radius;public uint Serial;public bool Falling;}
        struct Patch {public Vector3 Point;public float Area,Seed;}
        readonly Sample[] trail=new Sample[Samples];
        readonly Patch[] patches=new Patch[Patches];
        readonly Vector3[] jetVertices=new Vector3[Samples*Sides],jetNormals=new Vector3[Samples*Sides];
        readonly Vector3[] floorVertices=new Vector3[Patches*(2*Rim+1)];
        readonly Color32[] floorColors=new Color32[Patches*(2*Rim+1)];
        readonly int[] faces=new int[Samples*Sides*6];
        readonly float[] cosine=new float[Sides],sine=new float[Sides];
        Mesh jet,spill;Material fluid,film;Transform root,wound,patient;
        MeshRenderer jetRenderer,spillRenderer;
        EMSTrainingController owner;
        Vector3 outlet;
        float beat,carry,clock,renderFlow;
        int encounter=-1,next,count,usedPatches;
        uint serial;
        bool dirty;
        public float Flow=>renderFlow;
        public int Falling {get;private set;}
        public int Deposits=>usedPatches;
        public Vector3 Outlet=>wound.TransformPoint(outlet);
        public Vector3 FirstDeposit=>usedPatches>0?root.TransformPoint(patches[0].Point):Vector3.zero;
        public void Initialize(EMSTrainingController c)
        {
            owner=c;patient=c.patient;wound=c.wound;
            if(!wound){enabled=false;return;}
            // The assessment target is at the center of the authored wet surface; find its actual visible rim once.
            var skins=patient.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var wet=System.Array.Find(skins,r=>r.name=="Thigh pool");
            if(wet){
                var baked=new Mesh();wet.BakeMesh(baked);
                var desired=wound.position+wound.right*.012f+wound.up*.007f;float best=float.PositiveInfinity;
                foreach(var v in baked.vertices){var w=wet.transform.TransformPoint(v);var score=(w-desired).sqrMagnitude;if(score<best){best=score;outlet=wound.InverseTransformPoint(w);}}
                Destroy(baked);outlet+=Vector3.up*.002f;
            }
            root=new GameObject("Active wound and deposited blood").transform;root.SetParent(patient,false);
            fluid=new Material(Resources.Load<Material>("Materials/OccludedEquipment"));fluid.SetColor("_BaseColor",new Color(.45f,.014f,.026f));fluid.SetFloat("_Smoothness",.78f);
            film=new Material(Shader.Find("EMS/PatientBloodFilm"));film.SetFloat("_Opacity",.86f);
            jet=Surface("Pulsatile blood stream",fluid,out jetRenderer);spill=Surface("New blood on floor",film,out spillRenderer);
            for(int k=0;k<Sides;k++){float angle=k*2*Mathf.PI/Sides;cosine[k]=Mathf.Cos(angle);sine[k]=Mathf.Sin(angle);}
            jet.vertices=jetVertices;jet.normals=jetNormals;spill.vertices=floorVertices;spill.colors32=floorColors;
            var indices=new int[Patches*Rim*9];int j=0;
            for(int n=0;n<Patches;n++)for(int k=0;k<Rim;k++){
                int mid=n*(2*Rim+1),a=mid+1+k,b=mid+1+(k+1)%Rim;
                indices[j++]=mid;indices[j++]=b;indices[j++]=a;
                indices[j++]=a;indices[j++]=b;indices[j++]=a+Rim;indices[j++]=b;indices[j++]=b+Rim;indices[j++]=a+Rim;
            }
            var normals=new Vector3[floorVertices.Length];for(int i=0;i<normals.Length;i++)normals[i]=Vector3.up;
            spill.normals=normals;spill.triangles=indices;Clear();
        }
        Mesh Surface(string label,Material material,out MeshRenderer renderer)
        {
            var o=new GameObject(label);o.transform.SetParent(root,false);renderer=o.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
            var m=new Mesh{name=label};m.MarkDynamic();o.AddComponent<MeshFilter>().sharedMesh=m;return m;
        }
        void Clear()
        {
            System.Array.Clear(trail,0,trail.Length);System.Array.Clear(patches,0,patches.Length);
            System.Array.Clear(floorColors,0,floorColors.Length);
            count=next=usedPatches=Falling=0;serial=0;clock=renderFlow=carry=beat=0;dirty=false;
            jetRenderer.enabled=spillRenderer.enabled=false;
        }
        void LateUpdate()
        {
            if(encounter!=owner.Case.EncounterNumber){encounter=owner.Case.EncounterNumber;Clear();}
            bool visible=owner.Calibrated&&!owner.Placement.Editing&&owner.Case.Encounter==Encounter.AcuteTrauma;
            root.gameObject.SetActive(visible);if(!visible||!owner.Case.Running||owner.Case.Complete)return;
            // The outlet follows the thigh. Airborne samples and deposited blood keep their floor frame.
            if(owner.VictimHandoff && owner.VictimHandoff.SceneLocked)
            {
                Pose origin=owner.IncidentOrigin;
                root.SetPositionAndRotation(origin.position,origin.rotation);
            }
            else root.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            var course=owner.Case.Trauma;
            bool covered=owner.QuestTools.Physical.RestingDressing;
            float target=course.BleedingStopped||owner.Case.BleedingControlled?0:course.Pressure?.15f:covered?.32f:1;
            carry+=Mathf.Min(.1f,Time.deltaTime);
            if(carry<Step)return;
            using var sample=FluidStep.Auto();
            while(carry>=Step){carry-=Step;Tick(target,covered);}
            if(target>0 || Falling>0)DrawStream();
            if(dirty)DrawFloor();
        }
        void Tick(float target,bool covered)
        {
            clock+=Step;beat=Mathf.Repeat(beat+Step*Mathf.Clamp(owner.Case.Pulse,30,200)/60f,1);
            renderFlow=Mathf.MoveTowards(renderFlow,target,Step*(target<renderFlow?4.5f:2.7f));
            for(int i=0;i<count;i++){
                int k=(next-1-i+Samples)%Samples;var d=trail[k];if(!d.Falling)continue;
                Vector3 before=d.Position;d.Velocity+=Vector3.down*(9.81f*Step);d.Position+=d.Velocity*Step;
                if(d.Position.y<=.003f){
                    float hit=Mathf.InverseLerp(before.y,d.Position.y,.003f);
                    d.Position=Vector3.Lerp(before,d.Position,hit);d.Position.y=.003f;
                    Deposit(d.Position,d.Radius);d.Falling=false;
                }
                trail[k]=d;
            }
            if(renderFlow<.025f||target==0)return;
            Vector3 origin=root.InverseTransformPoint(Outlet);
            Vector3 outward=root.InverseTransformDirection(wound.right),normal=root.InverseTransformDirection(wound.up),along=root.InverseTransformDirection(wound.forward);
            float pulse=beat<.34f?Mathf.Pow(Mathf.Sin(Mathf.PI*beat/.34f),.72f):0;
            float power=covered?0:pulse*renderFlow;
            // Slow leakage rolls over the downslope edge. A pulse carries the stream out and then down.
            if(covered)origin+=outward*.045f-normal*.005f;
            float wobble=.08f*Mathf.Sin(clock*10.7f)+.035f*Mathf.Sin(clock*23.1f);
            Vector3 velocity=outward*(.23f+1.46f*power)+normal*(.055f+1.17f*power)+along*(wobble+.085f*power)-Vector3.up*(.08f*(1-power));
            var s=new Sample{Position=origin,Velocity=velocity,Radius=(.0028f+.0038f*pulse)*Mathf.Sqrt(renderFlow),Falling=true,Serial=++serial};
            trail[next]=s;next=(next+1)%Samples;count=Mathf.Min(Samples,count+1);
        }
        void DrawStream()
        {
            int length=0;Falling=0;
            for(int offset=0;offset<count;offset++){
                int k=(next-1-offset+Samples)%Samples;var s=trail[k];if(!s.Falling)continue;Falling++;
                int prev=(k+Samples-1)%Samples;var older=trail[prev];
                var tangent=s.Velocity.normalized;
                if(older.Falling&&older.Serial+1==s.Serial&&(s.Position-older.Position).sqrMagnitude>.000001f)tangent=(s.Position-older.Position).normalized;
                var side=Vector3.Cross(tangent,Vector3.forward).normalized;if(side.sqrMagnitude<.01f)side=Vector3.right;
                var up=Vector3.Cross(tangent,side).normalized;
                for(int j=0;j<Sides;j++){
                    int id=k*Sides+j;var n=cosine[j]*side+sine[j]*up;
                    jetNormals[id]=n;jetVertices[id]=s.Position+n*s.Radius;
                }
                if(!older.Falling||older.Serial+1!=s.Serial||(older.Position-s.Position).sqrMagnitude>.055f*.055f)continue;
                for(int j=0;j<Sides;j++){int a=k*Sides+j,b=k*Sides+(j+1)%Sides,c=prev*Sides+j,d=prev*Sides+(j+1)%Sides;
                    faces[length++]=a;faces[length++]=c;faces[length++]=b;faces[length++]=b;faces[length++]=c;faces[length++]=d;
                }
            }
            jetRenderer.enabled=length>0;if(length==0)return;
            jet.vertices=jetVertices;jet.normals=jetNormals;jet.SetTriangles(faces,0,length,0,false);jet.RecalculateBounds();
        }
        void Deposit(Vector3 pos,float width)
        {
            int idx=-1,best=0;float nearest=float.PositiveInfinity;
            for(int i=0;i<usedPatches;i++){float d=(patches[i].Point-pos).sqrMagnitude;if(d<nearest){best=i;nearest=d;}}
            if(usedPatches>0&&nearest<.038f*.038f)idx=best;
            else if(usedPatches<Patches){idx=usedPatches++;patches[idx]=new Patch{Point=pos,Seed=idx*2.39f+.84f};}
            if(idx<0)return;
            var s=patches[idx];float area=Mathf.Min(.008f,s.Area+width*.0017f);if(area==s.Area)return;
            s.Area=area;patches[idx]=s;dirty=true;
        }
        void DrawFloor()
        {
            dirty=false;spillRenderer.enabled=usedPatches>0;
            for(int n=0;n<usedPatches;n++){
                int mid=n*(2*Rim+1);var s=patches[n];var at=s.Point;at.y=.0025f+n*.000015f;
                floorVertices[mid]=at;floorColors[mid]=new Color32(255,255,255,223);
                float r=Mathf.Sqrt(s.Area)+.003f;
                for(int j=0;j<Rim;j++){float angle=2*Mathf.PI*j/Rim;
                    float ripple=1+.16f*Mathf.Sin(3*angle+s.Seed)+.11f*Mathf.Sin(5*angle-s.Seed);
                    var rim=new Vector3(Mathf.Cos(angle)*1.18f,0,Mathf.Sin(angle)*.85f)*(r*ripple);int inner=mid+1+j,outer=inner+Rim;
                    floorVertices[inner]=at+rim*.73f;floorVertices[outer]=at+rim;
                    floorColors[inner]=new Color32(255,255,255,174);floorColors[outer]=new Color32(255,255,255,0);
                }
            }
            spill.vertices=floorVertices;spill.colors32=floorColors;spill.RecalculateBounds();
        }
        void OnDestroy(){if(root)Destroy(root.gameObject);if(jet)Destroy(jet);if(spill)Destroy(spill);if(film)Destroy(film);if(fluid)Destroy(fluid);}
    }
}
