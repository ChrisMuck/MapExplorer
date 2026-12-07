#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.App
{

/// <summary>
/// Texts about scouts that name the scouts involved. Names are never part of a text: each text has
/// a <c>{names}</c> placeholder and a form for one and for several scouts (text ids ending in
/// <c>.one</c> and <c>.many</c>), so any scout from the roster fits.
/// </summary>
public sealed class ScoutTextResolver
{
    public const string MissingMarker = "scout.missing.marker";
    public const string MissingVanished = "scout.missing.vanished";
    public const string MissingReturnedAlone = "scout.missing.returned-alone";
    public const string MissingFoundAlive = "scout.missing.found-alive";
    public const string MissingFoundDead = "scout.missing.found-dead";
    public const string MissingPinpointed = "scout.missing.pinpointed";
    public const string NamesAnd = "scout.names.and";
    public const string MissingVanishedTerritory = "scout.missing.vanished-territory";
    public const string MissingTracedToFaction = "scout.missing.traced-to-faction";
    public const string HeldRevealed = "scout.held.revealed";
    public const string HeldRefused = "scout.held.refused";
    public const string HeldReleased = "scout.held.released";
    public const string DangerOpening = "scout.danger.opening";
    public const string DangerUnknown = "scout.danger.unknown";
    public const string DangerForeignTerritory = "scout.danger.foreign-territory";
    public const string DangerFactionTerritory = "scout.danger.faction-territory";
    public const string DangerLate = "scout.danger.late";
    public const string DangerInjured = "scout.danger.injured";
    public const string DangerThrough = "scout.danger.through";
    public const string RiskExperience = "scout.risk.experience";
    public const string RiskStars = "scout.risk.stars";

    /// <summary>Every text id this resolver asks for; the game data must provide all of them.</summary>
    public static IReadOnlyList<string> AllTextIds { get; } = new[]
        {
            MissingMarker, MissingVanished, MissingReturnedAlone, MissingFoundAlive, MissingFoundDead, MissingPinpointed,
            DangerLate, DangerInjured, DangerThrough, RiskStars,
            MissingVanishedTerritory, MissingTracedToFaction, HeldRevealed, HeldRefused, HeldReleased
        }
        .SelectMany(id => new[] { id + ".one", id + ".many" })
        .Concat(new[] { NamesAnd, DangerOpening, DangerUnknown, DangerForeignTerritory, DangerFactionTerritory, RiskExperience })
        .ToList();

    private static readonly Dictionary<string, string> BuiltInTexts = new(StringComparer.Ordinal)
    {
        [MissingMarker + ".one"] = "{names} verschollen",
        [MissingMarker + ".many"] = "{names} verschollen",
        [MissingVanished + ".one"] = "Von {names} fehlt seitdem jede Spur. Verletzt hält {names} dort nicht lange durch.",
        [MissingVanished + ".many"] = "Von {names} fehlt seitdem jede Spur. Verletzt halten {names} dort nicht lange durch.",
        [MissingReturnedAlone + ".one"] = "{names} hat es verletzt allein zurückgeschafft.",
        [MissingReturnedAlone + ".many"] = "{names} haben es verletzt allein zurückgeschafft.",
        [MissingFoundAlive + ".one"] = "{names} liegt verletzt hier und kommt mit der Expedition.",
        [MissingFoundAlive + ".many"] = "{names} liegen verletzt hier und kommen mit der Expedition.",
        [MissingFoundDead + ".one"] = "Für {names} kommt jede Hilfe zu spät. Die Expedition findet nur noch die Überreste.",
        [MissingFoundDead + ".many"] = "Für {names} kommt jede Hilfe zu spät. Die Expedition findet nur noch ihre Überreste.",
        [MissingPinpointed + ".one"] = "Im {direction} fanden die Kundschafter die Stelle, an der {names} liegt. Sie ist auf der Karte eingetragen.",
        [MissingPinpointed + ".many"] = "Im {direction} fanden die Kundschafter die Stelle, an der {names} liegen. Sie ist auf der Karte eingetragen.",
        [NamesAnd] = "und",
        ["scout.missing.vanished-territory.one"] = "Von {names} fehlt seitdem jede Spur.",
        ["scout.missing.vanished-territory.many"] = "Von {names} fehlt seitdem jede Spur.",
        ["scout.missing.traced-to-faction.one"] = "Im {direction} führen die Spuren von {names} ins Gebiet von {faction}.",
        ["scout.missing.traced-to-faction.many"] = "Im {direction} führen die Spuren von {names} ins Gebiet von {faction}.",
        ["scout.held.revealed.one"] = "Bei {faction} ist {names}: festgehalten, aber unversehrt.",
        ["scout.held.revealed.many"] = "Bei {faction} sind {names}: festgehalten, aber unversehrt.",
        ["scout.held.refused.one"] = "{faction} lassen {names} erst gehen, wenn die Expedition bei ihnen geduldet ist.",
        ["scout.held.refused.many"] = "{faction} lassen {names} erst gehen, wenn die Expedition bei ihnen geduldet ist.",
        ["scout.held.released.one"] = "{names} darf gehen und schließt sich der Expedition wieder an.",
        ["scout.held.released.many"] = "{names} dürfen gehen und schließen sich der Expedition wieder an.",
        ["scout.danger.opening"] = "Auf dem Weg nach {direction} drohte Gefahr: {danger}.",
        ["scout.danger.unknown"] = "eine Gefahr",
        ["scout.danger.foreign-territory"] = "fremdes Gebiet",
        ["scout.danger.faction-territory"] = "das Gebiet von {faction}",
        ["scout.danger.late.one"] = "{names} musste warten und kam später zurück.",
        ["scout.danger.late.many"] = "{names} mussten warten und kamen später zurück.",
        ["scout.danger.injured.one"] = "{names} hat sich dabei verletzt.",
        ["scout.danger.injured.many"] = "{names} haben sich dabei verletzt.",
        ["scout.danger.through.one"] = "{names} kam gut hindurch.",
        ["scout.danger.through.many"] = "{names} kamen gut hindurch.",
        ["scout.risk.experience"] = "{name} ist {experience} ({stars}).",
        ["scout.risk.stars.one"] = "{count} Stern",
        ["scout.risk.stars.many"] = "{count} Sterne"
    };

    /// <summary>Used when no game data is loaded, for example in tests of single systems.</summary>
    public static ScoutTextResolver BuiltIn { get; } = new(id => BuiltInTexts.TryGetValue(id, out var text) ? text : id);

    private readonly Func<string, string> text;

    public ScoutTextResolver(Func<string, string> text)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
    }

    /// <summary>The text <paramref name="textId"/> in the form for these scouts, with their names filled in.</summary>
    public string Format(string textId, IReadOnlyList<string> names, string? direction = null, string? faction = null)
    {
        if (names == null || names.Count == 0) throw new ArgumentException("At least one name is required.", nameof(names));
        var result = Text(textId + (names.Count > 1 ? ".many" : ".one"), ("names", JoinNames(names)));
        if (direction != null) result = result.Replace("{direction}", direction, StringComparison.Ordinal);
        return faction == null ? result : result.Replace("{faction}", faction, StringComparison.Ordinal);
    }

    /// <summary>The text <paramref name="textId"/> with each <c>{key}</c> replaced by its value.</summary>
    public string Text(string textId, params (string Key, string Value)[] values)
    {
        var result = text(textId);
        foreach (var (key, value) in values) result = result.Replace("{" + key + "}", value, StringComparison.Ordinal);
        return result;
    }

    /// <summary>"Tovin ist unerfahren (0 Sterne)."</summary>
    public string Experience(string name, string experienceWord, int stars) => Text(RiskExperience,
        ("name", name), ("experience", experienceWord),
        ("stars", Text(RiskStars + (stars == 1 ? ".one" : ".many"), ("count", stars.ToString()))));

    /// <summary>"Mara", "Mara und Tovin", "Mara, Tovin und Sela".</summary>
    public string JoinNames(IReadOnlyList<string> names)
    {
        if (names.Count == 1) return names[0];
        return string.Join(", ", names.Take(names.Count - 1)) + " " + text(NamesAnd) + " " + names[names.Count - 1];
    }
}
}
