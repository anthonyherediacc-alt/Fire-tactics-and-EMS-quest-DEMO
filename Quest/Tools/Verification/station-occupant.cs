var messages = new System.Collections.Generic.List<string>();
void Check(bool condition, string description)
{
    messages.Add((condition ? "PASS " : "FAIL ") + description);
}
var source = Resources.Load<TextAsset>("StationDressingProfile");
if (!source) throw new System.InvalidOperationException("StationDressingProfile missing from Resources.");
var document = Newtonsoft.Json.Linq.JObject.Parse(source.text);
EMS.Training.StationDressingPlan Read(Newtonsoft.Json.Linq.JObject doc)
{
    if (!EMS.Training.StationDressingPlan.TryRead(doc.ToString(), out var plan, out var error))
        throw new System.InvalidOperationException(error);
    return plan;
}
string[] Signature(EMS.Training.StationDressingPlan plan)
{
    return plan.Placements.Select(p => System.FormattableString.Invariant(
        $"{p.MountId}/{p.ContentId}/{p.Pass}/{p.Position.x}/{p.Position.y}/{p.Position.z}/{p.Yaw:R}/{p.ViewPriority}/{p.WindTag}")).ToArray();
}
var originalRandom = JsonUtility.ToJson(UnityEngine.Random.state);
var plan = Read(document);
Check(plan.Occupant.WealthTier == EMS.Training.OccupantWealthTier.WorkingClass &&
    plan.Occupant.RepairStyle == EMS.Training.OccupantRepairStyle.DiyPatchwork &&
    plan.Occupant.EmotionalTone == EMS.Training.OccupantEmotionalTone.Utilitarian &&
    Mathf.Abs(plan.Occupant.Tidiness - .22f) < .0001f && Mathf.Abs(plan.Occupant.MaintenanceHabit - .55f) < .0001f,
    "Canonical data identifies the immutable, independent occupant parameters");
Check(plan.Placements.Count(p => p.Pass == EMS.Training.StationDressingPass.Functional) == 3,
    "The fixed receiving board and both shelf mounts fill first");
Check(plan.Placements.Any(p => p.ContentId == "kinetic-notice" && p.WindTag == "desert_crosswind") &&
    plan.Placements.Any(p => p.ContentId == "sill-repair"), "The surface history pass accepts the authored repair and wind tags");
Check(Signature(plan).SequenceEqual(Signature(Read(document))), "Repeated planning gives the exact same placements and angles");
Check(originalRandom == JsonUtility.ToJson(UnityEngine.Random.state), "Planning leaves Unity's shared random state alone");
var reversed = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
foreach (string list in new[] { "Mounts", "Catalog" })
    reversed[list] = new Newtonsoft.Json.Linq.JArray(reversed[list].Children().Reverse().Select(item => item.DeepClone()));
Check(Signature(plan).SequenceEqual(Signature(Read(reversed))), "Reordering input lists leaves the seeded plan unchanged");
var tidy = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
tidy["tidiness"] = 1;
var withoutClutter = Read(tidy);
Check(withoutClutter.Placements.All(p => p.Pass != EMS.Training.StationDressingPass.Behavioral) &&
    withoutClutter.Placements.Count == plan.Placements.Count(p => p.Pass != EMS.Training.StationDressingPass.Behavioral),
    "Tidiness changes behavioral clutter and preserves fixed fixtures and wear");
var unstaffed = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
unstaffed["occupant_archetype"] = "closed_shift";
Check(Read(unstaffed).Placements.Count(p => p.Pass == EMS.Training.StationDressingPass.Behavioral) <
    plan.Placements.Count(p => p.Pass == EMS.Training.StationDressingPass.Behavioral), "The occupant archetype affects narrative dressing at fixed tidiness");
var affluent = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
affluent["wealth_tier"] = "affluent";
var affluentPlan = Read(affluent);
Check(affluentPlan.Tidiness == plan.Tidiness && affluentPlan.MaintenanceHabit == plan.MaintenanceHabit &&
    SurfaceCount(affluentPlan) == SurfaceCount(plan), "Wealth preserves authored tidiness, maintenance and wear");
int SurfaceCount(EMS.Training.StationDressingPlan record) =>
    record.Placements.Count(p => p.Pass == EMS.Training.StationDressingPass.SurfaceHistory);

var pristine = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
pristine["maintenance_habit"] = 1;
Check(Read(pristine).Placements.All(p => p.ContentId is not ("sill-repair" or "shelf-wear" or "bollard-scuff")),
    "High maintenance removes authored scuff and repair threshold items");
var noWind = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
noWind.Remove("wind_tag");
Check(Read(noWind).Placements.All(p => p.ContentId != "kinetic-notice"), "Outdoor motion requires the authored wind tag");
var collision = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
var patient = collision["KeepOut"].Children().First(region => (string)region["Id"] == "patient working area");
var board = collision["Mounts"].Children().First(mount => (string)mount["Id"] == "receiving-shift-board");
board["Position"] = patient["Center"].DeepClone();
Check(Read(collision).Placements.All(p => p.MountId != "receiving-shift-board"), "A functional fixture cannot cross the patient approach volume");
var framing = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
var rival = (Newtonsoft.Json.Linq.JObject)framing["Mounts"].First().DeepClone();
rival["Id"] = "aaa-rival-board";
rival["ViewPriority"] = 1;
((Newtonsoft.Json.Linq.JArray)framing["Mounts"]).Add(rival);
Check(Read(framing).Placements.All(p => p.MountId != "aaa-rival-board"), "The higher-priority arrival frame claims shared fixture space first");
var subClearance = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
subClearance["Mounts"].First()["Clearance"] = .05f;
Check(Read(subClearance).Placements.All(p => p.MountId != "receiving-shift-board"), "A mount cannot exceed its designed footprint");
var malformed = (Newtonsoft.Json.Linq.JObject)document.DeepClone();
malformed["maintenance_habit"] = 1.5;
Check(!EMS.Training.StationDressingPlan.TryRead(malformed.ToString(), out _, out _), "Invalid maintenance values are rejected");
malformed.Remove("maintenance_habit");
Check(!EMS.Training.StationDressingPlan.TryRead(malformed.ToString(), out _, out _), "Missing maintenance data is rejected");
var output = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/EMSVerification/Station3/Occupant-profile-checks.txt"));
System.IO.File.WriteAllLines(output, messages);
return new { output, checks = messages.Count, failed = messages.Count(line => line.StartsWith("FAIL")), placements = Signature(plan) };
