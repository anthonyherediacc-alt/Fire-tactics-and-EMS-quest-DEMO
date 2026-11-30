using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Meta;

namespace EMS.Training
{
    // App-scoped status only: no camera images, room geometry, positions or user identifiers.
    public sealed class EMSQuestDiagnostics : MonoBehaviour
    {
        EMSTrainingController owner;
        ARCameraManager cameraManager;
        float nextSample;
        string lastState;
        void Start()
        {
            owner=GetComponent<EMSTrainingController>();cameraManager=owner.viewCamera.GetComponent<ARCameraManager>();
            if(Application.isEditor)return;
            bool composition=false;var settings=OpenXRSettings.Instance;
            if(settings)foreach(var feature in settings.GetFeatures<UnityEngine.XR.OpenXR.Features.OpenXRFeature>())
                if(feature.GetType().Name=="OpenXRCompositionLayersFeature")composition=feature.enabled;
            Debug.Log($"EMS Quest startup version={Application.version} passthroughFeature={settings&&settings.GetFeature<ARCameraFeature>()&&settings.GetFeature<ARCameraFeature>().enabled} composition={composition} cameraAlpha={owner.viewCamera.backgroundColor.a:F1}");
        }
        void Update()
        {
            if(Application.isEditor||!owner||Time.unscaledTime<nextSample)return;nextSample=Time.unscaledTime+2;
            var room=owner.QuestRoom;var placement=owner.Placement;
            string state=$"session={ARSession.state} cameraRunning={cameraManager&&cameraManager.subsystem!=null&&cameraManager.subsystem.running} room={room.State} floorRef={room.HasFloorReference} mappedFloors={room.FloorCount} placement={placement.Phase} preview={placement.ValidPreview} canPlace={placement.CanPlace} running={owner.Case.Running} listenerPaused={AudioListener.pause} listenerVolume={AudioListener.volume:F1} audioOutput={AudioSettings.Mobile.audioOutputStarted} clipsLoaded={owner.QuestAudio.LoadedClips} clipsFailed={owner.QuestAudio.FailedClips}";
            var boundary=owner.PracticeEnvironment.Boundary;
            state+=$" boundarySuppressed={boundary.Suppressed} boundaryResult={boundary.LastResult} stationFullSize={owner.PracticeEnvironment.FullSizeActive}";
            if(state==lastState)return;lastState=state;Debug.Log("EMS Quest status "+state);
        }
    }
}
