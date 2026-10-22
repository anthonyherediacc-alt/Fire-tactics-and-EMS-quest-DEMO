using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EMS.Training;
using UnityEngine;
using UnityEngine.EventSystems;

// Executes actual runtime button callbacks. Intended for the disposable Editor Play session.
public static class EMSInterfaceVerification
{
    static readonly string[] DrawerNames={"Briefing","Actions","Instructor","Review","Monitor","Placement",
        "Dummy adjustments","Graphics settings","New AR session confirmation","Session history"};
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static Transform Panel(Transform layout,string name)=>layout.Cast<Transform>().Single(t=>t.name==name&&!t.GetComponent<UnityEngine.UI.Button>());
    static UnityEngine.UI.Button Button(Transform parent,string name)=>parent.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name==name);
    static void Tap(Transform parent,string name)
    {
        var b=Button(parent,name);Check(b.gameObject.activeInHierarchy&&b.interactable,"Unavailable button: "+name);b.onClick.Invoke();
    }
    static void CheckCollapsed(Transform layout)
    {
        foreach(var name in DrawerNames)Check(!Panel(layout,name).gameObject.activeSelf,"Drawer remains open: "+name);
        Canvas.ForceUpdateCanvases();
        var hits=new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,layout.TransformPoint(Vector3.zero))},hits);
        Check(!hits.Any(h=>h.module is UnityEngine.UI.GraphicRaycaster),"Collapsed UI intercepts the patient-view center");
    }
    static void CheckButtonBounds(Transform layout)
    {
        var corners=new Vector3[4];
        foreach(var button in layout.GetComponentsInChildren<UnityEngine.UI.Button>(false))
        {
            var rect=button.GetComponent<RectTransform>();Check(rect.rect.width>0&&rect.rect.height>0,"Zero-size button: "+button.name);
            rect.GetWorldCorners(corners);
            foreach(var corner in corners){var q=layout.InverseTransformPoint(corner);Check(q.x>=-640.1f&&q.x<=640.1f&&q.y>=-360.1f&&q.y<=360.1f,"Button outside 1280x720 layout: "+button.name);}
        }
    }
    public static async Task<string> Run()
    {
        Check(Application.isPlaying,"Run in Editor Play mode");
        var c=UnityEngine.Object.FindFirstObjectByType<EMSTrainingController>();Check(c,"EMS controller missing");
        var p=c.Placement;
        var canvas=GameObject.Find("EMS Canvas");Check(canvas,"Runtime canvas missing");
        var layout=canvas.transform.Find("SafeArea/Layout");Check(layout,"Runtime layout missing");
        var passed=new List<string>();
        try
        {
            p.Clear();p.SetMode(PlacementMode.GroundPlacement);c.NewEncounter(Encounter.AcuteTrauma);c.SendMessage("Update");
            CheckCollapsed(layout);CheckButtonBounds(layout);
            c.Begin();Check(!c.Case.Running,"Begin bypassed placement gate");
            passed.Add("Default setup keeps drawers closed and patient-view center available");

            p.PreviewAt(Vector2.zero);p.SendMessage("Update");Check(await p.ConfirmAsync(),"Desktop placement failed");c.SendMessage("Update");
            var position=c.patient.position;var rotation=c.patient.rotation;var parent=c.patient.parent;
            Action assertPlacement=()=>Check(p.Ready&&c.patient.position==position&&c.patient.rotation==rotation&&c.patient.parent==parent,"Opening or closing UI changed placement");
            c.Begin();Check(!c.Case.Running,"Begin bypassed instructor scene-clear gate");
            Check(!Button(Panel(layout,"Context strip"),"Begin encounter").interactable,"Quick Begin enabled before scene clear");
            foreach(var pair in new[]{new[]{"Case","Briefing"},new[]{"Alignment","Placement"},new[]{"Vitals","Monitor"}})
            {
                Tap(layout,pair[0]);var panel=Panel(layout,pair[1]);Check(panel.gameObject.activeSelf,"Requested drawer not opened: "+pair[1]);
                assertPlacement();CheckButtonBounds(layout);Tap(panel,"Close");CheckCollapsed(layout);assertPlacement();
            }
            passed.Add("Case, Alignment and Vitals buttons open and close without changing world placement");

            Tap(layout,"Instructor");Tap(Panel(layout,"Instructor"),"Scene clear · instructor");c.SendMessage("Update");
            Tap(Panel(layout,"Context strip"),"Begin encounter");c.SendMessage("Update");
            Check(c.Case.Running,"Enabled Begin did not start encounter");CheckCollapsed(layout);assertPlacement();
            passed.Add("Scene-clear gate preserved; Begin returns to the unobstructed patient view");

            Tap(layout,"Care actions");var actions=Panel(layout,"Actions");CheckButtonBounds(layout);
            Tap(actions,"Effective bleeding control");Check(!c.Case.BleedingControlled,"Care callback bypassed safety gate");
            Tap(actions,"Scene safety / PPE");Tap(actions,"Effective bleeding control");Check(c.Case.BleedingControlled,"Allowed bleeding-control action failed");
            Tap(actions,"Measure vital signs");c.SendMessage("Update");Tap(actions,"Close");
            Tap(layout,"Vitals");Check(Panel(layout,"Monitor").GetComponentInChildren<UnityEngine.UI.Text>().text.Length>0,"Vitals panel empty");
            var snapshot=Panel(layout,"Monitor").Find("Vital snapshot").GetComponent<UnityEngine.UI.Text>();Check(snapshot.text.Contains("HR"),"Measured vital signs not displayed");
            Tap(Panel(layout,"Monitor"),"Close");assertPlacement();
            passed.Add("Care actions preserve scene-safety prerequisites and measured vitals reopen on demand");

            c.Case.Pause();c.SendMessage("Update");Tap(layout,"Care actions");
            Check(actions.GetComponentsInChildren<UnityEngine.UI.Button>().Where(b=>b.name!="Close").All(b=>!b.interactable),"Care actions enabled while paused");
            Tap(actions,"Close");Tap(layout,"Case");c.Begin();c.SendMessage("Update");CheckCollapsed(layout);assertPlacement();
            passed.Add("Paused care actions disabled; resume dismisses drawers without disturbing placement");
            return string.Join("\n",passed);
        }
        finally
        {
            p.AnchorFactoryForTests=null;p.TrackingForTests=null;p.Clear();p.SetMode(PlacementMode.GroundPlacement);c.NewEncounter(Encounter.AcuteTrauma);
        }
    }
}
