using System;
using UnityEngine;
namespace EMS.Training
{
 [Serializable] public class AuthoredVitals
 {
  public int pulse=118,systolic=102,diastolic=66,respirations=26,saturation=96;
  public float temperature=36.5f;
 }
 [CreateAssetMenu(menuName="EMS/Scenario")]
 public sealed class EMSScenarioProfile:ScriptableObject
 {
  [TextArea] public string reviewStatus="Authored demonstration. Community partner / medical director review pending.";
  public AuthoredVitals responsive=new AuthoredVitals();
  public AuthoredVitals lessResponsive=new AuthoredVitals{pulse=138,systolic=82,diastolic=50,respirations=30,saturation=92};
  public AuthoredVitals instructorImprovement=new AuthoredVitals();
  public ScenarioSettings timing=new ScenarioSettings();
  public AuthoredVitals Findings(DemoPatientState state)=>state==DemoPatientState.LessResponsive?lessResponsive:state==DemoPatientState.InstructorImprovement?instructorImprovement:responsive;
 }
}
