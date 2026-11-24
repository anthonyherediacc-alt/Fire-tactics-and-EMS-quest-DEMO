#if UNITY_EDITOR && UNITY_IOS
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class EMSPreviewExport
{
    [Serializable] public class Summary {public string result, unity, version, output, completedUtc;public int errors,warnings;public ulong bytes;}
    public static string Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play mode before export.");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save the scene before export.");
        // Shader inspection in Play mode can cache a temporary quality pipeline in SRP build data.
        // Recreate that documented build-data cache from the saved project settings.
        UnityEditor.Rendering.CoreBuildData.instance.Dispose();
        string output=Path.GetFullPath("Builds/iOS-EMS-AR-Preview");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/EMS/Scenes/EMS_GSW_Training.unity"},locationPathName=output,target=BuildTarget.iOS,options=BuildOptions.None});
        var summary=new Summary{result=report.summary.result.ToString(),unity=Application.unityVersion,version=PlayerSettings.bundleVersion,output=output,
            completedUtc=DateTime.UtcNow.ToString("O"),errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,bytes=report.summary.totalSize};
        string json=JsonUtility.ToJson(summary,true);
        Directory.CreateDirectory("Builds"); File.WriteAllText("Builds/EMS-AR-Preview-build-report.json",json);
        if(report.summary.result!=BuildResult.Succeeded || report.summary.totalErrors>0)throw new Exception(json);
        // Make locally exported debrief JSON available through the iOS Files app.
        var plist=new UnityEditor.iOS.Xcode.PlistDocument();plist.ReadFromFile(Path.Combine(output,"Info.plist"));
        foreach(string key in new[]{"UIFileSharingEnabled","LSSupportsOpeningDocumentsInPlace"})
            plist.root.SetBoolean(key,true);
        // Unity's plist writer emits Apple's canonical DOCTYPE; XmlDocument adds an
        // empty internal DTD subset that PlistBuddy rejects on macOS.
        plist.WriteToFile(Path.Combine(output,"Info.plist"));
        return json;
    }
}

#endif
