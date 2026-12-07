#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>
/// Reproducible chance from the world seed and a key (core concept 3.2). The same world and key
/// always give the same value, so an outcome cannot be rolled again.
/// </summary>
public static class SeededChance
{
    /// <summary>A value in [0, exclusiveMaximum) from the seed and the given parts.</summary>
    public static int Pick(uint seed, int exclusiveMaximum, params object[] parts)
    {
        if (exclusiveMaximum <= 1) return 0;
        unchecked
        {
            uint hash = 2166136261;
            void Mix(uint value)
            {
                for (var i = 0; i < 4; i++)
                {
                    hash ^= (value >> (8 * i)) & 0xFF;
                    hash *= 16777619;
                }
            }

            Mix(seed);
            foreach (var part in parts ?? Array.Empty<object>())
            {
                switch (part)
                {
                    case int number: Mix((uint)number); break;
                    case string text: foreach (var character in text) Mix(character); Mix(0xFFFF); break;
                    default: foreach (var character in part?.ToString() ?? string.Empty) Mix(character); Mix(0xFFFF); break;
                }
            }

            hash ^= hash >> 15;
            hash *= 0x2C1B3C6D;
            hash ^= hash >> 12;
            return (int)(hash % (uint)exclusiveMaximum);
        }
    }
}

public enum ScoutDangerKind
{
    Weather,
    Path,
    Territory
}

public enum ScoutDangerSeverity
{
    Light,
    Severe
}

/// <summary>A danger that lies on a scout's route on a given day. Whether it is there follows from the world.</summary>
public sealed class ScoutDanger
{
    public ScoutDanger(ScoutDangerKind kind, ScoutDangerSeverity severity, HexCoord coord, int worldDay, string sourceId)
    {
        Kind = kind;
        Severity = severity;
        Coord = coord;
        WorldDay = worldDay;
        SourceId = string.IsNullOrWhiteSpace(sourceId) ? throw new ArgumentException("Danger source must not be empty.", nameof(sourceId)) : sourceId.Trim();
    }

    public ScoutDangerKind Kind { get; }
    public ScoutDangerSeverity Severity { get; }
    public HexCoord Coord { get; }
    public int WorldDay { get; }

    /// <summary>The hazard id for weather and paths, the faction id for territory.</summary>
    public string SourceId { get; }
}

/// <summary>Percent chances of being late, injured or missing; the rest returns on time and unhurt.</summary>
public readonly struct ScoutOddsPoint
{
    public ScoutOddsPoint(int late, int injured, int missing)
    {
        if (late < 0 || injured < 0 || missing < 0 || late + injured + missing > 100)
            throw new ArgumentException("Scout odds must be non-negative and add up to at most 100.");
        Late = late;
        Injured = injured;
        Missing = missing;
    }

    public int Late { get; }
    public int Injured { get; }
    public int Missing { get; }
}

/// <summary>
/// How a scout with a given behaviour fares when meeting a danger of a given severity. The odds lie
/// between the values for zero and five stars: experience makes a scout come through more often.
/// </summary>
public sealed class ScoutDangerOdds
{
    public ScoutDangerOdds(ScoutMissionBehavior behavior, ScoutDangerSeverity severity, ScoutOddsPoint zeroStars, ScoutOddsPoint fiveStars)
    {
        Behavior = behavior;
        Severity = severity;
        ZeroStars = zeroStars;
        FiveStars = fiveStars;
    }

    public ScoutMissionBehavior Behavior { get; }
    public ScoutDangerSeverity Severity { get; }
    public ScoutOddsPoint ZeroStars { get; }
    public ScoutOddsPoint FiveStars { get; }

    public ScoutOddsPoint At(int stars)
    {
        MemberExperience.RequireStars(stars);
        int Between(int zero, int five) => (int)Math.Round(zero + (five - zero) * stars / (double)MemberExperience.MaxStars, MidpointRounding.AwayFromZero);
        return new ScoutOddsPoint(
            Between(ZeroStars.Late, FiveStars.Late),
            Between(ZeroStars.Injured, FiveStars.Injured),
            Between(ZeroStars.Missing, FiveStars.Missing));
    }
}

public enum ScoutDangerResult
{
    OnTime,
    Late,
    Injured,
    Missing
}

public static class ScoutDangerRules
{
    /// <summary>Days a late scout needs longer, by the severity of the danger.</summary>
    public static int DelayDays(ScoutDangerSeverity severity) => severity == ScoutDangerSeverity.Severe ? 2 : 1;

    /// <summary>Turns a roll in [0, 100) into a result with the given odds.</summary>
    public static ScoutDangerResult Resolve(ScoutOddsPoint odds, int roll)
    {
        if (roll < 0 || roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
        if (roll < odds.Missing) return ScoutDangerResult.Missing;
        if (roll < odds.Missing + odds.Injured) return ScoutDangerResult.Injured;
        if (roll < odds.Missing + odds.Injured + odds.Late) return ScoutDangerResult.Late;
        return ScoutDangerResult.OnTime;
    }

    /// <summary>
    /// The content rules from core concept 6.3: a cautious scout is never hurt, and only a bold scout
    /// in a severe danger can go missing.
    /// </summary>
    public static IReadOnlyList<string> Validate(IEnumerable<ScoutDangerOdds> odds)
    {
        var errors = new List<string>();
        var list = odds.ToList();
        foreach (var behavior in (ScoutMissionBehavior[])Enum.GetValues(typeof(ScoutMissionBehavior)))
        foreach (var severity in (ScoutDangerSeverity[])Enum.GetValues(typeof(ScoutDangerSeverity)))
        {
            var matches = list.Where(item => item.Behavior == behavior && item.Severity == severity).ToList();
            if (matches.Count != 1) errors.Add($"Scout odds need exactly one entry for {behavior} / {severity}.");
        }

        foreach (var item in list)
        {
            foreach (var point in new[] { item.ZeroStars, item.FiveStars })
            {
                if (item.Behavior == ScoutMissionBehavior.Cautious && (point.Injured > 0 || point.Missing > 0))
                    errors.Add($"A cautious scout is never hurt ({item.Severity}).");
                if (point.Missing > 0 && !(item.Behavior == ScoutMissionBehavior.Bold && item.Severity == ScoutDangerSeverity.Severe))
                    errors.Add($"Only a bold scout in a severe danger can go missing ({item.Behavior} / {item.Severity}).");
            }
        }

        return errors;
    }
}
}
