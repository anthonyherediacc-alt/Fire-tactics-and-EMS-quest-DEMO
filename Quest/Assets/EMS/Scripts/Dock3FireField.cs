using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    [DefaultExecutionOrder(600)]
    public sealed class Dock3FireField : MonoBehaviour
    {
        EMSTrainingController owner;
        Transform dock;
        StationExterior exterior;
        StationSmoke smoke;
        readonly Transform[] flames = new Transform[3];
        readonly Renderer[][] cartons = new Renderer[3][];
        readonly bool[] scorched = new bool[3];
        readonly List<Material> materials = new List<Material>();
        Material fireMaterial, cardboard, charred;
        Mesh flameCard;
        static readonly ProfilerMarker SprayScope=new ProfilerMarker("EMS.Station.TraceAndDrawStream");
        LineRenderer stream;
        Light glow;
        Transform nozzle;
        int sprayFrame = -1, aimFrame = -1;
        const int StreamSegments=16;
        const float ExitSpeed=12f, MaximumFlight=.375f, OutletDistance=.081f;
        readonly Vector3[] streamPoints=new Vector3[StreamSegments+1];
        struct NozzleSample
        {
            public Ray Ray;
            public float Time;
        }
        // The oldest visible water left a fraction of a second ago, possibly in a different direction.
        readonly NozzleSample[] nozzleHistory=new NozzleSample[96];
        int newest, sampleCount;
        float nozzleClock;
        static readonly Vector3[] centres = {
            new Vector3(-.70f,.45f,1.95f), new Vector3(.02f,.62f,2.16f), new Vector3(.72f,.40f,1.98f)
        };
        [System.Serializable] struct FlameStrip { public float y,left,right; }
        [System.Serializable] sealed class FlameEnvelope { public FlameStrip[] strips; }

        public void Initialize(EMSTrainingController controller) { owner = controller; }

        Material Surface(string label, Color color, bool unlit = false)
        {
            var mat = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            mat.name = label; mat.color = color; materials.Add(mat);
            return mat;
        }

        Transform Part(string name, PrimitiveType type, Transform parent, Vector3 p, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var shape = go.GetComponent<Collider>(); shape.enabled = false; Destroy(shape);
            go.transform.SetParent(parent,false); go.transform.localPosition = p; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        void Build()
        {
            dock = new GameObject("Dock 3 freight").transform;
            dock.SetPositionAndRotation(owner.IncidentOrigin.position,owner.IncidentOrigin.rotation);
            var freightAsset = Resources.Load<GameObject>("Dock3Freight");
            var freightColor = Resources.Load<Texture2D>("Dock3FreightColor");
            cardboard = Surface("Kraft freight",new Color32(217,217,217,255));
            cardboard.mainTexture=freightColor; cardboard.SetFloat("_Smoothness",.1f);
            charred = Surface("Charred freight",new Color32(92,78,69,255));
            charred.mainTexture=freightColor; charred.SetFloat("_Smoothness",.06f);
            var wood = Surface("Dock pallet",new Color32(107,86,65,255));
            fireMaterial = new Material(Resources.Load<Shader>("Dock3Flame"));
            fireMaterial.SetTexture("_FlameAtlas",Resources.Load<Texture2D>("Dock3FlameAtlas"));
            materials.Add(fireMaterial);
            flameCard=BuildFlameCard();
            for(int rail=0;rail<5;rail++)
                Part("Pallet slat",PrimitiveType.Cube,dock,new Vector3(0,.057f,1.68f+rail*.165f),new Vector3(2.18f,.114f,.138f),wood);
            for(int i=0;i<3;i++)
            {
                Vector3 c=centres[i];
                var size = new Vector3(.65f,c.y+.05f,.59f);
                var centre = new Vector3(c.x,.115f+size.y/2,c.z);
                var box = new GameObject("Freight "+(i+1)).transform;
                box.SetParent(dock,false); box.localPosition = centre;
                var model = Instantiate(freightAsset);
                var renderers = model.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach(var part in renderers)bounds.Encapsulate(part.bounds);
                var fit=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
                var offset=Vector3.Scale(bounds.center-model.transform.position,fit);
                model.transform.SetParent(box,false);
                model.transform.localScale=Vector3.Scale(model.transform.localScale,fit);
                model.transform.localPosition=-offset;
                box.localRotation=Quaternion.Euler(0,i==1?174:i==2?-12:7,0);
                if(i==0)box.gameObject.SetActive(false);
                cartons[i]=renderers;
                foreach(var part in renderers)part.sharedMaterial=cardboard;
                var flame=new GameObject("Burning carton "+(i+1));
                flames[i]=flame.transform;
                flames[i].SetParent(dock,false);
                flames[i].localPosition=c;
                flame.AddComponent<MeshFilter>().sharedMesh=flameCard;
                var renderer=flame.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=fireMaterial;
                renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
            }
            glow = new GameObject("Freight fire light").AddComponent<Light>();
            glow.transform.SetParent(dock,false);glow.transform.localPosition=new Vector3(0,.8f,2);
            glow.color=new Color(1,.52f,.16f);glow.range=3.5f;glow.shadows=LightShadows.None;
            stream = new GameObject("Nozzle stream").AddComponent<LineRenderer>();
            stream.transform.SetParent(dock,false);stream.positionCount=0;stream.useWorldSpace=true;
            stream.sharedMaterial=Surface("Water spray",new Color32(141,201,224,255),true);
            stream.startWidth=.013f;stream.endWidth=.045f;stream.numCapVertices=2;stream.enabled=false;
            stream.shadowCastingMode=ShadowCastingMode.Off;
            nozzle = new GameObject("Hand nozzle").transform; nozzle.SetParent(dock,false);
            nozzle.gameObject.AddComponent<StationRoleCue>().Role=ScenarioRoleVisibility.FireInteractable;
            var rubber=Surface("Nozzle grip",new Color32(43,49,50,255));
            var alloy=Surface("Nozzle alloy",new Color32(147,155,153,255));
            var stripe=Surface("Control collar",new Color32(197,110,33,255));
            void Ring(float z,float radius,float depth,Material material)
            {
                var part=Part("Nozzle barrel",PrimitiveType.Cylinder,nozzle,new Vector3(0,0,z),new Vector3(radius*2,depth*.5f,radius*2),material);
                part.localRotation=Quaternion.Euler(90,0,0);
            }
            Ring(-.01f,.027f,.115f,rubber); Ring(.045f,.029f,.026f,stripe);
            Ring(.067f,.032f,.022f,alloy); Ring(.079f,.025f,.004f,rubber);
            for(int i=0;i<4;i++) Ring(-.058f+i*.019f,.029f,.007f,rubber);
            nozzle.gameObject.SetActive(false);
            var car=Instantiate(Resources.Load<GameObject>(owner.Case.Dock3.Definition.vehicle));
            var carMeshes=car.GetComponentsInChildren<Renderer>();
            var carBounds=carMeshes[0].bounds;
            foreach(var part in carMeshes)carBounds.Encapsulate(part.bounds);
            var carRoot=new GameObject("Crashed driver's car").transform;
            carRoot.SetParent(dock,false);
            carRoot.localPosition=new Vector3(-2.05f,0,2.10f);
            float factor=3.95f/Mathf.Max(carBounds.size.x,carBounds.size.z);
            var pivot=new Vector3(carBounds.center.x,carBounds.min.y,carBounds.center.z);
            car.transform.SetParent(carRoot,false);
            car.transform.localPosition=(car.transform.localPosition-pivot)*factor;
            car.transform.localScale*=factor;
            carRoot.localRotation=Quaternion.Euler(0,(carBounds.size.z>carBounds.size.x?90:0)+10,0);
        }

        static Mesh BuildFlameCard()
        {
            var description=Resources.Load<TextAsset>("StationFlameCard");
            var strips=JsonUtility.FromJson<FlameEnvelope>(description.text).strips;
            var vertices=new Vector3[strips.Length*2];
            var uv=new Vector2[vertices.Length];
            var triangles=new int[(strips.Length-1)*6];
            for(int i=0;i<strips.Length;i++)
            {
                int left=i*2;
                uv[left]=new Vector2(strips[i].left,strips[i].y);
                uv[left+1]=new Vector2(strips[i].right,strips[i].y);
                vertices[left]=new Vector3(uv[left].x-.5f,uv[left].y-.5f,0);
                vertices[left+1]=new Vector3(uv[left+1].x-.5f,uv[left+1].y-.5f,0);
                if(i==strips.Length-1)continue;
                int offset=i*6;
                triangles[offset]=left;triangles[offset+1]=left+2;triangles[offset+2]=left+1;
                triangles[offset+3]=left+1;triangles[offset+4]=left+2;triangles[offset+5]=left+3;
            }
            var mesh=new Mesh {name="Station flame opacity envelope",vertices=vertices,uv=uv,triangles=triangles};
            // The shader rotates the card toward the eye. Bounds must enclose all horizontal orientations.
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void LateUpdate()
        {
            bool visible = owner && owner.Case.Dock3.Active && owner.Calibrated && !owner.Placement.Editing;
            if (!visible) { if (dock) dock.gameObject.SetActive(false); return; }
            if (!dock) Build();
            dock.gameObject.SetActive(true);
            dock.SetPositionAndRotation(owner.IncidentOrigin.position,owner.IncidentOrigin.rotation);
            var mission=owner.Case.Dock3;
            if(!mission.AtIncident)
            {
                if(!owner.Approach.Visible){dock.gameObject.SetActive(false);return;}
                var site=owner.Approach.IncidentPose;
                dock.SetPositionAndRotation(site.position,site.rotation);
                dock.localScale=Vector3.one*(owner.Approach.Immersive?1:.038f);
            }
            else { dock.localScale=Vector3.one; if(owner.Approach.Immersive && owner.Approach.Visible)dock.rotation=owner.Approach.IncidentPose.rotation; }
            if(owner.Approach.Immersive && !exterior)exterior=StationExterior.Create(dock);
            if(exterior)exterior.gameObject.SetActive(owner.Approach.Immersive);
            var zoneHeat=Vector3.zero;
            for(int i=0;i<3;i++)
            {
                float heat=mission.Heat(i);
                zoneHeat[i]=heat;
                var card=flames[i];card.gameObject.SetActive(heat>0);
                if(scorched[i]!=(heat<.45f))
                {
                    scorched[i]=heat<.45f;
                    foreach(var part in cartons[i])part.sharedMaterial=scorched[i]?charred:cardboard;
                }
                if(heat<=0)continue;
                float height=.28f+.74f*heat;
                card.localPosition=centres[i]+Vector3.up*(.10f+height*.42f);
                card.localScale=new Vector3(.48f+.70f*heat,height*1.17f,1);
            }
            float heatSum=zoneHeat.x+zoneHeat.y+zoneHeat.z;
            bool showSmoke=owner.Approach.Immersive&&mission.AtIncident;
            if(showSmoke&&heatSum>0&&smoke==null)smoke=new StationSmoke(dock,centres);
            smoke?.Refresh(showSmoke,owner.Case.Elapsed,zoneHeat);
            fireMaterial.SetFloat("_Clock",owner.Case.Elapsed);
            glow.intensity=heatSum*(.38f+.065f*Mathf.Sin(owner.Case.Elapsed*4));
            nozzle.gameObject.SetActive(aimFrame==Time.frameCount && owner.Case.Running && mission.Lead==Dock3Role.Fire && !mission.FireOut);
            stream.enabled = sprayFrame == Time.frameCount && owner.Case.Running && mission.Lead==Dock3Role.Fire;
        }

        public void Aim(Ray ray)
        {
            if(!nozzle || sprayFrame==Time.frameCount) return;
            aimFrame=Time.frameCount;
            nozzle.SetPositionAndRotation(ray.origin,Quaternion.LookRotation(ray.direction));
        }

        public void Spray(Ray ray) => Spray(ray,out _);

        public bool Spray(Ray ray,out bool contact)
        {
            contact=false;
            var mission=owner.Case.Dock3;
            if (!dock || !dock.gameObject.activeInHierarchy || !owner.Case.Running || !owner.Calibrated ||
                owner.StationInputBlocked || owner.Placement.Editing || mission.Lead!=Dock3Role.Fire ||
                !mission.AtIncident || mission.FireOut || sprayFrame==Time.frameCount) return false;
            using var measure=SprayScope.Auto();
            Aim(ray);
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            bool opening=sampleCount==0 || sprayFrame!=Time.frameCount-1;
            RecordNozzle(ray,dt,opening);
            sprayFrame=Time.frameCount;
            int active=0;
            for(int zone=0;zone<centres.Length;zone++)if(mission.Heat(zone)>0)active|=1<<zone;
            int nearest=TraceStream(ray,Mathf.Min(MaximumFlight,nozzleClock),active,out int count,out float contactTime);
            contact=nearest>=0;
            // During startup, only the fraction of this tick that actually reached the incident counts.
            if(contact)mission.Suppress(nearest,Mathf.Min(dt,Mathf.Max(0,nozzleClock-contactTime)));
            stream.positionCount=count;
            for(int i=0;i<count;i++)stream.SetPosition(i,streamPoints[i]);
            stream.enabled=true;
            return true;
        }

        void RecordNozzle(Ray ray,float dt,bool opening)
        {
            if(opening)
            {
                newest=0;sampleCount=1;nozzleClock=0;
                nozzleHistory[0]=new NozzleSample{Ray=ray,Time=0};
            }
            newest=(newest+1)%nozzleHistory.Length;
            sampleCount=Mathf.Min(sampleCount+1,nozzleHistory.Length);
            nozzleClock+=dt;
            nozzleHistory[newest]=new NozzleSample{Ray=ray,Time=nozzleClock};
        }

        Ray LaunchPose(float ago,ref int age)
        {
            float at=nozzleClock-ago;
            int index=(newest-age+nozzleHistory.Length)%nozzleHistory.Length;
            while(age+1<sampleCount)
            {
                int previous=(index-1+nozzleHistory.Length)%nozzleHistory.Length;
                var a=nozzleHistory[previous];var b=nozzleHistory[index];
                if(a.Time<=at)
                {
                    float f=Mathf.InverseLerp(a.Time,b.Time,at);
                    return new Ray(Vector3.Lerp(a.Ray.origin,b.Ray.origin,f),Vector3.Slerp(a.Ray.direction,b.Ray.direction,f));
                }
                age++;index=previous;
            }
            return nozzleHistory[index].Ray;
        }

        int TraceStream(Ray ray,float duration,int active,out int count,out float contactTime)
        {
            var outlet=ray.GetPoint(OutletDistance);
            var gravity=Physics.gravity;
            streamPoints[0]=outlet;
            count=1;
            contactTime=0;
            var start=dock.InverseTransformPoint(outlet);
            if(start.y<=0 || duration<=0)return -1;
            int segments=Mathf.Clamp(Mathf.CeilToInt(duration*StreamSegments/MaximumFlight),1,StreamSegments);
            int age=0;
            for(int segment=1;segment<=segments;segment++)
            {
                float time=duration*segment/segments;
                var launch=sampleCount>0?LaunchPose(time,ref age):ray;
                var point=launch.GetPoint(OutletDistance+ExitSpeed*time)+.5f*gravity*time*time;
                var end=dock.InverseTransformPoint(point);
                var delta=end-start;
                float distance=delta.magnitude;
                var line=new Ray(start,delta);
                // Stop on the station floor, even on a miss. Test the same segment that will be rendered.
                bool hitFloor=end.y<=0;
                float fraction=hitFloor?Mathf.Clamp01(start.y/(start.y-end.y)):1;
                int zoneHit=-1;
                for(int zone=0;zone<centres.Length;zone++)
                {
                    if((active&(1<<zone))==0)continue;
                    var volume=new Bounds(centres[zone]+Vector3.up*.16f,new Vector3(.68f,1.13f,.69f));
                    float hit=0;
                    if(!volume.Contains(start)&&!volume.IntersectRay(line,out hit))continue;
                    float candidate=hit/Mathf.Max(.000001f,distance);
                    if(candidate<0 || candidate>fraction)continue;
                    fraction=candidate;
                    zoneHit=zone;
                }
                streamPoints[count]=Vector3.LerpUnclamped(streamPoints[count-1],point,fraction);
                count++;
                if(hitFloor||zoneHit>=0)
                {
                    contactTime=duration*(segment-1+fraction)/segments;
                    return zoneHit;
                }
                start=end;
            }
            return -1;
        }

        void OnDestroy()
        {
            smoke?.Dispose();
            if(dock)Destroy(dock.gameObject);
            if(flameCard)Destroy(flameCard);
            foreach(var mat in materials)if(mat)Destroy(mat);
        }
    }
}
