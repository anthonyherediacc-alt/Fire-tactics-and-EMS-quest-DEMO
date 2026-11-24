using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace EMS.Training
{
    // Two-bone constrained posing layers over native animation. Never translates the patient anchor.
    [DefaultExecutionOrder(450)]
    public sealed class EMSPatientHandling : MonoBehaviour
    {
        sealed class Limb
        {
            public Transform Root,Mid,End,Handle;
            public XRGrabInteractable Grab;
            public float A,B,Fraction;
            public CapsuleCollider Upper,Lower;
            public LineRenderer Cue;
            public Transform Hand;
            public Vector3 Target,Pole,LastSolved,Offset;
            public bool Posed,Leg,UpperGrip,MovementNoted;
            public Vector3 StartContact;
        }
        sealed class Segment { public Transform A,B,Proxy;public Rigidbody Body;public CapsuleCollider Collider;public float Radius; }
        readonly List<Limb> limbs=new List<Limb>();
        readonly List<Segment> segments=new List<Segment>();
        EMSTrainingController owner;
        Transform physicsRoot;
        int encounter=-1;
        public int LimbCount=>limbs.Count;
        public bool IsPosed(Transform bone){foreach(var l in limbs)if(l.Posed&&(bone==l.Root||bone==l.Mid||bone==l.End))return true;return false;}
        public int CollisionSegmentCount=>segments.Count;
        public IReadOnlyList<XRGrabInteractable> Handles=>limbs.Select(l=>l.Grab).ToArray();
        public void Initialize(EMSTrainingController c)
        {
            owner=c;physicsRoot=new GameObject("Patient interaction physics").transform;
            var bones=c.patient.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>bones.FirstOrDefault(t=>t.name==name);
            foreach(var side in new[]{".L",".R"})
            {
                var wrist=Bone("wrist"+side)??Bone("lowerarm02"+side)?.GetChild(0);
                AddLimb(Bone("upperarm01"+side),Bone("lowerarm01"+side),wrist,false);
                AddLimb(Bone("upperleg01"+side),Bone("lowerleg01"+side),Bone("foot"+side),true);
            }
            AddSegment(Bone("spine05"),Bone("spine01"),.14f);
            AddSegment(Bone("neck03"),Bone("head"),.09f);
            foreach(var l in limbs){AddSegment(l.Root,l.Mid,l.Leg?.065f:.042f);AddSegment(l.Mid,l.End,l.Leg?.055f:.035f);}
            // Original template tap shapes are query affordances. Exclude them from solid response.
            foreach(var col in owner.patient.GetComponentsInChildren<Collider>(true))
                if(col.GetComponent<EMSPatientTapTarget>())col.isTrigger=true;
        }
        void AddLimb(Transform root,Transform mid,Transform end,bool leg)
        {
            if(!root||!mid||!end){Debug.LogError("Missing limb chain for patient manipulation");return;}
            var g=new GameObject((leg?"Ankle":"Wrist")+" grip "+end.name);g.transform.SetParent(physicsRoot,false);g.transform.SetPositionAndRotation(end.position,end.rotation);
            g.SetActive(false);
            var sphere=g.AddComponent<SphereCollider>();sphere.radius=leg?.084f:.066f;sphere.isTrigger=true;
            var upper=GrabVolume(g.transform,"Upper limb",leg?.078f:.047f);
            var lower=GrabVolume(g.transform,"Lower limb",leg?.059f:.042f);
            var rb=g.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            var grab=g.AddComponent<XRGrabInteractable>();grab.interactionLayers=1<<2;
            grab.movementType=XRBaseInteractable.MovementType.Kinematic;grab.useDynamicAttach=true;
            grab.trackPosition=false;grab.trackRotation=false;grab.throwOnDetach=false;
            // XRI's implicit collider discovery specifically discards trigger volumes.
            grab.colliders.Add(sphere);grab.colliders.Add(upper);grab.colliders.Add(lower);
            var cue=new GameObject("Contact arc").AddComponent<LineRenderer>();cue.transform.SetParent(g.transform,false);
            cue.sharedMaterial=Resources.Load<Material>("Materials/QuestRay");cue.widthMultiplier=.003f;cue.positionCount=13;
            cue.startColor=cue.endColor=new Color(.42f,.94f,.85f);cue.enabled=false;
            var limb=new Limb{Root=root,Mid=mid,End=end,Handle=g.transform,Grab=grab,Cue=cue,Upper=upper,Lower=lower,Leg=leg,A=Vector3.Distance(root.position,mid.position),B=Vector3.Distance(mid.position,end.position)};
            grab.selectFilters.Add(new XRSelectFilterDelegate((hand,_)=>grab.isSelected||!TouchingTool(hand)));
            grab.selectEntered.AddListener(args=>BeginHold(limb,args.interactorObject.transform));
            grab.selectExited.AddListener(_=>{limb.Hand=null;limb.Target=limb.LastSolved;owner.Case.Record("virtual-limb-release",end.name+" positioned");});
            UpdateVolumes(limb);g.SetActive(true);
            limbs.Add(limb);
        }
        static bool TouchingTool(IXRSelectInteractor interactor)
        {
            if(!(interactor is XRBaseInteractor hand))return false;
            foreach(var target in hand.interactablesHovered){
                if(!(target is XRBaseInteractable part)||!part.GetComponentInParent<EMSPhysicalTool>())continue;
                var tool=part.GetComponentInParent<EMSPhysicalTool>();
                if(tool.Attached && tool.Kind==EMSProp.BloodPressureCuff && (hand.transform.position-tool.transform.position).sqrMagnitude<.087f*.087f)return true;
                foreach(var col in part.colliders)
                    if(col&&col.enabled&&(col.ClosestPoint(hand.transform.position)-hand.transform.position).sqrMagnitude<.035f*.035f)return true;
            }
            return false;
        }
        static CapsuleCollider GrabVolume(Transform parent,string name,float radius)
        {
            var part=new GameObject(name);part.transform.SetParent(parent,false);
            var collider=part.AddComponent<CapsuleCollider>();collider.radius=radius;collider.isTrigger=true;
            return collider;
        }
        static void PlaceVolume(CapsuleCollider c,Vector3 a,Vector3 b)
        {
            c.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,(b-a).normalized));
            c.height=Mathf.Max(2*c.radius,Vector3.Distance(a,b)+c.radius);
        }
        void UpdateVolumes(Limb l)
        {
            l.Handle.SetPositionAndRotation(l.End.position,l.End.rotation);
            PlaceVolume(l.Upper,Vector3.Lerp(l.Root.position,l.Mid.position,.22f),l.Mid.position);
            PlaceVolume(l.Lower,l.Mid.position,l.End.position);
        }
        static Vector3 Contact(Vector3 a,Vector3 b,Vector3 p,float min,out float fraction)
        {
            var d=b-a;fraction=Mathf.Clamp(Vector3.Dot(p-a,d)/Mathf.Max(d.sqrMagnitude,.00001f),min,1);
            return a+d*fraction;
        }
        static Vector3 Locate(Limb l,Vector3 point,out bool upper,out float fraction)
        {
            var a=Contact(l.Root.position,l.Mid.position,point,.22f,out var fa);
            var b=Contact(l.Mid.position,l.End.position,point,.18f,out var fb);
            upper=(a-point).sqrMagnitude<(b-point).sqrMagnitude;
            fraction=upper?fa:fb;return upper?a:b;
        }
        void BeginHold(Limb l,Transform hand)
        {
            var contact=Locate(l,hand.position,out l.UpperGrip,out l.Fraction);
            l.Hand=hand;l.Posed=true;l.Offset=owner.patient.InverseTransformVector(contact-hand.position);
            l.StartContact=l.Target=l.LastSolved=owner.patient.InverseTransformPoint(contact);
            l.MovementNoted=false;
            var pole=Vector3.ProjectOnPlane(l.Mid.position-l.Root.position,(l.End.position-l.Root.position).normalized);
            l.Pole=owner.patient.InverseTransformDirection(pole.sqrMagnitude>.0001f?pole.normalized:owner.patient.up);
            var node=hand.name.Contains("Left")?UnityEngine.XR.XRNode.LeftHand:UnityEngine.XR.XRNode.RightHand;
            var device=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);if(device.isValid)device.SendHapticImpulse(0,.19f,.045f);
            owner.Case.Record("virtual-limb-grab",l.End.name+(l.UpperGrip?" upper segment":" lower segment"));
        }
        void HoverCue(Limb l,bool active)
        {
            var hand=active&&l.Grab.isHovered&&!l.Grab.isSelected?l.Grab.interactorsHovering[0] as XRBaseInteractor:null;
            l.Cue.enabled=hand&&!hand.hasSelection&&!TouchingTool(hand);
            if(!l.Cue.enabled)return;
            var centre=Locate(l,hand.transform.position,out bool upper,out _);
            var axis=(upper?l.Mid.position-l.Root.position:l.End.position-l.Mid.position).normalized;
            var toward=Vector3.ProjectOnPlane(hand.transform.position-centre,axis);
            if(toward.sqrMagnitude<.00001f)toward=Vector3.ProjectOnPlane(owner.patient.up,axis);
            var radius=upper?l.Upper.radius:l.Lower.radius;
            for(int i=0;i<13;i++)l.Cue.SetPosition(i,centre+Quaternion.AngleAxis(-48+8*i,axis)*toward.normalized*(radius+.005f));
        }
        void AddSegment(Transform a,Transform b,float radius)
        {
            if(!a||!b)return;var g=new GameObject("Patient collision "+a.name);g.transform.SetParent(physicsRoot,false);
            var c=g.AddComponent<CapsuleCollider>();c.direction=1;c.radius=radius;
            var body=g.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;body.interpolation=RigidbodyInterpolation.Interpolate;
            segments.Add(new Segment{A=a,B=b,Proxy=g.transform,Body=body,Collider=c,Radius=radius});
        }
        public void ClearPose()
        {
            foreach(var l in limbs){
                if(l.Grab.isSelected)l.Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)l.Grab);
                l.Hand=null;l.Posed=false;
            }
            encounter=owner.Case.EncounterNumber;
        }
        void LateUpdate()
        {
            if(!owner)return;
            bool visible=owner.Calibrated&&!owner.Placement.Editing;physicsRoot.gameObject.SetActive(visible);if(!visible)return;
            bool active=owner.QuestControls&&owner.QuestControls.CanHandlePatient&&!owner.StationInputBlocked;
            if(encounter!=owner.Case.EncounterNumber){
                ClearPose();
            }
            foreach(var l in limbs)
            {
                if(!active&&l.Grab.isSelected)l.Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)l.Grab);
                l.Grab.enabled=active;
                if(l.Hand)l.Target=owner.patient.InverseTransformPoint(l.Hand.position)+l.Offset;
                if(l.Posed)Solve(l,owner.patient.TransformPoint(l.Target));
                if(l.Hand&&l.Leg&&!l.MovementNoted&&owner.Case.Running&&owner.wound&&owner.wound.IsChildOf(l.Root)&&(l.LastSolved-l.StartContact).sqrMagnitude>.065f*.065f){
                    l.MovementNoted=true;owner.ReactToPatientContact(EMSDemoReaction.LimbMovement);
                }
                UpdateVolumes(l);HoverCue(l,active);
            }
        }
        void Solve(Limb l,Vector3 target)
        {
            var local=owner.patient.InverseTransformPoint(target);local.y=Mathf.Max(l.Leg?.065f:.04f,local.y);target=owner.patient.TransformPoint(local);
            var origin=l.Root.position;var v=target-origin;
            if(l.UpperGrip){
                if(v.sqrMagnitude>.00001f)l.Root.rotation=Quaternion.FromToRotation(l.Mid.position-origin,v)*l.Root.rotation;
                l.LastSolved=owner.patient.InverseTransformPoint(Vector3.Lerp(origin,l.Mid.position,l.Fraction));return;
            }
            float lower=l.B*l.Fraction;
            float d=Mathf.Clamp(v.magnitude,Mathf.Abs(l.A-lower)+.002f,l.A+lower-.0005f);
            var dir=v.sqrMagnitude>.00001f?v.normalized:(l.End.position-origin).normalized;
            var resting=(l.End.position-origin).normalized;
            float cone=l.Leg?95:140;dir=Vector3.RotateTowards(resting,dir,cone*Mathf.Deg2Rad,0);
            target=origin+dir*d;
            var pole=Vector3.ProjectOnPlane(owner.patient.TransformDirection(l.Pole),dir).normalized;
            if(pole.sqrMagnitude<.01f)pole=Vector3.ProjectOnPlane(owner.patient.up,dir).normalized;
            float x=(l.A*l.A-lower*lower+d*d)/(2*d),y=Mathf.Sqrt(Mathf.Max(0,l.A*l.A-x*x));
            var elbow=origin+dir*x+pole*y;
            l.Root.rotation=Quaternion.FromToRotation(l.Mid.position-origin,elbow-origin)*l.Root.rotation;
            l.Mid.rotation=Quaternion.FromToRotation(l.End.position-l.Mid.position,target-l.Mid.position)*l.Mid.rotation;
            l.LastSolved=owner.patient.InverseTransformPoint(Vector3.Lerp(l.Mid.position,l.End.position,l.Fraction));
        }
        void FixedUpdate()
        {
            if(!owner||!owner.Calibrated)return;
            foreach(var s in segments)
            {
                var d=s.B.position-s.A.position;s.Collider.height=Mathf.Max(s.Radius*2,d.magnitude+s.Radius);
                s.Body.MovePosition((s.A.position+s.B.position)*.5f);s.Body.MoveRotation(Quaternion.FromToRotation(Vector3.up,d.normalized));
            }
        }
        void OnDestroy(){if(physicsRoot)Destroy(physicsRoot.gameObject);}
    }
}
