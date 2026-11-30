async void Run()
{
    var result=new System.Collections.Generic.List<string>();
    string destination=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/Station-walking-test.txt"));
    var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
    var head=c.viewCamera.transform;var walking=c.QuestControls.Walking;
    var xr=head.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
    bool initiallyFull=c.PracticeEnvironment.WarehouseEnabled;
    async System.Threading.Tasks.Task Frame(){await UnityEngine.Awaitable.NextFrameAsync();await UnityEngine.Awaitable.EndOfFrameAsync();}
    void Check(bool correct,string label){result.Add((correct?"PASS ":"FAIL ")+label);if(!correct)throw new System.Exception(label);}
    Vector3 Flat(Vector3 p)=>Vector3.ProjectOnPlane(p,Vector3.up);
    try
    {
        if(!c.Calibrated){c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);await c.Placement.ConfirmAsync();}
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetWarehouse(true);
        await Frame();
        c.StartDock3(EMS.Training.Dock3Mode.Combined);
        for(int i=0;i<9;i++)await Frame();
        Check(c.Case.Running && c.Approach.Visible && c.Approach.Immersive,"Full-size mission enters from the briefing");
        Check(c.QuestControls.Rays.All(ray=>ray.transform.parent==walking.TrackingSpace) && head.parent==walking.TrackingSpace,"Both tracked controllers and the rendered eye use the same locomotion space");
        var pos=head.position;var yaw=head.rotation;
        var patient=c.patient.position;var anchor=xr.TrackablesParent.position;var anchorR=xr.TrackablesParent.rotation;
        walking.Step(Vector2.zero,0,.01f);walking.Step(new Vector2(.11f,.09f),.1f,.02f);
        Check(Vector3.Distance(head.position,pos)<.0001f && Quaternion.Angle(head.rotation,yaw)<.02f,"Stick dead zone prevents drift");
        for(int i=0;i<36;i++)walking.Step(Vector2.up,0,1f/72);
        Check(Mathf.Abs((head.position-pos).magnitude-.675f)<.015f && Mathf.Abs(head.position.y-pos.y)<.0001f,"Half a second of forward input moves 0.675 metres on the floor");
        await Frame();
        Check(xr.Camera!=c.viewCamera && !xr.Camera.enabled && Vector3.Distance(xr.TrackablesParent.position,anchor)<.001f && Quaternion.Angle(xr.TrackablesParent.rotation,anchorR)<.05f && Vector3.Distance(c.patient.position,patient)<.001f,"XR before-render keeps the physical anchor origin and patient stationary while walking");
        pos=head.position;yaw=head.rotation;
        walking.Step(Vector2.zero,1,.01f);walking.Step(Vector2.zero,1,.01f);
        Check(Mathf.Abs(Quaternion.Angle(yaw,head.rotation)-30)<.04f && Vector3.Distance(pos,head.position)<.001f,"Held right stick turns once by 30 degrees around the eye");
        walking.Step(Vector2.zero,0,.01f);walking.Step(Vector2.zero,-1,.01f);
        Check(Quaternion.Angle(yaw,head.rotation)<.04f,"Centering and reversing the turn stick cancels the first turn");
        c.Case.Pause();pos=head.position;
        walking.Step(new Vector2(0,1),1,.04f);Check(Vector3.Distance(pos,head.position)<.001f,"Pausing inhibits artificial movement");
        c.Case.Start();walking.Step(Vector2.up,1,.04f);
        Check(Vector3.Distance(pos,head.position)<.001f,"A stick held through pause must be released");
        walking.Step(Vector2.zero,0,.01f);

        var data=Resources.Load<TextAsset>("Dock3StationWalkMap").bytes;
        int w=System.BitConverter.ToUInt16(data,4),h=System.BitConverter.ToUInt16(data,6);
        float x0=System.BitConverter.ToSingle(data,8),z0=System.BitConverter.ToSingle(data,12),cell=System.BitConverter.ToSingle(data,16);
        int Index(Vector3 p)=>Mathf.RoundToInt((p.z-z0)/cell)*w+Mathf.RoundToInt((p.x-x0)/cell);
        Vector3 Point(int i)=>new Vector3(x0+(i%w)*cell,0,z0+(i/w)*cell);
        var station=GameObject.Find("Station 3 gas station").transform;
        int start=Index(station.InverseTransformPoint(head.position)),rightEdge=-1;
        for(int i=w+1;i<w*h-w;i++)
            if(i%w!=w-1 && data[20+i]==data[20+start] && data[20+i+1]==255 && Point(i).magnitude<8){rightEdge=i;break;}
        Check(rightEdge>=0,"Gas station collision map contains nearby obstacle surfaces");
        Vector3 wall=station.TransformPoint(Point(rightEdge)),step=station.right*.075f;
        Check(c.Approach.WalkDelta(wall,step).sqrMagnitude<.00001f,"Thumbstick stops at the imported station geometry");

        // Drive only virtual stick samples along a four-connected walkable path. Every stage must
        // advance from arriving on foot, including both sides of the source model’s closed storefront.
        for(int leg=0;leg<3;leg++)
        {
            int begin=Index(station.InverseTransformPoint(head.position));
            int end=Index(station.InverseTransformPoint(c.Approach.CurrentLandmark.position));
            var prev=new int[w*h];System.Array.Fill(prev,-1);
            var queue=new System.Collections.Generic.Queue<int>();queue.Enqueue(begin);prev[begin]=begin;
            while(queue.Count!=0 && prev[end]<0)
            {
                int at=queue.Dequeue();
                foreach(var next in new[]{at-w,at+w,at-1,at+1})
                    if(next>=0&&next<w*h&&Mathf.Abs(at%w-next%w)<=1&&prev[next]<0&&data[20+next]==data[20+begin])
                    {prev[next]=at;queue.Enqueue(next);}
            }
            Check(prev[end]>=0,"Reachable walking destination for stage "+(leg+1));
            var path=new System.Collections.Generic.Stack<int>();
            for(int j=end;j!=begin;j=prev[j])path.Push(j);
            while(path.Count>0)
            {
                var goal=station.TransformPoint(Point(path.Pop()));
                for(int n=0;n<4;n++)
                {
                    var d=Flat(goal-head.position);if(d.magnitude<.002f)break;
                    var f=Flat(head.forward).normalized;var r=Vector3.Cross(Vector3.up,f);var dir=d.normalized;
                    walking.Step(new Vector2(Vector3.Dot(dir,r),Vector3.Dot(dir,f)),0,Mathf.Min(.048f,d.magnitude/1.35f));
                }
            }
            await Frame();await Frame();
            Check(c.Case.Dock3.RouteStop==leg+1 && Quaternion.Angle(yaw,head.rotation)<.05f,"Stick arrival advances stage "+(leg+1)+" while preserving heading");
        }
        patient=c.patient.position;
        walking.Step(Vector2.zero,0,.02f);walking.Step(Vector2.zero,1,.02f);await Frame();
        Check(c.Case.Dock3.AtIncident && Vector3.Distance(patient,c.patient.position)<.001f && Vector3.Distance(xr.TrackablesParent.position,anchor)<.001f,"Stationary player can turn at the bedside without moving the patient");
        c.PracticeEnvironment.SetWarehouse(false);await Frame();
        pos=head.position;yaw=head.rotation;walking.Step(Vector2.up,1,.03f);
        Check(xr.Camera==c.viewCamera && walking.TrackingSpace.localPosition.sqrMagnitude<.000001f && Quaternion.Angle(walking.TrackingSpace.localRotation,Quaternion.identity)<.02f && Vector3.Distance(head.position,pos)<.001f,"Passthrough restores real tracking and ignores both sticks");
    }
    catch(System.Exception ex){result.Add("FAIL "+ex);}
    finally
    {
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetWarehouse(initiallyFull);
        System.IO.File.WriteAllLines(destination+".new",result);
        if(System.IO.File.Exists(destination))System.IO.File.Replace(destination+".new",destination,null);
        else System.IO.File.Move(destination+".new",destination);
    }
}
Run();return "Station walking QA started";
