System.IO.Directory.CreateDirectory(UnityEngine.Application.dataPath+"/../Temp/EMSVerification");
async void Verify(){
var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();var q=c.QuestTools;var crew=q.Partner;var voice=q.CrewVoice;
var rows=new System.Collections.Generic.List<string>();void Check(bool b,string s)=>rows.Add((b?"PASS ":"FAIL ")+s);
var activeOrder=EMS.Training.EMSOrder.None;
async System.Threading.Tasks.Task Wait(int ms)=>await System.Threading.Tasks.Task.Delay(ms);
async System.Threading.Tasks.Task Until(System.Func<bool> predicate,int ms){var end=Time.realtimeSinceStartup+ms*.001f;while(!predicate()&&Time.realtimeSinceStartup<end)await Wait(120);}
UnityEngine.UI.Button Button(string name)=>q.Palette.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b=>b.name==name);
try{
 if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
 c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await Wait(350);Check(crew.Character&&crew.Character.gameObject.activeInHierarchy,"Rigged responder present beside the placed patient");
 var wound=c.wound.position;var patientRoot=c.patient.position;
 Check(!crew.Request(EMS.Training.EMSOrder.Pulse,"preplay"),"Crew waits for Play");
 c.SetDeteriorationWindow(600);c.Case.Start();await Wait(500);Check(crew.Order==activeOrder&&crew.Reports==0,"Crew leaves assessment and treatment decisions with the trainee");
 Button("Team").onClick.Invoke();voice.Preview("Partner, could you please check his pulse?");
 Check(voice.Candidate==EMS.Training.EMSOrder.Pulse&&crew.Order==activeOrder,"Natural order preview waits for trainee confirmation");
 voice.Preview("Do not check his pulse");Check(voice.Candidate==activeOrder,"Negated speech cannot dispatch an assignment");
 voice.Preview("check his pulse and bring gauze");Check(voice.Candidate==activeOrder,"Compound or ambiguous speech cannot dispatch tasks");
 Button("Check the pulse").onClick.Invoke();Check(crew.Order==EMS.Training.EMSOrder.Pulse,"Team menu sends a specific order");
 Check(!crew.Request(EMS.Training.EMSOrder.Gauze,"test"),"Busy partner keeps original assignment");
 await Until(()=>crew.Reports>0,18000);
 Check(crew.Reports==1&&crew.LastReport.StartsWith("Pulse "),"Partner reports measured scenario pulse after reaching the wrist; "+crew.LastReport);
 voice.Preview("Count his breaths");await Wait(120);Button("Confirm order").onClick.Invoke();
 Check(crew.Order==EMS.Training.EMSOrder.Breathing,"Confirmed interpreted order starts respiration observation");
 c.Case.Pause();await Wait(450);Check(crew.Reports==1&&crew.Order==EMS.Training.EMSOrder.Breathing,"Pause keeps the assignment and freezes its observation clock");
 c.Case.Start();await Until(()=>crew.Reports>=2,15000);Check(crew.LastReport.StartsWith("Respirations "),"Partner reports the current respiration finding");
 var pad=q.Physical.Tools.First(t=>t.Kind==EMS.Training.EMSProp.Dressing);var start=pad.transform.position;
 Button("Bring gauze").onClick.Invoke();await Until(()=>pad.PartnerCarrying&&(pad.transform.position-start).magnitude>.16f,5000);
 Check(pad.PartnerCarrying&&!pad.Attached&&!pad.Completed,"Crew presents the existing graspable gauze without treating the patient");
 Button("Cancel assignment").onClick.Invoke();Check(!pad.PartnerCarrying&&crew.Order==activeOrder,"Cancellation releases equipment and clears the assignment");
 var encounterLog=c.Case.Log.Where(e=>e.encounterNumber==c.Case.EncounterNumber).ToList();
 Check(encounterLog.Count(e=>e.kind=="crew-order")==3&&encounterLog.Count(e=>e.kind=="crew-report")==2,"Debrief records each order and completed report for this encounter");
 Check((c.patient.position-patientRoot).magnitude<.0005f,"Delegation leaves the patient placement anchor intact");
 Button("Back").onClick.Invoke();c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);await Wait(200);
 Check(crew.Reports==0&&crew.Order==activeOrder&&crew.LastReport.Length==0,"New encounter clears the crew assignment and reports");
}catch(Exception e){rows.Add("FAIL "+e);}finally{c.Case.Pause();}
System.IO.File.WriteAllLines((UnityEngine.Application.dataPath+"/../Temp/EMSVerification/")+"partner-test.txt",rows);}
Verify();return "Checking trainee-led crew orders, assessment contact, reports, speech preview and handoff";
