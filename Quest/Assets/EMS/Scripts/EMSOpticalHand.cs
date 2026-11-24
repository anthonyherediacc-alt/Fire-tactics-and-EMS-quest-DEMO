using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EMS.Training
{
    // Optical hands and Touch share the same XRI targets and tool code.
    [DefaultExecutionOrder(-31000)]
    public sealed class EMSOpticalHand : MonoBehaviour
    {
        public bool Optical {get;private set;}
        public bool AimValid {get;private set;}
        public bool Pinching {get;private set;}
        public bool Grabbing {get;private set;}
        public bool PinchDown {get;private set;}
        public bool PinchUp {get;private set;}
        public bool GrabDown {get;private set;}
        public float PinchStrength {get;private set;}
        public float Curl {get;private set;}
        EMSQuestInteraction owner;
        bool left,ready;
        Transform grip,aim;
        XRDirectInteractor direct;
        XRRayInteractor ray;
        TrackedPoseDriver gripDriver,aimDriver;
        XRInputButtonReader originalGrab,originalUse,originalClick;
        sealed class Gesture : IXRInputButtonReader
        {
            public readonly XRInputButtonReader Reader=new XRInputButtonReader();
            bool pressed;int down=-1,up=-1;float value;
            public Gesture(){Reader.bypass=this;}
            public void Set(bool active,float strength){
                if(active!=pressed){if(active)down=Time.frameCount;else up=Time.frameCount;}
                pressed=active;value=strength;
            }
            public bool ReadIsPerformed()=>pressed;
            public bool ReadWasPerformedThisFrame()=>down==Time.frameCount;
            public bool ReadWasCompletedThisFrame()=>up==Time.frameCount;
            public float ReadValue()=>value;
            public bool TryReadValue(out float result){result=value;return true;}
        }
        readonly Gesture grasp=new Gesture(),use=new Gesture(),click=new Gesture();
        Vector3 offset;
        GameObject skeleton;

        public void Bind(EMSQuestInteraction controls,bool isLeft,Transform palm,XRDirectInteractor near,XRRayInteractor pointer)
        {
            owner=controls;left=isLeft;grip=palm;direct=near;ray=pointer;aim=pointer.transform;
            gripDriver=grip.GetComponent<TrackedPoseDriver>();aimDriver=aim.GetComponent<TrackedPoseDriver>();offset=direct.transform.localPosition;
        }
        static bool Joint(XRHand h,XRHandJointID id,out Pose p)=>h.GetJoint(id).TryGetPose(out p);
        static float Finger(Pose wrist,Pose baseJoint,Pose tip)
        {
            var forward=(baseJoint.position-wrist.position).normalized;var digit=(tip.position-baseJoint.position).normalized;
            return Mathf.InverseLerp(.76f,-.28f,Vector3.Dot(forward,digit));
        }
        void Update()
        {
            if(!owner)return;
            var sub=HandTracking.subsystem;
            var controller=left?XRController.leftHand:XRController.rightHand;
            if(!owner.HasFocus||sub==null||!sub.running||(controller!=null&&controller.isTracked.isPressed)){Lose();return;}
            var hand=left?sub.leftHand:sub.rightHand;
            if(!hand.isTracked||!Joint(hand,XRHandJointID.Palm,out var palm)||!Joint(hand,XRHandJointID.Wrist,out var wrist)
                ||!Joint(hand,XRHandJointID.MiddleProximal,out var middle)||!Joint(hand,XRHandJointID.MiddleTip,out var mt)
                ||!Joint(hand,XRHandJointID.RingProximal,out var ring)||!Joint(hand,XRHandJointID.RingTip,out var rt)){Lose();return;}
            var native=left?MetaAimHand.left:MetaAimHand.right;
            var flags=native!=null?(MetaAimFlags)native.aimFlags.ReadValue():0;
            if((flags&(MetaAimFlags.SystemGesture|MetaAimFlags.MenuPressed))!=0){Lose();return;}
            bool valid=native!=null&&native.isTracked.isPressed&&(flags&MetaAimFlags.Valid)!=0;
            Pose pointer=valid?new Pose(native.devicePosition.ReadValue(),native.deviceRotation.ReadValue()):default;
            float pinch=valid?native.pinchStrengthIndex.ReadValue():0;
            if(!valid&&Joint(hand,XRHandJointID.ThumbTip,out var thumb)&&Joint(hand,XRHandJointID.IndexTip,out var index))
                pinch=Mathf.InverseLerp(.046f,.016f,Vector3.Distance(thumb.position,index.position));
            SetSample(palm,pointer,valid,pinch,(Finger(wrist,middle,mt)+Finger(wrist,ring,rt))*.5f);
        }
        void Switch(bool optical)
        {
            if(Optical==optical)return;
            if(direct.hasSelection)direct.interactionManager.CancelInteractorSelection((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)direct);
            ray.enabled=false;direct.enabled=false;
            if(optical){
                originalGrab=direct.selectInput;originalUse=direct.activateInput;originalClick=ray.uiPressInput;
                direct.selectInput=grasp.Reader;direct.activateInput=use.Reader;ray.uiPressInput=click.Reader;
            }else{direct.selectInput=originalGrab;direct.activateInput=originalUse;ray.uiPressInput=originalClick;}
            Optical=optical;ready=false;direct.transform.localPosition=optical?Vector3.zero:offset;
            gripDriver.enabled=!optical;aimDriver.enabled=!optical;
            if(optical&&!skeleton){
                var prefab=Resources.Load<GameObject>("ArticulatedHands/"+(left?"Left":"Right")+" Hand Tracking");
                if(prefab){skeleton=Instantiate(prefab,grip.parent,false);
                    var material=Resources.Load<Material>("Materials/OccludedEquipment");
                    if(material)foreach(var skin in skeleton.GetComponentsInChildren<SkinnedMeshRenderer>(true))skin.sharedMaterial=material;}
            }
            if(skeleton)skeleton.SetActive(optical&&owner.DrawOpticalMesh);
        }
        void SetSample(Pose palm,Pose pointer,bool valid,float pinch,float curl)
        {
            Switch(true);grip.SetLocalPositionAndRotation(palm.position,palm.rotation);
            AimValid=valid;if(valid)aim.SetLocalPositionAndRotation(pointer.position,pointer.rotation);
            if(skeleton&&skeleton.activeSelf!=owner.DrawOpticalMesh)skeleton.SetActive(owner.DrawOpticalMesh);
            if(!ready)ready=pinch<.38f&&curl<.42f;
            PinchStrength=ready?pinch:0;Curl=ready?curl:0;
            bool wasPinch=Pinching,wasGrab=Grabbing;
            Pinching=PinchStrength>(wasPinch?.48f:.76f);
            float strength=Mathf.Max(Curl,PinchStrength);
            Grabbing=strength>(wasGrab?.40f:.69f);
            PinchDown=Pinching&&!wasPinch;PinchUp=!Pinching&&wasPinch;GrabDown=Grabbing&&!wasGrab;
            bool menu=valid&&ray.enabled&&ray.TryGetCurrentUIRaycastResult(out var hit)&&hit.gameObject.GetComponentInParent<UnityEngine.UI.Selectable>();
            // A ray pinch on a button wins over incidental proximity; a deliberate fist remains a direct grab.
            bool menuPinch=menu&&!direct.hasSelection&&Curl<.55f;
            grasp.Set(Grabbing&&!menuPinch,strength);
            // A pinch that picks a tool up must not also operate its switch.
            use.Set(Pinching&&direct.hasSelection&&!pinchGrab,PinchStrength);
            if(!Pinching)pinchGrab=false;
            if(PinchDown&&!direct.hasSelection)pinchGrab=true;
            click.Set(AimValid&&Pinching&&!direct.hasSelection&&(menuPinch||!(direct.enabled&&direct.hasHover)),PinchStrength);
        }
        bool pinchGrab;
        public float HeldSqueeze=>pinchGrab?Curl:PinchStrength;
        void Lose()
        {
            if(!Optical)return;
            grasp.Set(false,0);use.Set(false,0);click.Set(false,0);
            Pinching=Grabbing=PinchDown=PinchUp=GrabDown=AimValid=pinchGrab=false;PinchStrength=Curl=0;Switch(false);
        }
        void OnDisable(){Lose();}
        void OnDestroy(){if(skeleton)Destroy(skeleton);}
    }
}
