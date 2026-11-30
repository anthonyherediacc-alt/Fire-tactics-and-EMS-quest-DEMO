using System.Collections.Generic;
using UnityEngine;
namespace EMS.Training {
 public sealed class EMSPatientPresentation : MonoBehaviour
 {
  public EMSPatientProfile profile;
  public DemoPatientState State {get;private set;}
  public float WoundX=.13f;
  public float BreathsPerMinute=26;
  public bool MotionPaused;
  readonly List<(SkinnedMeshRenderer Skin,int Index)> breathing = new();
  readonly List<Renderer> woundSurfaces = new();
  MaterialPropertyBlock block;
  Matrix4x4 previousMatrix;
  Vector3 previousWound;
  Vector4 previousAppearance;
  float previousBreath=-1;
  bool appearanceReady;
  AudioSource voice;float phase;
  void Awake()
  {
   block=new MaterialPropertyBlock();
   voice=gameObject.AddComponent<AudioSource>();
   voice.spatialBlend=1;voice.playOnAwake=false;voice.maxDistance=5;voice.rolloffMode=AudioRolloffMode.Linear;
  }
  void Start()
  {
   foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
   {
    if(!skin.sharedMesh)continue;
    int index=skin.sharedMesh.GetBlendShapeIndex("EMS_Breath");
    if(index>=0)breathing.Add((skin,index));
   }
   var materials=new List<Material>();
   foreach(var renderer in GetComponentsInChildren<Renderer>())
   {
    renderer.GetSharedMaterials(materials);
    if(materials.Exists(material=>material && material.shader.name=="EMS/PatientSurface"))
     woundSurfaces.Add(renderer);
   }
  }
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
   float breath=(.5f-.5f*Mathf.Cos(phase))*100;
   if(breath!=previousBreath)
   {
    foreach(var target in breathing)if(target.Skin)target.Skin.SetBlendShapeWeight(target.Index,breath);
    previousBreath=breath;
   }
   if(woundSurfaces.Count==0)return;
   var matrix=transform.worldToLocalMatrix;
   var wound=profile.woundLocation;wound.x=WoundX;
   var appearance=new Vector4(profile.woundRadius,profile.bloodVisibility,profile.staining,profile.wetness);
   if(appearanceReady && matrix.Equals(previousMatrix) && wound.Equals(previousWound) && appearance.Equals(previousAppearance))return;
   foreach(var renderer in woundSurfaces)
   {
    if(!renderer)continue;
    renderer.GetPropertyBlock(block);
    block.SetMatrix("_PatientWorldToLocal",matrix);
    block.SetVector("_WoundCenter",wound);
    block.SetFloat("_WoundRadius",appearance.x);
    block.SetFloat("_Blood",appearance.y);
    block.SetFloat("_Staining",appearance.z);
    block.SetFloat("_Wetness",appearance.w);
    renderer.SetPropertyBlock(block);
   }
   previousMatrix=matrix;previousWound=wound;previousAppearance=appearance;
   appearanceReady=true;
  }
 }
}
