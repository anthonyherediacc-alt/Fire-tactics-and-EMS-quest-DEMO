using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Meta;

public sealed class EMSQuestBuildValidation : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report)
    {
        if(report.summary.platform!=BuildTarget.Android||
            PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)!="com.emstraining.questpreview")return;
        ValidateAndroidSettings();
    }
    public static void ValidateAndroidSettings()
    {
        var settings=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        bool composition=false;
        if(settings)foreach(var feature in settings.GetFeatures<OpenXRFeature>())
            if(feature.GetType().Name=="OpenXRCompositionLayersFeature")composition=feature.enabled;
        var camera=settings?settings.GetFeature<ARCameraFeature>():null;
        if(!camera||!camera.enabled||!composition)
            throw new BuildFailedException("EMS Quest MR requires both Meta Camera (Passthrough) and OpenXR Composition Layers enabled.");
        var joints=settings.GetFeature<UnityEngine.XR.Hands.OpenXR.HandTracking>();
        var aim=settings.GetFeature<UnityEngine.XR.Hands.OpenXR.MetaHandTrackingAim>();
        if(!joints||!joints.enabled||!aim||!aim.enabled)
            throw new BuildFailedException("Quest hands require the OpenXR hand tracking subsystem and Meta hand aim.");
        var boundary=settings.GetFeature<BoundaryVisibilityFeature>();
        if(!boundary||!boundary.enabled)
            throw new BuildFailedException("EMS Quest requires Meta Boundary Visibility for passthrough room movement.");
        if(new SerializedObject(boundary).FindProperty("m_SuppressVisibility").boolValue)
            throw new BuildFailedException("EMS Quest must control boundary suppression contextually so warehouse mode restores the boundary.");
    }
}
