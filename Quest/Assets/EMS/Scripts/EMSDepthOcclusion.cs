using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.OpenXR.Features.Meta;
using Unity.XR.CoreUtils;

namespace EMS.Training
{
    // Timestamp epochs are provider-owned. Only compare successive timestamps;
    // never compare OpenXR nanoseconds against Unity's unscaled clock.
    public sealed class EMSDepthFreshness
    {
        public const double Timeout = .20;
        bool hasFrame, timestamped;
        long stamp;
        double lastAdvance = double.NegativeInfinity;
        public void Reset(){hasFrame=false;timestamped=false;lastAdvance=double.NegativeInfinity;}
        public void Observe(double now,bool valid,bool hasTimestamp,long timestamp)
        {
            if(!valid){Reset();return;}
            if(hasFrame&&timestamped&&(!hasTimestamp||timestamp<stamp)){Reset();return;}
            if(!hasFrame||!hasTimestamp||timestamp!=stamp)lastAdvance=now;
            hasFrame=true;timestamped=hasTimestamp;stamp=timestamp;
        }
        public bool IsFresh(double now)=>hasFrame&&now>=lastAdvance&&now-lastAdvance<=Timeout;
    }

    [DefaultExecutionOrder(5000),DisallowMultipleComponent]
    [RequireComponent(typeof(AROcclusionManager),typeof(ARShaderOcclusion))]
    public sealed class EMSDepthOcclusion:MonoBehaviour
    {
        AROcclusionManager manager;
        ARShaderOcclusion shaderOcclusion;
        XROrigin origin;
        readonly EMSDepthFreshness freshness=new EMSDepthFreshness();
        bool focused=true,paused;
        public bool Ready {get;private set;}
        public AROcclusionShaderMode Mode=>shaderOcclusion?shaderOcclusion.occlusionShaderMode:AROcclusionShaderMode.None;
        public string Status {get;private set;}="Depth: waiting";
        static readonly int ReadyId=Shader.PropertyToID("_EMSDepthReady");
        static readonly int MatrixId=Shader.PropertyToID("_EMSWorldToDepthTracking");
        static readonly int SamplesId=Shader.PropertyToID("_EMSDepthSamples");

