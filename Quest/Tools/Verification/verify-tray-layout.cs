System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
 var log=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>log.Add((b?"PASS ":"FAIL ")+s);
 var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var station=c.QuestTools.Physical;var cameraPose=new UnityEngine.Pose(c.viewCamera.transform.position,c.viewCamera.transform.rotation);
 var drivers=UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>().ToDictionary(d=>d,d=>d.enabled);
 async System.Threading.Tasks.Task Wait(int ms=200)=>await System.Threading.Tasks.Task.Delay(ms);
 try{
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);c.Case.Start();await Wait(1600);var tray=station.Tray;
 var bounds=new System.Collections.Generic.Dictionary<EMS.Training.EMSProp,UnityEngine.Bounds>();
 foreach(var item in station.Tools){
  var vertices=new System.Collections.Generic.List<UnityEngine.Vector3>();var tether=item.GetComponent<EMS.Training.EMSStethoscopeTether>();
  foreach(var f in item.GetComponentsInChildren<UnityEngine.MeshFilter>()){
   if(!f.gameObject.activeInHierarchy||f.GetComponent<EMS.Training.EMSFlexibleTube>()||(tether&&f.transform.IsChildOf(tether.Earpiece)))continue;
   var r=f.GetComponent<UnityEngine.Renderer>();if(!r||!r.enabled)continue;
   vertices.AddRange(f.sharedMesh.vertices.Select(v=>tray.InverseTransformPoint(f.transform.TransformPoint(v))));
  }
  var b=new UnityEngine.Bounds(vertices[0],UnityEngine.Vector3.zero);foreach(var v in vertices)b.Encapsulate(v);bounds[item.Kind]=b;
  Check(b.min.x>-.55f&&b.max.x<.55f&&b.min.z>-.31f&&b.max.z<.30f,item.Kind+" complete model remains on the tray footprint: "+b.min+" .. "+b.max);
 }
 var overlaps=new System.Collections.Generic.List<string>();var entries=bounds.ToArray();
 for(int i=0;i<entries.Length;i++)for(int j=i+1;j<entries.Length;j++){
  var a=entries[i].Value;var b=entries[j].Value;
  if(UnityEngine.Mathf.Min(a.max.x,b.max.x)-UnityEngine.Mathf.Max(a.min.x,b.min.x)>.001f&&UnityEngine.Mathf.Min(a.max.z,b.max.z)-UnityEngine.Mathf.Max(a.min.z,b.min.z)>.001f)overlaps.Add(entries[i].Key+" / "+entries[j].Key);
 }
 Check(overlaps.Count==0&&bounds.Count==10,"All ten solid tool footprints are separate: "+string.Join(", ",overlaps));
 Check(bounds.Values.All(b=>b.min.y>.012f),"Resting straps, reservoir and solid models stay above the tray surface");
 var panel=c.QuestTools.Palette.transform;var corners=new UnityEngine.Vector3[4];((UnityEngine.RectTransform)panel).GetWorldCorners(corners);
 float panelBottom=corners.Min(p=>c.patient.InverseTransformPoint(p).y);var radio=station.Tools.First(x=>x.Kind==EMS.Training.EMSProp.Radio);
 float tallest=bounds.Values.Max(b=>b.max.y)+c.patient.InverseTransformPoint(tray.position).y;
 Check(panelBottom>tallest+.05f,"Palette clears tallest tool by "+(panelBottom-tallest).ToString("F3")+" m");
 Check(UnityEngine.Vector3.Dot(radio.transform.forward,-tray.forward)>.99f,"Radio controls face the learner side of the tray");
 var cuff=station.Tools.First(t=>t.Kind==EMS.Training.EMSProp.BloodPressureCuff);
 var hose=cuff.Cuff.Hose.GetComponent<UnityEngine.MeshFilter>();Check(hose.sharedMesh.vertices.All(v=>tray.InverseTransformPoint(hose.transform.TransformPoint(v)).y>.015f),"Loose cuff hose stays above the tray instead of disappearing through it");
 Check(UnityEngine.Vector3.Dot(cuff.Cuff.Monitor.forward,tray.up)>.99f&&UnityEngine.Vector3.Dot(cuff.Cuff.Monitor.up,tray.forward)>.99f,"Resting monitor screen faces upward with upright text from the learner side");
 foreach(var d in drivers.Keys)d.enabled=false;var p=panel.position;var q=panel.rotation;var patient=c.patient.position;
 c.viewCamera.transform.position+=new UnityEngine.Vector3(.35f,.15f,.3f);c.viewCamera.transform.Rotate(0,30,0);await Wait(400);
 Check(UnityEngine.Vector3.Distance(p,panel.position)<.0001f&&UnityEngine.Quaternion.Angle(q,panel.rotation)<.001f,"Moving the view does not move or rotate the anchored palette");
 Check(UnityEngine.Vector3.Distance(patient,c.patient.position)<.0001f,"Layout preserves patient anchor");
 }catch(System.Exception e){log.Add("FAIL "+e);}
 finally{c.viewCamera.transform.SetPositionAndRotation(cameraPose.position,cameraPose.rotation);foreach(var d in drivers)if(d.Key)d.Key.enabled=d.Value;c.Case.Pause();}
 System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"tray-layout-test.txt",log);
}
Verify();return "Checking full equipment footprints, screen orientation and anchored panel clearance";


