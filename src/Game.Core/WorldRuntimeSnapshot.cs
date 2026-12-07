#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>
/// Serialization-safe snapshot of the changing cross-system part of a world. Map topology,
/// paths and location instances are deliberately supplied by the wider campaign save, while this
/// type preserves generated context, resolved process history, deterministic state and traces.
/// </summary>
public sealed class WorldRuntimeSnapshot
{
    public int WorldDay { get; set; }
    public Dictionary<string, int> RuntimeIdNextNumbers { get; set; } = new(StringComparer.Ordinal);
    public uint RandomSeed { get; set; }
    public uint RandomCurrentState { get; set; }
    public List<WorldTriggerRuntimeSnapshot> WorldTriggers { get; set; } = new();
    public List<ScheduledConsequenceRuntimeSnapshot> ScheduledConsequences { get; set; } = new();
    public List<FactionAwarenessRuntimeSnapshot> FactionAwareness { get; set; } = new();
    public List<GeneratedContextRuntimeSnapshot> GeneratedContexts { get; set; } = new();
    public List<WorldSituationRuntimeSnapshot> Situations { get; set; } = new();
    public List<WorldConnectionRuntimeSnapshot> Connections { get; set; } = new();
    public List<SimulationTraceRuntimeSnapshot> Traces { get; set; } = new();
    public List<string> AcquiredFindingKeys { get; set; } = new();
    public List<FindingTableRollRuntimeSnapshot> FindingTableRolls { get; set; } = new();
    public List<HazardRuntimeSnapshot> Hazards { get; set; } = new();
    public List<MissingScoutRuntimeSnapshot> MissingScouts { get; set; } = new();
    public List<FindItemRuntimeSnapshot> FindItems { get; set; } = new();
    public List<WorldFlagRuntimeSnapshot> Flags { get; set; } = new();

    public static WorldRuntimeSnapshot Capture(WorldState world)
    {
        if (world == null) throw new ArgumentNullException(nameof(world));
        return new WorldRuntimeSnapshot
        {
            WorldDay = world.WorldDay,
            RuntimeIdNextNumbers = world.RuntimeIds.NextNumbers.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
            RandomSeed = world.Random.Seed,
            RandomCurrentState = world.Random.CurrentState,
            WorldTriggers = world.WorldTriggers.Select(WorldTriggerRuntimeSnapshot.FromState).ToList(),
            ScheduledConsequences = world.ScheduledConsequences.Select(ScheduledConsequenceRuntimeSnapshot.FromState).ToList(),
            FactionAwareness = world.FactionAwareness.Select(FactionAwarenessRuntimeSnapshot.FromState).ToList(),
            GeneratedContexts = world.GeneratedContexts.Select(GeneratedContextRuntimeSnapshot.FromState).ToList(),
            Situations = world.Situations.Select(WorldSituationRuntimeSnapshot.FromState).ToList(),
            Connections = world.Connections.Select(WorldConnectionRuntimeSnapshot.FromState).ToList(),
            Traces = world.Traces.Select(SimulationTraceRuntimeSnapshot.FromState).ToList(),
            AcquiredFindingKeys = world.AcquiredFindingKeys.OrderBy(key => key, StringComparer.Ordinal).ToList(),
            FindingTableRolls = world.FindingTableRolls.Select(FindingTableRollRuntimeSnapshot.FromState).ToList(),
            Hazards = world.Hazards.Select(HazardRuntimeSnapshot.FromState).ToList(),
            MissingScouts = world.MissingScouts.Select(MissingScoutRuntimeSnapshot.FromState).ToList(),
            FindItems = world.FindItems.Select(FindItemRuntimeSnapshot.FromState).ToList(),
            Flags = world.Flags.Select(WorldFlagRuntimeSnapshot.FromState).ToList()
        };
    }

