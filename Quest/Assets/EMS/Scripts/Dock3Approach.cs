using System.Linq;
using TMPro;
using UnityEngine;

namespace EMS.Training
{
    [DefaultExecutionOrder(560)]
    public sealed class Dock3Approach : MonoBehaviour
    {
        EMSTrainingController owner;
        Transform station, landmark, start, entry, incident;
        TextMeshPro sign;
        Transform[] stops;
        Transform fireStagingAnchor, emsStagingAnchor;
        StationRolePresentation staging;
        StationWalkMap walkMap;
        StationArtDirection art;
        StationZoneLighting lighting;
        StationDressingPlan dressingPlan;
        StationDressingView dressing;
        bool dressingLoaded;
        Vector3 arrival;
        bool doorway,arrivedByWalking;
        int lastStop=-1, run=-1;
        bool wasImmersive;
        Quaternion siteRotation;
        public bool Immersive => owner.PracticeEnvironment && owner.PracticeEnvironment.FullSizeActive;
        public bool Miniature => !Immersive;
        public Pose IncidentPose => new Pose(incident.position,siteRotation);
        public bool Visible => station && station.gameObject.activeSelf;
        public Transform CurrentLandmark => landmark;
        public bool TransferAreaReady => Visible && owner.Case.Dock3.AtIncident && lastStop==owner.Case.Dock3.RouteStop;
        public bool TransferFloorOpen(Vector3 world) => !Visible || walkMap==null || walkMap.IsOpen(station.InverseTransformPoint(world));
        public void Initialize(EMSTrainingController c) { owner=c; }

        void Build()
        {
            var definition=owner.Case.Dock3.Definition;
            if(definition.environment=="Dock3Station")
            {
                var profile=Resources.Load<TextAsset>("StationDressingProfile");
                if(profile && !StationDressingPlan.TryRead(profile.text,out dressingPlan,out string error))
                    Debug.LogWarning("Station dressing profile skipped. "+error);
            }
            station=Instantiate(Resources.Load<GameObject>(definition.environment)).transform;
            station.name="Station 3 gas station";
            if(definition.environment=="Dock3Station")
            {
                lighting=StationZoneLighting.Load();
                art=StationArtDirection.Apply(station);
            }
            walkMap=StationWalkMap.Load(definition.environment);
            var nodes=station.GetComponentsInChildren<Transform>(true);
            var roleFlow=owner.Case.Dock3.RoleFlowDefinition;
            if(roleFlow!=null)
            {
                fireStagingAnchor=nodes.FirstOrDefault(t=>t.name==roleFlow.fire.stageAnchor);
                emsStagingAnchor=nodes.FirstOrDefault(t=>t.name==roleFlow.ems.stageAnchor);
                staging=StationRolePresentation.Apply(station,owner);
            }
            stops=definition.route.Select(s=>{
                var marker=new GameObject(s.id).transform;
                marker.SetParent(nodes.First(t=>t.name==s.anchor),false);
                marker.localPosition=s.localOffset;
                return marker;
            }).ToArray();
            start=stops[0];entry=stops[1];incident=stops[stops.Length-1];
            landmark=new GameObject("Next location",typeof(RectTransform)).transform;
            landmark.SetParent(station,false);
            sign=landmark.gameObject.AddComponent<TextMeshPro>();
            sign.font=Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF");
            sign.alignment=TextAlignmentOptions.Center;sign.fontSize=2.0f;sign.color=new Color32(255,206,99,255);
            sign.rectTransform.sizeDelta=new Vector2(3.7f,.9f);
            sign.fontStyle=FontStyles.Bold; sign.textWrappingMode=TextWrappingModes.NoWrap;
        }

