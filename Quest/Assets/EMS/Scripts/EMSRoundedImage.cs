using UnityEngine;
using UnityEngine.UI;

namespace EMS.Training
{
    // Original procedural geometry: no downloaded artwork or platform UI assets.
    public sealed class EMSRoundedImage : UnityEngine.UI.Image
    {
        public float Radius=18;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=GetPixelAdjustedRect();float radius=Mathf.Clamp(Radius,0,Mathf.Min(r.width,r.height)*.5f);
            var v=UIVertex.simpleVert;v.color=color;v.uv0=new Vector2(.5f,.5f);v.position=r.center;vh.AddVert(v);
            const int segments=8;int count=0;
            for(int corner=0;corner<4;corner++)
            {
                var center=new Vector2(corner==0||corner==3?r.xMax-radius:r.xMin+radius,corner<2?r.yMax-radius:r.yMin+radius);
                for(int step=0;step<=segments;step++)
                {
                    float angle=(corner*90+step*90f/segments)*Mathf.Deg2Rad;
                    v.position=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;vh.AddVert(v);count++;
                }
            }
            for(int i=1;i<=count;i++)vh.AddTriangle(0,i,i==count?1:i+1);
        }
        public override bool IsRaycastLocationValid(Vector2 screenPoint,Camera eventCamera)
        {
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screenPoint,eventCamera,out var p))return false;
            var r=rectTransform.rect;float rad=Mathf.Clamp(Radius,0,Mathf.Min(r.width,r.height)*.5f);
            var delta=new Vector2(Mathf.Max(Mathf.Abs(p.x-r.center.x)-(r.width*.5f-rad),0),Mathf.Max(Mathf.Abs(p.y-r.center.y)-(r.height*.5f-rad),0));
            return r.Contains(p)&&delta.sqrMagnitude<=rad*rad;
        }
    }
    public static class EMSUIStyle
    {
        public static readonly Color Ink=new Color32(28,34,43,255),Muted=new Color32(87,99,116,255),Blue=new Color32(20,100,220,255);
        public static readonly Color Surface=new Color32(240,244,249,250),Secondary=new Color32(218,227,239,255);
        public static void Button(UnityEngine.UI.Button button)
        {
            var c=button.colors;c.normalColor=Color.white;c.highlightedColor=new Color(.86f,.92f,1);c.pressedColor=new Color(.68f,.79f,.95f);c.disabledColor=new Color(.65f,.68f,.74f,.7f);c.fadeDuration=.08f;button.colors=c;
        }
    }
}
