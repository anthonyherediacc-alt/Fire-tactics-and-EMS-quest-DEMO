using System.Collections.Generic;
using System.Linq;
using Oculus.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EMS.Training
{
    // Integration only: Meta supplies the meshes, authored animation and tooltip prefab.
    // The app supplies its action names and when help is appropriate to show.
    [DefaultExecutionOrder(-20)]
    public sealed class EMSControllerHelp : MonoBehaviour, IActiveState
    {
        EMSTrainingController owner;
        Transform grip,head,content;
        Animator animator;
        readonly List<InputAction> inputs=new List<InputAction>();
        readonly List<RectTransform> labels=new List<RectTransform>();
        readonly Collider[] overlaps=new Collider[24];
        InputAction trigger,gripValue,stick,primary,secondary,menu;
        Vector3 previousPosition;
        Quaternion previousRotation;
        float settled,quietAfter;
        bool initialized;
        public bool Active {get;private set;}
        public bool Visible=>content&&content.gameObject.activeInHierarchy;
        public Transform Content=>content;
        public Animator ModelAnimator=>animator;
        public bool Left {get;private set;}
        InputAction Read(string name,string path)
        {var action=new InputAction(name,InputActionType.Value,path);action.Enable();inputs.Add(action);return action;}
        public void Initialize(EMSTrainingController controller,Transform controllerGrip,bool left)
        {
            owner=controller;grip=controllerGrip;head=owner.viewCamera.transform;Left=left;
            string device="<XRController>{"+(left?"LeftHand":"RightHand")+"}/";
            trigger=Read("Help trigger",device+"trigger");gripValue=Read("Help grip",device+"grip");stick=Read("Help stick",device+"primary2DAxis");
            primary=Read("Help primary",device+"primaryButton");secondary=Read("Help secondary",device+"secondaryButton");menu=Read("Help menu",device+"menu");
            content=new GameObject("Meta controller help content").transform;content.SetParent(transform,false);
            var model=Instantiate(Resources.Load<GameObject>("ControllerHelp/MetaTouchPlus"+(left?"Left":"Right")),content);
            animator=model.GetComponent<Animator>();
            var canvasObject=new GameObject("Meta controller callouts",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));canvasObject.transform.SetParent(content,false);
            canvasObject.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var group=canvasObject.GetComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;
            foreach(var title in new[]{"Index trigger","Side grip",left?"Y button":"B button","Thumbstick"})
            {
                var go=Instantiate(Resources.Load<GameObject>("ControllerHelp/MetaTooltip"),canvasObject.transform);
                go.name=title;var rect=(RectTransform)go.transform;rect.localScale=Vector3.one*.00072f;
                foreach(var text in go.GetComponentsInChildren<TMP_Text>(true))
                    text.text=text.name=="Title"?title:title=="Index trigger"?"Place / press / use":title=="Side grip"?"Grab tool / limb / panel":title=="Thumbstick"?"Turn / panel distance":"Recall panels";
                labels.Add(rect);
            }
            // Meta's state tracker owns the model + tooltip visibility lifecycle.
            var tracker=gameObject.AddComponent<ActiveStateTracker>();tracker.InjectAllActiveStateTracker(this);
            tracker.InjectOptionalGameObjects(new List<GameObject>{content.gameObject});tracker.InjectOptionalMonoBehaviours(new List<MonoBehaviour>());
            previousPosition=grip.position;previousRotation=grip.rotation;initialized=true;
        }
        void Update()
        {
            if(!initialized)return;
            float dt=Mathf.Max(Time.unscaledDeltaTime,.001f);
            float speed=Vector3.Distance(previousPosition,grip.position)/dt;
            float spin=Quaternion.Angle(previousRotation,grip.rotation)/dt;
            previousPosition=grip.position;previousRotation=grip.rotation;
            bool busy=!owner.QuestControls||!owner.QuestControls.CanShowControllerHelp(grip);
            if(busy)quietAfter=Time.unscaledTime+1.1f;
            Vector3 offset=grip.position-head.position;
            // Torso proximity is estimated from gravity and the headset, not body tracking.
            bool nearBody=Vector3.ProjectOnPlane(offset,Vector3.up).magnitude<(Active?.43f:.37f)&&offset.y<-.10f&&offset.y>-.80f&&offset.magnitude>.22f;
            bool looking=Vector3.Dot(head.forward,offset.normalized)>Mathf.Cos((Active?33:25)*Mathf.Deg2Rad);
            bool nearPatient=false;
            if(owner.Calibrated&&!owner.Placement.Editing)
            {
                int count=Physics.OverlapSphereNonAlloc(grip.position,.18f,overlaps,~0,QueryTriggerInteraction.Collide);
                for(int i=0;i<count;i++)if(overlaps[i]&&overlaps[i].transform.IsChildOf(owner.patient)){nearPatient=true;break;}
            }
            bool candidate=!busy&&nearBody&&looking&&!nearPatient&&speed<.35f&&spin<110&&Time.unscaledTime>=quietAfter;
            settled=candidate?settled+Time.unscaledDeltaTime:0;Active=candidate&&settled>=.55f;
            if(!Active)return;
            // Preserve Meta's authored blend trees; only adapt Unity Input System values.
            animator.SetFloat("Trigger",trigger.ReadValue<float>());animator.SetFloat("Grip",gripValue.ReadValue<float>());
            var axis=stick.ReadValue<Vector2>();animator.SetFloat("Joy X",axis.x);animator.SetFloat("Joy Y",axis.y);
            animator.SetFloat("Button 1",primary.ReadValue<float>());animator.SetFloat("Button 2",secondary.ReadValue<float>());animator.SetFloat("Button 3",menu.ReadValue<float>());
        }
        void LateUpdate()
        {
            if(!initialized||!Active)return;
            // Small readable callouts accompany this inspected controller, never the patient station.
            Vector3 center=grip.position+Vector3.up*.025f;
            var facing=Quaternion.LookRotation(center-head.position,head.up);
            for(int i=0;i<labels.Count;i++)
            {
                float x=i<2?-.14f:.14f,y=(i%2==0?.055f:-.015f);
                labels[i].SetPositionAndRotation(center+facing*new Vector3(x,y,0),facing);
            }
        }
        void OnDisable(){Active=false;settled=0;if(content)content.gameObject.SetActive(false);}
        void OnDestroy(){foreach(var action in inputs)action.Dispose();}
    }
}
