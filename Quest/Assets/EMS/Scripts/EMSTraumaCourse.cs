using System;

namespace EMS.Training
{
    // Authored, ungraded scenario progression. These time/response choices are not physiology.
    [Serializable]
    public sealed class EMSTraumaCourse
    {
        public const string Source = "AEMS Central Arizona Regional EMS Guidelines 2026, pp.60/67; Scottsdale adoption/review unverified";
        public float Exposure { get; private set; }
        public float StableSeconds { get; private set; }
        public bool Pressure { get; private set; }
        public bool Dressing { get; private set; }
        public bool Tourniquet { get; private set; }
        public bool Oxygen { get; private set; }
        public bool Warmth { get; private set; }
        public bool TransportRequested { get; private set; }
        public bool Critical => Exposure >= 1;
        public bool Worsening => Exposure >= .5f;
        public bool BleedingStopped => Tourniquet || Dressing;
        public bool Stabilized => BleedingStopped && StableSeconds >= 12 && !Critical;
        public string State => Critical ? "Critical — urgent transport" : Stabilized ? "Bleeding controlled — reassess / transport" : Worsening ? "Worsening perfusion" : "Responsive / active bleeding";
        public void Reset() { Exposure=StableSeconds=0;Pressure=Dressing=Tourniquet=Oxygen=Warmth=TransportRequested=false; }
        public void SetPressure(bool value) { Pressure=value; }
        public bool Apply(string action)
        {
            switch(action)
            {
                case "dressing": if(Dressing)return false;Dressing=true;break;
                case "tourniquet": if(Tourniquet)return false;Tourniquet=true;break;
                case "oxygen": if(Oxygen)return false;Oxygen=true;break;
                case "warmth": if(Warmth)return false;Warmth=true;break;
                case "transport": if(TransportRequested)return false;TransportRequested=true;break;
                default:return false;
            }
            return true;
        }
        public void Remove(string action) { if(action=="oxygen")Oxygen=false;else if(action=="warmth")Warmth=false;else if(action=="dressing")Dressing=false; }
        public void Tick(float dt,float secondsToCritical)
        {
            if(dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(BleedingStopped){StableSeconds+=dt;return;}
            StableSeconds=0;
            // Pressure reduces progression only while maintained; never claims measured force.
            Exposure=Math.Min(1,Exposure+dt/Math.Max(30,secondsToCritical)*(Pressure?.18f:1));
        }
    }
}
