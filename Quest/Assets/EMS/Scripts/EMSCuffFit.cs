using UnityEngine;

namespace EMS.Training
{
    // Visual fit to the supplied clothed mesh. This is not clinical cuff sizing.
    [DefaultExecutionOrder(650)]
    public sealed class EMSCuffFit : MonoBehaviour
    {
        public MeshFilter Band;
        public Transform Tab, Monitor, MonitorConnection;
        public EMSFlexibleTube Hose;
        Transform patient;
        EMSAssessmentTarget target;
        Vector3 monitorOffset;
        Quaternion monitorRotation;
        Vector3 looseTabPosition,looseTabScale;
        Vector3 hoseOrigin;
        bool savedTab;
        Mesh fitted,looseBand,openBand;
        Transform[] fabricColliders;
        bool open;
        public bool IsOpen=>open;
        public void SetOpen(bool value)
        {
            if(value==open||!Band)return;
            if(!looseBand){
                looseBand=Band.sharedMesh;openBand=Instantiate(looseBand);openBand.name="Open fabric cuff";
                var v=looseBand.vertices;var n=looseBand.normals;var uv=looseBand.uv;
                for(int i=0;i<v.Length;i++){
                    float angle=(uv[i].x*2-1)*128*Mathf.Deg2Rad;
                    Vector3 radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    float sign=Vector3.Dot(n[i],new Vector3(v[i].x,0,v[i].z))>=0?1:-1;
                    float radius=sign>0?.073f:.072f;
                    v[i]=radial*radius+Vector3.up*v[i].y;n[i]=radial*sign;
                }
                openBand.vertices=v;openBand.normals=n;openBand.RecalculateBounds();openBand.RecalculateTangents();
                fabricColliders=System.Array.FindAll(GetComponentsInChildren<Transform>(true),t=>t.name=="Cuff fabric collision");
                if(!savedTab){looseTabPosition=Tab.localPosition;looseTabScale=Tab.localScale;savedTab=true;}
            }
            open=value;Band.sharedMesh=value?openBand:looseBand;
            for(int i=0;i<fabricColliders.Length;i++){
                float angle=value?Mathf.Lerp(-128f,128f,(i+.5f)/fabricColliders.Length):360f*i/fabricColliders.Length;
                var rotation=Quaternion.Euler(0,angle,0);
                fabricColliders[i].SetLocalPositionAndRotation(rotation*Vector3.forward*(value?.073f:.054f),rotation);
            }
            if(!target)Tab.localPosition=looseTabPosition+(value?Vector3.forward*.021f:Vector3.zero);
        }
        public SkinnedMeshRenderer FittedSurface { get; private set; }
        float hoseRadius = .065f;
        public bool IsFitted => target && FittedSurface;
        public int SampleCount { get; private set; }
        public float LargestRadius { get; private set; }

        public static Pose ArmPose(EMSAssessmentTarget site, Transform patient)
        {
            var bone = site.Bone;
            var axis = bone.childCount > 0 ? (bone.GetChild(0).position - bone.position).normalized : bone.up;
            var outward = Vector3.ProjectOnPlane(patient.up, axis).normalized;
            return new Pose(bone.position + axis * .11f, Quaternion.LookRotation(outward, axis));
        }

