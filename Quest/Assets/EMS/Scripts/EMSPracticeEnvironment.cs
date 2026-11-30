using UnityEngine;
using UnityEngine.XR.ARFoundation;
using Unity.Profiling;
using System.Collections;
using System.Collections.Generic;

namespace EMS.Training
{
    public sealed class EMSPracticeEnvironment:MonoBehaviour
    {
        EMSTrainingController owner;
        GameObject ambulance;
        Quaternion ambulanceAxis;
        ARCameraManager cameraManager;
        ARCameraBackground background;
        EMSDepthOcclusion depth;
        bool previousCamera,previousBackground,previousDepth;
        Color previousBackgroundColor;
        Coroutine transition;
        readonly Dictionary<Collider,bool> roomColliders=new Dictionary<Collider,bool>();
        readonly List<Collider> colliderBuffer=new List<Collider>();
        static readonly ProfilerMarker ColliderUpdate=new ProfilerMarker("EMS.Station.ApplyRoomColliderChanges");
        ARBoundingBoxManager[] boxManagers;
        ARMeshManager[] meshManagers;
        public EMSQuestBoundary Boundary {get;private set;}
        public bool FullSizeSelected {get;private set;}
        public bool FullSizeActive {get;private set;}
        // Legacy authoring and verification calls select the full-size Station 3 presentation.
        public bool WarehouseEnabled=>FullSizeSelected;
        public bool Transitioning {get;private set;}
        public string Message {get;private set;}="";
        public bool CanToggle=>isActiveAndEnabled&&owner&&owner.Calibrated&&!owner.Placement.Editing&&!owner.QuestRoom.Busy;
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;cameraManager=owner.viewCamera.GetComponent<ARCameraManager>();background=owner.viewCamera.GetComponent<ARCameraBackground>();depth=owner.viewCamera.GetComponent<EMSDepthOcclusion>();
            Boundary=GetComponent<EMSQuestBoundary>()??gameObject.AddComponent<EMSQuestBoundary>();Boundary.Initialize(owner.viewCamera);
            // Deliberately not persisted: every launch starts in passthrough.
        }
        public void Toggle(){SetFullSize(!FullSizeSelected&&!Transitioning);}
        public bool SetWarehouse(bool enabled)=>SetFullSize(enabled);
        public bool SetFullSize(bool enabled)
        {
            if(enabled&&!CanToggle)return false;
            if(enabled==FullSizeSelected&&!Transitioning)return true;
            owner.Case.Pause();owner.QuestControls.SuspendInput();Message="";
            if(transition!=null){StopCoroutine(transition);transition=null;}Transitioning=false;
            if(enabled)
            {
                // Keep the real room visible until Quest reports the boundary restored.
                Boundary.SetImmersiveRequested(true);
                if(Boundary.CanEnterImmersive)ConfirmFullSize();
                else {Transitioning=true;transition=StartCoroutine(WaitForBoundary());}
            }
            else RestorePassthrough();
            return true;
        }
        IEnumerator WaitForBoundary()
        {
            float deadline=Time.unscaledTime+5;
            while(!Boundary.CanEnterImmersive&&Time.unscaledTime<deadline&&CanToggle)yield return null;
            transition=null;Transitioning=false;
            if(CanToggle&&Boundary.CanEnterImmersive)ConfirmFullSize();
            else {Boundary.SetImmersiveRequested(false);Message="Full-size Station 3 paused: Quest boundary did not return. Try again.";}
        }
        void ConfirmFullSize()
        {
            FullSizeSelected=true;
            if(owner.Case.Dock3.Active)EnterFullSize();
        }
        void EnterFullSize()
        {
            if(!ambulance)
            {
                var asset=Resources.Load<GameObject>("Environment/Ambulance");
                if(asset)
                {
                    ambulance=Instantiate(asset);
                    ambulance.name="Station 3 transport ambulance";
                    ambulance.AddComponent<StationRoleCue>().Role=ScenarioRoleVisibility.EMSInteractable;
                    var surfaces=ambulance.GetComponentsInChildren<Renderer>();
                    var bounds=surfaces[0].bounds;
                    foreach(var renderer in surfaces)bounds.Encapsulate(renderer.bounds);
                    ambulanceAxis=Quaternion.Euler(0,bounds.size.x>bounds.size.z?90:0,0);
                    ambulance.SetActive(false);
                }
            }
            previousCamera=cameraManager&&cameraManager.enabled;previousBackground=background&&background.enabled;previousDepth=depth&&depth.enabled;
            previousBackgroundColor=owner.viewCamera.backgroundColor;
            if(cameraManager)cameraManager.enabled=false;if(background)background.enabled=false;if(depth)depth.enabled=false;
            owner.viewCamera.backgroundColor=new Color(.035f,.045f,.06f,1);
            FullSizeActive=true;
            MuteRoomGeometry();
            owner.Case.Record("environment","Full-size Station 3 active");
        }
        void RestorePassthrough()
        {
            owner?.QuestControls?.Walking?.RestoreTrackingSpace();
            bool wasImmersive=FullSizeActive;
            if(wasImmersive)
            {
                if(cameraManager)cameraManager.enabled=previousCamera;if(background)background.enabled=previousBackground;if(depth)depth.enabled=previousDepth;
                if(owner&&owner.viewCamera)owner.viewCamera.backgroundColor=previousBackgroundColor;
            }
            if(boxManagers!=null)
                foreach(var boxes in boxManagers)if(boxes)boxes.trackablesChanged.RemoveListener(OnBoxesChanged);
            if(meshManagers!=null)
                foreach(var meshes in meshManagers)if(meshes)meshes.meshInfosChanged.RemoveListener(OnMeshesChanged);
            boxManagers=null;
            meshManagers=null;
            foreach(var pair in roomColliders)if(pair.Key)pair.Key.enabled=pair.Value;
            roomColliders.Clear();FullSizeActive=false;FullSizeSelected=false;
            if(ambulance)ambulance.SetActive(false);
            if(Boundary)Boundary.SetImmersiveRequested(false);
            if(wasImmersive&&owner)owner.Case.Record("environment","Passthrough restored");
        }
        void LateUpdate()
        {
            if(!FullSizeSelected)return;
            if(!CanToggle || (FullSizeActive&&!owner.Case.Dock3.Active)){SetFullSize(false);return;}
            if(!FullSizeActive&&owner.Case.Dock3.Active)
            {
                // Selection in the briefing leaves passthrough visible until the station can render.
                if(!Boundary.CanEnterImmersive){SetFullSize(false);return;}
                EnterFullSize();
            }
            if(!ambulance || !FullSizeActive)return;
            var mission=owner.Case.Dock3;
            bool show=mission.Mode==Dock3Mode.EMSOnly || mission.Released;
            Pose stage=default;
            show &= owner.Approach && owner.Approach.TryRoleStage(PlayerRole.EMS,out stage);
            if(ambulance.activeSelf!=show)ambulance.SetActive(show);
            if(show)
            {
                var point=stage.position+stage.rotation*mission.RoleFlowDefinition.ems.vehicleOffset;
                point.y=owner.IncidentOrigin.position.y;
                ambulance.transform.SetPositionAndRotation(point,stage.rotation*ambulanceAxis);
            }
        }
        void MuteRoomGeometry()
        {
            // Inspect the existing room once, then react to AR Foundation updates while immersed.
            foreach(var box in FindObjectsByType<ARBoundingBox>(FindObjectsInactive.Include))
                MuteRoomColliders(box.transform);

            boxManagers=FindObjectsByType<ARBoundingBoxManager>(FindObjectsInactive.Include);
            foreach(var boxes in boxManagers)boxes.trackablesChanged.AddListener(OnBoxesChanged);

            meshManagers=FindObjectsByType<ARMeshManager>(FindObjectsInactive.Include);
            foreach(var meshes in meshManagers)
            {
                foreach(var filter in meshes.meshes)if(filter)MuteRoomColliders(filter.transform);
                meshes.meshInfosChanged.AddListener(OnMeshesChanged);
            }
        }

