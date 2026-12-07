#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

public sealed class ScoutMissionState
{
    private readonly List<string> scoutMemberIds;

    public ScoutMissionState(
        string id,
        IReadOnlyList<string> scoutMemberIds,
        HexCoord origin,
        ScoutDirection direction,
        int durationDays,
        int expectedReturnWorldDay,
        ScoutMissionFocus focus,
        ScoutMissionBehavior behavior,
        ScoutMissionStatus status = ScoutMissionStatus.Active,
        string? targetLocationId = null,
        string missionTypeId = "directional-recon",
        bool sentFromBase = false)
    {
        SentFromBase = sentFromBase;
        Id = RequireText(id, nameof(id));
        if (scoutMemberIds == null || scoutMemberIds.Count == 0)
        {
            throw new ArgumentException("Scout mission needs at least one scout.", nameof(scoutMemberIds));
        }

        if (durationDays < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(durationDays), durationDays, "Scout mission duration must be at least one day.");
        }

        if (expectedReturnWorldDay < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(expectedReturnWorldDay), expectedReturnWorldDay, "Expected return world day must be at least one.");
        }

        this.scoutMemberIds = scoutMemberIds.Select(idValue => RequireText(idValue, nameof(scoutMemberIds))).Distinct().ToList();
        Origin = origin;
        Direction = direction;
        DurationDays = durationDays;
        ExpectedReturnWorldDay = expectedReturnWorldDay;
        Focus = focus;
        Behavior = behavior;
        TargetLocationId = string.IsNullOrWhiteSpace(targetLocationId) ? null : targetLocationId.Trim();
        MissionTypeId = RequireText(missionTypeId, nameof(missionTypeId));
        Status = status;
    }

    public string Id { get; }

    public IReadOnlyList<string> ScoutMemberIds
    {
        get { return scoutMemberIds; }
    }

    public HexCoord Origin { get; }

    public ScoutDirection Direction { get; }

    public int DurationDays { get; }

    public int ExpectedReturnWorldDay { get; }

    public ScoutMissionFocus Focus { get; }

    public ScoutMissionBehavior Behavior { get; }

    public string? TargetLocationId { get; }

    /// <summary>Content-defined order type; target location and directional reconnaissance stay distinct.</summary>
    public string MissionTypeId { get; }

    public ScoutMissionStatus Status { get; private set; }

    /// <summary>The scouts came from the base roster and return there (core concept 6.3).</summary>
    public bool SentFromBase { get; }

    /// <summary>A late scout returns on this world day.</summary>
    public int? DelayedUntilWorldDay { get; private set; }

    /// <summary>What happened on the way, told in the report.</summary>
    public string? EncounterSummary { get; private set; }

    /// <summary>The scouts met dangers on their route.</summary>
    public bool MetDanger { get; private set; }

    public void RecordEncounter(bool metDanger, string? summary)
    {
        MetDanger = metDanger;
        EncounterSummary = string.IsNullOrWhiteSpace(summary) ? null : summary!.Trim();
    }

    public void DelayUntil(int worldDay)
    {
        if (worldDay < ExpectedReturnWorldDay) throw new ArgumentOutOfRangeException(nameof(worldDay));
        DelayedUntilWorldDay = worldDay;
        Status = ScoutMissionStatus.Overdue;
    }

    public void SetStatus(ScoutMissionStatus status)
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
