using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace EMS.Training
{
    public partial class EMSTrainingController
    {
        Sprite rounded;
        Texture2D roundedTexture;
        GameObject setupPanel,dummyPanel,sessionResetPanel;
        readonly Button[] tabs=new Button[4], careButtons=new Button[11];
        Text sessionBadge, historyText, reticle;
        Button placeButton,cancelPlacementButton,previewPlacementButton;
        GameObject historyPanel;
        int historyPage;
        int selectedPage;
        Color muted=new Color(.58f,.65f,.72f), surface=new Color(.10f,.14f,.19f,1f);
        void MakeShape()
        {
            const int size=64;const float radius=14;
            roundedTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            roundedTexture.wrapMode=TextureWrapMode.Clamp;roundedTexture.filterMode=FilterMode.Bilinear;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                var q=new Vector2(Mathf.Max(Mathf.Abs(x-31.5f)-(32-radius),0),Mathf.Max(Mathf.Abs(y-31.5f)-(32-radius),0));
                roundedTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(radius-q.magnitude)));
            }
            roundedTexture.Apply();rounded=Sprite.Create(roundedTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16));
        }
        RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        Image Shape(RectTransform r,Color color)
        {var i=r.gameObject.AddComponent<Image>();i.sprite=rounded;i.type=Image.Type.Sliced;i.color=color;return i;}
        Text Label(string name,Transform parent,string value,float x,float y,float w,float h,int size=20)
        {
            var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=white;t.text=value;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        GameObject Panel(string name,float x,float y,float w,float h)
        {var r=Rect(name,content,x,y,w,h);Shape(r,surface);return r.gameObject;}
        Button Button(string label,Transform parent,float x,float y,float w,UnityEngine.Events.UnityAction action)
        {
            var r=Rect(label,parent,x,y,w,38);Shape(r,new Color(.16f,.21f,.27f));var b=r.gameObject.AddComponent<Button>();b.onClick.AddListener(action);
            var colors=b.colors;colors.highlightedColor=new Color(.8f,1,1);colors.pressedColor=new Color(.55f,.8f,.8f);colors.disabledColor=new Color(.5f,.5f,.5f,.6f);b.colors=colors;
            var t=Label("Label",r,label,10,5,w-20,28,18);t.alignment=TextAnchor.MiddleCenter;t.resizeTextForBestFit=true;t.resizeTextMinSize=14;t.resizeTextMaxSize=18;return b;
        }
        void Primary(Button b){b.GetComponent<Image>().color=accent;b.GetComponentInChildren<Text>().color=new Color(.02f,.12f,.14f);}
        void Slider(string label,Transform parent,float y,float min,float max,float initial,UnityEngine.Events.UnityAction<float> changed)
        {
            Label(label,parent,label,20,y,260,24,17).color=muted;
            var r=Rect(label+" slider",parent,20,y+26,240,24);
            Shape(Rect("Track",r,0,10,240,4),new Color(.23f,.30f,.37f));
            var area=Rect("Handle area",r,8,3,224,18);
            var handle=Rect("Handle",area,0,0,18,0);handle.pivot=new Vector2(.5f,.5f);Shape(handle,accent);
            var s=r.gameObject.AddComponent<UnityEngine.UI.Slider>();s.minValue=min;s.maxValue=max;s.handleRect=handle;s.targetGraphic=handle.GetComponent<Image>();s.value=initial;s.onValueChanged.AddListener(changed);
        }
        void ShowPage(int i)
        {
            selectedPage=i;briefingPage.SetActive(i==0);actionPage.SetActive(i==1);instructorPage.SetActive(i==2);reviewPage.SetActive(i==3);
            for(int n=0;n<tabs.Length;n++)if(tabs[n])tabs[n].GetComponent<Image>().color=n==i?new Color(.16f,.36f,.39f):surface;
        }
        void RefreshInterface()
        {
            if(previewPlacementButton)previewPlacementButton.GetComponentInChildren<Text>().text=Placement.Mode==PlacementMode.DummyAlignment?"Capture 3D landmark":"Preview at reticle";
            if(reticle)reticle.enabled=Placement.Editing;
            if(placeButton)placeButton.interactable=Placement.Editing&&Placement.ValidPreview&&!Placement.Busy;
            if(cancelPlacementButton)cancelPlacementButton.interactable=Placement.Editing&&Placement.HasPlacement&&!Placement.Busy;
            sessionBadge.text=Case.Complete?"HANDOFF COMPLETE":Case.Running?"●  LIVE SESSION":Case.Elapsed>0?"●  PAUSED":Calibrated?"●  READY":"●  SETUP";
            sessionBadge.color=Case.Running?accent:muted;
            for(int i=0;i<careButtons.Length;i++)
            {
                if(!careButtons[i])continue;
                careButtons[i].interactable=Case.Running&&!Case.Complete;
                careButtons[i].GetComponent<Image>().color=Case.Actions.Contains((CareAction)i)?new Color(.12f,.36f,.34f):new Color(.16f,.21f,.27f);
            }
            if(historyPanel.activeSelf)
            {
                int pages=Mathf.Max(1,(Case.Log.Count+3)/4);historyPage=Mathf.Clamp(historyPage,0,pages-1);
                var b=new System.Text.StringBuilder("SESSION TIMELINE     "+(historyPage+1)+" / "+pages+"\n\n");
                for(int i=historyPage*4;i<Mathf.Min(Case.Log.Count,historyPage*4+4);i++)
                {var e=Case.Log[i];b.AppendLine($"{System.TimeSpan.FromSeconds(e.seconds):mm\\:ss}  ·  {(e.encounter==Encounter.AcuteTrauma.ToString()?"Initial response":"Delayed infection")}  ·  {e.kind}\n{e.detail}\n");}
                historyText.text=b.ToString();
            }
        }
        void OnApplicationPause(bool paused)
        {
            if(!paused||Case==null||!Case.Running)return;
            Case.Pause();Case.Record("control","App backgrounded; resume manually after checking alignment.");ExportReport();
        }
        void OnDestroy()
        {
            if(rounded)Destroy(rounded);
            if(roundedTexture)Destroy(roundedTexture);
            if(radio&&radio.clip&&radio.clip.name=="Dispatch cue")Destroy(radio.clip);
        }
        void BuildUI()
        {
            MakeShape();
            var g=new GameObject("EMS Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));g.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var sc=g.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1280,720);sc.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            safe=Rect("SafeArea",g.transform,0,0,0,0);safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;
            content=Rect("Layout",safe,0,0,1280,720);content.anchorMin=content.anchorMax=new Vector2(.5f,.5f);content.pivot=new Vector2(.5f,.5f);
            if(!FindAnyObjectByType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var top=Panel("Header",16,14,1248,60);
            Label("Brand",top.transform,"FIELDLAB",20,14,180,32,25).fontStyle=FontStyle.Bold;
            banner=Label("Header status",top.transform,"",220,18,690,30,19);
            sessionBadge=Label("Session state",top.transform,"",956,18,270,30,18);sessionBadge.alignment=TextAnchor.MiddleRight;
            string[] names={"Overview","Care actions","Instructor","Debrief"};
            for(int i=0;i<4;i++){int page=i;tabs[i]=Button(names[i],content,16+i*150,88,140,()=>ShowPage(page));}
            Button("Graphics",content,808,88,140,()=>{graphicsPanel.SetActive(!graphicsPanel.activeSelf);graphicsPanel.transform.SetAsLastSibling();});
            Button("Alignment",content,966,88,140,()=>setupPanel.SetActive(!setupPanel.activeSelf));
            Button("Pause / resume",content,1120,88,144,()=>{if(Case.Running)Case.Pause();else Begin();});
            briefingPage=Panel("Briefing",16,144,304,444);
            Label("Case tag",briefingPage.transform,"CASE 01   /   TRAUMA",20,18,264,24,15).color=accent;
            Label("Case title",briefingPage.transform,"Road-rage\nshooting",20,54,264,86,32).fontStyle=FontStyle.Bold;
            brief=Label("Case briefing",briefingPage.transform,"",20,150,264,216,19);
            Primary(Button("Begin encounter  →",briefingPage.transform,20,386,264,Begin));
            actionPage=Panel("Actions",16,144,304,444);
            string[] labels={"Scene safety / PPE","Primary survey","Effective bleeding control","Measure vital signs","Obtain history","Airway / breathing support","Recognize shock","Request ALS / medical direction","Reassess patient","Notify receiving hospital","Transport / handoff"};
            for(int i=0;i<labels.Length;i++){var a=(CareAction)i;careButtons[i]=Button(labels[i],actionPage.transform,10,4+i*40,284,()=>RecordAction(a));}
            instructorPage=Panel("Instructor",16,144,304,444);
            eventTimes=Label("Event timing",instructorPage.transform,"",20,14,264,60,17);
            Button("Scene clear · instructor",instructorPage.transform,16,80,272,ConfirmSceneClear);
            Button("Responsive / distressed",instructorPage.transform,16,126,272,()=>Case.SetPatientState(DemoPatientState.ResponsiveDistressed));
            Button("Less responsive",instructorPage.transform,16,172,272,()=>Case.SetPatientState(DemoPatientState.LessResponsive));
            Button("Instructor improvement",instructorPage.transform,16,218,272,()=>Case.SetPatientState(DemoPatientState.InstructorImprovement));
            Button("Toggle authored timed events",instructorPage.transform,16,264,272,()=>Case.Settings.timedEvents=!Case.Settings.timedEvents);
            Slider("Wound side / position",instructorPage.transform,310,-.18f,.18f,.13f,MoveWound);
            Button("Reset Scenario · keep placement",instructorPage.transform,16,392,272,()=>NewEncounter(Encounter.AcuteTrauma));
            reviewPage=Panel("Review",16,144,304,444);
            Label("Debrief heading",reviewPage.transform,"Session review",20,18,264,36,26);
            report=Label("Debrief",reviewPage.transform,"",20,66,264,270,18);
            Button("View event timeline",reviewPage.transform,16,348,272,()=>{historyPanel.SetActive(true);historyPage=Mathf.Max(0,(Case.Log.Count-1)/4);historyPanel.transform.SetAsLastSibling();});
            Primary(Button("Export session",reviewPage.transform,16,392,272,ExportReport));
            var vit=Panel("Monitor",340,144,604,112);
            Label("Monitor heading",vit.transform,"PATIENT OBSERVATIONS",20,10,560,22,14).color=accent;
            monitor=Label("Vital snapshot",vit.transform,"",20,38,564,68,20);
            setupPanel=Panel("Placement",964,144,300,444);
            Button("Ground Placement",setupPanel.transform,10,10,138,()=>Placement.SetMode(PlacementMode.GroundPlacement));
            Button("Dummy Alignment",setupPanel.transform,152,10,138,()=>Placement.SetMode(PlacementMode.DummyAlignment));
            status=Label("Tracking",setupPanel.transform,"",16,58,268,120,16);
            previewPlacementButton=Button("Preview at reticle",setupPanel.transform,16,182,268,()=>{if(Placement.Mode==PlacementMode.DummyAlignment)GetComponent<EMSDummyCalibration>().CaptureNext();else Place();});
            Slider("Heading",setupPanel.transform,228,0,360,0,v=>Placement.Heading=v);
            placeButton=Button("Place Patient",setupPanel.transform,16,288,268,LockCalibration);Primary(placeButton);
            Button("Reposition",setupPanel.transform,16,332,130,Recalibrate);
            cancelPlacementButton=Button("Cancel",setupPanel.transform,154,332,130,()=>Placement.Cancel());
            Button("Clear placement",setupPanel.transform,16,378,130,()=>Placement.Clear());
            Button("Dummy setup",setupPanel.transform,154,378,130,()=>{dummyPanel.SetActive(!dummyPanel.activeSelf);dummyPanel.transform.SetAsLastSibling();});
            dummyPanel=Panel("Dummy adjustments",340,270,604,330);
            Label("Dummy notice",dummyPanel.transform,"Manual fit only · trainer unavailable · selective occlusion pending",20,14,564,42,17);
            Slider("Height (m)",dummyPanel.transform,60,0,1.3f,0,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.Height=v;});
            Slider("Lateral offset (m)",dummyPanel.transform,122,-.5f,.5f,0,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.OffsetX=v;});
            Slider("Longitudinal offset (m)",dummyPanel.transform,184,-.5f,.5f,0,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.OffsetZ=v;});
            Slider("Measured scale only",dummyPanel.transform,246,.8f,1.2f,1,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.Scale=v;});
            Button("Dummy moved",dummyPanel.transform,330,80,240,()=>{Placement.Clear();dummyPanel.SetActive(false);});
            Button("Clear landmark captures",dummyPanel.transform,330,130,240,()=>GetComponent<EMSDummyCalibration>().Clear());
            Button("Close",dummyPanel.transform,330,180,240,()=>dummyPanel.SetActive(false));dummyPanel.SetActive(false);
            reticle=Label("Reticle",content,"+",625,340,30,35,26);reticle.color=new Color(1,1,1,.4f);
            Label("View tag",content,"PATIENT VIEW  /  TRAINING SIMULATION",350,562,594,25,14).color=muted;
            Label("Depth status",content,"",350,588,594,22,13).gameObject.AddComponent<EMSDepthLabel>();
            var dispatch=Panel("Dispatch",16,608,1248,96);
            Label("Dispatch title",dispatch.transform,"DISPATCH",20,14,150,22,14).color=accent;
            cue=Label("Dispatch message",dispatch.transform,"",180,16,1044,66,21);
            graphicsPanel=Panel("Graphics settings",340,252,604,356);
            Label("Graphics title",graphicsPanel.transform,"Graphics & performance",20,16,440,32,25);
            Button("Close",graphicsPanel.transform,492,14,92,()=>graphicsPanel.SetActive(false));
            Button("Performance",graphicsPanel.transform,20,62,178,()=>graphics.Apply(EMSGraphicsPreset.Performance));
            Button("Balanced",graphicsPanel.transform,214,62,178,()=>graphics.Apply(EMSGraphicsPreset.Balanced));
            Button("High",graphicsPanel.transform,408,62,176,()=>graphics.Apply(EMSGraphicsPreset.High));
            graphicsStatus=Label("Graphics details",graphicsPanel.transform,"",20,116,564,182,18);graphicsPanel.SetActive(false);
            sessionResetPanel=Panel("New AR session confirmation",340,276,604,312);
            Label("Reset warning",sessionResetPanel.transform,"Start a new AR session? This clears placement and pauses the encounter. Reset Scenario keeps placement instead.",24,24,550,140,22);
            Button("Keep current session",sessionResetPanel.transform,24,220,260,()=>sessionResetPanel.SetActive(false));
            Button("Clear and start new session",sessionResetPanel.transform,304,220,276,()=>{Placement.NewSession();sessionResetPanel.SetActive(false);setupPanel.SetActive(true);});sessionResetPanel.SetActive(false);
            Button("New AR session…",graphicsPanel.transform,20,308,260,()=>{sessionResetPanel.SetActive(true);sessionResetPanel.transform.SetAsLastSibling();});
            historyPanel=Panel("Session history",340,144,924,444);
            historyText=Label("Timeline",historyPanel.transform,"",24,20,876,356,18);
            Button("Previous",historyPanel.transform,24,388,140,()=>historyPage--);
            Button("Next",historyPanel.transform,176,388,140,()=>historyPage++);
            Button("Close",historyPanel.transform,760,388,140,()=>historyPanel.SetActive(false));historyPanel.SetActive(false);
        }
    }
}

