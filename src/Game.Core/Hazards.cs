#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>Weather moves through the world for a while; a path hazard stays on its tile.</summary>
public enum HazardKind
{
    Weather,
    Path
}

/// <summary>
/// The fixed consequence of a hazard (core concept 3.2). Nothing here is rolled: whoever goes
/// anyway carries exactly these consequences.
/// </summary>
public sealed class HazardEffect
{
    public static readonly HazardEffect None = new HazardEffect(0, false, false, 0);

    public HazardEffect(int supplyLoss, bool injuresMember, bool haltsTravel, int extraMovementCost)
    {
        if (supplyLoss < 0) throw new ArgumentOutOfRangeException(nameof(supplyLoss));
        if (extraMovementCost < 0) throw new ArgumentOutOfRangeException(nameof(extraMovementCost));
        SupplyLoss = supplyLoss;
        InjuresMember = injuresMember;
        HaltsTravel = haltsTravel;
        ExtraMovementCost = extraMovementCost;
    }

    /// <summary>Supplies lost when entering an affected tile.</summary>
    public int SupplyLoss { get; }

    /// <summary>One member is injured when entering an affected tile.</summary>
    public bool InjuresMember { get; }

    /// <summary>The expedition cannot move on while it stands in the affected area.</summary>
    public bool HaltsTravel { get; }

    /// <summary>Extra movement points the step into an affected tile costs.</summary>
    public int ExtraMovementCost { get; }

    public bool IsNone => SupplyLoss == 0 && !InjuresMember && !HaltsTravel && ExtraMovementCost == 0;
}

/// <summary>Authored hazard type loaded from game data (GameData/World/hazard-definitions.json).</summary>
public sealed class HazardDefinition
{
    public HazardDefinition(
        string id,
        HazardKind kind,
        string nameTextId,
        string noticeTextId,
        HazardEffect effect,
        IEnumerable<TerrainType>? terrains = null,
        ExpeditionMemberRole? mitigatingRole = null,
        HazardEffect? mitigatedEffect = null,
        int radius = 0,
        int warningDays = 0,
        int minActiveDays = 0,
        int maxActiveDays = 0,
        int driftIntervalDays = 0,
        int dailyFormationPercent = 0,
        int maxConcurrent = 0,
        int tilesPerHazard = 0,
        string? mitigationTextId = null)
    {
        Id = Require(id, nameof(id));
        Kind = kind;
        NameTextId = Require(nameTextId, nameof(nameTextId));
        NoticeTextId = Require(noticeTextId, nameof(noticeTextId));
        Effect = effect ?? throw new ArgumentNullException(nameof(effect));
        Terrains = (terrains ?? Enumerable.Empty<TerrainType>()).Distinct().ToList();
        if (mitigatingRole.HasValue != (mitigatedEffect != null))
            throw new ArgumentException($"Hazard '{Id}' needs both a mitigating role and a mitigated effect, or neither.");
        MitigatingRole = mitigatingRole;
        MitigatedEffect = mitigatedEffect;
        Radius = radius;
        WarningDays = warningDays;
        MinActiveDays = minActiveDays;
        MaxActiveDays = maxActiveDays;
        DriftIntervalDays = driftIntervalDays;
        DailyFormationPercent = dailyFormationPercent;
        MaxConcurrent = maxConcurrent;
        TilesPerHazard = tilesPerHazard;
        MitigationTextId = string.IsNullOrWhiteSpace(mitigationTextId) ? null : mitigationTextId!.Trim();
    }

    public string Id { get; }
    public HazardKind Kind { get; }
    public string NameTextId { get; }

    /// <summary>What the expedition sees when it notices the hazard (omen for weather, sign for paths).</summary>
    public string NoticeTextId { get; }

    public HazardEffect Effect { get; }

    /// <summary>Weather forms over these terrains; path hazards lie on these terrains.</summary>
    public IReadOnlyList<TerrainType> Terrains { get; }

