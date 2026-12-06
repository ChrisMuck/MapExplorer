#nullable enable
using System;

namespace Game.Core
{

/// <summary>
/// Whether the expedition can cross the edge between two neighbouring tiles. Edge obstacles (a broken
/// bridge, a ravine) block it while they are in a blocking state, unless an opened route crosses them.
/// Shared by single steps and travel routes so both follow the same rule.
/// </summary>
public static class WorldPassability
{
    public static bool IsEdgeBlocked(WorldState world, HexCoord from, HexCoord to)
    {
        if (world == null)
        {
            throw new ArgumentNullException(nameof(world));
        }

        if (HasOpenedRouteAcrossEdge(world, from, to))
        {
            return false;
        }

        foreach (var location in world.Locations)
        {
            if (location.Anchor.Kind == LocationAnchorKind.Edge &&
                location.Anchor.Coords.Count == 2 &&
                EdgeMatches(location.Anchor.Coords[0], location.Anchor.Coords[1], from, to) &&
                IsBlockingOperationalState(location.OperationalStateId))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasOpenedRouteAcrossEdge(WorldState world, HexCoord from, HexCoord to)
    {
        foreach (var path in world.Paths)
        {
            // An authored visual road can still end at a damaged bridge or ravine. Only the ordinary
            // OpenRoute effect creates a route that overrides an active edge obstacle; otherwise a
            // drawn historical road could make a blocked location traversable by accident.
            if (path.Kind != WorldPathKind.Road ||
                !path.Id.StartsWith("route-opened-", StringComparison.Ordinal))
            {
                continue;
            }

            for (var i = 0; i < path.Coords.Count - 1; i++)
            {
                if (EdgeMatches(path.Coords[i], path.Coords[i + 1], from, to))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool EdgeMatches(HexCoord a, HexCoord b, HexCoord from, HexCoord to)
    {
        return (a == from && b == to) || (a == to && b == from);
    }

    private static bool IsBlockingOperationalState(string operationalStateId)
    {
        return operationalStateId == LocationStateIds.Operational.Blocked ||
            operationalStateId == LocationStateIds.Operational.RiskyPassage ||
            operationalStateId == LocationStateIds.Operational.Destroyed ||
            operationalStateId == LocationStateIds.Operational.Sealed;
    }
}
}
