using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Meta;

namespace EMS.Training
{
    // Room capture does not change Quest's stationary boundary. The runtime grants
    // contextual suppression only when the real room is visible through passthrough.
    public sealed class EMSQuestBoundary : MonoBehaviour
    {
        Camera view;
        ARCameraManager cameraManager;
        ARCameraBackground background;
        BoundaryVisibilityFeature feature;
        bool focused=true,paused,immersiveRequested,suppressionMayBeActive;
        bool? lastRequest;
        float nextAttempt;
        float movementWaitStart=-1;
        int restoreFrame=-1;
        public int LastResult {get;private set;}
        public bool ImmersiveRequested=>immersiveRequested;
        public bool Suppressed=>Visibility==XrBoundaryVisibility.VisibilitySuppressed;
        public bool CanEnterImmersive=>!suppressionMayBeActive ||
            (lastRequest==false && LastResult==0 && restoreFrame>=0 && Time.frameCount>restoreFrame && Visibility==XrBoundaryVisibility.VisibilityNotSuppressed);
        public string Status {get;private set;}="Preparing room movement…";
#if UNITY_EDITOR
        public bool? SupportedForTests,PassthroughForTests;
        public XrBoundaryVisibility? VisibilityForTests;
        public System.Func<XrBoundaryVisibility,int> RequestForTests;
#endif
        bool Supported
        {
            get
            {
#if UNITY_EDITOR
                if(SupportedForTests.HasValue)return SupportedForTests.Value;
#endif
                return !Application.isEditor&&feature&&feature.enabled&&OpenXRRuntime.IsExtensionEnabled("XR_META_boundary_visibility");
            }
        }
        XrBoundaryVisibility Visibility
        {
            get
            {
#if UNITY_EDITOR
                if(VisibilityForTests.HasValue)return VisibilityForTests.Value;
#endif
                return feature?feature.currentVisibility:0;
            }
        }
        bool PassthroughVisible
        {
            get
            {
#if UNITY_EDITOR
                if(PassthroughForTests.HasValue)return PassthroughForTests.Value;
#endif
                return view&&view.isActiveAndEnabled&&view.backgroundColor.a<.01f&&cameraManager&&cameraManager.isActiveAndEnabled&&
                    cameraManager.subsystem!=null&&cameraManager.subsystem.running&&background&&background.isActiveAndEnabled&&ARSession.state==ARSessionState.SessionTracking;
            }
        }
        public void Initialize(Camera camera)
        {view=camera;cameraManager=view.GetComponent<ARCameraManager>();background=view.GetComponent<ARCameraBackground>();BindFeature();Refresh();}
        void BindFeature()
        {
            if(feature||Application.isEditor)return;
            var settings=OpenXRSettings.Instance;if(!settings)return;
            feature=settings.GetFeature<BoundaryVisibilityFeature>();
            if(feature)feature.boundaryVisibilityChanged+=OnVisibilityChanged;
        }
        void OnVisibilityChanged(object sender,XrBoundaryVisibility visibility)
        {
            if(visibility==XrBoundaryVisibility.VisibilitySuppressed)suppressionMayBeActive=true;
            nextAttempt=0;
        }
        public void SetImmersiveRequested(bool value){immersiveRequested=value;Refresh();}
        public void Refresh(){nextAttempt=0;Evaluate();}
        void Update(){if(Time.unscaledTime>=nextAttempt)Evaluate();}
        void Evaluate()
        {
            BindFeature();nextAttempt=Time.unscaledTime+.5f;
            if(!Supported)
            {
                Status=Application.isEditor?"Room movement requires Quest.":"Quest boundary active · set a room-sized boundary in Quest settings.";
                return;
            }
            bool suppress=!immersiveRequested&&focused&&!paused&&isActiveAndEnabled&&PassthroughVisible;
            if(Suppressed)suppressionMayBeActive=true;
            if(!suppress||Suppressed)movementWaitStart=-1;
            else if(movementWaitStart<0)movementWaitStart=Time.unscaledTime;
            var desired=suppress?XrBoundaryVisibility.VisibilitySuppressed:XrBoundaryVisibility.VisibilityNotSuppressed;
            if(lastRequest!=suppress || Visibility!=desired || LastResult!=0)Request(suppress);
            if(!suppress&&CanEnterImmersive&&Visibility==XrBoundaryVisibility.VisibilityNotSuppressed)suppressionMayBeActive=false;
            Status=immersiveRequested?(CanEnterImmersive?"Quest boundary active for full-size Station 3.":"Restoring Quest boundary…"):
                Suppressed&&suppress?"Walk around the patient · passthrough is on.":
                !focused||paused?"Quest boundary active while app is suspended.":
                !PassthroughVisible?"Waiting for passthrough to enable room movement…":
                movementWaitStart>=0&&Time.unscaledTime-movementWaitStart>12?"Quest boundary still active · choose a room-sized boundary in Quest settings.":
                "Quest boundary active · requesting room movement…";
        }
        void Request(bool suppress)
        {
            var requested=suppress?XrBoundaryVisibility.VisibilitySuppressed:XrBoundaryVisibility.VisibilityNotSuppressed;
#if UNITY_EDITOR
            LastResult=RequestForTests!=null?RequestForTests(requested):-1;
#else
            LastResult=(int)feature.TryRequestBoundaryVisibility(requested);
#endif
            lastRequest=suppress;
            // Positive SUPPRESSION_NOT_ALLOWED is a refusal, not a grant.
            if(suppress&&LastResult==0){suppressionMayBeActive=true;restoreFrame=-1;}
            if(!suppress&&LastResult==0&&restoreFrame<0)restoreFrame=Time.frameCount;
        }
        void OnApplicationFocus(bool value){focused=value;Refresh();}
        void OnApplicationPause(bool value){paused=value;Refresh();}
        void OnEnable(){if(view)Refresh();}
        void OnDisable(){if(Supported)Request(false);}
        void OnDestroy(){if(feature)feature.boundaryVisibilityChanged-=OnVisibilityChanged;}
    }
}
