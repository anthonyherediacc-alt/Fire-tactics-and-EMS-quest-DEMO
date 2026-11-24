using UnityEngine;

namespace EMS.Training
{
    // Fixed-size ballistic drops join into a patch on the calibrated floor. The patch stays put.
    public sealed class EMSEmesisVisual
    {
        const int Count=34, Corners=8, Stride=Corners*2+2, JetRings=13;
        const int JetStart=Count*Stride;
        readonly Transform floor;
        readonly GameObject root;
        readonly Mesh mesh;
        readonly Material material;
        readonly Vector3[] starts=new Vector3[Count],speeds=new Vector3[Count];
        readonly bool[] born=new bool[Count];
        readonly Vector3[] vertices=new Vector3[JetStart+JetRings*Corners];
        bool settled;
        readonly float[] ringX=new float[Corners],ringZ=new float[Corners];
        float last=-1;
        public int Airborne {get;private set;}
        public EMSEmesisVisual(Transform patient)
        {
            floor=patient;root=new GameObject("Emesis on patient floor");root.transform.SetParent(patient,false);
            mesh=new Mesh{name="Emesis droplets and floor contact"};mesh.MarkDynamic();
            for(int i=0;i<Corners;i++){ringX[i]=Mathf.Cos(2*Mathf.PI*i/Corners);ringZ[i]=Mathf.Sin(2*Mathf.PI*i/Corners);}
            var triangles=new int[Count*Corners*12+(JetRings-1)*Corners*6];int k=0;
            for(int d=0;d<Count;d++)for(int i=0;i<Corners;i++){
                int a=d*Stride+i,b=d*Stride+(i+1)%Corners,c=a+Corners,e=b+Corners,top=d*Stride+2*Corners;
                triangles[k++]=top;triangles[k++]=b;triangles[k++]=a;triangles[k++]=a;triangles[k++]=b;triangles[k++]=c;
                triangles[k++]=b;triangles[k++]=e;triangles[k++]=c;triangles[k++]=top+1;triangles[k++]=c;triangles[k++]=e;
            }
            for(int r=0;r<JetRings-1;r++)for(int j=0;j<Corners;j++){
                int a=JetStart+r*Corners+j,b=JetStart+r*Corners+(j+1)%Corners;
                triangles[k++]=a;triangles[k++]=b;triangles[k++]=a+Corners;triangles[k++]=b;triangles[k++]=b+Corners;triangles[k++]=a+Corners;
            }
            mesh.vertices=vertices;mesh.triangles=triangles;
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=root.AddComponent<MeshRenderer>();material=new Material(Resources.Load<Material>("Materials/OccludedEquipment"));
            material.SetColor("_BaseColor",new Color(.44f,.34f,.17f));material.SetFloat("_Smoothness",.61f);renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;root.SetActive(false);
        }
        static float Birth(int i)=>i<14?13.91f+i*.017f:14.77f+(i-14)*.021f;
        public void Sample(float t,float roll,Vector3 mouth,float side)
        {
            if(t<last)Reset();last=t;Airborne=0;
            if(t<13.91f||t>31f){if(root.activeSelf)root.SetActive(false);return;}
            if(settled&&t<26f)return;
            var localMouth=floor.InverseTransformPoint(mouth);bool any=false;
            float ageJet=t<14.68f?t-13.91f:t-14.77f;
            var velocity=new Vector3(side*.88f,.01f,.20f);
            for(int r=0;r<JetRings;r++){
                float u=r/(float)(JetRings-1);float flight=.205f*u,emit=ageJet-flight;
                float thickness=roll*.0095f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.036f,emit))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.27f,emit)))*(1-.56f*u);
                var pos=localMouth+velocity*flight+Vector3.down*(4.905f*flight*flight);
                var normal=Vector3.Cross(velocity+Vector3.down*(9.81f*flight),Vector3.forward).normalized;
                for(int j=0;j<Corners;j++)vertices[JetStart+r*Corners+j]=ageJet<0||ageJet>.49f?localMouth:pos+(normal*ringX[j]+Vector3.forward*ringZ[j])*thickness;
            }
            for(int i=0;i<Count;i++){
                float age=t-Birth(i);int k=i*Stride;
                if(!born[i]&&roll>.62f&&age>=0&&age<.18f){
                    starts[i]=localMouth;speeds[i]=new Vector3(side*(.89f+.14f*Mathf.Sin(i*1.83f)),.02f+.08f*Mathf.Cos(i*2.1f),.20f+.11f*Mathf.Sin(i*.95f));born[i]=true;
                }
                if(!born[i]||age<0)continue;
                any=true;var v=speeds[i];float impact=(v.y+Mathf.Sqrt(v.y*v.y+19.62f*Mathf.Max(.001f,starts[i].y-.003f)))/9.81f;
                float dt=Mathf.Min(age,impact);var at=starts[i]+v*dt+Vector3.down*(4.905f*dt*dt);
                bool wet=age>=impact;if(!wet)Airborne++;
                float radius=.0037f+.0027f*(1+Mathf.Sin(i*1.4f));if(wet)radius*=Mathf.Lerp(1,3.8f,Mathf.Clamp01((age-impact)*14));
                radius*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(26,31,t));float height=wet?.0016f:radius*(1.4f+age*3f);
                for(int j=0;j<Corners;j++){
                    var rim=new Vector3(ringX[j]*radius,0,ringZ[j]*radius*.84f);
                    vertices[k+j]=at+rim*.77f+Vector3.up*height*.5f;vertices[k+Corners+j]=at+rim-Vector3.up*height*.35f;
                }
                vertices[k+2*Corners]=at+Vector3.up*height;vertices[k+2*Corners+1]=at-Vector3.up*height;
            }
            if(any){mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();}root.SetActive(any);settled=t>16f;
        }
        public void Reset(){System.Array.Clear(born,0,born.Length);System.Array.Clear(vertices,0,vertices.Length);last=-1;settled=false;Airborne=0;if(root)root.SetActive(false);}
        public void Dispose(){if(root)Object.Destroy(root);if(mesh)Object.Destroy(mesh);if(material)Object.Destroy(material);}
    }
}
