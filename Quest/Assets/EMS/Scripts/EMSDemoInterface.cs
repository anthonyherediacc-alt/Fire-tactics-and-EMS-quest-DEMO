using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace EMS.Training
{
    public partial class EMSTrainingController
    {
        [Tooltip("Simple patient demo: place, play/pause, simulated vitals and patient taps.")]
        public bool DemoMode = true;
        public bool HeadsetMode;
        public EMSQuestInteraction QuestControls {get;private set;}
        public EMSQuestTools QuestTools {get;private set;}
        public EMSQuestRoom QuestRoom {get;private set;}
        public EMSScenarioAtmosphere Atmosphere {get;private set;}
        public EMSPatientVoice PatientVoice {get;private set;}
        public EMSQuestAudio QuestAudio {get;private set;}
        GameObject roomDrawer;
        TextMeshProUGUI roomStatus,roomButtonLabel,depthModeLabel;
        EMSDepthOcclusion questDepth;
        UnityEngine.UI.Button scanRoomButton,cancelRepositionButton;
        UnityEngine.UI.Button paceButton;
        TextMeshProUGUI paceLabel;
        public EMSPracticeEnvironment PracticeEnvironment {get;private set;}
        TMP_FontAsset demoFont;
        TextMeshProUGUI demoState, demoMessage, demoButtonLabel, demoDepth;
        Transform demoReadings;
        EMSCapabilities demoCapabilities;
        readonly TextMeshProUGUI[] demoUnits = new TextMeshProUGUI[4];
        readonly TextMeshProUGUI[] demoValues = new TextMeshProUGUI[4];
        UnityEngine.UI.Button demoButton;
        EMSStationRecall stationRecall;
        EMSPatientInteraction patientInteraction;
        bool demoBusy;
        string interactionMessage;
        float interactionExpires;
        public bool StationInputBlocked => (stationRecall && stationRecall.InputBlocked) || (QuestControls && QuestControls.InputBlocked);
        public string DemoInteraction => interactionMessage;
        static readonly Color DemoPaper = new Color32(240,244,249,250);
        static readonly Color DemoInk = new Color32(28,34,43,255);
        static readonly Color DemoBlue = new Color32(20,100,220,255);
        static readonly Color DemoMuted = new Color32(87,99,116,255);

        TextMeshProUGUI DemoLabel(string name, Transform parent, string text, float x,float y,float w,float h,float size,Color color)
        {
            var label=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font=demoFont; label.fontSize=size; label.color=color; label.text=text;
            label.raycastTarget=false; label.enableAutoSizing=false; label.richText=false;
            label.textWrappingMode=TextWrappingModes.Normal; label.overflowMode=TextOverflowModes.Truncate;
            return label;
        }
        void DemoPlane(string name,Transform parent,float x,float y,float w,float h,Color color)
        {
            var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<EMSRoundedImage>();image.Radius=name=="Reading plane"?30:12;
            image.color=color;image.raycastTarget=name=="Reading plane";
        }
        void BuildDemoUI()
        {
            demoFont=Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF") ?? TMP_Settings.defaultFontAsset;
            var root=new GameObject("EMS Canvas",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
            root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=viewCamera;
            ((RectTransform)root.transform).sizeDelta=new Vector2(640,360);
            var scaler=root.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
            safe=Rect("SafeArea",root.transform,0,0,0,0);safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;
            content=Rect("Layout",safe,0,0,640,360);content.anchorMin=content.anchorMax=new Vector2(.5f,.5f);content.pivot=new Vector2(.5f,.5f);if(HeadsetMode)content.anchoredPosition=new Vector2(0,30);
            if(!FindAnyObjectByType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            demoReadings=Rect("Readings layout",content,0,0,640,HeadsetMode?420:360);
            DemoPlane("Reading plane",demoReadings,0,0,640,HeadsetMode?420:360,DemoPaper);
            DemoLabel("Brand",demoReadings,"Fieldlab",34,20,228,34,26,DemoInk).fontStyle=FontStyles.Bold;
            demoState=DemoLabel("Demo state",demoReadings,"PLACE PATIENT",310,22,294,30,20,DemoBlue);
            demoState.alignment=TextAlignmentOptions.TopRight;
            DemoPlane("Section seam",demoReadings,34,64,572,1,new Color32(201,205,198,255));
            DemoLabel("Vitals source",demoReadings,HeadsetMode?"SIMULATED READINGS / LAST ASSESSED":"SIMULATED VITALS",34,82,572,26,17,DemoMuted);
            string[] titles={"HR","BP","RR","SpO2"};
            string[] units={"bpm","mmHg","breaths/min","%"};
            for(int i=0;i<4;i++)
            {
                float x=34+i*146;
                DemoLabel("Vital label "+i,demoReadings,titles[i],x,115,134,24,18,DemoMuted);
                demoValues[i]=DemoLabel("Vital value "+i,demoReadings,"—",x,140,134,42,32,DemoInk);
                demoValues[i].fontStyle=FontStyles.Bold;
                demoUnits[i]=DemoLabel("Vital unit "+i,demoReadings,units[i],x,184,134,30,HeadsetMode?13:16,DemoMuted);
            }
            var buttonRect=Rect("Demo play",content,34,220,572,58);
            var buttonImage=buttonRect.gameObject.AddComponent<EMSRoundedImage>();buttonImage.Radius=20;buttonImage.color=DemoBlue;
            demoButton=buttonRect.gameObject.AddComponent<UnityEngine.UI.Button>();demoButton.targetGraphic=buttonImage;
            demoButton.onClick.AddListener(DemoPrimaryAction);
            var colors=demoButton.colors;colors.highlightedColor=new Color(.91f,.95f,1);colors.pressedColor=new Color(.72f,.82f,.94f);colors.disabledColor=new Color(.62f,.66f,.70f,1);demoButton.colors=colors;
            demoButtonLabel=DemoLabel("Label",buttonRect,"Place patient",10,10,552,38,25,Color.white);
            demoButtonLabel.alignment=TextAlignmentOptions.Center;
            demoMessage=DemoLabel("Patient interaction",demoReadings,"Tap the patient to inspect.",34,286,572,50,19,DemoInk);
            demoDepth=DemoLabel("Placement source",demoReadings,"",34,337,572,18,12,DemoMuted);
            spatialUI=root.AddComponent<EMSWorldInterface>();spatialUI.Initialize(this);
            stationRecall=root.AddComponent<EMSStationRecall>();stationRecall.Initialize(this,spatialUI);
            patientInteraction=gameObject.AddComponent<EMSPatientInteraction>();patientInteraction.Initialize(this);
            if(HeadsetMode){QuestAudio=gameObject.AddComponent<EMSQuestAudio>();QuestAudio.Initialize(this);stationRecall.enabled=false;QuestRoom=gameObject.AddComponent<EMSQuestRoom>();QuestRoom.Initialize(this);QuestControls=gameObject.AddComponent<EMSQuestInteraction>();QuestControls.Initialize(this,spatialUI);QuestTools=gameObject.AddComponent<EMSQuestTools>();QuestTools.Initialize(this,spatialUI);BuildRoomControls();gameObject.AddComponent<EMSQuestDiagnostics>();}
            if(HeadsetMode){Atmosphere=gameObject.AddComponent<EMSScenarioAtmosphere>();Atmosphere.Initialize(this);}
            if(HeadsetMode){PatientVoice=gameObject.AddComponent<EMSPatientVoice>();PatientVoice.Initialize(this);}
        }
        UnityEngine.UI.Button RoomButton(string name,Transform parent,string text,float x,float y,float w,UnityEngine.Events.UnityAction action,float height=38)
        {
            var rect=Rect(name,parent,x,y,w,height);var image=rect.gameObject.AddComponent<EMSRoundedImage>();image.Radius=19;image.color=EMSUIStyle.Secondary;
            var button=rect.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;EMSUIStyle.Button(button);button.onClick.AddListener(action);
            DemoLabel("Label",rect,text,8,3,w-16,height-6,18,DemoInk).alignment=TextAlignmentOptions.Center;return button;
        }
        void BuildRoomControls()
        {
            PracticeEnvironment=gameObject.AddComponent<EMSPracticeEnvironment>();PracticeEnvironment.Initialize(this);
            questDepth=viewCamera.GetComponent<EMSDepthOcclusion>();
            var toggle=RoomButton("Room setup",content,"Setup",34,370,105,()=>ShowRoom(!roomDrawer.activeSelf));roomButtonLabel=toggle.GetComponentInChildren<TextMeshProUGUI>();
            BuildDock3Controls();
            roomDrawer=Rect("Room setup drawer",content,24,74,592,282).gameObject;
            var surface=roomDrawer.AddComponent<EMSRoundedImage>();surface.color=new Color32(240,244,249,255);surface.Radius=16;
            DemoLabel("Room title",roomDrawer.transform,"Room & practice",10,6,550,32,24,DemoInk).fontStyle=FontStyles.Bold;
            roomStatus=DemoLabel("Room status",roomDrawer.transform,"",10,41,550,61,15,DemoInk);
            roomStatus.enableAutoSizing=true;roomStatus.fontSizeMin=12;roomStatus.fontSizeMax=15;
            paceButton=RoomButton("Deterioration pace",roomDrawer.transform,"",10,106,550,CyclePace);paceLabel=paceButton.GetComponentInChildren<TextMeshProUGUI>();
            scanRoomButton=RoomButton("Scan room",roomDrawer.transform,"Scan / rescan room",10,151,550,()=>QuestRoom.ScanRoom());
            RoomButton("Reposition patient",roomDrawer.transform,"Reposition patient",10,195,268,()=>{QuestControls.SuspendInput();Placement.Reposition();ShowRoom(false);});
            cancelRepositionButton=RoomButton("Keep placement",roomDrawer.transform,"Keep placement",292,195,268,()=>{Placement.Cancel();ShowRoom(false);});
            if(questDepth)
            {
                var depthButton=RoomButton("Depth mode",roomDrawer.transform,"Hands / objects: Soft",10,239,550,()=>questDepth.CycleMode());
                depthModeLabel=depthButton.GetComponentInChildren<TextMeshProUGUI>();
            }
            roomDrawer.SetActive(false);
        }
        void ShowRoom(bool show)
        {
            if(show) missionDrawer.SetActive(false);
            roomDrawer.SetActive(show);roomButtonLabel.text=show?"Back":"Setup";
            if(show){Case.Pause();if(QuestTools)QuestTools.Cancel("Room setup opened");}
        }
        public bool SetDeteriorationWindow(float seconds)
        {
            if(Case.Running||Case.Elapsed>0||float.IsNaN(seconds)||float.IsInfinity(seconds))return false;
            Case.Settings.timeToCritical=Mathf.Clamp(seconds,30,600);SaveSettings();return true;
        }
        void CyclePace()
        {
            float[] options={30,60,120,180,300,600};float next=options[0];
            foreach(var value in options)if(value>Case.Settings.timeToCritical+.1f){next=value;break;}
            SetDeteriorationWindow(next);
        }
        async void Start()
        {
            if(!DemoMode||!DesktopPreview)return;
            // Unity Play previews the actual animated patient immediately. Device AR
            // still requires an explicit placement and Play press.
            await System.Threading.Tasks.Task.Yield();
            if(!this||!Application.isPlaying)return;
            Placement.PreviewAt(new Vector2(Screen.width*.5f,Screen.height*.5f));
            if(await Placement.ConfirmAsync())StartDemoEncounter();
        }
        public async void DemoPrimaryAction()
        {
            if(!DemoMode||demoBusy)return;
            if(!Placement.HasPlacement||Placement.Editing)
            {
                if(!Placement.CanPlace)return;
                demoBusy=true;
                try { await Placement.ConfirmAsync(); }
                finally { demoBusy=false; }
                return;
            }
            if(!Calibrated)return;
            if(Case.Running){Case.Pause();return;}
            if(Case.Complete)NewEncounter(Encounter.AcuteTrauma,Case.Dock3.Mode);
            StartDemoEncounter();
        }
        void StartDemoEncounter()
        {
            if(!DemoMode||!Calibrated||Case.Running)return;
            if(QuestAudio)QuestAudio.RestoreOutput();
            if(roomDrawer&&roomDrawer.activeSelf)ShowRoom(false);
            Case.Record("demo-control","Interactive preview started. No instructor scene-clear or treatment confirmation inferred.");
            Case.Start();interactionMessage=null;
        }
        void RefreshDemoUI()
        {
            if(!demoButton)return;
            if(HeadsetMode) RefreshDock3Controls();
            if(QuestRoom&&roomDrawer&&roomDrawer.activeSelf)
            {
                paceButton.interactable=Case.Elapsed<=0&&!Case.Running;
                paceLabel.text="Time to critical: "+TimeSpan.FromSeconds(Case.Settings.timeToCritical).ToString(@"m\:ss")+(Case.Elapsed>0?" · locked":" · tap to change");
                roomStatus.text=QuestRoom.Message+"\n"+(string.IsNullOrEmpty(PracticeEnvironment.Message)?PracticeEnvironment.Boundary.Status:PracticeEnvironment.Message);
                if(questDepth)
                {
                    depthModeLabel.text="Hands / objects: "+(questDepth.Mode==UnityEngine.XR.ARFoundation.AROcclusionShaderMode.SoftOcclusion?"Soft":questDepth.Mode==UnityEngine.XR.ARFoundation.AROcclusionShaderMode.HardOcclusion?"Hard":"Off");
                }
                scanRoomButton.interactable=!QuestRoom.Busy&&!Placement.Busy;cancelRepositionButton.interactable=Placement.HasPlacement&&Placement.Editing&&!Placement.Busy;
            }
            bool placing=!Placement.HasPlacement||Placement.Editing;
            bool tracking=!placing&&!Calibrated;
            demoButtonLabel.text=placing?"Place patient":tracking?"Reacquiring floor…":Case.Running?"Pause":Case.Complete?"Play again":"Play";
            if(Case.Dock3.Active&&!Case.Running&&!Case.Complete&&!placing&&!tracking)demoButtonLabel.text="Resume";
            demoButton.interactable=!demoBusy&&!Placement.Busy&&(placing?Placement.CanPlace:Calibrated);
            if(!demoReadings.gameObject.activeSelf)return;
            demoState.text=placing?(Placement.ValidPreview?"FLOOR POINT FOUND":HeadsetMode?"POINT AT THE FLOOR":"SCAN THE FLOOR"):tracking?"TRACKING LIMITED":Case.Complete?"DEMO FINISHED":Case.Running?"PLAYING  "+TimeSpan.FromSeconds(Case.Elapsed).ToString(@"mm\:ss"):"PAUSED";
            bool showVitals=Placement.HasPlacement;
            if(HeadsetMode&&QuestTools)for(int i=0;i<4;i++){demoValues[i].text=showVitals?QuestTools.Value(i):"—";demoUnits[i].text=QuestTools.UnitAndTime(i);}
            else
            {
                demoValues[0].text=showVitals?Case.Pulse.ToString(CultureInfo.InvariantCulture):"—";
                demoValues[1].text=showVitals?Case.Systolic+"/"+Case.Diastolic:"—";
                demoValues[2].text=showVitals?Case.Respirations.ToString(CultureInfo.InvariantCulture):"—";
                demoValues[3].text=showVitals?Case.Saturation.ToString(CultureInfo.InvariantCulture):"—";
            }
            if(placing)demoMessage.text=Placement.ValidPreview?HeadsetMode?Placement.Message:Placement.MeasurementText+". "+(Placement.Fits?"Check clear space, then Place.":"Body area partly scanned; visually check clear floor."):HeadsetMode&&QuestControls?QuestControls.FloorMessage:Placement.Message;
            else if(tracking)demoMessage.text="Motion paused. Rescan the original area, then press Play.";
            else if(HeadsetMode&&QuestTools)demoMessage.text=QuestTools.Message;
            else if(!string.IsNullOrEmpty(interactionMessage)&&Time.unscaledTime<interactionExpires)demoMessage.text=interactionMessage;
            else if(HeadsetMode)demoMessage.text=Case.Running?"Reach for a limb or a tool.":"Position the limbs, then press Play.";
            else demoMessage.text=Case.Running?"Tap head, chest, arm or injured thigh to inspect.":"Press Play to animate the patient. Tap to inspect.";
            if(Case.Dock3.Active&&!placing&&!tracking){demoMessage.text=Case.Dock3.Objective;demoState.text=Case.Complete?"MISSION COMPLETE":"STATION 3  /  "+Case.Dock3.Lead.ToString().ToUpperInvariant();}
            bool handsOnly=HeadsetMode&&QuestControls&&QuestControls.BareHandsActive;
            if(handsOnly)demoDepth.text=placing?"AIM AT THE FLOOR · PINCH TO PLACE":"Close your hand to grab · Pinch to select";
            else if(placing&&!HeadsetMode&&!Placement.ValidPreview)
            {
                if(!demoCapabilities)demoCapabilities=FindFirstObjectByType<EMSCapabilities>();
                demoDepth.text=demoCapabilities?demoCapabilities.Status:"Checking floor detection";
            }
            else demoDepth.text=HeadsetMode&&placing?"INDEX TRIGGER TO PLACE · THUMBSTICK TO TURN":placing?Placement.SurfaceSource:(HeadsetMode?"Trigger to use · Side grip to move panels · B/Y recall":"Hold two fingers still to recall controls · keyboard R");
        }
        public void InspectDemoPatient(EMSPatientRegion region)
        {
            if(!DemoMode||!Calibrated||Placement.Editing||!Case.Dock3.Bedside)return;
            if(region==EMSPatientRegion.Wound)ReactToPatientContact(EMSDemoReaction.WoundStartle);
            else if(region==EMSPatientRegion.Head&&PatientVoice)PatientVoice.Greet();
            if(HeadsetMode&&QuestTools){QuestTools.Inspect(region);return;}
            switch(region)
            {
                case EMSPatientRegion.Head:
                    interactionMessage=Case.PatientState==DemoPatientState.LessResponsive?"Response: reduced responsiveness (scripted).":"Response: awake and distressed (scripted).";break;
                case EMSPatientRegion.Chest:
                    interactionMessage="Breathing: "+Case.Respirations+"/min, simulated. Watch chest movement.";break;
                case EMSPatientRegion.Arm:
                    interactionMessage="Pulse: "+Case.Pulse+" bpm, simulated. No sensor measurement.";break;
                case EMSPatientRegion.Wound:
                    interactionMessage=Case.BleedingControlled?"Thigh wound: bleeding control recorded in this demo.":"Thigh wound selected. Visible injury is an authored training cue.";break;
                default: interactionMessage="Patient selected. Tap head, chest, arm or injured thigh.";break;
            }
            interactionExpires=Time.unscaledTime+7;
            Case.Record("demo-inspection",region+" selected; authored preview information, not a measured assessment.");
        }
        public bool ReactToPatientContact(EMSDemoReaction kind)
        {
            if(!DemoMode||!Calibrated||!Case.Running||Placement.Editing||StationInputBlocked)return false;
            var motion=patient.GetComponent<EMSPatientRigMotion>();
            if(!motion||!motion.TryReact(kind))return false;
            if(PatientVoice&&kind!=EMSDemoReaction.LimbMovement)PatientVoice.React();
            Case.Record("demo-patient-reaction",kind+"; authored patient response.");
            return true;
        }
    }
}
