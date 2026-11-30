var results=new System.Collections.Generic.List<string>();
void Check(bool ok,string label){results.Add((ok?"PASS ":"FAIL ")+label);}
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var probe=new GameObject("Stream kinematics check");probe.SetActive(false);
var field=probe.AddComponent<EMS.Training.Dock3FireField>();
var dockType=field.GetType();
dockType.GetField("dock",flags).SetValue(field,probe.transform);
var testStream=dockType.GetMethod("TraceStream",flags);
var points=(Vector3[])dockType.GetField("streamPoints",flags).GetValue(field);
(int zone,int count,float time) Trace(Ray ray,float duration,int active)
{
    object[] args={ray,duration,active,0,0f};
    int zone=(int)testStream.Invoke(field,args);
    return(zone,(int)args[3],(float)args[4]);
}
var scene=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
var p=scene.patient;
var motion=p.GetComponentInChildren<EMS.Training.EMSPatientRigMotion>(true);
var joints=motion.RigRoot.GetComponentsInChildren<Transform>(true);
var saved=joints.Select(t=>t.localRotation).ToArray();
var lids=motion.RigRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name=="AvatarHead"||r.name=="AvatarEyelashes").ToArray();
var morphs=lids.Select(r=>Enumerable.Range(0,r.sharedMesh.blendShapeCount).Select(i=>r.GetBlendShapeWeight(i)).ToArray()).ToArray();
try{
  var ray=new Ray(new Vector3(0,1.47f,0),Vector3.forward);
  var free=Trace(ray,.375f,0);
  var expected=ray.GetPoint(.081f+12f*.375f)+.5f*Physics.gravity*.375f*.375f;
  Check(free.zone<0&&free.count==17&&Vector3.Distance(expected,points[free.count-1])<.00001f,"Free stream follows measured scene gravity and reaches its computed endpoint");
  var low=Trace(new Ray(new Vector3(0,.3f,0),Vector3.forward),.375f,0);
  Check(low.zone<0&&low.count>1&&Mathf.Abs(points[low.count-1].y)<.00001f,"Off-target stream terminates on the station floor");
  Check(Trace(ray,.04f,7).zone<0,"Water cannot arrive instantly when the nozzle opens");
  var struck=Trace(ray,.375f,7);
  var volume=new Bounds(new Vector3(.02f,.78f,2.16f),new Vector3(.68f,1.13f,.69f));
  var end=points[struck.count-1];
  Check(struck.zone==1&&struck.time>0&&struck.time<.375f&&Vector3.Distance(volume.ClosestPoint(end),end)<.001f,"Gravity lowers the visible stream into zone two where a straight ray would overshoot");
  Check(!volume.IntersectRay(ray),"Straight-line water targeting would miss this same shot");
  var baseEnd=end;
  probe.transform.SetPositionAndRotation(new Vector3(4,.35f,-3),Quaternion.Euler(0,57,0));
  var rotated=Trace(new Ray(probe.transform.TransformPoint(ray.origin),probe.transform.TransformDirection(ray.direction)),.375f,7);
  Check(rotated.zone==1&&Vector3.Distance(points[rotated.count-1],probe.transform.TransformPoint(baseEnd))<.001f,"Water contact rotates and translates with the station");
  probe.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
  var record=dockType.GetMethod("RecordNozzle",flags);
  if(record==null)throw new System.MissingMethodException("Play Mode loaded a Dock3FireField assembly from before the nozzle-history change. Refresh project scripts and re-enter Play Mode.");
  for(int n=0;n<40;n++)record.Invoke(field,new object[]{ray,.01f,n==0});
  var swept=new Ray(ray.origin,Vector3.right);
  record.Invoke(field,new object[]{swept,.01f,false});
  var tail=Trace(swept,.375f,0);
  Check(points[0].x>.075f&&Mathf.Abs(points[tail.count-1].x)<.001f&&points[tail.count-1].z>4.4f,"When the player sweeps the nozzle, water already in flight keeps its launch direction");
  record.Invoke(field,new object[]{swept,.01f,true});
  var restart=Trace(swept,.01f,0);
  Check(points[restart.count-1].z<.001f&&points[restart.count-1].x<.21f,"Closing and reopening the nozzle clears old stream directions");
  var actor=new EMS.Training.EMSProceduralDistress(p,motion.RigRoot);
  if(!actor.Ready)throw new System.InvalidOperationException("The active patient rig is missing the fracture rig or head/forearm chain required for these checks.");
  var ankle=joints.First(t=>t.name=="foot.L");var head=joints.First(t=>t.name=="head");var elbow=joints.First(t=>t.name=="lowerarm01.R");
  var anchor=ankle.position;var head0=head.rotation;var elbow0=elbow.rotation;
  float ReadDrive(string name){
    var member=actor.GetType().GetField(name,flags)??throw new System.MissingFieldException("Refresh the active EMSProceduralDistress assembly to access "+name);
    var state=member.GetValue(actor);
    return (float)state.GetType().GetField("Position").GetValue(state);
  }
  void Drive(int hz){actor.Reset();actor.Apply(0,0,0,false);for(int n=1;n<=hz/3;n++)actor.Apply((float)n/hz,1,1,false);}
  Drive(36);var head36=head.rotation;var elbow36=elbow.rotation;
  Drive(72);Drive(120);
  Check(Quaternion.Angle(head36,head.rotation)<.15f&&Quaternion.Angle(elbow36,elbow.rotation)<.15f,"Head and forearm reach matching poses at 36 and 120 Hz after the same sustained stimulus");
  Check(Quaternion.Angle(head0,head.rotation)>7&&Quaternion.Angle(elbow0,elbow.rotation)>10,"Independent inertial motors visibly move the live patient head and free forearm");
  Check(Vector3.Distance(anchor,ankle.position)<.0001f,"Inertial head and arm responses preserve the injured foot anchor");
  actor.Reset();actor.Apply(0,0,0,false);actor.Apply(.06f,1,1,false);
  float headDrive=ReadDrive("headResponse"),armDrive=ReadDrive("elbowResponse");
  Check(headDrive>0&&armDrive>headDrive&&armDrive<1,"Forearm leads head during withdrawal based on segment inertia");
  actor.Apply(.06f,1,1,false);
  Check(Mathf.Abs(ReadDrive("headResponse")-headDrive)<.000001f,"Repeating a paused timestamp leaves joint response unchanged");
  actor.Apply(.08f,1,1,true);
  Check(ReadDrive("headResponse")==0&&ReadDrive("elbowResponse")==0,"Support constraints remove involuntary angular drive");
}
catch(System.Exception e){results.Add("FAIL "+e);}
finally{
  for(int i=0;i<joints.Length;i++)joints[i].localRotation=saved[i];
  for(int i=0;i<lids.Length;i++)for(int j=0;j<morphs[i].Length;j++)lids[i].SetBlendShapeWeight(j,morphs[i][j]);
  dockType.GetField("dock",flags).SetValue(field,null);UnityEngine.Object.Destroy(probe);
}
System.IO.File.WriteAllLines(System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/Physics-checks.txt")),results);
return string.Join("\n",results);