    public ExpeditionMemberRole? MitigatingRole { get; }
    public HazardEffect? MitigatedEffect { get; }

    /// <summary>How the mitigating role softens the hazard, for the warning text.</summary>
    public string? MitigationTextId { get; }

    /// <summary>Weather: tiles around the centre that are affected.</summary>
    public int Radius { get; }

    /// <summary>Weather: days between forming (visible omen) and becoming active. At least one.</summary>
    public int WarningDays { get; }

    public int MinActiveDays { get; }
    public int MaxActiveDays { get; }

    /// <summary>Weather: the front moves one tile every this many days.</summary>
    public int DriftIntervalDays { get; }

    /// <summary>Weather: chance per day, from the world seed, that a new front forms.</summary>
    public int DailyFormationPercent { get; }

    /// <summary>Weather: at most this many fronts of this type at the same time.</summary>
    public int MaxConcurrent { get; }

    /// <summary>Path: one hazard per this many matching tiles when a world is created.</summary>
    public int TilesPerHazard { get; }

    /// <summary>The consequence for this group: a contributing mitigating role softens it.</summary>
    public HazardEffect EffectFor(ExpeditionState expedition)
    {
        if (expedition == null) throw new ArgumentNullException(nameof(expedition));
        return MitigatingRole.HasValue && MitigatedEffect != null && LocationInteractionService.HasContributingRole(expedition, MitigatingRole.Value)
            ? MitigatedEffect
            : Effect;
    }

    private static string Require(string value, string name) => string.IsNullOrWhiteSpace(value)
        ? throw new ArgumentException("Value must not be empty.", name)
        : value.Trim();
}

public sealed class HazardDefinitionSet
{
    public static readonly HazardDefinitionSet Empty = new HazardDefinitionSet(Array.Empty<HazardDefinition>());

    private readonly Dictionary<string, HazardDefinition> definitions;

    public HazardDefinitionSet(IEnumerable<HazardDefinition> definitions)
    {
        this.definitions = new Dictionary<string, HazardDefinition>(StringComparer.Ordinal);
        foreach (var definition in definitions ?? throw new ArgumentNullException(nameof(definitions)))
        {
            if (!this.definitions.TryAdd(definition.Id, definition))
                throw new ArgumentException($"Hazard definition '{definition.Id}' occurs more than once.");
        }
    }

    public IReadOnlyList<HazardDefinition> All => definitions.Values.OrderBy(item => item.Id, StringComparer.Ordinal).ToList();

    public HazardDefinition? Find(string id) => id != null && definitions.TryGetValue(id, out var definition) ? definition : null;
}

/// <summary>
/// Where a hazard lies on which day. Weather drifts one tile every <see cref="DriftIntervalDays"/>
/// days, so its position on any day follows from the footprint alone: whoever knows the footprint
/// can predict it exactly.
/// </summary>
public sealed class HazardFootprint
{
    public HazardFootprint(
        HexCoord origin,
        int originDay,
        int radius,
        HexDirection? driftDirection = null,
        int driftIntervalDays = 0,
        int? activeFromDay = null,
        int? endsAfterDay = null)
    {
        if (originDay < 1) throw new ArgumentOutOfRangeException(nameof(originDay));
        if (radius < 0) throw new ArgumentOutOfRangeException(nameof(radius));
        if (driftDirection.HasValue && driftIntervalDays < 1) throw new ArgumentOutOfRangeException(nameof(driftIntervalDays));
        if (activeFromDay.HasValue && activeFromDay.Value < originDay) throw new ArgumentOutOfRangeException(nameof(activeFromDay));
        if (endsAfterDay.HasValue && endsAfterDay.Value < (activeFromDay ?? originDay)) throw new ArgumentOutOfRangeException(nameof(endsAfterDay));
        Origin = origin;
        OriginDay = originDay;
        Radius = radius;
        DriftDirection = driftDirection;
        DriftIntervalDays = driftDirection.HasValue ? driftIntervalDays : 0;
        ActiveFromDay = activeFromDay;
        EndsAfterDay = endsAfterDay;
    }

