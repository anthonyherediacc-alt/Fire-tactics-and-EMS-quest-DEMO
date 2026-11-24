using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.OpenXR.Features.Meta;

namespace EMS.Training
{
    public enum EMSRoomState { PermissionRequired,RequestingPermission,Loading,Ready,Capturing,Denied,Unavailable }
    // Meta Space Setup is a saved room model, not live LiDAR or a scene-clear decision.
    public sealed class EMSQuestRoom:MonoBehaviour
    {
        EMSTrainingController owner;
        ARPlaneManager planes;
        ARBoundingBoxManager boxes;
        ARMeshManager meshes;
        EMSQuestFloorReference floorReference;
        bool accessPending,captureSuspended,applicationPaused,applicationFocused=true;
        float captureStarted,nextRefresh;
        readonly Collider[] overlapBuffer=new Collider[128];
        public bool PermissionGranted {get;private set;}
        public EMSRoomState State {get;private set;}
        public string Message {get;private set;}="Allow spatial access, then scan your room.";
        public bool Busy=>accessPending||State==EMSRoomState.Capturing;
        public int FloorCount {get;private set;}
        public int FurnitureCount {get;private set;}
        public int MeshCount=>meshes?meshes.meshes.Count:0;
        public bool HasFloorReference=>floorReference&&floorReference.Available;
        public bool CanPreview=>(PermissionGranted||HasFloorReference)&&!Busy;
        public bool TryFloorReference(Ray ray,out Pose pose)
        {pose=default;return floorReference&&floorReference.TryHit(ray,out pose);}
#if UNITY_EDITOR
        public bool? PermissionForTests;
        public System.Func<bool> CaptureForTests;
#endif
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;planes=owner.raycasts.GetComponent<ARPlaneManager>();
            floorReference=GetComponent<EMSQuestFloorReference>()??gameObject.AddComponent<EMSQuestFloorReference>();
            if(!Application.isEditor)owner.anchors.enabled=true;
            boxes=planes.GetComponent<ARBoundingBoxManager>();meshes=FindAnyObjectByType<ARMeshManager>(FindObjectsInactive.Include);
            if(Application.isEditor){PermissionGranted=true;Message="Editor preview · room measurements require Quest.";State=EMSRoomState.Ready;}
            else StartCoroutine(AccessRoom(false));
        }
        public void ScanRoom()
        {
            if(Busy||owner.Placement.Busy)return;
            owner.Case.Pause();if(owner.QuestControls)owner.QuestControls.SuspendInput();
            if(owner.PracticeEnvironment)owner.PracticeEnvironment.SetWarehouse(false);
#if UNITY_EDITOR
            if(CaptureForTests==null){Message="Room capture runs on Quest. Editor uses a preview floor.";return;}
#endif
            StartCoroutine(AccessRoom(true));
        }
        IEnumerator AccessRoom(bool capture)
        {
            accessPending=true;State=EMSRoomState.RequestingPermission;
#if UNITY_ANDROID && !UNITY_EDITOR
            const string permission="com.oculus.permission.USE_SCENE";
            PermissionGranted=UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission);
            if(!PermissionGranted)
            {
                bool answered=false;var callbacks=new UnityEngine.Android.PermissionCallbacks();
                callbacks.PermissionGranted+=_=>{PermissionGranted=true;answered=true;};
                callbacks.PermissionDenied+=_=>{PermissionGranted=false;answered=true;};
                UnityEngine.Android.Permission.RequestUserPermission(permission,callbacks);
                Message="Allow spatial access in the Quest permission prompt.";
                while(!answered)yield return null;
            }
#else
#if UNITY_EDITOR
            PermissionGranted=PermissionForTests??true;yield return null;
#else
            PermissionGranted=true;yield return null;
#endif
#endif
            accessPending=false;
            if(!PermissionGranted){State=EMSRoomState.Denied;Message="Spatial access denied. Tap Scan room to retry, or allow it in Quest app permissions.";yield break;}
            EnableManagers(true);State=EMSRoomState.Loading;Message="Loading your saved room. Point at a mapped floor.";
            if(capture)RequestCapture();
        }
        void RequestCapture()
        {
            var session=FindAnyObjectByType<ARSession>();
            bool accepted=false;
#if UNITY_EDITOR
            if(CaptureForTests!=null)accepted=CaptureForTests();
            else
#endif
            accepted=session&&session.subsystem is MetaOpenXRSessionSubsystem meta&&meta.TryRequestSceneCapture();
            if(accepted)
            {
                State=EMSRoomState.Capturing;captureStarted=Time.realtimeSinceStartup;captureSuspended=false;
                owner.Placement.InvalidatePreview();Message="Complete Quest Space Setup, then return here.";
            }
            else {State=EMSRoomState.Unavailable;Message="Room capture unavailable here. Complete Space Setup on the headset, then tap Scan room.";}
        }
        void EnableManagers(bool enable)
        {
            if(Application.isEditor)return;
            if(planes)planes.enabled=enable;if(boxes)boxes.enabled=enable;if(meshes)meshes.enabled=enable;owner.raycasts.enabled=enable;
        }
        void OnApplicationPause(bool paused)
        {applicationPaused=paused;HandleSuspension();}
        void OnApplicationFocus(bool focused)
        {applicationFocused=focused;HandleSuspension();}
        void HandleSuspension()
        {
            if(!owner)return;
#if UNITY_EDITOR
            if(CaptureForTests==null)return;
#endif
            if(applicationPaused||!applicationFocused){owner.Case.Pause();if(owner.QuestControls)owner.QuestControls.SuspendInput();if(State==EMSRoomState.Capturing)captureSuspended=true;}
            else if(State==EMSRoomState.Capturing&&captureSuspended){captureSuspended=false;StartCoroutine(ReloadRoom());}
        }
        IEnumerator ReloadRoom()
        {
            State=EMSRoomState.Loading;Message="Room updated. Check alignment before continuing.";
            EnableManagers(false);yield return null;EnableManagers(true);
            owner.Placement.InvalidatePreview();nextRefresh=0;
            if(owner.PracticeEnvironment)owner.PracticeEnvironment.Boundary.Refresh();
            // Keep the existing patient anchor. Only explicit Place replaces it.
        }
        void Update()
        {
            if(!owner||Application.isEditor)return;
            if(State==EMSRoomState.Capturing)
            {
                if(!captureSuspended&&Time.realtimeSinceStartup-captureStarted>20){State=EMSRoomState.Unavailable;Message="Room setup did not open. Try Scan room on the standalone headset.";}
                return;
            }
            if(!PermissionGranted||accessPending||Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.4f;
            FloorCount=FurnitureCount=0;
            foreach(var plane in planes.trackables)if(plane.trackingState==TrackingState.Tracking&&EMSFloorDetection.IsFloor(plane.classifications))FloorCount++;
            if(boxes)foreach(var box in boxes.trackables)
            {
                var collider=box.GetComponent<BoxCollider>()??box.gameObject.AddComponent<BoxCollider>();
                collider.center=Vector3.zero;collider.size=box.size;collider.enabled=box.trackingState==TrackingState.Tracking;
                if(collider.enabled)FurnitureCount++;
            }
            if(State==EMSRoomState.Unavailable)return;
            State=FloorCount>0?EMSRoomState.Ready:EMSRoomState.Loading;
            Message=FloorCount>0?$"Mapped floor · {FurnitureCount} furniture volumes. Check the real space.":HasFloorReference?"Aim at the floor and pull index trigger to place. Room scan is optional.":"No floor reference. Complete Quest floor setup or scan the room.";
        }
        public bool FootprintClear(Pose pose,out string reason)
        {
            reason="Mapped area fits. Visually check the real space.";
            // A conservative body envelope, slightly above the floor, in meters.
            int count=Physics.OverlapBoxNonAlloc(pose.position+Vector3.up*.40f,new Vector3(.60f,.34f,.90f),overlapBuffer,pose.rotation,~0,QueryTriggerInteraction.Ignore);
            if(count==overlapBuffer.Length){reason="Room geometry is too dense to confirm this spot. Choose a different area.";return false;}
            for(int i=0;i<count;i++)
            {
                var collider=overlapBuffer[i];
                if(collider.GetComponentInParent<ARBoundingBox>()){reason="Patient overlaps mapped furniture. Choose a different floor spot.";return false;}
                if(meshes)foreach(var mesh in meshes.meshes)if(mesh&&collider.gameObject==mesh.gameObject){reason="Patient overlaps the saved room mesh. Choose clear floor.";return false;}
            }
            return true;
        }
    }
}
