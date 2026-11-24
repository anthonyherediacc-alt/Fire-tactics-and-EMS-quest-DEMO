using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EMS.Training
{
    public enum EMSProp { Stethoscope=1, PulseOximeter=2, BloodPressureCuff=3, Penlight=4, Dressing=5, Tourniquet=6, OxygenMask=7, Blanket=8, Radio=9, BagValveMask=10 }
    public sealed class EMSPhysicalTool : MonoBehaviour
    {
        public EMSProp Kind;
        public EMSPhysicalStation Station;
        public XRGrabInteractable Grab;
        public Rigidbody Body;
        public EMSAssessmentTarget Site;
        public Transform AttachedBone;
        public Vector3 AttachedOffset;
        public Quaternion AttachedRotation;
        public Vector3 Dock;
        public float Progress, LastReading=-100;
        public EMSDressingWrap Wrap {get;set;}
        public bool Attached, LightOn=true, Completed, Assisted, ReadyToSecure, WoundContact;
        public EMSInstrumentDisplay Display;
        public EMSCuffFit Cuff;
        public bool PartnerCarrying {get;set;}
        public bool Held=>Grab&&Grab.isSelected;
        public bool Pressed {get;private set;}
        public bool ReturnedToSlot {get;set;}
        public bool Turning => turnHand;
        public bool StagedStrap => Kind==EMSProp.Tourniquet && Attached && !Completed;
        Transform windlass, turnHand;
        Quaternion windlassRest, previousHandRotation;
        Vector3 gripOffset;
        float twist;
        Transform padVisual;
        Vector3 padScale;
        public void SetPadContact(bool touching)
        {
            if(!padVisual)return;
            var scale=padScale;
            if(touching)scale.y*=.70f;
            padVisual.localScale=scale;
        }
        public bool PalmOnPad(Vector3 hand)
        {
            Vector3 local=transform.InverseTransformPoint(hand);
            return Mathf.Abs(local.x)<.057f && Mathf.Abs(local.z)<.064f && local.y>=-.014f && local.y<.056f;
        }
        public void BeginTurn(Transform hand)
        {
            turnHand=hand;gripOffset=transform.InverseTransformPoint(hand.position);

            SyncTurn();Grab.trackPosition=false;Grab.trackRotation=false;Grab.throwOnDetach=false;
        }
        public void SyncTurn()
        {
            if(turnHand)previousHandRotation=Quaternion.Inverse(transform.rotation)*turnHand.rotation;
        }
        public bool AdvanceTurn()
        {
            var rel=Quaternion.Inverse(transform.rotation)*turnHand.rotation;
            var delta=rel*Quaternion.Inverse(previousHandRotation);
            if(delta.w<0)delta=new Quaternion(-delta.x,-delta.y,-delta.z,-delta.w);
            float degrees=2*Mathf.Atan2(delta.y,delta.w)*Mathf.Rad2Deg;
            previousHandRotation=rel;
            // Reject a disconnected or recentered controller's discontinuity.
            if((transform.InverseTransformPoint(turnHand.position)-gripOffset).magnitude>.16f)return false;
            if(Mathf.Abs(degrees)<50)twist+=degrees;

            twist=Mathf.Clamp(twist,-125,125);
            SetRodAngle(twist);
            ReadyToSecure=Mathf.Abs(twist)>=105;
            return true;
        }
        public void SetRodAngle(float angle)
        {
            if(windlass)windlass.localRotation=Quaternion.AngleAxis(angle,Vector3.up)*windlassRest;
        }
        public void EndTurn(bool reset)
        {
            turnHand=null;Grab.trackPosition=true;Grab.trackRotation=true;
            if(reset){twist=0;ReadyToSecure=false;SetRodAngle(0);}
        }
        public void Initialize(EMSPhysicalStation station,EMSProp kind)
        {
            Station=station;Kind=kind;
            Body=gameObject.AddComponent<Rigidbody>();Body.mass=kind==EMSProp.BloodPressureCuff?.35f:.15f;Body.linearDamping=.4f;Body.angularDamping=2;
            Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;Body.interpolation=RigidbodyInterpolation.Interpolate;
            Grab=gameObject.AddComponent<XRGrabInteractable>();Grab.interactionLayers=1<<2;
            Grab.colliders.Clear();foreach(var collider in GetComponentsInChildren<Collider>(true))if(collider.enabled)Grab.colliders.Add(collider);
            Grab.movementType=kind==EMSProp.BagValveMask?XRBaseInteractable.MovementType.Kinematic:XRBaseInteractable.MovementType.VelocityTracking;
            Grab.useDynamicAttach=true;Grab.throwOnDetach=true;Grab.throwVelocityScale=.7f;Grab.throwAngularVelocityScale=.4f;Grab.retainTransformParent=false;
            Grab.selectFilters.Add(new UnityEngine.XR.Interaction.Toolkit.Filtering.XRSelectFilterDelegate((hand,_)=>{
                if(!Station.Active&&!Held)return false;
                if((Kind==EMSProp.BagValveMask||Kind==EMSProp.OxygenMask)&&Held)
                    return Grab.interactorsSelecting[0]==hand;
                return true;
            }));
            Grab.selectEntered.AddListener(OnGrab);Grab.selectExited.AddListener(OnRelease);
            Grab.activated.AddListener(OnPress);Grab.deactivated.AddListener(OnUnpress);
            Grab.hoverEntered.AddListener(_=>Station.Hover(this));
            Display=GetComponentInChildren<EMSInstrumentDisplay>();Cuff=GetComponent<EMSCuffFit>();
            if(kind==EMSProp.Tourniquet){
                windlass=transform.Find("Windlass");
                if(windlass){
                    windlassRest=windlass.localRotation;
                    foreach(var part in GetComponentsInChildren<MeshFilter>(true))
                        if(part.name.StartsWith("Windlass grip ribs"))part.transform.SetParent(windlass,true);
                }
            }
            if(kind==EMSProp.Dressing){
                padVisual=new GameObject("Compressible gauze").transform;padVisual.SetParent(transform,false);
                foreach(var part in GetComponentsInChildren<MeshFilter>(true))
                    if(part.transform!=transform && part.transform.parent==transform)part.transform.SetParent(padVisual,true);
                padScale=padVisual.localScale;
            }
        }
        void OnGrab(SelectEnterEventArgs args)
        {
            Pressed=false;ReturnedToSlot=false;Grab.throwOnDetach=true;
            if(StagedStrap){BeginTurn(args.interactorObject.transform);return;}
            Station.Pickup(this);
        }
        void OnRelease(SelectExitEventArgs args)
        {
            Pressed=false;Station.Release(this,args.isCanceled);
            // XRI applies throw velocity later in the frame. An accepted attachment or
            // cancelled/paused grab has already become kinematic and must not be thrown.
            Grab.throwOnDetach=!Attached&&!ReturnedToSlot&&!args.isCanceled&&Station.Active;
        }
        void OnPress(ActivateEventArgs args){Pressed=true;Station.Press(this);}
        void OnUnpress(DeactivateEventArgs args){Pressed=false;}
        public void SetAttached(bool value)
        {
            Attached=value;Body.isKinematic=value;Body.useGravity=!value;
            foreach(var c in Grab.colliders)if(c)c.isTrigger=value;
            if(value){Body.position=transform.position;Body.rotation=transform.rotation;}
        }
        void OnCollisionEnter(Collision hit)
        {
            if(Station&&Held&&hit.relativeVelocity.magnitude>.5f)Station.CollisionFeedback(this,hit);
        }
    }
}
