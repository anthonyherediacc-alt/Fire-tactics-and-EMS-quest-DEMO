using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    public enum EMSSceneIntensity { Off, Low, High }
    /// <summary>Recorded radio atmosphere for a fictional incident; no live transmissions or case facts.</summary>
    public sealed class EMSScenarioAtmosphere : MonoBehaviour
    {
        EMSTrainingController owner;
        AudioClip[] dispatch;
        readonly List<AudioSource> voices=new List<AudioSource>();
        readonly List<AudioSource> sirens=new List<AudioSource>();
        readonly List<Light> beacons=new List<Light>();
        readonly List<Light> headlights=new List<Light>();
        readonly List<Renderer> lenses=new List<Renderer>();
        readonly List<Material> materials=new List<Material>();
        readonly float[] nextVoice=new float[3];
        GameObject stage;
        float elapsed,duck=1;
        int nextClip,encounter=-1;
        bool suspended=true;
        public EMSSceneIntensity Level {get;private set;}=EMSSceneIntensity.High;
        public bool Audible=>!suspended&&Level!=EMSSceneIntensity.Off;
        public float ListeningDuck=>duck;
        public int DispatchCount=>dispatch==null?0:dispatch.Length;
        public Transform Stage=>stage?stage.transform:null;
        public void CycleIntensity()=>SetIntensity((EMSSceneIntensity)(((int)Level+1)%3));
        public void SetIntensity(EMSSceneIntensity level){Level=level;if(level==EMSSceneIntensity.Off)Silence();}
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;dispatch=Resources.LoadAll<AudioClip>("Audio/Incident/Dispatch");System.Array.Sort(dispatch,(a,b)=>string.CompareOrdinal(a.name,b.name));
            stage=new GameObject("Virtual response vehicle lights and radios");
            for(int i=0;i<3;i++)voices.Add(Source("Recorded radio ambience "+(i+1),new Vector3(i==0?-1.4f:i==1?1.6f:0,1.3f,i==2?-1.7f:.3f),false));
            for(int side=0;side<2;side++)
            {
                float x=side==0?-2.1f:2.1f;
                var sound=Source("Distant siren "+side,new Vector3(x,1,1.6f),true);sound.clip=Resources.Load<AudioClip>("Audio/Incident/Siren"+(side==0?"Wail":"Yelp"));sirens.Add(sound);
                var bar=new GameObject("Virtual light bar "+side);bar.transform.SetParent(stage.transform,false);bar.transform.localPosition=new Vector3(x,1.35f,1.3f);
                for(int color=0;color<2;color++)
                {
                    var tint=color==0?new Color(1,.035f,.015f):new Color(.025f,.16f,1);
                    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=color==0?"Red beacon":"Blue beacon";Destroy(go.GetComponent<Collider>());go.transform.SetParent(bar.transform,false);go.transform.localPosition=new Vector3((color==0?-.17f:.17f),0,0);go.transform.localScale=new Vector3(.29f,.07f,.10f);
                    var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.color=tint;materials.Add(mat);go.GetComponent<Renderer>().sharedMaterial=mat;lenses.Add(go.GetComponent<Renderer>());
                    var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=tint;light.range=4;light.shadows=LightShadows.None;beacons.Add(light);
                }
                for(int lamp=0;lamp<2;lamp++)
                {
                    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Virtual vehicle headlight";Destroy(go.GetComponent<Collider>());go.transform.SetParent(stage.transform,false);go.transform.localPosition=new Vector3(x+(lamp==0?-.3f:.3f),.55f,1.3f);go.transform.localScale=new Vector3(.22f,.11f,.06f);
                    var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.color=new Color(1,.94f,.80f);materials.Add(mat);go.GetComponent<Renderer>().sharedMaterial=mat;
                    go.transform.LookAt(stage.transform.TransformPoint(new Vector3(0,.15f,.10f)));
                    var light=go.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(1,.94f,.80f);light.range=5;light.spotAngle=65;light.innerSpotAngle=35;light.intensity=1.3f;light.shadows=LightShadows.None;headlights.Add(light);
                }
            }
            stage.SetActive(false);
        }
        AudioSource Source(string name,Vector3 position,bool loop)
        {
            var go=new GameObject(name);go.transform.SetParent(stage.transform,false);go.transform.localPosition=position;
            var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=1;source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=2;source.maxDistance=10;source.dopplerLevel=0;source.priority=180;return source;
        }
        void Update()
        {
            if(!owner||!stage)return;
            if(encounter!=owner.Case.EncounterNumber){encounter=owner.Case.EncounterNumber;Silence();elapsed=0;nextClip=0;for(int i=0;i<3;i++)nextVoice[i]=.4f+i*1.15f;}
            bool active=owner.Calibrated&&owner.Case.Running&&!owner.Placement.Editing&&Level!=EMSSceneIntensity.Off;
            stage.SetActive(active);
            if(!active){if(!suspended)Silence();return;}
            stage.transform.SetPositionAndRotation(owner.patient.position,owner.patient.rotation);
            elapsed+=Time.unscaledDeltaTime;
            if(suspended)suspended=false;
            // Recover loops after an audio device reset, including a clip that
            // wasn't ready on its first frame. Retry only while the case runs.
            foreach(var source in sirens)if(!source.isPlaying&&EMSQuestAudio.Prepare(source.clip)){source.mute=false;source.Play();}
            float targetDuck=owner.QuestTools&&owner.QuestTools.ListeningAudioActive?.10f:owner.PatientVoice&&owner.PatientVoice.Speaking?.40f:1;
            duck=Mathf.MoveTowards(duck,targetDuck,Time.unscaledDeltaTime*4);
            float intensity=Level==EMSSceneIntensity.High?1:.35f;
            // Mobile forward rendering has a limited light budget. Keep the visible
            // vehicle lenses flashing, but give the medical examination beam priority.
            bool examining=owner.QuestTools&&owner.QuestTools.Selected==EMSAssessmentTool.Penlight;
            for(int i=0;i<voices.Count;i++)
            {
                var voice=voices[i];voice.volume=.15f*intensity*duck*EMSSoundMix.Gain(EMSSoundGroup.Dispatch);
                if(Level==EMSSceneIntensity.Low&&i>0){voice.Stop();continue;}
                if(!voice.isPlaying&&elapsed>=nextVoice[i]&&dispatch.Length>0)
                {var clip=dispatch[nextClip%dispatch.Length];if(EMSQuestAudio.Prepare(clip)){nextClip++;voice.clip=clip;voice.mute=false;voice.Play();nextVoice[i]=elapsed+clip.length+(Level==EMSSceneIntensity.High?.65f:3.5f)+i*.17f;}}
            }
            foreach(var source in sirens)source.volume=.10f*intensity*duck*EMSSoundMix.Gain(EMSSoundGroup.Sirens);
            // Alternating softened pulses, not rapid full-screen flashes.
            float pulse=.18f+.82f*Mathf.Pow(.5f+.5f*Mathf.Sin(elapsed*Mathf.PI*2*1.4f),2);
            for(int i=0;i<beacons.Count;i++)
            {
                float phase=i%2==0?pulse:1.18f-pulse;beacons[i].enabled=!examining;beacons[i].intensity=phase*2.5f*intensity;
                lenses[i].sharedMaterial.color=beacons[i].color*(.15f+phase*.85f);
            }
            foreach(var light in headlights){light.enabled=!examining;light.intensity=1.3f;}
        }
        void Silence(){foreach(var s in voices)if(s)s.Stop();foreach(var s in sirens)if(s)s.Stop();suspended=true;duck=1;}
        void OnApplicationPause(bool paused){if(paused)Silence();}
        void OnDisable(){Silence();if(stage)stage.SetActive(false);}
        void OnDestroy(){Silence();if(stage)Destroy(stage);foreach(var material in materials)if(material)Destroy(material);}
    }
}
