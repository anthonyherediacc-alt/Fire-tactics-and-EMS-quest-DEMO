using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    static class StationStoreRacks
    {
        const float CenterX=.395f, CenterZ=.22f;
        static readonly Rect Frame=Cell(12), Shelf=Cell(13), Tag=Cell(14);
        const float RackLength=3.50f, RackDepth=.60f;
        static Rect Cell(int i)
        {
            const float inset=2f/512;
            return new Rect((i%4)*.25f+inset,(3-i/4)*.25f+inset,.25f-2*inset,.25f-2*inset);
        }

        public static Mesh Build()
        {
            var positions=new List<Vector3>(3800);
            var coordinates=new List<Vector2>(3800);
            var indices=new List<int>(6000);
            void Face(Vector3 center,Vector3 horizontal,Vector3 vertical,Rect uv)
            {
                int index=positions.Count;
                positions.Add(center-horizontal-vertical);coordinates.Add(uv.min);
                positions.Add(center-horizontal+vertical);coordinates.Add(new Vector2(uv.xMin,uv.yMax));
                positions.Add(center+horizontal+vertical);coordinates.Add(uv.max);
                positions.Add(center+horizontal-vertical);coordinates.Add(new Vector2(uv.xMax,uv.yMin));
                indices.Add(index);indices.Add(index+1);indices.Add(index+2);
                indices.Add(index);indices.Add(index+2);indices.Add(index+3);
            }
            void Box(Vector3 p,Vector3 halfExtent,Rect front,Rect side)
            {
                var x=Vector3.right*halfExtent.x;
                var y=Vector3.up*halfExtent.y;
                var z=Vector3.forward*halfExtent.z;
                Face(p+z,-x,y,front);
                Face(p-z,x,y,front);
                Face(p+x,z,y,side);
                Face(p-x,-z,y,side);
                Face(p+y,x,z,side);
                Face(p-y,-x,z,side);
            }
            Box(new Vector3(CenterX,.464f,CenterZ),new Vector3(RackLength/2,.668f,.022f),Frame,Frame);
            for(int end=-1;end<=1;end+=2)
                Box(new Vector3(CenterX+end*1.72f,.455f,CenterZ),new Vector3(.03f,.67f,RackDepth/2),Frame,Frame);
            for(int row=0;row<=4;row++)
            {
                float y=-.21f+row*.336f;
                Box(new Vector3(CenterX,y,CenterZ),new Vector3(RackLength/2,.031f,RackDepth/2),row==0?Frame:Shelf,Frame);
                if(row==4)continue;
                for(int side=-1;side<=1;side+=2)
                {
                    for(int col=0;col<14;col++)
                    {
                        int group=col/3;
                        int tile=(group+row*3+(side>0?0:2))%12;
                        if((col*3+row+(side+1))%13==7)continue;
                        float x=CenterX+(col-6.5f)*.237f;
                        float height=.16f+.022f*((tile+col)%5);
                        float distance=.135f+.01f*((col+row+side*3+15)%4);
                        float z=CenterZ+side*distance;
                        var halfExtent=new Vector3(.077f+.009f*(tile%3),height/2,.051f+.018f*(tile%3));
                        var color=Cell(tile);
                        var edge=new Rect(color.xMin+.014f,color.yMin+.017f,0,0);
                        Box(new Vector3(x,y+.03f+halfExtent.y,z),halfExtent,color,edge);
                    }
                    for(int bay=0;bay<4;bay++)
                    {
                        var o=new Vector3(CenterX+(bay-1.5f)*.82f,y-.004f,CenterZ+side*(RackDepth/2+.0013f));
                        Face(o,Vector3.right*(-side*.066f),Vector3.up*.020f,Tag);
                    }
                }
            }
            var rack=new Mesh{name="Shared market rack and stock"};
            rack.SetVertices(positions);
            rack.SetUVs(0,coordinates);
            rack.SetTriangles(indices,0);
            rack.RecalculateNormals();
            rack.RecalculateBounds();
            rack.UploadMeshData(true);
            return rack;
        }
    }
}

