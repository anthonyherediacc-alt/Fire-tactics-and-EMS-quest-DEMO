using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    // A performance for the supplied supine patient. All offsets are layered on the sampled pose.
    public sealed class EMSPatientGuarding
    {
        readonly Transform patient,shoulder,elbow,wrist,hip,knee,head,neck,brace,braceWrist;
        readonly Transform[] bones;
        readonly Quaternion[] sampled;
        readonly string side;
        EMSPatientHandling handles;
        readonly SkinnedMeshRenderer face,lashes;
        readonly int lashLeft=-1,lashRight=-1,jaw=-1;
        float lashBaseL,lashBaseR;
        public EMSSideRetch Episode {get;}
        readonly Mesh original,expression;
        readonly int brow=-1,leftLid=-1,rightLid=-1;
        bool applied;
        float leftBase,rightBase;
        public float GuardAmount {get;private set;}
        public float WinceAmount {get;private set;}
        public EMSPatientGuarding(Transform body,Transform rig)
        {
            patient=body;if(!rig)return;
            var map=new Dictionary<string,Transform>();foreach(var b in rig.GetComponentsInChildren<Transform>(true))if(!map.ContainsKey(b.name))map[b.name]=b;
            if(!map.ContainsKey("Exposed femoral fragment"))return;
            var owner=body.GetComponentInParent<EMSTrainingController>();var wound=owner?owner.wound:null;
            side=wound&&wound.parent&&wound.parent.name.EndsWith(".R")?".R":".L";
            string other=side==".L"?".R":".L";
            Transform Bone(string n)=>map.TryGetValue(n,out var b)?b:null;
            shoulder=Bone("upperarm01"+side);elbow=Bone("lowerarm01"+side);wrist=Bone("wrist"+side);
            hip=Bone("upperleg01"+side);knee=Bone("lowerleg01"+side);head=Bone("head");neck=Bone("neck01");
            brace=Bone("lowerarm01"+other);braceWrist=Bone("wrist"+other);
            if(!shoulder||!elbow||!wrist||!hip||!knee||!head||!neck||!brace||!braceWrist)return;
            bones=new[]{shoulder,elbow,brace,neck,head};sampled=new Quaternion[bones.Length];
            Episode=new EMSSideRetch(body,Bone,side);
            face=Bone("AvatarHead")?.GetComponent<SkinnedMeshRenderer>();
            lashes=Bone("AvatarEyelashes")?.GetComponent<SkinnedMeshRenderer>();
            if(lashes){lashLeft=lashes.sharedMesh.GetBlendShapeIndex("eyeBlinkLeft");lashRight=lashes.sharedMesh.GetBlendShapeIndex("eyeBlinkRight");}
            var eyeL=Bone("Eyeball pivot.L");var eyeR=Bone("Eyeball pivot.R");
            if(!face||!eyeL||!eyeR)return;
            original=face.sharedMesh;leftLid=original.GetBlendShapeIndex("eyeBlinkLeft");rightLid=original.GetBlendShapeIndex("eyeBlinkRight");
            var mesh=new Mesh();face.BakeMesh(mesh);var vertices=mesh.vertices;Object.Destroy(mesh);
            var basis=face.bones;var weights=original.boneWeights;var bind=original.bindposes;
            if(weights.Length!=vertices.Length)return;
            var inverse=new Matrix4x4[basis.Length];for(int i=0;i<basis.Length;i++)if(basis[i])inverse[i]=(basis[i].localToWorldMatrix*bind[i]).inverse;
            var offset=new Vector3[vertices.Length];var lowerFace=new Vector3[vertices.Length];
            var eyeMid=(eyeL.position+eyeR.position)*.5f;
            for(int i=0;i<vertices.Length;i++){
                var world=face.transform.TransformPoint(vertices[i]);var eye=(world-eyeL.position).sqrMagnitude<(world-eyeR.position).sqrMagnitude?eyeL:eyeR;
                var d=body.InverseTransformVector(world-eye.position);
                float radius=d.x*d.x/.00065f+(d.z-.021f)*(d.z-.021f)/.00016f;
                float front=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.002f,.010f,d.y));
                float amount=front*Mathf.SmoothStep(0,1,Mathf.Clamp01(1-radius));
                var medial=Vector3.Project(eyeMid-eye.position,body.right).normalized;
                var toBind=inverse[weights[i].boneIndex0];
                offset[i]=toBind.MultiplyVector((medial*.0038f-body.forward*.0042f)*amount);
                var lip=body.InverseTransformVector(world-Episode.Mouth);
                float chin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.001f,-.010f,lip.z))*Mathf.Clamp01(1-Mathf.Abs(lip.x)/.049f)*Mathf.InverseLerp(-.036f,-.008f,lip.y)*Mathf.InverseLerp(-.079f,-.040f,lip.z);
                lowerFace[i]=toBind.MultiplyVector((-body.forward*.014f-body.up*.003f)*chin);
            }
            expression=Object.Instantiate(original);expression.name=original.name+" with guarded expression";brow=expression.blendShapeCount;
            expression.AddBlendShapeFrame("Guarded brow",100,offset,null,null);jaw=expression.blendShapeCount;
            expression.AddBlendShapeFrame("Retch jaw release",100,lowerFace,null,null);face.sharedMesh=expression;
        }
        static float Pulse(float time,float start,float rise,float hold,float settle)
        {
            float t=time-start;if(t<=0||t>rise+hold+settle)return 0;
            if(t<rise)return Mathf.SmoothStep(0,1,t/rise);
            return 1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-rise-hold)/settle));
        }
        public void Apply(float seconds,float intensity,float stimulus)
        {
            if(bones==null)return;
            if(!handles)handles=patient.GetComponent<EMSPatientHandling>();
            Episode.Apply(seconds,intensity,handles);
            float t=Mathf.Repeat(seconds,19.4f);
            float shift=Mathf.Max(Pulse(t,.7f,.85f,1.4f,2.3f),Pulse(t,9.1f,1.45f,.65f,3.25f));
            float faceBeat=Mathf.Max(Pulse(t,.48f,.24f,1.05f,1.75f),Pulse(t,8.92f,.36f,.9f,2.1f));
            GuardAmount=intensity*Mathf.Clamp01(.28f+.50f*shift+.52f*stimulus);
            WinceAmount=intensity*Mathf.Clamp01(.13f+.58f*faceBeat+.8f*stimulus+.65f*Episode.Heave);
            for(int i=0;i<bones.Length;i++)sampled[i]=bones[i].localRotation;
            if(face&&brow>=0){
                leftBase=leftLid>=0?face.GetBlendShapeWeight(leftLid):0;rightBase=rightLid>=0?face.GetBlendShapeWeight(rightLid):0;
                face.SetBlendShapeWeight(brow,100*WinceAmount);face.SetBlendShapeWeight(jaw,100*Episode.Jaw);
                if(lashLeft>=0){lashBaseL=lashes.GetBlendShapeWeight(lashLeft);lashes.SetBlendShapeWeight(lashLeft,Mathf.Lerp(lashBaseL,100,.64f*WinceAmount));}
                if(lashRight>=0){lashBaseR=lashes.GetBlendShapeWeight(lashRight);lashes.SetBlendShapeWeight(lashRight,Mathf.Lerp(lashBaseR,100,.52f*WinceAmount));}
                if(leftLid>=0)face.SetBlendShapeWeight(leftLid,Mathf.Lerp(leftBase,100,.64f*WinceAmount));
                if(rightLid>=0)face.SetBlendShapeWeight(rightLid,Mathf.Lerp(rightBase,100,.52f*WinceAmount));
            }
            // Forearm support turns about the actual elbow axis. Keep the distressed leg supported.
            if(!handles||!handles.IsPosed(shoulder))GuardArm();
            if(Episode.Support<.01f&&(!handles||!handles.IsPosed(brace))){
                var axis=Vector3.Cross(braceWrist.position-brace.position,patient.up);
                if(axis.sqrMagnitude>.00001f)brace.rotation=Quaternion.AngleAxis(3f*GuardAmount,axis)*brace.rotation;
            }
            float sign=side==".L"?1:-1;
            float glance=Pulse(t,.53f,.60f,.95f,2.1f)*(1-Episode.Support)*intensity;
            neck.rotation=Quaternion.AngleAxis(-4f*GuardAmount-9f*glance,patient.right)*neck.rotation;
            head.rotation=Quaternion.AngleAxis(-sign*(7f*GuardAmount+12f*glance)*(1-Episode.Support),patient.forward)*head.rotation;
            applied=true;
        }
        void GuardArm()
        {
            var reach=Vector3.Lerp(hip.position,knee.position,.36f)+patient.up*.108f;
            var lateral=Vector3.Project(shoulder.position-patient.position,patient.right).normalized;
            reach+=lateral*.084f;
            var target=Vector3.Lerp(wrist.position,reach,GuardAmount);
            var origin=shoulder.position;float a=Vector3.Distance(origin,elbow.position),b=Vector3.Distance(elbow.position,wrist.position);
            var dir=(target-origin).normalized;float d=Mathf.Clamp(Vector3.Distance(origin,target),Mathf.Abs(a-b)+.003f,a+b-.001f);
            var pole=Vector3.ProjectOnPlane(elbow.position-origin+.018f*patient.up+.013f*lateral,dir).normalized;
            float x=(a*a-b*b+d*d)/(2*d);var bend=origin+dir*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-origin,bend-origin)*shoulder.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,origin+dir*d-elbow.position)*elbow.rotation;
        }
        public void Remove()
        {
            if(!applied)return;
            for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=sampled[i];
            if(face&&brow>=0){face.SetBlendShapeWeight(brow,0);if(leftLid>=0)face.SetBlendShapeWeight(leftLid,leftBase);if(rightLid>=0)face.SetBlendShapeWeight(rightLid,rightBase);}
            if(lashes&&lashLeft>=0)lashes.SetBlendShapeWeight(lashLeft,lashBaseL);
            if(lashes&&lashRight>=0)lashes.SetBlendShapeWeight(lashRight,lashBaseR);
            if(face&&jaw>=0)face.SetBlendShapeWeight(jaw,0);
            Episode.Remove();applied=false;
        }
        public void Reset(){Remove();Episode?.Reset();}
        public void Dispose(){Remove();Episode?.Dispose();if(face&&expression&&face.sharedMesh==expression)face.sharedMesh=original;if(expression)Object.Destroy(expression);}
    }
}
