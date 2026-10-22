using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.XR.Management;
using EMS.Training;

public static class BuildEMSScene
{
    [MenuItem("EMS/Create Training Scene")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play before setup.");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save your scene before setup; unsaved work is preserved.");
        if(UnityEngine.Object.FindFirstObjectByType<EMSTrainingController>()){EMSGroundSetup.Apply();return;}
        if(File.Exists("Assets/EMS/Scenes/EMS_GSW_Training.unity")){
            EditorSceneManager.OpenScene("Assets/EMS/Scenes/EMS_GSW_Training.unity");EMSGroundSetup.Apply();return;
        }
        const string folder="Assets/EMS/Scenes";
        Directory.CreateDirectory(folder);
        var current=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(string.IsNullOrEmpty(current.path))EditorSceneManager.SaveScene(current,folder+"/OriginalTemplate.unity");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var controller=new GameObject("EMS Scenario").AddComponent<EMSTrainingController>();
        new GameObject("AR Session",typeof(ARSession),typeof(ARInputManager));
        var origin=new GameObject("XR Origin").AddComponent<XROrigin>();
        var offset=new GameObject("Camera Offset");offset.transform.SetParent(origin.transform,false);origin.CameraFloorOffsetObject=offset;
        var cg=new GameObject("AR Camera");cg.tag="MainCamera";cg.transform.SetParent(offset.transform,false);
        var camera=cg.AddComponent<Camera>();camera.nearClipPlane=.05f;camera.farClipPlane=100;camera.backgroundColor=new Color(.025f,.04f,.06f);camera.clearFlags=CameraClearFlags.SolidColor;
        cg.AddComponent<AudioListener>();cg.AddComponent<ARCameraManager>();cg.AddComponent<ARCameraBackground>();
        var occ=cg.AddComponent<AROcclusionManager>();occ.requestedEnvironmentDepthMode=EnvironmentDepthMode.Fastest;
        var driver=cg.AddComponent<TrackedPoseDriver>();
        driver.positionInput=new InputActionProperty(new InputAction("Position",InputActionType.Value,"<XRHMD>/centerEyePosition",expectedControlType:"Vector3"));
        driver.rotationInput=new InputActionProperty(new InputAction("Rotation",InputActionType.Value,"<XRHMD>/centerEyeRotation",expectedControlType:"Quaternion"));
        driver.trackingStateInput=new InputActionProperty(new InputAction("Tracking",InputActionType.Value,"<XRHMD>/trackingState",expectedControlType:"Integer"));
        origin.Camera=camera;origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;
        var planes=origin.gameObject.AddComponent<ARPlaneManager>();planes.requestedDetectionMode=PlaneDetectionMode.Horizontal;
        controller.viewCamera=camera;controller.raycasts=origin.gameObject.AddComponent<ARRaycastManager>();controller.anchors=origin.gameObject.AddComponent<ARAnchorManager>();
        var light=new GameObject("Key Light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.25f;light.transform.rotation=Quaternion.Euler(45,-25,0);RenderSettings.ambientLight=new Color(.65f,.7f,.75f);
        Directory.CreateDirectory("Assets/EMS/Materials");
        var skin=Material("Mannequin",new Color(.69f,.57f,.43f));var suit=Material("Uniform",new Color(.1f,.28f,.34f));var red=Material("Wound",new Color(.7f,.02f,.04f));var ground=Material("Floor",new Color(.035f,.05f,.065f));
        var patient=new GameObject("Patient reference proxy");controller.patient=patient.transform;
        Part("Torso",patient.transform,new Vector3(0,.14f,.2f),new Vector3(.42f,.24f,.62f),suit);
        Part("Pelvis",patient.transform,new Vector3(0,.13f,-.17f),new Vector3(.36f,.22f,.24f),suit);
        Part("Head",patient.transform,new Vector3(0,.16f,.68f),new Vector3(.23f,.25f,.27f),skin);
        Part("Left arm",patient.transform,new Vector3(-.29f,.12f,.18f),new Vector3(.12f,.17f,.67f),skin);
        Part("Right arm",patient.transform,new Vector3(.29f,.12f,.18f),new Vector3(.12f,.17f,.67f),skin);
        Part("Left leg",patient.transform,new Vector3(-.115f,.12f,-.64f),new Vector3(.17f,.2f,.78f),suit);
        Part("Right leg",patient.transform,new Vector3(.115f,.12f,-.64f),new Vector3(.17f,.2f,.78f),skin);
        var wound=Part("Thigh wound marker",patient.transform,new Vector3(.13f,.225f,-.41f),new Vector3(.075f,.012f,.09f),red);controller.wound=wound.transform;
        AddPatientModel(controller);
        controller.previewEnvironment=new GameObject("Desktop preview floor");var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Floor";floor.transform.SetParent(controller.previewEnvironment.transform);floor.transform.position=new Vector3(0,-.06f,0);floor.transform.localScale=new Vector3(200,.1f,200);floor.GetComponent<Renderer>().sharedMaterial=ground;
        camera.transform.position=new Vector3(0,2.6f,-2.6f);camera.transform.LookAt(new Vector3(0,.15f,0));
        XRGeneralSettingsPerBuildTarget store;
        if(!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,out store))
        {
            store=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(store,"Assets/EMS/XRSettings.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey,store,true);
        }
        if(!store.HasSettingsForBuildTarget(BuildTargetGroup.iOS))store.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.iOS);
        if(!store.HasManagerSettingsForBuildTarget(BuildTargetGroup.iOS))store.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.iOS);
        var xr=store.SettingsForBuildTarget(BuildTargetGroup.iOS);
        if(!XRPackageMetadataStore.AssignLoader(xr.Manager,"UnityEngine.XR.ARKit.ARKitLoader",BuildTargetGroup.iOS))throw new Exception("Could not assign ARKit loader");
        PlayerSettings.iOS.cameraUsageDescription="Camera access places the EMS training reference in your room.";
        PlayerSettings.iOS.targetOSVersionString="16.0";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.productName="EMS Scenario Lab";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS,"com.emstraining.scenariolab");
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS,ScriptingImplementation.IL2CPP);
        EditorSceneManager.SaveScene(scene,folder+"/EMS_GSW_Training.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(folder+"/EMS_GSW_Training.unity",true)};
        AssetDatabase.SaveAssets();Selection.activeGameObject=controller.gameObject;
        Debug.Log("EMS training scene created. Press Play for desktop preview; build on macOS for device AR.");
    }
    static Material Material(string name,Color c)
    {
        var path="Assets/EMS/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=c;return m;
    }
    public static void AddPatientModel(EMSTrainingController controller)
    {
        const string folder="Assets/EMS/Models/TeamPatient/";
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"TeamPatient.glb");
        if(!asset)throw new Exception("Team patient model has not finished importing.");
        foreach(Transform child in controller.patient)if(child!=controller.wound)child.gameObject.SetActive(false);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.name="Patient — team model";
        model.transform.SetParent(controller.patient,false);
        model.transform.localRotation=Quaternion.Euler(0,180,0)*Quaternion.Euler(-90,0,0);
        var renderers=model.GetComponentsInChildren<Renderer>();
        var bounds=renderers[0].bounds;
        foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        model.transform.localScale=Vector3.one*(1.75f/bounds.size.z);
        bounds=renderers[0].bounds;
        foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        model.transform.position+=new Vector3(controller.patient.position.x-bounds.center.x,controller.patient.position.y-bounds.min.y,controller.patient.position.z-bounds.center.z);
        // Static posed copy provides a matching surface for instructor wound placement.
        var meshes=model.GetComponentsInChildren<MeshFilter>();
        var parts=new System.Collections.Generic.List<CombineInstance>();
        foreach(var mf in meshes)
            for(int s=0;s<mf.sharedMesh.subMeshCount;s++)
                parts.Add(new CombineInstance {mesh=mf.sharedMesh,subMeshIndex=s,transform=model.transform.worldToLocalMatrix*mf.transform.localToWorldMatrix});
        var combined=new Mesh {name="Team patient placement surface",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        combined.CombineMeshes(parts.ToArray(),true,true);
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(folder+"PlacementSurface.asset");
        if(saved){EditorUtility.CopySerialized(combined,saved);UnityEngine.Object.DestroyImmediate(combined);}else{saved=combined;AssetDatabase.CreateAsset(saved,folder+"PlacementSurface.asset");}
        var surface=model.AddComponent<MeshCollider>();surface.sharedMesh=saved;
        controller.patientSurface=surface;
        controller.wound.localPosition=new Vector3(.13f,.3f,-.28f);
        Physics.SyncTransforms();controller.MoveWound(.13f);
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
    }
    static GameObject Part(string name,Transform parent,Vector3 pos,Vector3 scale,Material mat)
    {var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;return g;}
}



