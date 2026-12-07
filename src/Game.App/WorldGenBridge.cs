#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using WorldGen;

namespace Game.App
{

/// <summary>Player-facing campaign choices. Technical generator tuning remains in editor-only settings.</summary>
public sealed class WorldGenerationRequest
{
    public uint Seed { get; set; } = 42;
    public int Width { get; set; } = 40;
    public int Height { get; set; } = 30;
    public int FactionCount { get; set; } = 3;
    public string FactionMood { get; set; } = "Gemischt";
    public int FactionSalt { get; set; }
    public int LocationSalt { get; set; }
    public IReadOnlyDictionary<string, double> GeneratorOverrides { get; set; } = new Dictionary<string, double>();

    public GenerationParams ToGeneratorParams()
    {
        var parameters = new GenerationParams
        {
            Seed = Seed,
            MapWidth = Width,
            MapHeight = Height,
            FactionCount = FactionCount,
            FactionMood = FactionMood,
            FactionSalt = FactionSalt,
            LocationSalt = LocationSalt
        };
        foreach (var value in GeneratorOverrides)
        {
            switch (value.Key)
            {
                case "islandFalloff": parameters.IslandFalloff = (float)value.Value; break;
                case "warpStrength": parameters.WarpStrength = (float)value.Value; break;
                case "mountainAmount": parameters.MountainAmount = (float)value.Value; break;
                case "ridgeStrength": parameters.RidgeStrength = (float)value.Value; break;
                case "locationDensity": parameters.LocationDensity = (float)value.Value; break;
                case "territoryReach": parameters.TerritoryReach = (float)value.Value; break;
                case "cellsPerTown": parameters.CellsPerTown = (int)value.Value; break;
            }
        }

        return parameters;
    }
}

/// <summary>Snapshot produced by the bridge; campaign composition is intentionally left to Game.App.</summary>
public sealed class WorldGenerationBridgeResult
{
    public WorldGenerationBridgeResult(WorldState world, HexCoord baseLocation, IReadOnlyList<FactionState> factions)
    {
        World = world;
        BaseLocation = baseLocation;
        Factions = factions;
    }

    public WorldState World { get; }
    public HexCoord BaseLocation { get; }
    public IReadOnlyList<FactionState> Factions { get; }
}

/// <summary>Translates pure WorldGen output into immutable-at-the-boundary Game.Core state.</summary>
public sealed class WorldGenBridge
{
    private readonly FactionSignatureDefinitionSet? factionSignatures;
    private readonly FactionProfileDefinitionSet? factionProfiles;
    private readonly PlacementTable? placement;
    private readonly IReadOnlyDictionary<string, string>? variantLabels;
    private readonly IReadOnlyDictionary<string, LocationInitialStates>? variantInitialStates;
    private readonly FindItemDefinitionSet? findItems;

    /// <param name="variantLabels">Display names by catalog variant id; a variant without one is shown by its id.</param>
    public WorldGenBridge(
        FactionSignatureDefinitionSet? factionSignatures = null,
        FactionProfileDefinitionSet? factionProfiles = null,
        PlacementTable? placement = null,
        IReadOnlyDictionary<string, string>? variantLabels = null,
        IReadOnlyDictionary<string, LocationInitialStates>? variantInitialStates = null,
        FindItemDefinitionSet? findItems = null)
    {
        this.findItems = findItems;
        this.factionSignatures = factionSignatures;
        this.factionProfiles = factionProfiles;
        this.placement = placement;
        this.variantLabels = variantLabels;
        this.variantInitialStates = variantInitialStates;
    }

    public WorldGenerationBridgeResult Generate(WorldGenerationRequest request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var parameters = request.ToGeneratorParams();
        parameters.Placement = placement;
        return Bridge(new WorldGenerator().Generate(parameters));
    }

