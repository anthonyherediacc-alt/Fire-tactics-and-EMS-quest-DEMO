using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    public sealed class StationRoleCue : MonoBehaviour
    {
        public ScenarioRoleVisibility Role { get; internal set; }
    }

    // Staged vehicles and labels are station-relative. Simulation, role selection and
    // pause own the clock elsewhere. The compound remains one place across a handoff.
    public sealed class StationRolePresentation : MonoBehaviour
    {
        public static readonly Vector3 EngineFootprint = new Vector3(3.4f,3.3f,9.7f);
        EMSTrainingController owner;
        Vector3 enginePosition;
        bool hasEngine;
        GameObject fireCue, medicCue, commonCue;
        AudioSource acknowledgement;
        Material backing;
        Mesh plateMesh;

        public static StationRolePresentation Apply(Transform station, EMSTrainingController owner)
        {
            var profile = owner.Case.Dock3.RoleFlowDefinition;
            if (profile == null) return null;
            var anchors = station.GetComponentsInChildren<Transform>(true);
            var fire = anchors.FirstOrDefault(t=>t.name==profile.fire.stageAnchor);
            var ems = anchors.FirstOrDefault(t=>t.name==profile.ems.stageAnchor);
            if (!fire || !ems) return null;

            var root = new GameObject("Station crew staging");
            root.transform.SetParent(station,false);
            var staging=root.AddComponent<StationRolePresentation>();
            staging.owner=owner;
            staging.Build(station.InverseTransformPoint(fire.TransformPoint(profile.fire.stageOffset)),
                station.InverseTransformPoint(ems.TransformPoint(profile.ems.stageOffset)), profile);
            return staging;
        }

        void Build(Vector3 fire,Vector3 ems,MissionFlowDefinition profile)
        {
            var model=Resources.Load<GameObject>("StationFireEngine");
            if (model)
            {
                var engine=Instantiate(model,transform,false);
                engine.name="Station 3 Engine";
                hasEngine=true;
                enginePosition=fire+profile.fire.vehicleOffset;
                engine.transform.localPosition=enginePosition;
                foreach(var mesh in engine.GetComponentsInChildren<MeshRenderer>())
                {
                    mesh.shadowCastingMode=ShadowCastingMode.Off;
                    mesh.lightProbeUsage=LightProbeUsage.Off;
                    mesh.reflectionProbeUsage=ReflectionProbeUsage.Off;
                }
            }
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return;
            backing=new Material(shader){name="Station crew sign enamel",color=new Color32(31,47,54,255)};
            plateMesh=new Mesh{name="Common staging placard"};
            plateMesh.vertices=new[]{
                new Vector3(-.68f,-.285f,0),new Vector3(.68f,-.285f,0),new Vector3(.68f,.285f,0),new Vector3(-.68f,.285f,0),
                new Vector3(-.39f,-1.17f,0), new Vector3(-.345f,-1.17f,0),new Vector3(-.345f,-.26f,0),new Vector3(-.39f,-.26f,0),
                new Vector3(.345f,-1.17f,0),new Vector3(.39f,-1.17f,0),new Vector3(.39f,-.26f,0),new Vector3(.345f,-.26f,0)
            };
            plateMesh.triangles=new[]{0,2,1,0,3,2,4,6,5,4,7,6,8,10,9,8,11,10};
            plateMesh.RecalculateBounds();
            plateMesh.UploadMeshData(true);

            fireCue=Placard(profile.fire.callSign,"Hose line",fire+new Vector3(1.05f,1.13f,1.88f),0,
                ScenarioRoleVisibility.FireInteractable,new Color32(248,204,130,255));
            medicCue=Placard(profile.ems.callSign,"Triage intake",ems+new Vector3(.72f,1.10f,.58f),0,
                ScenarioRoleVisibility.EMSInteractable,new Color32(161,228,214,255));
            commonCue=Placard("TRANSFER ROUTE","Keep clear",ems+new Vector3(2.22f,1.15f,1.12f),180,
                ScenarioRoleVisibility.SharedClue,new Color32(229,236,228,255));
            acknowledgement=new GameObject("Staging signal source").AddComponent<AudioSource>();
            acknowledgement.transform.SetParent(transform,false);
            acknowledgement.playOnAwake=false;
            acknowledgement.spatialBlend=1;
            acknowledgement.rolloffMode=AudioRolloffMode.Logarithmic;
            acknowledgement.minDistance=1.35f;
            acknowledgement.maxDistance=14;
            acknowledgement.clip=Resources.Load<AudioClip>("StationRoleSignal");
            owner.Case.Dock3.Flow.PhaseChanged+=PlayCue;
        }

        void PlayCue(MissionPhase phase)
        {
            if(!acknowledgement || !acknowledgement.clip || !isActiveAndEnabled ||
                phase==MissionPhase.IncidentStabilized || !owner.Case.Running) return;
            Transform source=phase==MissionPhase.VictimHandoff ? commonCue.transform :
                owner.Case.Dock3.Flow.Roles.ActiveRole==PlayerRole.Fire ? fireCue.transform : medicCue.transform;
            acknowledgement.transform.position=source.position;
            acknowledgement.volume=EMSSoundMix.Gain(EMSSoundGroup.Interface);
            if(acknowledgement.volume>0)acknowledgement.Play();
        }

        GameObject Placard(string title,string action,Vector3 local,float yaw,ScenarioRoleVisibility role,Color tint)
        {
            var go=new GameObject(role+" / "+title);
            go.transform.SetParent(transform,false);
            go.transform.SetLocalPositionAndRotation(local,Quaternion.Euler(0,yaw,0));
            go.AddComponent<StationRoleCue>().Role=role;
            go.AddComponent<MeshFilter>().sharedMesh=plateMesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=backing;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;

            var font=Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF");
            Label(go.transform,font,title,new Vector3(0,.105f,-.004f),2.3f,tint,true);
            Label(go.transform,font,action,new Vector3(0,-.11f,-.004f),1.6f,Color.white,false);
            return go;
        }

        static void Label(Transform parent,TMP_FontAsset font,string text,Vector3 local,float size,Color color,bool bold)
        {
            var go=new GameObject(text,typeof(RectTransform));
            go.transform.SetParent(parent,false);
            go.transform.localPosition=local;
            var label=go.AddComponent<TextMeshPro>();
            label.font=font;
            label.text=text;
            label.fontSize=size;
            label.color=color;
            label.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
            label.alignment=TextAlignmentOptions.Center;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta=new Vector2(1.26f,.24f);
        }

        public Vector3 ConstrainEngineStep(Vector3 stationLocalEye,Vector3 stationLocalStep)
        {
            if(!hasEngine) return stationLocalStep;
            bool Occupied(Vector3 p)
            {
                var d=p-enginePosition;
                return Mathf.Abs(d.x)<EngineFootprint.x*.5f && Mathf.Abs(d.z)<EngineFootprint.z*.5f;
            }
            if(!Occupied(stationLocalEye+stationLocalStep)||Occupied(stationLocalEye)) return stationLocalStep;
            var x=new Vector3(stationLocalStep.x,0,0);
            var z=new Vector3(0,0,stationLocalStep.z);
            if(!Occupied(stationLocalEye+x) && (Mathf.Abs(x.x)>=Mathf.Abs(z.z) || Occupied(stationLocalEye+z)))return x;
            return !Occupied(stationLocalEye+z)?z:Vector3.zero;
        }

        public void UpdatePresentation(bool immersive)
        {
            if (gameObject.activeSelf != immersive) gameObject.SetActive(immersive);
            if (!immersive) return;
            if(acknowledgement && acknowledgement.isPlaying && !owner.Case.Running)acknowledgement.Stop();
            var mission=owner.Case.Dock3;
            var roles=mission.Flow.Roles;
            if (fireCue) fireCue.SetActive(roles.Allows(ScenarioRoleVisibility.FireInteractable) && !mission.AtIncident);
            if (medicCue) medicCue.SetActive(roles.Allows(ScenarioRoleVisibility.EMSInteractable) && !owner.Case.Complete);
            if (commonCue) commonCue.SetActive(roles.Allows(ScenarioRoleVisibility.SharedClue) && mission.AtIncident);
        }

        void OnDestroy()
        {
            if(owner)owner.Case.Dock3.Flow.PhaseChanged-=PlayCue;
            if(backing)Destroy(backing);
            if(plateMesh)Destroy(plateMesh);
        }
    }
}
