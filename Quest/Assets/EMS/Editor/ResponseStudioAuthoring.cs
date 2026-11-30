using System;
using System.IO;
using System.Linq;
using System.Text;
using EMS.Training;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Task = ScenarioCreatorTools.Task;
using Provider = ScenarioCreatorTools.Provider;

public sealed partial class ResponseScenarioStudio
{
    static readonly string[] TaskLabels={"Write landmark cues","Tune exercise timing"};
    static readonly string LibraryPath=Path.GetFullPath("UserSettings/EMSScenarioTools.json");
    [NonSerialized] string sessionKey;
    [NonSerialized] UnityWebRequest request;
    [NonSerialized] string sourceSnapshot,operations,presetName;
    [NonSerialized] string[] preview;
    [NonSerialized] ScenarioCreatorTools.Library library;
    [NonSerialized] int selectedPreset;
    [NonSerialized] Task selectedTask;
    [NonSerialized] Provider selectedProvider;
    [NonSerialized] bool showTools;
    string AuthoringTaskName=>TaskLabels[(int)selectedTask];

    void InitAuthoring()
    {
        try{
            library=File.Exists(LibraryPath)?JsonUtility.FromJson<ScenarioCreatorTools.Library>(File.ReadAllText(LibraryPath)):new ScenarioCreatorTools.Library();
            if(library?.tools==null)throw new FormatException();
        }catch(Exception){library=null;status="Could not read the saved creator tools. Existing presets are preserved.";}
    }

    void OnDisable(){CloseRequest();sessionKey=null;ClearPreview();}
    void CloseRequest()
    {
        EditorApplication.update-=Poll;
        if(request!=null){if(!request.isDone)request.Abort();request.Dispose();request=null;}
    }
    void ClearPreview(){sourceSnapshot=null;operations=null;preview=null;}

