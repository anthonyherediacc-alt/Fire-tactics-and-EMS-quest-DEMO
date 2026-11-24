using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EMS.Training
{
    public static class EMSMaskSurface
    {
        // Fit once against the supplied face mesh, then let the head bone carry the assembly.
        public static Dictionary<MeshFilter,Mesh> Fit(Transform mask,Transform patient)
        {
            var originals=new Dictionary<MeshFilter,Mesh>();
            var skin=patient.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r=>r.name=="AvatarHead"||r.name=="Human");if(!skin)return originals;
            var baked=new Mesh();skin.BakeMesh(baked);var p=baked.vertices.Select(v=>mask.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();var all=baked.triangles;Object.Destroy(baked);
            var tri=new List<int>();for(int i=0;i<all.Length;i+=3){var c=(p[all[i]]+p[all[i+1]]+p[all[i+2]])/3;if(Mathf.Abs(c.x)<.10f&&Mathf.Abs(c.z)<.11f&&c.y>-.04f)tri.AddRange(new[]{all[i],all[i+1],all[i+2]});}
            bool Height(float x,float z,out float height)
            {
                height=-100;bool hit=false;
                for(int i=0;i<tri.Count;i+=3){var A=p[tri[i]];var B=p[tri[i+1]];var C=p[tri[i+2]];if(x<Mathf.Min(A.x,B.x,C.x)||x>Mathf.Max(A.x,B.x,C.x)||z<Mathf.Min(A.z,B.z,C.z)||z>Mathf.Max(A.z,B.z,C.z))continue;
                    float d=(B.z-C.z)*(A.x-C.x)+(C.x-B.x)*(A.z-C.z);if(Mathf.Abs(d)<.00000001f)continue;float a=((B.z-C.z)*(x-C.x)+(C.x-B.x)*(z-C.z))/d,b=((C.z-A.z)*(x-C.x)+(A.x-C.x)*(z-C.z))/d,c=1-a-b;if(a<0||b<0||c<0)continue;height=Mathf.Max(height,a*A.y+b*B.y+c*C.y);hit=true;}
                return hit;
            }
            foreach(var filter in mask.GetComponentsInChildren<MeshFilter>(true))
            {
                bool shell=filter.name=="Transparent facial shell",rim=filter.name=="Soft contoured face seal";if(!shell&&!rim)continue;
                var mesh=Object.Instantiate(filter.sharedMesh);mesh.name=filter.sharedMesh.name+" - fitted face";originals[filter]=filter.sharedMesh;var vertices=mesh.vertices;
                for(int i=0;i<vertices.Length;i++)
                {
                    var v=mask.InverseTransformPoint(filter.transform.TransformPoint(vertices[i]));
                    if(Height(v.x,v.z,out float top))
                    {
                        if(shell)v.y=Mathf.Max(v.y,top+.007f);
                        else {float nominal=.009f*Mathf.Clamp(v.z/.059f,-1,1)-.007f;v.y=top+.003f+(v.y-nominal);}
                    }
                    vertices[i]=filter.transform.InverseTransformPoint(mask.TransformPoint(v));
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();filter.sharedMesh=mesh;
            }
            return originals;
        }
        public static void Restore(Dictionary<MeshFilter,Mesh> originals)
        {if(originals==null)return;foreach(var pair in originals)if(pair.Key){var fitted=pair.Key.sharedMesh;pair.Key.sharedMesh=pair.Value;if(fitted!=pair.Value)Object.Destroy(fitted);}originals.Clear();}
    }
}
