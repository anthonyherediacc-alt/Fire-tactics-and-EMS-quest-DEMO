using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace EMS.Training
{
    public enum EMSPatientRegion { Patient, Head, Chest, Arm, Wound }
    public sealed class EMSPatientTapTarget:MonoBehaviour {public EMSPatientRegion Region;}

    public sealed class EMSPatientInteraction:MonoBehaviour
    {
        struct Target {public Transform proxy,bone;public Vector3 offset;}
        EMSTrainingController owner;
        readonly List<Target> targets=new List<Target>();
        readonly List<RaycastResult> uiHits=new List<RaycastResult>();
        GameObject proxies;
        LineRenderer marker;
        Material markerMaterial;
        bool pressed;
        Vector2 down;
        float downAt,markerUntil;
        public EMSPatientRegion LastRegion {get;private set;}
        public int InspectionCount {get;private set;}
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;proxies=new GameObject("Patient tap targets");proxies.transform.SetParent(owner.patient,false);
            var bones=owner.patient.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>bones.FirstOrDefault(b=>b.name==name);
            Add(EMSPatientRegion.Head,Bone("head"),.12f,new Vector3(0,.045f,.025f));
            Add(EMSPatientRegion.Chest,Bone("spine02"),.16f,new Vector3(0,.08f,.04f));
            Add(EMSPatientRegion.Arm,Bone("lowerarm02.L"),.10f,new Vector3(0,.035f,0));
            Add(EMSPatientRegion.Arm,Bone("lowerarm02.R"),.10f,new Vector3(0,.035f,0));
            Add(EMSPatientRegion.Wound,owner.wound,.06f,Vector3.zero);
            var go=new GameObject("Inspection point");marker=go.AddComponent<LineRenderer>();marker.loop=true;marker.useWorldSpace=true;
            marker.positionCount=32;marker.widthMultiplier=.0035f;marker.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;marker.receiveShadows=false;
            markerMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));markerMaterial.color=new Color32(29,78,137,255);marker.sharedMaterial=markerMaterial;go.SetActive(false);
        }
        void Add(EMSPatientRegion region,Transform bone,float radius,Vector3 offset)
        {
            if(!bone)return;
            var go=new GameObject(region+" tap target");go.transform.SetParent(proxies.transform,false);
            var target=go.AddComponent<EMSPatientTapTarget>();target.Region=region;
            var collider=go.AddComponent<SphereCollider>();collider.radius=radius;collider.isTrigger=true;
            targets.Add(new Target{proxy=go.transform,bone=bone,offset=offset});
        }
        bool OverUI(Vector2 point)
        {
            if(!EventSystem.current)return false;
            uiHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},uiHits);return uiHits.Count>0;
        }
        void LateUpdate()
        {
            if(!owner)return;
            foreach(var target in targets)if(target.bone&&target.proxy)target.proxy.position=target.bone.position+owner.patient.TransformVector(target.offset);
            if(marker&&marker.gameObject.activeSelf&&(Time.unscaledTime>markerUntil||!owner.Calibrated))marker.gameObject.SetActive(false);
            if(!owner.Calibrated||owner.Placement.Editing||owner.StationInputBlocked||EMSStationRecall.ActiveTouches()>1){pressed=false;return;}
            if(owner.HeadsetMode)return;
            var pointer=Pointer.current;if(pointer==null)return;
            var point=pointer.position.ReadValue();
            if(pointer.press.wasPressedThisFrame){down=point;downAt=Time.unscaledTime;pressed=!OverUI(point);}
            if(pointer.press.wasReleasedThisFrame)
            {
                bool tap=pressed&&Time.unscaledTime-downAt<.65f&&Vector2.Distance(down,point)<Mathf.Max(12,Mathf.Min(Screen.width,Screen.height)*.025f);
                pressed=false;if(tap)TryInspect(point);
            }
        }
        public bool TryInspect(Vector2 screenPoint)
        {
            if(!owner||!owner.DemoMode||!owner.Calibrated||owner.Placement.Editing||owner.StationInputBlocked||OverUI(screenPoint))return false;
            return TryInspectRay(owner.viewCamera.ScreenPointToRay(screenPoint),15f);
        }
        public bool TryInspectRay(Ray ray,float distance)
        {
            if(!owner||!owner.DemoMode||!owner.Case.Dock3.Bedside||!owner.Calibrated||owner.Placement.Editing||owner.StationInputBlocked)return false;
            if(!TryFindPatient(ray,distance,out var region,out var point,out var normal))return false;
            owner.InspectDemoPatient(region);LastRegion=region;InspectionCount++;
            if(region==EMSPatientRegion.Wound&&owner.wound){point=owner.wound.position;normal=owner.patient.up;}
            ShowPoint(point,normal);return true;
        }
        public bool TryFindPatient(Ray ray,float distance,out EMSPatientRegion region,out Vector3 point,out Vector3 normal)
        {
            region=EMSPatientRegion.Patient;point=normal=Vector3.zero;if(!owner)return false;
            Physics.SyncTransforms();
            var hits=Physics.RaycastAll(ray,distance,~0,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance);
            foreach(var hit in hits)
            {
                if(!hit.transform.IsChildOf(owner.patient)) { if(!hit.collider.isTrigger)return false;continue; }
                if(hit.collider.GetComponent<EMSAssessmentTarget>())continue;
                var target=hit.collider.GetComponent<EMSPatientTapTarget>();
                region=target?target.Region:RegionFromPoint(owner.patient.InverseTransformPoint(hit.point));
                point=hit.point;normal=hit.normal;return true;
            }
            return false;
        }
        public static EMSPatientRegion RegionFromPoint(Vector3 local)
        {
            if(local.z>.60f)return EMSPatientRegion.Head;
            if(local.z<-.12f&&local.z>-.58f&&local.x>.015f)return EMSPatientRegion.Wound;
            if(Mathf.Abs(local.x)>.20f&&local.z>-.08f)return EMSPatientRegion.Arm;
            if(local.z>.18f)return EMSPatientRegion.Chest;
            return EMSPatientRegion.Patient;
        }
        void ShowPoint(Vector3 point,Vector3 normal)
        {
            if(!marker)return;
            if(normal.sqrMagnitude<.01f)normal=-owner.viewCamera.transform.forward;
            var rotation=Quaternion.FromToRotation(Vector3.forward,normal);point+=normal*.012f;
            for(int i=0;i<marker.positionCount;i++){float a=i*Mathf.PI*2/marker.positionCount;marker.SetPosition(i,point+rotation*new Vector3(Mathf.Cos(a)*.035f,Mathf.Sin(a)*.035f,0));}
            markerUntil=Time.unscaledTime+1.5f;marker.gameObject.SetActive(true);
        }
        void OnDestroy(){if(proxies)Destroy(proxies);if(marker)Destroy(marker.gameObject);if(markerMaterial)Destroy(markerMaterial);}
    }
}
