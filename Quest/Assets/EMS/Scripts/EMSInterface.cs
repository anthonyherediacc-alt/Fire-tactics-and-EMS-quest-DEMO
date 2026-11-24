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
        GameObject observationPanel,contextStrip,depthStatusObject;
        Text compactPlacementHint;
        Button quickPreviewButton, quickPlaceButton, quickBeginButton;
        bool previouslyEditing;
        Text sessionBadge, historyText, reticle;
        Button placeButton,cancelPlacementButton,previewPlacementButton;
        GameObject historyPanel;
        int historyPage;
        int selectedPage=-1;
        EMSWorldInterface spatialUI;
        UnityEngine.UI.Button[] stationNavigation;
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
            var t=Label("Label",r,label,10,5,w-20,28,18);t.alignment=TextAnchor.MiddleCenter;t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=new Vector2(10,4);t.rectTransform.offsetMax=new Vector2(-10,-4);t.resizeTextForBestFit=true;t.resizeTextMinSize=14;t.resizeTextMaxSize=18;return b;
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
        // Encounter transitions return to the patient; navigation opens a drawer explicitly.
        // Begin() already calls ShowPage(1), so no controller or scene wiring is required.
        void ShowPage(int i)
        {
            if(DemoMode)return;
            ClosePanels();
            if(i==3)OpenPage(3);
        }
        void ClosePanels()
        {
            if(DemoMode)return;
            selectedPage=-1;
            foreach(var panel in new[]{briefingPage,actionPage,instructorPage,reviewPage,setupPanel,dummyPanel,
                observationPanel,graphicsPanel,historyPanel,sessionResetPanel})if(panel)panel.SetActive(false);
            RefreshTabs();RefreshContextVisibility();
        }
        void RefreshContextVisibility()
        {
            bool show=true;
            foreach(var panel in new[]{briefingPage,actionPage,instructorPage,reviewPage,setupPanel,dummyPanel,
                observationPanel,graphicsPanel,historyPanel,sessionResetPanel})
                if(panel&&panel.activeSelf){show=false;break;}
            if(contextStrip)contextStrip.SetActive(show);
            if(depthStatusObject)depthStatusObject.SetActive(show);
            if(stationNavigation!=null)foreach(var button in stationNavigation)button.gameObject.SetActive(show);
        }
        void RefreshTabs()
        {
            for(int n=0;n<tabs.Length;n++)if(tabs[n])tabs[n].GetComponent<Image>().color=n==selectedPage?new Color(.16f,.36f,.39f):surface;
        }
        void OpenPage(int i)
        {
            var panel=new[]{briefingPage,actionPage,instructorPage,reviewPage}[i];
            bool wasOpen=panel.activeSelf;
            ClosePanels();
            if(wasOpen)return;
            selectedPage=i;panel.SetActive(true);panel.transform.SetAsLastSibling();RefreshTabs();RefreshContextVisibility();
        }
        void TogglePanel(GameObject panel)
        {
            bool wasOpen=panel.activeSelf;ClosePanels();
            if(!wasOpen){panel.SetActive(true);panel.transform.SetAsLastSibling();}RefreshContextVisibility();
        }
        void DrawerHeader(GameObject panel,string title,float width)
        {
            Label("Drawer title",panel.transform,title,20,16,width-120,30,23).fontStyle=FontStyle.Bold;
            Button("Close",panel.transform,width-96,12,80,ClosePanels);
        }
        void QuickPreview()
        {
            if(Placement.Mode==PlacementMode.DummyAlignment)GetComponent<EMSDummyCalibration>().CaptureNext();else Place();
        }
        void RefreshInterface()
        {
            if(DemoMode){RefreshDemoUI();return;}
            RefreshContextVisibility();
            var previewLabel=Placement.Mode==PlacementMode.DummyAlignment?"Capture 3D landmark":"Preview floor ahead";
            if(previewPlacementButton)previewPlacementButton.GetComponentInChildren<Text>().text=previewLabel;
            if(quickPreviewButton){quickPreviewButton.gameObject.SetActive(Placement.Editing);quickPreviewButton.interactable=!Placement.Busy;quickPreviewButton.GetComponentInChildren<Text>().text=previewLabel;}
            if(quickPlaceButton){quickPlaceButton.gameObject.SetActive(Placement.Editing);quickPlaceButton.interactable=Placement.ValidPreview&&!Placement.Busy;}
            if(quickBeginButton){quickBeginButton.gameObject.SetActive(!Placement.Editing&&!Case.Running&&!Case.Complete);quickBeginButton.interactable=Calibrated&&SceneCleared;quickBeginButton.GetComponentInChildren<Text>().text=Case.Elapsed>0?"Resume encounter":"Begin encounter";}
            bool showPlacementHint=Placement.Editing||Case.Elapsed<=0;
            compactPlacementHint.gameObject.SetActive(showPlacementHint);cue.gameObject.SetActive(!showPlacementHint);
            compactPlacementHint.text=Placement.Editing?(Placement.Mode==PlacementMode.DummyAlignment?GetComponent<EMSDummyCalibration>().Status:Placement.Message):!SceneCleared?"Patient placed. Open Instructor to confirm the scene is clear.":"Scene clear. Begin when the team is ready.";
            if(previouslyEditing&&!Placement.Editing&&Placement.Ready)ClosePanels();
            previouslyEditing=Placement.Editing;
            if(reticle)reticle.enabled=false; // Floor taps preview placement; no screen-space aiming overlay.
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
                int pages=Mathf.Max(1,(Case.Log.Count+1)/2);historyPage=Mathf.Clamp(historyPage,0,pages-1);
                var b=new System.Text.StringBuilder("SESSION TIMELINE     "+(historyPage+1)+" / "+pages+"\n\n");
                for(int i=historyPage*2;i<Mathf.Min(Case.Log.Count,historyPage*2+2);i++)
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
            if(DemoMode){BuildDemoUI();return;}
            MakeShape();
            var g=new GameObject("EMS Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));g.transform.SetParent(transform,false);
            var canvas=g.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=viewCamera;
            ((RectTransform)g.transform).sizeDelta=new Vector2(640,720);
            var sc=g.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;sc.dynamicPixelsPerUnit=2;
            safe=Rect("SafeArea",g.transform,0,0,0,0);safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;
            content=Rect("Layout",safe,0,0,640,720);content.anchorMin=content.anchorMax=new Vector2(.5f,.5f);content.pivot=new Vector2(.5f,.5f);
            if(!FindAnyObjectByType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));

            var top=Panel("Header",16,14,1248,48);
            Label("Brand",top.transform,"FIELDLAB",18,10,160,30,23).fontStyle=FontStyle.Bold;
            banner=Label("Header status",top.transform,"",200,13,660,28,18);
            sessionBadge=Label("Session state",top.transform,"",900,13,326,28,17);sessionBadge.alignment=TextAnchor.MiddleRight;

            // Patient view stays unobstructed until a tool is requested. All eight controls
            // remain in the safe area and drawers can be dismissed with the same Close action.
            string[] names={"Case","Care actions","Instructor","Debrief"};
            for(int i=0;i<4;i++){int page=i;tabs[i]=Button(names[i],content,16+i*157,650,149,()=>OpenPage(page));tabs[i].GetComponent<RectTransform>().sizeDelta=new Vector2(149,54);}
            var vitalsButton=Button("Vitals",content,644,650,149,()=>TogglePanel(observationPanel));
            var alignmentButton=Button("Alignment",content,801,650,149,()=>TogglePanel(setupPanel));
            var graphicsButton=Button("Graphics",content,958,650,149,()=>TogglePanel(graphicsPanel));
            var pauseButton=Button("Pause / resume",content,1115,650,149,()=>{if(Case.Running){Case.Pause();ClosePanels();}else Begin();});
            foreach(var button in new[]{vitalsButton,alignmentButton,graphicsButton,pauseButton})button.GetComponent<RectTransform>().sizeDelta=new Vector2(149,54);

            briefingPage=Panel("Briefing",16,86,340,546);DrawerHeader(briefingPage,"Case briefing",340);
            Label("Case tag",briefingPage.transform,"CASE 01   /   TRAUMA",20,64,300,24,15).color=accent;
            Label("Case title",briefingPage.transform,"Road-rage shooting",20,104,300,80,30).fontStyle=FontStyle.Bold;
            brief=Label("Case briefing",briefingPage.transform,"",20,190,300,270,19);
            Primary(Button("Begin encounter",briefingPage.transform,20,484,300,Begin));

            actionPage=Panel("Actions",16,86,340,546);DrawerHeader(actionPage,"Care actions",340);
            string[] labels={"Scene safety / PPE","Primary survey","Effective bleeding control","Measure vital signs","Obtain history","Airway / breathing support","Recognize shock","Request ALS / medical direction","Reassess patient","Notify receiving hospital","Transport / handoff"};
            for(int i=0;i<labels.Length;i++){var a=(CareAction)i;careButtons[i]=Button(labels[i],actionPage.transform,16,62+i*42,308,()=>RecordAction(a));}

            instructorPage=Panel("Instructor",16,86,340,546);DrawerHeader(instructorPage,"Instructor",340);
            eventTimes=Label("Event timing",instructorPage.transform,"",20,62,300,58,17);
            Button("Scene clear · instructor",instructorPage.transform,16,128,308,()=>{ConfirmSceneClear();ClosePanels();});
            Button("Responsive / distressed",instructorPage.transform,16,174,308,()=>Case.SetPatientState(DemoPatientState.ResponsiveDistressed));
            Button("Less responsive",instructorPage.transform,16,220,308,()=>Case.SetPatientState(DemoPatientState.LessResponsive));
            Button("Instructor improvement",instructorPage.transform,16,266,308,()=>Case.SetPatientState(DemoPatientState.InstructorImprovement));
            Button("Toggle authored timed events",instructorPage.transform,16,312,308,()=>Case.Settings.timedEvents=!Case.Settings.timedEvents);
            Slider("Wound side / position",instructorPage.transform,366,-.18f,.18f,.13f,MoveWound);
            Button("Reset Scenario · keep placement",instructorPage.transform,16,484,308,()=>NewEncounter(Encounter.AcuteTrauma));

            reviewPage=Panel("Review",16,86,340,546);DrawerHeader(reviewPage,"Session review",340);
            report=Label("Debrief",reviewPage.transform,"",20,64,300,350,18);
            Button("View event timeline",reviewPage.transform,16,438,308,()=>{ClosePanels();historyPanel.SetActive(true);historyPage=Mathf.Max(0,(Case.Log.Count-1)/2);historyPanel.transform.SetAsLastSibling();RefreshContextVisibility();});
            Primary(Button("Export session",reviewPage.transform,16,484,308,ExportReport));

            observationPanel=Panel("Monitor",370,86,540,186);DrawerHeader(observationPanel,"Patient observations",540);
            monitor=Label("Vital snapshot",observationPanel.transform,"",20,68,500,98,20);

            setupPanel=Panel("Placement",924,86,340,546);DrawerHeader(setupPanel,"Placement",340);
            Button("Ground Placement",setupPanel.transform,16,62,150,()=>Placement.SetMode(PlacementMode.GroundPlacement));
            Button("Dummy Alignment",setupPanel.transform,174,62,150,()=>Placement.SetMode(PlacementMode.DummyAlignment));
            status=Label("Tracking",setupPanel.transform,"",20,112,300,110,16);
            previewPlacementButton=Button("Preview at reticle",setupPanel.transform,16,228,308,QuickPreview);
            Slider("Heading",setupPanel.transform,274,0,360,0,v=>Placement.Heading=v);
            placeButton=Button("Place Patient",setupPanel.transform,16,334,308,LockCalibration);Primary(placeButton);
            Button("Reposition",setupPanel.transform,16,380,150,Recalibrate);
            cancelPlacementButton=Button("Cancel",setupPanel.transform,174,380,150,()=>Placement.Cancel());
            Button("Clear placement",setupPanel.transform,16,426,308,()=>Placement.Clear());
            Button("Dummy setup",setupPanel.transform,16,472,308,()=>TogglePanel(dummyPanel));

            dummyPanel=Panel("Dummy adjustments",350,142,580,438);DrawerHeader(dummyPanel,"Dummy adjustments",580);
            Label("Dummy notice",dummyPanel.transform,"Manual fit · verify the trainer dimensions before fitting",20,64,540,44,17);
            Slider("Height (m)",dummyPanel.transform,116,0,1.3f,0,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.Height=v;});
            Slider("Lateral offset (m)",dummyPanel.transform,178,-.5f,.5f,0,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.OffsetX=v;});
            Slider("Longitudinal offset (m)",dummyPanel.transform,240,-.5f,.5f,0,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.OffsetZ=v;});
            Slider("Measured scale only",dummyPanel.transform,302,.8f,1.2f,1,v=>{if(Placement.Mode==PlacementMode.DummyAlignment)Placement.Scale=v;});
            Button("Dummy moved",dummyPanel.transform,300,122,260,()=>{Placement.Clear();ClosePanels();});
            Button("Clear landmark captures",dummyPanel.transform,300,172,260,()=>GetComponent<EMSDummyCalibration>().Clear());
            Button("Back to placement",dummyPanel.transform,300,222,260,()=>TogglePanel(setupPanel));
            Label("Occlusion note",dummyPanel.transform,"Selective dummy occlusion pending",300,286,260,68,17).color=muted;

            reticle=Label("Reticle",content,"+",625,340,30,35,26);reticle.color=new Color(1,1,1,.4f);
            depthStatusObject=Label("Depth status",content,"",24,78,880,24,13).gameObject;depthStatusObject.AddComponent<EMSDepthLabel>();
            contextStrip=Panel("Context strip",16,566,1248,66);var dispatch=contextStrip;
            cue=Label("Dispatch message",dispatch.transform,"",18,10,870,48,18);
            compactPlacementHint=Label("Placement hint",dispatch.transform,"",18,10,870,48,18);
            quickPreviewButton=Button("Preview at reticle",dispatch.transform,900,14,160,QuickPreview);
            quickPlaceButton=Button("Place patient",dispatch.transform,1070,14,160,LockCalibration);Primary(quickPlaceButton);
            quickBeginButton=Button("Begin encounter",dispatch.transform,1000,14,230,Begin);Primary(quickBeginButton);

            graphicsPanel=Panel("Graphics settings",350,142,580,438);DrawerHeader(graphicsPanel,"Graphics & performance",580);
            Button("Performance",graphicsPanel.transform,20,70,168,()=>graphics.Apply(EMSGraphicsPreset.Performance));
            Button("Balanced",graphicsPanel.transform,206,70,168,()=>graphics.Apply(EMSGraphicsPreset.Balanced));
            Button("High",graphicsPanel.transform,392,70,168,()=>graphics.Apply(EMSGraphicsPreset.High));
            graphicsStatus=Label("Graphics details",graphicsPanel.transform,"",20,128,540,238,18);

            sessionResetPanel=Panel("New AR session confirmation",340,276,604,312);
            Label("Reset warning",sessionResetPanel.transform,"Start a new AR session? This clears placement and pauses the encounter. Reset Scenario keeps placement instead.",24,24,550,140,22);
            Button("Keep current session",sessionResetPanel.transform,24,220,260,ClosePanels);
            Button("Clear and start new session",sessionResetPanel.transform,304,220,276,()=>{Placement.NewSession();ClosePanels();});
            Button("New AR session…",graphicsPanel.transform,20,380,260,()=>TogglePanel(sessionResetPanel));
            Button("Bring controls here",graphicsPanel.transform,300,380,260,()=>spatialUI.BringToCamera());

            historyPanel=Panel("Session history",350,86,914,546);DrawerHeader(historyPanel,"Session timeline",914);
            historyText=Label("Timeline",historyPanel.transform,"",24,66,866,404,18);
            Button("Previous",historyPanel.transform,24,488,140,()=>historyPage--);
            Button("Next",historyPanel.transform,176,488,140,()=>historyPage++);
            var recall=Button("Bring controls here",content,0,0,300,()=>spatialUI.BringToCamera());
            stationNavigation=new[]{tabs[0],tabs[1],tabs[2],tabs[3],vitalsButton,alignmentButton,graphicsButton,recall};
            ArrangeStation(top,pauseButton);
            ClosePanels();
            spatialUI=g.AddComponent<EMSWorldInterface>();spatialUI.Initialize(this);
        }

        // Reuse the existing drawers and callbacks on a compact physical station.
        // No phone-viewport anchors or persistent overlay controls remain.
        void ArrangeStation(GameObject header,UnityEngine.UI.Button pauseButton)
        {
            MoveRect(header.transform,16,14,616,76);
            MoveRect(header.transform.Find("Brand"),18,8,122,28);
            header.transform.Find("Brand").GetComponent<UnityEngine.UI.Text>().fontSize=20;
            MoveRect(banner.transform,18,42,430,26);banner.fontSize=17;
            MoveRect(sessionBadge.transform,148,10,290,24);sessionBadge.fontSize=16;
            MoveRect(pauseButton.transform,464,28,152,44);
            var pauseLabel=pauseButton.GetComponentInChildren<UnityEngine.UI.Text>();pauseLabel.resizeTextMinSize=18;pauseLabel.resizeTextMaxSize=20;
            for(int i=0;i<stationNavigation.Length;i++)
            {
                var button=stationNavigation[i];MoveRect(button.transform,16+(i%2)*312,310+(i/2)*72,304,64);
                var label=button.GetComponentInChildren<UnityEngine.UI.Text>();label.resizeTextMinSize=22;label.resizeTextMaxSize=25;
            }
            MoveRect(contextStrip.transform,16,104,616,186);
            MoveRect(cue.transform,20,14,576,100);cue.fontSize=22;
            MoveRect(compactPlacementHint.transform,20,14,576,100);compactPlacementHint.fontSize=22;
            MoveRect(quickPreviewButton.transform,16,132,280,40);MoveRect(quickPlaceButton.transform,312,132,280,40);MoveRect(quickBeginButton.transform,16,132,576,40);
            if(depthStatusObject)MoveRect(depthStatusObject.transform,16,618,616,40);
            foreach(var panel in new[]{briefingPage,actionPage,instructorPage,reviewPage,setupPanel})MoveRect(panel.transform,150,104,340,546);
            MoveRect(dummyPanel.transform,30,124,580,438);MoveRect(graphicsPanel.transform,30,124,580,438);
            MoveRect(sessionResetPanel.transform,18,210,604,312);
            MoveRect(observationPanel.transform,50,104,540,360);MoveRect(monitor.transform,20,68,500,272);
            MoveRect(historyPanel.transform,16,104,608,546);MoveRect(historyText.transform,24,66,560,404);
            MoveRect(historyPanel.transform.Find("Drawer title"),20,16,488,30);MoveRect(historyPanel.transform.Find("Close"),512,12,80,38);
        }
        static void MoveRect(Transform target,float x,float y,float w,float h)
        {var rect=(RectTransform)target;rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
    }
}
