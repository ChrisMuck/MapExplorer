#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

public enum TravelStopReason
{
    /// <summary>The expedition reached its destination.</summary>
    Arrived,
    /// <summary>The expedition reached a location on the way and stopped to look at it.</summary>
    LocationReached,
    /// <summary>Something happened that the player should see (a report, a faction reaction, hunger).</summary>
    Event,
    /// <summary>The next step could not be taken, for example because an obstacle now blocks it.</summary>
    Blocked,
    /// <summary>The expedition is no longer active.</summary>
    ExpeditionInactive
}

/// <summary>What a journey to a destination would cost, shown before the player decides.</summary>
public sealed class TravelPreview
{
    private TravelPreview(bool success, TravelRoute? route, int suppliesNeeded, bool suppliesSuffice, string? error)
    {
        Success = success;
        Route = route;
        SuppliesNeeded = suppliesNeeded;
        SuppliesSuffice = suppliesSuffice;
        Error = error;
    }

    public bool Success { get; }
    public TravelRoute? Route { get; }

    /// <summary>Days until arrival, counting each day that ends on the way.</summary>
    public int Days => Route?.DayEndsNeeded ?? 0;

    public int SuppliesNeeded { get; }

    /// <summary>False when the journey would end in hunger; the player may still decide to go.</summary>
    public bool SuppliesSuffice { get; }

    public string? Error { get; }

    public static TravelPreview Planned(TravelRoute route, int suppliesNeeded, bool suppliesSuffice) =>
        new(true, route, suppliesNeeded, suppliesSuffice, null);

    public static TravelPreview Rejected(string error) => new(false, null, 0, false, error);
}

public sealed class TravelResult
{
    private TravelResult(bool success, TravelStopReason stopReason, HexCoord? position, int stepsTaken,
        IEnumerable<EndDayResult>? days, IEnumerable<SceneDescriptionResult>? arrivalScenes, string? error)
    {
        Success = success;
        StopReason = stopReason;
        Position = position;
        StepsTaken = stepsTaken;
        Days = (days ?? Enumerable.Empty<EndDayResult>()).ToList();
        ArrivalScenes = (arrivalScenes ?? Enumerable.Empty<SceneDescriptionResult>()).ToList();
        Error = error;
    }

    public bool Success { get; }
    public TravelStopReason StopReason { get; }
    public HexCoord? Position { get; }
    public int StepsTaken { get; }

    /// <summary>Every day that ended during the journey, with its scout returns and hunger.</summary>
    public IReadOnlyList<EndDayResult> Days { get; }

    public IReadOnlyList<SceneDescriptionResult> ArrivalScenes { get; }
    public string? Error { get; }
    public bool Arrived => StopReason == TravelStopReason.Arrived;

    public static TravelResult Stopped(TravelStopReason reason, HexCoord position, int stepsTaken,
        IEnumerable<EndDayResult> days, IEnumerable<SceneDescriptionResult> arrivalScenes, string? note = null) =>
        new(true, reason, position, stepsTaken, days, arrivalScenes, note);

    public static TravelResult Rejected(string error) =>
        new(false, TravelStopReason.Blocked, null, 0, null, null, error);
}

/// <summary>
/// Travel to a chosen destination over several days (core concept 8). The journey runs step by step
/// and day by day through the ordinary move and end-day commands, so territory entries, the world
/// phase and scout returns behave exactly as on single steps. It stops as soon as something happens.
/// </summary>
public sealed class TravelToCommand
{
    private readonly MovementCostService movementCosts;
    private readonly MoveExpeditionCommand moveCommand;
    private readonly EndDayCommand endDayCommand;

    public TravelToCommand(MovementCostService movementCosts, MoveExpeditionCommand moveCommand, EndDayCommand endDayCommand)
    {
        this.movementCosts = movementCosts ?? throw new ArgumentNullException(nameof(movementCosts));
        this.moveCommand = moveCommand ?? throw new ArgumentNullException(nameof(moveCommand));
        this.endDayCommand = endDayCommand ?? throw new ArgumentNullException(nameof(endDayCommand));
    }

    public TravelPreview Preview(GameState game, HexCoord destination)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (game.Expedition.Status != ExpeditionStatus.Active) return TravelPreview.Rejected("Expedition is not active.");
        if (game.Expedition.Position == destination) return TravelPreview.Rejected("Expedition is already at the destination.");

        var route = TravelRoutePlanner.Plan(game.World, game.Knowledge, movementCosts, game.Expedition.Position, destination,
            game.Expedition.MovementPoints, game.Expedition.MaxMovementPoints);
        if (route == null) return TravelPreview.Rejected("No known route leads to the destination.");

        var suppliesNeeded = route.DayEndsNeeded * endDayCommand.SuppliesPerDay;
        return TravelPreview.Planned(route, suppliesNeeded, game.Expedition.Supplies >= suppliesNeeded);
    }

    public TravelResult Execute(GameState game, HexCoord destination)
    {
        var preview = Preview(game, destination);
        if (!preview.Success || preview.Route == null) return TravelResult.Rejected(preview.Error ?? "No route.");

        var route = preview.Route;
        var days = new List<EndDayResult>();
        var scenes = new List<SceneDescriptionResult>();
        var steps = 0;
        for (var i = 0; i < route.Steps.Count; i++)
        {
            var next = route.Steps[i];
            if (route.StepCosts[i] > game.Expedition.MovementPoints)
            {
                var eventsBeforeDay = game.Events.Events.Count;
                var day = endDayCommand.Execute(game);
                days.Add(day);
                if (!day.Success || game.Expedition.Status != ExpeditionStatus.Active)
                    return TravelResult.Stopped(TravelStopReason.ExpeditionInactive, game.Expedition.Position, steps, days, scenes, day.Error);
                if (game.Events.Events.Count > eventsBeforeDay || day.ScoutResolutions.Count > 0 || day.HungerDay)
                    return TravelResult.Stopped(TravelStopReason.Event, game.Expedition.Position, steps, days, scenes);
            }

            var eventsBeforeStep = game.Events.Events.Count;
            var move = moveCommand.Execute(game, next);
            if (!move.Success)
                return TravelResult.Stopped(TravelStopReason.Blocked, game.Expedition.Position, steps, days, scenes, move.Error);

            steps++;
            scenes.AddRange(move.ArrivalScenes);
            if (next == route.Destination)
                return TravelResult.Stopped(TravelStopReason.Arrived, game.Expedition.Position, steps, days, scenes);
            if (move.ArrivalScenes.Count > 0 || game.World.Locations.Any(location => location.Anchor.Coords.Contains(next)))
                return TravelResult.Stopped(TravelStopReason.LocationReached, game.Expedition.Position, steps, days, scenes);
            if (game.Events.Events.Count > eventsBeforeStep)
                return TravelResult.Stopped(TravelStopReason.Event, game.Expedition.Position, steps, days, scenes);
        }

        return TravelResult.Stopped(TravelStopReason.Arrived, game.Expedition.Position, steps, days, scenes);
    }
}
}
