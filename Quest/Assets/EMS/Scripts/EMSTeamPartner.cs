using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace EMS.Training
{
    public enum EMSOrder { None, Pulse, Breathing, Gauze }

    [DefaultExecutionOrder(510)]
    public sealed class EMSTeamPartner : MonoBehaviour
    {
        EMSTrainingController owner;
        Transform body,spine,head,shoulder,elbow,wrist,targetWrist,otherWrist;
        Quaternion spineRest,headRest,shoulderRest,elbowRest;
        EMSPhysicalTool pad;
        float side,activeTime,observed;
        Vector3 startPad;
        bool carry;
        int encounter=-1;
        public int Reports {get;private set;}
        public string LastReport {get;private set;}="";
        public string Message {get;private set;}="Partner standing by.";
        public EMSOrder Order {get;private set;}
        public Transform Character=>body;
        public static string NameOf(EMSOrder order)=>order==EMSOrder.Pulse?"Check the pulse":order==EMSOrder.Breathing?"Count respirations":order==EMSOrder.Gauze?"Bring gauze":"Stand by";
        public static EMSOrder Interpret(string spoken)
        {
            // Whole phrases prevent negations, compound directions and unrelated words from committing orders.
            string phrase=Regex.Replace((spoken??"").ToLowerInvariant(),"[^a-z ]"," ");
            phrase=Regex.Replace(phrase,@"\s+"," ").Trim();
            phrase=Regex.Replace(phrase,@"^(?:(?:partner|medic|please|can you|could you) )+","");
            phrase=Regex.Replace(phrase,@" please$","");
            if(Regex.IsMatch(phrase,@"^(?:take|check|feel|get) (?:the |a |his |their |patient s )?(?:radial )?pulse$"))return EMSOrder.Pulse;
            if(Regex.IsMatch(phrase,@"^(?:count|check|watch|measure) (?:the |his |their )?(?:respirations|breaths|breathing|respiratory rate)$"))return EMSOrder.Breathing;
            if(Regex.IsMatch(phrase,@"^(?:bring|get|pass|hand|fetch) (?:me )?(?:the |some |a )?(?:gauze|dressing|bandage)$"))return EMSOrder.Gauze;
            return EMSOrder.None;
        }
        public void Initialize(EMSTrainingController c)
        {
            owner=c;
            var prefab=Resources.Load<GameObject>("Crew/EMS partner");
            if(!prefab){Debug.LogError("EMS partner prefab missing");return;}
            body=Instantiate(prefab).transform;body.name="EMS partner";var bones=body.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>Array.Find(bones,b=>b.name==name);
            spine=Bone("spine04");head=Bone("head");shoulder=Bone("upperarm01.R");elbow=Bone("lowerarm01.R");wrist=Bone("wrist.R");
            var leg=Bone("upperleg01.R");var knee=Bone("lowerleg01.R");var foot=Bone("foot.R");
            foreach(var suffix in new[]{".L",".R"}){
                var thigh=Bone("upperleg01"+suffix);var shin=Bone("lowerleg01"+suffix);var ankle=Bone("foot"+suffix);
                thigh.rotation=Quaternion.AngleAxis(suffix==".R"?-30:-50,body.right)*thigh.rotation;
                shin.rotation=Quaternion.AngleAxis(suffix==".R"?108:122,body.right)*shin.rotation;
                ankle.rotation=Quaternion.AngleAxis(-35,body.right)*ankle.rotation;
            }
            var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach(var skin in skins){skin.updateWhenOffscreen=true;if(skin.name.Contains("casualsuit")){var block=new MaterialPropertyBlock();skin.GetPropertyBlock(block);block.SetColor("_BaseColor",new Color(.24f,.46f,.54f));skin.SetPropertyBlock(block);}}
            spine.rotation=Quaternion.AngleAxis(22,body.right)*spine.rotation;
            var leftShoulder=Bone("upperarm01.L");leftShoulder.rotation=Quaternion.AngleAxis(12,body.forward)*leftShoulder.rotation;
            spineRest=spine.localRotation;headRest=head.localRotation;shoulderRest=shoulder.localRotation;elbowRest=elbow.localRotation;
            float y=Mathf.Min(knee.position.y,Bone("lowerleg01.L").position.y);
            foreach(Transform child in body.Cast<Transform>().ToArray())child.localPosition+=Vector3.up*(.075f-y);
            var patientBones=c.patient.GetComponentsInChildren<Transform>(true);targetWrist=Array.Find(patientBones,b=>b.name=="wrist.R");otherWrist=Array.Find(patientBones,b=>b.name=="wrist.L");
            pad=c.QuestTools.Physical.Tools.First(t=>t.Kind==EMSProp.Dressing);body.gameObject.SetActive(false);
        }
        void ReleasePad()
        {
            if(!carry)return;carry=false;pad.PartnerCarrying=false;
            if(!pad.Held&&!pad.Attached){pad.Body.isKinematic=!owner.Case.Running;pad.Body.useGravity=true;}
        }
        public bool Request(EMSOrder order,string method)
        {
            if(order==EMSOrder.None||!body||!owner.Case.Running||!owner.Case.Dock3.Bedside||!owner.Calibrated||owner.Placement.Editing||owner.QuestTools.ReviewOpen)return false;
            if(Order!=EMSOrder.None){Message="Partner is busy. Cancel the current order to reassign.";return false;}
            if(order==EMSOrder.Gauze&&(pad.Held||pad.Attached||owner.QuestTools.Physical.RestingDressing==pad)){Message="Gauze is already in use.";return false;}
            Order=order;observed=activeTime=0;Message="Partner: "+NameOf(order)+". On it.";
            owner.Case.Record("crew-order",NameOf(order)+" ("+method+")");return true;
        }
        public void Cancel()
        {
            if(Order==EMSOrder.None)return;
            owner.Case.Record("crew-order-cancelled",NameOf(Order));ReleasePad();Order=EMSOrder.None;Message="Partner standing by.";
        }
        void Report(string response)
        {
            Reports++;LastReport=response;Message="Partner: "+response;owner.Case.Record("crew-report",response);Order=EMSOrder.None;ReleasePad();
        }
        void LateUpdate()
        {
            if(!owner||!body)return;
            var p=owner.patient;bool available=owner.Calibrated&&!owner.Placement.Editing&&owner.Case.Dock3.Bedside;
            body.gameObject.SetActive(available);
            if(encounter!=owner.Case.EncounterNumber){ReleasePad();encounter=owner.Case.EncounterNumber;Order=EMSOrder.None;Reports=0;LastReport="";Message="Partner standing by.";side=0;}
            if(!available)return;
            if(side==0){side=p.InverseTransformPoint(owner.QuestTools.Physical.Tray.position).x<0?-1:1;body.SetPositionAndRotation(p.TransformPoint(new Vector3(side*.63f,0,.53f)),Quaternion.LookRotation(-side*p.right,p.up));}
            if(!owner.Case.Running)return;
            float dt=Mathf.Min(Time.deltaTime,.10f);activeTime+=dt;
            var pulseWrist=side<0?targetWrist:otherWrist;
            var baseSpot=new Vector3(side*.63f,0,.53f);
            if(Order==EMSOrder.Pulse){var local=p.InverseTransformPoint(pulseWrist.position);baseSpot=new Vector3(local.x+side*.32f,0,local.z+.03f);}
            body.position=Vector3.MoveTowards(body.position,p.TransformPoint(baseSpot),dt*.48f);
            spine.localRotation=spineRest;head.localRotation=headRest;shoulder.localRotation=shoulderRest;elbow.localRotation=elbowRest;
            float effort=Order==EMSOrder.Pulse?Mathf.SmoothStep(0,1,Mathf.Clamp01(activeTime)):0;
            spine.rotation=Quaternion.AngleAxis(48*effort,body.right)*spine.rotation;
            head.rotation=Quaternion.AngleAxis(7+7*Mathf.Sin(owner.Case.Elapsed*.7f)+(Order==EMSOrder.Breathing?12:0),body.right)*head.rotation;
            if(Order==EMSOrder.None)return;
            if(Order==EMSOrder.Breathing){if(activeTime>=8){owner.Case.Dock3.Reassess();Report($"Respirations {owner.Case.Respirations} per minute.");}return;}
            if(Order==EMSOrder.Pulse){
                var site=pulseWrist.position+p.up*.021f;PointHand(site);
                if(Vector3.Distance(wrist.position,site)<.075f)observed+=dt;
                if(observed>=3){owner.Case.Dock3.Reassess();Report($"Pulse {owner.Case.Pulse} per minute.");}
                else if(activeTime>12)Report("I couldn't reach the wrist for a pulse.");
                return;
            }
            if(pad.Held||pad.Attached){Report(pad.Held&&carry?"You have the gauze.":"Gauze is already in use.");return;}
            if(!carry&&activeTime>.6f){carry=true;startPad=pad.transform.position;pad.PartnerCarrying=true;pad.Body.isKinematic=true;}
            if(carry){
                var offered=body.TransformPoint(new Vector3(.13f,.58f,.34f));PointHand(offered);
                var at=Vector3.Lerp(startPad,wrist.position+p.up*.018f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,2.1f,activeTime)));
                pad.transform.position=at;pad.Body.position=at;
                if(activeTime>2.1f)Message="Partner: Gauze here. Take it from my hand.";
            }
        }
        void PointHand(Vector3 goal)
        {
            var origin=shoulder.position;var dir=(goal-origin).normalized;
            float a=Vector3.Distance(origin,elbow.position),b=Vector3.Distance(elbow.position,wrist.position);
            float d=Mathf.Clamp(Vector3.Distance(goal,origin),Mathf.Abs(a-b)+.001f,a+b-.001f),x=(a*a-b*b+d*d)/(2*d);
            var pole=Vector3.ProjectOnPlane(body.right*.65f-body.up,dir).normalized;
            var bend=origin+dir*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-origin,bend-origin)*shoulder.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,origin+dir*d-elbow.position)*elbow.rotation;
        }
        void OnDestroy(){if(body)Destroy(body.gameObject);}
    }
}
