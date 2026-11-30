using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.OpenXR.Features.Meta;
using Unity.XR.CoreUtils;

namespace EMS.Training
{
    // Uses native XR rays for the world canvas. Patient inspection never implies care.
    [DefaultExecutionOrder(200)]
    public sealed class EMSQuestInteraction:MonoBehaviour
    {
        sealed class Hand
        {
            public GameObject root;
            public GameObject grip;
            public XRRayInteractor ray;
            public XRDirectInteractor direct;
            public bool directReady;
            public EMSOpticalHand optical;
            public bool TriggerHeld=>optical.Optical?optical.Pinching:trigger.IsPressed();
            public bool TriggerDown=>optical.Optical?optical.PinchDown:trigger.WasPressedThisFrame();
            public bool TriggerUp=>optical.Optical?optical.PinchUp:trigger.WasReleasedThisFrame();
            public bool GripHeld=>optical.Optical?optical.Grabbing:move.IsPressed();
            public bool GripDown=>optical.Optical?optical.GrabDown:move.WasPressedThisFrame();
            public bool Aiming=>!optical.Optical||optical.AimValid;
            public InputAction trigger,recall,tracked,trackingState,move,stick,primary;
            public bool patientPress;
            public float pressedAt;
            public Quaternion pressedRotation;
        }
        readonly List<Hand> hands=new List<Hand>();
        readonly List<InputAction> actions=new List<InputAction>();
        EMSTrainingController owner;
        EMSWorldInterface station;
        XRUIInputModule ui;
        EMSQuestRoom room;
        int releasedFrame;
        Transform activeHand;
        Hand movingHand;
        Hand placementHand;
        EMSPanelHandle movingPanel;
        public StationLocomotion Walking {get;private set;}
        public bool MovingPanel=>movingPanel&&movingPanel.Moving;
#if UNITY_EDITOR
        public bool? TrackingForTests;
#endif
        public bool InputBlocked {get;private set;}
        public bool HasFocus {get;private set;}=true;
        public bool DrawOpticalMesh=>owner&&owner.PracticeEnvironment&&owner.PracticeEnvironment.WarehouseEnabled;
        public bool BareHandsActive=>hands.Exists(h=>h.optical&&h.optical.Optical);
        public bool CanHandlePatient=>HasFocus&&!InputBlocked&&owner.Calibrated&&owner.Case.Dock3.Bedside&&!owner.Placement.Editing&&
            (!owner.QuestTools||!owner.QuestTools.ReviewOpen)&&(owner.Case.Running||owner.Case.Elapsed<=0f);
        public string FloorMessage=>room?room.Message:"Loading room setup.";
        public IReadOnlyList<XRRayInteractor> Rays {get {var list=new List<XRRayInteractor>();foreach(var h in hands)list.Add(h.ray);return list;}}
        InputAction Action(string name,InputActionType type,string binding)
        {var a=new InputAction(name,type,binding);a.Enable();actions.Add(a);return a;}
        public void Initialize(EMSTrainingController controller,EMSWorldInterface world)
        {
            owner=controller;station=world;room=owner.GetComponent<EMSQuestRoom>();
            var eventSystem=EventSystem.current;
            var old=eventSystem.GetComponent<InputSystemUIInputModule>();if(old)old.enabled=false;
            ui=eventSystem.GetComponent<XRUIInputModule>()??eventSystem.gameObject.AddComponent<XRUIInputModule>();
            ui.enableXRInput=true;ui.enableMouseInput=false;ui.enableTouchInput=false;ui.enableGamepadInput=false;
            var oldRaycaster=station.GetComponent<UnityEngine.UI.GraphicRaycaster>();if(oldRaycaster)oldRaycaster.enabled=false;
            station.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            if(!FindAnyObjectByType<XRInteractionManager>())new GameObject("Quest interaction manager").AddComponent<XRInteractionManager>();
            Walking=new StationLocomotion(owner);
            CreateHand("RightHand",Walking.TrackingSpace);
            CreateHand("LeftHand",Walking.TrackingSpace);

        }
        void CreateHand(string usage,Transform parent)
        {
            var hand=new Hand();hand.root=new GameObject("Quest "+usage+" ray");hand.root.SetActive(false);hand.root.transform.SetParent(parent,false);
            string device="<XRController>{"+usage+"}/";
            var pose=hand.root.AddComponent<TrackedPoseDriver>();
            pose.positionInput=new InputActionProperty(Action(usage+" aim position",InputActionType.Value,device+"pointerPosition"));
            pose.rotationInput=new InputActionProperty(Action(usage+" aim rotation",InputActionType.Value,device+"pointerRotation"));
            hand.trackingState=Action(usage+" tracking state",InputActionType.Value,device+"trackingState");
            pose.trackingStateInput=new InputActionProperty(hand.trackingState);
            hand.grip=new GameObject("Quest "+usage+" tool grip");hand.grip.transform.SetParent(parent,false);
            var gripPose=hand.grip.AddComponent<TrackedPoseDriver>();
            gripPose.positionInput=new InputActionProperty(Action(usage+" grip position",InputActionType.Value,device+"devicePosition"));
            gripPose.rotationInput=new InputActionProperty(Action(usage+" grip rotation",InputActionType.Value,device+"deviceRotation"));
            gripPose.trackingStateInput=new InputActionProperty(hand.trackingState);
            hand.tracked=Action(usage+" tracked",InputActionType.Button,device+"isTracked");
            hand.trigger=Action(usage+" trigger",InputActionType.Button,device+"triggerPressed");
            hand.move=Action(usage+" move panel",InputActionType.Button,device+"gripPressed");
            hand.stick=Action(usage+" panel distance",InputActionType.Value,device+"primary2DAxis");
            hand.recall=Action(usage+" recall",InputActionType.Button,device+"secondaryButton");
            hand.primary=Action(usage+" primary help suppression",InputActionType.Button,device+"primaryButton");
            var near=new GameObject("Quest "+usage+" direct hand");near.SetActive(false);near.transform.SetParent(hand.grip.transform,false);near.transform.localPosition=new Vector3(0,-.015f,.055f);
            var nearShape=near.AddComponent<SphereCollider>();nearShape.radius=.065f;nearShape.isTrigger=true;
            var body=near.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            hand.direct=near.AddComponent<XRDirectInteractor>();hand.direct.interactionLayers=1<<2;
            hand.direct.selectActionTrigger=XRBaseInputInteractor.InputTriggerType.State;
            var grabInput=new XRInputButtonReader(usage+" grasp",inputSourceMode:XRInputButtonReader.InputSourceMode.InputAction);
            grabInput.inputActionPerformed.AddBinding(device+"gripPressed");grabInput.inputActionValue.AddBinding(device+"grip");hand.direct.selectInput=grabInput;
            var useInput=new XRInputButtonReader(usage+" use",inputSourceMode:XRInputButtonReader.InputSourceMode.InputAction);
            useInput.inputActionPerformed.AddBinding(device+"triggerPressed");useInput.inputActionValue.AddBinding(device+"trigger");hand.direct.activateInput=useInput;
            near.SetActive(true);
            hand.grip.AddComponent<EMSControllerHands>().Initialize(owner,usage=="LeftHand");
            hand.ray=hand.root.AddComponent<XRRayInteractor>();hand.ray.enableUIInteraction=true;hand.ray.maxRaycastDistance=6;
            hand.ray.raycastTriggerInteraction=QueryTriggerInteraction.Collide;
            hand.ray.selectInput=new XRInputButtonReader(inputSourceMode:XRInputButtonReader.InputSourceMode.Unused);
            var press=new XRInputButtonReader(usage+" UI press",inputSourceMode:XRInputButtonReader.InputSourceMode.InputAction);
            press.inputActionPerformed.AddBinding(device+"triggerPressed");press.inputActionValue.AddBinding(device+"trigger");hand.ray.uiPressInput=press;
            var line=hand.root.AddComponent<LineRenderer>();line.sharedMaterial=Resources.Load<Material>("Materials/QuestRay");
            line.widthMultiplier=.0025f;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var visual=hand.root.AddComponent<XRInteractorLineVisual>();visual.lineWidth=.0025f;visual.lineLength=6;
            hand.optical=hand.grip.AddComponent<EMSOpticalHand>();
            hand.optical.Bind(this,usage=="LeftHand",hand.grip.transform,hand.direct,hand.ray);
            hand.grip.GetComponent<EMSControllerHands>().BindOptical(hand.optical);
            hands.Add(hand);hand.root.SetActive(true);
            var help=new GameObject("Quest "+usage+" contextual help");help.transform.SetParent(hand.grip.transform,false);
            help.AddComponent<EMSControllerHelp>().Initialize(owner,hand.grip.transform,usage=="LeftHand");
        }
        public bool CanShowControllerHelp(Transform grip)
        {
            if(!enabled||!HasFocus||InputBlocked||MovingPanel||!owner)return false;
            if(owner.QuestTools&&(owner.QuestTools.Busy||(owner.Case.Running&&owner.QuestTools.Selected!=EMSAssessmentTool.Inspect)))return false;
            Hand best=null;float score=-1;var head=owner.viewCamera.transform;
            foreach(var hand in hands)
            {
                if(hand.trigger.IsPressed()||hand.move.IsPressed()||hand.recall.IsPressed()||hand.primary.IsPressed()||hand.stick.ReadValue<Vector2>().sqrMagnitude>.025f)return false;
                if(hand.ray&&hand.ray.TryGetCurrentUIRaycastResult(out _))return false;
                if(!Tracked(hand)||hand.optical.Optical)continue;
                float dot=Vector3.Dot(head.forward,(hand.grip.transform.position-head.position).normalized);
                if(dot>score){score=dot;best=hand;}
            }
            return best!=null&&best.grip.transform==grip;
        }
        void LateUpdate()
        {
            if(!owner)return;
            bool held=false,recall=false,triggerActive=false;
            foreach(var hand in hands){held|=hand.TriggerHeld||hand.GripHeld;triggerActive|=hand.TriggerHeld||hand.TriggerUp;recall|=hand.recall.WasPressedThisFrame();}
            if(Keyboard.current!=null&&Keyboard.current.rKey.wasPressedThisFrame)recall=true;
            if(recall)Recall();
            if(MovingPanel)
            {
                if(!HasFocus||!Tracked(movingHand)||!movingHand.GripHeld)EndPanelMove();
                else movingPanel.Move(movingHand.stick.ReadValue<Vector2>().y);
            }
            if(InputBlocked)
            {
                if(owner.QuestTools)owner.QuestTools.SetControllerValidity(false);
                if(held)releasedFrame=0;
                else if(releasedFrame==0)releasedFrame=Time.frameCount;
                else if(Time.frameCount-releasedFrame>=2&&HasFocus&&!MovingPanel){InputBlocked=false;ui.enabled=true;foreach(var h in hands)h.ray.enableUIInteraction=true;}
                return;
            }
            if(owner.Approach)
            {
                Vector2 Axis(Hand h)=>Tracked(h)&&!h.optical.Optical&&!h.ray.TryGetCurrentUIRaycastResult(out _)?h.stick.ReadValue<Vector2>():Vector2.zero;
                Walking.Step(Axis(hands[1]),Axis(hands[0]).x,Time.unscaledDeltaTime);
            }
            bool previewUpdated=false;
            foreach(var h in hands)if(Tracked(h)&&(h.TriggerDown||(owner.Placement.Editing&&h.stick.ReadValue<Vector2>().sqrMagnitude>.09f)))placementHand=h;
            if(placementHand==null||!Tracked(placementHand))placementHand=hands.Find(Tracked);
            foreach(var hand in hands)
            {
                bool tracked=Tracked(hand);
                hand.ray.enabled=tracked&&hand.Aiming&&HasFocus;
                bool directAllowed=tracked&&CanHandlePatient;
                if(!directAllowed)hand.directReady=false;else if(!hand.GripHeld)hand.directReady=true;
                hand.direct.enabled=directAllowed&&hand.directReady;
                if(!tracked||!HasFocus){hand.patientPress=false;if(activeHand==hand.root.transform){activeHand=null;if(owner.QuestTools){owner.QuestTools.SetControllerValidity(false);owner.QuestTools.SetHeldRay(null);}}continue;}
                bool overUI=hand.ray.TryGetCurrentUIRaycastResult(out var uiHit);
                if(hand.direct.hasSelection){hand.patientPress=false;hand.ray.enableUIInteraction=false;continue;}
                hand.ray.enableUIInteraction=true;
                if(!triggerActive&&!hand.direct.hasHover&&hand.GripDown&&overUI)
                {
                    var handle=uiHit.gameObject.GetComponentInParent<EMSPanelHandle>();
                    if(handle&&handle.BeginMove(hand.root.transform))
                    {
                        movingHand=hand;movingPanel=handle;BlockInput();
                        if(owner.QuestTools){owner.QuestTools.Cancel("Panel repositioned");owner.QuestTools.SetControllerValidity(false);}
                        return;
                    }
                }
                var ray=new Ray(hand.root.transform.position,hand.root.transform.forward);
                if(hand.Aiming&&owner.Placement.Editing&&hand==placementHand&&room&&room.CanPreview&&!overUI&&!previewUpdated)
                {float turn=hand.stick.ReadValue<Vector2>().x;if(Mathf.Abs(turn)>.25f)owner.Placement.Heading+=turn*60*Time.unscaledDeltaTime;owner.Placement.PreviewRay(ray);previewUpdated=true;}
                if(hand.Aiming&&owner.Placement.Editing&&!overUI&&hand.TriggerDown)
                {
                    owner.Placement.PreviewRay(ray);
                    if(owner.Placement.CanPlace){owner.Placement.Confirm();BlockInput();return;}
                    hand.patientPress=false;continue;
                }
                if(owner.Case.Dock3.Active && !owner.Case.Dock3.Bedside)
                {
                    hand.patientPress=false;
                    if(hand.Aiming && !overUI && owner.DockFire)
                    {
                        if(!owner.Case.Dock3.AtIncident){ if(hand.TriggerDown)owner.Approach.PointAtStop(ray); }
                        else if(hand.TriggerHeld) owner.DockFire.Spray(ray);
                        else if(hand==placementHand) owner.DockFire.Aim(ray);
                    }
                    continue;
                }
                if(owner.QuestTools&&(hand.TriggerDown||!activeHand)){activeHand=hand.root.transform;owner.QuestTools.SetHeldRay(hand.grip.transform);}
                if(owner.QuestTools&&activeHand==hand.root.transform)owner.QuestTools.SetControllerValidity(true);
                if(hand.TriggerDown)
                {hand.patientPress=hand.Aiming&&!overUI&&!owner.Placement.Editing;hand.pressedAt=Time.unscaledTime;hand.pressedRotation=hand.root.transform.rotation;}
                if(hand.TriggerUp)
                {
                    if(hand.patientPress&&!overUI&&Time.unscaledTime-hand.pressedAt<.8f&&Quaternion.Angle(hand.pressedRotation,hand.root.transform.rotation)<15)
                    {
                        if(owner.QuestTools&&owner.QuestTools.Selected!=EMSAssessmentTool.Inspect&&!owner.QuestTools.Physical)owner.QuestTools.Use(ray);
                        else owner.GetComponent<EMSPatientInteraction>().TryInspectRay(ray,6);
                    }
                    hand.patientPress=false;
                }
            }
        }
        bool Tracked(Hand hand)
        {
#if UNITY_EDITOR
            if(TrackingForTests.HasValue)return TrackingForTests.Value;
#endif
            return hand.optical.Optical||Application.isEditor||(hand.tracked.IsPressed()&&(hand.trackingState.ReadValue<int>()&3)==3);
        }
        void EndPanelMove(){if(movingPanel)movingPanel.EndMove();movingPanel=null;movingHand=null;}
        void BlockInput()
        {
            Walking?.Suspend();
            InputBlocked=true;releasedFrame=0;if(ui)ui.enabled=false;
            foreach(var h in hands){h.patientPress=false;h.directReady=false;if(h.ray)h.ray.enableUIInteraction=false;if(h.direct)h.direct.enabled=false;}
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }
        public void SuspendInput(){EndPanelMove();BlockInput();if(owner.QuestTools)owner.QuestTools.Cancel("Input suspended");}
        public void Recall()
        {
            SuspendInput();
            if(owner.QuestTools){owner.QuestTools.Cancel();owner.QuestTools.RecallPanels();}else station.BringToCamera();
        }
        void OnApplicationFocus(bool focus)
        {
            if(Application.isEditor)return;
            HasFocus=focus;
            if(!focus&&owner){owner.Case.Pause();SuspendInput();}
        }
        void OnDisable(){EndPanelMove();Walking?.RestoreTrackingSpace();if(owner)BlockInput();}
        void OnApplicationQuit(){if(owner)SuspendInput();}
        void OnDestroy(){foreach(var h in hands){if(h.root)Destroy(h.root);if(h.grip)Destroy(h.grip);}foreach(var a in actions)a.Dispose();Walking?.Dispose();}
    }
}
