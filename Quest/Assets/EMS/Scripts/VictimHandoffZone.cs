using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;

namespace EMS.Training
{
    // A constrained transfer for the fictional exercise. The spatial anchor remains at the crash.
    [DefaultExecutionOrder(520)]
    public sealed class VictimHandoffZone : MonoBehaviour
    {
        static readonly ProfilerMarker TransferStep = new ProfilerMarker("EMS.Station.VictimTransfer");
        enum TransferMotion { Ready, Held, Returning, Lowering, Received }
        VictimTransferDefinition tuning;
        EMSTrainingController owner;
        Transform sceneParent, sheet, mat, rails, patient;
        Transform floorBlood;
        Material fabric, railMaterial, matMaterial, paint;
        Collider receiving;
        Transform[] handles;
        Vector3 sceneLocalPosition, floorBloodPosition, sheetCenter, matOffset, grabOffset, handAtGrab;
        Quaternion sceneLocalRotation,floorBloodRotation;
        Vector3 velocity, motionFrom, motionTo;
        float motionDuration,motionClock,aiAt=-1,builtLength;
        bool locked, displaced, triggerGrab, scripted;
        bool matReady, inspectedMat;
        int encounter=-1;
        Transform heldGrip;
        TransferMotion motion;
        public bool Carrying => motion is TransferMotion.Held or TransferMotion.Lowering;
        public bool OnMat => locked && motion==TransferMotion.Received;
        public bool SceneLocked => locked;
        public bool CanTransfer => locked && owner.Calibrated && !owner.Placement.Editing &&
            !owner.Case.Complete && owner.Case.Dock3.CanTransferVictim;
        public Pose ScenePose => !locked ? new Pose(patient.position,patient.rotation) :
            new Pose(sceneParent?sceneParent.TransformPoint(sceneLocalPosition):sceneLocalPosition,
                sceneParent?sceneParent.rotation*sceneLocalRotation:sceneLocalRotation);
        public Vector3 MatPatientPosition => ScenePose.position+matOffset;
        public string Hint => OnMat ? matReady ? "Victim on the triage mat." : "EMS received the patient." :
            Carrying ? "Move over the mat, then release." :
            matReady ? "Grip either amber handle. A teammate supports the opposite end." : "Signal the crew to stage the victim for EMS.";

        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;
            tuning=owner.Case.Dock3.RoleFlowDefinition.transfer;
            patient=controller.patient;
            floorBlood=patient.Find("Floor blood deposit");
            if(floorBlood)
            {
                floorBloodPosition=floorBlood.localPosition;
                floorBloodRotation=floorBlood.localRotation;
            }
        }

        void Capture()
        {
            sceneParent=patient.parent;
            sceneLocalPosition=patient.localPosition;
            sceneLocalRotation=patient.localRotation;
            locked=true;
            owner.Case.Dock3.RequiresPhysicalHandoff=true;
            motion=TransferMotion.Ready;
            aiAt=-1;
            float head=0,feet=1.85f;
            foreach(var bone in patient.GetComponentsInChildren<Transform>(true))
            {
                if(bone.name=="head")head=patient.InverseTransformPoint(bone.position).z;
                if(bone.name=="foot.L")feet=patient.InverseTransformPoint(bone.position).z;
            }
            sheetCenter=new Vector3(0,.021f,(head+feet)/2);
            float length=Mathf.Clamp(Mathf.Abs(head-feet)+.30f,1.86f,2.28f);
            if(!sheet || !Mathf.Approximately(builtLength,length))Build(length);
        }

