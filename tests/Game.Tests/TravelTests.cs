#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>Travel to a destination over several days, and hunger instead of instant loss (core concept 8).</summary>
internal sealed class TravelTests
{
    public void RunAll()
    {
        RoutePlansOnlyOverKnownTiles();
        DayEndsFollowTheMovementPoints();
        BlockedEdgeIsAvoided();
        PreviewNamesDaysAndSupplies();
        TravelArrivesOverSeveralDays();
        TravelStopsWhenTheExpeditionGoesHungry();
        TravelStopsAtALocationOnTheWay();
        TravelToUnknownDestinationIsRejected();
    }

    private static void RoutePlansOnlyOverKnownTiles()
    {
        var game = Game(width: 5, height: 3);
        // Make the direct row unknown in the middle; the route must go around through known tiles.
        Forget(game, new HexCoord(2, 0));
        var route = Plan(game, new HexCoord(4, 0));
        AssertTrue(route != null, "A route around an unknown tile exists");
        AssertFalse(route!.Steps.Contains(new HexCoord(2, 0)), "The route never plans through an unknown tile");

        foreach (var r in new[] { 0, 1, 2 }) Forget(game, new HexCoord(2, r));
        AssertTrue(Plan(game, new HexCoord(4, 0)) == null, "No route exists when only unknown tiles connect");
    }

    private static void DayEndsFollowTheMovementPoints()
    {
        AssertEqual(1, TravelRoutePlanner.CountDayEnds(new[] { 1, 1, 1, 1, 1, 1 }, 4, 4), "Six steps of one with four points a day need one day end");
        AssertEqual(1, TravelRoutePlanner.CountDayEnds(new[] { 1, 1 }, 1, 4), "A tired expedition ends the day earlier");
        AssertEqual(2, TravelRoutePlanner.CountDayEnds(new[] { 3, 3, 3 }, 4, 4), "A step must fit into the points left that day");
    }

    private static void BlockedEdgeIsAvoided()
    {
        var bridge = new SpecialLocationState("bridge", LocationKind.BrokenRavine, new HexCoord(1, 0), "Brücke",
            LocationAnchor.Edge(new HexCoord(1, 0), new HexCoord(2, 0)), null, null,
            operationalStateId: LocationStateIds.Operational.Blocked);
        var game = Game(width: 4, height: 1, locations: new[] { bridge });
        AssertTrue(Plan(game, new HexCoord(3, 0)) == null, "A blocked edge is not crossed when no way around exists");

        var wide = Game(width: 4, height: 2, locations: new[] { bridge });
        var route = Plan(wide, new HexCoord(3, 0));
        AssertTrue(route != null, "A way around the blocked edge is found");
        for (var i = 0; i < route!.Steps.Count; i++)
        {
            var from = i == 0 ? route.Start : route.Steps[i - 1];
            AssertFalse(WorldPassability.IsEdgeBlocked(wide.World, from, route.Steps[i]), "No step of the route crosses the blocked edge");
        }
    }

    private static void PreviewNamesDaysAndSupplies()
    {
        var game = Game(width: 8, height: 1, supplies: 5);
        var preview = Travel().Preview(game, new HexCoord(6, 0));
        AssertTrue(preview.Success, "Preview succeeds for a known destination");
        AssertEqual(1, preview.Days, "Six steps need one day end");
        AssertEqual(1, preview.SuppliesNeeded, "One day end costs one supply");
        AssertTrue(preview.SuppliesSuffice, "Five supplies are enough");

        var hungry = Game(width: 8, height: 1, supplies: 0);
        AssertFalse(Travel().Preview(hungry, new HexCoord(6, 0)).SuppliesSuffice, "The preview warns when the journey would end in hunger");
    }

