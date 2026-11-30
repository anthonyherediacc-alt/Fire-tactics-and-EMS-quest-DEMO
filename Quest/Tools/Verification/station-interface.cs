async void Run()
{
    string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3"));
    System.IO.Directory.CreateDirectory(folder);
    var checks = new System.Collections.Generic.List<string>();
    var toggles = new System.Collections.Generic.HashSet<string>();
    var c = UnityEngine.Object.FindAnyObjectByType<EMS.Training.EMSTrainingController>();
    var panel = c.GetComponentInChildren<EMS.Training.EMSWorldInterface>(true);
    bool full = c.PracticeEnvironment.FullSizeSelected;
    var cam = new GameObject("Station interface evidence").AddComponent<Camera>();
    cam.CopyFrom(c.viewCamera);
    cam.enabled = false;
    cam.stereoTargetEye = StereoTargetEyeMask.None;
    var rt = new RenderTexture(1120,700,24);
    rt.Create();
    var texture = new Texture2D(1120,700,TextureFormat.RGB24,false);
    var originalTarget = RenderTexture.active;
    async System.Threading.Tasks.Task Frame()
    {
        await UnityEngine.Awaitable.NextFrameAsync();
        await UnityEngine.Awaitable.EndOfFrameAsync();
    }
    void Check(bool valid, string title)
    {
        checks.Add((valid ? "PASS " : "FAIL ") + title);
    }
    Transform Find(string name) => panel.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
    UnityEngine.UI.Button Button(string name) => Find(name).GetComponent<UnityEngine.UI.Button>();
    TMPro.TMP_Text Label(string name) => Find(name).GetComponentInChildren<TMPro.TMP_Text>(true);
    bool Visible(string name) => Find(name).gameObject.activeInHierarchy;
    void Press(string name)
    {
        var button = Button(name);
        if (!button.isActiveAndEnabled || !button.interactable) throw new System.InvalidOperationException("Unavailable: " + name);
        button.onClick.Invoke();
    }
    void Toggle(string name)
    {
        Press(name);
        if (!toggles.Add(name)) toggles.Remove(name);
    }
    void Capture(string name, Vector3 position, Vector3 target, float fov)
    {
        cam.transform.position = position;
        cam.transform.LookAt(target);
        cam.fieldOfView = fov;
        cam.aspect = 1.6f;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        texture.ReadPixels(new Rect(0,0,1120,700),0,0);
        texture.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+".png"),texture.EncodeToPNG());
        RenderTexture.active = originalTarget;
    }

    try
    {
        if (!c.Calibrated)
        {
            c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);
            await c.Placement.ConfirmAsync();
        }
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        await Frame();

        Press("Dock 3 mission");
        await Frame();
        if (!c.PracticeEnvironment.FullSizeSelected)
        {
            Press("Station view");
            await Frame();
            float timeout = Time.realtimeSinceStartup + 6;
            while (c.PracticeEnvironment.Transitioning && Time.realtimeSinceStartup < timeout) await Frame();
        }
        Check(c.PracticeEnvironment.FullSizeSelected && Label("Station view").text=="Use passthrough",
              "Full-size gas station is reachable from the briefing");
        Capture("Station-briefing",panel.transform.position-panel.transform.forward*1.0f,panel.transform.position,45);
        Press("Mission accessibility");
        await Frame();
        Check(Visible("Mission captions") && Visible("Mission caption size") && Visible("Mission caption backing") &&
              Visible("Station stick layout") && Visible("Station comfort vignette") && Visible("Fire trigger mode") &&
              !Visible("Start combined"),"Accessibility exposes display and controller options without underlying action targets");
        var panelWidth = panel.PhysicalWidth;
        var patientPose = c.patient.position;
        var panelPose = panel.transform.position;
        var startRotation = panel.transform.rotation;
        Toggle("Mission panel size");
        await Frame();
        Check(Mathf.Abs(Mathf.Max(panelWidth,panel.PhysicalWidth)/Mathf.Min(panelWidth,panel.PhysicalWidth)-1.25f)<.001f &&
              Vector3.Distance(c.patient.position,patientPose)<.001f &&
              Vector3.Distance(panel.transform.position,panelPose)<.001f &&
              Quaternion.Angle(panel.transform.rotation,startRotation)<.15f,"Large accessibility setting scales world-space hit targets and leaves both anchors stable");
        Capture("Station-accessibility",panel.transform.position-panel.transform.forward*1.15f,panel.transform.position,45);
        Toggle("Mission panel size");

        bool initialCaptions = Label("Mission captions").text.EndsWith("On");
        if (!initialCaptions) Toggle("Mission captions");
        bool initialCaptionSize = Label("Mission caption size").text.EndsWith("Large");
        if (!initialCaptionSize) Toggle("Mission caption size");
        bool initialCaptionDim = Label("Mission caption backing").text.EndsWith("Dimmed");
        if (!initialCaptionDim) Toggle("Mission caption backing");
        bool initialNeutral = Label("Mission role color").text.EndsWith("Neutral");
        if (!initialNeutral) Toggle("Mission role color");
        await Frame();

        Press("Close mission");
        await Frame();
        Press("Start combined");
        for (int i=0;i<6;i++) await Frame();
        var mission = c.Case.Dock3;
        Check(Visible("Fire dispatch") && !Visible("Reading plane") && Visible("Demo play"),"Fire response shows the compact rail and leaves unrelated readings out of the working view");
        var railDistance = Vector3.Distance(panel.transform.position,c.viewCamera.transform.position);
        Check(railDistance>1.0f && railDistance<1.5f,"Forecourt opens with the rail at a reachable, clear distance");
        Check(Label("Dock 3 mission").text==mission.Definition.route[1].label,"Next action uses the authored landmark name");
        Check(Visible("Authored mission caption") && Label("Caption speaker").text=="Dispatch" &&
              Label("Caption text").text==mission.Definition.dispatch && Label("Caption text").fontSize>=22 &&
              Find("Authored mission caption").GetComponent<EMS.Training.EMSRoundedImage>().color.a<1 &&
              Label("Caption speaker").color==Label("Caption text").color,
              "Dispatch appears with speaker name, saved size and backing and neutral role accents");
        Capture("Station-fire-rail",c.viewCamera.transform.position,panel.transform.TransformPoint(0,-70,0),50);

        Press("Demo play");
        await Frame();
        Check(Label("Demo play").text=="Resume" && Label("Response status").text.Contains("PAUSED") &&
              mission.RouteStop==0,"Pause explicitly offers Resume and preserves the stage");
        Press("Demo play");
        await Frame();
        Press("Dock 3 mission");
        await Frame();
        Check(mission.RouteStop>=1 && c.Case.Running,"Existing route input advances after resume");
        while (!mission.AtIncident) mission.AdvanceRoute();
        await Frame();
        for (int i=0;i<3;i++) mission.Suppress(i,10);
        mission.ReleasePatient();
        await Frame();
        Check(Visible("Authored mission caption") && Label("Caption speaker").text=="Fire crew" &&
              Label("Caption text").text==mission.Definition.handoff,"Handoff uses authored text with a separate speaker label");
        mission.Switch();
        await Frame();
        Check(Visible("Reading plane") && !Visible("Fire dispatch") && c.Case.Running &&
              Vector3.Distance(c.patient.position,patientPose)<.001f,"EMS assumes care with its readings and a stable patient");
    }
    catch (System.Exception ex)
    {
        checks.Add("FAIL " + ex);
    }
    finally
    {
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        await Frame();
        if (toggles.Count>0)
        {
            if (!Visible("Close mission")) Press("Dock 3 mission");
            await Frame();
            if (!Visible("Mission captions")) Press("Mission accessibility");
            await Frame();
            foreach (var name in toggles) Press(name);
            Press("Close mission");
            await Frame();
        }
        if (Visible("Close mission")) Press("Close mission");
        c.PracticeEnvironment.SetWarehouse(full);
        cam.targetTexture = null;
        RenderTexture.active = originalTarget;
        UnityEngine.Object.Destroy(rt);
        UnityEngine.Object.Destroy(texture);
        UnityEngine.Object.Destroy(cam.gameObject);
        System.IO.File.WriteAllLines(System.IO.Path.Combine(folder,"Station-interface-test.txt"),checks);
    }
}
Run();
return "Station interface QA started";
