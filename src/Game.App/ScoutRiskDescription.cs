#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

/// <summary>
/// What the player can tell before sending scouts (core concept 3.2 and 6.3): their experience, what
/// the behaviour means, and the dangers on the route the expedition knows of. Words, no percentages.
/// </summary>
public static class ScoutRiskDescription
{
    public static IReadOnlyList<string> Describe(
        GameState game,
        IReadOnlyList<string> scoutMemberIds,
        ScoutDirection direction,
        int durationDays,
        ScoutMissionBehavior behavior,
        HazardDefinitionSet? hazards = null,
        HazardTextResolver? hazardTexts = null,
        ScoutTextResolver? scoutTexts = null)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        scoutTexts ??= ScoutTextResolver.BuiltIn;
        var fromBase = game.Expedition.Status != ExpeditionStatus.Active;
        var lines = new List<string>();
        var stars = new List<int>();
        foreach (var id in scoutMemberIds ?? Array.Empty<string>())
        {
            var (name, starCount) = fromBase
                ? game.Roster.FindMember(id) is { } rosterMember ? (rosterMember.Name, rosterMember.Stars) : (id, 0)
                : game.Expedition.FindMember(id) is { } member ? (member.Name, member.StarLevel) : (id, 0);
            stars.Add(starCount);
            lines.Add(scoutTexts.Experience(name, ExperienceWord(starCount), starCount));
        }

        lines.Add(behavior switch
        {
            ScoutMissionBehavior.Cautious => "Vorsichtig: weicht Gefahren aus und wartet lieber ab. Kommt dann später, aber heil zurück.",
            ScoutMissionBehavior.Bold => "Riskant: geht durch, was im Weg liegt, und sieht dafür mehr.",
            _ => "Normal: geht seinen Weg und umgeht, was sich umgehen lässt."
        });

        var origin = fromBase ? game.Base.Location : game.Expedition.Position;
        var offset = direction.ToScoutOffset();
        var known = new List<string>();
        for (var step = 1; step <= durationDays; step++)
        {
            var tile = new HexCoord(origin.Q + offset.Q * step, origin.R + offset.R * step);
            var day = game.World.WorldDay + step;
            foreach (var hazard in game.Knowledge.KnownHazards.Where(item => item.Footprint.AffectsOn(tile, day)))
            {
                var definition = hazards?.Find(hazard.DefinitionId);
                var name = definition == null ? hazard.DefinitionId : hazardTexts?.Name(definition) ?? definition.Id;
                if (!known.Contains(name)) known.Add(name);
            }
        }

        if (known.Count > 0)
        {
            lines.Add($"Auf dem Weg liegt nach eurem Wissen: {string.Join(", ", known)}.");
            if (behavior != ScoutMissionBehavior.Cautious && stars.DefaultIfEmpty(0).Max() <= 1)
            {
                lines.Add("Für unerfahrene Kundschafter wird es dort gefährlich.");
            }
        }

        return lines;
    }

    public static string ExperienceWord(int stars) => stars switch
    {
        0 => "unerfahren",
        1 => "wenig erfahren",
        2 or 3 => "erfahren",
        4 => "sehr erfahren",
        _ => "mit allen Wassern gewaschen"
    };
}
}
