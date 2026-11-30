using System;
using UnityEngine;

namespace EMS.Training
{
    [Serializable]
    internal sealed class StationControlProfile
    {
        [SerializeField] float walkMetresPerSecond;
        [SerializeField] float turnDegrees;
        [SerializeField] float stickDeadZone;
        [SerializeField] float turnRelease;
        [SerializeField] float turnEngage;
        [SerializeField] float vignetteFadeSeconds;
        [SerializeField] float mildVignette;
        [SerializeField] float strongVignette;
        [SerializeField] float nozzleContactPulse;
        [SerializeField] float nozzlePulseSeconds;

        public float WalkSpeed => walkMetresPerSecond;
        public float TurnDegrees => turnDegrees;
        public float DeadZone => stickDeadZone;
        public float TurnRelease => turnRelease;
        public float TurnEngage => turnEngage;
        public float VignetteFadeSeconds => vignetteFadeSeconds;
        public float NozzleContactPulse => nozzleContactPulse;
        public float NozzlePulseSeconds => nozzlePulseSeconds;
        public float VignetteStrength(int level) => level==2 ? strongVignette : level==1 ? mildVignette : 0;

        public static StationControlProfile Load()
        {
            var asset=Resources.Load<TextAsset>("Station3Controls");
            var data=asset ? JsonUtility.FromJson<StationControlProfile>(asset.text) : null;
            if(data==null || !(data.walkMetresPerSecond>0 && data.walkMetresPerSecond<=3 &&
                data.turnDegrees>0 && data.turnDegrees<=90 && data.stickDeadZone>0 && data.stickDeadZone<.5f &&
                data.turnRelease>0 && data.turnRelease<data.turnEngage && data.turnEngage<1 &&
                data.vignetteFadeSeconds>0 && data.vignetteFadeSeconds<=1 &&
                data.mildVignette>0 && data.mildVignette<=data.strongVignette && data.strongVignette<=1 &&
                data.nozzleContactPulse>0 && data.nozzleContactPulse<=1 &&
                data.nozzlePulseSeconds>0 && data.nozzlePulseSeconds<=.25f))
                throw new InvalidOperationException("Station3Controls.json contains an invalid interaction setting.");
            return data;
        }
    }
}
