#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>A planned route to a destination: the tiles to enter in order and the days it takes.</summary>
public sealed class TravelRoute
{
    public TravelRoute(HexCoord start, IEnumerable<HexCoord> steps, IEnumerable<int> stepCosts, int dayEndsNeeded)
    {
        Start = start;
        Steps = steps.ToList();
        StepCosts = stepCosts.ToList();
        if (Steps.Count != StepCosts.Count)
        {
            throw new ArgumentException("Every step needs exactly one entry cost.");
        }

        DayEndsNeeded = dayEndsNeeded;
    }

    public HexCoord Start { get; }

    /// <summary>The tiles to enter, in order, ending at the destination. The start tile is not included.</summary>
    public IReadOnlyList<HexCoord> Steps { get; }

    public IReadOnlyList<int> StepCosts { get; }

    public HexCoord Destination => Steps.Count == 0 ? Start : Steps[Steps.Count - 1];

    public int TotalCost => StepCosts.Sum();

    /// <summary>How many times the day has to end before the expedition arrives.</summary>
    public int DayEndsNeeded { get; }
}

/// <summary>
/// Finds the cheapest route over tiles the expedition knows (core concept 8: travel to a destination).
/// Unknown tiles are never planned through; single steps into the unknown stay a separate choice.
/// </summary>
public static class TravelRoutePlanner
{
    public static TravelRoute? Plan(
        WorldState world,
        KnowledgeState knowledge,
        MovementCostService movementCosts,
        HexCoord from,
        HexCoord to,
        int currentMovementPoints,
        int maxMovementPoints)
    {
        if (world == null) throw new ArgumentNullException(nameof(world));
        if (knowledge == null) throw new ArgumentNullException(nameof(knowledge));
        if (movementCosts == null) throw new ArgumentNullException(nameof(movementCosts));
        if (maxMovementPoints < 1) return null;
        if (from == to) return new TravelRoute(from, Array.Empty<HexCoord>(), Array.Empty<int>(), 0);
        if (!IsPlannable(world, knowledge, movementCosts, to, maxMovementPoints, out _)) return null;

        var distance = new Dictionary<HexCoord, int> { [from] = 0 };
        var previous = new Dictionary<HexCoord, HexCoord>();
        var open = new SortedSet<(int Cost, int Q, int R)> { (0, from.Q, from.R) };
        while (open.Count > 0)
        {
            var current = open.Min;
            open.Remove(current);
            var coord = new HexCoord(current.Q, current.R);
            if (coord == to) break;
            if (current.Cost > distance[coord]) continue;

            foreach (var neighbor in coord.Neighbors())
            {
                if (!IsPlannable(world, knowledge, movementCosts, neighbor, maxMovementPoints, out var entryCost)) continue;
                if (WorldPassability.IsEdgeBlocked(world, coord, neighbor)) continue;
                var cost = current.Cost + entryCost;
                if (distance.TryGetValue(neighbor, out var known) && known <= cost) continue;
                if (distance.ContainsKey(neighbor)) open.Remove((known, neighbor.Q, neighbor.R));
                distance[neighbor] = cost;
                previous[neighbor] = coord;
                open.Add((cost, neighbor.Q, neighbor.R));
            }
        }

        if (!previous.ContainsKey(to)) return null;

        var steps = new List<HexCoord>();
        for (var step = to; step != from; step = previous[step])
        {
            steps.Add(step);
        }

        steps.Reverse();
        var costs = steps.Select(step => EntryCost(world, movementCosts, step)).ToList();
        return new TravelRoute(from, steps, costs, CountDayEnds(costs, currentMovementPoints, maxMovementPoints));
    }

    /// <summary>Day ends needed when each step must fit into the movement points left that day.</summary>
    public static int CountDayEnds(IEnumerable<int> stepCosts, int currentMovementPoints, int maxMovementPoints)
    {
        var dayEnds = 0;
        var left = currentMovementPoints;
        foreach (var cost in stepCosts)
        {
            if (cost > left)
            {
                dayEnds++;
                left = maxMovementPoints;
            }

            left -= cost;
        }

        return dayEnds;
    }

    private static bool IsPlannable(WorldState world, KnowledgeState knowledge, MovementCostService movementCosts, HexCoord coord, int maxMovementPoints, out int entryCost)
    {
        entryCost = 0;
        if (knowledge.GetTileKnowledge(coord) == KnowledgeLevel.Unknown) return false;
        if (!world.Map.TryGetTile(coord, out var tile) || tile == null) return false;
        var cost = movementCosts.GetEntryCost(tile);
        if (!cost.CanEnter || cost.Cost > maxMovementPoints) return false;
        entryCost = cost.Cost;
        return true;
    }

    private static int EntryCost(WorldState world, MovementCostService movementCosts, HexCoord coord)
    {
        world.Map.TryGetTile(coord, out var tile);
        return movementCosts.GetEntryCost(tile!).Cost;
    }
}
}
