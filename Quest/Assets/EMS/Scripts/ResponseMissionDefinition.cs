using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EMS.Training
{
    [Serializable] public sealed class ResponseStop
    {
        public string id, label, anchor, cue;
        public Vector3 localOffset;
    }

    [Serializable] public sealed class ResponseMissionDefinition
    {
        public int schemaVersion, revision;
        public string scenarioId, title, dispatch, handoff, environment, vehicle;
        public ResponseStop[] route;
        public float spreadDelay, suppressionSeconds;

        public static bool TryRead(string json,out ResponseMissionDefinition result,out string error)
        {
            result=null;
            try
            {
                var d=JsonUtility.FromJson<ResponseMissionDefinition>(json);
                if(d==null || d.schemaVersion!=1 || d.revision<1 || string.IsNullOrWhiteSpace(d.scenarioId)) throw new FormatException("Supply a scenario ID, a revision and schema version 1.");
                if(new[]{d.title,d.dispatch,d.handoff,d.environment,d.vehicle}.Any(string.IsNullOrWhiteSpace))throw new FormatException("Title, dispatch, handoff and both models are required.");
                if(d.route==null || d.route.Length<2 || d.route.Length>16)throw new FormatException("Use between 2 and 16 stops.");
                var ids=new HashSet<string>();
                foreach(var s in d.route)
                {
                    if(s==null || new[]{s.id,s.label,s.anchor,s.cue}.Any(string.IsNullOrWhiteSpace) || !ids.Add(s.id))throw new FormatException("Each stop needs a unique ID, label, scene anchor and cue.");
                    if(!float.IsFinite(s.localOffset.sqrMagnitude))throw new FormatException("Stop offsets must be finite.");
                }
                if(!float.IsFinite(d.spreadDelay)||d.spreadDelay<=0||!float.IsFinite(d.suppressionSeconds)||d.suppressionSeconds<=0)throw new FormatException("Fire timings must be finite and positive.");
                result=d;error=null;return true;
            }
            catch(Exception e){error=e.Message;return false;}
        }
    }
}
