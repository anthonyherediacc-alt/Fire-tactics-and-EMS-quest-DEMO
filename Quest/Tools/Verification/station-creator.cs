var lines=new System.Collections.Generic.List<string>();
void Check(bool ok,string text){lines.Add((ok?"PASS ":"FAIL ")+text);}
var task=ScenarioCreatorTools.Task.RouteGuidance;
var timing=ScenarioCreatorTools.Task.ExerciseTiming;
var oa=ScenarioCreatorTools.Provider.OpenAI;
var an=ScenarioCreatorTools.Provider.Anthropic;
var data=UnityEngine.Resources.Load<UnityEngine.TextAsset>("Station3Mission");
var temp=System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath,"creator-test-"+System.Guid.NewGuid().ToString("N")+".json");
try{
 Check(EMS.Training.ResponseMissionDefinition.TryRead(data.text,out var draft,out _),"Uses the shipping mission document");
 var baseline=UnityEngine.JsonUtility.ToJson(draft);
 string plan=Newtonsoft.Json.JsonConvert.SerializeObject(new{operations=new[]{new{slot=0,style="direct"},new{slot=1,style="landmark"}}});
 string pace=Newtonsoft.Json.JsonConvert.SerializeObject(new{operations=new[]{new{field="spreadDelay",seconds=8},new{field="suppressionSeconds",seconds=3}}});
 bool Accept(ScenarioCreatorTools.Task kind,string json)=>ScenarioCreatorTools.TryPreview(kind,json,draft,out _,out _);
 Check(ScenarioCreatorTools.TryPreview(task,plan,draft,out var proposed,out var diff)&&diff.Length==2&&proposed.route[0].cue=="Go to "+draft.route[1].label+".","Two route changes preview using local landmark names");
 Check(UnityEngine.JsonUtility.ToJson(draft)==baseline,"Preview leaves the source draft unchanged");
 Check(ScenarioCreatorTools.TryPreview(timing,pace,draft,out var faster,out _)&&faster.spreadDelay==8&&faster.suppressionSeconds==3,"Only the two timing values change");
 Check(!Accept(task,pace)&&!Accept(timing,plan),"Operations must match the action selected by the instructor");
 Check(Accept(task,ScenarioCreatorTools.Example(task,draft))&&Accept(timing,ScenarioCreatorTools.Example(timing,draft)),"Both demonstration presets work without an API key");
 Check(!Accept(task,"Tell me about your day")&&!Accept(task,"{\"answer\":\"hello\"}"),"Plain text and general chat answers rejected");
 Check(!Accept(task,"{\"operations\":[{\"slot\":0,\"style\":\"direct\",\"script\":\"anything\"}]}"),"Extra fields rejected");
 Check(!Accept(task,"{\"operations\":[{\"slot\":0,\"style\":\"direct\",\"style\":\"arrival\"}]}"),"Duplicate fields rejected");
 Check(!Accept(task,"{\"operations\":[{\"slot\":0,\"style\":\"direct\"},{\"slot\":0,\"style\":\"arrival\"}]}"),"Duplicate target rejected");
 Check(!Accept(task,"{\"operations\":[{\"slot\":16,\"style\":\"arrival\"}]}"),"Unknown stop rejected");
 Check(!Accept(task,"{\"operations\":[{\"slot\":0,\"style\":\"arbitrary generated text\"}]}"),"Free-form model output rejected");
 Check(!Accept(timing,"{\"operations\":[{\"field\":\"suppressionSeconds\",\"seconds\":21}]}")&&
       !Accept(timing,"{\"operations\":[{\"field\":\"spreadDelay\",\"seconds\":0}]}"),"Both numerical timing bounds enforced");
 Check(!Accept(task,"{\"operations\":[{\"path\":\"Assets/test.cs\",\"code\":\"none\"}]}"),"File and script operations rejected");
 var preset=ScenarioCreatorTools.MakePreset("Class route tool",task,plan,draft);
 var lib=new ScenarioCreatorTools.Library();lib.tools.Add(preset);ScenarioCreatorTools.SaveLibrary(temp,lib);
 ScenarioCreatorTools.SaveLibrary(temp,lib);
 var reloaded=UnityEngine.JsonUtility.FromJson<ScenarioCreatorTools.Library>(System.IO.File.ReadAllText(temp)).tools[0];
 Check(reloaded.Matches(draft)&&reloaded.name=="Class route tool"&&Accept(reloaded.task,reloaded.operations),"Reusable tool survives first save, atomic replacement and offline reload");
 var other=UnityEngine.JsonUtility.FromJson<EMS.Training.ResponseMissionDefinition>(baseline);other.route[0].id="changed";
 Check(!reloaded.Matches(other),"Saved tool rejects changed route identities");
 draft.dispatch=draft.route[0].label=draft.route[0].cue=draft.route[0].id="PRIVATE_TRAINING_SENTINEL";
 bool privateInputsHidden=true;
 foreach(var provider in new[]{oa,an})foreach(var action in new[]{task,timing}){
     var req=ScenarioCreatorTools.BuildRequest(provider,action,draft);
     privateInputsHidden &= !req.Contains("PRIVATE_TRAINING_SENTINEL")&&!req.Contains(draft.scenarioId);
 }
 Check(privateInputsHidden,"Editable text, asset paths and trainee fields excluded from both provider payloads");
 var openReply=Newtonsoft.Json.JsonConvert.SerializeObject(new{choices=new[]{new{finish_reason="stop",message=new{content=plan}}}});
 var anthReply=Newtonsoft.Json.JsonConvert.SerializeObject(new{stop_reason="end_turn",content=new[]{new{type="text",text=plan}}});
 Check(ScenarioCreatorTools.Extract(oa,openReply)==plan&&ScenarioCreatorTools.Extract(an,anthReply)==plan,"Both provider response envelopes parsed offline");
 bool truncated=false;try{ScenarioCreatorTools.Extract(oa,openReply.Replace("\"stop\"","\"length\""));}catch(System.FormatException){truncated=true;}
 Check(truncated,"Incomplete model output rejected");
 Check(ScenarioCreatorTools.Endpoint(oa)=="https://api.openai.com/v1/chat/completions"&&ScenarioCreatorTools.Endpoint(an)=="https://api.anthropic.com/v1/messages","Provider destinations fixed to the published HTTPS APIs");
 var window=UnityEngine.ScriptableObject.CreateInstance<ResponseScenarioStudio>();
 try{
     var secret=typeof(ResponseScenarioStudio).GetField("sessionKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
     secret.SetValue(window,"DISPOSABLE_UI_TEST_KEY");
     Check(secret.IsNotSerialized&&!UnityEditor.EditorJsonUtility.ToJson(window).Contains("DISPOSABLE_UI_TEST_KEY"),"Editor serialization omits the masked session key");
     typeof(ResponseScenarioStudio).GetMethod("OnDisable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(window,null);
     Check(secret.GetValue(window)==null,"Closing the window clears its key");
 }finally{UnityEngine.Object.DestroyImmediate(window);}
}catch(System.Exception e){lines.Add("FAIL "+e);}
finally{if(System.IO.File.Exists(temp))System.IO.File.Delete(temp);}
var outPath=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/Creator-checks.txt"));
System.IO.File.WriteAllLines(outPath,lines);
return string.Join("\n",lines);