    /// <summary>
    /// Restores runtime history onto the separately loaded immutable/generated world topology.
    /// The caller is responsible for loading matching map, paths and locations from the campaign save.
    /// </summary>
    public WorldState Restore(
        HexMapState map,
        IEnumerable<WorldPathState>? paths = null,
        IEnumerable<SpecialLocationState>? locations = null)
    {
        if (WorldDay < 1) throw new InvalidOperationException("World runtime snapshot has an invalid world day.");
        if (map == null) throw new ArgumentNullException(nameof(map));

        var triggers = (WorldTriggers ?? new List<WorldTriggerRuntimeSnapshot>()).Select(snapshot => snapshot.ToState()).ToList();
        var consequences = (ScheduledConsequences ?? new List<ScheduledConsequenceRuntimeSnapshot>()).Select(snapshot => snapshot.ToState()).ToList();
        var awareness = (FactionAwareness ?? new List<FactionAwarenessRuntimeSnapshot>()).Select(snapshot => snapshot.ToState()).ToList();
        var contexts = (GeneratedContexts ?? new List<GeneratedContextRuntimeSnapshot>()).Select(snapshot => snapshot.ToState()).ToList();
        var situations = (Situations ?? new List<WorldSituationRuntimeSnapshot>()).Select(snapshot => snapshot.ToState()).ToList();
        var connections = (Connections ?? new List<WorldConnectionRuntimeSnapshot>()).Select(snapshot => snapshot.ToState()).ToList();
        var traces = (Traces ?? new List<SimulationTraceRuntimeSnapshot>()).Select(snapshot => snapshot.ToState()).ToList();

        return new WorldState(
            map,
            paths,
            locations,
            WorldDay,
            triggers,
            consequences,
            awareness,
            contexts,
            situations,
            traces,
            new RuntimeIdAllocatorState(RuntimeIdNextNumbers ?? new Dictionary<string, int>()),
            new DeterministicRandomState(RandomSeed, RandomCurrentState),
            AcquiredFindingKeys,
            connections,
            (FindingTableRolls ?? new List<FindingTableRollRuntimeSnapshot>()).Select(roll => roll.ToState()),
            (Hazards ?? new List<HazardRuntimeSnapshot>()).Select(hazard => hazard.ToState()),
            (MissingScouts ?? new List<MissingScoutRuntimeSnapshot>()).Select(missing => missing.ToState()),
            (FindItems ?? new List<FindItemRuntimeSnapshot>()).Select(item => item.ToState()),
            (Flags ?? new List<WorldFlagRuntimeSnapshot>()).Select(flag => flag.ToState()));
    }
}

public sealed class WorldFlagRuntimeSnapshot
{
    public string Id { get; set; } = "";
    public int SetOnDay { get; set; }
    public string? SourceId { get; set; }

    public static WorldFlagRuntimeSnapshot FromState(WorldFlagState state) => new() { Id = state.Id, SetOnDay = state.SetOnDay, SourceId = state.SourceId };

    public WorldFlagState ToState() => new(Id, SetOnDay, SourceId);
}

public sealed class FindItemRuntimeSnapshot
{
    public string Id { get; set; } = "";
    public string DefinitionId { get; set; } = "";
    public string? OwnerFactionId { get; set; }
    public string SiteLocationId { get; set; } = "";
    public FindItemStatus Status { get; set; }
    public int? RecoveredOnDay { get; set; }

    public static FindItemRuntimeSnapshot FromState(FindItemState state) => new()
    {
        Id = state.Id,
        DefinitionId = state.DefinitionId,
        OwnerFactionId = state.OwnerFactionId,
        SiteLocationId = state.SiteLocationId,
        Status = state.Status,
        RecoveredOnDay = state.RecoveredOnDay
    };

    public FindItemState ToState() => new(Id, DefinitionId, OwnerFactionId, SiteLocationId, Status, RecoveredOnDay);
}

public sealed class MissingScoutMemberRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ExpeditionMemberRole Role { get; set; }
    public int Stars { get; set; }
    public int Experience { get; set; }

    public static MissingScoutMemberRuntimeSnapshot FromState(MissingScoutMember member) => new()
    {
        Id = member.Id, Name = member.Name, Role = member.Role, Stars = member.Stars, Experience = member.Experience
    };

    public MissingScoutMember ToState() => new(Id, Name, Role, Stars, Experience);
}

