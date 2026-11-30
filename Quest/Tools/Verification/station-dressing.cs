async void CheckDressing()
{
    string output = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3"));
    System.IO.Directory.CreateDirectory(output);
    var checks=new System.Collections.Generic.List<string>();
    void Check(bool pass,string label)=>checks.Add((pass?"PASS ":"FAIL ")+label);
    var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
    bool full=c.PracticeEnvironment.FullSizeSelected;
    var cam=new GameObject("Dressing QA camera").AddComponent<Camera>();
    cam.CopyFrom(c.viewCamera);cam.enabled=false;cam.stereoTargetEye=StereoTargetEyeMask.None;
    var rt=new RenderTexture(1120,700,24);rt.Create();
    var photo=new Texture2D(1120,700,TextureFormat.RGB24,false);
    var previous=RenderTexture.active;
    async System.Threading.Tasks.Task Frame()
    {
        await UnityEngine.Awaitable.NextFrameAsync();
        await UnityEngine.Awaitable.EndOfFrameAsync();
    }
    void Shot(string file,Transform station,Vector3 point,Vector3 facing)
    {
        var target=station.TransformPoint(point);
        cam.transform.position=target+station.TransformDirection(facing)*.82f+Vector3.up*.16f;
        cam.transform.LookAt(target);
        cam.fieldOfView=49;
        cam.aspect=1.6f;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        photo.ReadPixels(new Rect(0,0,1120,700),0,0);
        photo.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(output,file+".png"),photo.EncodeToPNG());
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
        c.PracticeEnvironment.SetFullSize(true);
        await Frame();
        c.StartDock3(EMS.Training.Dock3Mode.Combined);
        for(int i=0;i<9;i++)await Frame();

        var view=UnityEngine.Object.FindFirstObjectByType<EMS.Training.StationDressingView>();
        var field=view.transform;
        Check(field.parent.name=="Station 3 gas station","Dressing is built through the full-size mission and inherits the model transform");
        var renders=view.GetComponentsInChildren<MeshRenderer>();
        var materials=renders.Select(r=>r.sharedMaterial).Distinct().ToArray();
        var groups=view.GetComponentsInChildren<MeshFilter>();
        long triangles=groups.Sum(f=>(long)f.sharedMesh.GetIndexCount(0)/3L);
        Check(renders.Length>=2 && renders.Length<=3 && materials.Length==1 &&
            materials[0].shader.name=="EMS/Station dressing" && materials[0].shader.isSupported,
            "One shared atlas material across "+renders.Length+" visible dressing groups");
        Check(triangles>0 && triangles<1200 && groups.All(f=>!f.sharedMesh.isReadable),
            triangles+" dressing triangles uploaded without retained CPU mesh buffers");
        Check(view.GetComponentsInChildren<Collider>(true).Length==0,
            "Dressing does not add walk or patient-tool collision");

        var material=materials[0];
        float start=material.GetFloat("_IncidentTime");
        for(int i=0;i<12;i++)await Frame();
        float running=material.GetFloat("_IncidentTime");
        c.Case.Pause();await Frame();
        float paused=material.GetFloat("_IncidentTime");
        for(int i=0;i<6;i++)await Frame();
        Check(running>start && material.GetFloat("_IncidentTime")==paused,
            "Wind-tagged notice follows the incident timeline and stays still in pause");

        var station=field.parent;
        var atlas=material.GetTexture("_Atlas");
        Check(atlas && atlas.width==1024 && atlas.height==1024,"Fixture print and wear are packed into one mipmapped 1024 atlas");
        Shot("Station-receiving-details",station,new Vector3(6.34f,1.56f,8.22f),Vector3.forward);
        Shot("Station-shelf-details",station,new Vector3(7.46f,1.61f,-1.09f),Vector3.forward);

        var patientBefore=c.patient.position;
        c.PracticeEnvironment.SetFullSize(false);
        for(int i=0;i<4;i++)await Frame();
        Check(!view.gameObject.activeSelf && Vector3.Distance(c.patient.position,patientBefore)<.002f,
            "Compact passthrough hides fine dressing and retains the patient anchor");
    }
    catch(System.Exception error){checks.Add("FAIL "+error);}
    finally
    {
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetFullSize(full);
        cam.targetTexture=null;
        RenderTexture.active=previous;
        UnityEngine.Object.Destroy(rt);
        UnityEngine.Object.Destroy(photo);
        UnityEngine.Object.Destroy(cam.gameObject);
        System.IO.File.WriteAllLines(System.IO.Path.Combine(output,"Station-dressing-view.txt"),checks);
    }
}
CheckDressing();
return "Station dressing appearance QA started";
