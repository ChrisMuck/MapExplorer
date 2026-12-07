#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>A scout as they were when they went missing, so a later expedition can take them along.</summary>
public sealed class MissingScoutMember
{
    public MissingScoutMember(string id, string name, ExpeditionMemberRole role, int stars, int experience)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Member id must not be empty.", nameof(id));
        Id = id;
        Name = string.IsNullOrWhiteSpace(name) ? id : name;
        Role = role;
        MemberExperience.RequireStars(stars);
        Stars = stars;
        Experience = Math.Max(experience, MemberExperience.ExperienceFor(Stars));
    }

    public string Id { get; }
    public string Name { get; }
    public ExpeditionMemberRole Role { get; }
    public int Stars { get; }
    public int Experience { get; }
}

/// <summary>
/// Where missing scouts really are and how they fare (core concept 6.3). They stay injured at the
/// danger, hold out until <see cref="HoldsOutUntilDay"/>, and may make it back alone on
/// <see cref="SelfReturnDay"/>. This is world state: the player only knows the rough area.
/// </summary>
public sealed class MissingScoutState
{
    private readonly List<MissingScoutMember> members;

    public MissingScoutState(
        string id,
        string missionId,
        IEnumerable<MissingScoutMember> members,
        HexCoord coord,
        int vanishedOnDay,
        int holdsOutUntilDay,
        int? selfReturnDay,
        bool sentFromBase,
        int expeditionNumber,
        string? heldByFactionId = null)
    {
        HeldByFactionId = string.IsNullOrWhiteSpace(heldByFactionId) ? null : heldByFactionId!.Trim();
        if (HeldByFactionId != null && selfReturnDay.HasValue)
        {
            throw new ArgumentException("Scouts held by a faction do not make it back alone.", nameof(selfReturnDay));
        }

        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing scout id must not be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(missionId)) throw new ArgumentException("Mission id must not be empty.", nameof(missionId));
        this.members = (members ?? throw new ArgumentNullException(nameof(members))).ToList();
        if (this.members.Count == 0) throw new ArgumentException("A missing scout group needs at least one member.", nameof(members));
        if (vanishedOnDay < 1) throw new ArgumentOutOfRangeException(nameof(vanishedOnDay));
        if (holdsOutUntilDay < vanishedOnDay) throw new ArgumentOutOfRangeException(nameof(holdsOutUntilDay), "Scouts hold out at least until the day they vanish.");
        if (selfReturnDay.HasValue && (selfReturnDay.Value <= vanishedOnDay || selfReturnDay.Value > holdsOutUntilDay))
        {
            throw new ArgumentOutOfRangeException(nameof(selfReturnDay), "A scout can only make it back alone while holding out.");
        }

        Id = id;
        MissionId = missionId;
        Coord = coord;
        VanishedOnDay = vanishedOnDay;
        HoldsOutUntilDay = holdsOutUntilDay;
        SelfReturnDay = selfReturnDay;
        SentFromBase = sentFromBase;
        ExpeditionNumber = expeditionNumber;
    }

    public string Id { get; }
    public string MissionId { get; }
    public IReadOnlyList<MissingScoutMember> Members => members;
    public HexCoord Coord { get; }
    public int VanishedOnDay { get; }
    public int HoldsOutUntilDay { get; }
    public int? SelfReturnDay { get; }
    public bool SentFromBase { get; }
    public int ExpeditionNumber { get; }

    /// <summary>The faction that holds the scouts; they come free in conversation, not by searching the spot.</summary>
    public string? HeldByFactionId { get; }

    /// <summary>Held scouts are cared for; injured ones lying out at the danger hold out only so long.</summary>
    public bool IsAliveOn(int worldDay) => HeldByFactionId != null || worldDay <= HoldsOutUntilDay;

    /// <summary>From this reputation on, a faction lets the scouts it holds go (core concept 6.3).</summary>
    public const ReputationLevel ReleasedFrom = ReputationLevel.Tolerated;
}

/// <summary>What the player knows about missing scouts: a marker on a rough area, or the exact spot.</summary>
public sealed class KnownMissingScoutState
{
    private readonly List<string> names;

    public KnownMissingScoutState(string id, IEnumerable<string> names, HexCoord areaCenter, int areaRadius, int lastKnownDay, string? heldByFactionId = null)
    {
        HeldByFactionId = string.IsNullOrWhiteSpace(heldByFactionId) ? null : heldByFactionId!.Trim();
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing scout id must not be empty.", nameof(id));
        if (areaRadius < 0) throw new ArgumentOutOfRangeException(nameof(areaRadius));
        Id = id;
        this.names = (names ?? Enumerable.Empty<string>()).ToList();
        AreaCenter = areaCenter;
        AreaRadius = areaRadius;
        LastKnownDay = lastKnownDay;
    }

    public string Id { get; }
    public IReadOnlyList<string> Names => names;
    public HexCoord AreaCenter { get; }
    public int AreaRadius { get; }
    public int LastKnownDay { get; }
    public bool Pinpointed => AreaRadius == 0;

    /// <summary>Known once the player learned which faction holds the scouts.</summary>
    public string? HeldByFactionId { get; }
}

/// <summary>
/// How long missing scouts hold out and how likely they make it back alone, from 0 to 5 stars
/// (core concept 3.2 and 6.3). Authored in the scout outcome tables.
/// </summary>
public sealed class ScoutMissingRules
{
    /// <summary>Area shown on the map around the rough spot; the real spot lies inside it.</summary>
    public const int MarkerRadius = 2;

    /// <summary>A scout with the focus on missing people pinpoints those within this range of the route.</summary>
    public const int SearchRange = 2;

    /// <summary>Longest way back alone: injured scouts walk at half pace plus up to two days.</summary>
    public static int LongestWayBack(int stepsFromOrigin) => stepsFromOrigin * 2 + 2;

    public static readonly ScoutMissingRules Default = new(15, 25, 75);

    public ScoutMissingRules(int holdOutDays, int selfReturnZeroStars, int selfReturnFiveStars)
    {
        HoldOutDays = holdOutDays;
        SelfReturnZeroStars = selfReturnZeroStars;
        SelfReturnFiveStars = selfReturnFiveStars;
    }

    public int HoldOutDays { get; }
    public int SelfReturnZeroStars { get; }
    public int SelfReturnFiveStars { get; }

    public int SelfReturnChanceAt(int stars)
    {
        MemberExperience.RequireStars(stars);
        return SelfReturnZeroStars + (SelfReturnFiveStars - SelfReturnZeroStars) * stars / MemberExperience.MaxStars;
    }

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        // Scouts go at most five days out; whoever makes it back alone must still be holding out.
        if (HoldOutDays < LongestWayBack(5)) errors.Add($"Missing scouts must hold out at least {LongestWayBack(5)} days so they can make it back alone.");
        if (HoldOutDays > 60) errors.Add("Missing scouts hold out at most 60 days.");
        if (SelfReturnZeroStars is < 0 or > 100 || SelfReturnFiveStars is < 0 or > 100) errors.Add("Self-return chances must lie between 0 and 100.");
        if (SelfReturnFiveStars < SelfReturnZeroStars) errors.Add("Experienced scouts must make it back alone at least as often as inexperienced ones.");
        return errors;
    }
}
}
