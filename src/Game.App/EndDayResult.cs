#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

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
        string? weakenedMemberId = null,
        IEnumerable<KnownHazardState>? noticedHazards = null,
        string? heldByHazardId = null)
    {
        Success = success;
        NoticedHazards = (noticedHazards ?? Enumerable.Empty<KnownHazardState>()).ToList();
        HeldByHazardId = heldByHazardId;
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

    /// <summary>Hazards noticed at the start of the new day, such as a forming weather front.</summary>
    public IReadOnlyList<KnownHazardState> NoticedHazards { get; }

    /// <summary>The known weather that holds the expedition in place today, if any.</summary>
    public string? HeldByHazardId { get; }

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
        string? weakenedMemberId = null,
        IEnumerable<KnownHazardState>? noticedHazards = null,
        string? heldByHazardId = null)
    {
        return new EndDayResult(true, worldDay, expeditionDay, suppliesConsumed, expeditionLost, scoutResolutions, null, hungerDay, weakenedMemberId, noticedHazards, heldByHazardId);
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
