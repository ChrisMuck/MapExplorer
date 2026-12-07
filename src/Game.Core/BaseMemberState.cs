#nullable enable
using System;
using System.Collections.Generic;

namespace Game.Core
{

/// <summary>
/// A member in the base roster (the persistent pool the player draws from when composing the
/// next expedition). Unlike <see cref="ExpeditionMemberState"/>, roster members persist between
/// expeditions so injuries, recruits and the requested engineer carry over. Roster members also
/// carry the richer profile shown on the base-camp person sheet (level, bio, skills, traits, gear).
/// </summary>
public sealed class BaseMemberState
{
    private readonly List<MemberSkill> skills = new();
    private readonly List<string> traits = new();
    private readonly List<MemberGear> gear = new();

    public BaseMemberState(
        string id,
        string name,
        ExpeditionMemberRole role,
        ExpeditionMemberStatus status = ExpeditionMemberStatus.Available,
        int stars = 0,
        string? bio = null,
        IEnumerable<MemberSkill>? skills = null,
        IEnumerable<string>? traits = null,
        IEnumerable<MemberGear>? gear = null)
    {
        Id = RequireText(id, nameof(id));
        Name = RequireText(name, nameof(name));
        Role = role;
        Status = status;
        MemberExperience.RequireStars(stars);
        Stars = stars;
        Experience = MemberExperience.ExperienceFor(stars);
        Bio = bio ?? string.Empty;
        if (skills != null)
        {
            this.skills.AddRange(skills);
        }

        if (traits != null)
        {
            this.traits.AddRange(traits);
        }

        if (gear != null)
        {
            this.gear.AddRange(gear);
        }
    }

    public string Id { get; }

    public string Name { get; }

    public ExpeditionMemberRole Role { get; }

    public ExpeditionMemberStatus Status { get; private set; }

    /// <summary>Experience stars 0 to 5 (core concept 6.1).</summary>
    public int Stars { get; private set; }

    public int Experience { get; private set; }

    /// <summary>Takes over the experience a member brought back from an expedition or a scout mission.</summary>
    public void SetExperience(int stars, int experience)
    {
        MemberExperience.RequireStars(stars);
        if (experience < 0) throw new ArgumentOutOfRangeException(nameof(experience));
        Stars = stars;
        Experience = Math.Max(experience, MemberExperience.ExperienceFor(stars));
    }

    /// <summary>Adds experience (a scout sent from the base) and returns how many stars it earned.</summary>
    public int GainExperience(int points)
    {
        if (points < 0) throw new ArgumentOutOfRangeException(nameof(points));
        Experience += points;
        var before = Stars;
        Stars = Math.Min(MemberExperience.MaxStars, Math.Max(Stars, MemberExperience.StarsFor(Experience)));
        return Stars - before;
    }

    public string Bio { get; }

    public IReadOnlyList<MemberSkill> Skills => skills;

    public IReadOnlyList<string> Traits => traits;

    public IReadOnlyList<MemberGear> Gear => gear;

    public bool IsAvailable => Status == ExpeditionMemberStatus.Available;

    public void SetStatus(ExpeditionMemberStatus status)
    {
        Status = status;
    }

    public void Heal()
    {
        if (Status == ExpeditionMemberStatus.Injured || Status == ExpeditionMemberStatus.Exhausted)
        {
            Status = ExpeditionMemberStatus.Available;
        }
    }

    /// <summary>Creates a fresh active expedition member from this roster entry.</summary>
    public ExpeditionMemberState ToExpeditionMember()
    {
        return new ExpeditionMemberState(Id, Name, Role, starLevel: Stars, experience: Experience);
    }

    private static string RequireText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value must not be empty.", name);
        }

        return value;
    }
}
}
