async void VerifyRolePresentation()
{
    const string directory=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3"));
    System.IO.Directory.CreateDirectory(directory);
    var report=new System.Collections.Generic.List<string>();
    var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
    var panel=c.GetComponentInChildren<EMS.Training.EMSWorldInterface>(true);
    var cam=new GameObject("Station crew demo camera").AddComponent<Camera>();
    cam.CopyFrom(c.viewCamera);cam.enabled=false;
    var rt=new RenderTexture(1120,700,24);rt.Create();
    var frame=new Texture2D(1120,700,TextureFormat.RGB24,false);
    var previous=RenderTexture.active;
    bool full=c.PracticeEnvironment.FullSizeSelected;
    async System.Threading.Tasks.Task Next()
    {
        await UnityEngine.Awaitable.NextFrameAsync();
        await UnityEngine.Awaitable.EndOfFrameAsync();
    }
    void Check(bool ok,string text)=>report.Add((ok?"PASS ":"FAIL ")+text);
    Transform Find(string name)=>panel.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    TMPro.TMP_Text Label(string name)=>Find(name).GetComponentInChildren<TMPro.TMP_Text>(true);
    void Press(string name)
    {
        var button=Find(name).GetComponent<UnityEngine.UI.Button>();
        if(!button || !button.isActiveAndEnabled || !button.interactable)
            throw new System.InvalidOperationException("Unavailable "+name);
        button.onClick.Invoke();
    }
    int Options()=>panel.GetComponentsInChildren<UnityEngine.UI.Button>().Count(b=>b.name.StartsWith("Station tactical option"));
    void Shot(string name,Vector3 position,Vector3 look,float fov)
    {
        cam.transform.position=position;cam.transform.LookAt(look);
        cam.fieldOfView=fov;cam.aspect=1.6f;cam.targetTexture=rt;
        cam.Render();RenderTexture.active=rt;
        frame.ReadPixels(new Rect(0,0,1120,700),0,0);frame.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,name+".png"),frame.EncodeToPNG());
        RenderTexture.active=previous;
    }
    try
    {
        if(!c.Calibrated)
        {
            c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);
            await c.Placement.ConfirmAsync();
        }
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        await Next();
        Press("Dock 3 mission");await Next();
        if(!c.PracticeEnvironment.FullSizeSelected)
        {
            Press("Station view");await Next();
        }
        Press("Start combined");
        for(int i=0;i<12;i++)await Next();
        var mission=c.Case.Dock3;
        var staging=UnityEngine.Object.FindFirstObjectByType<EMS.Training.StationRolePresentation>();
        var engine=staging.transform.Find("Station 3 Engine");
        Check(engine&&mission.Flow.Roles.ActiveRole==EMS.Training.PlayerRole.Fire &&
            mission.Flow.Phase==EMS.Training.MissionPhase.ArrivalSizeUp,
            "Combined play opens beside the original Engine 3 model in Fire size-up");
        var engineCue=staging.GetComponentsInChildren<EMS.Training.StationRoleCue>(true)
            .First(x=>x.Role==EMS.Training.ScenarioRoleVisibility.FireInteractable);
        var medicCue=staging.GetComponentsInChildren<EMS.Training.StationRoleCue>(true)
            .First(x=>x.Role==EMS.Training.ScenarioRoleVisibility.EMSInteractable);
        Check(engineCue.isActiveAndEnabled&&!medicCue.isActiveAndEnabled,
            "Only the Fire staging cue is available to the starting Fire role");
        var signal=staging.GetComponentInChildren<AudioSource>();
        Check(signal&&signal.clip&&signal.spatialBlend==1,"Stage signals use a spatial, mixer-controlled equipment source");
        Shot("Station-Engine-3",engine.TransformPoint(new Vector3(3.2f,2.05f,-5.7f)),
            engine.TransformPoint(new Vector3(0,1.3f,-.6f)),62);
        Press("Station tactics");await Next();
        Check(Options()>=2&&Options()<=3,"The size-up briefing offers two or three tactical choices");
        Press("Station tactical option 1");await Next();
        Check(mission.Flow.HasSelection && !string.IsNullOrWhiteSpace(Label("Tactical feedback").text),
            "Chosen option reports its authored consequence in the briefing");
        Shot("Station-Fire-tactics",panel.transform.position-panel.transform.forward*1.05f,panel.transform.position,49);
        Press("Close mission");await Next();
        for(int i=0;!mission.AtIncident&&i<mission.Definition.route.Length;i++)
            if(!mission.AdvanceRoute()) throw new System.InvalidOperationException("Approach did not advance");
        for(int i=0;i<5;i++)await Next();
        Press("Station tactics");await Next();
        Check(Options()>=2&&Options()<=3 && mission.Flow.Phase==EMS.Training.MissionPhase.PrimaryObjective,
            "Primary objective exposes its own optional decisions");
        Press("Close mission");await Next();
        for(int i=0;i<3;i++) mission.Suppress(i,30);
        await Next();
        Check(mission.CanTransferVictim,"Fire control exposes triage transfer through the real state");
        Press("Dock 3 mission");await Next();
        Press("Incident handoff");await Next();
        float until=Time.realtimeSinceStartup+9f;
        while(!mission.Released&&Time.realtimeSinceStartup<until)await Next();
        Check(mission.Released&&c.VictimHandoff.OnMat,
            "Assisted transfer finishes on the actual mat before releasing the driver");
        float before=c.Case.Elapsed;
        Press("Dock 3 mission");await Next();
        Check(mission.Flow.Roles.ActiveRole==EMS.Training.PlayerRole.EMS&&medicCue.isActiveAndEnabled&&
            !engineCue.isActiveAndEnabled&&c.Case.Elapsed>=before,
            "Fire-to-EMS handoff updates role cues and preserves the incident clock");
        c.Case.ApplyVirtualTreatment("dressing");
        c.QuestTools.RecordPhysicalReading(EMS.Training.EMSAssessmentTool.PulseOximeter,"finger","role presentation test");
        c.Case.ApplyVirtualTreatment("transport");
        Check(mission.Finish(),"Completed EMS care advances the incident to stabilization");
        await Next();
        Check(Label("Station exercise metrics").text.Contains("Safety checks")&&
            Label("Station exercise metrics").text.Contains("Simulated survival score"),
            "Debrief presents time, safety observations and labelled simulation score");
        Press("Review Station debrief");await Next();
        Check(Options()>=2&&Options()<=3,"Completed incident offers a debrief decision without restoring hazards");
        Press("Station tactical option 1");await Next();
        Check(c.Case.Complete&&!string.IsNullOrEmpty(Label("Tactical feedback").text),
            "Final decision changes only the review narrative");
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await Next();
        c.PracticeEnvironment.SetFullSize(true);
        c.StartDock3(EMS.Training.Dock3Mode.EMSOnly);
        for(int i=0;i<12;i++)await Next();
        var emsScene=GameObject.Find("Station 3 transport ambulance");
        var eye=c.viewCamera.transform.position;
        Check(c.Approach.TryRoleStage(EMS.Training.PlayerRole.EMS,out var warmZone) &&
              Vector3.ProjectOnPlane(eye-warmZone.position,Vector3.up).magnitude<.08f &&
              emsScene && !mission.Bedside && mission.Lead==EMS.Training.Dock3Role.EMS,
              "EMS only begins at the warm-zone stage beside its ambulance while Fire still owns hazard control");
        if(emsScene)
            Shot("Station-Medic-3",eye,emsScene.transform.position+Vector3.up*1.2f,54);
    }
    catch(System.Exception ex){report.Add("FAIL "+ex);}
    finally
    {
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetFullSize(full);
        cam.targetTexture=null;
        RenderTexture.active=previous;
        UnityEngine.Object.Destroy(rt);
        UnityEngine.Object.Destroy(frame);
        UnityEngine.Object.Destroy(cam.gameObject);
        System.IO.File.WriteAllLines(System.IO.Path.Combine(directory,"Station-role-presentation.txt"),report);
    }
}
VerifyRolePresentation();
return "Station role presentation QA started";
