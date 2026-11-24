using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EMS.Training
{
    // Meta SDK hand meshes; app input only supplies a simple controller grasp pose.
    public sealed class EMSControllerHands:MonoBehaviour
    {
        EMSTrainingController owner;
        Transform visual;
        InputAction grip,trigger,tracked;
        readonly List<Transform> fingers=new List<Transform>();
        readonly List<Quaternion> rest=new List<Quaternion>();
        bool left;
        EMSOpticalHand optical;
        public void BindOptical(EMSOpticalHand input){optical=input;}
        bool woundContact;
        UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor direct;
        // The parent is the OpenXR grip pose, not the pointing ray. Meta's FBX
        // starts flat; a neutral controller grip has opposing palms and thumbs up.
        // Apply mirrored roll in grip space so wrist pronation remains one-to-one.
        public static Quaternion GripVisualRotation(bool isLeft)=>
            Quaternion.AngleAxis(isLeft?90:-90,Vector3.forward)*
            Quaternion.AngleAxis(180,Vector3.forward)*Quaternion.Euler(isLeft?0:180,isLeft?90:-90,0);
        public void Initialize(EMSTrainingController controller,bool isLeft)
        {
            owner=controller;left=isLeft;string device="<XRController>{"+(left?"LeftHand":"RightHand")+"}/";
            direct=GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>();
            grip=new InputAction("Virtual hand grip",InputActionType.Value,device+"grip");trigger=new InputAction("Virtual hand trigger",InputActionType.Value,device+"trigger");tracked=new InputAction("Virtual hand tracked",InputActionType.Button,device+"isTracked");grip.Enable();trigger.Enable();tracked.Enable();
            var prefab=Resources.Load<GameObject>("Hands/Meta"+(left?"Left":"Right"));
            if(!prefab){Debug.LogWarning("Meta controller hand visual not packaged");return;}
            visual=Instantiate(prefab,transform).transform;
            visual.localRotation=GripVisualRotation(left);visual.localPosition=new Vector3(0,-.025f,-.045f);
            foreach(var bone in visual.GetComponentsInChildren<Transform>(true))
            {
                string n=bone.name.ToLowerInvariant();
                if(n.StartsWith("b_")&&(n.EndsWith("1")||n.EndsWith("2")||n.EndsWith("3"))&&(n.Contains("index")||n.Contains("middle")||n.Contains("ring")||n.Contains("pinky")))
                {fingers.Add(bone);rest.Add(bone.localRotation);}
            }
        }
        public bool CanOperate=>direct&&direct.enabled&&((optical&&optical.Optical)||(visual&&visual.gameObject.activeInHierarchy));
        public Vector3 Palm=>direct.transform.position;
        public float Grasp=>optical&&optical.Optical?optical.Curl:grip.ReadValue<float>();
        public float Forefinger=>optical&&optical.Optical?optical.HeldSqueeze:trigger.ReadValue<float>();
        public bool Empty=>!direct.hasSelection;
        public bool Holds(EMSPhysicalTool tool)=>direct.hasSelection&&direct.interactablesSelected[0]==(UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)tool.Grab;
        public bool Presses(EMSPhysicalTool pad)
        {
            return CanOperate&&Empty&&pad.PalmOnPad(Palm);
        }
        void LateUpdate()
        {
            if(!visual)return;
            var help=GetComponentInChildren<EMSControllerHelp>();
            visual.gameObject.SetActive((!optical||!optical.Optical)&&(Application.isEditor||tracked.IsPressed())&&owner.QuestControls&&owner.QuestControls.HasFocus&&(!help||!help.Visible));
            float curl=grip.ReadValue<float>(),press=trigger.ReadValue<float>();
            for(int i=0;i<fingers.Count;i++){float value=fingers[i].name.ToLowerInvariant().Contains("index")?Mathf.Max(curl,press):curl;fingers[i].localRotation=rest[i]*Quaternion.AngleAxis(-55*value,Vector3.forward);}
            bool touching=CanOperate&&owner.QuestTools&&owner.QuestTools.Physical&&owner.QuestTools.Physical.Active&&owner.wound&&direct&&!direct.hasSelection&&Vector3.Distance(direct.transform.position,owner.wound.position)<.08f;
            if(touching&&owner.QuestTools.Physical.RestingDressing&&Presses(owner.QuestTools.Physical.RestingDressing))touching=false;
            if(touching&&!woundContact)owner.ReactToPatientContact(EMSDemoReaction.WoundStartle);
            woundContact=touching;
        }
        void OnDestroy(){grip?.Dispose();trigger?.Dispose();tracked?.Dispose();}
    }
}