    private static void TravelArrivesOverSeveralDays()
    {
        var game = Game(width: 8, height: 1, supplies: 5);
        var result = Travel().Execute(game, new HexCoord(6, 0));
        AssertTrue(result.Success && result.Arrived, "The expedition arrives");
        AssertEqual(new HexCoord(6, 0), game.Expedition.Position, "The expedition stands at the destination");
        AssertEqual(1, result.Days.Count, "One day ended on the way");
        AssertEqual(2, game.World.WorldDay, "The world advanced with the journey");
        AssertEqual(4, game.Expedition.Supplies, "The day on the way ate one supply");
        AssertEqual(6, result.StepsTaken, "Every tile of the route was entered");
    }

    private static void TravelStopsWhenTheExpeditionGoesHungry()
    {
        var game = Game(width: 8, height: 1, supplies: 0);
        var result = Travel().Execute(game, new HexCoord(6, 0));
        AssertEqual(TravelStopReason.Event, result.StopReason, "The journey stops when the expedition goes hungry");
        AssertTrue(result.Days.Single().HungerDay, "The stop is caused by a hunger day");
        AssertEqual(ExpeditionStatus.Active, game.Expedition.Status, "Hunger does not end the expedition");
        AssertEqual(new HexCoord(4, 0), game.Expedition.Position, "The expedition stops where the day ended");
    }

    private static void TravelStopsAtALocationOnTheWay()
    {
        var grave = new SpecialLocationState("grave", LocationKind.MarkedGrave, new HexCoord(2, 0), "Grab");
        var game = Game(width: 8, height: 1, supplies: 5, locations: new[] { grave });
        var result = Travel().Execute(game, new HexCoord(6, 0));
        AssertEqual(TravelStopReason.LocationReached, result.StopReason, "The journey stops at a location on the way");
        AssertEqual(new HexCoord(2, 0), game.Expedition.Position, "The expedition stands at the location");
    }

    private static void TravelToUnknownDestinationIsRejected()
    {
        var game = Game(width: 5, height: 1);
        Forget(game, new HexCoord(4, 0));
        var result = Travel().Execute(game, new HexCoord(4, 0));
        AssertFalse(result.Success, "Travel to an unknown tile is rejected");
        AssertEqual(new HexCoord(0, 0), game.Expedition.Position, "A rejected journey does not move the expedition");
    }

    private static TravelToCommand Travel()
    {
        var costs = new MovementCostService();
        return new TravelToCommand(costs, new MoveExpeditionCommand(costs), new EndDayCommand());
    }

    private static TravelRoute? Plan(GameState game, HexCoord to) =>
        TravelRoutePlanner.Plan(game.World, game.Knowledge, new MovementCostService(), game.Expedition.Position, to,
            game.Expedition.MovementPoints, game.Expedition.MaxMovementPoints);

    private static GameState Game(int width, int height, int supplies = 10, IEnumerable<SpecialLocationState>? locations = null)
    {
        var bounds = new HexMapBounds(width, height);
        var map = HexMapState.CreateFilled(bounds, TerrainType.Grassland);
        var knowledge = new KnowledgeState();
        foreach (var coord in bounds.AllCoords()) knowledge.SetTileKnowledge(coord, KnowledgeLevel.Confirmed);
        var expedition = new ExpeditionState(1, new HexCoord(0, 0),
            new[] { new ExpeditionMemberState("scout", "Mara", ExpeditionMemberRole.Scout), new ExpeditionMemberState("carrier", "Ilse", ExpeditionMemberRole.Carrier) },
            movementPoints: 4, maxMovementPoints: 4, supplies: supplies);
        // The base lies outside the route so every day on the way eats supplies.
        return new GameState(new WorldState(map, locations: locations), knowledge, new PlayerNotesState(), expedition, new BaseState(new HexCoord(0, height - 1 + 10)));
    }

    private static void Forget(GameState game, HexCoord coord) => game.Knowledge.SetTileKnowledge(coord, KnowledgeLevel.Unknown);

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message + ": expected true.");
    }

    private static void AssertFalse(bool condition, string message)
    {
        if (condition) throw new InvalidOperationException(message + ": expected false.");
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}.");
    }
}
