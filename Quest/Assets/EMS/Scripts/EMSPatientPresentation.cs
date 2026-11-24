using UnityEngine;
namespace EMS.Training {
 public sealed class EMSPatientPresentation : MonoBehaviour
 {
  public EMSPatientProfile profile;
  public DemoPatientState State {get;private set;}
  public float WoundX=.13f;
  public float BreathsPerMinute=26;
  public bool MotionPaused;
  SkinnedMeshRenderer[] skins;Renderer[] renderers;MaterialPropertyBlock block;
  AudioSource voice;float phase;
  void Awake(){skins=GetComponentsInChildren<SkinnedMeshRenderer>();renderers=GetComponentsInChildren<Renderer>();block=new MaterialPropertyBlock();voice=gameObject.AddComponent<AudioSource>();voice.spatialBlend=1;voice.playOnAwake=false;voice.maxDistance=5;voice.rolloffMode=AudioRolloffMode.Linear;}
  public void SetState(DemoPatientState state)
  {
   State=state;if(!profile)return;voice.Stop();voice.clip=state==DemoPatientState.ResponsiveDistressed?profile.distressedVoice:state==DemoPatientState.LessResponsive?profile.lessResponsiveVoice:profile.improvingVoice;if(voice.clip)voice.Play();
  }
  void LateUpdate()
  {
   if(voice){voice.volume=.72f*EMSSoundMix.Gain(EMSSoundGroup.Patient);if(MotionPaused)voice.Stop();}
   if(!profile)return;
   float rate=BreathsPerMinute;
   if(!MotionPaused)phase+=Time.deltaTime*Mathf.Clamp(rate,4,40)/60*2*Mathf.PI;
   foreach(var s in skins){int index=s.sharedMesh.GetBlendShapeIndex("EMS_Breath");if(index>=0)s.SetBlendShapeWeight(index,(.5f-.5f*Mathf.Cos(phase))*100);}
   foreach(var r in renderers)
   {
    r.GetPropertyBlock(block);block.SetMatrix("_PatientWorldToLocal",transform.worldToLocalMatrix);
    var wound=profile.woundLocation;wound.x=WoundX;block.SetVector("_WoundCenter",wound);block.SetFloat("_WoundRadius",profile.woundRadius);block.SetFloat("_Blood",profile.bloodVisibility);block.SetFloat("_Staining",profile.staining);block.SetFloat("_Wetness",profile.wetness);r.SetPropertyBlock(block);
   }
  }
 }
}