    public WorldGenerationBridgeResult Bridge(GeneratedWorld generated)
    {
        if (generated == null) throw new ArgumentNullException(nameof(generated));

        var qOffset = (generated.Grid.H - 1) >> 1;
        HexCoord ToCore(HexCell cell) => new(cell.AX + qOffset, cell.AZ);
        var factionIds = generated.Factions.ToDictionary(faction => faction.Id, faction => $"faction-{faction.Id}");
        var signatureProfiles = AssignSignatureProfiles(generated);
        var specialLocations = BuildLocations(generated, ToCore, factionIds, variantLabels, variantInitialStates);
        var locations = specialLocations
            .Concat(BuildSettlements(generated, ToCore, factionIds, variantLabels, variantInitialStates, placement, specialLocations))
            .ToList();
        var locationByCell = locations
            .Where(location => location.Anchor.Kind == LocationAnchorKind.Point)
            .ToDictionary(location => location.Coord, location => location.Id);
        var roadByCell = PathIds(generated.Roads, "road", ToCore);
        var riverByCell = RiverIds(generated.Rivers, ToCore);
        var tiles = generated.Grid.Cells.Select(cell => new HexTileState(
            ToCore(cell),
            ToTerrain(cell),
            elevation: Math.Max(0, (int)Math.Round(cell.Elevation)),
            isBlocked: cell.IsUnder,
            roadId: roadByCell.TryGetValue(ToCore(cell), out var roadId) ? roadId : null,
            riverId: riverByCell.TryGetValue(ToCore(cell), out var riverId) ? riverId : null,
            locationId: locationByCell.TryGetValue(ToCore(cell), out var locationId) ? locationId : null,
            ownerId: cell.Faction >= 0 && factionIds.TryGetValue(cell.Faction, out var ownerId) ? ownerId : null));
        var bounds = new HexMapBounds(generated.Grid.W + qOffset, generated.Grid.H);
        var paths = BuildPaths(generated, ToCore, locations, bounds);
        // The generated-world seed is also the seed for later non-generator simulation choices.
        // This keeps a full campaign reproducible from its generation request and command history.
        var world = new WorldState(
            new HexMapState(bounds, tiles),
            paths,
            locations,
            random: new DeterministicRandomState(generated.Params.Seed));
        AddGeneratedSoftConnections(world, specialLocations);
        var factions = generated.Factions
            .Select(faction => new FactionState(
                factionIds[faction.Id],
                faction.Name ?? factionIds[faction.Id],
                reactionProfileId: ResolveReactionProfileId(faction.Attitude, generated.Params.Seed, factionIds[faction.Id]),
                signatureProfileId: signatureProfiles.TryGetValue(faction.Id, out var profileId) ? profileId : "unassigned"))
            .ToList();
        // Find sites get their item now: which one and whose is campaign truth from the seed (core concept 4.4).
        if (findItems != null) FindItemService.PlaceGenerated(world, factions, findItems, generated.Params.Seed);
        return new WorldGenerationBridgeResult(world, ToCore(generated.Base), factions);
    }

    /// <summary>
    /// Creates optional, hidden world links only after terrain, territories and location instances
    /// exist. They are evidence-thread candidates, not quests and not player-visible map edges.
    /// </summary>
    private static void AddGeneratedSoftConnections(WorldState world, IReadOnlyList<SpecialLocationState> locations)
    {
        var ordered = locations.OrderBy(location => location.Coord.Q).ThenBy(location => location.Coord.R).ThenBy(location => location.Id, StringComparer.Ordinal).ToList();
        if (ordered.Count < 2) return;

        var connectionKinds = new[] { "recurring-sign", "contextual-access" };
        for (var index = 0; index < connectionKinds.Length; index++)
        {
            var source = ordered[index % ordered.Count];
            var target = ordered[(index + 1) % ordered.Count];
            world.AddConnection(new WorldConnectionState(
                world.RuntimeIds.Allocate("generated-soft-connection"),
                source.Id,
                target.Id,
                connectionKinds[index],
                world.WorldDay,
                new[] { "generated", "optional", "unconfirmed" }));
        }
    }

