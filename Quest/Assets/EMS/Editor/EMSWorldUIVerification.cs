using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EMS.Training;
using UnityEngine;
using UnityEngine.EventSystems;

public static class EMSWorldUIVerification
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static string Run()
    {
        Check(Application.isPlaying,"Run spatial UI checks in Play mode");
        var c=UnityEngine.Object.FindAnyObjectByType<EMSTrainingController>();
        var ui=UnityEngine.Object.FindAnyObjectByType<EMSWorldInterface>();var camera=c.viewCamera;
        var cameraPosition=camera.transform.position;var cameraRotation=camera.transform.rotation;
        float originalFieldOfView=camera.fieldOfView;
        var patientPosition=c.patient.position;var patientRotation=c.patient.rotation;
        try
        {
            c.Place();c.LockCalibration();c.ConfirmSceneClear();c.NewEncounter(Encounter.AcuteTrauma);c.SendMessage("Update");ui.SendMessage("LateUpdate");
            Check(ui.Canvas.renderMode==RenderMode.WorldSpace&&ui.Canvas.worldCamera==camera,"World canvas camera binding missing");
            Check(!ui.transform.IsChildOf(camera.transform),"Station is attached to the camera");
            Check(UnityEngine.Object.FindObjectsByType<Canvas>().All(x=>x.renderMode==RenderMode.WorldSpace),"Screen overlay canvas remains");
            Check(Mathf.Abs(((RectTransform)ui.transform).rect.width*ui.transform.lossyScale.x-EMSWorldInterface.WidthMeters)<.001f,"Station physical width changed");
            var position=ui.transform.position;var rotation=ui.transform.rotation;
            camera.transform.position+=new Vector3(.32f,.1f,.17f);camera.transform.Rotate(0,18,0);ui.SendMessage("LateUpdate");
            Check(Vector3.Distance(position,ui.transform.position)<.0001f&&Quaternion.Angle(rotation,ui.transform.rotation)<.01f,"Camera motion moved the world station");
            var local=c.patient.InverseTransformPoint(ui.transform.position);c.patient.position+=new Vector3(.2f,0,.1f);c.patient.rotation=Quaternion.Euler(0,12,0)*patientRotation;ui.SendMessage("LateUpdate");
            Check(Vector3.Distance(c.patient.TransformPoint(local),ui.transform.position)<.0001f,"Station lost patient anchor registration");
            c.patient.SetPositionAndRotation(patientPosition,patientRotation);ui.SendMessage("LateUpdate");
            c.NewEncounter(Encounter.AcuteTrauma);ui.SendMessage("LateUpdate");
            Check(Vector3.Distance(position,ui.transform.position)<.0001f,"Encounter reset moved the station");

            // Narrow landscape phone projection must still expose the entire station
            // when the learner explicitly calls it back into view.
            camera.fieldOfView=35;ui.BringToCamera();Canvas.ForceUpdateCanvases();
            var corners=new Vector3[4];((RectTransform)ui.transform).GetWorldCorners(corners);
            Check(corners.All(p=>{var v=camera.WorldToViewportPoint(p);return v.z>0&&v.x>0&&v.x<1&&v.y>0&&v.y<1;}),"Summoned station clips outside a narrow camera field of view");
            camera.fieldOfView=originalFieldOfView;

            camera.transform.SetPositionAndRotation(ui.transform.position-ui.transform.forward*1.25f,ui.transform.rotation);
            c.SendMessage("Update");Canvas.ForceUpdateCanvases();
            var layout=ui.transform.Find("SafeArea/Layout");
            var button=layout.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Vitals");
            var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            var pointer=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>()==button,"Projected touch misses the floating Vitals button");
            bool overUI=(bool)typeof(EMSPlacement).GetMethod("OverUI",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c.Placement,new object[]{point});
            Check(overUI,"A floating button tap could pass through to floor placement");
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            Check(layout.Find("Monitor").gameObject.activeSelf,"World-space pointer click did not open observations");
            layout.Find("Monitor/Close").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

            c.ConfirmSceneClear();c.Begin();c.Placement.TrackingForTests=false;c.Placement.SendMessage("Update");ui.SendMessage("LateUpdate");
            Check(!c.Case.Running&&!c.patient.gameObject.activeSelf&&ui.gameObject.activeInHierarchy,"Tracking loss did not preserve recovery controls while pausing/hiding the patient");
            c.Placement.TrackingForTests=true;c.Placement.SendMessage("Update");Check(!c.Case.Running,"Tracking recovery resumed the case automatically");
            return "PASS: world-space canvas and event camera; physical size; camera-independent station; anchor-relative movement; reset stability; narrow field-of-view recall fit; projected pointer hit/click; floor-tap blocking; visible recovery controls; manual resume.";
        }
        finally
        {
            camera.fieldOfView=originalFieldOfView;c.Placement.TrackingForTests=null;c.patient.SetPositionAndRotation(patientPosition,patientRotation);camera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);
            c.Placement.SendMessage("Update");c.NewEncounter(Encounter.AcuteTrauma);ui.SendMessage("LateUpdate");
        }
    }
}
