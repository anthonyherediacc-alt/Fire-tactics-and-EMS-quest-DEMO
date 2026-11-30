using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    // This actor uses a rest pose, procedural joint targets and contact constraints. No motion clip is sampled.
    public sealed class EMSProceduralDistress
    {
        readonly Transform patient,lowerChest,chest,neck,head,freeShoulder,freeElbow,freeWrist,guardShoulder;
        readonly Transform[] fingers,joints;
        readonly Quaternion[] neutral;
        readonly SkinnedMeshRenderer[] lids;
        readonly int[] leftBlink,rightBlink;
        readonly EMSTrainingController owner;
        EMSPatientHandling handling;
        float previous=-1;
        readonly float elbowRate, headRate;
        JointResponse trunkResponse, headResponse, elbowResponse;
        public float Recoil => Mathf.Clamp01(trunkResponse.Position);

        // Closed-form critical damping keeps pose and angular velocity continuous as the motor target changes.
        struct JointResponse
        {
            public float Position;
            float velocity;
            public void Step(float target,float rate,float dt,bool reset)
            {
                if(reset){Position=target;velocity=0;return;}
                float displacement=Position-target;
                float slope=velocity+rate*displacement;
                float attenuation=Mathf.Exp(-rate*dt);
                Position=target+(displacement+slope*dt)*attenuation;
                velocity=(velocity-rate*slope*dt)*attenuation;
            }
        }
        public bool Ready=>joints!=null;
        public EMSProceduralDistress(Transform body,Transform rig)
        {
            patient=body;var all=rig.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>System.Array.Find(all,b=>b.name==name);
            if(!Bone("Exposed femoral fragment"))return;
            owner=Object.FindFirstObjectByType<EMSTrainingController>();
            lowerChest=Bone("spine04");chest=Bone("spine02");neck=Bone("neck02");head=Bone("head");
            freeShoulder=Bone("upperarm01.R");freeElbow=Bone("lowerarm01.R");freeWrist=Bone("wrist.R");guardShoulder=Bone("upperarm01.L");
            if(!lowerChest||!chest||!neck||!head||!freeShoulder||!freeElbow||!freeWrist||!guardShoulder)return;
            // Effective simulation masses and restoring stiffnesses. Calculate inertia using this rig's dimensions.
            float forearmLength=Mathf.Clamp(Vector3.Distance(freeElbow.position,freeWrist.position),.20f,.35f);
            float forearmInertia=1.2f*forearmLength*forearmLength/3f;
            elbowRate=Mathf.Sqrt(28f/forearmInertia);
            float headLever=Mathf.Clamp(Vector3.Distance(neck.position,head.position),.09f,.16f);
            float headInertia=4.5f*(.4f*.09f*.09f+headLever*headLever);
            headRate=Mathf.Sqrt(29f/headInertia);
            var curl=new List<Transform>();
            foreach(var finger in all)if(finger.name.StartsWith("finger")&&finger.name.EndsWith(".L")&&(finger.name.Contains("-1.")||finger.name.Contains("-2.")))curl.Add(finger);
            fingers=curl.ToArray();
            var solved=new List<Transform>{lowerChest,chest,neck,head,freeShoulder,freeElbow,freeWrist,guardShoulder,Bone("lowerarm01.L"),Bone("wrist.L")};solved.AddRange(fingers);
            joints=solved.ToArray();neutral=new Quaternion[joints.Length];for(int i=0;i<joints.Length;i++)neutral[i]=joints[i].localRotation;
            var meshes=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);lids=System.Array.FindAll(meshes,m=>m.name=="AvatarHead"||m.name=="AvatarEyelashes");
            leftBlink=new int[lids.Length];rightBlink=new int[lids.Length];for(int i=0;i<lids.Length;i++){leftBlink[i]=lids[i].sharedMesh.GetBlendShapeIndex("eyeBlinkLeft");rightBlink[i]=lids[i].sharedMesh.GetBlendShapeIndex("eyeBlinkRight");}
        }
        static float Bell(float phase,float center,float width){float x=Mathf.Abs(phase-center)/width;return x<1?1-Mathf.SmoothStep(0,1,x):0;}
        public void Reset(){previous=-1;trunkResponse=default;headResponse=default;elbowResponse=default;}
        public void Apply(float time,float responsive,float stimulus,bool supported)
        {
            if(!handling)handling=patient.GetComponent<EMSPatientHandling>();
            for(int i=0;i<joints.Length;i++)if(joints[i])joints[i].localRotation=neutral[i];
            float seed=owner?(owner.Case.EncounterNumber%7)*.317f:0;
            var course=owner?.Case?.Trauma;
            float distress=responsive*(course!=null&&course.BleedingStopped?.48f:1);
            float t=time,interval=4.4f+.38f*Mathf.Sin(seed+.24f*t);
            float phase=Mathf.Repeat(t+.39f*Mathf.Sin(.89f*t+seed)+seed,interval)/interval;
            float alarm=Bell(phase,.34f,.095f)*(.44f+.16f*Mathf.Sin(.41f*t+seed));
            float target=distress*Mathf.Clamp01(alarm+stimulus);
            float dt=t-previous;
            bool reset=previous<0||dt<0||dt>.35f;
            bool armHeld=handling&&handling.IsPosed(freeElbow);
            trunkResponse.Step(target,target>trunkResponse.Position?25f:7.8f,dt,reset);
            float headTarget=supported?0:target;
            float armTarget=supported||armHeld?0:target;
            headResponse.Step(headTarget,headRate*(headTarget>headResponse.Position?1f:.46f),dt,reset||supported);
            elbowResponse.Step(armTarget,elbowRate*(armTarget>elbowResponse.Position?1f:.42f),dt,reset||armHeld||supported);
            previous=t;
            float rate=owner?owner.Case.Respirations:26;
            float breath=.5f-.5f*Mathf.Cos(2*Mathf.PI*(rate/60*t+.025f*Mathf.Sin(2.2f*t+seed)));
            float brace=supported?0:1;
            float snap=Recoil*brace;
            lowerChest.rotation=Quaternion.AngleAxis(-1.1f*breath*responsive-5.5f*snap,patient.right)*lowerChest.rotation;
            chest.rotation=Quaternion.AngleAxis(-1.6f*breath*responsive-11f*snap,patient.right)*Quaternion.AngleAxis(5*snap,patient.forward)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(-3.5f*breath*responsive-11*snap,patient.right)*neck.rotation;
            head.rotation=Quaternion.AngleAxis((3.6f*responsive+.8f)*Mathf.Sin(.92f*t+seed)*(1-.8f*(1-brace))+19*headResponse.Position,patient.forward)*head.rotation;
            if(brace>.01f&&!armHeld){
                var axis=Vector3.Cross(freeWrist.position-freeElbow.position,patient.up);
                freeElbow.rotation=Quaternion.AngleAxis(16*distress+34*elbowResponse.Position,axis)*freeElbow.rotation;
                freeShoulder.rotation=Quaternion.AngleAxis(6*snap,patient.forward)*freeShoulder.rotation;
            }
            if(!handling||!handling.IsPosed(guardShoulder)){
                foreach(var finger in fingers)finger.localRotation*=Quaternion.AngleAxis(4*distress+10*snap,Vector3.right);
            }
            float cycle=Mathf.Repeat(t+.08f*Mathf.Sin(t*.8f+seed),3.72f);
            float blink=100*Bell(cycle,2.76f,.18f);
            for(int i=0;i<lids.Length;i++){
                if(leftBlink[i]>=0)lids[i].SetBlendShapeWeight(leftBlink[i],Mathf.Max(blink,snap*67));
                if(rightBlink[i]>=0)lids[i].SetBlendShapeWeight(rightBlink[i],Mathf.Max(blink,snap*57));
            }
        }
    }
}
