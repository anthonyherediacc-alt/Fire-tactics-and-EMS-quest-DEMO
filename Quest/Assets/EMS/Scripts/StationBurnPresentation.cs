using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EMS.Training
{
    [DefaultExecutionOrder(650)]
    public sealed class StationBurnPresentation : MonoBehaviour
    {
        sealed class Site
        {
            public SkinnedMeshRenderer Skin;
            public Material[] Rest, Injured;
            public Material Mark;
            public Transform Bone;
            public Vector3 Offset, Radii;
            public Quaternion Axes;
        }
        EMSTrainingController owner;
        readonly List<Site> sites=new List<Site>();
        Renderer[] patientSurfaces;
        bool showing, concealed;
        bool[] oldCull;

        public void Initialize(EMSTrainingController c)
        {
            owner=c;
            var nodes=c.patient.GetComponentsInChildren<Transform>(true);
            var skins=c.patient.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            void Add(string mesh,string joint,Vector3 offset,Vector3 radii,float kind)
            {
                var skin=skins.First(r=>r.name==mesh);
                var bone=nodes.First(t=>t.name==joint);
                var mark=new Material(Resources.Load<Shader>("StationBurn")){name="Crash moulage "+mesh};
                mark.SetFloat("_SiteKind",kind);
                string prefix=kind==0?"StationFace":kind==1?"StationHand":"StationSleeve";
                mark.SetTexture("_SkinDetail",Resources.Load<Texture2D>("StationSkinDetail"));
                mark.SetTexture("_BurnMap",Resources.Load<Texture2D>(prefix+"Burn"));
                mark.SetTexture("_SurfaceMap",Resources.Load<Texture2D>(prefix+"Relief"));
                var s=new Site{Skin=skin,Rest=skin.sharedMaterials,Mark=mark,Bone=bone,Radii=radii,
                    Offset=bone.InverseTransformPoint(bone.position+c.patient.rotation*offset),Axes=Quaternion.Inverse(bone.rotation)*c.patient.rotation};
                s.Injured=s.Rest.Concat(new[]{mark}).ToArray();
                sites.Add(s);
            }
            Add("AvatarHead","eye.L",new Vector3(.019f,-.007f,-.025f),new Vector3(.055f,.045f,.049f),0);
            Add("AvatarBody","wrist.L",new Vector3(.012f,.015f,-.059f),new Vector3(.063f,.049f,.108f),1);
            Add("outfit_top","lowerarm02.L",new Vector3(.004f,.014f,-.01f),new Vector3(.060f,.062f,.127f),2);
        }
        void LateUpdate()
        {
            if(!owner)return;
            bool hide=owner.Case.Dock3.Active&&!owner.Case.Dock3.AtIncident;
            if(hide!=concealed)
            {
                if(hide){
                    patientSurfaces=owner.patient.GetComponentsInChildren<Renderer>(true);
                    oldCull=patientSurfaces.Select(r=>r.forceRenderingOff).ToArray();
                }
                for(int i=0;i<patientSurfaces.Length;i++)if(patientSurfaces[i])patientSurfaces[i].forceRenderingOff=hide||oldCull[i];
                concealed=hide;
            }
            bool enabledNow=owner.Case.Dock3.Active && !hide;
            foreach(var s in sites)
            {
                if(showing!=enabledNow)s.Skin.sharedMaterials=enabledNow?s.Injured:s.Rest;
                if(enabledNow)s.Mark.SetMatrix("_WorldToSite",Matrix4x4.TRS(s.Bone.TransformPoint(s.Offset),s.Bone.rotation*s.Axes,s.Radii).inverse);
            }
            showing=enabledNow;
        }
        void OnDestroy(){foreach(var s in sites){if(s.Skin&&showing)s.Skin.sharedMaterials=s.Rest;if(s.Mark)Destroy(s.Mark);}}
    }
}
