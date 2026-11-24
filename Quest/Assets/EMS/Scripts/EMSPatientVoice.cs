using System;
using System.Linq;
using UnityEngine;

namespace EMS.Training
{
    [DefaultExecutionOrder(100)]
    public sealed class EMSPatientVoice : MonoBehaviour
    {
        EMSTrainingController owner;
        AudioSource source;
        AudioClip periodic;
        AudioClip[] ouch=Array.Empty<AudioClip>(),greeting=Array.Empty<AudioClip>();
        float clock,nextPeriodic=10,nextResponse;
        int encounter=-1,variation;
        public AudioSource Source=>source;
        public float RunningSeconds=>clock;
        public float SecondsUntilPeriodic=>Mathf.Max(0,nextPeriodic-clock);
        public int PeriodicPlayCount {get;private set;}
        public bool Speaking=>source&&source.isPlaying;
        public int ResponseClipCount=>ouch.Length+greeting.Length;
        public string LastCue {get;private set;}
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;
            var head=owner.patient.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="head");
            var go=new GameObject("Patient head voice");go.transform.SetParent(head?head:owner.patient,false);
            source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=1;source.dopplerLevel=0;source.minDistance=.65f;source.maxDistance=6;source.rolloffMode=AudioRolloffMode.Linear;source.volume=.72f;source.priority=25;
            periodic=Resources.Load<AudioClip>("Audio/Patient/MyLeg");
            ouch=Resources.LoadAll<AudioClip>("Audio/Patient/Ouch");greeting=Resources.LoadAll<AudioClip>("Audio/Patient/Greeting");
            Array.Sort(ouch,(a,b)=>string.CompareOrdinal(a.name,b.name));Array.Sort(greeting,(a,b)=>string.CompareOrdinal(a.name,b.name));
        }
        void Update()
        {
            if(!owner||!source)return;
            source.volume=.72f*EMSSoundMix.Gain(EMSSoundGroup.Patient);
            if(encounter!=owner.Case.EncounterNumber){encounter=owner.Case.EncounterNumber;source.Stop();clock=0;nextPeriodic=10;nextResponse=0;PeriodicPlayCount=0;LastCue=null;}
            if(!owner.Case.Running||!owner.Calibrated||owner.Placement.Editing){source.Stop();return;}
            clock+=Time.deltaTime;
            if(owner.Case.PhysicalTraumaEnabled&&owner.Case.Trauma.Critical){source.Stop();return;}
            if(clock>=nextPeriodic)
            {
                while(nextPeriodic<=clock)nextPeriodic+=10;
                if(periodic&&Play(periodic,"user-provided-my-leg-loop"))PeriodicPlayCount++;
            }
        }
        public bool React()=>Respond(ouch,"recorded-ouch");
        public bool Greet()=>Respond(greeting,"recorded-greeting");
        bool Respond(AudioClip[] clips,string cue)
        {
            if(!owner||!owner.Case.Running||!owner.Calibrated||owner.Placement.Editing||owner.StationInputBlocked||owner.Case.PatientState==DemoPatientState.LessResponsive||Speaking||clock<nextResponse||clips.Length==0)return false;
            return Play(clips[variation++%clips.Length],cue);
        }
        bool Play(AudioClip clip,string cue)
        {
            if(!EMSQuestAudio.Prepare(clip))return false;
            source.Stop();source.mute=false;source.clip=clip;source.pitch=1;source.Play();LastCue=cue;nextResponse=clock+Mathf.Max(2,clip.length+.2f);
            // Presentation event only. No symptom, diagnosis, treatment or clinical score.
            return true;
        }
        void OnDisable(){if(source)source.Stop();}
        void OnApplicationPause(bool paused){if(paused&&source)source.Stop();}
        void OnDestroy(){if(source)Destroy(source.gameObject);}
    }
}
