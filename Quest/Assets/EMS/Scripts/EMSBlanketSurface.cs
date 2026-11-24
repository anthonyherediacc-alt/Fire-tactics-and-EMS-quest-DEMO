using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EMS.Training
{
    // One-time garment projection and skin binding. No per-frame BakeMesh or cloth solver.
    public static class EMSBlanketSurface
    {
        public static SkinnedMeshRenderer Create(Transform patient,Transform wound,Material front,Material back,out Mesh mesh)
        {
            mesh=null;
            var sources=patient.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.name=="Human.male_casualsuit01"||r.name=="outfit_top"||r.name=="outfit_bottom").ToArray();
            if(sources.Length==0)return null;
            var bones=sources.SelectMany(s=>s.bones).Where(b=>b&&b!=patient).Distinct().Concat(new[]{patient}).ToArray();
            int floorBone=bones.Length-1;
            var points=new List<Vector3>();var triangles=new List<int>();var weights=new List<BoneWeight>();
            foreach(var source in sources){
                var baked=new Mesh();source.BakeMesh(baked);
                int offset=points.Count;points.AddRange(baked.vertices.Select(v=>patient.InverseTransformPoint(source.transform.TransformPoint(v))));
                triangles.AddRange(baked.triangles.Select(t=>t+offset));
                var remap=source.bones.Select(b=>System.Array.IndexOf(bones,b)).ToArray();
                foreach(var src in source.sharedMesh.boneWeights){
                    var w=src;w.boneIndex0=remap[w.boneIndex0];w.boneIndex1=remap[w.boneIndex1];
                    w.boneIndex2=remap[w.boneIndex2];w.boneIndex3=remap[w.boneIndex3];weights.Add(w);}
                Object.Destroy(baked);
            }
            var p=points.ToArray();var tri=triangles.ToArray();
            Vector2Int Bin(float x,float z)=>new Vector2Int(Mathf.FloorToInt(x/.08f),Mathf.FloorToInt(z/.08f));
            var buckets=new Dictionary<Vector2Int,List<int>>();
            for(int t=0;t<tri.Length;t+=3){
                var a=p[tri[t]];var b=p[tri[t+1]];var c=p[tri[t+2]];var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                var first=Bin(lo.x,lo.z);var last=Bin(hi.x,hi.z);
                for(int j=first.y;j<=last.y;j++)for(int i=first.x;i<=last.x;i++){
                    var key=new Vector2Int(i,j);if(!buckets.TryGetValue(key,out var list))buckets[key]=list=new List<int>();list.Add(t);}
            }
            var empty=new List<int>();
            const int columns=30,rows=48;var vertices=new List<Vector3>();var skin=new List<BoneWeight>();var uv=new List<Vector2>();var indices=new List<int>();
            bool injuredLeft=patient.InverseTransformPoint(wound.position).x>0;
            BoneWeight Mix(int a,int b,int c,Vector3 blend)
            {
                var total=new Dictionary<int,float>();
                void Add(BoneWeight w,float k){void A(int n,float v){if(v>0)total[n]=(total.TryGetValue(n,out float old)?old:0)+v*k;}A(w.boneIndex0,w.weight0);A(w.boneIndex1,w.weight1);A(w.boneIndex2,w.weight2);A(w.boneIndex3,w.weight3);}
                Add(weights[a],blend.x);Add(weights[b],blend.y);Add(weights[c],blend.z);var sorted=total.OrderByDescending(x=>x.Value).Take(4).ToArray();float sum=sorted.Sum(x=>x.Value);var result=new BoneWeight();
                for(int k=0;k<sorted.Length;k++){float value=sorted[k].Value/sum;int index=sorted[k].Key;if(k==0){result.boneIndex0=index;result.weight0=value;}else if(k==1){result.boneIndex1=index;result.weight1=value;}else if(k==2){result.boneIndex2=index;result.weight2=value;}else{result.boneIndex3=index;result.weight3=value;}}return result;
            }
            for(int z=0;z<=rows;z++)for(int x=0;x<=columns;x++)
            {
                float v=z/(float)rows,u=x/(float)columns,pz=.52f-v*1.30f;
                // A folded-back edge leaves the authored thigh wound, strap and lower leg visible.
                float open=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,-.22f,pz));float left=-.35f,right=Mathf.Lerp(.35f,-.025f,open);
                float px=Mathf.Lerp(left,right,u)*(injuredLeft?1:-1),height=-100;int ia=-1,ib=-1,ic=-1;Vector3 blend=default;
                foreach(int t in buckets.TryGetValue(Bin(px,pz),out var nearby)?nearby:empty)
                {
                    int a=tri[t],b=tri[t+1],c=tri[t+2];var A=p[a];var B=p[b];var C=p[c];
                    if(px<Mathf.Min(A.x,B.x,C.x)||px>Mathf.Max(A.x,B.x,C.x)||pz<Mathf.Min(A.z,B.z,C.z)||pz>Mathf.Max(A.z,B.z,C.z))continue;
                    float d=(B.z-C.z)*(A.x-C.x)+(C.x-B.x)*(A.z-C.z);if(Mathf.Abs(d)<.0000001f)continue;
                    float ba=((B.z-C.z)*(px-C.x)+(C.x-B.x)*(pz-C.z))/d,bb=((C.z-A.z)*(px-C.x)+(A.x-C.x)*(pz-C.z))/d,bc=1-ba-bb;
                    if(ba<0||bb<0||bc<0)continue;float py=ba*A.y+bb*B.y+bc*C.y;
                    if(py>height){height=py;ia=a;ib=b;ic=c;blend=new Vector3(ba,bb,bc);}
                }
                BoneWeight w;
                if(ia>=0)w=Mix(ia,ib,ic,blend);
                else
                {
                    int nearest=0;float distance=float.MaxValue;
                    for(int n=0;n<p.Length;n++){float d=(p[n].x-px)*(p[n].x-px)+(p[n].z-pz)*(p[n].z-pz);if(d<distance){distance=d;nearest=n;}}
                    height=Mathf.Max(.025f,p[nearest].y-Mathf.Sqrt(distance)*1.7f);w=height>.04f?weights[nearest]:new BoneWeight{boneIndex0=floorBone,weight0=1};
                }
                float fold=.004f*Mathf.Sin(u*35+v*7)+.003f*Mathf.Sin(v*65+u*5);
                vertices.Add(new Vector3(px,Mathf.Max(.025f,height)+.035f+fold,pz));skin.Add(w);uv.Add(new Vector2(u*6,v*12));
            }
            // Cloth bridges local clothing creases rather than cutting across their peaks.
            // A conservative neighbourhood envelope also permits breathing and small limb motions.
            var envelope=vertices.ToArray();
            for(int z=0;z<=rows;z++)for(int x=0;x<=columns;x++)
            {
                int index=z*(columns+1)+x;var point=vertices[index];
                for(int dz=-2;dz<=2;dz++)for(int dx=-2;dx<=2;dx++)
                {int xx=x+dx,zz=z+dz;if(xx<0||xx>columns||zz<0||zz>rows)continue;var sample=envelope[zz*(columns+1)+xx];float span=new Vector2(sample.x-point.x,sample.z-point.z).magnitude;point.y=Mathf.Max(point.y,sample.y-span*.7f);}
                vertices[index]=point;
            }
            for(int z=0;z<rows;z++)for(int x=0;x<columns;x++)
            {int a=z*(columns+1)+x,b=a+1,c=a+columns+1,d=c+1;if(injuredLeft)indices.AddRange(new[]{a,b,c,b,d,c});else indices.AddRange(new[]{a,c,b,b,c,d});}
            mesh=new Mesh{name="Draped warming blanket with open injury access"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            var normals=mesh.normals;int count=vertices.Count;vertices.AddRange(vertices.ToArray());skin.AddRange(skin.ToArray());uv.AddRange(uv.ToArray());mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.normals=normals.Concat(normals.Select(n=>-n)).ToArray();mesh.subMeshCount=2;mesh.SetTriangles(indices,0);mesh.SetTriangles(indices.Select(i=>i+count).Reverse().ToArray(),1);
            mesh.boneWeights=skin.ToArray();mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*patient.localToWorldMatrix).ToArray();mesh.RecalculateBounds();
            var folded=vertices.Select(v=>new Vector3(v.x*.18f,.32f+(v.y-.20f)*.10f,.23f+(v.z-.23f)*.12f)-v).ToArray();mesh.AddBlendShapeFrame("Unfold",100,folded,new Vector3[folded.Length],new Vector3[folded.Length]);
            var go=new GameObject("Deployed warming blanket",typeof(SkinnedMeshRenderer));go.transform.SetParent(patient,false);var renderer=go.GetComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.bones=bones;renderer.rootBone=patient;renderer.sharedMaterials=new[]{front,back};renderer.localBounds=new Bounds(new Vector3(0,.25f,0),new Vector3(1.4f,1.2f,2));renderer.updateWhenOffscreen=true;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.SetBlendShapeWeight(0,100);return renderer;
        }
    }
}
