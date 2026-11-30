async void VerifyVictimHandoff()
{
    string output=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/"))+"/";
    var observations=new System.Collections.Generic.List<string>();
    void Check(bool condition,string finding){observations.Add((condition?"PASS ":"FAIL ")+finding);if(!condition)throw new System.InvalidOperationException(finding);}
    async System.Threading.Tasks.Task Next(){await UnityEngine.Awaitable.NextFrameAsync();await UnityEngine.Awaitable.EndOfFrameAsync();}
    async System.Threading.Tasks.Task Wait(System.Func<bool> done,float seconds)
    {
        float start=Time.realtimeSinceStartup;
        do{await Next();}while(!done() && Time.realtimeSinceStartup-start<seconds);
    }
    var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
    var grip=new GameObject("Handoff simulated grip").transform;
    var old=c.PracticeEnvironment.FullSizeSelected;
    var p=c.patient;
    try
    {
        if(!c.Calibrated)
        {
            c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);
            await c.Placement.ConfirmAsync();
        }
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetFullSize(true);
        await Next();
        c.StartDock3(EMS.Training.Dock3Mode.Combined);
        for(int i=0;i<10;i++)await Next();
        var m=c.Case.Dock3;
        var z=c.VictimHandoff;
        var source=p.position;
        var parent=p.parent;
        Check(z&&z.SceneLocked&&!z.CanTransfer&&!z.AssistTransfer(),"Transfer is unavailable during approach");
        while(!m.AtIncident){Check(m.AdvanceRoute(),"Approach can advance before handoff");await Next();}
        var crash=GameObject.Find("Dock 3 freight")?.transform;
        Check(crash,"Crash geometry placed at incident");
        var firePose=crash.position;
        var pool=p.Find("Floor blood deposit");
        var floor=pool?pool.position:Vector3.zero;
        Check(!m.ReleasePatient()&&!c.Case.ApplyVirtualTreatment("dressing"),"Fire cannot bypass suppression or access EMS tools");
        for(int i=0;i<3;i++)m.Suppress(i,10);
        await Wait(()=>GameObject.Find("Rescue carry grip 0")!=null,2);
        var handle=GameObject.Find("Rescue carry grip 0")?.transform;
        Check(z.CanTransfer&&m.FireOut&&handle,"Physical carry handles appear after the scene is cleared");
        Check(!m.ReleasePatient(),"Legacy button cannot bypass the triage transfer");
        var volume=GameObject.Find("Victim handoff zone").GetComponent<BoxCollider>();
        Check(volume&&volume.isTrigger&&volume.enabled,"Triage mat owns a real receiving trigger");

        grip.position=handle.position;
        var ray=new Ray(grip.position+Vector3.up*.4f,Vector3.down);
        Check(z.DriveHand(grip,true,true,ray,false,false),"Grip takes the supported carry handle");
        await Wait(()=>p.position.y>source.y+.035f,.7f);
        Check(p.position.y>source.y+.025f,"The sheet lifts the patient smoothly");
        Check(z.DriveHand(grip,false,false,ray,false,false),"Release away from the mat is consumed");
        await Wait(()=>Vector3.Distance(p.position,source)<.001f,.8f);
        Check(!m.Released&&Vector3.Distance(p.position,source)<.002f,"An early release returns safely to pickup");
        await Next();await Next();

        grip.position=handle.position;
        Check(z.DriveHand(grip,true,true,ray,false,false),"New grip works after a cancelled attempt");
        var correction=z.MatPatientPosition-source;
        grip.position+=correction;
        c.Case.Pause();
        var paused=p.position;
        for(int i=0;i<8;i++)await Next();
        Check(Vector3.Distance(p.position,paused)<.002f && !m.Released,"Pause freezes the held patient");
        c.Case.Start();
        await Wait(()=>Vector3.ProjectOnPlane(p.position-z.MatPatientPosition,Vector3.up).magnitude<.11f,2.4f);
        Check(Vector3.ProjectOnPlane(p.position-z.MatPatientPosition,Vector3.up).magnitude<.16f,"Simulated hand movement carries the patient into the target");
        Check(!m.Released,"Entering the trigger while held cannot release the patient");
        Check(z.DriveHand(grip,false,false,ray,false,false),"Release over the mat starts controlled lowering");
        Check(!m.Released,"Clinical access waits for the lowering to settle");
        await Wait(()=>m.Released,1.1f);
        Check(z.OnMat&&m.Released&&Vector3.Distance(p.position,z.MatPatientPosition)<.055f,"Settled victim confirms the mat handoff once");
        var handoffCamera=new GameObject("Handoff review camera").AddComponent<Camera>();
        handoffCamera.CopyFrom(c.viewCamera);handoffCamera.enabled=false;handoffCamera.fieldOfView=57;
        handoffCamera.stereoTargetEye=StereoTargetEyeMask.None;
        handoffCamera.transform.position=p.position+p.right*1.17f+p.up*1.23f-p.forward*.27f;
        handoffCamera.transform.LookAt(p.position+p.up*.12f);
        var previous=RenderTexture.active;
        var review=new RenderTexture(1120,700,24);
        var photo=new Texture2D(1120,700,TextureFormat.RGB24,false);
        try
        {
            handoffCamera.targetTexture=review;handoffCamera.Render();RenderTexture.active=review;
            photo.ReadPixels(new Rect(0,0,1120,700),0,0);photo.Apply();
            System.IO.File.WriteAllBytes(output+"Station-rescue-transfer.png",photo.EncodeToPNG());
        }
        finally
        {
            handoffCamera.targetTexture=null;RenderTexture.active=previous;
            UnityEngine.Object.Destroy(review);UnityEngine.Object.Destroy(photo);UnityEngine.Object.Destroy(handoffCamera.gameObject);
        }
        Check(p.parent==parent && Vector3.Distance(crash.position,firePose)<.002f && (!pool||Vector3.Distance(pool.position,floor)<.002f),
            "The anchor object, wreck and original floor blood remain fixed");
        Check(!m.Bedside&&m.Switch()&&m.Bedside,"Switching to EMS after receipt unlocks assessment");
        Check(c.Case.ApplyVirtualTreatment("dressing"),"EMS treatment normal entry point functions after transfer");

        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        await Next();
        Check(Vector3.Distance(p.position,source)<.002f,"Reset restores the calibrated initial patient pose");
        c.PracticeEnvironment.SetFullSize(false);
        c.StartDock3(EMS.Training.Dock3Mode.EMSOnly);
        await Next();
        c.Case.Tick(30f);
        await Wait(()=>c.Case.Dock3.Released,4f);
        Check(c.Case.Dock3.Released&&c.Case.Dock3.Bedside&&Vector3.Distance(source,p.position)<.002f,
            "Virtual Fire completes the timed stationary handoff in passthrough without shifting the physical anchor");
        Check(c.Case.Log.Count(x=>x.encounterNumber==c.Case.EncounterNumber&&x.kind=="dock3-handoff")==1,
            "Scripted handoff emits exactly one authoritative event");
    }
    catch(System.Exception ex){observations.Add("FAIL "+ex);}
    finally
    {
        UnityEngine.Object.Destroy(grip.gameObject);
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetFullSize(old);
        System.IO.Directory.CreateDirectory(output);
        System.IO.File.WriteAllLines(output+"Victim-handoff-checks.txt",observations);
    }
}
VerifyVictimHandoff();return "Victim transfer playtest started";

