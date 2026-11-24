using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    // A hand ventilator with a continuously deforming bulb. Mask pose drives only an authored visual response.
    public sealed class EMSBagMask : MonoBehaviour
    {
        public Transform Bulb {get;private set;}
        public float Compression {get;private set;}
        public float Rise {get;private set;}
        public float Contact {get;private set;}
        public int WithRise {get;private set;}
        public int WithoutRise {get;private set;}
        CapsuleCollider bulbCollider;
        EMSPhysicalTool tool;
        EMSChestExcursion chest;
        Mesh bagMesh;
        Vector3[] rest, deformed;
        float[] softness;
        int encounter=-1;
        bool stroke,armed;
        float peak,delivered,peakDelivered;

        public static GameObject Create(Material rubber,Material valve,Material inlet)
        {
            var go=new GameObject("Bag-valve mask");
            var template=Resources.Load<GameObject>("Equipment/BlenderOxygenMask");
            foreach(string name in new[]{"Transparent facial shell","Soft contoured face seal"}){
                var part=template.transform.Find(name);
                var clone=Instantiate(part,go.transform,false);clone.name=name;
            }
            var bag=go.AddComponent<EMSBagMask>();
            bag.Bulb=new GameObject("Self-inflating bag").transform;bag.Bulb.SetParent(go.transform,false);
            bag.Bulb.localPosition=new Vector3(.154f,.068f,0);
            var filter=bag.Bulb.gameObject.AddComponent<MeshFilter>();
            bag.Bulb.gameObject.AddComponent<MeshRenderer>().sharedMaterial=rubber;
            bag.BuildBulb();filter.sharedMesh=bag.bagMesh;
            bag.bulbCollider=bag.Bulb.gameObject.AddComponent<CapsuleCollider>();
            bag.bulbCollider.direction=0;bag.bulbCollider.radius=.054f;bag.bulbCollider.height=.218f;
            Coupling(go.transform,"Patient valve",new Vector3(0,.048f,0),.042f,.042f,valve,false);
            Coupling(go.transform,"Valve elbow",new Vector3(.018f,.068f,0),.036f,.060f,valve,true);
            Coupling(go.transform,"Bag neck collar",new Vector3(.049f,.068f,0),.042f,.020f,inlet,true);
            Coupling(go.transform,"Air inlet",new Vector3(.274f,.068f,0),.045f,.025f,valve,true);
            for(int i=-2;i<=2;i++)Coupling(go.transform,"Inlet grille",new Vector3(.289f,.068f+i*.006f,0),.004f,.026f,inlet,false).localRotation=Quaternion.Euler(90,0,0);
            return go;
        }
        static Transform Coupling(Transform parent,string name,Vector3 p,float diameter,float length,Material material,bool across)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=name;g.transform.SetParent(parent,false);
            g.transform.localPosition=p;g.transform.localScale=new Vector3(diameter,length*.5f,diameter);
            if(across)g.transform.localRotation=Quaternion.Euler(0,0,90);
            var collider=g.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            g.GetComponent<Renderer>().sharedMaterial=material;return g.transform;
        }
        void BuildBulb()
        {
            const int rings=27,sides=64;
            rest=new Vector3[rings*sides];deformed=new Vector3[rest.Length];softness=new float[rest.Length];
            var indices=new List<int>();
            for(int i=0;i<rings;i++){
                float u=i/(float)(rings-1);float swell=Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),.64f);
                for(int j=0;j<sides;j++){
                    float a=j*2*Mathf.PI/sides;int k=i*sides+j;
                    float radius=.016f+.042f*swell+swell*.0017f*Mathf.Cos(8*a);
                    rest[k]=new Vector3((u-.5f)*.228f,radius*Mathf.Cos(a),radius*Mathf.Sin(a));softness[k]=swell;
                    if(i==rings-1)continue;
                    int n=i*sides+(j+1)%sides;indices.Add(k);indices.Add(n);indices.Add(k+sides);
                    indices.Add(n);indices.Add(n+sides);indices.Add(k+sides);
                }
            }
            bagMesh=new Mesh{name="Ribbed self-inflating resuscitator"};bagMesh.MarkDynamic();bagMesh.vertices=rest;
            bagMesh.SetTriangles(indices,0);bagMesh.RecalculateNormals();bagMesh.RecalculateBounds();
        }
        void Deform(float squeeze)
        {
            if(Mathf.Abs(Compression-squeeze)<.002f && (squeeze>0||Compression==0))return;
            Compression=squeeze;
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];float pinch=squeeze*softness[i];
                p.z*=1-.58f*pinch;p.y*=1-.22f*pinch;deformed[i]=p;
            }
            bagMesh.vertices=deformed;bagMesh.RecalculateNormals();bagMesh.RecalculateBounds();
        }
        public void Bind(EMSPhysicalTool item,EMSChestExcursion excursion){tool=item;chest=excursion;}
        public bool NearBulb(Vector3 point)=>(bulbCollider.ClosestPoint(point)-point).sqrMagnitude<.048f*.048f;
        public void Tick(bool active,Transform head,EMSControllerHands[] hands,bool obstructed,float dt)
        {
            var station=tool.Station;int number=station.Owner.Case.EncounterNumber;
            if(encounter!=number){encounter=number;WithRise=WithoutRise=0;ResetMotion();}
            if(!active){ResetMotion();return;}
            float input=0;
            Contact=0;
            if(tool.Held&&head){
                var face=EMSTreatmentFit.FacePose(head);
                var delta=Quaternion.Inverse(face.rotation)*(transform.position-face.position);
                float lateral=new Vector2(delta.x,delta.z).magnitude;
                float alignment=Vector3.Dot(transform.up,face.rotation*Vector3.up);
                if(!obstructed&&delta.y>=-.019f)
                    Contact=Mathf.InverseLerp(.072f,.025f,lateral)*Mathf.InverseLerp(.070f,.023f,Mathf.Abs(delta.y))*Mathf.InverseLerp(.52f,.92f,alignment);
                foreach(var hand in hands){
                    if(!hand||!hand.CanOperate||!NearBulb(hand.Palm))continue;
                    if(hand.Holds(tool))input=Mathf.Max(input,hand.Forefinger);
                    else if(hand.Empty)input=Mathf.Max(input,hand.Grasp);
                }
            }
            float previous=Compression;
            Deform(Mathf.MoveTowards(previous,input,dt*(input>previous?7f:3.7f)));
            if(!tool.Held){stroke=false;armed=false;delivered=0;}
            if(tool.Held&&Compression<=.10f)armed=true;
            if(armed&&tool.Held&&!stroke&&Compression>.12f){stroke=true;armed=false;peak=peakDelivered=delivered=0;}
            if(stroke){
                peak=Mathf.Max(peak,Compression);
                delivered+=Mathf.Max(0,Compression-previous)*Contact;
                peakDelivered=Mathf.Max(peakDelivered,delivered);
                if(Compression<.10f){
                    if(peak>=.28f){
                        bool visible=peakDelivered>=.16f;
                        if(visible)WithRise++;else WithoutRise++;
                        station.Owner.Case.Record(visible?"bvm-visible-rise":"bvm-little-rise",visible?"Simulated chest rise":"Little or no simulated chest rise");
                    }
                    stroke=false;delivered=0;
                }
            }
            // A held squeeze spends its single breath. Moving a compressed bag onto the face adds no air.
            float gain=stroke?Mathf.Max(0,Compression-previous)*Contact:0;
            Rise=Mathf.Clamp01(Rise+gain);
            if(gain<.0001f)Rise=Mathf.MoveTowards(Rise,0,dt*.85f);
            chest.SetRise(Rise);
        }
        void ResetMotion(){stroke=false;armed=false;peak=delivered=peakDelivered=Rise=Contact=0;Deform(0);if(chest)chest.SetRise(0);}
        void OnDestroy(){if(bagMesh)Destroy(bagMesh);}
    }
}
