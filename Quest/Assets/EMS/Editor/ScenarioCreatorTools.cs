using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EMS.Training;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// The provider selects finite authoring operations. It never sees editable text, file names or trainee data.
public static class ScenarioCreatorTools
{
    public enum Task { RouteGuidance, ExerciseTiming }
    public enum Provider { OpenAI, Anthropic }

    public static string Example(Task task,ResponseMissionDefinition draft)
    {
        var ops=new JArray();
        if(task==Task.RouteGuidance)
            for(int i=0;i<draft.route.Length;i++)ops.Add(new JObject{["slot"]=i,["style"]="direct"});
        else
        {
            ops.Add(new JObject{["field"]="spreadDelay",["seconds"]=8});
            ops.Add(new JObject{["field"]="suppressionSeconds",["seconds"]=3});
        }
        return new JObject{["operations"]=ops}.ToString(Formatting.None);
    }

    public static string Endpoint(Provider provider) => provider==Provider.OpenAI
        ? "https://api.openai.com/v1/chat/completions" : "https://api.anthropic.com/v1/messages";

    public static string BuildRequest(Provider provider,Task task,ResponseMissionDefinition draft)
    {
        string schema=task==Task.RouteGuidance
            ? "{\"operations\":[{\"slot\":0,\"style\":\"direct\"}]}. Choose direct, landmark or arrival for each zero-based route slot. Keep cues short for a stationary VR class demo."
            : "{\"operations\":[{\"field\":\"spreadDelay\",\"seconds\":8},{\"field\":\"suppressionSeconds\",\"seconds\":3}]}. Tune virtual exercise pacing for a short classroom demo. Choose spreadDelay between 1 and 60 and suppressionSeconds between 1 and 20.";
        string system="Design a Fire and EMS scenario-editor preset. Return exclusively one JSON object in the illustrated shape. "+schema;
        var context=new JObject {["stopCount"]=draft.route.Length};
        if(task==Task.ExerciseTiming){context["spreadDelay"]=Mathf.Clamp(draft.spreadDelay,1,60);context["suppressionSeconds"]=Mathf.Clamp(draft.suppressionSeconds,1,20);}
        var messages=new JArray();
        var body=new JObject {["messages"]=messages};
        if(provider==Provider.OpenAI)
        {
            body["model"]="gpt-4.1-mini";body["max_completion_tokens"]=700;body["store"]=false;
            body["response_format"]=new JObject{["type"]="json_object"};
            messages.Add(new JObject{["role"]="system",["content"]=system});
        }
        else {body["model"]="claude-haiku-4-5";body["max_tokens"]=700;body["system"]=system;}
        messages.Add(new JObject {["role"]="user",["content"]=context.ToString(Formatting.None)});
        return body.ToString(Formatting.None);
    }

    public static string Extract(Provider provider,string body)
    {
        if(body==null||body.Length>65536)throw new FormatException();
        var response=JObject.Parse(body);
        if(provider==Provider.OpenAI)
        {
            var first=response["choices"]?.First;
            if((string)first?["finish_reason"]!="stop")throw new FormatException();
            return (string)first["message"]?["content"];
        }
        if((string)response["stop_reason"]!="end_turn")throw new FormatException();
        var blocks=response["content"] as JArray;
        if(blocks==null||blocks.Count!=1||(string)blocks[0]["type"]!="text")throw new FormatException();
        return (string)blocks[0]["text"];
    }

    static void Keys(JObject data,params string[] allowed)
    {
        if(data==null||data.Count!=allowed.Length||allowed.Any(k=>data.Property(k)==null))throw new FormatException();
    }

    public static bool TryPreview(Task task, string proposal,ResponseMissionDefinition draft,
        out ResponseMissionDefinition edited,out string[] differences)
    {
        edited=null;differences=Array.Empty<string>();
        if(!Enum.IsDefined(typeof(Task),task)||proposal==null||proposal.Length>8192||draft?.route==null)return false;
        try
        {
            var doc=JObject.Parse(proposal,new JsonLoadSettings{DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
            Keys(doc,"operations");
            if(!(doc["operations"] is JArray ops)||ops.Count<1||ops.Count>16)throw new FormatException();
            var copy=JsonUtility.FromJson<ResponseMissionDefinition>(JsonUtility.ToJson(draft));
            var changes=new List<string>();var used=new HashSet<string>();
            foreach(var token in ops)
            {
                var op=token as JObject;
                if(task==Task.RouteGuidance)
                {
                    Keys(op,"slot","style");
                    if(op["slot"].Type!=JTokenType.Integer||op["style"].Type!=JTokenType.String)throw new FormatException();
                    int index=(int)op["slot"];
                    if(index<0||index>=copy.route.Length||!used.Add(index.ToString()))throw new FormatException();
                    var stop=copy.route[index];
                    bool last=index==copy.route.Length-1;
                    string next=last?null:copy.route[index+1].label;
                    string cue;
                    switch((string)op["style"])
                    {
                        case "direct": cue=last?"Check the scene at "+stop.label+".":"Go to "+next+".";break;
                        case "landmark": cue=last?stop.label+" reached. Check the scene.":"Look for "+next+".";break;
                        case "arrival": cue=last?"You have arrived at "+stop.label+".":stop.label+" reached. Continue to "+next+".";break;
                        default: throw new FormatException();
                    }
                    changes.Add(stop.label+"\n"+stop.cue+" → "+cue);stop.cue=cue;
                }
                else
                {
                    Keys(op,"field","seconds");
                    if(op["field"].Type!=JTokenType.String || (op["seconds"].Type!=JTokenType.Integer&&op["seconds"].Type!=JTokenType.Float))throw new FormatException();
                    string field=(string)op["field"];float val=(float)op["seconds"];
                    if(!used.Add(field)||!float.IsFinite(val)||val<1)throw new FormatException();
                    string name;float old;
                    if(field=="spreadDelay" && val<=60){old=copy.spreadDelay;copy.spreadDelay=val;name="Spread delay";}
                    else if(field=="suppressionSeconds" && val<=20){old=copy.suppressionSeconds;copy.suppressionSeconds=val;name="Zone suppression";}
                    else throw new FormatException();
                    changes.Add(name+"  "+old.ToString("0.##")+" s → "+val.ToString("0.##")+" s");
                }
            }
            if(!ResponseMissionDefinition.TryRead(JsonUtility.ToJson(copy),out edited,out _))return false;
            differences=changes.ToArray();return true;
        }
        catch(Exception){return false;}
    }

    [Serializable] public class Preset
    {
        public string name,scenarioId,operations;
        public string[] stops;
        public Task task;
        public bool Matches(ResponseMissionDefinition d)=>scenarioId==d.scenarioId && stops!=null && stops.SequenceEqual(d.route.Select(s=>s.id));
    }
    [Serializable] public class Library { public List<Preset> tools=new List<Preset>(); }
    public static Preset MakePreset(string name,Task task,string operations,ResponseMissionDefinition draft)
    {
        if(!TryPreview(task,operations,draft,out _,out _))throw new FormatException();
        name=(name??"").Trim();
        if(name.Length<1||name.Length>48||name.Any(char.IsControl))throw new FormatException();
        return new Preset{name=name,scenarioId=draft.scenarioId,stops=draft.route.Select(s=>s.id).ToArray(),
            task=task,operations=JObject.Parse(operations).ToString(Formatting.None)};
    }
    public static void SaveLibrary(string path,Library library)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,JsonUtility.ToJson(library,true));
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
