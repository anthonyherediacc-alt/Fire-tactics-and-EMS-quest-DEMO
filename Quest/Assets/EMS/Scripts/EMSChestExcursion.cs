using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    // Local additive excursion keeps the face, patient anchor, and baseline animation independent.
    public sealed class EMSChestExcursion : MonoBehaviour
    {
        struct Surface {public SkinnedMeshRenderer Skin;public Mesh Original,Animated;public int Shape;}
        readonly List<Surface> surfaces=new List<Surface>();
        Transform chestMarker;
        bool prepared;
        public void Initialize(Transform marker){chestMarker=marker;}
        public void SetRise(float fraction)
        {
            if(!prepared&&fraction>.001f&&chestMarker){
                prepared=true;
                foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(skin.name=="outfit_top"||skin.name=="AvatarBody")Prepare(skin);
            }
            foreach(var surface in surfaces)surface.Skin.SetBlendShapeWeight(surface.Shape,100*fraction);
        }
        void Prepare(SkinnedMeshRenderer skin)
        {
            var original=skin.sharedMesh;var bones=skin.bones;var weights=original.boneWeights;
            if(weights.Length!=original.vertexCount||bones.Length==0)return;
            var baked=new Mesh();skin.BakeMesh(baked);var points=baked.vertices;Destroy(baked);
            var centre=transform.InverseTransformPoint(chestMarker.position);centre.x=0;
            var delta=new Vector3[points.Length];var bind=original.bindposes;
            var inverse=new Matrix4x4[bones.Length];
            for(int i=0;i<bones.Length;i++)if(bones[i])inverse[i]=(bones[i].localToWorldMatrix*bind[i]).inverse;
            for(int i=0;i<points.Length;i++){
                var local=transform.InverseTransformPoint(skin.transform.TransformPoint(points[i]))-centre;
                float r=local.x*local.x/(.19f*.19f)+local.z*local.z/(.20f*.20f);
                float front=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.105f,-.031f,local.y));
                float lift=.030f*front*Mathf.SmoothStep(0,1,Mathf.Clamp01(1-r));
                delta[i]=inverse[weights[i].boneIndex0].MultiplyVector(transform.up*lift);
            }
            var mesh=Instantiate(original);mesh.name=original.name+" with bag-mask chest excursion";
            int shape=mesh.blendShapeCount;mesh.AddBlendShapeFrame("Bag-mask chest rise",100,delta,null,null);
            skin.sharedMesh=mesh;surfaces.Add(new Surface{Skin=skin,Original=original,Animated=mesh,Shape=shape});
        }
        void OnDestroy(){foreach(var s in surfaces){if(s.Skin&&s.Skin.sharedMesh==s.Animated)s.Skin.sharedMesh=s.Original;if(s.Animated)Destroy(s.Animated);}}
    }
}