public sealed class MissingScoutRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string MissionId { get; set; } = string.Empty;
    public List<MissingScoutMemberRuntimeSnapshot> Members { get; set; } = new();
    public RuntimeHexCoordSnapshot Coord { get; set; } = new();
    public int VanishedOnDay { get; set; }
    public int HoldsOutUntilDay { get; set; }
    public int? SelfReturnDay { get; set; }
    public bool SentFromBase { get; set; }
    public int ExpeditionNumber { get; set; }
    public string? HeldByFactionId { get; set; }

    public static MissingScoutRuntimeSnapshot FromState(MissingScoutState state) => new()
    {
        Id = state.Id,
        MissionId = state.MissionId,
        Members = state.Members.Select(MissingScoutMemberRuntimeSnapshot.FromState).ToList(),
        Coord = RuntimeHexCoordSnapshot.FromState(state.Coord),
        VanishedOnDay = state.VanishedOnDay,
        HoldsOutUntilDay = state.HoldsOutUntilDay,
        SelfReturnDay = state.SelfReturnDay,
        SentFromBase = state.SentFromBase,
        ExpeditionNumber = state.ExpeditionNumber,
        HeldByFactionId = state.HeldByFactionId
    };

    public MissingScoutState ToState() => new(
        Id,
        MissionId,
        (Members ?? new List<MissingScoutMemberRuntimeSnapshot>()).Select(member => member.ToState()),
        (Coord ?? new RuntimeHexCoordSnapshot()).ToState(),
        VanishedOnDay,
        HoldsOutUntilDay,
        SelfReturnDay,
        SentFromBase,
        ExpeditionNumber,
        HeldByFactionId);
}

public sealed class HazardFootprintRuntimeSnapshot
{
    public RuntimeHexCoordSnapshot Origin { get; set; } = new();
    public int OriginDay { get; set; }
    public int Radius { get; set; }
    public HexDirection? DriftDirection { get; set; }
    public int DriftIntervalDays { get; set; }
    public int? ActiveFromDay { get; set; }
    public int? EndsAfterDay { get; set; }

    public static HazardFootprintRuntimeSnapshot FromState(HazardFootprint footprint) => new()
    {
        Origin = RuntimeHexCoordSnapshot.FromState(footprint.Origin),
        OriginDay = footprint.OriginDay,
        Radius = footprint.Radius,
        DriftDirection = footprint.DriftDirection,
        DriftIntervalDays = footprint.DriftIntervalDays,
        ActiveFromDay = footprint.ActiveFromDay,
        EndsAfterDay = footprint.EndsAfterDay
    };

    public HazardFootprint ToState() => new((Origin ?? new RuntimeHexCoordSnapshot()).ToState(), OriginDay, Radius, DriftDirection, DriftIntervalDays, ActiveFromDay, EndsAfterDay);
}

public sealed class HazardRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string DefinitionId { get; set; } = string.Empty;
    public HazardFootprintRuntimeSnapshot Footprint { get; set; } = new();

    public static HazardRuntimeSnapshot FromState(HazardState state) => new()
    {
        Id = state.Id, DefinitionId = state.DefinitionId, Footprint = HazardFootprintRuntimeSnapshot.FromState(state.Footprint)
    };

    public HazardState ToState() => new(Id, DefinitionId, (Footprint ?? throw new InvalidOperationException($"Hazard '{Id}' has no footprint.")).ToState());
}

public sealed class FindingTableRollRuntimeSnapshot
{
    public string Key { get; set; } = string.Empty;
    public string TableId { get; set; } = string.Empty;
    public string SourceLocationId { get; set; } = string.Empty;
    public string StateKey { get; set; } = string.Empty;
    public string? FindingDefinitionId { get; set; }
    public int ResolvedWorldDay { get; set; }

    public static FindingTableRollRuntimeSnapshot FromState(FindingTableRollState state) => new()
    {
        Key = state.Key, TableId = state.TableId, SourceLocationId = state.SourceLocationId,
        StateKey = state.StateKey, FindingDefinitionId = state.FindingDefinitionId, ResolvedWorldDay = state.ResolvedWorldDay
    };

