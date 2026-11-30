using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EMS.Training
{
    public enum StationDressingPass { Architecture, Cinematography, Functional, Behavioral, SurfaceHistory }
    public enum OccupantWealthTier { Destitute, WorkingClass, Affluent, Opulent }
    public enum OccupantRepairStyle { ProfessionalArchitect, LandlordSpecial, DiyPatchwork }
    public enum OccupantEmotionalTone { Welcoming, Utilitarian, Decadent, Hostile }

    public sealed class OccupantProfile
    {
        public OccupantWealthTier WealthTier { get; }
        public OccupantRepairStyle RepairStyle { get; }
        public OccupantEmotionalTone EmotionalTone { get; }
        public float MaintenanceHabit { get; }
        public float Tidiness { get; }
        public string Archetype { get; }

        internal OccupantProfile(OccupantWealthTier wealthTier, OccupantRepairStyle repairStyle,
            OccupantEmotionalTone emotionalTone, float maintenanceHabit, float tidiness, string archetype)
        {
            WealthTier = wealthTier;
            RepairStyle = repairStyle;
            EmotionalTone = emotionalTone;
            MaintenanceHabit = maintenanceHabit;
            Tidiness = tidiness;
            Archetype = archetype;
        }
    }

    public readonly struct StationDressingPlacement
    {
        public readonly string MountId, ContentId, WindTag;
        public readonly StationDressingPass Pass;
        public readonly Vector3 Position;
        public readonly float Yaw, Radius, Height;
        public readonly int ViewPriority;

        internal StationDressingPlacement(string mountId, string contentId, StationDressingPass pass,
            Vector3 position, float yaw, float radius, float height, int viewPriority, string windTag)
        {
            MountId = mountId;
            ContentId = contentId;
            Pass = pass;
            Position = position;
            Yaw = yaw;
            Radius = radius;
            Height = height;
            ViewPriority = viewPriority;
            WindTag = windTag;
        }
    }

    // Planning runs only on authored layouts. Neither scene objects nor the gameplay RNG participate.
    public sealed class StationDressingPlan
    {
        [Serializable] sealed class Profile
        {
            public string wealth_tier, repair_style, emotional_tone, occupant_archetype, wind_tag;
            public float tidiness, maintenance_habit;
            public int Seed;
            public Region Bounds;
            public Region[] KeepOut;
            public Mount[] Mounts;
            public Content[] Catalog;
        }

        [Serializable] sealed class Region
        {
            public string Id;
            public Vector3 Center, Size;
        }

        [Serializable] sealed class Mount
        {
            public string Id, Pass, Tag;
            public Vector3 Position;
            public float Yaw, Clearance, YawTolerance;
            public int ViewPriority;
        }

        [Serializable] sealed class Content
        {
            public string Id, Pass, Tag, Tier, Archetype, RepairStyle, Tone, WindTag;
            public float Radius, Height, Weight, MinimumWear;
        }

        struct RandomSequence
        {
            uint state;

            public RandomSequence(int seed, string mountId)
            {
                state = unchecked((uint)seed ^ 2166136261u);
                foreach (char c in mountId)
                    state = unchecked((state ^ c) * 16777619u);
                if (state == 0) state = 0x6c8e9cf5u;
            }

            public float Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (state >> 8) * (1f / 16777216f);
            }
        }

        public string WealthTier { get; }
        public OccupantProfile Occupant { get; }
        public float Tidiness => Occupant.Tidiness;
        public float MaintenanceHabit => Occupant.MaintenanceHabit;
        public string RepairStyle { get; }
        public string EmotionalTone { get; }
        public string OccupantArchetype => Occupant.Archetype;
        public string WindTag { get; }
        public int Seed { get; }
        public IReadOnlyList<StationDressingPlacement> Placements { get; }

        StationDressingPlan(Profile data)
        {
            WealthTier = data.wealth_tier;
            RepairStyle = data.repair_style;
            EmotionalTone = data.emotional_tone;
            WindTag = data.wind_tag;
            Seed = data.Seed;
            Occupant = new OccupantProfile(
                WealthTier switch
                {
                    "destitute" => OccupantWealthTier.Destitute,
                    "working_class" => OccupantWealthTier.WorkingClass,
                    "affluent" => OccupantWealthTier.Affluent,
                    _ => OccupantWealthTier.Opulent
                },
                RepairStyle switch
                {
                    "professional_architect" => OccupantRepairStyle.ProfessionalArchitect,
                    "landlord_special" => OccupantRepairStyle.LandlordSpecial,
                    _ => OccupantRepairStyle.DiyPatchwork
                },
                EmotionalTone switch
                {
                    "welcoming" => OccupantEmotionalTone.Welcoming,
                    "utilitarian" => OccupantEmotionalTone.Utilitarian,
                    "decadent" => OccupantEmotionalTone.Decadent,
                    _ => OccupantEmotionalTone.Hostile
                },
                data.maintenance_habit, data.tidiness, data.occupant_archetype);
            Placements = Array.AsReadOnly(Generate(data));
        }

        public static bool TryRead(string json, out StationDressingPlan plan, out string error)
        {
            plan = null;
            try
            {
                var document = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                if (document["Seed"]?.Type != JTokenType.Integer ||
                    !Number(document["tidiness"]) || !Number(document["maintenance_habit"]))
                    throw new FormatException("Supply a numeric tidiness, maintenance_habit and integer Seed.");
                var data = JsonUtility.FromJson<Profile>(json);
                Validate(data);
                plan = new StationDressingPlan(data);
                error = null;
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is FormatException || exception is JsonException)
            {
                error = exception.Message;
                return false;
            }
        }

        static void Validate(Profile data)
        {
            if (data == null || !KnownTier(data.wealth_tier) || !KnownTone(data.emotional_tone) ||
                !KnownRepair(data.repair_style))
                throw new FormatException("Supply supported wealth_tier, emotional_tone and repair_style values.");
            if (!InRange(data.tidiness, 1) || !InRange(data.maintenance_habit, 1))
                throw new FormatException("tidiness and maintenance_habit must be between 0 and 1.");
            if (!ValidRegion(data.Bounds) || data.KeepOut == null || data.KeepOut.Length > 64 ||
                data.KeepOut.Any(region => !ValidRegion(region)))
                throw new FormatException("Supply architectural Bounds and up to 64 finite, positive KeepOut regions.");
            if (data.Mounts == null || data.Mounts.Length is < 1 or > 96 ||
                data.Catalog == null || data.Catalog.Length is < 1 or > 64)
                throw new FormatException("Supply 1–96 mounts and 1–64 catalog entries.");

            var mounts = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mount in data.Mounts)
                if (mount == null || string.IsNullOrWhiteSpace(mount.Id) || !mounts.Add(mount.Id) ||
                    string.IsNullOrWhiteSpace(mount.Tag) || !TryPass(mount.Pass, out _) ||
                    !Finite(mount.Position) || !float.IsFinite(mount.Yaw) || !Positive(mount.Clearance) ||
                    !InRange(mount.YawTolerance, 15) || mount.ViewPriority is < 0 or > 3)
                    throw new FormatException($"Invalid or duplicate mount {mount?.Id}.");

            var catalog = new HashSet<string>(StringComparer.Ordinal);
            foreach (var content in data.Catalog)
                if (content == null || string.IsNullOrWhiteSpace(content.Id) || !catalog.Add(content.Id) ||
                    string.IsNullOrWhiteSpace(content.Tag) || !TryPass(content.Pass, out _) ||
                    !Positive(content.Weight) || content.Weight > 100 || !Positive(content.Radius) ||
                    !Positive(content.Height) || !InRange(content.MinimumWear, 1) ||
                    (!string.IsNullOrEmpty(content.RepairStyle) && !KnownRepair(content.RepairStyle)) ||
                    (!string.IsNullOrEmpty(content.Tone) && !KnownTone(content.Tone)) ||
                    (!string.IsNullOrEmpty(content.Tier) && !KnownTier(content.Tier)))
                    throw new FormatException($"Invalid or duplicate catalog item {content?.Id}.");
        }

        static bool KnownTier(string value) => value is "destitute" or "working_class" or "affluent" or "opulent";
        static bool KnownTone(string value) => value is "welcoming" or "utilitarian" or "decadent" or "hostile";
        static bool KnownRepair(string value) => value is "professional_architect" or "landlord_special" or "diy_patchwork";
        static bool TryPass(string value, out StationDressingPass pass)
        {
            pass = value switch
            {
                "Functional" => StationDressingPass.Functional,
                "Behavioral" => StationDressingPass.Behavioral,
                "SurfaceHistory" => StationDressingPass.SurfaceHistory,
                _ => StationDressingPass.Architecture
            };
            return pass != StationDressingPass.Architecture;
        }
        static bool InRange(float n, float maximum) => float.IsFinite(n) && n >= 0 && n <= maximum;
        static bool Number(JToken value) => value?.Type is JTokenType.Float or JTokenType.Integer;
        static bool Positive(float n) => float.IsFinite(n) && n > 0;
        static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        static bool ValidRegion(Region region) => region != null && Finite(region.Center) &&
            Positive(region.Size.x) && Positive(region.Size.y) && Positive(region.Size.z);

        static StationDressingPlacement[] Generate(Profile data)
        {
            var result = new List<StationDressingPlacement>(data.Mounts.Length);
            var catalog = data.Catalog.OrderBy(c => c.Id, StringComparer.Ordinal).ToArray();
            var candidates = new List<Content>(catalog.Length);

            // Architecture: existing geometry and protected circulation volumes define the buildable space.
            var inEnvelope = data.Mounts.Where(m => Fits(data.Bounds, m.Position, 0, 0));
            // Cinematography: use the authored alignment and reserve the important views before filling shelves.
            var available = inEnvelope.OrderByDescending(m => m.ViewPriority)
                .ThenBy(m => m.Id, StringComparer.Ordinal).ToArray();
            // Functional fixtures precede behavioral microprops and surface history, weathering and kinetic details.
            for (int number = (int)StationDressingPass.Functional; number <= (int)StationDressingPass.SurfaceHistory; number++)
            {
                var pass = (StationDressingPass)number;
                foreach (var mount in available)
                {
                    TryPass(mount.Pass, out var mountPass);
                    if (mountPass != pass) continue;
                    var random = new RandomSequence(data.Seed, mount.Id);
                    candidates.Clear();
                    float weight = 0;
                    float narrativeRelevance = 0;
                    foreach (var content in catalog)
                    {
                        if (content.Pass != mount.Pass || content.Tag != mount.Tag || !Eligible(data, content) ||
                            !CanPlace(mount, content, data, result))
                            continue;
                        candidates.Add(content);
                        weight += AdjustedWeight(data, content, pass);
                        narrativeRelevance = Mathf.Max(narrativeRelevance, Relevance(data, content));
                    }
                    if (candidates.Count == 0) continue;
                    if (pass == StationDressingPass.Behavioral &&
                        random.Next() >= narrativeRelevance * (1f - data.tidiness))
                        continue;
                    float pick = random.Next() * weight;
                    var item = candidates[candidates.Count - 1];
                    foreach (var candidate in candidates)
                    {
                        pick -= AdjustedWeight(data, candidate, pass);
                        if (pick >= 0) continue;
                        item = candidate;
                        break;
                    }
                    float yaw = mount.Yaw + (random.Next() * 2f - 1f) * mount.YawTolerance;
                    result.Add(new StationDressingPlacement(mount.Id, item.Id, pass, mount.Position,
                        yaw, item.Radius, item.Height, mount.ViewPriority, item.WindTag));
                }
            }
            return result.ToArray();
        }

        static bool Eligible(Profile data, Content item) =>
            (string.IsNullOrEmpty(item.Tier) || item.Tier == data.wealth_tier) &&
            (string.IsNullOrEmpty(item.RepairStyle) || item.RepairStyle == data.repair_style) &&
            (string.IsNullOrEmpty(item.WindTag) || item.WindTag == data.wind_tag) &&
            item.MinimumWear <= 1f - data.maintenance_habit;

        static float AdjustedWeight(Profile data, Content item, StationDressingPass pass)
        {
            float weight = item.Weight;
            if (pass == StationDressingPass.Behavioral && !string.IsNullOrEmpty(item.Archetype))
                weight *= item.Archetype == data.occupant_archetype ? 3f : .18f;
            if (!string.IsNullOrEmpty(item.Tone))
                weight *= item.Tone == data.emotional_tone ? 2f : .4f;
            return weight;
        }

        static float Relevance(Profile data, Content item) =>
            string.IsNullOrEmpty(item.Archetype) || item.Archetype == data.occupant_archetype ? 1f : .40f;

        static bool CanPlace(Mount mount, Content item, Profile data, List<StationDressingPlacement> accepted)
        {
            var position = mount.Position;
            if (item.Radius > mount.Clearance || !Fits(data.Bounds, position, item.Radius, item.Height))
                return false;
            foreach (var region in data.KeepOut)
                if (Hits(region, position, item.Radius, item.Height)) return false;
            foreach (var other in accepted)
            {
                if (position.y >= other.Position.y + other.Height || position.y + item.Height <= other.Position.y)
                    continue;
                float dx = position.x - other.Position.x, dz = position.z - other.Position.z;
                float safe = item.Radius + other.Radius;
                if (dx * dx + dz * dz < safe * safe) return false;
            }
            return true;
        }

        static bool Fits(Region bounds, Vector3 p, float radius, float height)
        {
            var half = bounds.Size * .5f;
            var delta = p - bounds.Center;
            return Mathf.Abs(delta.x) + radius <= half.x && Mathf.Abs(delta.z) + radius <= half.z &&
                delta.y >= -half.y && delta.y + height <= half.y;
        }

        static bool Hits(Region region, Vector3 p, float radius, float height)
        {
            var half = region.Size * .5f;
            var delta = p - region.Center;
            if (delta.y >= half.y || delta.y + height <= -half.y) return false;
            float x = Mathf.Max(0, Mathf.Abs(delta.x) - half.x);
            float z = Mathf.Max(0, Mathf.Abs(delta.z) - half.z);
            return x*x + z*z < radius*radius;
        }
    }
}
