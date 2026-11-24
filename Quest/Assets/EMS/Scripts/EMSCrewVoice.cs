using UnityEngine;
using UnityEngine.Scripting;
using System.Collections.Concurrent;

namespace EMS.Training
{
    public sealed class EMSCrewVoice : MonoBehaviour
    {
        public bool Listening {get;private set;}
        public EMSOrder Candidate {get;private set;}
        public string Status {get;private set;}="";
        readonly ConcurrentQueue<(int,string,string)> replies=new ConcurrentQueue<(int,string,string)>();
        int generation;float until;
#if UNITY_ANDROID && !UNITY_EDITOR
        sealed class Reply:AndroidJavaProxy
        {
            readonly EMSCrewVoice owner;readonly int ticket;
            public Reply(EMSCrewVoice source,int id):base("training.ems.PartnerSpeech$Reply"){owner=source;ticket=id;}
            [Preserve] public void finished(string status,string text){owner.replies.Enqueue((ticket,status,text));}
        }
        Reply receiver;
        void Native(bool listen)
        {
            using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var api=new AndroidJavaClass("training.ems.PartnerSpeech")){
                if(listen){receiver=new Reply(this,generation);api.CallStatic("listen",activity,receiver);}
                else api.CallStatic("cancel",activity);
            }
        }
#endif
        public void Begin()
        {
            Clear();Listening=true;Status="Listening for one order…";until=Time.unscaledTime+12;
#if UNITY_ANDROID && !UNITY_EDITOR
            var mic=UnityEngine.Android.Permission.Microphone;
            if(!UnityEngine.Android.Permission.HasUserAuthorizedPermission(mic)){
                var callbacks=new UnityEngine.Android.PermissionCallbacks();int ticket=generation;Status="Allow microphone access to speak.";
                callbacks.PermissionGranted+=_=>{if(ticket==generation){Listening=true;Status="Listening for one order…";until=Time.unscaledTime+12;StartNative();}};
                callbacks.PermissionDenied+=_=>{if(ticket==generation){Listening=false;Status="Microphone unavailable. Choose an order below.";}};
                UnityEngine.Android.Permission.RequestUserPermission(mic,callbacks);return;
            }
            StartNative();
#else
            Listening=false;Status="Voice input needs a supported headset. Choose an order below.";
#endif
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        void StartNative(){try{Native(true);}catch(AndroidJavaException){Listening=false;Status="Local speech unavailable. Choose an order below.";}}
#endif
        void Update()
        {
            while(replies.TryDequeue(out var result)){
                if(result.Item1!=generation)continue;
                Listening=false;
                if(result.Item2=="ok")Preview(result.Item3);
                else Status=result.Item2=="unavailable"?"Local speech unavailable. Choose an order below.":"No clear order heard. Try again or tap one.";
            }
            if(Listening&&Time.unscaledTime>=until){Clear();Status="Timed out. Try again or tap an order.";}
        }
        public void Preview(string words)
        {
            Candidate=EMSTeamPartner.Interpret(words);Status=Candidate==EMSOrder.None?"Unrecognized order. Try one task at a time.":"Heard “"+EMSTeamPartner.NameOf(Candidate)+"”.";
        }
        public void Clear()
        {
            generation++;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(Listening){try{Native(false);}catch(AndroidJavaException){}}
            receiver=null;
#endif
            Listening=false;Candidate=EMSOrder.None;Status="";
        }
        void OnDisable(){Clear();}
    }
}
