using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
namespace EMS.Training
{
 public sealed class EMSCapabilities:MonoBehaviour
 {
  public AROcclusionManager occlusion;
  public string Status {get;private set;}="Checking depth support";
  float nextCheck;
  void Update()
  {
   if(Time.unscaledTime<nextCheck)return;nextCheck=Time.unscaledTime+1;
   var questDepth=occlusion?occlusion.GetComponent<EMSDepthOcclusion>():null;
   if(questDepth&&questDepth.enabled){Status=questDepth.Status;return;}
   if(Application.isEditor){Status="Editor preview · device depth untested";return;}
   var descriptor=occlusion?occlusion.subsystem?.subsystemDescriptor:null;
   if(descriptor==null){Status="No depth provider · placement still available";return;}
   bool environment=descriptor.environmentDepthImageSupported==Supported.Supported;
   bool human=descriptor.humanSegmentationDepthImageSupported==Supported.Supported&&descriptor.humanSegmentationStencilImageSupported==Supported.Supported;
   occlusion.requestedEnvironmentDepthMode=environment?EnvironmentDepthMode.Fastest:EnvironmentDepthMode.Disabled;
   occlusion.requestedHumanDepthMode=!environment&&human?HumanSegmentationDepthMode.Fastest:HumanSegmentationDepthMode.Disabled;
   occlusion.requestedHumanStencilMode=!environment&&human?HumanSegmentationStencilMode.Fastest:HumanSegmentationStencilMode.Disabled;
   occlusion.requestedOcclusionPreferenceMode=environment?OcclusionPreferenceMode.PreferEnvironmentOcclusion:OcclusionPreferenceMode.PreferHumanOcclusion;
   bool depth=occlusion.TryGetEnvironmentDepthTexture(out var texture)&&texture;
   Status=environment?(depth?"Environment depth active":"Depth supported · waiting for frames"):human?(occlusion.humanDepthTexture?"People depth active · objects not covered":"People depth supported · waiting for frames"):"Depth unavailable · hands/objects may draw behind patient";
   var floors=GetComponent<EMSFloorDetection>();if(floors)Status=floors.Status+(depth?" · depth active":"");
  }
 }
}
