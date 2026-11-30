using Unity.XR.CoreUtils;
using UnityEngine;

namespace EMS.Training
{
    // Only tracked devices move through the authored station. Trackables and room anchors keep their original parent.
    public sealed class StationLocomotion
    {
        const float WalkSpeed = 1.35f;
        readonly Transform offset, head;
        readonly EMSTrainingController owner;
        readonly XROrigin origin;
        Camera physicalReference;
        public Transform TrackingSpace=>offset;
        bool turnArmed,awaitingNeutral;
        public StationLocomotion(EMSTrainingController controller)
        {
            owner=controller;
            head=controller.viewCamera.transform;
            origin=head.GetComponentInParent<XROrigin>();
            var tracking=origin.CameraFloorOffsetObject.transform;
            offset=new GameObject("Station walking offset").transform;
            offset.SetParent(tracking,false);
            head.SetParent(offset,true);
        }

        public void EnterStation()
        {
            // XR Core Utils positions TrackablesParent from XROrigin.Camera.parent on
            // every before-render pass. Keep that reference in physical tracking space.
            // The rendered eye and controller poses share the separate walking offset.
            if(!physicalReference)
            {
                var holder=new GameObject("Station physical tracking reference");
                holder.transform.SetParent(offset.parent,false);
                physicalReference=holder.AddComponent<Camera>();
                physicalReference.enabled=false;
            }
            physicalReference.transform.SetLocalPositionAndRotation(head.localPosition,head.localRotation);
            origin.Camera=physicalReference;
        }

        public void RestoreTrackingSpace()
        {
            if(!offset||!origin)return;
            offset.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(physicalReference && origin.Camera==physicalReference && owner)origin.Camera=owner.viewCamera;
            turnArmed=false;awaitingNeutral=true;
        }

        public void Dispose()
        {
            RestoreTrackingSpace();
            if(head&&offset&&head.parent==offset)head.SetParent(offset.parent,true);
            if(physicalReference)Object.Destroy(physicalReference.gameObject);
            if(offset)Object.Destroy(offset.gameObject);
        }

        public Vector3 PhysicalHeadPosition=>offset.parent.TransformPoint(offset.InverseTransformPoint(head.position));

        public void PlaceHeadHorizontally(Vector3 worldPoint)
        {
            offset.position+=Vector3.ProjectOnPlane(worldPoint-head.position,Vector3.up);
        }

        public void Suspend()
        {
            turnArmed=false;awaitingNeutral=true;
        }

        public void Step(Vector2 move,float turn,float dt)
        {
            var mission=owner.Case.Dock3;
            if(!mission.Active || !owner.Approach.Immersive || owner.Placement.Editing)
            {
                RestoreTrackingSpace();
                return;
            }
            if(!physicalReference || origin.Camera!=physicalReference)EnterStation();
            else physicalReference.transform.SetLocalPositionAndRotation(head.localPosition,head.localRotation);
            if(!owner.Case.Running || !owner.Calibrated || owner.QuestControls.InputBlocked ||
                owner.QuestControls.MovingPanel || !owner.QuestControls.HasFocus || owner.StationInputBlocked)
            {
                Suspend();
                return;
            }
            if(awaitingNeutral)
            {
                if(move.magnitude>.20f || Mathf.Abs(turn)>.32f)return;
                awaitingNeutral=false;
            }
            if(Mathf.Abs(turn)<.32f)turnArmed=true;
            if(turnArmed && Mathf.Abs(turn)>.72f)
            {
                offset.RotateAround(head.position,Vector3.up,Mathf.Sign(turn)*30);
                turnArmed=false;
            }
            float strength=Mathf.InverseLerp(.20f,1,move.magnitude);
            if(strength<=0 || !owner.Approach.Visible)return;
            Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
            if(forward.sqrMagnitude<.005f)forward=Vector3.Cross(head.right,Vector3.up);
            forward.Normalize();
            var input=move.normalized;
            var delta=(forward*input.y+Vector3.Cross(Vector3.up,forward)*input.x)*(WalkSpeed*strength*Mathf.Clamp(dt,0,.05f));
            offset.position+=owner.Approach.WalkDelta(head.position,delta);
        }
    }
}