        void Build(float length)
        {
            if(sheet)Destroy(sheet.gameObject);
            if(mat)Destroy(mat.gameObject);
            builtLength=length;
            if(!fabric)
            {
                fabric=Surface("Rescue canvas",new Color32(49,66,71,255));
                railMaterial=Surface("Rescue grip",new Color32(233,162,69,255));
                matMaterial=Surface("Triage mat vinyl",new Color32(31,87,83,255));
                paint=Surface("Triage mat guides",new Color32(179,221,214,255));
            }
            sheet=new GameObject("Rescue sheet").transform;
            sheet.gameObject.AddComponent<StationRoleCue>().Role=ScenarioRoleVisibility.FireInteractable;
            Part(sheet,"Canvas",new Vector3(0,-.008f,0),new Vector3(.73f,.018f,length),fabric);
            rails=new GameObject("Rescue sheet handles").transform;
            rails.SetParent(sheet,false);
            handles=new Transform[2];
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                handles[i]=Part(rails,"Rescue carry grip "+i,new Vector3(side*.455f,.030f,0),new Vector3(.048f,.052f,.36f),railMaterial);
                for(int end=-1;end<=1;end+=2)
                    Part(rails,"Webbing loop",new Vector3(side*.405f,.017f,end*.145f),new Vector3(.115f,.029f,.043f),fabric);
            }
            mat=new GameObject("Victim handoff zone").transform;
            mat.gameObject.AddComponent<StationRoleCue>().Role=ScenarioRoleVisibility.SharedClue;
            Part(mat,"Triage mat",new Vector3(0,.012f,0),new Vector3(.94f,.032f,length+.20f),matMaterial);
            for(int side=-1;side<=1;side+=2)
            {
                Part(mat,"Triage mat guide",new Vector3(side*.418f,.029f,0),new Vector3(.022f,.004f,length-.02f),paint);
                Part(mat,"Triage end stripe",new Vector3(0,.029f,side*length*.474f),new Vector3(.84f,.004f,.019f),paint);
            }
            var volume=mat.gameObject.AddComponent<BoxCollider>();
            volume.center=Vector3.up*.18f;
            // Test the carried sheet's centre to give deliberate placement without demanding precision.
            volume.size=new Vector3(1.00f,.60f,.90f);
            volume.isTrigger=true;
            receiving=volume;
            sheet.gameObject.SetActive(false);
            mat.gameObject.SetActive(false);
        }

        static Material Surface(string name,Color color)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            var material=new Material(shader){name=name,color=color};
            material.SetFloat("_Smoothness",.33f);
            return material;
        }

        static Transform Part(Transform parent,string name,Vector3 position,Vector3 size,Material material)
        {
            var item=GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name=name;
            var collider=item.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            item.transform.SetParent(parent,false);
            item.transform.SetLocalPositionAndRotation(position,Quaternion.identity);
            item.transform.localScale=size;
            var renderer=item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return item.transform;
        }

        void LateUpdate()
        {
            if(!owner||!patient)return;
            var scene=owner.Case;
            if(encounter!=scene.EncounterNumber || !scene.Dock3.Active || owner.Placement.Editing)
            {
                Restore();
                encounter=scene.EncounterNumber;
            }
            if(!scene.Dock3.Active || !owner.Calibrated || owner.Placement.Editing)return;
            if(!locked)Capture();
            bool immersive=owner.Approach.Immersive;
            SceneAlignment();
            if(!immersive && displaced)
            {
                // A physical passthrough registration always returns to the calibrated anchor.
                SetPatient(ScenePose.position);
                displaced=false;
            }
            else if(immersive && matReady && OnMat && !displaced)
                SetPatient(MatPatientPosition+Vector3.up*.032f);
            bool visible=immersive && matReady && scene.Dock3.AtIncident && (CanTransfer||OnMat||Carrying);
            sheet.gameObject.SetActive(visible);
            mat.gameObject.SetActive(visible);
            rails.gameObject.SetActive(visible&&!OnMat);
            receiving.enabled=visible&&CanTransfer;
            if(scene.Running && CanTransfer)
            {
                if(motion==TransferMotion.Held && (owner.StationInputBlocked || !owner.QuestControls || !owner.QuestControls.HasFocus))
                    ReturnToPickup();
                if(scene.Dock3.Lead==Dock3Role.EMS && motion==TransferMotion.Ready)
                {
                    if(aiAt<0)aiAt=scene.Elapsed+tuning.crewReadySeconds;
                    if(scene.Elapsed>=aiAt)AssistTransfer();
                }
                Step(Mathf.Min(Time.unscaledDeltaTime,.05f),immersive);
            }
            if(visible)sheet.SetPositionAndRotation(patient.TransformPoint(sheetCenter),patient.rotation);
        }

        void SceneAlignment()
        {
            if(!owner.Approach.TransferAreaReady)return;
            var site=owner.Approach.IncidentPose;
            if(!inspectedMat)
            {
                if(!owner.Approach.Immersive)return;
                inspectedMat=true;
                foreach(var offset in tuning.matOffsets)
                {
                    matOffset=Vector3.ProjectOnPlane(site.rotation*offset,Vector3.up);
                    var origin=ScenePose.position;
                    matReady=ClearTransferPath(origin,origin+matOffset);
                    if(matReady)break;
                }
            }
            Vector3 center=MatPatientPosition+patient.TransformVector(sheetCenter);
            center.y=ScenePose.position.y;
            mat.SetPositionAndRotation(center,ScenePose.rotation);
        }

        bool InOpenSpace(Vector3 actorRoot)
        {
            Vector3 center=actorRoot+patient.TransformVector(sheetCenter);
            Vector3 right=patient.right*.41f, end=patient.forward*(builtLength*.45f);
            return owner.Approach.TransferFloorOpen(center) &&
                owner.Approach.TransferFloorOpen(center+right+end) &&
                owner.Approach.TransferFloorOpen(center+right-end) &&
                owner.Approach.TransferFloorOpen(center-right+end) &&
                owner.Approach.TransferFloorOpen(center-right-end);
        }

        bool ClearTransferPath(Vector3 start,Vector3 end)
        {
            float distance=Vector3.ProjectOnPlane(end-start,Vector3.up).magnitude;
            int segments=Mathf.Max(1,Mathf.CeilToInt(distance/.10f));
            for(int i=1;i<=segments;i++)
                if(!InOpenSpace(Vector3.Lerp(start,end,(float)i/segments)))return false;
            return true;
        }

        public bool DriveHand(Transform grip,bool gripPressed,bool gripping,Ray aim,bool triggerPressed,bool triggerHeld)
        {
            if(!CanTransfer || !owner.Approach.Immersive || !matReady || owner.Case.Dock3.Lead!=Dock3Role.Fire)
                return false;
            if(heldGrip==grip && motion==TransferMotion.Held)
            {
                if(triggerGrab?triggerHeld:gripping)return true;
                heldGrip=null;
                if(InsideReceivingZone(patient.TransformPoint(sheetCenter)))
                {
                    BeginMotion(TransferMotion.Lowering,MatPatientPosition+Vector3.up*.032f,tuning.settleSeconds,false);
                }
                else ReturnToPickup();
                return true;
            }
            // A deliberate regrip can catch a visible handle while the sheet returns.
            if(motion is not (TransferMotion.Ready or TransferMotion.Returning) ||
                owner.StationInputBlocked || !sheet.gameObject.activeInHierarchy)
                return false;
            bool close=false, pointed=false;
            foreach(var marker in handles)
            {
                Vector3 offset=marker.position-grip.position;
                close|=offset.sqrMagnitude<tuning.reach*tuning.reach;
                float distance=Vector3.Dot(marker.position-aim.origin,aim.direction);
                pointed|=distance>0 && distance<tuning.rayReach &&
                    (aim.GetPoint(distance)-marker.position).sqrMagnitude<tuning.rayTolerance*tuning.rayTolerance;
            }
            if(!(gripPressed&&close) && !(triggerPressed&&pointed))return false;
            triggerGrab=!(gripPressed&&close);
            heldGrip=grip;
            handAtGrab=grip.position;
            grabOffset=patient.position;
            velocity=Vector3.zero;
            motion=TransferMotion.Held;
            return true;
        }

        public void LoseHand(Transform grip)
        {
            if(motion==TransferMotion.Held && heldGrip==grip)ReturnToPickup();
        }

        bool InsideReceivingZone(Vector3 center)
        {
            if(!receiving || !receiving.enabled)return false;
            var box=(BoxCollider)receiving;
            Vector3 p=box.transform.InverseTransformPoint(center)-box.center;
            Vector3 radius=box.size*.5f;
            return Mathf.Abs(p.x)<=radius.x && Mathf.Abs(p.y)<=radius.y && Mathf.Abs(p.z)<=radius.z;
        }

        public bool AssistTransfer()
        {
            if(!CanTransfer || motion is TransferMotion.Lowering or TransferMotion.Received)return false;
            heldGrip=null;
            SceneAlignment();
            Vector3 target=owner.Approach.Immersive && matReady ? MatPatientPosition+Vector3.up*.032f : ScenePose.position;
            BeginMotion(TransferMotion.Lowering,target,tuning.assistSeconds,true);
            return true;
        }

        void BeginMotion(TransferMotion state,Vector3 target,float seconds,bool assist)
        {
            motion=state;
            motionFrom=patient.position;
            motionTo=target;
            motionClock=0;
            motionDuration=seconds;
            scripted=assist;
            velocity=Vector3.zero;
        }

        void ReturnToPickup()
        {
            heldGrip=null;
            BeginMotion(TransferMotion.Returning,ScenePose.position,tuning.returnSeconds,false);
        }

        void Step(float dt,bool immersive)
        {
            using var sample=TransferStep.Auto();
            if(motion==TransferMotion.Held)
            {
                if(!heldGrip){ReturnToPickup();return;}
                Vector3 relative=heldGrip.position-handAtGrab;
                var anchor=ScenePose.position;
                Vector3 horizontal=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(grabOffset+relative-anchor,Vector3.up),tuning.maxCarry);
                Vector3 target=anchor+horizontal+Vector3.up*Mathf.Clamp(.08f+relative.y,.04f,tuning.liftLimit);
                Vector3 next=Vector3.SmoothDamp(patient.position,target,ref velocity,tuning.carryDamping,tuning.carrySpeed,dt);
                // The sheet cannot cross the station geometry between the pickup and receiving mat.
                if(InOpenSpace(next))SetPatient(next);
                else velocity=Vector3.zero;
                return;
            }
            if(motion is not (TransferMotion.Returning or TransferMotion.Lowering))return;
            motionClock=Mathf.Min(motionDuration,motionClock+dt);
            float t=motionClock/motionDuration;
            if(immersive && matReady)
            {
                Vector3 point=Vector3.Lerp(motionFrom,motionTo,t*t*(3-2*t));
                if(scripted)point+=Vector3.up*(Mathf.Sin(Mathf.PI*t)*.16f);
                if(InOpenSpace(point) || t>=1)SetPatient(point);
            }
            if(t<1)return;
            if(motion==TransferMotion.Lowering && owner.Case.Dock3.ConfirmVictimTransfer(scripted))
                motion=TransferMotion.Received;
            else motion=TransferMotion.Ready;
        }

        void SetPatient(Vector3 position)
        {
            patient.position=position;
            displaced=(position-ScenePose.position).sqrMagnitude>.000001f;
            if(floorBlood)
                floorBlood.SetPositionAndRotation(ScenePose.position+patient.TransformVector(floorBloodPosition),
                    ScenePose.rotation*floorBloodRotation);
        }

        void Restore()
        {
            if(locked)
            {
                if(displaced && sceneParent==patient.parent)
                    patient.SetLocalPositionAndRotation(sceneLocalPosition,sceneLocalRotation);
                if(floorBlood)floorBlood.SetLocalPositionAndRotation(floorBloodPosition,floorBloodRotation);
            }
            heldGrip=null;
            locked=displaced=matReady=inspectedMat=false;
            motion=TransferMotion.Ready;
            if(sheet)sheet.gameObject.SetActive(false);
            if(mat)mat.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if(sheet)Destroy(sheet.gameObject);
            if(mat)Destroy(mat.gameObject);
            if(fabric)Destroy(fabric);
            if(railMaterial)Destroy(railMaterial);
            if(matMaterial)Destroy(matMaterial);
            if(paint)Destroy(paint);
        }
    }
}

