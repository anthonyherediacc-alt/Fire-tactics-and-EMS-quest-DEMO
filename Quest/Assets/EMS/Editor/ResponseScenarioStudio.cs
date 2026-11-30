using System.IO;
using EMS.Training;
using UnityEditor;
using UnityEngine;

public sealed partial class ResponseScenarioStudio : EditorWindow
{
    const string PathToMission="Assets/EMS/Resources/Station3Mission.json";
    ResponseMissionDefinition draft;
    Vector2 scroll;
    string status, loadedMission;

    [MenuItem("Tools/EMS/Scenario Studio")]
    static void Open() => GetWindow<ResponseScenarioStudio>("Scenario Studio");
    void OnEnable()
    {
        try{
            loadedMission=File.ReadAllText(PathToMission);
            ResponseMissionDefinition.TryRead(loadedMission,out draft,out status);
        }catch(IOException){draft=null;status="The mission file could not be opened.";}
        InitAuthoring();
    }
    void OnGUI()
    {
        if(draft==null){EditorGUILayout.HelpBox(status ?? "Mission file unavailable.",MessageType.Error);return;}
        scroll=EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Station 3 mission",EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Scenario ID",draft.scenarioId);
        draft.title=EditorGUILayout.TextField("Mission title",draft.title);
        EditorGUILayout.LabelField("Dispatch");
        draft.dispatch=EditorGUILayout.TextArea(draft.dispatch,GUILayout.MinHeight(40));
        EditorGUILayout.LabelField("Fire to EMS handoff");
        draft.handoff=EditorGUILayout.TextArea(draft.handoff,GUILayout.MinHeight(40));
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Approach route",EditorStyles.boldLabel);
        foreach(var stop in draft.route)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(stop.id,EditorStyles.miniBoldLabel);
            stop.label=EditorGUILayout.TextField("Landmark",stop.label);
            stop.cue=EditorGUILayout.TextField("Arrival message",stop.cue);
            stop.localOffset=EditorGUILayout.Vector3Field("Offset from "+stop.anchor,stop.localOffset);
            EditorGUILayout.EndVertical();
        }
        draft.spreadDelay=EditorGUILayout.FloatField("Further spread delay (s)",draft.spreadDelay);
        draft.suppressionSeconds=EditorGUILayout.FloatField("Full zone suppression (s)",draft.suppressionSeconds);
        EditorGUILayout.Space();
        DrawAuthoring();
        EditorGUI.BeginDisabledGroup(EditorApplication.isPlayingOrWillChangePlaymode);
        if(GUILayout.Button("Save mission revision"))Save();
        EditorGUI.EndDisabledGroup();
        if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
        EditorGUILayout.EndScrollView();
    }

    void Save()
    {
        if(!ResponseMissionDefinition.TryRead(JsonUtility.ToJson(draft),out var validated,out status))return;
        var site=Resources.Load<GameObject>(validated.environment);
        if(!site || !Resources.Load<GameObject>(validated.vehicle)){status="Select models included in Resources.";return;}
        var markers=site.GetComponentsInChildren<Transform>(true);
        foreach(var stop in validated.route)
            if(!System.Array.Exists(markers,t=>t.name==stop.anchor)){status="Missing station marker "+stop.anchor;return;}
        validated.revision++;
        var absolute=Path.GetFullPath(PathToMission);
        var pending=absolute+"."+System.Guid.NewGuid().ToString("N")+".tmp";
        try{
            if(File.ReadAllText(absolute)!=loadedMission){status="The mission was edited on disk. Reopen Scenario Studio to load that revision before saving.";return;}
            string saved=JsonUtility.ToJson(validated,true);
            File.WriteAllText(pending,saved);
            File.Replace(pending,absolute,null);
            loadedMission=saved;
        }catch(IOException){status="Could not save this revision. Your draft is still open.";return;}
        finally{if(File.Exists(pending))File.Delete(pending);}
        AssetDatabase.ImportAsset(PathToMission);
        draft=validated;status="Saved revision "+draft.revision+". Start a new Play session to preview.";
    }
}
