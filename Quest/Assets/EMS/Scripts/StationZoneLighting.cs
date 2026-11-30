using System;
using UnityEngine;

namespace EMS.Training
{
    // An exposure gain on the station material only, with a warm indoor bounce term.
    // Clinical observations, passthrough, and printed signs keep their own color response.
    [Serializable]
    internal sealed class StationZoneLighting
    {
        [SerializeField] Vector2 interiorMinimum;
        [SerializeField] Vector2 interiorMaximum;
        [SerializeField] float transitionMargin;
        [SerializeField] float adaptationSeconds;
        [SerializeField] float exteriorGain;
        [SerializeField] float interiorGain;
        [SerializeField] Vector3 daylight;
        [SerializeField] Vector3 shelfBounce;
        static readonly int ZoneId=Shader.PropertyToID("_EMSStationInterior");
        static readonly int LightId=Shader.PropertyToID("_EMSStationDaylight");
        static readonly int BounceId=Shader.PropertyToID("_EMSStationBounce");
        static readonly int GainId=Shader.PropertyToID("_EMSStationGain");

        float gain;
        float submitted = -1;
        public float Gain => gain;

        public static StationZoneLighting Load()
        {
            var source=Resources.Load<TextAsset>("Station3Lighting");
            var lighting=source ? JsonUtility.FromJson<StationZoneLighting>(source.text) : null;
            if(lighting==null || !(lighting.transitionMargin>0 && lighting.adaptationSeconds>0 &&
                lighting.interiorMinimum.x<lighting.interiorMaximum.x && lighting.interiorMinimum.y<lighting.interiorMaximum.y &&
                lighting.exteriorGain>0 && lighting.interiorGain>=lighting.exteriorGain))
                throw new InvalidOperationException("Station3Lighting.json contains invalid exposure settings.");

            Shader.SetGlobalVector(ZoneId,new Vector4(lighting.interiorMinimum.x,lighting.interiorMinimum.y,
                lighting.interiorMaximum.x,lighting.interiorMaximum.y));
            Shader.SetGlobalVector(LightId,lighting.daylight);
            Shader.SetGlobalVector(BounceId,lighting.shelfBounce);
            lighting.gain=lighting.exteriorGain;
            lighting.PresentGain();
            return lighting;
        }

        public void Adapt(Vector3 localEye,float dt,bool immersive)
        {
            var point=new Vector2(localEye.x,localEye.z);
            var toBounds=Vector2.Min(point-interiorMinimum,interiorMaximum-point);
            float inside=immersive ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(-transitionMargin,transitionMargin,
                Mathf.Min(toBounds.x,toBounds.y))) : 0;
            float target=Mathf.Lerp(exteriorGain,interiorGain,inside);
            gain=target+(gain-target)*Mathf.Exp(-Mathf.Min(.10f,dt)/adaptationSeconds);
            PresentGain();
        }

        void PresentGain()
        {
            if(Mathf.Abs(gain-submitted)<.0005f)return;
            submitted=gain;
            Shader.SetGlobalFloat(GainId,gain);
        }
    }
}
