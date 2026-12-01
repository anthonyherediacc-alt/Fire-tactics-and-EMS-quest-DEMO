using UnityEngine;

namespace EMS.Training
{
    public enum EMSGraphicsPreset { Performance, Balanced, High }

    // Built-in renderer settings. Tracking and scenario clocks are never changed.
    public sealed class EMSGraphicsSettings : MonoBehaviour
    {
        const string Preference = "EMS.GraphicsPreset.v1";
        public EMSGraphicsPreset Preset { get; private set; }
        public float MeasuredFPS { get; private set; }
        public string Description => Preset == EMSGraphicsPreset.Performance
            ? "30 FPS target • shadows off • quarter-resolution textures • antialiasing off"
            : Preset == EMSGraphicsPreset.Balanced
            ? "30 FPS target • hard shadows • half-resolution textures • 2x antialiasing"
            : "60 FPS target • soft shadows • full-resolution textures • 4x antialiasing";
        int originalFPS, originalVsync, originalAA, originalTextureLimit;
        float originalShadowDistance;
        ShadowQuality originalShadows;
        ShadowResolution originalShadowResolution;
        float elapsed;
        int frames;
        void Awake()
        {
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
            Application.targetFrameRate=p==2?60:30;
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
            if(!Application.isEditor)return;
            Application.targetFrameRate=originalFPS;QualitySettings.vSyncCount=originalVsync;
            QualitySettings.antiAliasing=originalAA;QualitySettings.globalTextureMipmapLimit=originalTextureLimit;
            QualitySettings.shadows=originalShadows;QualitySettings.shadowResolution=originalShadowResolution;
            QualitySettings.shadowDistance=originalShadowDistance;
        }
    }
}
