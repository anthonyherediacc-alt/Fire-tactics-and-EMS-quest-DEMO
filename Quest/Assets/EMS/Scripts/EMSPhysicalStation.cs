using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EMS.Training
{
    // Interaction tolerances and acquisition times are forgiving game affordances, not technique criteria.
    [DefaultExecutionOrder(550)]
    public sealed class EMSPhysicalStation : MonoBehaviour
    {
        public EMSTrainingController Owner {get;private set;}
        public readonly List<EMSPhysicalTool> Tools=new List<EMSPhysicalTool>();
        readonly List<Material> materials=new List<Material>();
        Transform tray,floor,world;
        Material ink,paper,blue,red;
        int encounter=-1;
        bool placed,lastRunning;
        float lastBump;
        Vector3 trayLocal;
        Quaternion trayRotation;
        EMSPhysicalTool listening;
        Transform woundBone,hip,knee,head,chest,dressingSeat;
        EMSControllerHands[] hands;
        public EMSPhysicalTool RestingDressing {get;private set;}
        public EMSBagMask BagMask {get;private set;}
        EMSPhysicalTool oxygenMask;
        readonly Dictionary<EMSPhysicalTool,LineRenderer> fitCues=new Dictionary<EMSPhysicalTool,LineRenderer>();
        readonly Dictionary<EMSPhysicalTool,float> cuePulse=new Dictionary<EMSPhysicalTool,float>();
        Vector3 woundOffset;
        Quaternion woundRotation;
        float lastChestContact=-100;
        public bool Available=>Owner&&Owner.Case.Dock3.Bedside&&Owner.Calibrated&&!Owner.Placement.Editing&&!Owner.StationInputBlocked&&!Owner.QuestTools.ReviewOpen;
        public bool Active=>Available&&Owner.Case.Running;
        public bool AnyHeld=>Tools.Any(t=>t&&t.Held);
        public bool Listening=>listening;
        public Transform Tray=>tray;
        public string Hint {get;private set;}="Pick up equipment from the tray.";
        public IReadOnlyList<EMSAssessmentTarget> Targets=>Owner.QuestTools.Targets;
        internal void WrapHint(string message){Hint=message;}
        Material Mat(string name,Color color)
        {
            var template=Resources.Load<Material>("Materials/OccludedEquipment");
            var m=template?new Material(template):new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.color=color;materials.Add(m);return m;
        }
        Transform Part(string name,Transform parent,PrimitiveType type,Vector3 pos,Vector3 size,Material mat,bool collision=false)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collision){go.GetComponent<Collider>().enabled=false;Destroy(go.GetComponent<Collider>());}return go.transform;
        }
        void Label(Transform parent,string text,Vector3 pos,float size=.018f)
        {
            var g=new GameObject(text,typeof(Canvas));g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localRotation=Quaternion.Euler(90,0,0);
            g.transform.localScale=Vector3.one*.001f;
            g.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var label=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(g.transform,false);
            var t=label.GetComponent<TextMeshProUGUI>();t.raycastTarget=false;t.font=Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF");t.text=text;t.fontSize=15;t.alignment=TextAlignmentOptions.Center;t.color=new Color32(25,40,52,255);t.rectTransform.sizeDelta=new Vector2(300,35);t.richText=false;t.textWrappingMode=TextWrappingModes.NoWrap;
        }
        static void AddPartCollider(GameObject model,string name)
        {
            var part=model.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.name==name);
            if(!part)return;var bounds=part.sharedMesh.bounds;var collider=part.gameObject.AddComponent<BoxCollider>();
            collider.center=bounds.center;collider.size=bounds.size+Vector3.one*.002f;
        }
        public void Initialize(EMSTrainingController owner)
        {
            Owner=owner;owner.Case.PhysicalTraumaEnabled=true;
            ink=Mat("Tray charcoal",new Color32(28,39,50,255));paper=Mat("Tray ivory",new Color32(223,231,235,255));blue=Mat("Clinical blue",new Color32(38,122,171,255));red=Mat("Emergency red",new Color32(161,43,48,255));
            world=new GameObject("Hands-on equipment world").transform;
            tray=new GameObject("Patient-side equipment tray").transform;tray.SetParent(world,false);
            Part("Tray surface",tray,PrimitiveType.Cube,Vector3.zero,new Vector3(1.12f,.035f,.62f),paper,true);
            Part("Tray back lip",tray,PrimitiveType.Cube,new Vector3(0,.045f,.31f),new Vector3(1.12f,.08f,.025f),ink,true);
            foreach(float x in new[]{-.56f,.56f})Part("Tray side lip",tray,PrimitiveType.Cube,new Vector3(x,.045f,0),new Vector3(.025f,.08f,.62f),ink,true);
            foreach(float x in new[]{-.45f,.45f})Part("Tray legs",tray,PrimitiveType.Cylinder,new Vector3(x,-.34f,.12f),new Vector3(.025f,.34f,.025f),ink,true);
            floor=new GameObject("Placement floor physics fallback").transform;floor.SetParent(world,false);var fc=floor.gameObject.AddComponent<BoxCollider>();fc.size=new Vector3(6,.04f,6);fc.center=new Vector3(0,-.025f,0);
            foreach(EMSProp kind in Enum.GetValues(typeof(EMSProp)))
            {
                GameObject go=(int)kind<=4?EMSQuestToolModels.Create((EMSAssessmentTool)(int)kind,materials):TreatmentModel(kind);
                go.SetActive(false);
                go.transform.SetParent(world,false);
                if(kind==EMSProp.BloodPressureCuff)
                {
                    for(int s=0;s<8;s++){float a=s*Mathf.PI/4;var c=new GameObject("Cuff fabric collision");c.transform.SetParent(go.transform,false);c.transform.localPosition=new Vector3(Mathf.Sin(a)*.054f,0,Mathf.Cos(a)*.054f);c.transform.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);c.AddComponent<BoxCollider>().size=new Vector3(.045f,.09f,.008f);}
                }
                else {var c=go.AddComponent<BoxCollider>();c.size=kind==EMSProp.Stethoscope?new Vector3(.05f,.02f,.05f):kind==EMSProp.Penlight?new Vector3(.022f,.025f,.16f):kind==EMSProp.Blanket?new Vector3(.19f,.065f,.15f):kind==EMSProp.OxygenMask?new Vector3(.10f,.055f,.12f):kind==EMSProp.Tourniquet?new Vector3(.15f,.07f,.065f):kind==EMSProp.Radio?new Vector3(.065f,.15f,.04f):new Vector3(.07f,.045f,.09f);}
                if(kind==EMSProp.Penlight){var c=go.GetComponent<BoxCollider>();c.center=new Vector3(0,0,-.052f);c.size=new Vector3(.023f,.028f,.15f);}
                if(kind==EMSProp.PulseOximeter)go.GetComponent<BoxCollider>().size=new Vector3(.042f,.052f,.066f);
                if(kind==EMSProp.BagValveMask){var mask=go.GetComponent<BoxCollider>();mask.center=Vector3.up*.017f;mask.size=new Vector3(.095f,.054f,.113f);}
                if(kind==EMSProp.Dressing)go.GetComponent<BoxCollider>().size=new Vector3(.086f,.028f,.094f);
                if(kind==EMSProp.Radio){var c=go.GetComponent<BoxCollider>();c.size=new Vector3(.074f,.15f,.067f);c.center=new Vector3(0,0,-.005f);var antenna=go.AddComponent<CapsuleCollider>();antenna.direction=1;antenna.center=new Vector3(.021f,.128f,0);antenna.radius=.006f;antenna.height=.114f;}
                if(kind==EMSProp.OxygenMask){AddPartCollider(go,"Loose elastic strap");AddPartCollider(go,"Reservoir bag");}
                if(kind==EMSProp.Tourniquet)AddPartCollider(go,"Loose strap loop");
                var item=go.AddComponent<EMSPhysicalTool>();item.Initialize(this,kind);
                go.AddComponent<StationRoleCue>().Role=ScenarioRoleVisibility.EMSInteractable;
                if(kind==EMSProp.OxygenMask){oxygenMask=item;go.AddComponent<EMSOxygenReservoir>().Initialize(item);}
                if(kind==EMSProp.BagValveMask)BagMask=go.GetComponent<EMSBagMask>();
                if(kind==EMSProp.Dressing){
                    var weave=go.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r=>r.sharedMaterial&&r.sharedMaterial.name.IndexOf("Woven dressing",StringComparison.OrdinalIgnoreCase)>=0);
                    item.Wrap=go.AddComponent<EMSDressingWrap>();item.Wrap.Initialize(item,weave?weave.sharedMaterial:paper,ink,blue);
                }
                go.SetActive(true);
                // Unequal props need unequal spaces: reserve the reservoir bag, long
                // penlight and separate BP monitor instead of stacking them in a grid.
                var slot=TraySlot(kind);item.Dock=new Vector3(slot.x,.095f,slot.y);Tools.Add(item);
                var label=TrayLabel(kind);Label(tray,Name(kind),new Vector3(label.x,.020f,label.y),.012f);
                var tether=go.GetComponent<EMSStethoscopeTether>();if(tether)tether.Bind(owner.viewCamera.transform,owner.patient);
            }
            var bones=owner.patient.GetComponentsInChildren<Transform>(true);
            if(owner.wound){
                var parent=owner.wound.parent;
                woundBone=parent&&parent.name.StartsWith("upperleg")?parent:bones.Where(b=>b.name.StartsWith("upperleg")||b.name.StartsWith("lowerleg")).OrderBy(b=>Vector3.Distance(b.position,owner.wound.position)).FirstOrDefault();
                if(woundBone){woundOffset=woundBone.InverseTransformPoint(owner.wound.position);woundRotation=Quaternion.Inverse(woundBone.rotation)*owner.wound.rotation;}}
            string injuredSide=woundBone&&woundBone.name.EndsWith(".L")?".L":".R";
            hip=Bone("upperleg01"+injuredSide);knee=Bone("lowerleg01"+injuredSide);
            head=Bone("head");chest=Bone("spine03");dressingSeat=owner.wound?owner.wound.Find("Dressing seat"):null;
            var excursion=owner.patient.gameObject.AddComponent<EMSChestExcursion>();excursion.Initialize(Bone("Chestpiece contact")??chest);
            BagMask.Bind(BagMask.GetComponent<EMSPhysicalTool>(),excursion);
            var cueMat=Mat("Placement outline",new Color32(100,227,208,255));
            foreach(var tool in Tools)
            {
                if(tool.Kind==EMSProp.Stethoscope||tool.Kind==EMSProp.Penlight||tool.Kind==EMSProp.Radio||tool.Kind==EMSProp.BagValveMask)continue;
                var g=new GameObject(Name(tool.Kind)+" placement outline");
                g.transform.SetParent(world,false);
                var line=g.AddComponent<LineRenderer>();line.useWorldSpace=false;line.sharedMaterial=cueMat;
                line.widthMultiplier=.003f;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
                line.positionCount=33;line.numCapVertices=3;
                Vector2 size=tool.Kind==EMSProp.PulseOximeter?new Vector2(.017f,.017f):tool.Kind==EMSProp.Blanket?new Vector2(.13f,.17f):
                    tool.Kind==EMSProp.Tourniquet?new Vector2(.095f,.095f):tool.Kind==EMSProp.BloodPressureCuff?new Vector2(.058f,.058f):
                    tool.Kind==EMSProp.OxygenMask?new Vector2(.05f,.066f):new Vector2(.048f,.05f);
                for(int i=0;i<33;i++){float a=(22+316*i/32f)*Mathf.Deg2Rad;line.SetPosition(i,new Vector3(size.x*Mathf.Cos(a),0,size.y*Mathf.Sin(a)));}
                line.enabled=false;fitCues[tool]=line;cuePulse[tool]=-1;
            }
            owner.patient.gameObject.AddComponent<EMSPatientHandling>().Initialize(owner);
            world.gameObject.SetActive(false);
        }
        public static string Name(EMSProp p)=>p==EMSProp.BagValveMask?"Bag-valve mask":p==EMSProp.PulseOximeter?"Finger clip":p==EMSProp.BloodPressureCuff?"BP cuff":p==EMSProp.OxygenMask?"Oxygen mask":p==EMSProp.Radio?"Transport radio":p.ToString();
        static Vector2 TraySlot(EMSProp p)
        {
            switch(p)
            {
                case EMSProp.Stethoscope:return new Vector2(-.43f,-.23f);
                case EMSProp.PulseOximeter:return new Vector2(-.07f,-.23f);
                case EMSProp.BloodPressureCuff:return new Vector2(.14f,-.15f);
                case EMSProp.Penlight:return new Vector2(-.25f,-.065f);
                case EMSProp.Dressing:return new Vector2(-.07f,.015f);
                case EMSProp.Tourniquet:return new Vector2(.23f,.15f);
                case EMSProp.OxygenMask:return new Vector2(-.43f,.23f);
                case EMSProp.Blanket:return new Vector2(-.07f,.21f);
                case EMSProp.BagValveMask:return new Vector2(.064f,.039f);
                default:return new Vector2(.43f,.22f);
            }
        }
        static Vector2 TrayLabel(EMSProp p)
        {
            var slot=TraySlot(p);
            if(p==EMSProp.OxygenMask)return new Vector2(slot.x,-.085f);
            if(p==EMSProp.Penlight)return new Vector2(slot.x,.075f);
            if(p==EMSProp.BloodPressureCuff)return new Vector2(.25f,-.27f);
            if(p==EMSProp.Radio)return new Vector2(slot.x,.145f);
            if(p==EMSProp.BagValveMask)return new Vector2(.18f,-.030f);
            return slot+new Vector2(0,p==EMSProp.Blanket?-.10f:-.065f);
        }
        GameObject TreatmentModel(EMSProp kind)
        {
            if(kind==EMSProp.BagValveMask)return EMSBagMask.Create(Mat("Resuscitator elastomer",new Color32(45,141,174,255)),paper,ink);
            string resource=kind==EMSProp.OxygenMask?"BlenderOxygenMask":kind==EMSProp.Tourniquet?"BlenderTourniquet":kind==EMSProp.Blanket?"BlenderFoldedBlanket":kind==EMSProp.Dressing?"BlenderDressing":kind==EMSProp.Radio?"BlenderTransportRadio":null;
            var authored=resource==null?null:Resources.Load<GameObject>("Equipment/"+resource);
            if(authored){var model=Instantiate(authored);model.name=Name(kind);return model;}
            var g=new GameObject(Name(kind));
            if(kind==EMSProp.Dressing){Part("Gauze pad",g.transform,PrimitiveType.Cube,Vector3.zero,new Vector3(.08f,.025f,.09f),paper);for(int i=0;i<5;i++)Part("Gauze weave",g.transform,PrimitiveType.Cube,new Vector3((i-2)*.013f,.013f,0),new Vector3(.002f,.001f,.08f),ink);}
            if(kind==EMSProp.Tourniquet){Part("Strap",g.transform,PrimitiveType.Cube,Vector3.zero,new Vector3(.075f,.023f,.09f),ink);Part("Windlass",g.transform,PrimitiveType.Cylinder,new Vector3(0,.025f,0),new Vector3(.014f,.065f,.014f),red).localRotation=Quaternion.Euler(0,0,90);Part("Time tab",g.transform,PrimitiveType.Cube,new Vector3(0,.015f,.025f),new Vector3(.048f,.004f,.025f),paper);}
            if(kind==EMSProp.OxygenMask){Part("Mask cushion",g.transform,PrimitiveType.Sphere,Vector3.zero,new Vector3(.09f,.055f,.115f),blue);Part("Mask shell",g.transform,PrimitiveType.Sphere,new Vector3(0,.018f,0),new Vector3(.075f,.055f,.09f),paper);Part("Oxygen connector",g.transform,PrimitiveType.Cylinder,new Vector3(0,0,-.06f),new Vector3(.015f,.035f,.015f),blue).localRotation=Quaternion.Euler(90,0,0);}
            if(kind==EMSProp.Blanket){Part("Folded warming blanket",g.transform,PrimitiveType.Cube,Vector3.zero,new Vector3(.17f,.065f,.13f),blue);for(int i=0;i<3;i++)Part("Blanket folds",g.transform,PrimitiveType.Cube,new Vector3(0,-.022f+i*.022f,-.066f),new Vector3(.165f,.004f,.003f),paper);}
            if(kind==EMSProp.Radio){Part("Radio housing",g.transform,PrimitiveType.Cube,Vector3.zero,new Vector3(.065f,.14f,.04f),ink);Part("Antenna",g.transform,PrimitiveType.Cylinder,new Vector3(-.02f,.11f,0),new Vector3(.007f,.07f,.007f),ink);Part("Push to talk",g.transform,PrimitiveType.Cube,new Vector3(.035f,.02f,0),new Vector3(.008f,.03f,.025f),blue);}
            return g;
        }
        public void Recall(EMSAssessmentTool selected)
        {
            var item=Tools.FirstOrDefault(t=>(int)t.Kind==(int)selected);if(item&&!item.Held&&!item.Attached)Dock(item);
            Hint=!item?"Pick up equipment from the tray.":item.Held?"Already in hand.":item.Attached?"On the patient.":"Back on the tray.";
        }
        public void ReturnLooseTools()
        {
            if(!placed)return;foreach(var item in Tools)if(!item.Held&&!item.Attached)Dock(item);
            Hint="Loose tools returned to the tray. Attached equipment stays on the patient.";
        }
        public void BringTrayWithinReach()
        {
            if(!Owner.Calibrated)return;
            var camera=Owner.viewCamera.transform;var forward=Vector3.ProjectOnPlane(camera.forward,Owner.patient.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=Owner.patient.forward;
            var position=camera.position+forward*.65f;var local=Owner.patient.InverseTransformPoint(position);local.y=Mathf.Clamp(local.y-.45f,.45f,1.2f);
            trayRotation=Quaternion.Inverse(Owner.patient.rotation)*Quaternion.LookRotation(forward,Owner.patient.up);
            // A recall must not put the table over the supine patient's working area.
            // Include the rotated tray footprint, not just its centre point.
            var right=trayRotation*Vector3.right;var ahead=trayRotation*Vector3.forward;
            float halfX=Mathf.Abs(right.x)*.58f+Mathf.Abs(ahead.x)*.33f;
            float halfZ=Mathf.Abs(right.z)*.58f+Mathf.Abs(ahead.z)*.33f;
            if(Mathf.Abs(local.x)<.43f+halfX&&Mathf.Abs(local.z)<1.08f+halfZ)
            {
                float cameraSide=Owner.patient.InverseTransformPoint(camera.position).x;
                float side=Mathf.Abs(local.x)>.05f?Mathf.Sign(local.x):Mathf.Abs(cameraSide)>.05f?Mathf.Sign(cameraSide):Mathf.Sign(trayLocal.x);
                local.x=(side==0?1:side)*(.43f+halfX+.08f);
            }
            trayLocal=local;
            tray.SetPositionAndRotation(Owner.patient.TransformPoint(trayLocal),Owner.patient.rotation*trayRotation);ReturnLooseTools();Hint="Tray within reach.";
        }
        public void Hover(EMSPhysicalTool item){if(Active&&!AnyHeld)Hint=item.StagedStrap?"Grip and turn the handle.":Name(item.Kind);}
        public void Pickup(EMSPhysicalTool item)
        {
            if(item.Kind==EMSProp.Tourniquet&&item.Completed){Hint="Tourniquet stays applied until handoff. Start a new practice to reset.";return;}
            if(item.Attached){Owner.Case.Trauma.Remove(Action(item));Owner.Case.Record("virtual-tool-removed",item.Kind+" removed");}
            if(item==RestingDressing)RestingDressing=null;
            if(item.Wrap)item.Wrap.Clear();
            item.SetPadContact(false);
            item.ReadyToSecure=false;item.WoundContact=false;item.Attached=false;item.AttachedBone=null;item.Site=null;item.Assisted=false;item.Progress=0;item.Completed=false;item.Body.useGravity=false;foreach(var c in item.Grab.colliders)if(c)c.isTrigger=false;
            if(item.Cuff)item.Cuff.Detach();if(item.Display)item.Display.Ready();
            var fit=item.GetComponent<EMSTreatmentFit>();if(fit)fit.Detach();
            Hint=item.Kind==EMSProp.Dressing?"Set the pad beside the exposed bone.":item.Kind==EMSProp.Tourniquet?"Set the strap around the thigh.":item.Kind==EMSProp.Radio?"Press to call transport.":item.Kind==EMSProp.Stethoscope?"Rest the disc on the chest.":item.Kind==EMSProp.Penlight?"Aim the light at an eye.":"Place and let go.";
            if(item.Kind==EMSProp.BagValveMask)Hint="Hold the mask to the face. Squeeze the bag.";
            SetClipOpen(item,true);Haptic(item,.18f);
        }
        public void Release(EMSPhysicalTool item,bool canceled)
        {
            if(item.Kind==EMSProp.Stethoscope)StopListening();
            item.Assisted=false;item.Body.useGravity=true;SetClipOpen(item,false);
            if(item.Turning){
                bool secure=!canceled&&Active&&item.ReadyToSecure;
                item.EndTurn(canceled||!Active);
                item.SetAttached(true);
                if(secure)SecureStrap(item);
                else Hint="Strap in place. Grip and turn the handle.";
                return;
            }
            if(canceled||!Active){Dock(item);return;}
            if(TryPlacement(item,out var pose,out var site)){
                switch(item.Kind){
                    case EMSProp.PulseOximeter:
                    case EMSProp.BloodPressureCuff:
                        item.Site=site;Attach(item,site.Bone);
                        if(item.Cuff)item.Cuff.Attach(site,Owner.patient);
                        item.Progress=0;if(item.Display)item.Display.Acquiring();Hint="Taking a reading.";return;
                    case EMSProp.Dressing:
                        item.transform.SetPositionAndRotation(pose.position,pose.rotation);
                        Attach(item,woundBone?woundBone:Owner.wound);RestingDressing=item;
                        item.SetPadContact(false);
                        item.Wrap.Stage(hip,knee);
                        Hint="Rest a hand on the pad, or pull the tab across.";
                        return;
                    case EMSProp.Tourniquet:
                        if(item.GetComponent<EMSTreatmentFit>().FitTourniquet(Owner.patient,Owner.wound,hip,knee)){
                            Attach(item,hip);
                            Hint="Strap in place. Grip and turn the handle.";
                            return;
                        }
                        break;
                    case EMSProp.OxygenMask:
                        if(item.GetComponent<EMSTreatmentFit>().FitMask(head,Owner.patient)){
                            Attach(item,head);Owner.Case.ApplyVirtualTreatment("oxygen");Hint="Mask fitted.";return;}
                        break;
                    case EMSProp.Blanket:
                        if(item.GetComponent<EMSTreatmentFit>().FitBlanket(Owner)){
                            Attach(item,chest);Owner.Case.ApplyVirtualTreatment("warmth");Hint="Blanket unfolded.";return;}
                        break;
                }
            }
            if(fitCues.TryGetValue(item,out var cue))cue.enabled=false;
            var slot=tray.InverseTransformPoint(item.transform.position)-item.Dock;
            if(Mathf.Abs(slot.y)<.10f && slot.x*slot.x+slot.z*slot.z<.075f*.075f){
                Dock(item);item.ReturnedToSlot=true;Hint="Back on the tray.";
            }
        }
        void SecureStrap(EMSPhysicalTool item)
        {
            item.Completed=true;item.Grab.enabled=false;Owner.Case.ApplyVirtualTreatment("tourniquet");
            Hint="Tourniquet secured.";
        }
        string Action(EMSPhysicalTool i)=>i.Kind==EMSProp.Dressing?"dressing":i.Kind==EMSProp.OxygenMask?"oxygen":i.Kind==EMSProp.Blanket?"warmth":"";
        Transform Bone(string n)=>Owner.patient.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==n);

        // The cue and the release share this decision, including checks for approach side.
        bool TryPlacement(EMSPhysicalTool item,out Pose pose,out EMSAssessmentTarget site)
        {
            pose=default;site=null;Vector3 point=item.transform.position;
            switch(item.Kind){
                case EMSProp.BloodPressureCuff:
                    // The band can touch the sleeve before its origin reaches the arm.
                    // Account for the open fabric radius, half-width, and arm proxy.
                    const float reach=.142f;
                    float best=reach*reach;
                    foreach(var candidate in Targets){
                        if(candidate.Tool!=EMSAssessmentTool.BloodPressureCuff)continue;
                        var wrap=EMSCuffFit.ArmPose(candidate,Owner.patient);
                        var start=candidate.Bone.position;var segment=wrap.position-start;
                        float along=Mathf.Clamp01(Vector3.Dot(point-start,segment)/Mathf.Max(segment.sqrMagnitude,.0001f));
                        float distance=(point-start-along*segment).sqrMagnitude;
                        if(distance<best){best=distance;site=candidate;pose=wrap;}
                    }
                    return site;
                case EMSProp.PulseOximeter:
                    site=Closest(EMSAssessmentTool.PulseOximeter,point,.066f);
                    if(!site)return false;
                    pose=FingerPose(site);
                    return true;
                case EMSProp.Dressing:
                    if(!Owner.wound)return false;
                    pose=dressingSeat?new Pose(dressingSeat.position,dressingSeat.rotation):
                        new Pose(Owner.wound.position+Owner.patient.up*.018f,Owner.patient.rotation);
                    var local=Quaternion.Inverse(pose.rotation)*(point-pose.position);
                    return local.y>=-.022f && local.y<.058f && local.x*local.x+local.z*local.z<.066f*.066f;
                case EMSProp.Tourniquet:
                    if(!hip||!knee||!Owner.wound)return false;
                    pose=EMSTreatmentFit.ThighPose(Owner.patient,Owner.wound,hip,knee);
                    var delta=point-pose.position;var axis=pose.rotation*Vector3.up;
                    return Mathf.Abs(Vector3.Dot(delta,axis))<.085f&&Vector3.ProjectOnPlane(delta,axis).magnitude<.20f&&Vector3.Dot(delta,pose.rotation*Vector3.forward)>-.025f;
                case EMSProp.OxygenMask:
                    if(!head)return false;pose=EMSTreatmentFit.FacePose(head);
                    return Vector3.Distance(point,pose.position)<.13f&&Vector3.Dot(point-pose.position,pose.rotation*Vector3.up)>-.032f;
                case EMSProp.Blanket:
                    if(!chest)return false;pose=new Pose(chest.position+Owner.patient.up*.16f,Owner.patient.rotation);
                    return Vector3.Distance(point,chest.position)<.35f&&Vector3.Dot(point-chest.position,Owner.patient.up)>.04f;
                default:return false;
            }
        }
        void FitFeedback(EMSPhysicalTool tool,bool valid,Pose pose)
        {
            if(!fitCues.TryGetValue(tool,out var line))return;
            if(valid){
                line.transform.SetPositionAndRotation(pose.position,pose.rotation);
                if(!line.enabled&&Time.unscaledTime>cuePulse[tool]){
                    Haptic(tool,.17f);cuePulse[tool]=Time.unscaledTime+.35f;
                }
            }
            line.enabled=valid;
        }
        void Attach(EMSPhysicalTool i,Transform bone)
        {
            i.AttachedBone=bone;i.AttachedOffset=bone.InverseTransformPoint(i.transform.position);i.AttachedRotation=Quaternion.Inverse(bone.rotation)*i.transform.rotation;i.SetAttached(true);
            Owner.Case.Record("virtual-attachment",Name(i.Kind)+" at "+bone.name+"; game affordance, no technique assessment");
        }
        public void Press(EMSPhysicalTool item)
        {
            if(!Active)return;
            if(item.Kind==EMSProp.Penlight)item.LightOn=!item.LightOn;
            if(item.Kind==EMSProp.Radio){Owner.Case.ApplyVirtualTreatment("transport");Hint=Owner.Case.Dock3.Active?Owner.Case.Dock3.Objective:"Transport requested. Control bleeding, reassess and prepare handoff.";Haptic(item,.25f);}
            if(item.Kind==EMSProp.Stethoscope&&Owner.QuestTools.StethoscopeReachAssist)
            {
                if(item.Assisted){item.Assisted=false;Hint="Direct chest contact listening.";}
                else
                {
                    var chest=Targets.FirstOrDefault(t=>t.Tool==EMSAssessmentTool.Stethoscope);
                    var delta=chest?chest.transform.position-item.transform.position:Vector3.zero;
                    bool aim=chest&&delta.magnitude<2.5f&&Vector3.Angle(-item.transform.up,delta)<12;
                    if(aim)foreach(var hit in Physics.RaycastAll(item.transform.position,delta.normalized,Mathf.Max(0,delta.magnitude-.1f),~0,QueryTriggerInteraction.Ignore))
                        if(!hit.transform.IsChildOf(item.transform)&&!hit.transform.IsChildOf(Owner.patient)){aim=false;break;}
                    item.Assisted=aim;Hint=aim?"Reach-assisted listening enabled (demo). Trigger again to stop.":"Point the flat face of the chestpiece at the chest, then press trigger.";
                }
            }
        }
        void Dock(EMSPhysicalTool i)
        {
            if(i==RestingDressing)RestingDressing=null;
            if(i.Wrap)i.Wrap.Clear();
            i.EndTurn(true);i.SetPadContact(false);FitFeedback(i,false,default);
            i.ReadyToSecure=false;i.Attached=false;i.AttachedBone=null;i.Site=null;i.Progress=0;i.Completed=false;i.Assisted=false;i.transform.localScale=Vector3.one;
            if(i.Cuff)i.Cuff.Detach();i.SetAttached(false);i.Body.linearVelocity=Vector3.zero;i.Body.angularVelocity=Vector3.zero;
            var fit=i.GetComponent<EMSTreatmentFit>();if(fit)fit.Detach();
            i.transform.SetPositionAndRotation(tray.TransformPoint(i.Dock),tray.rotation*(i.Kind==EMSProp.Radio?Quaternion.Euler(0,180,0):Quaternion.identity));i.Body.position=i.transform.position;i.Body.rotation=i.transform.rotation;
            if(i.Display)i.Display.Ready();SetClipOpen(i,false);
        }
        void SetClipOpen(EMSPhysicalTool i,bool open)
        {
            if(i.Cuff)i.Cuff.SetOpen(open);
            if(i.Kind!=EMSProp.PulseOximeter)return;
            var upper=i.transform.Find("Upper finger clip");if(upper)upper.localRotation=Quaternion.Euler(open?-22:0,0,0);
        }
        EMSAssessmentTarget Closest(EMSAssessmentTool type,Vector3 p,float range)
        {
            EMSAssessmentTarget nearest=null;float best=range*range;
            foreach(var target in Targets){
                if(!target||target.Tool!=type)continue;float d=(target.transform.position-p).sqrMagnitude;
                if(d<best){best=d;nearest=target;}
            }
            return nearest;
        }
        void LateUpdate()
        {
            if(!Owner)return;
            bool has=Owner.Placement.HasPlacement&&Owner.Calibrated&&Owner.Case.Dock3.Bedside;
            world.gameObject.SetActive(has);
            if(!has){StopListening();Owner.Case.Trauma.SetPressure(false);BagMask.Tick(false,head,hands,false,0);placed=false;return;}
            if(hands==null||hands.Length==0)hands=FindObjectsByType<EMSControllerHands>(FindObjectsSortMode.None);
            if(!placed)
            {
                var local=Owner.patient.InverseTransformPoint(Owner.viewCamera.transform.position);
                trayLocal=new Vector3(local.x<0?-.95f:.95f,.68f,-.22f);trayRotation=Quaternion.Euler(0,local.x<0?90:-90,0);placed=true;
                tray.SetPositionAndRotation(Owner.patient.TransformPoint(trayLocal),Owner.patient.rotation*trayRotation);
                foreach(var i in Tools)Dock(i);
            }
            tray.SetPositionAndRotation(Owner.patient.TransformPoint(trayLocal),Owner.patient.rotation*trayRotation);floor.SetPositionAndRotation(Owner.patient.position,Owner.patient.rotation);
            if(encounter!=Owner.Case.EncounterNumber){encounter=Owner.Case.EncounterNumber;foreach(var i in Tools){if(i.Grab.isSelected)i.Grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)i.Grab);i.Grab.enabled=true;i.LastReading=-100;Dock(i);}StopListening();}
            if(woundBone&&Owner.wound&&Owner.wound.parent!=woundBone)Owner.wound.SetPositionAndRotation(woundBone.TransformPoint(woundOffset),woundBone.rotation*woundRotation);
            float step=Mathf.Min(Time.unscaledDeltaTime,.1f);
            BagMask.Tick(Active,head,hands,oxygenMask.Attached,step);
            oxygenMask.GetComponent<EMSOxygenReservoir>().Tick(Active,hands,step);
            bool pressure=false,heard=false;
            foreach(var i in Tools)
            {
                // Direct diagnostic-tool contact retains the owner's exaggerated wound reaction.
                // Treatment contact is not classified as an error or given a competency score.
                bool woundContact=Active&&i.Held&&(int)i.Kind<=4&&Owner.wound&&Vector3.Distance(i.transform.position,Owner.wound.position)<.065f;
                if(woundContact&&!i.WoundContact)Owner.ReactToPatientContact(EMSDemoReaction.WoundStartle);
                i.WoundContact=woundContact;
                if(!Active&&lastRunning&&!i.Attached&&!i.Held){i.Body.linearVelocity=Vector3.zero;i.Body.angularVelocity=Vector3.zero;}
                if(!i.Held)i.Body.isKinematic=i.PartnerCarrying||i.Attached||!Active;
                if(i.Attached&&i.AttachedBone)FollowAttachment(i);
                if(i.Wrap)i.Wrap.Tick(Active);
                var light=i.GetComponentInChildren<Light>();if(light)light.enabled=Active&&i.Held&&i.LightOn;
                var tether=i.GetComponent<EMSStethoscopeTether>();if(tether){tether.enabled=i.Held;tether.Tube.gameObject.SetActive(i.Held);tether.Earpiece.gameObject.SetActive(i.Held);}
                if(!i.Attached&&!i.Held&&Vector3.Distance(i.transform.position,Owner.patient.position)>3.5f)Dock(i);
                Pose fitPose=default;
                bool canFit=Active&&i.Held&&!i.Attached&&TryPlacement(i,out fitPose,out _);
                FitFeedback(i,canFit,fitPose);
                if(i.Held)i.Grab.throwOnDetach=Active&&!canFit&&!i.Turning;
                if(!Active){
                    i.Progress=0;i.ReadyToSecure=false;i.SyncTurn();i.SetPadContact(false);

                    continue;
                }
                float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
                if(i==RestingDressing&&i.Attached){
                    bool contact=false;
                    foreach(var hand in hands)if(hand&&hand.Presses(i)){contact=true;break;}
                    i.SetPadContact(contact);pressure|=contact;
                }
                if(i.Turning){
                    bool previouslyReady=i.ReadyToSecure;
                    if(!i.AdvanceTurn()){
                        i.EndTurn(true);i.SetAttached(false);Pickup(i);
                    }else{
                        if(i.ReadyToSecure&&!previouslyReady)Haptic(i,.30f);
                        Hint=i.ReadyToSecure?"Let go to secure.":"Turn the handle.";
                    }
                    continue;
                }
                if(i.Attached&&(i.Kind==EMSProp.BloodPressureCuff||i.Kind==EMSProp.PulseOximeter))
                {
                    i.Progress+=dt;if(i.Progress>=(i.Kind==EMSProp.BloodPressureCuff?4:2.5f)&&Owner.Case.Elapsed-i.LastReading>=5){Read(i);i.Progress=0;}
                }
                if(!i.Held)continue;
                if(i.Kind==EMSProp.Stethoscope)
                {
                    var chest=Targets.FirstOrDefault(t=>t.Tool==EMSAssessmentTool.Stethoscope);
                    var d=chest?i.transform.position-chest.transform.position:Vector3.one*100;
                    bool contact=chest&&Mathf.Abs(Vector3.Dot(d,Owner.patient.up))<.055f&&Vector3.ProjectOnPlane(d,Owner.patient.up).magnitude<.13f&&Vector3.Dot(i.transform.up,Owner.patient.up)>.55f;
                    bool assist=i.Assisted&&chest&&Vector3.Distance(Owner.viewCamera.transform.position,chest.transform.position)<2.5f;
                    if((contact||assist)&&(!tether||tether.ReachesHead(true))){
                        heard=true;i.Site=chest;listening=i;lastChestContact=Owner.Case.Elapsed;Owner.QuestTools.SetPhysicalListening(true);i.Progress+=dt;
                        if(i.Progress>=3&&Owner.Case.Elapsed-i.LastReading>=5)Read(i);
                        Hint=assist?"Reach-assisted heart / breath cues · simulated":"Chest contact · listening to heart / breath cues";
                    }else if(Owner.Case.Elapsed<lastChestContact||Owner.Case.Elapsed-lastChestContact>.28f)i.Progress=0;
                }
                else if(i.Kind==EMSProp.Penlight)
                {
                    var p=i.transform.TransformPoint(new Vector3(0,0,.022f));
                    bool retaining=i.Site&&i.Progress>0;
                    var eye=retaining?i.Site:Targets.Where(t=>t.Tool==EMSAssessmentTool.Penlight).OrderBy(t=>Vector3.Angle(i.transform.forward,t.transform.position-p)).FirstOrDefault();
                    // Slight angular hysteresis keeps normal head motion from flickering a valid beam.
                    bool aligned=eye&&i.LightOn&&Vector3.Distance(p,eye.transform.position)<.4f&&Vector3.Distance(p,eye.transform.position)>.055f&&Vector3.Angle(i.transform.forward,eye.transform.position-p)<(retaining?16:12)
                        &&Vector3.Dot((p-eye.transform.position).normalized,eye.Bone.up)>.35f;
                    if(aligned)foreach(var hit in Physics.RaycastAll(p,(eye.transform.position-p).normalized,Vector3.Distance(p,eye.transform.position)-.025f,~0,QueryTriggerInteraction.Ignore))
                        if(!hit.transform.IsChildOf(i.transform)&&!hit.transform.IsChildOf(Owner.patient)){aligned=false;break;}
                    if(aligned&&i.Site&&i.Site!=eye)i.Progress=0;
                    i.Site=aligned?eye:null;
                    i.Progress=aligned?i.Progress+dt:0;if(i.Progress>1.2f&&Owner.Case.Elapsed-i.LastReading>=5){i.Site=eye;Read(i);Hint="Eye inspected. Pupil response is not authored in this case.";}
                }
                else if(i.Kind==EMSProp.Dressing&&Owner.wound)
                {
                    i.SetPadContact(canFit);
                    if(canFit){pressure=true;Hint="Pad in contact.";}
                }
                else if(i.Kind==EMSProp.Tourniquet&&Owner.wound&&woundBone)
                {
                    if(canFit)Hint="Let go to fit the strap.";
                }
            }
            Owner.Case.Trauma.SetPressure(pressure);
            if(!heard)StopListening();lastRunning=Active;
        }
        Pose FingerPose(EMSAssessmentTarget site)
        {
            var bone=site.Bone;
            if(bone.childCount==0)return new Pose(bone.position,bone.rotation);
            var axis=(bone.GetChild(0).position-bone.position).normalized;
            var up=Vector3.ProjectOnPlane(Owner.patient.up,axis).normalized;
            return new Pose(bone.position+axis*.004f-up*.007f,Quaternion.LookRotation(axis,up));
        }
        void FollowAttachment(EMSPhysicalTool i)
        {
            if(i.Cuff&&i.Site){var p=EMSCuffFit.ArmPose(i.Site,Owner.patient);i.transform.SetPositionAndRotation(p.position,p.rotation);}
            else if(i.Kind==EMSProp.PulseOximeter&&i.Site){var p=FingerPose(i.Site);i.transform.SetPositionAndRotation(p.position,p.rotation);}
            else i.transform.SetPositionAndRotation(i.AttachedBone.TransformPoint(i.AttachedOffset),i.AttachedBone.rotation*i.AttachedRotation);
        }
        void Read(EMSPhysicalTool i){var r=Owner.QuestTools.RecordPhysicalReading((EMSAssessmentTool)(int)i.Kind,i.Site?i.Site.Bone.name:"unknown",i.Assisted?"assisted-listening":"physical-virtual-tool");i.LastReading=Owner.Case.Elapsed;if(i.Display)i.Display.Complete(r);i.Completed=true;}
        void ReleaseSelection(EMSPhysicalTool i){if(i.Grab.isSelected)i.Grab.interactionManager.SelectExit(i.Grab.interactorsSelecting[0],i.Grab);}
        void StopListening(){listening=null;if(Owner&&Owner.QuestTools)Owner.QuestTools.SetPhysicalListening(false);}
        public void CollisionFeedback(EMSPhysicalTool item,Collision collision){if(Time.unscaledTime-lastBump<.3f)return;lastBump=Time.unscaledTime;Haptic(item,.12f);}
        void Haptic(EMSPhysicalTool i,float amplitude)
        {
            if(!i.Held)return;bool left=i.Grab.interactorsSelecting[0].transform.name.Contains("Left");
            var device=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(left?UnityEngine.XR.XRNode.LeftHand:UnityEngine.XR.XRNode.RightHand);if(device.isValid)device.SendHapticImpulse(0,amplitude,.045f);
        }
        void OnDisable(){StopListening();if(Owner)Owner.Case.Trauma.SetPressure(false);}
        void OnDestroy(){if(world)Destroy(world.gameObject);foreach(var m in materials)if(m)Destroy(m);}
    }
}
