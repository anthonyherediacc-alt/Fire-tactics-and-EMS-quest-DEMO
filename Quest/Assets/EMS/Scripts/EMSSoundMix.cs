using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EMS.Training
{
    public enum EMSSoundGroup { Master, Patient, Dispatch, Sirens, Listening, Interface }
    // Source gains keep spatial attenuation and listening ducking independent of user preferences.
    public static class EMSSoundMix
    {
        public const string Key="EMS.AudioMix.v1.";
        public static event Action Changed;
        public static float Default(EMSSoundGroup group)=>group==EMSSoundGroup.Interface?0:1;
        public static float Get(EMSSoundGroup group)=>Mathf.Clamp01(PlayerPrefs.GetFloat(Key+group,Default(group)));
        public static float Gain(EMSSoundGroup group)=>Get(EMSSoundGroup.Master)*(group==EMSSoundGroup.Master?1:Get(group));
        public static void Set(EMSSoundGroup group,float value){PlayerPrefs.SetFloat(Key+group,Mathf.Clamp01(value));PlayerPrefs.Save();Changed?.Invoke();}
        public static void Reset(){foreach(EMSSoundGroup g in Enum.GetValues(typeof(EMSSoundGroup)))PlayerPrefs.DeleteKey(Key+g);PlayerPrefs.Save();Changed?.Invoke();}
    }
    public sealed class EMSSoundMenu : MonoBehaviour
    {
        GameObject drawer;
        readonly TextMeshProUGUI[] values=new TextMeshProUGUI[6];
        public bool Open=>drawer&&drawer.activeSelf;
        public void Initialize(Transform parent)
        {
            drawer=Rect("Sound mix",parent,12,82,516,374).gameObject;
            var background=drawer.AddComponent<EMSRoundedImage>();background.color=EMSUIStyle.Surface;background.Radius=20;
            Label(drawer.transform,"Sound mix",16,10,210,32,25).fontStyle=FontStyles.Bold;
            Button(drawer.transform,"Done",392,8,108,()=>Toggle());
            string[] names={"Master","Patient voice","Dispatch","Sirens","Stethoscope","Interface"};
            for(int i=0;i<names.Length;i++)
            {
                int index=i;float y=52+i*44;var group=(EMSSoundGroup)i;
                Label(drawer.transform,names[i],16,y+3,236,32,21);
                Button(drawer.transform,"−",270,y,56,()=>EMSSoundMix.Set(group,EMSSoundMix.Get(group)-.1f));
                values[i]=Label(drawer.transform,"",332,y+3,98,32,20);values[i].alignment=TextAlignmentOptions.Center;
                Button(drawer.transform,"+",436,y,64,()=>EMSSoundMix.Set(group,EMSSoundMix.Get(group)+.1f));
            }
            Button(drawer.transform,"Reset mix",16,324,144,EMSSoundMix.Reset);
            Label(drawer.transform,"Saved automatically",178,328,310,28,17).color=EMSUIStyle.Muted;
            EMSSoundMix.Changed+=Refresh;Refresh();drawer.SetActive(false);
        }
        public void Toggle(){if(drawer){drawer.SetActive(!drawer.activeSelf);drawer.transform.SetAsLastSibling();Refresh();}}
        void Refresh(){for(int i=0;i<values.Length;i++)if(values[i])values[i].text=Mathf.RoundToInt(EMSSoundMix.Get((EMSSoundGroup)i)*100)+"%";}
        static RectTransform Rect(string name,Transform parent,float x,float y,float width,float height)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);return r;}
        static TextMeshProUGUI Label(Transform parent,string text,float x,float y,float w,float h,float size)
        {var t=Rect(text,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF");t.text=text;t.fontSize=size;t.color=new Color32(28,34,43,255);t.raycastTarget=false;t.richText=false;return t;}
        static void Button(Transform parent,string text,float x,float y,float w,UnityEngine.Events.UnityAction action)
        {var r=Rect(text,parent,x,y,w,36);var bg=r.gameObject.AddComponent<EMSRoundedImage>();bg.Radius=16;bg.color=EMSUIStyle.Secondary;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=bg;EMSUIStyle.Button(b);b.onClick.AddListener(action);Label(r,text,2,3,w-4,29,20).alignment=TextAlignmentOptions.Center;}
        void OnDestroy(){EMSSoundMix.Changed-=Refresh;}
    }
}