        void OnBoxesChanged(ARTrackablesChangedEventArgs<ARBoundingBox> changes)
        {
            foreach(var box in changes.added)if(box)MuteRoomColliders(box.transform);
            foreach(var box in changes.updated)if(box)MuteRoomColliders(box.transform);
        }

        void OnMeshesChanged(ARMeshInfosChangedEventArgs changes)
        {
            foreach(var mesh in changes.added)if(mesh.meshFilter)MuteRoomColliders(mesh.meshFilter.transform);
            foreach(var mesh in changes.updated)if(mesh.meshFilter)MuteRoomColliders(mesh.meshFilter.transform);
        }

        void MuteRoomColliders(Transform root)
        {
            using var sample=ColliderUpdate.Auto();
            root.GetComponentsInChildren(true,colliderBuffer);
            foreach(var collider in colliderBuffer)
            {
                if(!roomColliders.ContainsKey(collider))roomColliders.Add(collider,collider.enabled);
                if(collider.enabled)collider.enabled=false;
            }
            colliderBuffer.Clear();
        }
        void OnDisable()
        {
            if(transition!=null){StopCoroutine(transition);transition=null;}Transitioning=false;
            RestorePassthrough();
        }
        void OnDestroy(){if(ambulance)Destroy(ambulance);}
    }
}
