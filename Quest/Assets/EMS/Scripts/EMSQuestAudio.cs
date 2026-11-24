using UnityEngine;

namespace EMS.Training
{
    // Scene-owned audio recovery. Scenario pause stops individual sources; it
    // must never leave Unity's global listener/output muted after resume.
    [DefaultExecutionOrder(-100),DisallowMultipleComponent]
    public sealed class EMSQuestAudio:MonoBehaviour
    {
        EMSTrainingController owner;
        AudioListener listener;
        AudioClip[] clips;
        bool focused=true,paused,wasRunning,recover;
        float previousVolume;
        bool previousPause;
        public int LoadedClips {get;private set;}
        public int FailedClips {get;private set;}
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;previousVolume=AudioListener.volume;previousPause=AudioListener.pause;
            listener=owner.viewCamera.GetComponent<AudioListener>()??owner.viewCamera.gameObject.AddComponent<AudioListener>();
            clips=Resources.LoadAll<AudioClip>("Audio");
            AudioSettings.OnAudioConfigurationChanged+=ConfigurationChanged;
            RestoreOutput();
        }
        public static bool Prepare(AudioClip clip)
        {
            if(!clip)return false;
            if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
            return clip.loadState==AudioDataLoadState.Loaded;
        }
        public void RestoreOutput()
        {
            if(!owner||(!focused&&!Application.isEditor)||paused)return;
            listener.enabled=true;AudioListener.pause=false;AudioListener.volume=1;
#if UNITY_ANDROID && !UNITY_EDITOR
            // A stopped mobile output thread can survive an OS dialog or device
            // route change. This restores Unity output without changing OS volume.
            AudioSettings.Mobile.stopAudioOutputOnMute=false;
            if(!AudioSettings.Mobile.audioOutputStarted)AudioSettings.Mobile.StartAudioOutput();
#endif
            LoadedClips=FailedClips=0;
            foreach(var clip in clips){if(Prepare(clip))LoadedClips++;else if(clip.loadState==AudioDataLoadState.Failed)FailedClips++;}
            recover=false;
            if(FailedClips>0)Debug.LogWarning("EMS audio: "+FailedClips+" clips failed to load");
        }
        void ConfigurationChanged(bool deviceChanged){recover=true;}
        void OnApplicationFocus(bool value){focused=value;if(value)recover=true;}
        void OnApplicationPause(bool value){paused=value;if(!value)recover=true;}
        void Update()
        {
            if(!owner)return;
            if(recover||owner.Case.Running&&!wasRunning)RestoreOutput();
            wasRunning=owner.Case.Running;
        }
        void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged-=ConfigurationChanged;
            if(Application.isEditor&&owner){AudioListener.volume=previousVolume;AudioListener.pause=previousPause;}
        }
    }
}
