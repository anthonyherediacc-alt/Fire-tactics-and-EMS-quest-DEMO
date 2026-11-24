using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EMS.Training
{
    // Explicit one-controller, distance-preserving panel move. The patient is never reparented.
    public sealed class EMSPanelHandle : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        Transform panel,controller;
        Vector3 offset;
        Quaternion rotation;
        Action committed;
        EMSRoundedImage surface;
        TextMeshProUGUI label;
        bool hovered;
        public bool Moving=>controller;
        public Transform Panel=>panel;
        public const float DepthSpeed=2.2f;
        public static EMSPanelHandle Create(Canvas canvas,float x,float y,float width,Action onCommit)
        {
            var go=new GameObject("Move panel handle",typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(canvas.transform,false);
            r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,38);
            var h=go.AddComponent<EMSPanelHandle>();h.panel=canvas.transform;h.committed=onCommit;
            h.surface=go.AddComponent<EMSRoundedImage>();h.surface.Radius=19;h.surface.color=EMSUIStyle.Secondary;
            var t=new GameObject("Grip instruction",typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(r,false);t.anchorMin=Vector2.zero;t.anchorMax=Vector2.one;t.offsetMin=new Vector2(12,2);t.offsetMax=new Vector2(-12,-2);
            h.label=t.gameObject.AddComponent<TextMeshProUGUI>();h.label.font=Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF");h.label.fontSize=17;h.label.alignment=TextAlignmentOptions.Center;h.label.raycastTarget=false;h.label.richText=false;h.Refresh();return h;
        }
        public bool BeginMove(Transform hand)
        {
            if(!hand||Moving||!isActiveAndEnabled)return false;
            controller=hand;offset=Quaternion.Inverse(hand.rotation)*(panel.position-hand.position);rotation=Quaternion.Inverse(hand.rotation)*panel.rotation;Refresh();return true;
        }
        public void Move(float depthInput=0)
        {
            if(!controller)return;
            if(Mathf.Abs(depthInput)>.12f)
            {
                float distance=offset.magnitude;float next=Mathf.Clamp(distance+depthInput*Time.unscaledDeltaTime*DepthSpeed,.35f,3.5f);
                if(distance>.01f)offset*=next/distance;
            }
            ApplyPose();
        }
        void ApplyPose(){if(controller)panel.SetPositionAndRotation(controller.position+controller.rotation*offset,controller.rotation*rotation);}
        [BeforeRenderOrder(10000)] void BeforeRender(){ApplyPose();}
        void OnEnable(){Application.onBeforeRender+=BeforeRender;}
        public void EndMove(){if(!controller)return;controller=null;committed?.Invoke();Refresh();}
        public void OnPointerEnter(PointerEventData data){hovered=true;Refresh();}
        public void OnPointerExit(PointerEventData data){hovered=false;Refresh();}
        void Refresh(){if(!surface)return;surface.color=Moving?EMSUIStyle.Blue:hovered?new Color32(194,216,249,255):EMSUIStyle.Secondary;label.color=Moving?Color.white:EMSUIStyle.Ink;label.text=Moving?"Release grip to leave here":"Grip to move panel";}
        void OnDisable(){Application.onBeforeRender-=BeforeRender;EndMove();hovered=false;Refresh();}
    }
}