        public bool TryRoleStage(PlayerRole role,out Pose pose)
        {
            pose=default;
            var profile=owner.Case.Dock3.RoleFlowDefinition;
            if(profile==null || !Visible)return false;
            var anchor=role==PlayerRole.Fire ? fireStagingAnchor : emsStagingAnchor;
            if(!anchor)return false;
            var definition=role==PlayerRole.Fire ? profile.fire : profile.ems;
            pose=new Pose(anchor.TransformPoint(definition.stageOffset),station.rotation);
            return true;
        }

        void PositionStop()
        {
            var m=owner.Case.Dock3;
            var head=owner.viewCamera.transform;
            var walking=owner.QuestControls.Walking;
            // HMD yaw and height belong to the wearer through every voluntary location cut.
            station.localScale=Vector3.one*(Immersive?1:.038f);
            station.rotation=siteRotation;
            if(!Immersive)
            {
                station.position=owner.patient.position+owner.patient.right*.94f+Vector3.up*.82f;
            }
            else
            {
                walking.EnterStation();
                var destination=stops[m.RouteStop];
                var physicalEye=walking.PhysicalHeadPosition;
                var origin=owner.IncidentOrigin.position;
                physicalEye.y=origin.y;
                Pose stage=default;
                bool starting=lastStop<0 && TryRoleStage(m.Flow.Roles.StartingRole,out stage);
                Vector3 alignment=(m.AtIncident?origin:physicalEye)-
                    (starting&&!m.AtIncident?stage.position:destination.position);
                if(lastStop>=0 && arrivedByWalking && !doorway)
                    walking.PlaceHeadHorizontally(head.position+alignment);
                else if(starting && m.AtIncident)
                    walking.PlaceHeadHorizontally(stage.position+alignment);
                else if(m.AtIncident && lastStop>=0)
                {
                    var approach=Vector3.ProjectOnPlane(stops[lastStop].position-incident.position,Vector3.up).normalized;
                    walking.PlaceHeadHorizontally(origin+approach*1.25f);
                }
                else walking.PlaceHeadHorizontally(physicalEye);
                station.position+=alignment;
            }
            if(!m.AtIncident)
            {
                var from=station.InverseTransformPoint(stops[m.RouteStop].position);
                var to=station.InverseTransformPoint(stops[m.RouteStop+1].position);
                if(m.RouteStop+2==stops.Length)to+=(from-to).normalized*1.25f;
                doorway=false;
                arrival=Immersive&&walkMap!=null?walkMap.ReachableArrival(from,to,out doorway):to;
            }
            arrivedByWalking=false;
            lastStop=m.RouteStop;wasImmersive=Immersive;
        }

        public Vector3 WalkDelta(Vector3 eye,Vector3 step)
        {
            var m=owner.Case.Dock3;
            Vector3 floor=eye;floor.y=0;
            Vector3 target=floor+step;
            Vector3 centre;
            float width;
            if(m.AtIncident)
            {
                centre=owner.IncidentOrigin.position;centre.y=0;width=3.75f;
            }
            else if(walkMap==null)
            {
                Vector3 a=stops[m.RouteStop].position,b=stops[m.RouteStop+1].position;
                a.y=b.y=0;var segment=b-a;
                centre=a+segment*Mathf.Clamp01(Vector3.Dot(target-a,segment)/Mathf.Max(.0001f,segment.sqrMagnitude));
                width=1.05f;
            }
            else {centre=station.position;centre.y=0;width=16.0f;}
            // When a real step puts the head outside the limit, allow steps toward it and stop
            // outward stick movement. Never move the head in the reverse of the stick direction.
            float radius=Mathf.Max(width,(floor-centre).magnitude);
            var confined=centre+Vector3.ClampMagnitude(target-centre,radius);
            var delta=Vector3.ClampMagnitude(confined-floor,step.magnitude);
            if(walkMap==null)return delta;
            var local=station.InverseTransformDirection(delta);
            var localEye=station.InverseTransformPoint(eye);
            if(staging) local=staging.ConstrainEngineStep(localEye,local);
            return station.TransformDirection(walkMap.Slide(localEye,local));
        }

