using UnityEngine;
using UnityEngine.XR.ARFoundation;
namespace EMS.Training
{
 public enum DemoPatientState { ResponsiveDistressed, LessResponsive, InstructorImprovement }
 [CreateAssetMenu(menuName="EMS/Patient presentation")]
 public sealed class EMSPatientProfile : ScriptableObject
 {
  public string assetIdentity="TeamPatient-2026-10-19";
  public string artworkStatus="Development materials: source texture files and facial animation missing";
  public Vector3 woundLocation=new Vector3(.13f,.16f,-.28f);
  public float woundRadius=.019f;
  [Range(0,1)]public float bloodVisibility=.65f;
  [Range(0,1)]public float staining=.65f,wetness=.35f;
  public AudioClip dispatch,distressedVoice,lessResponsiveVoice,improvingVoice;
 }
}
