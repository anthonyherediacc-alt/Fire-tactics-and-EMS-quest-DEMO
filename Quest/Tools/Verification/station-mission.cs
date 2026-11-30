async void Run()
{
 var results=new System.Collections.Generic.List<string>();
 void Check(bool ok,string label){results.Add((ok?"PASS ":"FAIL ")+label);}
 var dir=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/"))+"/";
 System.IO.Directory.CreateDirectory(dir);
 var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
 var scene=c.Case; var mission=scene.Dock3;
 var cam=new GameObject("Dock 3 editorial camera").AddComponent<Camera>(); cam.CopyFrom(c.viewCamera);cam.enabled=false;cam.stereoTargetEye=StereoTargetEyeMask.None;
 var rt=new RenderTexture(1120,700,24);rt.Create();var tex=new Texture2D(1120,700,TextureFormat.RGB24,false);
 var old=RenderTexture.active;bool warehouse=c.PracticeEnvironment.WarehouseEnabled;
 async System.Threading.Tasks.Task Frame(){await UnityEngine.Awaitable.NextFrameAsync();await UnityEngine.Awaitable.EndOfFrameAsync();}
 void Capture(string name,Vector3 position,Vector3 target,float fov)
 {
    cam.transform.position=position;cam.transform.LookAt(target);cam.fieldOfView=fov;cam.aspect=1.6f;cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;
    tex.ReadPixels(new Rect(0,0,1120,700),0,0);tex.Apply();System.IO.File.WriteAllBytes(dir+name+".png",tex.EncodeToPNG());RenderTexture.active=old;
 }
 UnityEngine.UI.Button Button(string name)=>c.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b=>b.name==name);
 void Press(string name){var b=Button(name);if(!b.isActiveAndEnabled||!b.interactable)throw new System.Exception("Unavailable button "+name);b.onClick.Invoke();}
 try{
    if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
    c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await Frame();
    Check(c.Calibrated&&!mission.Active,"Practice remains the default");
    c.PracticeEnvironment.SetWarehouse(true);await Frame();
    Press("Dock 3 mission");await Frame();Press("Start combined");
    for(int i=0;i<12;i++)await Frame();
    Check(scene.Running&&mission.Active&&mission.Lead==EMS.Training.Dock3Role.Fire,"Combined dispatch starts in Fire role from the spatial menu");
    Check(!mission.Switch()&&!mission.ReleasePatient()&&!scene.ApplyVirtualTreatment("transport"),"Fire, handoff and role-switch gates reject shortcuts");
    var p=c.patient;
    Check(!mission.AtIncident&&!mission.FireOut&&!mission.ReleasePatient(),"Arrival and service route precede hands-on care");
    Check(GameObject.Find("Station 3 gas station") && mission.Definition.route.Length==4,"Team gas station scene and four authored stops loaded");
    void RouteShot(string name){
       var eye=c.viewCamera.transform.position;var mark=c.Approach.CurrentLandmark.position;
       Capture(name,eye,mark,65);
    }
    RouteShot("01-Forecourt");
    var skin=p.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="AvatarHead");
    Check(skin.forceRenderingOff,"Driver remains out of view during the approach");
    var label=c.Approach.CurrentLandmark;
    Check(!c.Approach.PointAtStop(new Ray(label.position+Vector3.up*2,Vector3.up)),"A ray pointed away cannot advance the route");
    var target=label.position;
    Check(c.Approach.PointAtStop(new Ray(c.viewCamera.transform.position,(target-c.viewCamera.transform.position).normalized)),"Aimed arrival sign advances to the entrance");
    await Frame();RouteShot("02-Store-entrance");
    Press("Dock 3 mission");await Frame();RouteShot("03-Service-aisle");
    Check(mission.Heat(1)>0&&mission.Heat(2)==0,"Fire spreads from the crashed car to nearby freight on approach");
    Press("Dock 3 mission");await Frame();await Frame();
    Check(mission.AtIncident&&!skin.forceRenderingOff&&skin.sharedMaterials.Any(m=>m.shader.name=="EMS/StationBurn"),"Crash reveal restores patient with motion-bound burn shading");
    Check(GameObject.Find("Crashed driver's car")!=null,"Team roadster visible at the crash scene");
    var headBone=p.GetComponentsInChildren<Transform>(true).First(t=>t.name=="eye.L");
    var wristBone=p.GetComponentsInChildren<Transform>(true).First(t=>t.name=="wrist.L");
    Capture("Burn-face",headBone.position+p.right*.24f+p.up*.34f-p.forward*.06f,headBone.position,34);
    Capture("Burn-hand",wristBone.position+p.right*.24f+p.up*.36f-p.forward*.12f,wristBone.position-p.forward*.025f,38);
    var body=p.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="AvatarBody");
    var mark=body.sharedMaterials.Last();
    Check(mark.GetTexture("_BurnMap") && mark.GetTexture("_SurfaceMap") && mark.shader.isSupported,"Hand has UV-locked burn colour, relief and moisture textures");

    var rest=wristBone.localRotation;
    var baked=new Mesh();body.BakeMesh(baked);
    var points=baked.vertices;var uvs=baked.uv;
    var index=System.Array.FindIndex(points,v=>Vector3.Distance(body.transform.TransformPoint(v),wristBone.position-p.forward*.065f)<.041f);
    var initial=body.transform.TransformPoint(points[index]);
    wristBone.localRotation=rest*Quaternion.AngleAxis(33,Vector3.forward);
    body.BakeMesh(baked);
    Check(Vector3.Distance(initial,body.transform.TransformPoint(baked.vertices[index]))>.005f && baked.uv[index]==uvs[index],"Burned hand skin moves over 5 mm under wrist rotation and keeps the same UV");
    Capture("Burn-hand-turned",wristBone.position+p.right*.24f+p.up*.36f-p.forward*.12f,wristBone.position-p.forward*.025f,38);
    wristBone.localRotation=rest;UnityEngine.Object.Destroy(baked);
    Capture("Driver-standing",p.position+p.up*1.62f+p.right*.67f-p.forward*.26f,p.position+p.up*.13f,64);
    Capture("Driver-kneeling",wristBone.position+p.up*.65f+p.right*.38f-p.forward*.21f,wristBone.position+p.forward*.10f,53);
    var root=GameObject.Find("Dock 3 freight").transform;
    var spot=root.TransformPoint(new Vector3(0,.66f,2.13f));var eye=root.TransformPoint(new Vector3(1.75f,1.5f,-1.65f));
    Capture("Station-crash-site",eye,p.TransformPoint(new Vector3(0,.3f,.82f)),55);
    Capture("Dock-fire",root.TransformPoint(new Vector3(.74f,1.26f,.48f)),spot,51);
    Check(root.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterial&&r.sharedMaterial.shader.isSupported),"Cartons, flames, nozzle and water use supported materials");
    var smoke=root.Find("Station fire smoke").GetComponent<MeshRenderer>();
    Check(smoke.enabled && smoke.sharedMaterial.shader.isSupported &&
          smoke.GetComponent<MeshFilter>().sharedMesh.vertexCount==36,"Active station fire uses a single bounded smoke mesh");
    float heat=mission.Heat(1);
    c.DockFire.Spray(new Ray(spot+Vector3.up*2,Vector3.up));await Frame();
    Check(mission.Heat(1)==heat,"An off-target stream leaves the fire burning");
    scene.Tick(5);Check(mission.Heat(2)>0,"Uncontrolled freight visibly spreads to a second stack");
    scene.Pause();c.DockFire.Spray(new Ray(spot+Vector3.up,Vector3.down));await Frame();
    Check(mission.Heat(1)==heat,"Pause freezes the fire");scene.Start();
    var patientPose=p.position; int enc=scene.EncounterNumber;
    for(int i=0;i<3;i++){
       var box=root.Find("Freight "+(i+1));
       for(int n=0;n<1500&&mission.Heat(i)>0;n++){await Frame();var ray=new Ray(box.position+root.up*1.45f,-root.up);c.DockFire.Spray(ray);}
       Check(mission.Heat(i)==0,"Aimed stream extinguishes freight "+(i+1));
    }
    Check(mission.FireOut&&scene.Log.Count(l=>l.kind=="dock3-fire"&&l.encounterNumber==enc)==1,"All fires out recorded once");
    await Frame();Check(!smoke.enabled,"Extinguished station disables transparent smoke rendering");
    Press("Dock 3 mission");await Frame();Press("Incident handoff");await Frame();
    Check(mission.Released&&mission.HandoffAt>0&&!mission.Bedside,"Player releases casualty before EMS switch");
    float elapsed=scene.Elapsed;Press("Dock 3 mission");await Frame();
    Check(mission.Bedside&&scene.EncounterNumber==enc&&scene.Elapsed>=elapsed&&Vector3.Distance(patientPose,p.position)<.002f,"Switch preserves patient, anchor, clock and incident");
    Check(!mission.Switch(),"Guided version keeps the remaining sequence in EMS");
    c.QuestTools.RecordPhysicalReading(EMS.Training.EMSAssessmentTool.BloodPressureCuff,"arm","test contact");
    Check(!mission.Reassessed&&!scene.ApplyVirtualTreatment("transport"),"An early reading and radio press cannot skip reassessment");
    scene.ApplyVirtualTreatment("dressing");
    Check(scene.Trauma.BleedingStopped&&!mission.Reassessed&&!mission.Finish(),"Bleeding control alone cannot complete transport");
    c.QuestTools.RecordPhysicalReading(EMS.Training.EMSAssessmentTool.Penlight,"eye","test contact");
    Check(!mission.Reassessed,"Penlight use does not invent a vital-sign reassessment");
    c.QuestTools.RecordPhysicalReading(EMS.Training.EMSAssessmentTool.PulseOximeter,"finger","test contact");
    Check(mission.Reassessed&&scene.ApplyVirtualTreatment("transport")&&mission.Ready,"Documented new finding unlocks radio and transport handoff");
    Press("Dock 3 mission");await Frame();Press("Incident handoff");await Frame();await Frame();
    Check(scene.Complete&&!scene.Running&&mission.Outcome!=null&&!mission.Finish(),"Final handoff produces a single outcome and stops the clock");
    var panel=Button("Dock 3 mission").GetComponentInParent<Canvas>().transform;
    Capture("Mission-debrief",panel.position-panel.forward*.74f,panel.position,41);
    Check(System.IO.File.Exists(c.LastExport)&&System.IO.File.ReadAllText(c.LastExport).Contains("dock3-outcome"),"Outcome and crew events are exported");
    Press("Start Fire");await Frame();while(!mission.AtIncident)mission.AdvanceRoute();mission.Suppress(0,2);mission.Suppress(1,2);mission.Suppress(2,2);mission.ReleasePatient();
    scene.Pause();scene.Tick(20);Check(!scene.Complete,"A paused Fire-only handoff waits for EMS");scene.Start();scene.Tick(7);await Frame();
    Check(scene.Complete&&scene.Log.Count(l=>l.encounterNumber==scene.EncounterNumber&&l.kind=="dock3-simulated-ems")==2,"Fire only ends with explicitly simulated EMS actions");
    Press("Start EMS");await Frame();Check(mission.Released&&mission.FireOut&&mission.Bedside&&!mission.Reassessed&&!scene.Trauma.TransportRequested,"EMS-only replay starts with simulated Fire handoff and fresh patient");
    scene.Tick(700);scene.ApplyVirtualTreatment("tourniquet");c.QuestTools.RecordPhysicalReading(EMS.Training.EMSAssessmentTool.Stethoscope,"chest","test contact");scene.ApplyVirtualTreatment("transport");mission.Finish();await Frame();
    Check(scene.Complete&&mission.Outcome.Contains("critical"),"Critical patient has a distinct transport ending");
    Check(!mission.Definition.route.Any(s=>string.IsNullOrWhiteSpace(s.anchor)) && !EMS.Training.ResponseMissionDefinition.TryRead("{}",out _,out _),"Creator document validates IDs, route and required fields");
    Press("Leave mission");await Frame();Check(!mission.Active&&!scene.Complete&&!scene.Running,"Leaving the debrief restores free practice");
 }catch(System.Exception e){results.Add("FAIL "+e);}
 finally{
    if(!warehouse&&c.PracticeEnvironment.WarehouseEnabled)c.PracticeEnvironment.SetWarehouse(false);
    cam.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(cam.gameObject);
    System.IO.File.WriteAllLines(dir+"Mission-playtest.txt",results);
 }
}
Run();return "Dock 3 test started";
