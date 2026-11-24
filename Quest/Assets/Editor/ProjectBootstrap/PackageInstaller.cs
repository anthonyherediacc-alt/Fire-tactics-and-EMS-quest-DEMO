using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace ProjectBootstrap
{
    public static class PackageInstaller
    {
        static AddAndRemoveRequest request;
        static double deadline;
        public static void Install()
        {
            request=Client.AddAndRemove(new[]{"com.unity.xr.openxr","com.unity.xr.meta-openxr"});
            deadline=EditorApplication.timeSinceStartup+600;
            EditorApplication.update+=Poll;
        }
        static void Poll()
        {
            if(!request.IsCompleted)
            {
                if(EditorApplication.timeSinceStartup>deadline){Debug.LogError("Quest package install timed out");EditorApplication.Exit(2);}
                return;
            }
            EditorApplication.update-=Poll;
            if(request.Status==StatusCode.Success)
            {
                Debug.Log("[QuestPackages] "+string.Join(", ",request.Result.Select(p=>p.name+"@"+p.version)));
                EditorApplication.Exit(0);
            }
            else{Debug.LogError("Quest package install: "+request.Error?.message);EditorApplication.Exit(1);}
        }
    }
}
