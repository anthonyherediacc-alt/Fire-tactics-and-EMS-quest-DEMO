using System.IO;
using UnityEngine;

namespace EMS.Training
{
    // Each cell identifies a connected open region. 255 represents station geometry or a map edge.
    sealed class StationWalkMap
    {
        const byte Blocked=255;
        readonly byte[] cells;
        readonly int width,height;
        readonly Vector2 origin;
        readonly float metresPerCell;

        StationWalkMap(BinaryReader reader)
        {
            width=reader.ReadUInt16();height=reader.ReadUInt16();
            origin=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            metresPerCell=reader.ReadSingle();
            cells=reader.ReadBytes(width*height);
        }

        public static StationWalkMap Load(string environment)
        {
            var asset=Resources.Load<TextAsset>(environment+"WalkMap");
            if(!asset)return null;
            using var reader=new BinaryReader(new MemoryStream(asset.bytes));
            if(reader.ReadUInt32()!=0x314b4c57)return null;
            return new StationWalkMap(reader);
        }

        internal bool IsOpen(Vector3 point)=>Region(point)!=Blocked;

        byte Region(Vector3 p)
        {
            int x=Mathf.RoundToInt((p.x-origin.x)/metresPerCell);
            int y=Mathf.RoundToInt((p.z-origin.y)/metresPerCell);
            return x<0||y<0||x>=width||y>=height?Blocked:cells[y*width+x];
        }

        public Vector3 ReachableArrival(Vector3 start,Vector3 destination,out bool doorway)
        {
            byte region=Region(start);
            doorway=region!=Blocked && region!=Region(destination);
            if(!doorway)return destination;
            var best=start;
            float least=float.PositiveInfinity;
            for(int i=0;i<cells.Length;i++)
            {
                if(cells[i]!=region)continue;
                var p=new Vector3(origin.x+(i%width)*metresPerCell,destination.y,origin.y+(i/width)*metresPerCell);
                float d=(destination-p).sqrMagnitude;
                if(d<least){best=p;least=d;}
            }
            return best;
        }

        public Vector3 Slide(Vector3 originPoint,Vector3 step)
        {
            var next=originPoint+step;
            var xOnly=new Vector3(step.x,0,0);
            var zOnly=new Vector3(0,0,step.z);
            bool xClear=Region(originPoint+xOnly)!=Blocked;
            bool zClear=Region(originPoint+zOnly)!=Blocked;
            if(Region(next)!=Blocked && (xClear||zClear))return step;
            // Someone can physically lean through the virtual wall. Preserve their ability
            // to back out, including when the movement starts within an occupied grid cell.
            if(Region(originPoint)==Blocked)return step;
            if(xClear&&(!zClear||Mathf.Abs(step.x)>Mathf.Abs(step.z)))return xOnly;
            return zClear?zOnly:Vector3.zero;
        }
    }
}