    /// <summary>
    /// The generator rolls each people's attitude with the world seed; here one of the profiles with that
    /// disposition is picked, again by seed. Which people is open or hostile is therefore no fixed fact
    /// of the content, and new profiles per attitude only need to be added to the data.
    /// </summary>
    private string ResolveReactionProfileId(string? generatedAttitude, uint seed, string factionId)
    {
        var attitude = string.IsNullOrWhiteSpace(generatedAttitude) ? "neutral-cautious" : generatedAttitude!.Trim();
        var candidates = factionProfiles?.WithDisposition(attitude) ?? Array.Empty<FactionProfileDefinition>();
        if (candidates.Count > 0)
        {
            return candidates[SeededChance.Pick(seed, candidates.Count, "faction-profile", factionId)].Id;
        }

        var profileId = attitude;
        if (factionProfiles != null && factionProfiles.All.Count > 0 && factionProfiles.Find(profileId) == null)
        {
            throw new InvalidOperationException($"Generated faction references unknown reaction profile '{profileId}'.");
        }

        return profileId;
    }

    private IReadOnlyDictionary<int, string> AssignSignatureProfiles(GeneratedWorld generated)
    {
        var profiles = factionSignatures?.ProfileIds.ToList() ?? new List<string>();
        if (profiles.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        // This assignment is campaign truth. It uses the world seed but is not exposed in the
        // campaign UI, so a familiar sign cannot be mapped to a faction before it is discovered.
        var state = unchecked((int)generated.Params.Seed ^ generated.Params.FactionSalt * 486187739);
        for (var index = profiles.Count - 1; index > 0; index--)
        {
            state = unchecked(state * 1103515245 + 12345);
            var swapIndex = (state & int.MaxValue) % (index + 1);
            (profiles[index], profiles[swapIndex]) = (profiles[swapIndex], profiles[index]);
        }

        return generated.Factions
            .OrderBy(faction => faction.Id)
            .Select((faction, index) => new { faction.Id, ProfileId = profiles[index % profiles.Count] })
            .ToDictionary(item => item.Id, item => item.ProfileId);
    }

    private static IReadOnlyList<SpecialLocationState> BuildLocations(
        GeneratedWorld world,
        Func<HexCell, HexCoord> toCore,
        IReadOnlyDictionary<int, string> factionIds,
        IReadOnlyDictionary<string, string>? variantLabels,
        IReadOnlyDictionary<string, LocationInitialStates>? variantInitialStates)
    {
        var results = new List<SpecialLocationState>();
        for (var index = 0; index < world.Specials.Count; index++)
        {
            var source = world.Specials[index];
            var sourceAnchor = source.Anchor;
            var anchor = sourceAnchor.Kind switch
            {
                AnchorKind.Edge when sourceAnchor.Cells.Count >= 2 => LocationAnchor.Edge(toCore(sourceAnchor.Cells[0]), toCore(sourceAnchor.Cells[1])),
                AnchorKind.Area when sourceAnchor.Cells.Count > 0 => LocationAnchor.Area(sourceAnchor.Cells.Select(toCore)),
                _ => LocationAnchor.Point(toCore(source.Cell))
            };
            var relations = Relations(source, factionIds);
            results.Add(new SpecialLocationState(
                $"worldgen-location-{index + 1}",
                KindFor(source.Archetype),
                toCore(source.Cell),
                variantLabels != null && variantLabels.TryGetValue(source.Variant, out var label) ? label : source.Variant,
                anchor,
                CatalogArchetypeFor(source.Archetype),
                source.Variant,
                source.Modifiers.Select(ModifierIdFor),
                interactionStateId: StartState(variantInitialStates, source.Variant).Interaction,
                operationalStateId: StartState(variantInitialStates, source.Variant).Operational,
                presenceStateId: StartState(variantInitialStates, source.Variant).Presence,
                factionRelations: relations,
                contextTags: source.ContextTags,
                evidenceSeedIds: source.EvidenceSeedIds));
        }

        return results;
    }

    private static LocationInitialStates StartState(IReadOnlyDictionary<string, LocationInitialStates>? states, string variantId)
    {
        return states != null && states.TryGetValue(variantId, out var found)
            ? found
            : new LocationInitialStates(LocationStateIds.Interaction.Untouched, LocationStateIds.Operational.None, LocationStateIds.Presence.Unknown);
    }

    /// <summary>
    /// Capitals, towns and villages of the factions become contact places owned by their faction, and the expedition base becomes a place of its own.
    /// The player sees the general designation of the variant; the generated own name stays in <see cref="SpecialLocationState.ProperName"/>.
    /// </summary>
    private static IReadOnlyList<SpecialLocationState> BuildSettlements(
        GeneratedWorld world,
        Func<HexCell, HexCoord> toCore,
        IReadOnlyDictionary<int, string> factionIds,
        IReadOnlyDictionary<string, string>? variantLabels,
        IReadOnlyDictionary<string, LocationInitialStates>? variantInitialStates,
        PlacementTable? placement,
        IReadOnlyList<SpecialLocationState> specials)
    {
        var rules = (placement ?? PlacementTable.Default()).Settlements;
        var results = new List<SpecialLocationState>();
        // An edge place (bridge, pass) lies between two hexes; only point places occupy a hex of their own.
        var occupied = new HashSet<HexCoord>(specials.Where(location => location.Anchor.Kind == LocationAnchorKind.Point).Select(location => location.Coord));
        var index = specials.Count;

        void Add(HexCell cell, string variantId, string? properName, int factionId)
        {
            var coord = toCore(cell);
            if (!occupied.Add(coord) || !factionIds.TryGetValue(factionId, out var owner)) return;
            index++;
            var state = StartState(variantInitialStates, variantId);
            var label = variantLabels != null && variantLabels.TryGetValue(variantId, out var found) ? found : variantId;
            results.Add(new SpecialLocationState(
                $"worldgen-location-{index}",
                LocationKind.Settlement,
                coord,
                label,
                LocationAnchor.Point(coord),
                "contact-site",
                variantId,
                new[] { "modifier-faction-owned" },
                interactionStateId: state.Interaction,
                operationalStateId: state.Operational,
                presenceStateId: state.Presence,
                factionRelations: new[] { new LocationFactionRelationState(owner, LocationFactionRelationKind.Claimed, new[] { "settlement" }) },
                contextTags: new[] { "settlement", "territorial-claim" },
                evidenceSeedIds: new[] { "evidence-claim-markers" },
                properName: properName));
        }

        foreach (var faction in world.Factions.OrderBy(item => item.Id))
        {
            if (faction.Seed != null) Add(faction.Seed, rules.CapitalVariant, faction.Seed.PlaceName, faction.Id);
            foreach (var town in faction.Towns) Add(town, rules.TownVariant, town.PlaceName, faction.Id);
            foreach (var village in faction.Villages) Add(village.Cell, village.Fishing ? rules.FishingVillageVariant : rules.VillageVariant, village.Name, faction.Id);
        }

        if (world.Base != null)
        {
            var coord = toCore(world.Base);
            if (occupied.Add(coord)) results.Add(new SpecialLocationState("base-camp", LocationKind.BaseCamp, coord, "Basislager"));
        }

        return results;
    }

    private static IEnumerable<LocationFactionRelationState> Relations(SpecialLocation source, IReadOnlyDictionary<int, string> factionIds)
    {
        var relationFactionId = source.Owner >= 0 ? source.Owner : source.WatchedBy;
        if (source.Owner >= 0 && factionIds.TryGetValue(source.Owner, out var owner))
        {
            yield return new LocationFactionRelationState(owner, LocationFactionRelationKind.Claimed, source.ContextTags);
        }
        if (source.WatchedBy >= 0 && factionIds.TryGetValue(source.WatchedBy, out var watcher))
        {
            yield return new LocationFactionRelationState(watcher, LocationFactionRelationKind.Watched, source.ContextTags);
        }
        if (relationFactionId >= 0 && factionIds.TryGetValue(relationFactionId, out var relatedFaction))
        {
            if (source.Modifiers.Contains("Sacred"))
            {
                yield return new LocationFactionRelationState(relatedFaction, LocationFactionRelationKind.Sacred, source.ContextTags);
            }
            if (source.Modifiers.Contains("Guarded"))
            {
                yield return new LocationFactionRelationState(relatedFaction, LocationFactionRelationKind.Guarded, source.ContextTags);
            }
        }
    }

    private static Dictionary<HexCoord, string> PathIds(IEnumerable<List<HexCell>> paths, string prefix, Func<HexCell, HexCoord> toCore)
    {
        var result = new Dictionary<HexCoord, string>();
        var index = 0;
        foreach (var path in paths)
        {
            index++;
            foreach (var cell in path) result[toCore(cell)] = $"{prefix}-{index}";
        }
        return result;
    }

    private static Dictionary<HexCoord, string> RiverIds(IEnumerable<River> rivers, Func<HexCell, HexCoord> toCore)
    {
        var result = new Dictionary<HexCoord, string>();
        var index = 0;
        foreach (var river in rivers)
        {
            index++;
            foreach (var cell in river.Cells) result[toCore(cell)] = $"river-{index}";
        }
        return result;
    }

    private static IReadOnlyList<WorldPathState> BuildPaths(
        GeneratedWorld world,
        Func<HexCell, HexCoord> toCore,
        IReadOnlyList<SpecialLocationState> locations,
        HexMapBounds bounds)
    {
        var paths = new List<WorldPathState>();
        for (var index = 0; index < world.Roads.Count; index++) paths.Add(new WorldPathState($"road-{index + 1}", WorldPathKind.Road, world.Roads[index].Select(toCore)));
        for (var index = 0; index < world.Rivers.Count; index++) paths.Add(new WorldPathState($"river-{index + 1}", WorldPathKind.River, world.Rivers[index].Cells.Select(toCore)));

        // A blocking edge needs a visible line. Crossings over rivers already have one; every other
        // route obstacle (for example a collapsed pass) gets a Chasm line across its edge.
        var chasmIndex = 0;
        foreach (var location in locations.Where(WorldObstaclePathRules.IsRouteObstacleEdge))
        {
            var a = location.Anchor.Coords[0];
            var b = location.Anchor.Coords[1];
            if (WorldObstaclePathRules.PathSupportsEdge(paths, a, b)) continue;
            chasmIndex++;
            paths.Add(new WorldPathState($"chasm-{chasmIndex}", WorldPathKind.Chasm, WorldObstaclePathRules.CrossingLine(a, b, bounds)));
        }

        return paths;
    }

    private static TerrainType ToTerrain(HexCell cell) => cell.Biome switch
    {
        (int)Biome.Ocean or (int)Biome.Lake => TerrainType.Water,
        (int)Biome.Coast or (int)Biome.Riverlands => TerrainType.Coast,
        (int)Biome.Forest or (int)Biome.DeepForest or (int)Biome.Jungle => TerrainType.Forest,
        (int)Biome.Swamp => TerrainType.Swamp,
        (int)Biome.Desert or (int)Biome.Wasteland => TerrainType.Desert,
        (int)Biome.Mountains or (int)Biome.Volcanic => TerrainType.Mountain,
        (int)Biome.Highlands or (int)Biome.Tundra => TerrainType.Hills,
        _ => TerrainType.Grassland
    };

    private static LocationKind KindFor(string archetype) => CatalogArchetypeFor(archetype) switch
    {
        "route-obstacle" => LocationKind.BrokenRavine,
        "investigation-site" or "containment-site" => LocationKind.Ruin,
        "hazard-site" => LocationKind.Landmark,
        _ => LocationKind.Landmark
    };

    /// <summary>Catalog archetype id for a generator archetype name.</summary>
    public static string CatalogArchetypeFor(string archetype) => archetype switch
    {
        "Wegehindernis" => "route-obstacle",
        "Untersuchungsort" => "investigation-site",
        "Verwahrungsort" => "containment-site",
        "Spurenort" => "investigation-site",
        "Ressourcenort" => "natural-phenomenon",
        "Gefahrenzone" => "hazard-site",
        "Landmarke" => "natural-phenomenon",
        "Grenzzeichen" => "territorial-marker",
        "Fundort" => "investigation-site",
        _ => "natural-phenomenon"
    };

    private static string ModifierIdFor(string modifier) => modifier switch
    {
        "FactionOwned" => "modifier-faction-owned",
        "Sacred" => "modifier-sacred",
        "Watched" => "modifier-watched",
        _ => $"modifier-worldgen-{Normalize(modifier)}"
    };

    private static string Normalize(string value)
    {
        return new string((value ?? "unknown").ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray()).Trim('-');
    }
}
}
