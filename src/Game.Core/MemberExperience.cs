using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>
/// Experience and stars (core concept 6.1): members collect experience by returning from expeditions
/// and by coming through dangers. Enough experience earns the next star, up to five.
/// </summary>
public static class MemberExperience
{
    public const int MaxStars = 5;

    /// <summary>Experience for returning from an expedition.</summary>
    public const int ReturnPoints = 1;

    /// <summary>Experience for coming through a danger: a hazard on the way, or a danger on a scout route.</summary>
    public const int DangerPoints = 1;

    /// <summary>Total experience needed for star 1 to 5.</summary>
    private static readonly int[] Thresholds = { 2, 5, 9, 14, 20 };

    public static int StarsFor(int experience) => Thresholds.Count(threshold => experience >= threshold);

    /// <summary>The least experience a member with <paramref name="stars"/> stars has.</summary>
    public static int ExperienceFor(int stars)
    {
        RequireStars(stars);
        return stars == 0 ? 0 : Thresholds[stars - 1];
    }

    public static void RequireStars(int stars)
    {
        if (stars < 0 || stars > MaxStars)
            throw new ArgumentOutOfRangeException(nameof(stars), stars, $"Stars must be between 0 and {MaxStars}.");
    }
}
}
