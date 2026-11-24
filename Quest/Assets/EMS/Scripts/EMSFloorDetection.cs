using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace EMS.Training
{
    // Plane boundaries provide the placement footprint. On LiDAR devices the
    // reconstructed scene supplies additional surface classification evidence.
    // No mesh geometry is drawn over the camera image.
    public sealed class EMSFloorDetection : MonoBehaviour
    {
        public ARMeshManager meshes;
        public ARPlaneManager planes;
        AROcclusionManager depth;
        EMSTrainingController owner;
        float nextCapabilityCheck;
        sealed class Surface
        {
            public MeshCollider collider;
            public int[] triangles;
            public readonly Dictionary<(uint,uint,uint),XRMeshClassification> labels=new Dictionary<(uint,uint,uint),XRMeshClassification>();
            public int floorFaces;
            public Transform frame;
            public Vector3[] floorVertices=System.Array.Empty<Vector3>();
        }
        readonly Dictionary<TrackableId,Surface> surfaces=new Dictionary<TrackableId,Surface>();
        bool subscribed;
        public bool MetricScale=>planes&&Vector3.Distance(planes.transform.lossyScale,Vector3.one)<.001f;
        public bool LiDARSupported=>depth&&depth.subsystem?.subsystemDescriptor.environmentDepthImageSupported==Supported.Supported;
        public int MeshCount=>surfaces.Count;
        public int FloorFaceCount {get {int n=0;foreach(var surface in surfaces.Values)n+=surface.floorFaces;return n;}}
        public string Status=>Application.isEditor?"Editor floor · LiDAR requires iPhone":MeshCount>0?(FloorFaceCount>0?"LiDAR mesh · floor classified":"LiDAR mesh · finding floor"):"Camera plane detection · scan the floor";
        void Start()
        {
            owner=GetComponent<EMSTrainingController>();
            if(!owner||!owner.DemoMode||Application.isEditor||owner.HeadsetMode)return;
            if(planes)planes.requestedDetectionMode=PlaneDetectionMode.Horizontal;
            depth=owner.viewCamera.GetComponent<AROcclusionManager>();
            if(!meshes)return;
            meshes.submeshClassificationEnabled=true;
            meshes.meshInfosChanged.AddListener(OnMeshesChanged);subscribed=true;
            // Start reconstruction only when the ARKit provider reports scene
            // depth support. Plane tracking remains independent on other phones.
            CheckMeshingCapability();
        }
        void Update(){if(owner&&owner.DemoMode&&!owner.HeadsetMode&&!Application.isEditor&&Time.unscaledTime>=nextCapabilityCheck){nextCapabilityCheck=Time.unscaledTime+1;CheckMeshingCapability();}}
        void CheckMeshingCapability(){if(meshes&&meshes.enabled!=LiDARSupported)meshes.enabled=LiDARSupported;}
        static (uint,uint,uint) Key(uint a,uint b,uint c)
        {
            if(a>b){var t=a;a=b;b=t;}if(b>c){var t=b;b=c;c=t;}if(a>b){var t=a;a=b;b=t;}return(a,b,c);
        }
        void OnMeshesChanged(ARMeshInfosChangedEventArgs args)
        {
            foreach(var info in args.removed)surfaces.Remove(info.id);
            foreach(var info in args.added)ReadSurface(info);
            foreach(var info in args.updated)ReadSurface(info);
        }
        void ReadSurface(MeshUpdateInfo info)
        {
            if(!info.meshFilter||!info.meshFilter.sharedMesh)return;
            var surface=new Surface{collider=info.meshFilter.GetComponent<MeshCollider>(),triangles=info.meshFilter.sharedMesh.triangles,frame=info.meshFilter.transform};
            var floorIndices=new HashSet<uint>();
            NativeArray<uint> indices=default,classes=default;
            try
            {
                if(meshes.TryGetSubmeshClassifications(info.id,Allocator.Temp,out var stride,out indices,out classes)&&stride==3)
                {
                    for(int n=0;n<classes.Length&&n*3+2<indices.Length;n++)
                    {
                        var label=(XRMeshClassification)classes[n];
                        surface.labels[Key(indices[n*3],indices[n*3+1],indices[n*3+2])]=label;
                        if(label==XRMeshClassification.Floor){surface.floorFaces++;floorIndices.Add(indices[n*3]);floorIndices.Add(indices[n*3+1]);floorIndices.Add(indices[n*3+2]);}
                    }
                }
            }
            finally {if(indices.IsCreated)indices.Dispose();if(classes.IsCreated)classes.Dispose();}
            var vertices=info.meshFilter.sharedMesh.vertices;var points=new List<Vector3>(floorIndices.Count);
            foreach(var index in floorIndices)if(index<vertices.Length)points.Add(vertices[index]);
            surface.floorVertices=points.ToArray();
            surfaces[info.id]=surface;
        }
        public bool TryClassifySurface(Ray ray,float distance,out XRMeshClassification label,out RaycastHit closest)
        {
            label=XRMeshClassification.Unknown;closest=default;bool found=false;
            foreach(var surface in surfaces.Values)
            {
                if(!surface.collider||!surface.collider.Raycast(ray,out var hit,distance))continue;
                distance=hit.distance;closest=hit;found=true;label=XRMeshClassification.Unknown;
                int n=hit.triangleIndex*3;
                if(n>=0&&n+2<surface.triangles.Length)
                    surface.labels.TryGetValue(Key((uint)surface.triangles[n],(uint)surface.triangles[n+1],(uint)surface.triangles[n+2]),out label);
            }
            return found;
        }
        public bool HasFloorAt(Vector3 point)
        {
            return TryClassifySurface(new Ray(point+Vector3.up*.2f,Vector3.down),.4f,out var label,out var hit)&&label==XRMeshClassification.Floor&&Vector3.Dot(hit.normal,Vector3.up)>.85f&&Vector3.Distance(hit.point,point)<.08f;
        }
        public bool TryGetMeasuredFloorSpan(Pose frame,out Vector2 meters)
        {
            var inverse=Quaternion.Inverse(frame.rotation);Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;int count=0;
            foreach(var surface in surfaces.Values)
            {
                if(!surface.frame)continue;
                foreach(var vertex in surface.floorVertices)
                {
                    var world=surface.frame.TransformPoint(vertex);if(Mathf.Abs(world.y-frame.position.y)>.08f)continue;
                    var local=inverse*(world-frame.position);var point=new Vector2(local.x,local.z);min=Vector2.Min(min,point);max=Vector2.Max(max,point);count++;
                }
            }
            meters=count>=3?max-min:Vector2.zero;return count>=3&&meters.x>.05f&&meters.y>.05f;
        }
        public static bool IsFloor(PlaneClassifications labels)=>(labels&PlaneClassifications.Floor)!=0;
        public static bool MayBeFloor(PlaneClassifications labels)=>IsFloor(labels)||labels==PlaneClassifications.None||labels==PlaneClassifications.Other;
        public static bool IsKnownNonFloor(XRMeshClassification label)=>label!=XRMeshClassification.Unknown&&label!=XRMeshClassification.Other&&label!=XRMeshClassification.Floor;
        void OnDestroy(){if(subscribed&&meshes)meshes.meshInfosChanged.RemoveListener(OnMeshesChanged);surfaces.Clear();}
    }
}
