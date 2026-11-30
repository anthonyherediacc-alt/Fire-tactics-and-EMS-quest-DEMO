async void Verify(){
    string output=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/Station-core-checks.txt"));
    var result=new System.Collections.Generic.List<string>();
    void Check(bool ok,string label){result.Add((ok?"PASS ":"FAIL ")+label);}
    async System.Threading.Tasks.Task Frame(){await UnityEngine.Awaitable.NextFrameAsync();await UnityEngine.Awaitable.EndOfFrameAsync();}
    var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
    var graphics=c.GetComponent<EMS.Training.EMSGraphicsSettings>();var saved=graphics.Preset;
    var settings=new[]{"EMS.Station.SwappedSticks","EMS.Station.ToggleSpray","EMS.Station.Vignette"};
    int[] original=settings.Select(key=>PlayerPrefs.GetInt(key,-1)).ToArray();
    var testBox=new GameObject("Existing room furnishing");
    var lateBox=new GameObject("Newly reported room furnishing");
    var mesh=new GameObject("Refreshed room mesh");
    var previous=testBox.AddComponent<BoxCollider>();testBox.AddComponent<UnityEngine.XR.ARFoundation.ARBoundingBox>();
    var alreadyOff=testBox.AddComponent<SphereCollider>();alreadyOff.enabled=false;
    var arrived=lateBox.AddComponent<BoxCollider>();
    var filter=mesh.AddComponent<MeshFilter>();var meshCollider=mesh.AddComponent<BoxCollider>();
    bool full=c.PracticeEnvironment.WarehouseEnabled;
    try{
        var pipeline=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        graphics.Apply(EMS.Training.EMSGraphicsPreset.Performance,false);
        Check(Mathf.Approximately(pipeline.renderScale,.85f)&&pipeline.msaaSampleCount==2&&QualitySettings.globalTextureMipmapLimit==1,"Quest Performance reduces eye pixels and texture detail");
        graphics.Apply(EMS.Training.EMSGraphicsPreset.Balanced,false);
        Check(pipeline.renderScale==1&&pipeline.msaaSampleCount==2&&QualitySettings.globalTextureMipmapLimit==0,"Quest Balanced retains authored cues and uses 2x MSAA");
        graphics.Apply(EMS.Training.EMSGraphicsPreset.High,false);
        Check(pipeline.renderScale==1&&pipeline.msaaSampleCount==4&&QualitySettings.globalTextureMipmapLimit==0,"Quest High adds edge antialiasing at full resolution");
        string sticks=c.QuestControls.StationSticksLabel,spray=c.QuestControls.StationSprayLabel;
        c.QuestControls.SwapStationSticks();c.QuestControls.ToggleStationSprayMode();
        Check(c.QuestControls.StationSticksLabel!=sticks && c.QuestControls.StationSprayLabel!=spray && c.QuestControls.InputBlocked,"Changes to input mapping cancel pending interactions");
        c.QuestControls.SwapStationSticks();c.QuestControls.ToggleStationSprayMode();
        var startVignette=c.QuestControls.StationVignetteLabel;
        for(int i=0; i<3; i++)c.QuestControls.CycleStationVignette();
        Check(c.QuestControls.StationVignetteLabel==startVignette,"Movement comfort cycles through three stable choices");
        if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
        c.PracticeEnvironment.SetWarehouse(false);c.PracticeEnvironment.SetWarehouse(true);
        for(int i=0;i<7;i++)await Frame();
        Check(c.PracticeEnvironment.WarehouseEnabled && previous.enabled,"Selecting Full-size leaves passthrough and room collision intact until the mission");
        var physical=c.patient.position;
        c.StartDock3(EMS.Training.Dock3Mode.Combined);
        for(int i=0;i<8;i++)await Frame();
        Check(c.Approach.Immersive && !previous.enabled && !alreadyOff.enabled,"Entering immersive mode mutes existing room geometry");
        var eventBox=lateBox.AddComponent<UnityEngine.XR.ARFoundation.ARBoundingBox>();
        var manager=UnityEngine.Object.FindAnyObjectByType<UnityEngine.XR.ARFoundation.ARBoundingBoxManager>();
        var list=new Unity.XR.CoreUtils.Collections.ReadOnlyList<UnityEngine.XR.ARFoundation.ARBoundingBox>(new System.Collections.Generic.List<UnityEngine.XR.ARFoundation.ARBoundingBox>{eventBox});
        manager.trackablesChanged.Invoke(new UnityEngine.XR.ARFoundation.ARTrackablesChangedEventArgs<UnityEngine.XR.ARFoundation.ARBoundingBox>(list,null,null));
        Check(!arrived.enabled,"New box from AR Foundation is muted through its change event");
        var meshManager=UnityEngine.Object.FindAnyObjectByType<UnityEngine.XR.ARFoundation.ARMeshManager>(UnityEngine.FindObjectsInactive.Include);
        var change=typeof(EMS.Training.EMSPracticeEnvironment).GetMethod("OnMeshesChanged",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var meshChanges=new Unity.XR.CoreUtils.Collections.ReadOnlyList<UnityEngine.XR.ARFoundation.MeshUpdateInfo>(new System.Collections.Generic.List<UnityEngine.XR.ARFoundation.MeshUpdateInfo>{new UnityEngine.XR.ARFoundation.MeshUpdateInfo(default,filter)});
        var none=new Unity.XR.CoreUtils.Collections.ReadOnlyList<UnityEngine.XR.ARFoundation.MeshUpdateInfo>(new System.Collections.Generic.List<UnityEngine.XR.ARFoundation.MeshUpdateInfo>());
        var args=new UnityEngine.XR.ARFoundation.ARMeshInfosChangedEventArgs(none,meshChanges,none);
        if(meshManager)meshManager.meshInfosChanged.Invoke(args);else change.Invoke(c.PracticeEnvironment,new object[]{args});
        Check(!meshCollider.enabled,"An updated room mesh cannot become an invisible obstacle");
        var geometry=GameObject.Find("Burning carton 1")?.GetComponent<MeshFilter>()?.sharedMesh;
        Check(geometry&&geometry.vertexCount==38&&!geometry.isReadable,"Fire uses a shared 38-vertex opacity envelope without a CPU mesh copy");
        Check(c.PracticeEnvironment.SetWarehouse(false)&&previous.enabled&&!alreadyOff.enabled&&arrived.enabled&&meshCollider.enabled,"Passthrough restores each collider's original enabled state");
        Check(Vector3.Distance(physical,c.patient.position)<.002f,"Mode switching preserves the anchored patient");
        manager.trackablesChanged.Invoke(new UnityEngine.XR.ARFoundation.ARTrackablesChangedEventArgs<UnityEngine.XR.ARFoundation.ARBoundingBox>(list,null,null));
        Check(arrived.enabled,"Passthrough leaves subsequent room changes live");
    }catch(System.Exception error){result.Add("FAIL "+error);}
    finally{
        if(c.Case.Dock3.Active)c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetWarehouse(full);
        graphics.Apply(saved,false);
        for(int i=0;i<settings.Length;i++)
            if(original[i]<0)PlayerPrefs.DeleteKey(settings[i]);else PlayerPrefs.SetInt(settings[i],original[i]);
        UnityEngine.Object.Destroy(testBox);UnityEngine.Object.Destroy(lateBox);UnityEngine.Object.Destroy(mesh);
        System.IO.File.WriteAllLines(output,result);
    }
}
Verify();return "Station engineering check started";