    void DrawAuthoring()
    {
        showTools=EditorGUILayout.Foldout(showTools,"Creator tools",true);
        if(!showTools)return;
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.HelpBox("Create reusable scenario edits with your own provider key. Requests use your provider credits and send the stop count and, for timing tools, two durations. Closing this window or choosing Forget key clears the key.",MessageType.Info);
        using(new EditorGUI.DisabledScope(request!=null || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            var provider=(Provider)EditorGUILayout.EnumPopup("AI provider",selectedProvider);
            if(provider!=selectedProvider){selectedProvider=provider;sessionKey=null;ClearPreview();}
            EditorGUILayout.BeginHorizontal();
            sessionKey=EditorGUILayout.PasswordField("Provider API key",sessionKey??"");
            if(GUILayout.Button("Forget key",GUILayout.Width(86))){sessionKey=null;GUI.FocusControl(null);}
            EditorGUILayout.EndHorizontal();
            var task=(Task)EditorGUILayout.Popup("Creator action",(int)selectedTask,TaskLabels);
            if(task!=selectedTask){selectedTask=task;ClearPreview();}
            using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(sessionKey)))
                if(GUILayout.Button("Request preview from "+selectedProvider))StartRequest();
            if(GUILayout.Button("Preview offline example"))Stage(ScenarioCreatorTools.Example(selectedTask,draft));
        }
        if(request!=null && GUILayout.Button("Cancel request")){CloseRequest();ClearPreview();status="Request cancelled.";}
        if(library!=null && library.tools.Count>0 && request==null)
        {
            var names=library.tools.Select(p=>p.name).ToArray();
            selectedPreset=EditorGUILayout.Popup("Saved tools",Mathf.Clamp(selectedPreset,0,names.Length-1),names);
            if(GUILayout.Button("Preview saved tool"))
            {
                var saved=library.tools[selectedPreset];ClearPreview();
                if(saved.Matches(draft)){selectedTask=saved.task;Stage(saved.operations);}
                else status="This tool belongs to a different scenario or route.";
            }
        }
        if(preview!=null)
        {
            if(sourceSnapshot!=JsonUtility.ToJson(draft)){ClearPreview();status="The draft changed. Generate or load a fresh preview.";}
            else
            {
                EditorGUILayout.LabelField("Proposed changes",EditorStyles.boldLabel);
                foreach(var change in preview)EditorGUILayout.LabelField(change,EditorStyles.wordWrappedLabel);
                presetName=EditorGUILayout.TextField("Tool name",presetName??AuthoringTaskName);
                using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    using(new EditorGUI.DisabledScope(library==null))
                        if(GUILayout.Button("Save as reusable tool"))SaveTool();
                    if(GUILayout.Button("Apply changes to draft") &&
                        ScenarioCreatorTools.TryPreview(selectedTask,operations,draft,out var edited,out _))
                    {draft=edited;ClearPreview();status="Changes applied to the draft. Save the mission revision to use them.";}
                }
            }
        }
        EditorGUILayout.EndVertical();
    }

    void SaveTool()
    {
        try
        {
            var tool=ScenarioCreatorTools.MakePreset(presetName,selectedTask,operations,draft);
            if(library.tools.Count>=32 || library.tools.Exists(p=>string.Equals(p.name,tool.name,StringComparison.OrdinalIgnoreCase)))
            {status="Use a unique name. This library holds up to 32 tools.";return;}
            var updated=new ScenarioCreatorTools.Library();updated.tools.AddRange(library.tools);updated.tools.Add(tool);
            ScenarioCreatorTools.SaveLibrary(LibraryPath,updated);library=updated;selectedPreset=library.tools.Count-1;
            status="Saved locally. This tool can now be previewed without an API key.";
        }
        catch(Exception){status="Could not save this tool. Use a name of 1–48 characters and check the project UserSettings folder.";}
    }

    void Stage(string proposal)
    {
        if(!ScenarioCreatorTools.TryPreview(selectedTask,proposal,draft,out _,out var changes))
        {ClearPreview();status="The proposal used an unsupported operation or value. No changes were made.";return;}
        sourceSnapshot=JsonUtility.ToJson(draft);operations=proposal;preview=changes;presetName=AuthoringTaskName;
        status="Review the proposed changes before applying them.";
    }

    void StartRequest()
    {
        ClearPreview();
        string key=(sessionKey??"").Trim();
        if(key.Length==0||key.Length>512||key.Any(ch=>ch<33||ch>126)){status="Enter a valid provider key.";return;}
        try
        {
            if(!ResponseMissionDefinition.TryRead(JsonUtility.ToJson(draft),out _,out _))
            {status="Complete the required mission fields before requesting a tool.";return;}
            sourceSnapshot=JsonUtility.ToJson(draft);
            request=new UnityWebRequest(ScenarioCreatorTools.Endpoint(selectedProvider),UnityWebRequest.kHttpVerbPOST);
            request.timeout=30;request.redirectLimit=0;
            request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(ScenarioCreatorTools.BuildRequest(selectedProvider,selectedTask,draft)));
            request.downloadHandler=new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type","application/json");
            if(selectedProvider==Provider.OpenAI)request.SetRequestHeader("Authorization","Bearer "+key);
            else {request.SetRequestHeader("x-api-key",key);request.SetRequestHeader("anthropic-version","2023-06-01");}
            request.SendWebRequest();EditorApplication.update+=Poll;status="Waiting for "+selectedProvider+"…";
        }
        catch(Exception){CloseRequest();ClearPreview();status="Could not start the provider request.";}
    }

    void Poll()
    {
        if(request==null||!request.isDone)return;
        try
        {
            if(request.result!=UnityWebRequest.Result.Success){ClearPreview();status="Provider request failed (HTTP "+request.responseCode+"). Check connectivity, the key, and model access.";return;}
            if(sourceSnapshot!=JsonUtility.ToJson(draft)){ClearPreview();status="The draft changed while the request was running. Generate a fresh preview.";return;}
            Stage(ScenarioCreatorTools.Extract(selectedProvider,request.downloadHandler.text));
        }
        catch(Exception){ClearPreview();status="The provider returned an incomplete or unsupported proposal.";}
        finally{CloseRequest();Repaint();}
    }
}
