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
        public string Description => headset
            ? Preset switch
            {
                EMSGraphicsPreset.Performance => "85% eye render scale · 2× MSAA · half-resolution textures",
                EMSGraphicsPreset.Balanced => "100% eye render scale · 2× MSAA · full-resolution textures",
                _ => "100% eye render scale · 4× MSAA · full-resolution textures"
            }
            : Preset switch
            {
                EMSGraphicsPreset.Performance => "30 FPS target · 70% render scale · quarter-resolution textures · antialiasing off",
                EMSGraphicsPreset.Balanced => "60 FPS target · 85% render scale · half-resolution textures · 2× antialiasing",
                _ => "60 FPS target · full render scale · full-resolution textures · 4× antialiasing"
            };
        bool headset;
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
            headset = GetComponent<EMSTrainingController>().HeadsetMode;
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
            QualitySettings.vSyncCount=0;
            // The headset's OpenXR runtime selects its display rate. This caps the desktop Quest preview.
            Application.targetFrameRate=headset?72:p==0?30:60;
            int samples = headset ? (p==2 ? 4 : 2) : (p==0 ? 1 : p==1 ? 2 : 4);
            if(runtimePipeline)
            {
                if(headset)runtimePipeline.supportsHDR=false;
                runtimePipeline.renderScale = headset ? (p==0 ? .85f : 1) : (p==0 ? .7f : p==1 ? .85f : 1);
                runtimePipeline.msaaSampleCount = samples;
                runtimePipeline.shadowDistance = headset ? 0 : p==0 ? 0 : p==1 ? 5 : 8;
            }
            QualitySettings.antiAliasing = samples==1 ? 0 : samples;
            // Keep close-reading cues sharp at the default Quest setting.
            QualitySettings.globalTextureMipmapLimit = headset ? (p==0 ? 1 : 0) : 2-p;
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
