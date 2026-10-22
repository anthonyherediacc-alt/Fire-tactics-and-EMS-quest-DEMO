using UnityEngine;
namespace EMS.Training {
 [CreateAssetMenu(menuName="EMS/Dummy registration profile")]
 public sealed class EMSDummyProfile:ScriptableObject {
  public string trainer="CRiSis Adult ALS LF03890IP · measurements not acquired";
  [TextArea] public string notes="These are provisional points on the digital model, NOT dimensions of the physical trainer. Review model points before using assisted registration. Actual limb pose must be fitted separately.";
  public bool modelLandmarksReviewed;
  public string[] labels={"left shoulder","right shoulder","left hip","right hip","sternum (independent check)"};
  public Vector3[] modelPoints={new Vector3(-.2f,.24f,.4f),new Vector3(.2f,.24f,.4f),new Vector3(-.13f,.17f,-.13f),new Vector3(.13f,.17f,-.13f),new Vector3(0,.26f,.3f)};
  public bool fitMeasuredUniformScale;
  public float maximumErrorMeters=.03f;
 }
}