    public HexCoord Origin { get; }
    public int OriginDay { get; }
    public int Radius { get; }
    public HexDirection? DriftDirection { get; }
    public int DriftIntervalDays { get; }

    /// <summary>First day the hazard has consequences; null means from its origin day on.</summary>
    public int? ActiveFromDay { get; }

    /// <summary>Last day the hazard exists; null means it stays.</summary>
    public int? EndsAfterDay { get; }

    public HexCoord CenterOn(int day)
    {
        if (!DriftDirection.HasValue || day <= OriginDay) return Origin;
        var steps = (day - OriginDay) / DriftIntervalDays;
        var center = Origin;
        for (var i = 0; i < steps; i++) center = center.Neighbor(DriftDirection.Value);
        return center;
    }

    public bool ExistsOn(int day) => day >= OriginDay && (!EndsAfterDay.HasValue || day <= EndsAfterDay.Value);

    public bool IsOverOn(int day) => EndsAfterDay.HasValue && day > EndsAfterDay.Value;

    public bool IsActiveOn(int day) => ExistsOn(day) && day >= (ActiveFromDay ?? OriginDay);

    public bool AffectsOn(HexCoord coord, int day) => IsActiveOn(day) && CenterOn(day).DistanceTo(coord) <= Radius;

    /// <summary>Whether any tile of the area lies within <paramref name="range"/> of <paramref name="observer"/>.</summary>
    public bool WithinRangeOn(HexCoord observer, int range, int day) => ExistsOn(day) && CenterOn(day).DistanceTo(observer) <= range + Radius;
}

/// <summary>World truth: a hazard that exists in the world.</summary>
public sealed class HazardState
{
    public HazardState(string id, string definitionId, HazardFootprint footprint)
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("Hazard id must not be empty.", nameof(id)) : id.Trim();
        DefinitionId = string.IsNullOrWhiteSpace(definitionId) ? throw new ArgumentException("Hazard definition id must not be empty.", nameof(definitionId)) : definitionId.Trim();
        Footprint = footprint ?? throw new ArgumentNullException(nameof(footprint));
    }

    public string Id { get; }
    public string DefinitionId { get; }
    public HazardFootprint Footprint { get; }
}

/// <summary>How the expedition learned about a hazard.</summary>
public enum HazardKnowledgeSource
{
    Sighted,
    Scout,
    Inhabitant
}

/// <summary>
/// Player knowledge: what the expedition saw of a hazard and when. It is recorded at the moment of
/// observation and never recomputed from world truth.
/// </summary>
public sealed class KnownHazardState
{
    public KnownHazardState(string hazardId, string definitionId, HazardFootprint footprint, int observedDay, HazardKnowledgeSource source)
    {
        HazardId = string.IsNullOrWhiteSpace(hazardId) ? throw new ArgumentException("Hazard id must not be empty.", nameof(hazardId)) : hazardId.Trim();
        DefinitionId = string.IsNullOrWhiteSpace(definitionId) ? throw new ArgumentException("Hazard definition id must not be empty.", nameof(definitionId)) : definitionId.Trim();
        Footprint = footprint ?? throw new ArgumentNullException(nameof(footprint));
        if (observedDay < 1) throw new ArgumentOutOfRangeException(nameof(observedDay));
        ObservedDay = observedDay;
        Source = source;
    }

    public string HazardId { get; }
    public string DefinitionId { get; }
    public HazardFootprint Footprint { get; }
    public int ObservedDay { get; }
    public HazardKnowledgeSource Source { get; }
}

