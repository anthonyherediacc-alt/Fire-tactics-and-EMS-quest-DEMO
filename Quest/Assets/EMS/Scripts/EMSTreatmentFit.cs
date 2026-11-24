using System.Linq;
using UnityEngine;

namespace EMS.Training
{
    // Visual fit for this supplied patient rig. These assists do not assess real technique.
    public sealed class EMSTreatmentFit : MonoBehaviour
    {
        public EMSProp Kind;
        public SkinnedMeshRenderer FittedSurface {get;private set;}
        public bool IsFitted {get;private set;}
        Mesh fitted;
        System.Collections.Generic.Dictionary<MeshFilter,Mesh> maskOriginals;
        EMSTrainingController owner;
        float unfold;
        public Transform Part(string name)=>GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
        public static Pose FacePose(Transform head)
        {
            var seat=head.Find("Oxygen mask seat");
            return seat?new Pose(seat.position,seat.rotation):new Pose(head.TransformPoint(new Vector3(0,-.018f,.084f)),Quaternion.LookRotation(head.up,head.forward));
        }
        public static Pose ThighPose(Transform patient,Transform wound,Transform hip,Transform knee)
        {
            var axis=(knee.position-hip.position).normalized;
            float along=Mathf.Clamp(Vector3.Dot(wound.position-hip.position,axis)-.12f,.075f,Vector3.Distance(hip.position,knee.position)-.09f);
            var outward=Vector3.ProjectOnPlane(patient.up,axis).normalized;
            return new Pose(hip.position+axis*along,Quaternion.LookRotation(outward,axis));
        }
        public bool FitMask(Transform head,Transform patient)
        {
            var pose=FacePose(head);transform.SetPositionAndRotation(pose.position,pose.rotation);
            EMSMaskSurface.Restore(maskOriginals);maskOriginals=EMSMaskSurface.Fit(transform,patient);
            Toggle("Loose elastic strap",false);Toggle("Worn elastic strap",true);IsFitted=true;return true;
        }
        public bool FitTourniquet(Transform patient,Transform wound,Transform hip,Transform knee)
        {
            ClearSurface();var pose=ThighPose(patient,wound,hip,knee);var strap=Part("Loose strap loop");
            if(!strap)return false;
            FittedSurface=EMSCuffSurface.CreateBand(patient,pose,hip.name.EndsWith(".L")?".L":".R","leg",.038f,.18f,.004f,strap.GetComponent<Renderer>().sharedMaterial,out fitted,out int samples,out float top);
            if(!FittedSurface)return false;
            FittedSurface.name="Conforming tourniquet webbing";
            var outward=pose.rotation*Vector3.forward;var axis=pose.rotation*Vector3.up;
            transform.SetPositionAndRotation(pose.position+outward*(top+.006f),Quaternion.LookRotation(axis,outward));
            Toggle("Loose strap loop",false);IsFitted=true;return true;
        }
        public bool FitBlanket(EMSTrainingController controller)
        {
            ClearSurface();owner=controller;
            var front=Part("Folded cloth layer 1");var back=Part("Folded cloth layer 0");if(!front||!back)return false;
            FittedSurface=EMSBlanketSurface.Create(owner.patient,owner.wound,front.GetComponent<Renderer>().sharedMaterial,back.GetComponent<Renderer>().sharedMaterial,out fitted);
            if(!FittedSurface)return false;
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>())renderer.enabled=false;
            transform.SetPositionAndRotation(owner.patient.TransformPoint(new Vector3(0,.32f,.23f)),owner.patient.rotation);
            var collider=GetComponent<BoxCollider>();if(collider){collider.size=new Vector3(.55f,.09f,.65f);collider.center=new Vector3(0,0,-.2f);}
            unfold=0;IsFitted=true;return true;
        }
        void LateUpdate(){if(Kind==EMSProp.Blanket&&IsFitted&&FittedSurface&&owner&&owner.Case.Running){unfold=Mathf.Min(1,unfold+Time.unscaledDeltaTime*2);FittedSurface.SetBlendShapeWeight(0,(1-Mathf.SmoothStep(0,1,unfold))*100);}}
        void Toggle(string name,bool active){var p=Part(name);if(p)p.gameObject.SetActive(active);}
        public void Detach()
        {
            IsFitted=false;ClearSurface();EMSMaskSurface.Restore(maskOriginals);Toggle("Loose elastic strap",true);Toggle("Worn elastic strap",false);Toggle("Loose strap loop",true);
            var windlass=Part("Windlass");if(windlass)windlass.localRotation=Quaternion.identity;
            if(Kind==EMSProp.Blanket){foreach(var renderer in GetComponentsInChildren<MeshRenderer>())renderer.enabled=true;var collider=GetComponent<BoxCollider>();if(collider){collider.size=new Vector3(.19f,.065f,.15f);collider.center=Vector3.zero;}}
        }
        void ClearSurface(){if(FittedSurface)Destroy(FittedSurface.gameObject);if(fitted)Destroy(fitted);FittedSurface=null;fitted=null;}
        void OnDestroy(){ClearSurface();EMSMaskSurface.Restore(maskOriginals);}
    }
}