        public void Attach(EMSAssessmentTarget site, Transform body)
        {
            if (site == target) return;
            if(!savedTab){looseTabPosition=Tab.localPosition;looseTabScale=Tab.localScale;savedTab=true;}
            patient = body; target = site;
            var pose = ArmPose(site, body);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            if(FittedSurface)Destroy(FittedSurface.gameObject);if(fitted)Destroy(fitted);
            FittedSurface=EMSCuffSurface.Create(body,site,Band.GetComponent<Renderer>().sharedMaterial,out fitted,out int sampleCount,out float top);
            SampleCount=sampleCount;
            if(!FittedSurface){target=null;return;}
            Band.GetComponent<Renderer>().enabled=false;
            hoseRadius=top+.006f;LargestRadius=hoseRadius;
            Tab.localPosition=new Vector3(0,0,hoseRadius);Tab.localScale=new Vector3(.030f,.055f,.003f);
            string side=site.Bone.name.EndsWith(".L")?".L":".R";
            float sign = side == ".L" ? 1 : -1;
            monitorOffset = body.InverseTransformPoint(site.Bone.position); monitorOffset.x = sign * .51f; monitorOffset.y = .055f;
            monitorRotation = Quaternion.LookRotation(Vector3.up * .9f + Vector3.right * sign * .35f, Vector3.forward);
            float lowest=0;
            foreach(var filter in Monitor.GetComponentsInChildren<MeshFilter>())
            {
                foreach(var vertex in filter.sharedMesh.vertices)
                    lowest=Mathf.Min(lowest,(monitorRotation*Monitor.InverseTransformPoint(filter.transform.TransformPoint(vertex))).y);
            }
            monitorOffset.y=-lowest+.001f;
            // Choose the outer cloth edge facing the monitor. The previous top-of-
            // cuff origin allowed the falling hose to cut straight through the sleeve.
            var direction=Vector3.ProjectOnPlane(body.TransformPoint(monitorOffset)-pose.position,transform.up).normalized;
            var baked=new Mesh();FittedSurface.BakeMesh(baked);float best=float.NegativeInfinity;
            foreach(var v in baked.vertices)
            {
                var world=FittedSurface.transform.TransformPoint(v);var local=transform.InverseTransformPoint(world);
                float score=Vector3.Dot(world-pose.position,direction)-Mathf.Abs(local.y+.04f)*.6f;
                if(score>best){best=score;hoseOrigin=local;}
            }
            Destroy(baked);
            var radial=new Vector3(hoseOrigin.x,0,hoseOrigin.z).normalized;hoseOrigin+=radial*.006f;
        }

        public void Detach() { target=null;if(FittedSurface)FittedSurface.gameObject.SetActive(false);if(Band)Band.GetComponent<Renderer>().enabled=true;if(savedTab){Tab.localPosition=looseTabPosition;Tab.localScale=looseTabScale;}hoseRadius=.065f;if(Hose)Hose.ClearanceRadius=0; }
        void LateUpdate()
        {
            if (target && patient)
            {
                if(FittedSurface)FittedSurface.gameObject.SetActive(true);
                var pose = ArmPose(target, patient); transform.SetPositionAndRotation(pose.position, pose.rotation);
                Monitor.SetPositionAndRotation(patient.TransformPoint(monitorOffset), patient.rotation * monitorRotation);
                Hose.ClearanceA=transform.TransformPoint(new Vector3(0,-.08f,0));Hose.ClearanceB=transform.TransformPoint(new Vector3(0,.10f,0));
                Hose.ClearanceRadius=new Vector2(hoseOrigin.x,hoseOrigin.z).magnitude-.005f;
                var start=transform.TransformPoint(hoseOrigin);var end=MonitorConnection?MonitorConnection.position:Monitor.TransformPoint(new Vector3(-.045f,.01f,.01f));
                Hose.Simulate(start,end,Mathf.Max(.48f,Vector3.Distance(start,end)+.06f),patient.position,patient.up);
            }
            else
            {
                Monitor.localPosition = new Vector3(.22f, -.005f, .03f); Monitor.localRotation = Quaternion.Euler(-90,0,180);
                Hose.ClearanceRadius=0;
                var floorPoint=transform.position-Vector3.up;var floorNormal=Vector3.up;
                var tool=GetComponent<EMSPhysicalTool>();
                if(tool&&tool.Station)
                {
                    var tray=tool.Station.Tray;var local=tray.InverseTransformPoint(transform.position);
                    floorPoint=tool.Station.Owner.patient.position;floorNormal=tool.Station.Owner.patient.up;
                    if(Mathf.Abs(local.x)<.56f&&Mathf.Abs(local.z)<.31f&&local.y>=0&&local.y<.35f){floorPoint=tray.TransformPoint(new Vector3(0,.018f,0));floorNormal=tray.up;}
                }
                Hose.Simulate(transform.TransformPoint(new Vector3(.03f,0,.055f)), MonitorConnection?MonitorConnection.position:Monitor.TransformPoint(new Vector3(-.045f, .01f, .01f)), .3f, floorPoint, floorNormal);
            }
        }
        void OnDisable(){if(FittedSurface)FittedSurface.gameObject.SetActive(false);}
        void OnDestroy() { if(FittedSurface)Destroy(FittedSurface.gameObject);if(fitted)Destroy(fitted);if(openBand)Destroy(openBand); }
    }
}