/// <summary>A known hazard together with what it would do to this group.</summary>
public sealed class HazardWarning
{
    public HazardWarning(KnownHazardState known, HazardDefinition definition, HazardEffect effect, bool mitigated)
    {
        Known = known ?? throw new ArgumentNullException(nameof(known));
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        Effect = effect ?? throw new ArgumentNullException(nameof(effect));
        Mitigated = mitigated;
    }

    public KnownHazardState Known { get; }
    public HazardDefinition Definition { get; }
    public HazardEffect Effect { get; }

    /// <summary>A role in the group softens the consequence.</summary>
    public bool Mitigated { get; }
}

/// <summary>What a hazard did when the expedition went anyway.</summary>
public sealed class HazardOutcome
{
    public HazardOutcome(string hazardId, string definitionId, int suppliesLost, string? injuredMemberId, bool halted, int extraMovementCost)
    {
        HazardId = hazardId;
        DefinitionId = definitionId;
        SuppliesLost = suppliesLost;
        InjuredMemberId = injuredMemberId;
        Halted = halted;
        ExtraMovementCost = extraMovementCost;
    }

    public string HazardId { get; }
    public string DefinitionId { get; }
    public int SuppliesLost { get; }
    public string? InjuredMemberId { get; }
    public bool Halted { get; }
    public int ExtraMovementCost { get; }
}

/// <summary>Members who are weakened first by hunger or hazards: helpers before specialists.</summary>
public static class ExpeditionHardship
{
    public static readonly IReadOnlyList<ExpeditionMemberRole> WeakeningOrder = new[]
    {
        ExpeditionMemberRole.Carrier, ExpeditionMemberRole.Guard, ExpeditionMemberRole.Scout,
        ExpeditionMemberRole.Engineer, ExpeditionMemberRole.Scholar, ExpeditionMemberRole.Medic
    };

    /// <summary>Injures the first contributing member in <see cref="WeakeningOrder"/>; returns them, or null.</summary>
    public static ExpeditionMemberState? WeakenFirstMember(ExpeditionState expedition)
    {
        if (expedition == null) throw new ArgumentNullException(nameof(expedition));
        var weakened = WeakeningOrder
            .Select(role => expedition.Members.FirstOrDefault(member => member.Role == role && LocationInteractionService.CanContributeRole(member)))
            .FirstOrDefault(member => member != null);
        weakened?.SetStatus(ExpeditionMemberStatus.Injured);
        return weakened;
    }
}

/// <summary>
/// Rules for hazards (core concept 3.2 and 8). Weather forms from the world seed (world development);
/// the expedition only ever meets consequences of hazards it has noticed beforehand.
/// </summary>
public sealed class HazardService
{
    /// <summary>How far the expedition sees weather fronts. A scout in the group sees further.</summary>
    public const int WeatherSightRange = 4;
    public const int ScoutWeatherSightBonus = 2;

    private readonly HazardDefinitionSet definitions;

    public HazardService(HazardDefinitionSet definitions)
    {
        this.definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
    }

    public HazardDefinitionSet Definitions => definitions;

