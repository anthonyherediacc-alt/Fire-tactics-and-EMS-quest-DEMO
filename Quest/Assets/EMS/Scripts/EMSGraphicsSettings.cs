using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShadowQuality = UnityEngine.ShadowQuality;
using ShadowResolution = UnityEngine.ShadowResolution;

namespace EMS.Training
{
    public enum EMSGraphicsPreset { Performance, Balanced, High }

    // Clone the URP asset at runtime so quality controls never modify saved project assets.
    public sealed class EMSGraphicsSettings : MonoBehaviour
    {
        const string Preference = "EMS.GraphicsPreset.v1";
        public EMSGraphicsPreset Preset { get; private set; }
        public float MeasuredFPS { get; private set; }
        public string Description => Preset == EMSGraphicsPreset.Performance
            ? "30 FPS target • 70% render scale • quarter-resolution textures • antialiasing off"
            : Preset == EMSGraphicsPreset.Balanced
            ? "60 FPS target • 85% render scale • half-resolution textures • 2x antialiasing"
            : "60 FPS target • full render scale • full-resolution textures • 4x antialiasing";
        RenderPipelineAsset originalPipeline;
        UniversalRenderPipelineAsset runtimePipeline;
        int originalFPS, originalVsync, originalAA, originalTextureLimit;
        float originalShadowDistance;
        ShadowQuality originalShadows;
        ShadowResolution originalShadowResolution;
        float elapsed;
        int frames;
        void Awake()
        {
            originalPipeline=QualitySettings.renderPipeline;
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipeline){runtimePipeline=Instantiate(pipeline);runtimePipeline.name="EMS runtime quality";QualitySettings.renderPipeline=runtimePipeline;}
            originalFPS=Application.targetFrameRate; originalVsync=QualitySettings.vSyncCount;
            originalAA=QualitySettings.antiAliasing;originalTextureLimit=QualitySettings.globalTextureMipmapLimit;
            originalShadowDistance=QualitySettings.shadowDistance;originalShadows=QualitySettings.shadows;
            originalShadowResolution=QualitySettings.shadowResolution;
            Apply((EMSGraphicsPreset)Mathf.Clamp(PlayerPrefs.GetInt(Preference,1),0,2),false);
        }
        public void Apply(EMSGraphicsPreset preset,bool save=true)
        {
            Preset=(EMSGraphicsPreset)Mathf.Clamp((int)preset,0,2);
            int p=(int)Preset;
            bool headset=GetComponent<EMSTrainingController>().HeadsetMode;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=headset?72:p==0?30:60;
            if(headset&&runtimePipeline){runtimePipeline.supportsHDR=false;runtimePipeline.renderScale=1;runtimePipeline.msaaSampleCount=4;runtimePipeline.shadowDistance=0;}
            if(!headset&&runtimePipeline){runtimePipeline.renderScale=p==0?.7f:p==1?.85f:1;runtimePipeline.msaaSampleCount=p==0?1:p==1?2:4;runtimePipeline.shadowDistance=p==0?0:p==1?5:8;}
            QualitySettings.antiAliasing=p==0?0:p==1?2:4;
            QualitySettings.globalTextureMipmapLimit=2-p;
            QualitySettings.shadows=p==0?ShadowQuality.Disable:p==1?ShadowQuality.HardOnly:ShadowQuality.All;
            QualitySettings.shadowResolution=p==2?ShadowResolution.High:ShadowResolution.Low;
            QualitySettings.shadowDistance=p==0?0:p==1?5:12;
            if(save){PlayerPrefs.SetInt(Preference,p);PlayerPrefs.Save();}
        }
        void Update()
        {
            elapsed+=Time.unscaledDeltaTime;frames++;
            if(elapsed>=1){MeasuredFPS=frames/elapsed;frames=0;elapsed=0;}
        }
        void OnDestroy()
        {
            if(runtimePipeline){QualitySettings.renderPipeline=originalPipeline;Destroy(runtimePipeline);}
            if(!Application.isEditor)return;
            Application.targetFrameRate=originalFPS;QualitySettings.vSyncCount=originalVsync;
            QualitySettings.antiAliasing=originalAA;QualitySettings.globalTextureMipmapLimit=originalTextureLimit;
            QualitySettings.shadows=originalShadows;QualitySettings.shadowResolution=originalShadowResolution;
            QualitySettings.shadowDistance=originalShadowDistance;
        }
    }
}
