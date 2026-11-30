using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace EMS.Training
{
    [DefaultExecutionOrder(-10000)]
    public partial class EMSTrainingController : MonoBehaviour
    {
        public EMSScenarioProfile scenarioProfile;
        public Transform patient;
        public Transform wound;
        public Collider patientSurface;
        public Camera viewCamera;
        public ARRaycastManager raycasts;
        public ARAnchorManager anchors;
        public GameObject previewEnvironment;
        [NonSerialized] public EMSCase Case = new EMSCase();
        public EMSPlacement Placement {get;private set;}
        public bool Calibrated => Placement && Placement.Ready;
        public bool SceneCleared {get;private set;}
        public bool DesktopPreview => Application.isEditor;
        public string LastExport { get; private set; }
        Text banner, cue, monitor, brief, status, report, eventTimes;
        Text graphicsStatus;
        EMSGraphicsSettings graphics;
        GameObject graphicsPanel;
        RectTransform safe, content;
        GameObject briefingPage, actionPage, instructorPage, reviewPage;
        bool arReady;
        string placement="Scan a flat ground area, then place the patient.";
        Font font;
        AudioSource radio;
        int lastEventCount;
        Color accent=new Color(.32f,.87f,.76f), white=new Color(.91f,.95f,.98f);
        void Awake()
        {
            Case.Profile=scenarioProfile;
            if(scenarioProfile)Case.Settings=JsonUtility.FromJson<ScenarioSettings>(JsonUtility.ToJson(scenarioProfile.timing));
            graphics=gameObject.AddComponent<EMSGraphicsSettings>();
            font=Resources.Load<Font>("Fonts/Atkinson-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var config=Path.Combine(Application.persistentDataPath,"EMS-scenario-settings.json");
            if(File.Exists(config))try { Case.Settings=JsonUtility.FromJson<ScenarioSettings>(File.ReadAllText(config))??new ScenarioSettings();Case.Settings.Validate(); }catch(Exception e){Debug.LogWarning("Settings not loaded: "+e.Message);}
            if(DesktopPreview)
            {
                foreach(var s in FindObjectsByType<ARSession>(FindObjectsSortMode.None))s.enabled=false;
                foreach(var s in FindObjectsByType<ARInputManager>(FindObjectsSortMode.None))s.enabled=false;
                foreach(var s in FindObjectsByType<ARPlaneManager>(FindObjectsSortMode.None))s.enabled=false;
                foreach(var s in FindObjectsByType<ARCameraManager>(FindObjectsSortMode.None))s.enabled=false;
                foreach(var s in FindObjectsByType<ARCameraBackground>(FindObjectsSortMode.None))s.enabled=false;
                foreach(var s in FindObjectsByType<AROcclusionManager>(FindObjectsSortMode.None))s.enabled=false;
                foreach(var s in FindObjectsByType<ARMeshManager>(FindObjectsSortMode.None))s.enabled=false;
                if(raycasts)raycasts.enabled=false;if(anchors)anchors.enabled=false;
                var pose=viewCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();if(pose)pose.enabled=false;
                viewCamera.transform.position=new Vector3(1.15f,1.4f,-1.2f);viewCamera.transform.LookAt(new Vector3(.35f,.3f,.05f));
                if(previewEnvironment)previewEnvironment.SetActive(true);
                placement="Desktop preview. Adjust placement, then Lock calibration. Device AR requires an iPhone build.";
            }
            else {if(previewEnvironment)previewEnvironment.SetActive(false);patient.gameObject.SetActive(false);}
            radio=gameObject.AddComponent<AudioSource>();radio.playOnAwake=false;radio.spatialBlend=0;radio.volume=.15f;
            var audio=new float[8820];for(int i=0;i<audio.Length;i++)audio[i]=Mathf.Sin(2*Mathf.PI*660*i/44100f)*Mathf.Sin(Mathf.PI*i/audio.Length);
            radio.clip=AudioClip.Create("Dispatch cue",audio.Length,1,44100,false);radio.clip.SetData(audio,0);
            var presentation=patient.GetComponent<EMSPatientPresentation>();if(presentation&&presentation.profile&&presentation.profile.dispatch){Destroy(radio.clip);radio.clip=presentation.profile.dispatch;}
            Placement=GetComponent<EMSPlacement>()??gameObject.AddComponent<EMSPlacement>();Placement.Initialize(this);
            BuildUI();ShowPage(0);
        }
        void Update()
        {
            if(radio)radio.volume=.15f*EMSSoundMix.Gain(EMSSoundGroup.Dispatch);
            arReady=Placement && Placement.Ready;
            placement=Placement?Placement.Message:placement;
            if(!arReady&&Case.Running){Case.Pause();placement="Tracking lost. Recheck alignment before resuming.";}
            Case.Tick(Time.unscaledDeltaTime);
            var rigMotion=patient.GetComponent<EMSPatientRigMotion>();if(rigMotion)rigMotion.MotionPaused=!Case.Running;
            var presentation=patient.GetComponent<EMSPatientPresentation>();if(presentation){presentation.MotionPaused=!Case.Running;presentation.BreathsPerMinute=Case.Respirations;if(presentation.State!=Case.PatientState)presentation.SetState(Case.PatientState);}
            var contact=patient.Find("Ground contact shading");if(contact)contact.gameObject.SetActive(Placement.Mode==PlacementMode.GroundPlacement);
            RefreshInterface();
            if(graphicsStatus)graphicsStatus.text="Selected: "+graphics.Preset+"\n"+graphics.Description+"\n\nMeasured: "+graphics.MeasuredFPS.ToString("0")+" FPS"+(DesktopPreview?" (Editor; not an iPhone benchmark)":"")+"\n\nBalanced is the default. Use Performance if the phone stutters or becomes warm. High favors detail and uses more power.";
            if(Case.Log.Count!=lastEventCount){for(int i=lastEventCount;i<Case.Log.Count;i++)if(Case.Log[i].kind=="event"){radio.Play();break;}lastEventCount=Case.Log.Count;}
            if(!DemoMode)
            {
            banner.text=(Case.Encounter==Encounter.AcuteTrauma?"Initial response":"Delayed infection")+"   /   "+TimeSpan.FromSeconds(Case.Elapsed).ToString(@"mm\:ss");
            status.text=(DesktopPreview?"EDITOR PREVIEW":ARSession.state.ToString())+"  /  "+(Calibrated?"PLACED":"SETUP")+"\n"+placement;
            cue.text=Placement.Mode==PlacementMode.DummyAlignment&&Placement.Editing?GetComponent<EMSDummyCalibration>().Status:Case.Cue;
            monitor.text=EMSObservationText.Format(Case);
            brief.text=Case.Brief+"\n\nAssess · Stabilize · Reassess · Handoff";
            eventTimes.text=(Case.Settings.timedEvents?"Timed events ON":"Instructor states · timers OFF")+$"\nCues: {Case.Settings.distractionAt:0}s / {Case.Settings.deteriorationAt:0}s / {Case.Settings.reassessmentAt:0}s";
            var missing=Case.Debrief(); report.text=(missing.Count==0?"All expected actions recorded.":"Not yet recorded\n\n"+System.Text.RegularExpressions.Regex.Replace(string.Join(" · ",missing),"([a-z])([A-Z])","$1 $2"))+"\n\n"+Case.Log.Count+" timeline entries\n"+Case.Observations.Count+" recorded observation snapshots\nReview decisions and treatment response with the instructor.";
            }
            if(wound&&wound.gameObject.activeInHierarchy) {var r=wound.GetComponent<Renderer>();if(r)r.material.color=Case.Encounter==Encounter.DelayedInfection?new Color(.65f,.25f,.08f):Case.BleedingControlled?new Color(.6f,.52f,.5f):new Color(.65f,.03f,.06f);}
            // The interface has physical world dimensions; screen size and camera
            // motion must not resize it or attach it to the phone's viewport.
            content.localScale=Vector3.one;
        }
        public void Place() {Placement.PreviewAt(new Vector2(Screen.width*.5f,Screen.height*.5f));}
        public void LockCalibration() {Placement.Confirm();}
        public void Recalibrate() {Placement.Reposition();}
        public void ConfirmSceneClear() {SceneCleared=true;radio.Play();Case.Record("instructor-event","Scene declared clear by instructor; not sensor-measured.");}
        public void Begin() {if(!Calibrated||!SceneCleared){placement="Place and lock the patient, then have the instructor confirm scene clear.";return;}Case.Start();var presentation=patient.GetComponent<EMSPatientPresentation>();if(presentation)presentation.SetState(Case.PatientState);if(setupPanel)setupPanel.SetActive(false);ShowPage(1);}
        public void RecordAction(CareAction a)
        {
            Case.Act(a);
            if(Case.Complete){ShowPage(3);ExportReport();}
        }
        public void NewEncounter(Encounter e, Dock3Mode mode = Dock3Mode.Practice) {Case.Reset(e,mode);patient.GetComponent<EMSPatientHandling>()?.ClearPose();patient.GetComponent<EMSPatientRigMotion>()?.ResetPlayback();SceneCleared=false;ShowPage(0);}
        public void MoveWound(float x)
        {
            if(Case.Running)return;
            var presentation=patient.GetComponent<EMSPatientPresentation>();if(presentation&&presentation.profile){presentation.WoundX=x;return;}
            if(patientSurface)
            {
                var start=patient.TransformPoint(new Vector3(x,1.5f,wound.localPosition.z));
                if(patientSurface.Raycast(new Ray(start,-patient.up),out var hit,3f))
                {wound.position=hit.point+hit.normal*.004f;wound.rotation=Quaternion.FromToRotation(Vector3.up,hit.normal);}
            }
            else wound.localPosition=new Vector3(x,wound.localPosition.y,wound.localPosition.z);
        }
        public void SaveSettings()
        {
            try {Case.Settings.Validate();File.WriteAllText(Path.Combine(Application.persistentDataPath,"EMS-scenario-settings.json"),JsonUtility.ToJson(Case.Settings,true));placement="Event timing saved on this device.";}catch(Exception e){placement="Save failed: "+e.Message;}
        }
        public void ExportReport()
        {
            try {var r=Case.CreateReport(Application.version);if(DemoMode)r.evidenceType="Interactive demo: simulated live vitals and tap inspections; no measured assessment or instructor-confirmed treatment inferred";LastExport=Path.Combine(Application.persistentDataPath,"EMS-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");File.WriteAllText(LastExport,JsonUtility.ToJson(r,true));placement="Session report saved: "+Path.GetFileName(LastExport);}catch(Exception e){placement="Export failed: "+e.Message;}
        }
    }
}




