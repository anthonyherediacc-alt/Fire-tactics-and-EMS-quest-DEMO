using System;
using UnityEngine;

namespace EMS.Training
{
    public enum Dock3Mode { Practice, Combined, FireOnly, EMSOnly }
    public enum Dock3Role { Fire, EMS }

    // One incident survives a change of lead. The EMS case owns the clock and patient.
    public sealed class Dock3Incident
    {
        readonly EMSCase scene;
        readonly float[] heat = new float[3];
        public Dock3Mode Mode { get; private set; }
        public Dock3Role Lead { get; private set; }
        public bool Active => Mode != Dock3Mode.Practice;
        public bool FireOut => heat[0] + heat[1] + heat[2] <= 0;
        public int RouteStop { get; private set; }
        float bayArrival;
        bool spread;
        public ResponseMissionDefinition Definition {get; set;}
        public bool AtIncident => Definition!=null && RouteStop >= Definition.route.Length-1;
        public bool Released { get; private set; }
        public bool Reassessed { get; private set; }
        public bool Bedside => !Active || (Lead == Dock3Role.EMS && Released);
        public bool CanSwitch => Mode == Dock3Mode.Combined && Released && Lead == Dock3Role.Fire && !scene.Complete;
        public bool CanCallTransport => !Active || (Bedside && scene.Trauma.BleedingStopped && Reassessed);
        public bool Ready => Released && scene.Trauma.BleedingStopped && Reassessed && scene.Trauma.TransportRequested;
        public float HandoffAt { get; private set; }
        public string HandoffSummary => "Fire handoff " + TimeSpan.FromSeconds(Math.Max(0,HandoffAt)).ToString(@"m\:ss") + " · Transport " + TimeSpan.FromSeconds(scene.Elapsed).ToString(@"m\:ss") + (Mode == Dock3Mode.Combined ? " · Both roles played" : Mode == Dock3Mode.FireOnly ? " · Simulated EMS" : " · Simulated Fire");
        public string Outcome { get; private set; }
        public float Heat(int zone) => heat[zone];

        public Dock3Incident(EMSCase owner) { scene = owner; }

        internal void Reset(Dock3Mode mode)
        {
            Mode = mode;
            Lead = mode == Dock3Mode.EMSOnly ? Dock3Role.EMS : Dock3Role.Fire;
            Released = mode == Dock3Mode.EMSOnly;
            Reassessed = false;
            RouteStop = Released ? Definition.route.Length-1 : 0;
            bayArrival = 0;
            spread = Released;
            HandoffAt = Released ? 0 : -1;
            Outcome = null;
            for (int i = 0; i < heat.Length; i++) heat[i] = !Released && i==0 ? 1 : 0;
            if (Active) scene.Record("dock3-dispatch", Definition.scenarioId+" rev "+Definition.revision+" · "+Definition.dispatch+" "+mode);
            if (Released) scene.Record("dock3-handoff", "Simulated Fire crew. "+Definition.handoff);
        }

        public bool AdvanceRoute()
        {
            if (!Active || !scene.Running || Lead!=Dock3Role.Fire || AtIncident) return false;
            RouteStop++;
            scene.Record("dock3-arrival",Definition.route[RouteStop].id+" · "+Definition.route[RouteStop].label);
            if(RouteStop==Math.Max(1,Definition.route.Length-2))
            {
                heat[1]=.74f;
                scene.Record("dock3-spread","Vehicle fire has extended to the nearest freight.");
            }
            if(AtIncident)bayArrival=scene.Elapsed;
            return true;
        }

        public bool Switch()
        {
            if (!CanSwitch || !scene.Running) return false;
            Lead = Dock3Role.EMS;
            scene.Record("dock3-lead", Lead + " assumed by player");
            return true;
        }

        public void Suppress(int zone, float seconds)
        {
            if (!Active || !AtIncident || Lead != Dock3Role.Fire || !scene.Running || zone < 0 || zone >= heat.Length ||
                heat[zone] <= 0 || !float.IsFinite(seconds) || seconds <= 0) return;
            heat[zone] = Mathf.Max(0, heat[zone] - seconds / Definition.suppressionSeconds);
            if (FireOut) scene.Record("dock3-fire", "Player extinguished the vehicle and all burning stock.");
        }

        public bool ReleasePatient()
        {
            if (!Active || Lead != Dock3Role.Fire || !scene.Running || !FireOut || Released) return false;
            HandoffAt = scene.Elapsed;
            Released = true;
            scene.Record("dock3-handoff", "Player Fire crew. "+Definition.handoff);
            return true;
        }

        internal void Reassess()
        {
            if (!Active || !scene.Running || !Bedside || Reassessed || !scene.Trauma.BleedingStopped) return;
            Reassessed = true;
            scene.Record("dock3-reassessment", "EMS obtained a new pulse, breathing or vital-sign finding after hemorrhage control.");
        }

        internal void Tick()
        {
            if (!Active || !scene.Running) return;
            if (AtIncident && !spread && scene.Elapsed-bayArrival>=Definition.spreadDelay)
            {
                spread=true;
                if(heat[1]>.08f){heat[2]=.62f;scene.Record("dock3-spread","Burning freight extended to the adjacent stack.");}
            }
            if (!scene.Trauma.BleedingStopped) Reassessed = false;
            if (Mode != Dock3Mode.FireOnly || !Released) return;
            float sinceHandoff = scene.Elapsed - HandoffAt;
            if (sinceHandoff >= 3 && !scene.Trauma.BleedingStopped)
            {
                scene.Trauma.Apply("dressing");
                scene.Record("dock3-simulated-ems", "Receiving crew reports bleeding controlled.");
            }
            if (sinceHandoff >= 6 && !Reassessed)
            {
                Reassessed = true;
                scene.Record("dock3-simulated-ems", "Receiving crew reports reassessment and transport request.");
                scene.Trauma.Apply("transport");
                Finish();
            }
        }

        public bool Finish()
        {
            if (!Active || !scene.Running || !Ready || (Mode != Dock3Mode.FireOnly && Lead != Dock3Role.EMS)) return false;
            Outcome = scene.Trauma.Critical ? "Fire out · critical patient handed to transport" : "Fire out · patient ready for transport";
            scene.CloseDock3(Outcome);
            return true;
        }

        public string Objective
        {
            get
            {
                if (Outcome != null) return Outcome;
                if (!Released && Lead == Dock3Role.EMS) return "EMS staged at the handoff point.";
                if (!AtIncident) return Definition.route[RouteStop].cue;
                if (!FireOut) return "Aim at the burning car and stock. Hold trigger or pinch to spray.";
                if (!Released) return "Fire out. Give the patient handoff to EMS.";
                if (Mode == Dock3Mode.FireOnly) return "Simulated EMS crew is preparing the patient for transport.";
                if (Lead == Dock3Role.Fire) return "Patient released. Switch to EMS for bedside care.";
                if (!scene.Trauma.BleedingStopped) return "Driver received. Assess the burns and control the thigh bleeding.";
                if (!Reassessed) return "Bleeding controlled. Obtain a fresh finding or ask your partner.";
                if (!scene.Trauma.TransportRequested) return "Use the transport radio when ready.";
                return "Transport crew ready. Give the final handoff.";
            }
        }
    }
}
