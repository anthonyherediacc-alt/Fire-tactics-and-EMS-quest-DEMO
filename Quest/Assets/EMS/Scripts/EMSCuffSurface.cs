using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    // Clips an original fabric overlay from the supplied sleeve and retains its skinning.
    // The underlying clothed patient is unchanged; this is visual fit, not clinical sizing.
    public static class EMSCuffSurface
    {
        struct Vertex { public Vector3 p,n;public Vector2 uv;public float axial;public BoneWeight weight; }
        static BoneWeight Blend(BoneWeight a,BoneWeight b,float t)
        {
            var weights=new Dictionary<int,float>();
            void Add(int index,float value){if(value>0)weights[index]=(weights.TryGetValue(index,out float old)?old:0)+value;}
            Add(a.boneIndex0,a.weight0*(1-t));Add(a.boneIndex1,a.weight1*(1-t));Add(a.boneIndex2,a.weight2*(1-t));Add(a.boneIndex3,a.weight3*(1-t));
            Add(b.boneIndex0,b.weight0*t);Add(b.boneIndex1,b.weight1*t);Add(b.boneIndex2,b.weight2*t);Add(b.boneIndex3,b.weight3*t);
            var list=new List<KeyValuePair<int,float>>(weights);list.Sort((x,y)=>y.Value.CompareTo(x.Value));float total=0;
            for(int i=0;i<Mathf.Min(4,list.Count);i++)total+=list[i].Value;var w=new BoneWeight();
            for(int i=0;i<Mathf.Min(4,list.Count);i++)
            {int index=list[i].Key;float v=list[i].Value/total;if(i==0){w.boneIndex0=index;w.weight0=v;}else if(i==1){w.boneIndex1=index;w.weight1=v;}else if(i==2){w.boneIndex2=index;w.weight2=v;}else{w.boneIndex3=index;w.weight3=v;}}
            return w;
        }
        static List<Vertex> Clip(List<Vertex> input,float plane,bool above)
        {
            var output=new List<Vertex>();if(input.Count==0)return output;var previous=input[input.Count-1];bool wasInside=above?previous.axial>=plane:previous.axial<=plane;
            foreach(var current in input)
            {
                bool inside=above?current.axial>=plane:current.axial<=plane;
                if(inside!=wasInside)
                {float t=(plane-previous.axial)/(current.axial-previous.axial);output.Add(new Vertex{p=Vector3.Lerp(previous.p,current.p,t),n=Vector3.Lerp(previous.n,current.n,t).normalized,uv=Vector2.Lerp(previous.uv,current.uv,t),axial=plane,weight=Blend(previous.weight,current.weight,t)});}
                if(inside)output.Add(current);previous=current;wasInside=inside;
            }
            return output;
        }
        public static SkinnedMeshRenderer Create(Transform body,EMSAssessmentTarget site,Material material,out Mesh fitted,out int samples,out float top)
        {
            return CreateBand(body,EMSCuffFit.ArmPose(site,body),site.Bone.name.EndsWith(".L")?".L":".R","arm",.11f,.14f,.005f,material,out fitted,out samples,out top);
        }
        public static SkinnedMeshRenderer CreateBand(Transform body,Pose pose,string side,string family,float width,float radius,float lift,Material material,out Mesh fitted,out int samples,out float top)
        {
            fitted=null;samples=0;top=.05f;SkinnedMeshRenderer source=null;
            string regionMesh=family=="leg"?"outfit_bottom":"AvatarBody";
            foreach(var renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                if(renderer.name==regionMesh||renderer.name=="Human.male_casualsuit01"){source=renderer;break;}
            if(!source)return null;
            var baked=new Mesh();source.BakeMesh(baked);
            var original=source.sharedMesh;var p=original.vertices;var n=original.normals;var w=original.boneWeights;var current=baked.vertices;var triangles=original.triangles;
            var local=new Vector3[p.Length];var influence=new float[p.Length];
            var sourceBones=source.bones;
            var used=new bool[sourceBones.Length];
            for(int i=0;i<used.Length;i++)used[i]=sourceBones[i]&&sourceBones[i].name.EndsWith(side)&&sourceBones[i].name.Contains(family);
            bool Limb(int i)=>i>=0&&i<used.Length&&used[i];
            for(int i=0;i<p.Length;i++)
            {
                local[i]=Quaternion.Inverse(pose.rotation)*(source.transform.TransformPoint(current[i])-pose.position);
                influence[i]=(Limb(w[i].boneIndex0)?w[i].weight0:0)+(Limb(w[i].boneIndex1)?w[i].weight1:0)+(Limb(w[i].boneIndex2)?w[i].weight2:0)+(Limb(w[i].boneIndex3)?w[i].weight3:0);
            }
            var positions=new List<Vector3>();var normals=new List<Vector3>();var weights=new List<BoneWeight>();var indices=new List<int>();var uvs=new List<Vector2>();
            float expansion=lift/Mathf.Max(.001f,source.transform.lossyScale.x);
            Vertex V(int i)=>new Vertex{p=p[i],n=n[i],axial=local[i].y,weight=w[i],uv=new Vector2(Mathf.Atan2(local[i].x,local[i].z)/(Mathf.PI*2)+.5f,local[i].y/width+.5f)};
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],d=triangles[i+2];var center=(local[a]+local[b]+local[d])/3;
                if(Mathf.Max(influence[a],influence[b],influence[d])<.15f||new Vector2(center.x,center.z).magnitude>radius)continue;
                var input=new List<Vertex>{V(a),V(b),V(d)};
                float minU=Mathf.Min(input[0].uv.x,input[1].uv.x,input[2].uv.x),maxU=Mathf.Max(input[0].uv.x,input[1].uv.x,input[2].uv.x);
                if(maxU-minU>.5f)for(int k=0;k<input.Count;k++){var v=input[k];if(v.uv.x<.5f)v.uv.x+=1;input[k]=v;}
                var polygon=Clip(Clip(input,-width/2,true),width/2,false);if(polygon.Count<3)continue;
                int start=positions.Count;foreach(var v in polygon){positions.Add(v.p+v.n*expansion);normals.Add(v.n);weights.Add(v.weight);uvs.Add(v.uv);}
                for(int j=1;j<polygon.Count-1;j++){indices.Add(start);indices.Add(start+j);indices.Add(start+j+1);}
                foreach(int index in new[]{a,b,d}){samples++;if(Mathf.Abs(local[index].x)<.020f&&Mathf.Abs(local[index].y)<.035f)top=Mathf.Max(top,local[index].z);}
            }
            Object.Destroy(baked);if(positions.Count==0)return null;
            fitted=new Mesh{name="Conforming sleeve cuff"};fitted.SetVertices(positions);fitted.SetNormals(normals);fitted.SetUVs(0,uvs);fitted.boneWeights=weights.ToArray();fitted.bindposes=original.bindposes;fitted.SetTriangles(indices,0);fitted.RecalculateBounds();fitted.RecalculateTangents();
            var go=new GameObject("Fitted cuff fabric",typeof(SkinnedMeshRenderer));go.transform.SetParent(source.transform,false);var result=go.GetComponent<SkinnedMeshRenderer>();
            result.sharedMesh=fitted;result.bones=source.bones;result.rootBone=source.rootBone;result.localBounds=source.localBounds;result.sharedMaterial=material;result.updateWhenOffscreen=true;
            result.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;result.receiveShadows=false;return result;
        }
    }
}
