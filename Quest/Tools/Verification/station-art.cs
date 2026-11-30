async void ReviewStationArt()
{
    const string output=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/"))+"/";
    var notes=new System.Collections.Generic.List<string>();
    void Check(bool pass,string issue){notes.Add((pass?"PASS ":"FAIL ")+issue);}
    async System.Threading.Tasks.Task Frame(){await UnityEngine.Awaitable.NextFrameAsync();await UnityEngine.Awaitable.EndOfFrameAsync();}
    var c=UnityEngine.Object.FindFirstObjectByType<EMS.Training.EMSTrainingController>();
    bool immersive=c.PracticeEnvironment.WarehouseEnabled;
    try
    {
        if(!c.Calibrated)
        {
            c.Placement.SetRegisteredPreview(new Pose(Vector3.zero,Quaternion.identity),1);
            await c.Placement.ConfirmAsync();
        }
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetWarehouse(true);
        await Frame();
        c.StartDock3(EMS.Training.Dock3Mode.Combined);
        for(int i=0;i<12;i++) await Frame();
        var art=UnityEngine.Object.FindFirstObjectByType<EMS.Training.StationArtDirection>();
        Check(art,"Station art exists through the normal mission path");
        if(!art)throw new System.InvalidOperationException("The main venue has no station art");
        var activeRenderers=art.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
        var materials=activeRenderers.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().ToArray();
        var styled=materials.Where(m=>m.shader.name=="EMS/Station surface").ToArray();
        Check(styled.Length>=13 && styled.All(m=>m.shader.isSupported),"Opaque material replacements are active and their shaders are supported");
        Check(styled.Any(m=>m.name=="Shop porcelain tile") && styled.Any(m=>m.name=="Stone aggregate asphalt"),"Expected station floor and road surfaces use the new art");
        var fascia=styled.Where(m=>m.IsKeywordEnabled("STATION_IDENTITY") && m.GetFloat("_Finish")<5.5f).ToArray();
        Check(fascia.Length==2 && fascia.All(m=>m.renderQueue<3000 && (bool)m.GetTexture("_Identity")),"Kiosk and fixed sign atlas draw opaque");
        var production=art.transform.Find("Station forecourt production");
        var pumps=production.GetComponentsInChildren<LODGroup>();
        Check(pumps.Length==4 && pumps.All(p=>p.lodCount==3 && p.GetLODs().All(l=>l.renderers.Length==1)),
              "Four measured Blender pump positions use three authored LOD meshes each");
        var tiers=pumps.Select(p=>p.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh).Distinct().ToArray();
        Check(tiers.Length==1,"The four close-view dispensers use the same linked production mesh");
        int count=styled.Length;
        int replacements=activeRenderers.SelectMany(r=>r.sharedMaterials).Count(m=>m&&m.shader.name=="EMS/Station surface");
        Check(replacements>count*2,"Replacements share material instances across the station");
        var horizon=GameObject.Find("Desert horizon");
        Check(horizon&&horizon.GetComponent<Renderer>().sharedMaterial.GetTexture("_Daylight"),"Immersive mode draws the baked daylight panorama");
        var day=horizon.GetComponent<Renderer>().sharedMaterial.GetTexture("_Daylight");
        Check(day.width<=2048 && day.height<=1024,"The sky texture retains its bandwidth budget");
        var signMesh=art.transform.Find("Station market and delivery signs").GetComponent<MeshFilter>().sharedMesh;
        Check(signMesh.vertexCount==8 && signMesh.triangles.Length==12,"Fixed signs use four triangles and a single shared submesh");
        var racks=activeRenderers.Where(r=>r.name=="Market shelving").ToArray();
        Check(racks.Length==2 && racks[0].sharedMaterial==racks[1].sharedMaterial &&
            racks[0].GetComponent<MeshFilter>().sharedMesh==racks[1].GetComponent<MeshFilter>().sharedMesh,
            "Both clean aisle racks use one shared mesh and opaque atlas material");
        // Stepping to the next route stop moves the station. Surface projected coordinates must follow.
        var road=styled.Single(m=>m.name=="Stone aggregate asphalt");
        var before=road.GetMatrix("_WorldToStation");
        c.Case.Dock3.AdvanceRoute();
        await Frame();
        await Frame();
        Check(road.GetMatrix("_WorldToStation")!=before && road.GetMatrix("_WorldToStation")==art.transform.worldToLocalMatrix,"Material microdetail follows the station at a route transition");
        var light=typeof(EMS.Training.Dock3Approach).GetField("lighting",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(c.Approach);
        var adapt=light.GetType().GetMethod("Adapt");
        var gain=light.GetType().GetProperty("Gain");
        float Sample()=> (float)gain.GetValue(light);
        void MoveLight(Vector3 eye,int n) {for(int i=0;i<n;i++)adapt.Invoke(light,new object[]{eye,.05f,true});}
        MoveLight(new Vector3(-7,1.65f,0),100);
        float bright=Sample();
        MoveLight(new Vector3(8,1.65f,0),1);
        float first=Sample();
        MoveLight(new Vector3(8,1.65f,0),100);
        float settled=Sample();
        Check(bright>0 && first>bright && first<settled && settled-first>.025f,"Indoor station material exposure reaches a higher gain gradually");
        MoveLight(new Vector3(-7,1.65f,0),100);
        Check(Mathf.Abs(Sample()-bright)<.002f,"Exposure returns to the exterior grade with no persistent change");
        c.PracticeEnvironment.SetWarehouse(false);
        c.Case.Start();
        await Frame();
        Check(!horizon.activeInHierarchy && art.gameObject.activeSelf,"Passthrough retains the tabletop and hides the immersive sky");
    }
    catch(System.Exception e){notes.Add("FAIL "+e);}
    finally
    {
        c.NewEncounter(EMS.Training.Encounter.AcuteTrauma);
        c.PracticeEnvironment.SetWarehouse(immersive);
        System.IO.Directory.CreateDirectory(output);
        System.IO.File.WriteAllLines(output+"Station-art-checks.txt",notes);
    }
}
ReviewStationArt();
return "Station art review started";

