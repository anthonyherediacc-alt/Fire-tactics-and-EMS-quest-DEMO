using System;
using System.Globalization;
using System.Text;
namespace EMS.Training
{
    public static class EMSObservationText
    {
        public static string Format(EMSCase session)
        {
            var latest=session.LatestObservation;
            if(latest==null)return "No observations recorded for this encounter.\n\nUse Care actions to record an assessment.\n\nValues appear only when an assessment is confirmed.";
            var text=new StringBuilder();
            Append(text,latest,"LATEST",Math.Max(0,session.Elapsed-latest.seconds));
            var previous=session.PreviousObservation;
            if(previous!=null){text.AppendLine();Append(text,previous,"PREVIOUS",null);}
            else text.AppendLine("\nReassess to record a comparison.");
            text.Append("\nAuthored case values · instructor confirmed");return text.ToString();
        }
        static void Append(StringBuilder text,ObservationSnapshot snapshot,string heading,float? age)
        {
            text.Append(heading+"  "+TimeSpan.FromSeconds(snapshot.seconds).ToString(@"mm\:ss"));
            if(age.HasValue)text.Append("  ("+age.Value.ToString("0",CultureInfo.InvariantCulture)+" exercise s ago)");
            text.AppendLine();text.AppendLine($"HR {snapshot.pulseBpm} bpm    BP {snapshot.systolicMmHg}/{snapshot.diastolicMmHg} mmHg");
            text.AppendLine($"RR {snapshot.respirationsPerMinute}/min    SpO2 {snapshot.saturationPercent}%    Temp {snapshot.temperatureCelsius.ToString("0.0",CultureInfo.InvariantCulture)} C");
        }
    }
}
