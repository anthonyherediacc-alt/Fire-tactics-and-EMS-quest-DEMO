using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using EMS.Training;

public static class EMSPreviewSetup
{
    public static string Configure()
    {
        if (EditorApplication.isPlaying) throw new Exception("Exit Play mode first.");
        var c = UnityEngine.Object.FindFirstObjectByType<EMSTrainingController>();
        if (!c) throw new Exception("Open the EMS scene first.");
        PlayerSettings.productName = "EMS AR Preview";
        PlayerSettings.companyName = "EMS Training";
        PlayerSettings.bundleVersion = "0.6.2";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.emstraining.arpreview");
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.iOS.targetOSVersionString = "16.0";
        PlayerSettings.iOS.cameraUsageDescription = "Place and view an EMS training patient in your room using augmented reality.";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[]{UnityEngine.Rendering.GraphicsDeviceType.Metal});
        PlayerSettings.runInBackground = true;
        var general = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.iOS);
        if (general == null) throw new Exception("iOS XR settings missing in AR template.");
        var manager = general.AssignedSettings;
        general.InitManagerOnStart = true;
        // The custom desktop preview supplies its own floor and camera.
        var desktop = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
        if(desktop){desktop.InitManagerOnStart=false;EditorUtility.SetDirty(desktop);}
        if (!XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.ARKit.ARKitLoader", BuildTargetGroup.iOS))
            if (!manager.activeLoaders.Any(l=>l.GetType().Name == "ARKitLoader")) throw new Exception("Could not enable ARKit.");
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene("Assets/EMS/Scenes/EMS_GSW_Training.unity", true)};
        EMSPatientVisualSetup.Apply(c);
        EMSClipAuthoring.Build(c);
        EditorUtility.SetDirty(manager); EditorUtility.SetDirty(general);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
        EditorSceneManager.SaveScene(c.gameObject.scene);
        return "EMS AR Preview 0.6.2 configured: floating world-space controls, recorded observations, iOS 16, Metal, IL2CPP, ARKit and animated textured patient.";
    }
}

