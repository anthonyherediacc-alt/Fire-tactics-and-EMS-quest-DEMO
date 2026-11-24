System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
 var rows=new System.Collections.Generic.List<string>();
 void Check(bool ok,string s)=>rows.Add((ok?"PASS ":"FAIL ")+s);
 async System.Threading.Tasks.Task Wait(int ms=250)=>await System.Threading.Tasks.Task.Delay(ms);
 var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>(); var p=c.patient;
 var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>(); var states=drivers.ToDictionary(x=>x,x=>x.enabled);
 var h=UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>().First(x=>x.name.Contains("Right"));
 var file=(UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"";
 Vector3[] Bake(SkinnedMeshRenderer r){var m=new Mesh();r.BakeMesh(m);var a=m.vertices.Select(x=>r.transform.TransformPoint(x)).ToArray();UnityEngine.Object.Destroy(m);return a;}
 try{
 if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.SetDeteriorationWindow(600);c.Case.Start();foreach(var d in drivers)d.enabled=false;await Wait(550);
 var rig=p.GetComponent<EMS.Training.EMSPatientRigMotion>();var renderers=rig.RigRoot.GetComponentsInChildren<SkinnedMeshRenderer>();
 var hip=c.wound.parent;var exposed=renderers.First(r=>r.name=="Exposed femoral fragment");var film=renderers.First(r=>r.name=="Thigh pool");
 Check(hip.name=="upperleg01.L"&&c.wound.Find("Dressing seat"),"Wound and dressing seat belong to the injured left thigh");
 var floor=p.Find("Floor blood deposit");var floorStart=floor.position;var anchor=p.position;
 var head=renderers.First(r=>r.name=="AvatarHead");var chest=renderers.First(r=>r.name=="outfit_top");var headBone=rig.RigRoot.GetComponentsInChildren<Transform>().First(t=>t.name=="head");
 int blink=head.sharedMesh.GetBlendShapeIndex("eyeBlinkLeft"),breath=chest.sharedMesh.GetBlendShapeIndex("EMS_Breath");
 foreach(EMS.Training.DemoPatientState stage in System.Enum.GetValues(typeof(EMS.Training.DemoPatientState))){rig.Sample(0,stage);var rotation=headBone.rotation;rig.Sample(2.78f,stage);
   Check(Quaternion.Angle(rotation,headBone.rotation)>.3f&&blink>=0&&head.GetBlendShapeWeight(blink)>80,"Head turn and eyelid closure sampled in "+stage);}
 float min=101,max=-1;for(int i=0;i<19;i++){await Wait(100);if(breath>=0){float v=chest.GetBlendShapeWeight(breath);min=Mathf.Min(min,v);max=Mathf.Max(max,v);}}
 Check(max-min>20,"Shirt breathing changes during live playback ("+min.ToString("F1")+" to "+max.ToString("F1")+"%)");
 var handling=p.GetComponent<EMS.Training.EMSPatientHandling>();var ankle=handling.Handles.First(g=>g.name.Contains("foot.L"));
 Check(handling.LimbCount==4,"Both wrists and both ankles have native grip handles");
 var checks=renderers.Where(r=>r==film||r==exposed||r.name.Contains("Trauma")||r.name.Contains("Liquid")).ToArray();
 var before=checks.ToDictionary(r=>r,r=>Bake(r).Select(v=>hip.InverseTransformPoint(v)).ToArray());
 var original=c.wound.position;var startWound=hip.InverseTransformPoint(original);
 var jeans=renderers.First(r=>r.name=="outfit_bottom");var denimBefore=Bake(jeans);
 var nearby=Enumerable.Range(0,denimBefore.Length).OrderBy(i=>(denimBefore[i]-original).sqrMagnitude).Take(50).ToArray();
 var denimLocal=nearby.Select(i=>hip.InverseTransformPoint(denimBefore[i])).ToArray();
 h.transform.position=ankle.transform.position;await Wait();h.StartManualInteraction((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)ankle);await Wait(180);h.transform.position+=p.up*.34f+p.right*.10f;await Wait(600);
 Check(Vector3.Distance(original,c.wound.position)>.06f,"Ankle grab moves the wound "+(100*Vector3.Distance(original,c.wound.position)).ToString("F1")+" cm");
 foreach(var r in checks){float drift=Bake(r).Select(v=>hip.InverseTransformPoint(v)).Zip(before[r],(a,b)=>Vector3.Distance(a,b)).Max();Check(drift<.003f,r.name+" max drift relative to thigh "+(drift*1000).ToString("F2")+" mm");}
 var denimAfter=Bake(jeans);float fabricDrift=nearby.Select((index,i)=>Vector3.Distance(hip.InverseTransformPoint(denimAfter[index]),denimLocal[i])).Max();
 Check(fabricDrift<.010f,"Adjacent torn denim max relative motion across 50 nearest vertices "+(fabricDrift*1000).ToString("F2")+" mm");
 Check(Vector3.Distance(startWound,hip.InverseTransformPoint(c.wound.position))<.001f,"Wound assessment target stays registered to thigh during grab");
 if(h.hasSelection)h.EndManualInteraction();await Wait(450);
 Check(Vector3.Distance(floorStart,floor.position)<.001f&&Vector3.Distance(p.position,anchor)<.001f,"Spilled floor blood and patient anchor stay fixed through release");
 Check(c.QuestTools.Physical.Tools.Count>=8&&c.QuestTools.Physical.Targets.Count>=7,"Physical tool tray and seven bilateral/chest assessment sites are present");
 }catch(System.Exception e){rows.Add("FAIL "+e);}finally{if(h.hasSelection)h.EndManualInteraction();foreach(var kv in states)if(kv.Key)kv.Key.enabled=kv.Value;c.Case.Pause();}
 System.IO.File.WriteAllLines(file+"fracture-test.txt",rows);}
Verify();return "Checking replacement patient and displaced fracture in Play Mode";

