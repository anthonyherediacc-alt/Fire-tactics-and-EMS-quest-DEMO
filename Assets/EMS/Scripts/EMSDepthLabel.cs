using UnityEngine;
using UnityEngine.UI;
namespace EMS.Training {
 public sealed class EMSDepthLabel:MonoBehaviour {
  EMSCapabilities capabilities;Text label;
  void Start(){label=GetComponent<Text>();capabilities=FindFirstObjectByType<EMSCapabilities>();}
  void Update(){if(capabilities)label.text=capabilities.Status;}
 }
}
