#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.App
{

/// <summary>Loads and checks GameData/World/hazard-definitions.json (core concept 3.2 and 8).</summary>
public static class HazardDataLoader
{
    public const string DocumentType = "hazard-definitions";

    public static HazardDefinitionSet LoadFromJson(IEnumerable<string> documents, Func<string, bool>? textExists = null)
    {
        var definitions = new List<HazardDefinition>();
        foreach (var json in documents ?? throw new ArgumentNullException(nameof(documents)))
        {
            var document = JObject.Parse(json);
            if ((string?)document["documentType"] != DocumentType || (int?)document["schemaVersion"] != 1)
                throw new LocationDataException($"Hazard documents require documentType '{DocumentType}' and schemaVersion 1.");
            foreach (var item in (document["items"] as JArray ?? new JArray()).OfType<JObject>())
            {
                definitions.Add(Parse(item));
            }
        }

        HazardDefinitionSet set;
        try { set = new HazardDefinitionSet(definitions); }
        catch (ArgumentException ex) { throw new LocationDataException(ex.Message); }
        Validate(set, textExists);
        return set;
    }

    /// <summary>
    /// Content rules that keep hazards fair: weather always warns at least a day ahead, and a front
    /// plus one day of drift always lies within sight of anyone it could reach the next day.
    /// </summary>
    public static void Validate(HazardDefinitionSet set, Func<string, bool>? textExists = null)
    {
        foreach (var definition in set.All)
        {
            string Fail(string message) => throw new LocationDataException($"Hazard '{definition.Id}': {message}");
            if (definition.Terrains.Count == 0) Fail("needs at least one terrain.");
            if (definition.Effect.IsNone) Fail("needs an effect.");
            if (textExists != null)
            {
                foreach (var textId in new[] { definition.NameTextId, definition.NoticeTextId, definition.MitigationTextId }.Where(id => id != null))
                {
                    if (!textExists(textId!)) Fail($"text '{textId}' does not exist.");
                }
            }

            if (definition.MitigatingRole.HasValue && definition.MitigationTextId == null) Fail("a mitigating role needs a mitigation text.");

            if (definition.Kind == HazardKind.Weather)
            {
                if (definition.Radius < 0 || definition.Radius > HazardService.WeatherSightRange - 2)
                    Fail($"weather radius must be between 0 and {HazardService.WeatherSightRange - 2} so a front is always seen a day before it can reach the expedition.");
                if (definition.WarningDays < 1) Fail("weather must warn at least one day ahead (warningDays >= 1).");
                if (definition.MinActiveDays < 1 || definition.MaxActiveDays < definition.MinActiveDays) Fail("weather needs 1 <= minActiveDays <= maxActiveDays.");
                if (definition.DriftIntervalDays < 1) Fail("weather needs driftIntervalDays >= 1.");
                if (definition.DailyFormationPercent < 0 || definition.DailyFormationPercent > 100) Fail("dailyFormationPercent must be between 0 and 100.");
                if (definition.MaxConcurrent < 1) Fail("weather needs maxConcurrent >= 1.");
                if (definition.TilesPerHazard != 0) Fail("tilesPerHazard is only for path hazards.");
            }
            else
            {
                if (definition.Effect.HaltsTravel || definition.MitigatedEffect?.HaltsTravel == true) Fail("a path hazard must not halt travel.");
                if (definition.TilesPerHazard < 0) Fail("tilesPerHazard must not be negative.");
                if (definition.Radius != 0 || definition.WarningDays != 0 || definition.DriftIntervalDays != 0 || definition.DailyFormationPercent != 0 || definition.MaxConcurrent != 0)
                    Fail("weather fields are not allowed on path hazards.");
            }
        }
    }

    private static HazardDefinition Parse(JObject item)
    {
        var id = Required(item, "id", "?");
        if (!Enum.TryParse<HazardKind>(Required(item, "kind", id), ignoreCase: true, out var kind))
            throw new LocationDataException($"Hazard '{id}' has an unknown kind.");
        var terrains = new List<TerrainType>();
        foreach (var value in (item["terrains"] as JArray ?? new JArray()).Values<string>())
        {
            if (!Enum.TryParse<TerrainType>(value, ignoreCase: true, out var terrain))
                throw new LocationDataException($"Hazard '{id}' names unknown terrain '{value}'.");
            terrains.Add(terrain);
        }

        ExpeditionMemberRole? role = null;
        HazardEffect? mitigatedEffect = null;
        string? mitigationTextId = null;
        if (item["mitigation"] is JObject mitigation)
        {
            if (!Enum.TryParse<ExpeditionMemberRole>(Required(mitigation, "role", id), ignoreCase: true, out var parsedRole))
                throw new LocationDataException($"Hazard '{id}' names an unknown mitigating role.");
            role = parsedRole;
            mitigatedEffect = ParseEffect(mitigation["effect"] as JObject);
            mitigationTextId = (string?)mitigation["textId"];
        }

        return new HazardDefinition(
            id,
            kind,
            Required(item, "nameTextId", id),
            Required(item, "noticeTextId", id),
            ParseEffect(item["effect"] as JObject),
            terrains,
            role,
            mitigatedEffect,
            (int?)item["radius"] ?? 0,
            (int?)item["warningDays"] ?? 0,
            (int?)item["minActiveDays"] ?? 0,
            (int?)item["maxActiveDays"] ?? 0,
            (int?)item["driftIntervalDays"] ?? 0,
            (int?)item["dailyFormationPercent"] ?? 0,
            (int?)item["maxConcurrent"] ?? 0,
            (int?)item["tilesPerHazard"] ?? 0,
            mitigationTextId);
    }

    private static HazardEffect ParseEffect(JObject? effect)
    {
        if (effect == null) return HazardEffect.None;
        return new HazardEffect(
            (int?)effect["supplyLoss"] ?? 0,
            (bool?)effect["injuresMember"] ?? false,
            (bool?)effect["haltsTravel"] ?? false,
            (int?)effect["extraMovementCost"] ?? 0);
    }

    private static string Required(JObject item, string field, string id) => string.IsNullOrWhiteSpace((string?)item[field])
        ? throw new LocationDataException($"Hazard '{id}' field '{field}' is required.")
        : ((string)item[field]!).Trim();
}

/// <summary>German player texts for hazards: what is noticed, and what a step would cost.</summary>
public sealed class HazardTextResolver
{
    private readonly Func<string, string> text;

    public HazardTextResolver(Func<string, string> text)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
    }

    public string Name(HazardDefinition definition) => text(definition.NameTextId);

    /// <summary>The notice text, with where the hazard is seen from the observer and where it drifts.</summary>
    public string Notice(HazardDefinition definition, KnownHazardState known, HexCoord observer, int day)
    {
        var center = known.Footprint.CenterOn(day);
        var where = center == observer
            ? text("hazard.where.overhead")
            : text("hazard.where.bearing").Replace("{bearing}", CompassName(Bearing(observer, center)), StringComparison.Ordinal);
        var drift = known.Footprint.DriftDirection.HasValue ? CompassName(known.Footprint.DriftDirection.Value) : string.Empty;
        return text(definition.NoticeTextId)
            .Replace("{where}", where, StringComparison.Ordinal)
            .Replace("{direction}", drift, StringComparison.Ordinal);
    }

    /// <summary>"Geröllpass: −2 Vorräte" or "Geröllpass: +1 Bewegungspunkt (Ein Ingenieur sichert den Steig.)".</summary>
    public string Warning(HazardWarning warning, HexCoord coord, int day)
    {
        var parts = new List<string>();
        var effect = warning.Effect;
        if (effect.SupplyLoss > 0) parts.Add(text("hazard.effect.supply-loss").Replace("{amount}", effect.SupplyLoss.ToString(), StringComparison.Ordinal));
        if (effect.InjuresMember) parts.Add(text("hazard.effect.injures"));
        if (effect.ExtraMovementCost > 0) parts.Add(text("hazard.effect.extra-movement").Replace("{amount}", effect.ExtraMovementCost.ToString(), StringComparison.Ordinal));
        if (effect.HaltsTravel) parts.Add(text("hazard.effect.halts").Replace("{days}", HeldDays(warning.Known.Footprint, coord, day).ToString(), StringComparison.Ordinal));
        var line = $"{Name(warning.Definition)}: {string.Join(", ", parts)}";
        if (warning.Mitigated && warning.Definition.MitigationTextId != null) line += $" ({text(warning.Definition.MitigationTextId)})";
        return line;
    }

    public string HeldByWeather(HazardDefinition definition) => text("hazard.held").Replace("{name}", Name(definition), StringComparison.Ordinal);

    /// <summary>Days from <paramref name="day"/> on during which the known front still covers the tile.</summary>
    public static int HeldDays(HazardFootprint footprint, HexCoord coord, int day)
    {
        var days = 0;
        for (var current = day; footprint.AffectsOn(coord, current); current++) days++;
        return days;
    }

    public static HexDirection Bearing(HexCoord from, HexCoord to)
    {
        var dq = to.Q - from.Q;
        var dr = to.R - from.R;
        var x = dq + dr / 2.0;
        var y = -dr * Math.Sqrt(3) / 2.0;
        var degrees = Math.Atan2(y, x) * 180.0 / Math.PI;
        if (degrees < 0) degrees += 360.0;
        return (HexDirection)((int)Math.Round(degrees / 60.0) % 6);
    }

    private string CompassName(HexDirection direction) => text("hazard.compass." + direction.ToString().ToLowerInvariant());
}
}