        public bool PointAtStop(Ray ray)
        {
            if(!Visible || !owner.Case.Running || owner.Case.Dock3.AtIncident || owner.StationInputBlocked)return false;
            float distance=Vector3.Dot(landmark.position-ray.origin,ray.direction);
            if(distance<0 || Vector3.Distance(landmark.position,ray.GetPoint(distance))>(Immersive?1.35f:.12f))return false;
            return owner.Case.Dock3.AdvanceRoute();
        }

        void LateUpdate()
        {
            var mission=owner.Case.Dock3;
            if(!mission.Active||!owner.Calibrated||owner.Placement.Editing)
            {
                if(station)station.gameObject.SetActive(false);
                if(lastStop>=0)owner.QuestControls.Walking.RestoreTrackingSpace();
                lastStop=-1;
                return;
            }
            if(!station)Build();
            bool visible=Immersive||!mission.AtIncident;
            station.gameObject.SetActive(visible);
            if(!visible)return;
            if(staging)staging.UpdatePresentation(Immersive);
            if (Immersive && !dressingLoaded && dressingPlan!=null)
            {
                dressing=StationDressingView.Apply(station,dressingPlan);
                dressingLoaded=true;
            }
            if(dressing)dressing.UpdatePresentation(Immersive,owner.Case.Elapsed);
            var head=owner.viewCamera.transform;
            if(run!=owner.Case.EncounterNumber || wasImmersive!=Immersive || lastStop<0)
            {
                run=owner.Case.EncounterNumber;lastStop=-1;arrivedByWalking=false;
                owner.QuestControls.Walking.RestoreTrackingSpace();
                var gaze=Vector3.ProjectOnPlane(head.forward,Vector3.up);
                var path=Vector3.ProjectOnPlane(station.InverseTransformPoint(entry.position)-station.InverseTransformPoint(start.position),Vector3.up);
                if(lastStop<0 && mission.Flow.Roles.StartingRole==PlayerRole.EMS && TryRoleStage(PlayerRole.EMS,out var warmZone))
                    path=Vector3.ProjectOnPlane(station.InverseTransformVector(incident.position-warmZone.position),Vector3.up);
                if(gaze.sqrMagnitude<.01f)gaze=owner.patient.forward;
                siteRotation=Quaternion.LookRotation(gaze)*Quaternion.Inverse(Quaternion.LookRotation(path));
            }
            if(lastStop!=mission.RouteStop || wasImmersive!=Immersive)PositionStop();
            if(Immersive&&mission.AtIncident)station.position+=owner.IncidentOrigin.position-incident.position;
            if(!Immersive)station.position=owner.patient.position+owner.patient.right*.94f+Vector3.up*.82f;
            if(art)art.SyncStationSpace();
            lighting?.Adapt(station.InverseTransformPoint(head.position),Time.unscaledDeltaTime,Immersive);
            landmark.gameObject.SetActive(!mission.AtIncident);
            if(!mission.AtIncident)
            {
                var next=station.TransformPoint(arrival);
                if(Immersive && owner.Case.Running && !owner.StationInputBlocked &&
                    Vector3.ProjectOnPlane(next-head.position,Vector3.up).sqrMagnitude<.55f*.55f)
                {arrivedByWalking=mission.AdvanceRoute();return;}
                landmark.position=next+Vector3.up*(Immersive?1.65f:.175f);
                var dir=Vector3.ProjectOnPlane(landmark.position-head.position,Vector3.up);
                if(dir.sqrMagnitude>.001f)landmark.rotation=Quaternion.LookRotation(dir);
                landmark.localScale=Vector3.one*(Immersive?1:3);
                sign.text=mission.Definition.route[mission.RouteStop+1].label.ToUpperInvariant();
            }
        }

        void OnDestroy(){if(station)Destroy(station.gameObject);}
    }
}