    public FindingTableRollState ToState() => new(Key, TableId, SourceLocationId, StateKey, FindingDefinitionId, ResolvedWorldDay);
}

public sealed class RuntimeHexCoordSnapshot
{
    public int Q { get; set; }
    public int R { get; set; }

    public static RuntimeHexCoordSnapshot FromState(HexCoord coord) => new() { Q = coord.Q, R = coord.R };
    public HexCoord ToState() => new(Q, R);
}

public sealed class WorldTriggerRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string TriggerId { get; set; } = string.Empty;
    public int RaisedWorldDay { get; set; }
    public List<string> ActionTags { get; set; } = new();
    public string? SourceLocationId { get; set; }
    public RuntimeHexCoordSnapshot? SourceCoord { get; set; }
    public string? CausedByTraceId { get; set; }
    public bool IsResolved { get; set; }

    public static WorldTriggerRuntimeSnapshot FromState(WorldTriggerState state) => new()
    {
        Id = state.Id,
        TriggerId = state.TriggerId,
        RaisedWorldDay = state.RaisedWorldDay,
        ActionTags = state.ActionTags.ToList(),
        SourceLocationId = state.SourceLocationId,
        SourceCoord = state.SourceCoord.HasValue ? RuntimeHexCoordSnapshot.FromState(state.SourceCoord.Value) : null,
        CausedByTraceId = state.CausedByTraceId,
        IsResolved = state.IsResolved
    };

    public WorldTriggerState ToState()
    {
        var state = new WorldTriggerState(Id, TriggerId, RaisedWorldDay, ActionTags, SourceLocationId, SourceCoord?.ToState(), CausedByTraceId);
        if (IsResolved) state.MarkResolved();
        return state;
    }
}

public sealed class ScheduledConsequenceStageRuntimeSnapshot
{
    public string StageId { get; set; } = string.Empty;
    public int DueWorldDay { get; set; }
    public List<string> ResolvedEffectIds { get; set; } = new();
    public bool IsApplied { get; set; }

    public static ScheduledConsequenceStageRuntimeSnapshot FromState(ScheduledConsequenceStageState state) => new()
    {
        StageId = state.StageId,
        DueWorldDay = state.DueWorldDay,
        ResolvedEffectIds = state.ResolvedEffectIds.ToList(),
        IsApplied = state.IsApplied
    };
}

public sealed class ScheduledConsequenceRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string DefinitionId { get; set; } = string.Empty;
    public string ResolvedBranchId { get; set; } = string.Empty;
    public string SourceLocationId { get; set; } = string.Empty;
    public string? SourceTriggerId { get; set; }
    public List<string> AffectedContextIds { get; set; } = new();
    public List<ScheduledConsequenceStageRuntimeSnapshot> Stages { get; set; } = new();

    public static ScheduledConsequenceRuntimeSnapshot FromState(ScheduledConsequenceState state) => new()
    {
        Id = state.Id,
        DefinitionId = state.DefinitionId,
        ResolvedBranchId = state.ResolvedBranchId,
        SourceLocationId = state.SourceLocationId,
        SourceTriggerId = state.SourceTriggerId,
        AffectedContextIds = state.AffectedContextIds.ToList(),
        Stages = state.Stages.Select(ScheduledConsequenceStageRuntimeSnapshot.FromState).ToList()
    };

    public ScheduledConsequenceState ToState()
    {
        var stageSnapshots = Stages ?? new List<ScheduledConsequenceStageRuntimeSnapshot>();
        var appliedCount = 0;
        var encounteredUnappliedStage = false;
        foreach (var stage in stageSnapshots)
        {
            if (stage.IsApplied)
            {
                if (encounteredUnappliedStage)
                {
                    throw new InvalidOperationException("A saved consequence cannot contain an applied stage after an unapplied stage.");
                }

                appliedCount++;
            }
            else
            {
                encounteredUnappliedStage = true;
            }
        }

        var state = new ScheduledConsequenceState(
            Id,
            DefinitionId,
            ResolvedBranchId,
            SourceLocationId,
            SourceTriggerId,
            AffectedContextIds,
            stageSnapshots.Select(stage => new ScheduledConsequenceStageState(stage.StageId, stage.DueWorldDay, stage.ResolvedEffectIds)));
        for (var index = 0; index < appliedCount; index++) state.MarkCurrentStageApplied();
        return state;
    }
}

