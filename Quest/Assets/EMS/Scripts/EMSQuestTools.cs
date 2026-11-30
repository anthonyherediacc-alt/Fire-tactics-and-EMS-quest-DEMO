using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace EMS.Training
{
    public enum EMSAssessmentTool { Inspect, Stethoscope, PulseOximeter, BloodPressureCuff, Penlight }
    public sealed class EMSAssessmentTarget:MonoBehaviour
    {
        public EMSAssessmentTool Tool;
        public Transform Bone;
        public Vector3 PatientOffset;
    }
    [Serializable] public sealed class EMSToolReading
    {
        [SerializeField] string tool,utc,note,interactionMethod,targetId;
        [SerializeField] int encounterNumber,pulse,systolic,diastolic,respirations,saturation;
        [SerializeField] float seconds;
        [SerializeField] bool hasPulse,hasBloodPressure,hasRespirations,hasSaturation;
        public string Tool=>tool;
        public string Note=>note;
        public string InteractionMethod=>interactionMethod;
        public string TargetId=>targetId;
        public string RecordedUtc=>utc;
        public int EncounterNumber=>encounterNumber;
        public float Seconds=>seconds;
        public int Pulse=>pulse;
        public int Systolic=>systolic;
        public int Diastolic=>diastolic;
        public int Respirations=>respirations;
        public int Saturation=>saturation;
        public bool HasPulse=>hasPulse;
        public bool HasBloodPressure=>hasBloodPressure;
        public bool HasRespirations=>hasRespirations;
        public bool HasSaturation=>hasSaturation;
        public EMSToolReading(EMSAssessmentTool selected,EMSCase scenario,string site=null,string method=null)
        {
            tool=selected.ToString();utc=DateTime.UtcNow.ToString("O");encounterNumber=scenario.EncounterNumber;seconds=scenario.Elapsed;
            interactionMethod=selected==EMSAssessmentTool.Stethoscope?"controller-held-virtual-contact":selected==EMSAssessmentTool.Penlight?"controller-held-light":"assisted-ray";
            if(method!=null)interactionMethod=method;
            targetId=site??(selected==EMSAssessmentTool.Stethoscope?"demo-anterior-chest-v1":"demo-"+tool);
            hasPulse=selected==EMSAssessmentTool.PulseOximeter||selected==EMSAssessmentTool.Stethoscope;
            hasBloodPressure=selected==EMSAssessmentTool.BloodPressureCuff;
            hasRespirations=selected==EMSAssessmentTool.Stethoscope;hasSaturation=selected==EMSAssessmentTool.PulseOximeter;
            if(hasPulse)pulse=scenario.Pulse;if(hasBloodPressure){systolic=scenario.Systolic;diastolic=scenario.Diastolic;}
            if(hasRespirations)respirations=scenario.Respirations;if(hasSaturation)saturation=scenario.Saturation;
            note=selected==EMSAssessmentTool.Penlight?"Visual eye inspection only. Pupil response is not authored in this case.":"Authored case values captured by virtual demo equipment; not sensor-measured or a technique assessment.";
        }
    }
    [DefaultExecutionOrder(300)]
    public sealed class EMSQuestTools:MonoBehaviour
    {
        [Serializable] sealed class SessionReport {public string schemaVersion="quest-tools-1.2",evidenceType="Virtual assessment demo; no measured clinical technique";public CaseReport scenario;public List<EMSToolReading> toolReadings;}
        readonly List<EMSToolReading> readings=new List<EMSToolReading>();
        readonly List<EMSAssessmentTarget> targets=new List<EMSAssessmentTarget>();
        readonly List<Material> materials=new List<Material>();
        readonly Dictionary<EMSAssessmentTool,Button> buttons=new Dictionary<EMSAssessmentTool,Button>();
        EMSTrainingController owner;
        EMSWorldInterface station;
        Canvas palette;
        TextMeshProUGUI instructions;
        TextMeshProUGUI reviewText,reviewButtonLabel;
        GameObject newPracticeButton;
        public bool ReviewOpen {get;private set;}
        TMP_FontAsset font;
        Transform visual,heldBy;
        EMSInstrumentDisplay instrument;
        EMSStethoscopeTether tether;
        EMSCuffFit cuff;
        EMSAssessmentTarget attached;
        AudioSource sound;
        AudioSource uiSound;
        AudioClip selectSound,acceptedSound;
        public bool UISoundEnabled => EMSSoundMix.Gain(EMSSoundGroup.Interface)>0;
        public EMSSoundMenu SoundMenu {get;private set;}
        public EMSTeamPartner Partner {get;private set;}
        public EMSCrewVoice CrewVoice {get;private set;}
        RectTransform teamPage;TextMeshProUGUI teamStatus;Button confirmVoice;
        AudioClip generatedAudio;
        float remaining,showUntil;
        int encounter=-1;
        Vector3 paletteOffset;
        Quaternion paletteRotation;
        bool docked;
        bool controllerValid;
        bool assistedListening;
        public bool StethoscopeReachAssist {get;private set;}=true;
        public bool AssistedListening=>assistedListening;
        public bool ListeningAudioActive=>sound&&sound.isPlaying&&(physicalListening||(Busy&&Selected==EMSAssessmentTool.Stethoscope));
        public void SetReachAssist(bool enabled){Cancel("Reach mode changed");StethoscopeReachAssist=enabled;}
        LineRenderer contactGuide;
        const float PaletteWidth=.54f;
        public EMSAssessmentTool Selected {get;private set;}
        public bool Busy {get;private set;}
        public string Message {get;private set;}="Select a tool, point at the patient, then press trigger.";
        public IReadOnlyList<EMSToolReading> Readings=>readings;
        public IReadOnlyList<EMSAssessmentTarget> Targets=>targets;
        public EMSPhysicalStation Physical {get;private set;}
        bool physicalListening;
        int physicalCuePulse,physicalCueRespirations;
        public Canvas Palette=>palette;
        public EMSPanelHandle MoveHandle {get;private set;}
        public Transform ToolVisual=>visual;
        public Vector3 ChestpieceTip=>visual?visual.TransformPoint(new Vector3(0,-.002f,0)):Vector3.zero;
        public Vector3 PenlightOrigin=>visual?visual.TransformPoint(new Vector3(0,0,.022f)):Vector3.zero;
        public bool ControllerValid=>controllerValid&&heldBy;
        public string LastReport {get;private set;}
        public void Initialize(EMSTrainingController controller,EMSWorldInterface panel)
        {
            owner=controller;station=panel;font=Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF");
            sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;sound.volume=.72f;sound.priority=20;
            BuildPalette();
            uiSound=palette.gameObject.AddComponent<AudioSource>();uiSound.playOnAwake=false;uiSound.spatialBlend=1;uiSound.volume=.12f;uiSound.minDistance=.5f;uiSound.maxDistance=4;
            selectSound=Resources.Load<AudioClip>("Audio/UISelect");acceptedSound=Resources.Load<AudioClip>("Audio/UIAccepted");
            BuildTargets();Select(EMSAssessmentTool.Inspect);
            Physical=gameObject.AddComponent<EMSPhysicalStation>();Physical.Initialize(owner);
            Partner=gameObject.AddComponent<EMSTeamPartner>();Partner.Initialize(owner);CrewVoice=gameObject.AddComponent<EMSCrewVoice>();
            gameObject.AddComponent<EMSWoundFlow>().Initialize(owner);
        }
        static string Name(EMSAssessmentTool tool)=>tool==EMSAssessmentTool.PulseOximeter?"Pulse oximeter":tool==EMSAssessmentTool.BloodPressureCuff?"Blood-pressure cuff":tool.ToString();
        static string Site(EMSAssessmentTool tool)=>tool==EMSAssessmentTool.Stethoscope?"chest":tool==EMSAssessmentTool.PulseOximeter?"index finger":tool==EMSAssessmentTool.BloodPressureCuff?"upper arm":"eyes";
        RectTransform Rect(string name,Transform parent,float x,float y,float width,float height)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);return r;
        }
        TextMeshProUGUI Label(Transform parent,string text,float x,float y,float width,float height,float size,Color color)
        {
            var t=Rect("Label",parent,x,y,width,height).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;
            t.enableAutoSizing=false;t.color=color;t.richText=false;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;
        }
        Button TeamButton(Transform parent,string name,float x,float y,float w,UnityEngine.Events.UnityAction action)
        {
            var r=Rect(name,parent,x,y,w,44);var fill=r.gameObject.AddComponent<EMSRoundedImage>();fill.color=EMSUIStyle.Blue;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=fill;Label(r,name,10,5,w-20,34,18,Color.white);b.onClick.AddListener(action);return b;
        }
        void MakeTeamPage(RectTransform root)
        {
            TeamButton(root,"Team",374,16,142,()=>{if(ReviewOpen)SetReview(false);teamPage.gameObject.SetActive(true);});
            teamPage=Rect("Crew orders",root,0,0,540,552);
            var bg=teamPage.gameObject.AddComponent<EMSRoundedImage>();bg.color=EMSUIStyle.Surface;bg.Radius=28;
            Label(teamPage,"Partner orders",24,20,315,45,26,Color.black);
            TeamButton(teamPage,"Back",374,16,142,()=>{teamPage.gameObject.SetActive(false);CrewVoice.Clear();});
            teamStatus=Label(teamPage,"",24,85,492,90,20,Color.black);
            int row=0;
            foreach(EMSOrder order in new[]{EMSOrder.Pulse,EMSOrder.Breathing,EMSOrder.Gauze}){
                var chosen=order;TeamButton(teamPage,EMSTeamPartner.NameOf(chosen),24,180+row++*55,492,()=>{CrewVoice.Clear();Partner.Request(chosen,"menu");});
            }
            TeamButton(teamPage,"Speak order",24,365,238,()=>{if(owner.Case.Running)CrewVoice.Begin();});
            confirmVoice=TeamButton(teamPage,"Confirm order",278,365,238,()=>{if(Partner.Request(CrewVoice.Candidate,"confirmed voice"))CrewVoice.Clear();});
            TeamButton(teamPage,"Cancel assignment",24,435,492,()=>{CrewVoice.Clear();Partner.Cancel();});
            teamPage.gameObject.SetActive(false);
        }
        void BuildPalette()
        {
            var go=new GameObject("Quest assessment tools",typeof(Canvas),typeof(CanvasScaler),typeof(TrackedDeviceGraphicRaycaster));
            palette=go.GetComponent<Canvas>();palette.renderMode=RenderMode.WorldSpace;palette.worldCamera=owner.viewCamera;
            var r=(RectTransform)go.transform;r.sizeDelta=new Vector2(540,616);r.localScale=Vector3.one*.001f;
            var paper=Rect("Tool tray",r,0,0,540,616).gameObject.AddComponent<EMSRoundedImage>();paper.Radius=30;paper.color=EMSUIStyle.Surface;
            Label(r,"Equipment",24,18,492,34,26,new Color32(24,36,38,255)).fontStyle=FontStyles.Bold;
            Label(r,"Pick up tools from the tray.",24,55,492,23,15,new Color32(79,96,100,255));
            int i=0;
            foreach(EMSAssessmentTool tool in Enum.GetValues(typeof(EMSAssessmentTool)))
            {
                var row=Rect(Name(tool),r,24,91+i++*54,492,46);
                var fill=row.gameObject.AddComponent<EMSRoundedImage>();var button=row.gameObject.AddComponent<Button>();button.targetGraphic=fill;EMSUIStyle.Button(button);
                Label(row,tool==EMSAssessmentTool.Inspect?"Bring tray closer":"Return "+Name(tool).ToLowerInvariant()+" to tray",16,8,460,32,24,Color.white);
                var selection=tool;button.onClick.AddListener(()=>Select(selection));buttons.Add(tool,button);
            }
            instructions=Label(r,"Pick up equipment from the tray.",24,370,492,75,18,new Color32(24,36,38,255));
            var mute=Rect("UI sound toggle",r,24,464,232,30);var fillMute=mute.gameObject.AddComponent<EMSRoundedImage>();fillMute.color=EMSUIStyle.Muted;
            var toggle=mute.gameObject.AddComponent<UnityEngine.UI.Button>();toggle.targetGraphic=fillMute;
            Label(mute,"Sound mix",10,2,212,27,18,Color.white);
            SoundMenu=go.AddComponent<EMSSoundMenu>();SoundMenu.Initialize(r);
            toggle.onClick.AddListener(SoundMenu.Toggle);
            var review=Rect("Practice review",r,272,464,244,30);var reviewFill=review.gameObject.AddComponent<EMSRoundedImage>();reviewFill.color=EMSUIStyle.Blue;
            var reviewButton=review.gameObject.AddComponent<UnityEngine.UI.Button>();reviewButton.targetGraphic=reviewFill;
            reviewButtonLabel=Label(review,"Pause & review",10,2,224,27,18,Color.white);reviewButton.onClick.AddListener(()=>SetReview(!ReviewOpen));
            reviewText=Label(r,"",24,95,492,320,17.5f,new Color32(24,36,38,255));reviewText.name="Practice observations";reviewText.gameObject.SetActive(false);
            var restart=Rect("New practice",r,24,423,492,30);var restartFill=restart.gameObject.AddComponent<EMSRoundedImage>();restartFill.color=EMSUIStyle.Muted;
            var restartButton=restart.gameObject.AddComponent<UnityEngine.UI.Button>();restartButton.targetGraphic=restartFill;Label(restart,"New practice",10,2,472,27,18,Color.white);
            restartButton.onClick.AddListener(()=>{cNewPractice();});newPracticeButton=restart.gameObject;newPracticeButton.SetActive(false);
            var stress=Rect("Scene intensity",r,24,510,232,32);var stressFill=stress.gameObject.AddComponent<EMSRoundedImage>();stressFill.color=EMSUIStyle.Muted;
            var stressButton=stress.gameObject.AddComponent<Button>();stressButton.targetGraphic=stressFill;var stressLabel=Label(stress,"Scene: High",10,2,212,28,18,Color.white);
            stressButton.onClick.AddListener(()=>{if(owner.Atmosphere){owner.Atmosphere.CycleIntensity();stressLabel.text="Scene: "+owner.Atmosphere.Level;}});
            var reach=Rect("Reach assist",r,272,510,244,32);var reachFill=reach.gameObject.AddComponent<EMSRoundedImage>();reachFill.color=EMSUIStyle.Muted;
            var reachButton=reach.gameObject.AddComponent<Button>();reachButton.targetGraphic=reachFill;var reachLabel=Label(reach,"Reach assist: On",10,2,224,28,18,Color.white);
            reachButton.onClick.AddListener(()=>{SetReachAssist(!StethoscopeReachAssist);reachLabel.text="Reach assist: "+(StethoscopeReachAssist?"On":"Off");});
            MakeTeamPage(r);
            MoveHandle=EMSPanelHandle.Create(palette,24,562,492,RememberPalette);
            foreach(var button in go.GetComponentsInChildren<UnityEngine.UI.Button>(true))EMSUIStyle.Button(button);
            go.SetActive(false);
        }
        void cNewPractice(){Cancel("New practice");owner.NewEncounter(Encounter.AcuteTrauma);SetReview(false);Message="New practice ready. Press Play to begin.";showUntil=Time.unscaledTime+4;}
        public void SetReview(bool open)
        {
            ReviewOpen=open;if(open){Cancel("Practice review opened");owner.Case.Pause();SaveReport();}
            foreach(var pair in buttons)pair.Value.gameObject.SetActive(!open);
            instructions.gameObject.SetActive(!open);reviewText.gameObject.SetActive(open);newPracticeButton.SetActive(open);reviewButtonLabel.text=open?"Back to tools":"Pause & review";
            if(!open){Message="Press Play when ready to continue.";showUntil=Time.unscaledTime+3;}
        }
        string ReviewSummary()
        {
            var current=readings.Where(r=>r.EncounterNumber==owner.Case.EncounterNumber).ToList();
            var text=new System.Text.StringBuilder("PRACTICE REVIEW / SIMULATED\n\n");
            text.Append(current.Count).Append(" observations · no clinical score\n\n");
            if(Partner&&Partner.Reports>0)text.Append("Partner reports · ").Append(Partner.Reports).Append(" · ").Append(Partner.LastReport).Append('\n');
            var bag=Physical?Physical.BagMask:null;
            if(bag&&bag.WithRise+bag.WithoutRise>0)
                text.Append("Bag squeezes · chest rise ").Append(bag.WithRise).Append(" · little or none ").Append(bag.WithoutRise).Append('\n');
            else if(current.Count==0)text.Append("No observations recorded yet.\nUse the tools, then return here.\n");
            foreach(var r in current.Skip(Mathf.Max(0,current.Count-4)))
            {
                text.Append(TimeSpan.FromSeconds(r.Seconds).ToString(@"mm\:ss")).Append("  ").Append(r.Tool=="BloodPressureCuff"?"BP cuff":r.Tool=="PulseOximeter"?"Pulse ox":r.Tool).Append(" · ");
                text.Append(r.HasBloodPressure?$"BP {r.Systolic}/{r.Diastolic}":r.HasSaturation?$"SpO2 {r.Saturation}% · pulse {r.Pulse}":r.HasRespirations?$"Pulse {r.Pulse} · RR {r.Respirations}":"Visual inspection only").Append('\n');
            }
            text.Append("\n").Append(current.Count>4?"Latest 4 shown; full history in JSON.\n":"History retains earlier values.\n");
            text.Append(owner.Case.Log.Count(e=>e.kind=="virtual-tool-interrupted")).Append(" interrupted attempts in session.\nResume with Play or start a new practice.");return text.ToString();
        }
        void BuildTargets()
        {
            var bones=owner.patient.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>bones.FirstOrDefault(t=>t.name==name);
            void Target(EMSAssessmentTool tool,string name,float radius,Vector3 offset)
            {
                var bone=Bone(name);if(!bone){Debug.LogError("Missing assessment bone: "+name);return;}
                var go=new GameObject(Name(tool)+" demo target");go.transform.SetParent(owner.patient,false);
                var target=go.AddComponent<EMSAssessmentTarget>();target.Tool=tool;target.Bone=bone;target.PatientOffset=offset;
                var collider=go.AddComponent<SphereCollider>();collider.isTrigger=true;collider.radius=radius;targets.Add(target);
            }
            // Supplied mesh sampled at this point: shirt was 5.32 cm above the old target.
            // Model-specific authored placement, not an anatomical measurement of a user.
            if(Bone("Chestpiece contact"))Target(EMSAssessmentTool.Stethoscope,"Chestpiece contact",.12f,Vector3.zero);
            else Target(EMSAssessmentTool.Stethoscope,"spine02",.12f,new Vector3(-.055f,.18f,.045f));
            Target(EMSAssessmentTool.PulseOximeter,"finger2-2.L",.055f,new Vector3(0,.015f,0));
            Target(EMSAssessmentTool.PulseOximeter,"finger2-2.R",.055f,new Vector3(0,.015f,0));
            Target(EMSAssessmentTool.BloodPressureCuff,"upperarm02.L",.085f,new Vector3(0,.025f,0));
            Target(EMSAssessmentTool.BloodPressureCuff,"upperarm02.R",.085f,new Vector3(0,.025f,0));
            Target(EMSAssessmentTool.Penlight,"eye.L",.04f,new Vector3(0,.008f,0));
            Target(EMSAssessmentTool.Penlight,"eye.R",.04f,new Vector3(0,.008f,0));
        }
        public void Select(EMSAssessmentTool tool)
        {
            if(Physical){Selected=tool;if(tool==EMSAssessmentTool.Inspect)Physical.BringTrayWithinReach();else Physical.Recall(tool);Message=Physical.Hint;return;}
            Feedback(selectSound);
            Cancel();Selected=tool;attached=null;
            if(visual)Destroy(visual.gameObject);foreach(var material in materials)if(material)Destroy(material);materials.Clear();visual=tool==EMSAssessmentTool.Inspect?null:CreateModel(tool).transform;
            instrument=visual?visual.GetComponentInChildren<EMSInstrumentDisplay>():null;
            tether=visual?visual.GetComponent<EMSStethoscopeTether>():null;if(tether)tether.Bind(owner.viewCamera.transform,owner.patient);
            cuff=visual?visual.GetComponent<EMSCuffFit>():null;
            foreach(var pair in buttons)
            {
                pair.Value.image.color=pair.Key==tool?EMSUIStyle.Blue:EMSUIStyle.Secondary;
                pair.Value.GetComponentInChildren<TextMeshProUGUI>().color=pair.Key==tool?Color.white:EMSUIStyle.Ink;
                pair.Value.GetComponentInChildren<TextMeshProUGUI>().text=Name(pair.Key)+(pair.Key==tool?"  · selected":"");
            }
            showUntil=0;
            Message=tool==EMSAssessmentTool.Inspect?"Point and trigger to inspect. Touch the wound for a demo reaction.":tool==EMSAssessmentTool.Stethoscope?(StethoscopeReachAssist?"Aim at the chest ring and tap trigger. Reach assist aligns the disc.":"Move the disc onto the chest ring, tap trigger, then keep it there."):tool==EMSAssessmentTool.Penlight?"Bring the light near one eye, aim its beam, then tap trigger.":"Use "+Name(tool).ToLowerInvariant()+" on the "+Site(tool)+" (demo target).";
            instructions.text=Message;
        }
        public void SetHeldRay(Transform controller)
        {
            if(heldBy!=controller&&Busy){Cancel();Message="Hand changed. Position the tool and tap trigger again.";}
            heldBy=controller;
        }
        public void SetControllerValidity(bool valid)
        {
            controllerValid=valid;
            if(!valid&&Busy){Cancel();Message="Controller tracking lost. Reposition and tap trigger again.";}
        }
        void PositionHeldTool()
        {
            if(!visual||!heldBy)return;
            if(assistedListening&&attached){visual.SetPositionAndRotation(attached.transform.position+owner.patient.up*.002f,owner.patient.rotation);return;}
            if(Selected==EMSAssessmentTool.Stethoscope)
                visual.SetPositionAndRotation(heldBy.TransformPoint(new Vector3(0,-.045f,.16f)),heldBy.rotation*Quaternion.Euler(-90,0,0));
            else if(Selected==EMSAssessmentTool.Penlight)
                visual.SetPositionAndRotation(heldBy.TransformPoint(new Vector3(0,-.035f,.12f)),heldBy.rotation);
        }
        // These are forgiving prototype affordances, not validated pupil-exam technique.
        // Pin the selected eye during an attempt; moving to the other eye requires a new trigger.
        public bool TryEyeIllumination(bool retaining,out EMSAssessmentTarget target,out string reason)
        {
            target=null;reason="Controller tracking unavailable.";
            if(!ControllerValid||!visual)return false;
            PositionHeldTool();UpdateTargets();Physics.SyncTransforms();
            var origin=PenlightOrigin;float best=-1,second=-1;
            foreach(var candidate in targets)
            {
                if(!candidate||candidate.Tool!=EMSAssessmentTool.Penlight||(retaining&&candidate!=attached))continue;
                var delta=candidate.transform.position-origin;float distance=delta.magnitude;
                if(distance<(retaining?.045f:.06f)||distance>(retaining?.40f:.35f))continue;
                float alignment=Vector3.Dot(visual.forward,delta/distance);
                if(alignment<Mathf.Cos(13*Mathf.Deg2Rad))continue;
                if(Vector3.Dot(-delta/distance,candidate.Bone.up)<.35f)continue;
                if(Physics.Raycast(origin,delta/distance,distance-.01f,~0,QueryTriggerInteraction.Ignore))continue;
                if(alignment>best){second=best;best=alignment;target=candidate;}
                else second=Mathf.Max(second,alignment);
            }
            if(!retaining&&second>=0&&Mathf.Acos(Mathf.Clamp(second,-1,1))-Mathf.Acos(Mathf.Clamp(best,-1,1))<2*Mathf.Deg2Rad)
            {target=null;reason="Aim at one eye rather than between both eyes.";return false;}
            if(!target){reason=retaining?"Keep the beam on the same eye, nearby and unobstructed.":"Bring the light near one eye and point its beam at the eye.";return false;}
            reason="Beam aligned with "+(target.Bone.name.EndsWith(".L")?"left":"right")+" eye. Tap trigger and hold steady.";return true;
        }
        public bool TryChestContact(bool retaining,out EMSAssessmentTarget target,out string reason)
        {
            target=null;reason="Controller tracking unavailable.";
            if(!ControllerValid||!visual)return false;
            PositionHeldTool();UpdateTargets();
            target=targets.FirstOrDefault(t=>t.Tool==EMSAssessmentTool.Stethoscope);
            if(!target){reason="Chest target unavailable.";return false;}
            var delta=ChestpieceTip-target.transform.position;var normal=owner.patient.up;
            float depth=Vector3.Dot(delta,normal),radial=Vector3.ProjectOnPlane(delta,normal).magnitude;
            // Technical affordances only: shallow volume, never the entire torso sphere.
            if(Mathf.Abs(depth)>(retaining?.030f:.022f)||radial>(retaining?.10f:.085f))
            {reason="Move the chestpiece disc onto the chest ring.";return false;}
            if(Vector3.Dot(visual.up,normal)<Mathf.Cos((retaining?45:35)*Mathf.Deg2Rad))
            {reason="Turn the flat face of the disc toward the chest.";return false;}
            if(tether&&!tether.ReachesHead(retaining))
            {reason="Move closer so the virtual tubing can reach your ears.";return false;}
            var segment=ChestpieceTip-heldBy.position;
            foreach(var hit in Physics.RaycastAll(heldBy.position,segment.normalized,segment.magnitude,~0,QueryTriggerInteraction.Ignore))
                if(!hit.collider.GetComponent<EMSPatientTapTarget>())
                {reason="An obstruction blocks the chestpiece.";return false;}
            reason="Chestpiece aligned. Tap trigger and keep it here for the demo cue.";return true;
        }
        public bool Use(Ray ray)
        {
            if(Physical)return false;
            if(Selected==EMSAssessmentTool.Inspect||Busy||ReviewOpen)return false;
            if(!owner.Calibrated||!owner.Case.Running||owner.Placement.Editing||owner.StationInputBlocked){Message="Place the patient and press Play before using tools.";return false;}
            Physics.SyncTransforms();
            EMSAssessmentTarget target=null;
            assistedListening=false;attached=null;
            if(Selected==EMSAssessmentTool.Stethoscope)
            {
                if(!TryChestContact(false,out target,out var reason))
                {
                    target=StethoscopeReachAssist?AssistedChestTarget(ray):null;
                    if(!target){Message=reason;ReactToRejectedContact(ray,true);return false;}
                    assistedListening=true;
                }
            }
            else if(Selected==EMSAssessmentTool.Penlight)
            {
                if(!TryEyeIllumination(false,out target,out var reason)){Message=reason;showUntil=Time.unscaledTime+2;ReactToRejectedContact(ray,true);return false;}
            }
            else foreach(var hit in Physics.RaycastAll(ray,6,~0,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance))
            {
                var candidate=hit.collider.GetComponent<EMSAssessmentTarget>();
                if(candidate){if(candidate.Tool==Selected){target=candidate;break;}continue;}
                if(hit.collider.GetComponent<EMSPatientTapTarget>())continue;
                break; // Do not select equipment targets through room collision geometry.
            }
            if(!target){Message="Aim the "+Name(Selected).ToLowerInvariant()+" at the "+Site(Selected)+".";ReactToRejectedContact(ray,false);return false;}
            attached=target;Busy=true;remaining=Selected==EMSAssessmentTool.BloodPressureCuff?4:Selected==EMSAssessmentTool.Penlight?1.2f:3;
            if(assistedListening)remaining=8; // Give the wearer time to hear several heart and breath cycles.
            if(instrument)instrument.Acquiring();
            if(cuff)cuff.Attach(target,owner.patient);
            if(Selected==EMSAssessmentTool.Stethoscope)PlayRateCue();
            else Feedback(acceptedSound); // Accepted input, never clinical success; do not mask listening.
            owner.Case.Record("virtual-tool-start",Selected+" at "+Site(Selected)+(Selected==EMSAssessmentTool.Stethoscope?(assistedListening?"; assisted ray":"; controller-held virtual contact"):Selected==EMSAssessmentTool.Penlight?"; controller-held light at "+target.Bone.name:"; assisted ray")+"; shortened demonstration timing, not validated technique.");
            return true;
        }
        EMSAssessmentTarget AssistedChestTarget(Ray ray)
        {
            if(!ControllerValid)return null;
            foreach(var hit in Physics.RaycastAll(ray,3,~0,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance))
            {
                var candidate=hit.collider.GetComponent<EMSAssessmentTarget>();
                if(candidate&&candidate.Tool==EMSAssessmentTool.Stethoscope&&Vector3.Distance(candidate.transform.position,owner.viewCamera.transform.position)<2.5f)return candidate;
                if(!hit.collider.isTrigger&&!hit.transform.IsChildOf(owner.patient))break;
            }
            return null;
        }
        public void Inspect(EMSPatientRegion region)
        {
            Message=region==EMSPatientRegion.Wound?(owner.Case.Running?"Ouch! Wound touched — exaggerated demo reaction.":"Wound selected. Press Play, then touch it for a demo reaction."):region==EMSPatientRegion.Head?(owner.Case.PatientState==DemoPatientState.LessResponsive?"Response: reduced responsiveness (scripted).":"Response: awake and distressed (scripted)."):
                region==EMSPatientRegion.Chest?"Observe chest movement; select a tool to obtain a reading.":
                region==EMSPatientRegion.Arm?"Select the cuff or pulse oximeter for a recorded reading.":"Injury selected. Appearance is an authored training cue.";
            owner.Case.Record("quest-inspection",region+" inspected; no clinical measurement or treatment inferred.");
        }
        void ReactToRejectedContact(Ray ray,bool heldTool)
        {
            EMSPatientRegion region;
            if(heldTool)
            {
                // A distant ray or a mis-aimed light is not physical contact.
                // This authored small wound volume is only a virtual demo affordance.
                if(!ControllerValid||!owner.wound)return;
                var tip=Selected==EMSAssessmentTool.Stethoscope?ChestpieceTip:PenlightOrigin;
                if(Vector3.Distance(tip,owner.wound.position)>.055f)return;
                region=EMSPatientRegion.Wound;
            }
            else
            {
                var interaction=owner.GetComponent<EMSPatientInteraction>();
                if(!interaction||!interaction.TryFindPatient(ray,6,out region,out _,out _))return;
            }
            if(owner.ReactToPatientContact(region==EMSPatientRegion.Wound?EMSDemoReaction.WoundStartle:EMSDemoReaction.WrongToolContact))
            {Message="Ouch! Try the tool's indicated site. Exaggerated demo reaction.";showUntil=Time.unscaledTime+2;}
        }
        public string Value(int index)
        {
            var r=Latest(index);if(r==null)return "—";
            return index==0?r.Pulse.ToString(CultureInfo.InvariantCulture):index==1?r.Systolic+"/"+r.Diastolic:index==2?r.Respirations.ToString(CultureInfo.InvariantCulture):r.Saturation.ToString(CultureInfo.InvariantCulture);
        }
        EMSToolReading Latest(int index)=>readings.LastOrDefault(r=>r.EncounterNumber==owner.Case.EncounterNumber&&(index==0?r.HasPulse:index==1?r.HasBloodPressure:index==2?r.HasRespirations:r.HasSaturation));
        public string UnitAndTime(int index)
        {
            var unit=new[]{"bpm","mmHg","breaths/min","%"}[index];var r=Latest(index);
            return unit+(r==null?"": " @"+TimeSpan.FromSeconds(r.Seconds).ToString(@"mm\:ss"));
        }
        void LateUpdate()
        {
            if(sound)sound.volume=.72f*EMSSoundMix.Gain(EMSSoundGroup.Listening);
            if(uiSound)uiSound.volume=.12f*EMSSoundMix.Gain(EMSSoundGroup.Interface);
            if(!owner)return;
            if(ReviewOpen&&owner.Case.Running)SetReview(false);
            UpdateTargets();PositionHeldTool();
            if(encounter!=owner.Case.EncounterNumber){encounter=owner.Case.EncounterNumber;Cancel();attached=null;Message="Select a tool to obtain this encounter's simulated readings.";}
            bool available=owner.Placement.HasPlacement&&owner.Calibrated;
            palette.gameObject.SetActive(available&&owner.Case.Dock3.Bedside);
            if(available&&!docked){Dock();docked=true;}
            if(available&&docked&&(!MoveHandle||!MoveHandle.Moving)){palette.transform.SetPositionAndRotation(owner.patient.TransformPoint(paletteOffset),owner.patient.rotation*paletteRotation);}
            if(!available||!owner.Case.Running){if(CrewVoice&&(CrewVoice.Listening||CrewVoice.Candidate!=EMSOrder.None))CrewVoice.Clear();}
            if(teamPage.gameObject.activeInHierarchy&&Partner){
                teamStatus.text=!owner.Case.Running?"Press Play to assign a task.":!string.IsNullOrEmpty(CrewVoice.Status)?CrewVoice.Status:Partner.Message;
                confirmVoice.interactable=owner.Case.Running&&CrewVoice.Candidate!=EMSOrder.None&&Partner.Order==EMSOrder.None;
            }
            if(Physical){Message=Physical.Hint+"\n"+(Partner&&Partner.LastReport.Length>0?Partner.Message:owner.Case.Trauma.State.ToString());instructions.text=Message;if(ReviewOpen)reviewText.text=ReviewSummary();return;}
            if(Busy)
            {
                if(!available||!owner.Case.Running||owner.StationInputBlocked){Cancel("Pause, tracking or input interruption");Message="Reading interrupted. Use the tool again when ready.";}
                else if(assistedListening&&(!ControllerValid||!attached||Vector3.Distance(attached.transform.position,owner.viewCamera.transform.position)>2.5f))
                {Cancel("Reach-assist tracking or range lost");Message="Listening stopped. Aim at the chest and tap trigger again.";}
                else if(Selected==EMSAssessmentTool.Stethoscope&&!assistedListening&&!TryChestContact(true,out _,out var reason))
                {Cancel(reason);Message="Listening stopped. "+reason;showUntil=Time.unscaledTime+2;}
                else if(Selected==EMSAssessmentTool.Penlight&&!TryEyeIllumination(true,out _,out var lightReason))
                {Cancel(lightReason);Message="Inspection stopped. "+lightReason;showUntil=Time.unscaledTime+2;}
                else
                {
                    remaining-=Time.unscaledDeltaTime;Message=Selected==EMSAssessmentTool.Stethoscope?(assistedListening?"Reach assist · ":"")+"Listening: synthetic heart + breath · "+Mathf.Max(0,remaining).ToString("0.0")+"s":Name(Selected)+" · "+Mathf.Max(0,remaining).ToString("0.0")+"s demo reading";
                    if(remaining<=0)Complete();
                }
            }
            if(visual)
            {
                bool direct=Selected==EMSAssessmentTool.Stethoscope||Selected==EMSAssessmentTool.Penlight;
                visual.gameObject.SetActive(available&&(!direct||ControllerValid));
                if(direct)PositionHeldTool();
                else if(attached)
                {
                    var rotation=owner.patient.rotation;
                    var position=attached.transform.position;
                    if(Selected==EMSAssessmentTool.BloodPressureCuff&&attached.Bone.childCount>0)
                    {var pose=EMSCuffFit.ArmPose(attached,owner.patient);position=pose.position;rotation=pose.rotation;}
                    if(Selected==EMSAssessmentTool.PulseOximeter&&attached.Bone.childCount>0)
                    {
                        var axis=(attached.Bone.GetChild(0).position-attached.Bone.position).normalized;
                        var up=Vector3.ProjectOnPlane(owner.patient.up,axis).normalized;
                        rotation=Quaternion.LookRotation(axis,up);position=attached.Bone.position+axis*.004f-up*.007f;
                    }
                    visual.SetPositionAndRotation(position,rotation);
                }
                else if(heldBy)visual.SetPositionAndRotation(heldBy.TransformPoint(new Vector3(0,-.045f,.16f)),heldBy.rotation);
                if(!Busy&&attached&&Time.unscaledTime>showUntil){attached=null;if(cuff)cuff.Detach();}
                if(Selected==EMSAssessmentTool.Penlight)
                {
                    var light=visual.GetComponentInChildren<Light>();if(light)light.enabled=available&&ControllerValid&&owner.Case.Running&&!ReviewOpen&&!owner.StationInputBlocked;
                    if(!Busy&&available&&owner.Case.Running&&!ReviewOpen&&!owner.StationInputBlocked&&Time.unscaledTime>showUntil)
                    {TryEyeIllumination(false,out _,out var hint);Message=hint;}
                }
            }
            bool guideVisible=available&&owner.Case.Running&&!ReviewOpen&&Selected==EMSAssessmentTool.Stethoscope&&!owner.StationInputBlocked;
            if(!contactGuide)
            {
                var target=targets.FirstOrDefault(t=>t.Tool==EMSAssessmentTool.Stethoscope);
                if(target){var go=new GameObject("Guided virtual listening zone");go.transform.SetParent(target.transform,false);contactGuide=go.AddComponent<LineRenderer>();
                    contactGuide.sharedMaterial=Resources.Load<Material>("Materials/QuestRay");contactGuide.useWorldSpace=false;contactGuide.loop=true;contactGuide.widthMultiplier=.0025f;contactGuide.positionCount=48;
                    for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;contactGuide.SetPosition(i,new Vector3(Mathf.Sin(a)*.085f,0,Mathf.Cos(a)*.085f));}}
            }
            if(contactGuide)
            {
                contactGuide.gameObject.SetActive(guideVisible);contactGuide.transform.rotation=owner.patient.rotation;
                if(guideVisible){bool aligned=TryChestContact(Busy,out _,out var hint);contactGuide.startColor=contactGuide.endColor=aligned?new Color(.15f,.55f,1):new Color(1,.65f,.15f);
                    if(!Busy&&Time.unscaledTime>showUntil)Message=StethoscopeReachAssist?"Aim at the chest ring and tap trigger to hear the heart + breath demo.":hint;}
            }
            instructions.text=Message;
            if(ReviewOpen)reviewText.text=ReviewSummary();
        }
        void UpdateTargets(){foreach(var target in targets)if(target&&target.Bone)target.transform.position=target.Bone.position+owner.patient.TransformVector(target.PatientOffset);}
        void Complete()
        {
            Busy=false;sound.Stop();showUntil=Time.unscaledTime+5;
            var reading=new EMSToolReading(Selected,owner.Case,Selected==EMSAssessmentTool.Penlight&&attached?"demo-"+attached.Bone.name+"-v1":null,assistedListening?"assisted-ray":null);readings.Add(reading);
            if(reading.HasPulse||reading.HasBloodPressure||reading.HasRespirations||reading.HasSaturation)owner.Case.Dock3.Reassess();
            if(instrument)instrument.Complete(reading);
            string time=TimeSpan.FromSeconds(reading.Seconds).ToString(@"mm\:ss");
            Message=Selected==EMSAssessmentTool.PulseOximeter?$"SpO2 {reading.Saturation}% · pulse {reading.Pulse} bpm @{time} (simulated).":
                Selected==EMSAssessmentTool.BloodPressureCuff?$"BP {reading.Systolic}/{reading.Diastolic} mmHg @{time} (simulated).":
                Selected==EMSAssessmentTool.Stethoscope?$"Pulse {reading.Pulse} · RR {reading.Respirations} @{time}. Synthetic rate cue.":
                "Eye illuminated. Pupil response is not authored in this case.";
            owner.Case.Record("virtual-tool-reading",JsonUtility.ToJson(reading));
            SaveReport();
        }
        public EMSToolReading RecordPhysicalReading(EMSAssessmentTool type,string target,string method)
        {
            var reading=new EMSToolReading(type,owner.Case,target,method);readings.Add(reading);
            if(reading.HasPulse||reading.HasBloodPressure||reading.HasRespirations||reading.HasSaturation)owner.Case.Dock3.Reassess();
            owner.Case.Record("virtual-tool-reading",JsonUtility.ToJson(reading));SaveReport();return reading;
        }
        public void SetPhysicalListening(bool value)
        {
            if(!value){if(physicalListening&&sound)sound.Stop();physicalListening=false;return;}
            if(!physicalListening||!sound.isPlaying||physicalCuePulse!=owner.Case.Pulse||physicalCueRespirations!=owner.Case.Respirations){PlayRateCue();sound.loop=true;physicalListening=true;physicalCuePulse=owner.Case.Pulse;physicalCueRespirations=owner.Case.Respirations;}
        }
        public void Cancel(string reason="Tool canceled"){if(Busy&&owner)owner.Case.Record("virtual-tool-interrupted",Selected+": "+reason+"; no completed observation.");if(instrument){if(Busy)instrument.Interrupted();else instrument.Ready();}Busy=false;assistedListening=false;if(sound)sound.Stop();attached=null;if(cuff)cuff.Detach();}
        void Feedback(AudioClip clip){if(UISoundEnabled&&uiSound&&clip)uiSound.PlayOneShot(clip);}
        void SaveReport()
        {
            try{LastReport=Path.Combine(Application.persistentDataPath,"EMS-Quest-latest.json");File.WriteAllText(LastReport,JsonUtility.ToJson(new SessionReport{scenario=owner.Case.CreateReport(Application.version),toolReadings=new List<EMSToolReading>(readings)},true));}
            catch(Exception e){Debug.LogWarning("Quest tool report: "+e.Message);}
        }
        void Dock()
        {
            var offset=owner.patient.InverseTransformPoint(station.transform.position);
            // Leave the table and upright radio accessible beneath the panel.
            palette.transform.SetPositionAndRotation(owner.patient.TransformPoint(new Vector3(offset.x>0?-.85f:.85f,1.35f,.20f)),station.transform.rotation);
            RememberPalette();
        }
        void RememberPalette(){if(!owner||!owner.patient||!palette)return;paletteOffset=owner.patient.InverseTransformPoint(palette.transform.position);paletteRotation=Quaternion.Inverse(owner.patient.rotation)*palette.transform.rotation;}
        public void RecallPanels()
        {
            if(Physical)Physical.ReturnLooseTools();
            var camera=owner.viewCamera;float tangent=Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
            float distance=Mathf.Max(1.2f,1.4f/(2*tangent*camera.aspect)*1.2f,.45f/(2*tangent)*1.2f);
            var center=camera.transform.position+camera.transform.forward*distance;
            var facing=camera.transform.rotation;
            station.SetExternalPose(center+camera.transform.right*(PaletteWidth*.5f+.04f),facing);
            palette.transform.SetPositionAndRotation(center-camera.transform.right*(station.PhysicalWidth*.5f+.04f),facing);
            RememberPalette();docked=true;
        }
        void OnDisable(){Cancel("Tools disabled");if(MoveHandle)MoveHandle.EndMove();}
        void OnDestroy(){if(palette)Destroy(palette.gameObject);if(visual)Destroy(visual.gameObject);foreach(var t in targets)if(t)Destroy(t.gameObject);foreach(var m in materials)if(m)Destroy(m);if(generatedAudio)Destroy(generatedAudio);}
        // Reference-informed, original prototype geometry; no borrowed commercial assets.
        GameObject CreateModel(EMSAssessmentTool tool)=>EMSQuestToolModels.Create(tool,materials);
        void PlayRateCue()
        {
            if(generatedAudio)Destroy(generatedAudio);
            const int rate=22050;var data=new float[rate*10];float bpm=owner.Case.Pulse,rr=owner.Case.Respirations;var noise=new System.Random(17);float low=0,high=0,peak=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,beat=(t*bpm/60)%1;
                float tone=Mathf.Sin(t*2*Mathf.PI*85)+.5f*Mathf.Sin(t*2*Mathf.PI*170)+.2f*Mathf.Sin(t*2*Mathf.PI*255);
                float thump=(Mathf.Exp(-beat*26)+.65f*Mathf.Exp(-Mathf.Abs(beat-.26f)*42))*tone;
                float n=(float)noise.NextDouble()*2-1;low+=.30f*(n-low);high+=.07f*(n-high);
                float cycle=(t*rr/60)%1;float breath=cycle<.44f?Mathf.Sin(cycle/.44f*Mathf.PI):.55f*Mathf.Sin((cycle-.44f)/.56f*Mathf.PI);
                float fade=Mathf.Clamp01(t/.06f)*Mathf.Clamp01((10-t)/.12f);
                data[i]=(.36f*thump+.85f*(low-high)*breath)*fade;peak=Mathf.Max(peak,Mathf.Abs(data[i]));
            }
            for(int i=0;i<data.Length;i++)data[i]*=.82f/Mathf.Max(.01f,peak);
            generatedAudio=AudioClip.Create("Synthetic heart and breath demonstration",data.Length,1,rate,false);generatedAudio.SetData(data,0);sound.clip=generatedAudio;sound.Play();
        }
    }
}
