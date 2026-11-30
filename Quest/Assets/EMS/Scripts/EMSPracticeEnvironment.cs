using UnityEngine;
using UnityEngine.XR.ARFoundation;
using System.Collections;
using System.Collections.Generic;

namespace EMS.Training
{
    public sealed class EMSPracticeEnvironment:MonoBehaviour
    {
        EMSTrainingController owner;
        GameObject warehouse,ambulance;
        ARCameraManager cameraManager;
        ARCameraBackground background;
        EMSDepthOcclusion depth;
        bool previousCamera,previousBackground,previousDepth;
        Color previousBackgroundColor;
        Coroutine transition;
        readonly Dictionary<Collider,bool> roomColliders=new Dictionary<Collider,bool>();
        public EMSQuestBoundary Boundary {get;private set;}
        public bool WarehouseEnabled {get;private set;}
        public bool Transitioning {get;private set;}
        public string Message {get;private set;}="";
        public bool CanToggle=>isActiveAndEnabled&&owner&&owner.Calibrated&&!owner.Placement.Editing&&!owner.QuestRoom.Busy;
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;cameraManager=owner.viewCamera.GetComponent<ARCameraManager>();background=owner.viewCamera.GetComponent<ARCameraBackground>();depth=owner.viewCamera.GetComponent<EMSDepthOcclusion>();
            Boundary=GetComponent<EMSQuestBoundary>()??gameObject.AddComponent<EMSQuestBoundary>();Boundary.Initialize(owner.viewCamera);
            // Deliberately not persisted: every launch starts in passthrough.
        }
        public void Toggle(){SetWarehouse(!WarehouseEnabled&&!Transitioning);}
        public bool SetWarehouse(bool enabled)
        {
            if(enabled&&!CanToggle)return false;if(enabled==WarehouseEnabled&&!Transitioning)return true;
            owner.Case.Pause();owner.QuestControls.SuspendInput();Message="";
            if(transition!=null){StopCoroutine(transition);transition=null;}Transitioning=false;
            if(enabled)
            {
                if(!warehouse){var asset=Resources.Load<GameObject>("Environment/Warehouse");if(!asset){Message="Warehouse is unavailable.";return false;}warehouse=Instantiate(asset);warehouse.name="Optional warehouse practice environment";warehouse.SetActive(false);}
                if(!ambulance){var asset=Resources.Load<GameObject>("Environment/Ambulance");if(asset){ambulance=Instantiate(asset);ambulance.name="Team supplied ambulance";ambulance.SetActive(false);}}
                // Keep the real room visible until Quest reports the boundary restored.
                Boundary.SetImmersiveRequested(true);
                if(Boundary.CanEnterImmersive)EnterWarehouse();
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
            if(CanToggle&&Boundary.CanEnterImmersive)EnterWarehouse();
            else {Boundary.SetImmersiveRequested(false);Message="Warehouse paused: Quest boundary did not return. Try again.";}
        }
        void EnterWarehouse()
        {
            previousCamera=cameraManager&&cameraManager.enabled;previousBackground=background&&background.enabled;previousDepth=depth&&depth.enabled;
            previousBackgroundColor=owner.viewCamera.backgroundColor;
            if(cameraManager)cameraManager.enabled=false;if(background)background.enabled=false;if(depth)depth.enabled=false;
            owner.viewCamera.backgroundColor=new Color(.035f,.045f,.06f,1);
            WarehouseEnabled=true;warehouse.SetActive(true);if(ambulance)ambulance.SetActive(true);
            owner.Case.Record("environment","Warehouse selected; team supplied scene, adapted for Quest");
        }
        void RestorePassthrough()
        {
            owner?.QuestControls?.Walking?.RestoreTrackingSpace();
            bool wasWarehouse=WarehouseEnabled;
            if(wasWarehouse)
            {
                if(cameraManager)cameraManager.enabled=previousCamera;if(background)background.enabled=previousBackground;if(depth)depth.enabled=previousDepth;
                if(owner&&owner.viewCamera)owner.viewCamera.backgroundColor=previousBackgroundColor;
            }
            foreach(var pair in roomColliders)if(pair.Key)pair.Key.enabled=pair.Value;
            roomColliders.Clear();WarehouseEnabled=false;
            if(warehouse)warehouse.SetActive(false);if(ambulance)ambulance.SetActive(false);
            if(Boundary)Boundary.SetImmersiveRequested(false);
            if(wasWarehouse&&owner)owner.Case.Record("environment","Passthrough restored");
        }
        void LateUpdate()
        {
            if(!WarehouseEnabled)return;
            if(!CanToggle){SetWarehouse(false);return;}
            warehouse.SetActive(!owner.Case.Dock3.Active);
            if(ambulance)ambulance.SetActive(!owner.Case.Dock3.Active || owner.Case.Dock3.Released);
            // Saved real-room geometry must not become invisible obstacles in the virtual environment.
            foreach(var box in FindObjectsByType<ARBoundingBox>(FindObjectsSortMode.None))MuteRoomColliders(box.transform);
            foreach(var mesh in FindObjectsByType<ARMeshManager>(FindObjectsSortMode.None))foreach(var filter in mesh.meshes)if(filter)MuteRoomColliders(filter.transform);
            warehouse.transform.SetPositionAndRotation(owner.patient.position,owner.patient.rotation);
            if(ambulance)ambulance.transform.SetPositionAndRotation(owner.patient.TransformPoint(new Vector3(-4,0,-4)),owner.patient.rotation*Quaternion.Euler(0,90,0));
        }
        void MuteRoomColliders(Transform root)
        {foreach(var collider in root.GetComponentsInChildren<Collider>()){if(!roomColliders.ContainsKey(collider))roomColliders.Add(collider,collider.enabled);collider.enabled=false;}}
        void OnDisable()
        {
            if(transition!=null){StopCoroutine(transition);transition=null;}Transitioning=false;
            RestorePassthrough();
        }
        void OnDestroy(){if(warehouse)Destroy(warehouse);if(ambulance)Destroy(ambulance);}
    }
}