    /// <summary>
    /// Forms new weather fronts for the current world day and removes fronts that are over. The
    /// choice comes from the world seed and the day, so it is reproducible and calling it twice on
    /// the same day changes nothing.
    /// </summary>
    public IReadOnlyList<HazardState> DevelopWeather(WorldState world)
    {
        if (world == null) throw new ArgumentNullException(nameof(world));
        var day = world.WorldDay;
        world.RemoveHazards(hazard => hazard.Footprint.IsOverOn(day));

        var formed = new List<HazardState>();
        foreach (var definition in definitions.All.Where(item => item.Kind == HazardKind.Weather))
        {
            var id = $"hazard-{definition.Id}-day-{day}";
            if (world.FindHazard(id) != null) continue;
            var running = world.Hazards.Count(hazard => hazard.DefinitionId == definition.Id && !hazard.Footprint.IsOverOn(day));
            if (running >= definition.MaxConcurrent) continue;
            if (Pick(world, definition.Id, day, 0, 100) >= definition.DailyFormationPercent) continue;

            var candidates = world.Map.Tiles
                .Where(tile => definition.Terrains.Contains(tile.Terrain))
                .Select(tile => tile.Coord)
                .OrderBy(coord => coord.Q).ThenBy(coord => coord.R)
                .ToList();
            if (candidates.Count == 0) continue;

            var origin = candidates[Pick(world, definition.Id, day, 1, candidates.Count)];
            var drift = (HexDirection)Pick(world, definition.Id, day, 2, 6);
            var duration = definition.MinActiveDays + Pick(world, definition.Id, day, 3, definition.MaxActiveDays - definition.MinActiveDays + 1);
            var activeFrom = day + definition.WarningDays;
            var hazard = new HazardState(id, definition.Id, new HazardFootprint(
                origin, day, definition.Radius, drift, definition.DriftIntervalDays, activeFrom, activeFrom + duration - 1));
            world.AddHazard(hazard);
            formed.Add(hazard);
        }

        return formed;
    }

    /// <summary>
    /// Lays path hazards when a world is created. Base, location anchors and the tiles next to the
    /// base stay free so the start and the authored places are always reachable.
    /// </summary>
    public IReadOnlyList<HazardState> PlacePathHazards(WorldState world, HexCoord baseLocation)
    {
        if (world == null) throw new ArgumentNullException(nameof(world));
        var blocked = new HashSet<HexCoord>(world.Locations.SelectMany(location => location.Anchor.Coords)) { baseLocation };
        foreach (var neighbor in baseLocation.Neighbors()) blocked.Add(neighbor);

        var placed = new List<HazardState>();
        foreach (var definition in definitions.All.Where(item => item.Kind == HazardKind.Path && item.TilesPerHazard > 0))
        {
            var candidates = world.Map.Tiles
                .Where(tile => definition.Terrains.Contains(tile.Terrain) && !blocked.Contains(tile.Coord))
                .Select(tile => tile.Coord)
                .OrderBy(coord => coord.Q).ThenBy(coord => coord.R)
                .ToList();
            var count = candidates.Count / definition.TilesPerHazard;
            for (var i = 0; i < count && candidates.Count > 0; i++)
            {
                var index = Pick(world, definition.Id, 0, 10 + i, candidates.Count);
                var coord = candidates[index];
                candidates.RemoveAt(index);
                blocked.Add(coord);
                var hazard = new HazardState($"hazard-{definition.Id}-{coord.Q}-{coord.R}", definition.Id, new HazardFootprint(coord, world.WorldDay, 0));
                world.AddHazard(hazard);
                placed.Add(hazard);
            }
        }

        return placed;
    }

    /// <summary>
    /// The expedition looks around from its position: weather fronts within sight (further with a
    /// scout) and path hazards on its own and the neighbouring tiles. Known hazards that are over are
    /// forgotten. Returns the hazards learned now for the first time.
    /// </summary>
    public IReadOnlyList<KnownHazardState> Observe(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var day = game.World.WorldDay;
        var position = game.Expedition.Position;
        game.Knowledge.ForgetHazards(known => known.Footprint.IsOverOn(day));

        var weatherRange = WeatherSightRange
            + (LocationInteractionService.HasContributingRole(game.Expedition, ExpeditionMemberRole.Scout) ? ScoutWeatherSightBonus : 0);
        var learned = new List<KnownHazardState>();
        foreach (var hazard in game.World.Hazards.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var definition = definitions.Find(hazard.DefinitionId);
            if (definition == null || game.Knowledge.FindHazard(hazard.Id) != null) continue;
            var seen = definition.Kind == HazardKind.Weather
                ? hazard.Footprint.WithinRangeOn(position, weatherRange, day)
                : hazard.Footprint.ExistsOn(day) && hazard.Footprint.Origin.DistanceTo(position) <= 1;
            if (!seen) continue;
            var known = new KnownHazardState(hazard.Id, hazard.DefinitionId, hazard.Footprint, day, HazardKnowledgeSource.Sighted);
            game.Knowledge.LearnHazard(known);
            learned.Add(known);
        }

        return learned;
    }

