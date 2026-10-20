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
        public Transform patient;
        public Transform wound;
        public Collider patientSurface;
        public Camera viewCamera;
        public ARRaycastManager raycasts;
        public ARAnchorManager anchors;
        public GameObject previewEnvironment;
        [NonSerialized] public EMSCase Case = new EMSCase();
        public bool Calibrated { get; private set; }
        public bool DesktopPreview => Application.isEditor;
        public string LastExport { get; private set; }
        Text banner, cue, monitor, brief, status, report, eventTimes;
        Text graphicsStatus;
        EMSGraphicsSettings graphics;
        GameObject graphicsPanel;
        RectTransform safe, content;
        GameObject briefingPage, actionPage, instructorPage, reviewPage;
        readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
        Vector3 basePosition;
        float yaw, elevation;
        bool placing=true, arReady, locking;
        ARAnchor patientAnchor;
        string sample="Vitals not yet measured", placement="Scan a clear floor area. Aim at the floor beside the dummy, then Place.";
        Font font;
        AudioSource radio;
        int lastEventCount;
        Color accent=new Color(.32f,.87f,.76f), white=new Color(.91f,.95f,.98f);
        void Awake()
        {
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
                if(raycasts)raycasts.enabled=false;if(anchors)anchors.enabled=false;
                var pose=viewCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();if(pose)pose.enabled=false;
                viewCamera.transform.position=new Vector3(0,2.6f,-2.6f);viewCamera.transform.LookAt(new Vector3(0,.15f,.35f));
                if(previewEnvironment)previewEnvironment.SetActive(true);
                placement="Desktop preview. Adjust placement, then Lock calibration. Device AR requires an iPhone build.";
            }
            else {if(previewEnvironment)previewEnvironment.SetActive(false);patient.gameObject.SetActive(false);}
            basePosition=patient.position;
            radio=gameObject.AddComponent<AudioSource>();radio.playOnAwake=false;radio.spatialBlend=0;radio.volume=.15f;
            var audio=new float[8820];for(int i=0;i<audio.Length;i++)audio[i]=Mathf.Sin(2*Mathf.PI*660*i/44100f)*Mathf.Sin(Mathf.PI*i/audio.Length);
            radio.clip=AudioClip.Create("Dispatch cue",audio.Length,1,44100,false);radio.clip.SetData(audio,0);
            BuildUI();ShowPage(0);
        }
        void Update()
        {
            arReady=DesktopPreview||ARSession.state==ARSessionState.SessionTracking;
            if(!arReady&&Case.Running){Case.Pause();placement="Tracking lost. Recheck alignment before resuming.";}
            Case.Tick(Time.unscaledDeltaTime);
            RefreshInterface();
            if(graphicsStatus)graphicsStatus.text="Selected: "+graphics.Preset+"\n"+graphics.Description+"\n\nMeasured: "+graphics.MeasuredFPS.ToString("0")+" FPS"+(DesktopPreview?" (Editor; not an iPhone benchmark)":"")+"\n\nBalanced is the default. Use Performance if the phone stutters or becomes warm. High favors detail and uses more power.";
            if(Case.Log.Count!=lastEventCount){for(int i=lastEventCount;i<Case.Log.Count;i++)if(Case.Log[i].kind=="event"){radio.Play();break;}lastEventCount=Case.Log.Count;}
            if(placing&&patient&&patient.gameObject.activeSelf)
            {patient.position=basePosition+Vector3.up*elevation;patient.rotation=Quaternion.Euler(0,yaw,0);}
            banner.text=(Case.Encounter==Encounter.AcuteTrauma?"Initial response":"Delayed infection")+"   /   "+TimeSpan.FromSeconds(Case.Elapsed).ToString(@"mm\:ss");
            status.text=(DesktopPreview?"EDITOR PREVIEW":ARSession.state.ToString())+"  /  "+(Calibrated?"CALIBRATED":"SETUP")+"\n"+placement;
            cue.text=Case.Cue;
            monitor.text=sample;
            brief.text=Case.Brief+"\n\nAssess • Stabilize • Reassess • Handoff";
            eventTimes.text=$"Bystander: {Case.Settings.distractionAt:0}s\nDeterioration: {Case.Settings.deteriorationAt:0}s\nReassessment cue: {Case.Settings.reassessmentAt:0}s";
            var missing=Case.Debrief(); report.text=(missing.Count==0?"All expected actions recorded.":"Not yet recorded\n\n"+System.Text.RegularExpressions.Regex.Replace(string.Join(" · ",missing),"([a-z])([A-Z])","$1 $2"))+"\n\n"+Case.Log.Count+" timeline entries\nReview decisions and treatment response with the instructor.";
            if(wound) {var r=wound.GetComponent<Renderer>();if(r)r.material.color=Case.Encounter==Encounter.DelayedInfection?new Color(.65f,.25f,.08f):Case.BleedingControlled?new Color(.6f,.52f,.5f):new Color(.65f,.03f,.06f);}
            var area=Screen.safeArea;safe.anchorMin=new Vector2(area.x/Screen.width,area.y/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);
            float fit=Mathf.Min(safe.rect.width/1280f,safe.rect.height/720f);
            content.localScale=Vector3.one*fit;
        }
        public void Place()
        {
            if(Calibrated||locking)return;
            if(DesktopPreview){patient.gameObject.SetActive(true);basePosition=Vector3.zero;placement="Preview position set. Adjust height and heading to match the dummy.";return;}
            if(!arReady){placement="Wait for AR tracking. Move the phone slowly in good light.";return;}
            if(raycasts.Raycast(new Vector2(Screen.width*.5f,Screen.height*.5f),hits,TrackableType.PlaneWithinPolygon))
            {
                // Adapted from Unity AR Foundation Samples ARPlaceObject.PlaceObjectAt:
                // use the AR raycast pose to place a single instance. We retain a session anchor on lock.
                basePosition=hits[0].pose.position;patient.position=basePosition;patient.gameObject.SetActive(true);
                placement="Floor position set. Match heading and surface height, then lock.";
            }
            else placement="No detected plane at the center reticle. Scan the floor and try again.";
        }
        public async void LockCalibration()
        {
            if(locking||Calibrated)return;
            if(!patient.gameObject.activeSelf||!arReady){placement="Place the reference model while tracking is ready first.";return;}
            locking=true;
            try
            {
                if(!DesktopPreview)
                {
                    var result=await anchors.TryAddAnchorAsync(new Pose(patient.position,patient.rotation));
                    if(result.status.IsError()){placement="Anchor unavailable. Try placement again.";return;}
                    patientAnchor=result.value;patient.SetParent(patientAnchor.transform,true);
                }
                Calibrated=true;placing=false;placement="Check shoulder and foot alignment. Recalibrate if the dummy moves. Calibration lasts this AR session.";
                Case.Record("calibration","Reference placement locked; manual alignment, not a surface scan.");
            }
            catch(Exception e){placement="Could not anchor: "+e.Message;}
            finally{locking=false;}
        }
        public void Recalibrate()
        {
            if(locking)return;Case.Pause();patient.SetParent(null,true);
            if(patientAnchor){Destroy(patientAnchor.gameObject);patientAnchor=null;}
            basePosition=patient.position-Vector3.up*elevation;Calibrated=false;placing=true;placement="Adjust the reference model and lock again.";
        }
        public void Begin() {if(!Calibrated||!arReady){placement="Calibration and tracking are required before starting.";return;}Case.Start();setupPanel.SetActive(false);ShowPage(1);}
        public void RecordAction(CareAction a)
        {
            bool allowed=Case.Running&&!Case.Complete&&(a==CareAction.Safety||Case.Actions.Contains(CareAction.Safety));Case.Act(a);
            if(allowed&&(a==CareAction.MeasureVitals||a==CareAction.Reassess))sample=$"HR  {Case.Pulse}     BP  {Case.Systolic}/{Case.Diastolic}     RR  {Case.Respirations}/min\nTemp  {Case.Temperature:0.0} C     SpO2  {(Case.Worsened?92:96)}%     Measured at {Case.Elapsed:0}s";
            if(Case.Complete){ShowPage(3);ExportReport();}
        }
        public void NewEncounter(Encounter e) {Case.Reset(e);sample="Vitals not yet measured";ShowPage(0);}
        public void MoveWound(float x)
        {
            if(Case.Running)return;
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
            try {var r=new CaseReport{createdUtc=DateTime.UtcNow.ToString("O"),settings=Case.Settings,entries=Case.Log};LastExport=Path.Combine(Application.persistentDataPath,"EMS-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");File.WriteAllText(LastExport,JsonUtility.ToJson(r,true));placement="Session report saved: "+Path.GetFileName(LastExport);}catch(Exception e){placement="Export failed: "+e.Message;}
        }
    }
}