        void Awake(){manager=GetComponent<AROcclusionManager>();shaderOcclusion=GetComponent<ARShaderOcclusion>();origin=GetComponentInParent<XROrigin>();}
        void OnEnable(){freshness.Reset();manager.frameReceived+=OnDepthFrame;RenderPipelineManager.beginCameraRendering+=BeforeCamera;Publish(false);}
        void OnDisable(){manager.frameReceived-=OnDepthFrame;RenderPipelineManager.beginCameraRendering-=BeforeCamera;manager.enabled=false;freshness.Reset();Publish(false);}
        void OnApplicationFocus(bool value){focused=value;freshness.Reset();Publish(false);}
        void OnApplicationPause(bool value){paused=value;freshness.Reset();Publish(false);}
        public void CycleMode()
        {
            shaderOcclusion.occlusionShaderMode=Mode==AROcclusionShaderMode.SoftOcclusion?AROcclusionShaderMode.HardOcclusion:Mode==AROcclusionShaderMode.HardOcclusion?AROcclusionShaderMode.None:AROcclusionShaderMode.SoftOcclusion;
            freshness.Reset();Publish(false);
        }
        bool HasPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return UnityEngine.Android.Permission.HasUserAuthorizedPermission("com.oculus.permission.USE_SCENE");
#else
            return false;
#endif
        }
        bool Tracking()
        {
            if(!origin||!origin.CameraFloorOffsetObject||ARSession.state!=ARSessionState.SessionTracking)return false;
            var head=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.isValid&&head.TryGetFeatureValue(CommonUsages.isTracked,out var tracked)&&tracked
                &&head.TryGetFeatureValue(CommonUsages.trackingState,out var state)
                &&(state&(InputTrackingState.Position|InputTrackingState.Rotation))==(InputTrackingState.Position|InputTrackingState.Rotation);
        }
        void Update()
        {
            bool allowed=!Application.isEditor&&Mode!=AROcclusionShaderMode.None&&focused&&!paused&&HasPermission();
            if(manager.enabled!=allowed)manager.enabled=allowed;
            if(manager.subsystem is MetaOpenXROcclusionSubsystem meta&&meta.isHandRemovalEnabled)meta.TrySetHandRemovalEnabled(false);
            bool tracking=allowed&&Tracking();
            if(!tracking)freshness.Reset();
            Publish(tracking&&manager.subsystem!=null&&manager.subsystem.running&&shaderOcclusion.enabled&&freshness.IsFresh(Time.realtimeSinceStartupAsDouble));
            Status=Mode==AROcclusionShaderMode.None?"Hands / objects: depth off":Application.isEditor?"Hands / objects: headset depth required":!HasPermission()?"Hands / objects: spatial access needed":Ready?"Hands / objects: live depth":"Hands / objects: depth unavailable";
        }
        void Publish(bool ready)
        {
            Ready=ready;Shader.SetGlobalInteger(ReadyId,ready?1:0);
            if(origin&&origin.CameraFloorOffsetObject)Shader.SetGlobalMatrix(MatrixId,origin.CameraFloorOffsetObject.transform.worldToLocalMatrix);
        }
        void BeforeCamera(ScriptableRenderContext context,Camera camera)
        {
            // Each render target can have a different sample count (including Editor evidence cameras).
            int samples=1;
            if(camera.allowMSAA)
            {
                if(camera.targetTexture)samples=camera.targetTexture.antiAliasing;
                else if(camera.stereoEnabled)samples=XRSettings.eyeTextureDesc.msaaSamples;
                else if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)samples=pipeline.msaaSampleCount;
            }
            Shader.SetGlobalInteger(SamplesId,samples);
            Publish(Ready&&freshness.IsFresh(Time.realtimeSinceStartupAsDouble));
        }
        void OnDepthFrame(AROcclusionFrameEventArgs frame)
        {
            bool valid=frame.TryGetPoses(out var poses)&&poses!=null&&poses.Count==2&&frame.TryGetFovs(out var fovs)&&fovs!=null&&fovs.Count==2
                &&frame.TryGetNearFarPlanes(out var planes)&&float.IsFinite(planes.nearZ)&&planes.nearZ>0
                &&!float.IsNaN(planes.farZ)&&!float.IsNegativeInfinity(planes.farZ)&&planes.farZ!=planes.nearZ;
            if(valid)
            {
                frame.TryGetFovs(out fovs);
                for(int i=0;i<2;i++)
                {
                    var p=poses[i];var f=fovs[i];
                    valid&=Finite(p.position)&&Finite(new Vector3(p.rotation.x,p.rotation.y,p.rotation.z))&&float.IsFinite(p.rotation.w)
                        &&Quaternion.Dot(p.rotation,p.rotation)>.5f&&Angle(f.angleLeft)&&Angle(f.angleRight)&&Angle(f.angleUp)&&Angle(f.angleDown);
                }
            }
            bool hasTexture=false;
            if(frame.externalTextures!=null)foreach(var texture in frame.externalTextures)
                if(texture.propertyId==Shader.PropertyToID("_EnvironmentDepthTexture")&&texture.texture&&texture.texture.dimension==TextureDimension.Tex2DArray
                    &&texture.texture.width>0&&texture.texture.height>0)
                    hasTexture=texture.texture is RenderTexture rt?rt.volumeDepth>=2:texture.texture is Texture2DArray array&&array.depth>=2;
            bool hasTimestamp=frame.TryGetTimestamp(out var timestamp);
            freshness.Observe(Time.realtimeSinceStartupAsDouble,valid&&hasTexture,hasTimestamp,timestamp);
            if(!valid||!hasTexture)Publish(false);
        }
        static bool Finite(Vector3 value)=>float.IsFinite(value.x)&&float.IsFinite(value.y)&&float.IsFinite(value.z);
        static bool Angle(float value)=>float.IsFinite(value)&&Mathf.Abs(value)>.001f&&Mathf.Abs(value)<1.57f;
    }
}