public sealed class FactionAwarenessRuntimeSnapshot
{
    public string FactionId { get; set; } = string.Empty;
    public string RegionId { get; set; } = string.Empty;
    public FactionAwarenessLevel Level { get; set; }

    public static FactionAwarenessRuntimeSnapshot FromState(RegionFactionAwarenessState state) => new()
    {
        FactionId = state.FactionId,
        RegionId = state.RegionId,
        Level = state.Level
    };

    public RegionFactionAwarenessState ToState() => new(FactionId, RegionId, Level);
}

public sealed class GeneratedContextRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string ContextDefinitionId { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
    public int AssignedWorldDay { get; set; }

    public static GeneratedContextRuntimeSnapshot FromState(GeneratedContextAssignmentState state) => new()
    {
        Id = state.Id,
        ContextDefinitionId = state.ContextDefinitionId,
        TargetId = state.TargetId,
        AssignedWorldDay = state.AssignedWorldDay
    };

    public GeneratedContextAssignmentState ToState() => new(Id, ContextDefinitionId, TargetId, AssignedWorldDay);
}

public sealed class WorldSituationRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string DefinitionId { get; set; } = string.Empty;
    public int CreatedWorldDay { get; set; }
    public string? SourceProcessId { get; set; }
    public string? SourceLocationId { get; set; }
    public int? DueWorldDay { get; set; }
    public WorldSituationStatus Status { get; set; }
    public string? FactionId { get; set; }
    public string? ResolutionActionTag { get; set; }
    public string? SourceKind { get; set; }
    public string? DeliveryChannel { get; set; }

    public static WorldSituationRuntimeSnapshot FromState(WorldSituationState state) => new()
    {
        Id = state.Id,
        DefinitionId = state.DefinitionId,
        CreatedWorldDay = state.CreatedWorldDay,
        SourceProcessId = state.SourceProcessId,
        SourceLocationId = state.SourceLocationId,
        DueWorldDay = state.DueWorldDay,
        Status = state.Status,
        FactionId = state.FactionId,
        ResolutionActionTag = state.ResolutionActionTag,
        SourceKind = state.SourceKind,
        DeliveryChannel = state.DeliveryChannel
    };

    public WorldSituationState ToState() => new(Id, DefinitionId, CreatedWorldDay, SourceProcessId, SourceLocationId, DueWorldDay, Status, FactionId, ResolutionActionTag, SourceKind, DeliveryChannel);
}

public sealed class WorldConnectionRuntimeSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string SourceId { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public int CreatedWorldDay { get; set; }
    public List<string> Tags { get; set; } = new();

    public static WorldConnectionRuntimeSnapshot FromState(WorldConnectionState state) => new()
    {
        Id = state.Id,
        SourceId = state.SourceId,
        TargetId = state.TargetId,
        Kind = state.Kind,
        CreatedWorldDay = state.CreatedWorldDay,
        Tags = state.Tags.ToList()
    };

    public WorldConnectionState ToState() => new(Id, SourceId, TargetId, Kind, CreatedWorldDay, Tags);
}

public sealed class SimulationTraceRuntimeSnapshot
{
    public string TraceId { get; set; } = string.Empty;
    public SimulationTraceKind Kind { get; set; }
    public int WorldDay { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<string> CausedByTraceIds { get; set; } = new();
    public List<string> SubjectIds { get; set; } = new();

    public static SimulationTraceRuntimeSnapshot FromState(SimulationTraceState state) => new()
    {
        TraceId = state.TraceId,
        Kind = state.Kind,
        WorldDay = state.WorldDay,
        Summary = state.Summary,
        CausedByTraceIds = state.CausedByTraceIds.ToList(),
        SubjectIds = state.SubjectIds.ToList()
    };

    public SimulationTraceState ToState() => new(TraceId, Kind, WorldDay, Summary, CausedByTraceIds, SubjectIds);
}
}
