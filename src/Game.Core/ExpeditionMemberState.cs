using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

public sealed class ExpeditionMemberState
{
    public ExpeditionMemberState(
        string id,
        string name,
        ExpeditionMemberRole role,
        ExpeditionMemberStatus status = ExpeditionMemberStatus.Available,
        int starLevel = 0,
        int experience = 0)
    {
        Id = RequireText(id, nameof(id));
        Name = RequireText(name, nameof(name));
        Role = role;
        Status = status;
        MemberExperience.RequireStars(starLevel);
        if (experience < 0) throw new ArgumentOutOfRangeException(nameof(experience));
        StarLevel = Math.Max(starLevel, MemberExperience.StarsFor(experience));
        Experience = Math.Max(experience, MemberExperience.ExperienceFor(StarLevel));
    }

    public string Id { get; }

    public string Name { get; }

    public ExpeditionMemberRole Role { get; }

    public ExpeditionMemberStatus Status { get; private set; }

    /// <summary>Role experience used for qualitative resolution, never exposed as hidden world truth.</summary>
    public int StarLevel { get; private set; }

    /// <summary>Collected experience; enough of it earns the next star (core concept 6.1).</summary>
    public int Experience { get; private set; }

    /// <summary>Adds experience and returns how many stars it earned.</summary>
    public int GainExperience(int points)
    {
        if (points < 0) throw new ArgumentOutOfRangeException(nameof(points));
        Experience += points;
        var before = StarLevel;
        StarLevel = Math.Min(MemberExperience.MaxStars, Math.Max(StarLevel, MemberExperience.StarsFor(Experience)));
        return StarLevel - before;
    }

    public void SetStatus(ExpeditionMemberStatus status)
    {
        Status = status;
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
