using UnityEngine;
using UnityEngine.XR.ARFoundation;
namespace EMS.Training {
 public sealed class EMSRoomLighting : MonoBehaviour
 {
  public ARCameraManager cameraManager;public Light key;
  float intensity=1;Color tint=Color.white;
  void OnEnable(){if(cameraManager)cameraManager.frameReceived+=Frame;}
  void OnDisable(){if(cameraManager)cameraManager.frameReceived-=Frame;}
  void Frame(ARCameraFrameEventArgs args){var e=args.lightEstimation;if(e.averageBrightness.HasValue)intensity=Mathf.Clamp(e.averageBrightness.Value,.25f,1.6f);if(e.colorCorrection.HasValue)tint=e.colorCorrection.Value;}
  void Update(){if(!key)return;float t=1-Mathf.Exp(-Time.deltaTime*2);key.intensity=Mathf.Lerp(key.intensity,intensity,t);key.color=Color.Lerp(key.color,tint,t);}
 }
}
