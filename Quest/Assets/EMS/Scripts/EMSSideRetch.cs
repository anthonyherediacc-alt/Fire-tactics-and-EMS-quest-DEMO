using UnityEngine;

namespace EMS.Training
{
    // Authored performance for this supine fracture rig. All measurements are in patient space.
    public sealed class EMSSideRetch
    {
        readonly Transform patient,lowerSpine,midSpine,chest,neck,head,shoulder,elbow,wrist,injuredHip;
        readonly Transform[] joints;
        readonly Quaternion[] before;
        readonly Vector3 mouthInHead,plant;
        readonly float side;
        readonly EMSEmesisVisual fluid;
        public float Support {get;private set;}
        public float Heave {get;private set;}
        public float Jaw {get;private set;}
        public Vector3 Mouth=>head.TransformPoint(mouthInHead);
        public Vector3 Plant=>patient.TransformPoint(plant);
        public bool Expelling=>fluid!=null&&fluid.Airborne>0;
        bool applied;
        float lastSample=-1,supportAvailable=1;
        public EMSSideRetch(Transform body,System.Func<string,Transform> bone,string injurySide)
        {
            patient=body;string other=injurySide==".L"?".R":".L";side=other==".R"?-1:1;
            lowerSpine=bone("spine04");midSpine=bone("spine03");chest=bone("spine02");neck=bone("neck03");head=bone("head");
            shoulder=bone("upperarm01"+other);elbow=bone("lowerarm01"+other);wrist=bone("wrist"+other);injuredHip=bone("upperleg01"+injurySide);
            if(!lowerSpine||!midSpine||!chest||!neck||!head||!shoulder||!elbow||!wrist||!injuredHip)return;
            joints=new[]{lowerSpine,midSpine,chest,neck,head,shoulder,elbow,wrist};before=new Quaternion[joints.Length];
            var upper=bone("AvatarTeethUpper")?.GetComponent<SkinnedMeshRenderer>();
            var m=new Mesh();Vector3 center=head.position;
            if(upper){upper.BakeMesh(m);var verts=m.vertices;center=Vector3.zero;foreach(var v in verts)center+=upper.transform.TransformPoint(v);center/=verts.Length;}
            Object.Destroy(m);
            mouthInHead=head.InverseTransformPoint(center+body.up*.026f-body.forward*.008f);
            var at=body.InverseTransformPoint(shoulder.position);
            plant=new Vector3(at.x+side*.22f,.034f,at.z-.12f);
            fluid=new EMSEmesisVisual(body);
        }
        static float Ramp(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static float Hold(float t,float a,float b,float c,float d)=>Ramp(t,a,b)*(1-Ramp(t,c,d));
        void Turn(Transform joint,float pitch,float bend,float roll)
        {
            joint.rotation=Quaternion.AngleAxis(pitch,patient.right)*Quaternion.AngleAxis(side*bend,patient.up)*Quaternion.AngleAxis(-side*roll,patient.forward)*joint.rotation;
        }
        public void Apply(float time,float responsive,EMSPatientHandling handling)
        {
            if(joints==null)return;
            for(int i=0;i<joints.Length;i++)before[i]=joints[i].localRotation;
            applied=true;
            bool supportHeld=handling&&handling.IsPosed(shoulder);
            float desired=supportHeld?0:1;
            supportAvailable=time<lastSample||lastSample<0?desired:Mathf.MoveTowards(supportAvailable,desired,(time-lastSample)*1.8f);
            lastSample=time;
            float able=supportAvailable*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.33f,.95f,responsive));
            Support=Hold(time,9.8f,11.4f,16.0f,18.2f)*able;
            float roll=Hold(time,10.9f,12.7f,15.85f,17.75f)*able;
            float first=Hold(time,12.7f,12.99f,13.09f,13.5f),second=Hold(time,13.63f,13.89f,14.03f,14.38f),third=Hold(time,14.5f,14.77f,14.92f,15.47f);
            Heave=Mathf.Max(first*.72f,Mathf.Max(second*.92f,third))*roll;
            Jaw=roll*(.13f+.87f*Mathf.Max(Heave,Hold(time,13.7f,13.93f,14.96f,15.7f)));
            if(Support>.0001f){
                Turn(lowerSpine,-10*roll-2*Heave,8*roll,12*roll);
                Turn(midSpine,-9*roll-3*Heave,9*roll,15*roll);
                Turn(chest,-8*roll-3*Heave,7*roll,13*roll);
                Turn(neck,-4*roll-3*Heave,4*roll,15*roll);
                Turn(head,1*roll+5*Heave,3*roll,23*roll);
                if(!supportHeld)PlantHand(Support);
            }
            fluid.Sample(time,roll,Mouth,side);
        }
        void PlantHand(float weight)
        {
            var root=shoulder.position;var target=Vector3.Lerp(wrist.position,Plant,weight);var axis=(target-root).normalized;
            float a=Vector3.Distance(root,elbow.position),b=Vector3.Distance(elbow.position,wrist.position);
            float d=Mathf.Clamp(Vector3.Distance(root,target),Mathf.Abs(a-b)+.0005f,a+b-.0005f);
            var lowElbow=patient.TransformPoint(plant+new Vector3(side*.052f,.002f,-.22f));
            var pole=Vector3.ProjectOnPlane(Vector3.Lerp(elbow.position,lowElbow,weight)-root,axis).normalized;
            float x=(a*a-b*b+d*d)/(2*d);
            var bend=root+axis*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            var initial=wrist.rotation;
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-root,bend-root)*shoulder.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,root+axis*d-elbow.position)*elbow.rotation;
            // Align the palm plane and aim the middle finger away from the torso.
            var middle=wrist.Find("finger3-1"+(side<0?".R":".L"));
            var index=wrist.Find("finger2-1"+(side<0?".R":".L"));
            var pinky=wrist.Find("finger5-1"+(side<0?".R":".L"));
            if(middle&&index&&pinky){
                var forward=(middle.position-wrist.position).normalized;
                var normal=Vector3.Cross(index.position-pinky.position,forward).normalized*(-side);
                if(normal.sqrMagnitude>.01f){
                    var current=Quaternion.LookRotation(forward,normal);
                    var desired=Quaternion.LookRotation((side*.62f*patient.right+patient.forward).normalized,patient.up);
                    wrist.rotation=Quaternion.Slerp(initial,desired*Quaternion.Inverse(current)*wrist.rotation,weight);
                }
            }
        }
        public void Remove(){if(!applied)return;for(int i=0;i<joints.Length;i++)if(joints[i])joints[i].localRotation=before[i];applied=false;}
        public void Reset(){Remove();lastSample=-1;supportAvailable=1;fluid?.Reset();}
        public void Dispose(){Remove();fluid?.Dispose();}
    }
}