    /// <summary>Known hazards that would affect the expedition on <paramref name="coord"/> today, from knowledge alone.</summary>
    public IReadOnlyList<HazardWarning> WarningsFor(GameState game, HexCoord coord)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (coord == game.Base.Location) return Array.Empty<HazardWarning>();
        var day = game.World.WorldDay;
        var warnings = new List<HazardWarning>();
        foreach (var known in game.Knowledge.KnownHazards.OrderBy(item => item.HazardId, StringComparer.Ordinal))
        {
            var definition = definitions.Find(known.DefinitionId);
            if (definition == null || !known.Footprint.AffectsOn(coord, day)) continue;
            var effect = definition.EffectFor(game.Expedition);
            if (effect.IsNone) continue;
            warnings.Add(new HazardWarning(known, definition, effect, !ReferenceEquals(effect, definition.Effect)));
        }

        return warnings;
    }

    /// <summary>
    /// Applies what the hazards do on entering a tile. Only hazards that are both real and known
    /// count: the world never strikes without a warning (core concept 3.2).
    /// </summary>
    public IReadOnlyList<HazardOutcome> ApplyEntry(GameState game, IReadOnlyList<HazardWarning> warnings)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var outcomes = new List<HazardOutcome>();
        foreach (var warning in warnings ?? Array.Empty<HazardWarning>())
        {
            var real = game.World.FindHazard(warning.Known.HazardId);
            if (real == null || !real.Footprint.AffectsOn(game.Expedition.Position, game.World.WorldDay)) continue;
            var effect = warning.Effect;
            var suppliesBefore = game.Expedition.Supplies;
            if (effect.SupplyLoss > 0) game.Expedition.ConsumeSupplies(effect.SupplyLoss);
            var injured = effect.InjuresMember ? ExpeditionHardship.WeakenFirstMember(game.Expedition) : null;
            if (effect.HaltsTravel && game.Expedition.MovementPoints > 0) game.Expedition.SpendMovementPoints(game.Expedition.MovementPoints);
            outcomes.Add(new HazardOutcome(real.Id, real.DefinitionId, suppliesBefore - game.Expedition.Supplies, injured?.Id, effect.HaltsTravel, effect.ExtraMovementCost));
        }

        return outcomes;
    }

    /// <summary>The known weather that holds the expedition where it stands today, if any.</summary>
    public HazardWarning? HoldingWeather(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        return WarningsFor(game, game.Expedition.Position)
            .FirstOrDefault(warning => warning.Effect.HaltsTravel && game.World.FindHazard(warning.Known.HazardId)?.Footprint.AffectsOn(game.Expedition.Position, game.World.WorldDay) == true);
    }

    /// <summary>Reproducible choice in [0, exclusiveMaximum) from the world seed, a hazard type, a day and a slot.</summary>
    private static int Pick(WorldState world, string definitionId, int day, int slot, int exclusiveMaximum)
    {
        if (exclusiveMaximum <= 1) return 0;
        unchecked
        {
            uint hash = 2166136261;
            void Mix(uint value)
            {
                for (var i = 0; i < 4; i++)
                {
                    hash ^= (value >> (8 * i)) & 0xFF;
                    hash *= 16777619;
                }
            }

            Mix(world.Random.Seed);
            foreach (var character in definitionId) Mix(character);
            Mix((uint)day);
            Mix((uint)slot);
            hash ^= hash >> 15;
            hash *= 0x2C1B3C6D;
            hash ^= hash >> 12;
            return (int)(hash % (uint)exclusiveMaximum);
        }
    }
}
}
