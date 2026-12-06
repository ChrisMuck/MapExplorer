#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.App
{

public sealed class EndDayResult
{
    private readonly List<ScoutMissionResolutionResult> scoutResolutions;

    private EndDayResult(
        bool success,
        int worldDay,
        int expeditionDay,
        int suppliesConsumed,
        bool expeditionLost,
        IEnumerable<ScoutMissionResolutionResult>? scoutResolutions,
        string? error,
        bool hungerDay = false,
        string? weakenedMemberId = null)
    {
        Success = success;
        WorldDay = worldDay;
        ExpeditionDay = expeditionDay;
        SuppliesConsumed = suppliesConsumed;
        ExpeditionLost = expeditionLost;
        HungerDay = hungerDay;
        WeakenedMemberId = weakenedMemberId;
        this.scoutResolutions = new List<ScoutMissionResolutionResult>(scoutResolutions ?? Enumerable.Empty<ScoutMissionResolutionResult>());
        Error = error;
    }

    public bool Success { get; }

    public int WorldDay { get; }

    public int ExpeditionDay { get; }

    public int SuppliesConsumed { get; }

    public bool ExpeditionLost { get; }

    /// <summary>The supplies did not cover the day; the expedition went hungry (core concept 8).</summary>
    public bool HungerDay { get; }

    /// <summary>The member weakened by hunger, if anyone could still be weakened.</summary>
    public string? WeakenedMemberId { get; }

    public IReadOnlyList<ScoutMissionResolutionResult> ScoutResolutions
    {
        get { return scoutResolutions; }
    }

    public string? Error { get; }

    public static EndDayResult Advanced(
        int worldDay,
        int expeditionDay,
        int suppliesConsumed,
        IEnumerable<ScoutMissionResolutionResult>? scoutResolutions = null,
        bool expeditionLost = false,
        bool hungerDay = false,
        string? weakenedMemberId = null)
    {
        return new EndDayResult(true, worldDay, expeditionDay, suppliesConsumed, expeditionLost, scoutResolutions, null, hungerDay, weakenedMemberId);
    }

    public static EndDayResult Rejected(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("Rejected end-day needs an error message.", nameof(error));
        }

        return new EndDayResult(false, 0, 0, 0, false, null, error);
    }
}
}
