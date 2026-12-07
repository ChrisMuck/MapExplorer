#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

public sealed class HeldScoutResult
{
    private HeldScoutResult(bool success, IReadOnlyList<string> texts, string? error)
    {
        Success = success;
        Texts = texts;
        Error = error;
    }

    public bool Success { get; }

    /// <summary>What happened, in words, one line per group of scouts.</summary>
    public IReadOnlyList<string> Texts { get; }

    public string? Error { get; }

    public static HeldScoutResult Released(IReadOnlyList<string> texts) => new(true, texts, null);

    public static HeldScoutResult Rejected(string error) => new(false, Array.Empty<string>(), error);
}

/// <summary>
/// Scouts who vanished in foreign territory are held by its people (core concept 6.3). Talking to
/// them reveals it; from reputation "geduldet" on the expedition can take its scouts back.
/// </summary>
public sealed class HeldScoutService
{
    private readonly ScoutTextResolver texts;

    public HeldScoutService(ScoutTextResolver? texts = null)
    {
        this.texts = texts ?? ScoutTextResolver.BuiltIn;
    }

    /// <summary>When the expedition talks to a faction that holds its scouts, it learns so; the marker names the faction.</summary>
    public IReadOnlyList<string> Reveal(GameState game, FactionState faction)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (faction == null) throw new ArgumentNullException(nameof(faction));
        var lines = new List<string>();
        foreach (var held in HeldBy(game, faction.Id))
        {
            var names = held.Members.Select(member => member.Name).ToList();
            var known = game.Knowledge.FindMissingScout(held.Id);
            game.Knowledge.LearnMissingScout(new KnownMissingScoutState(held.Id, names, known?.AreaCenter ?? held.Coord,
                known?.AreaRadius ?? ScoutMissingRules.MarkerRadius, game.World.WorldDay, faction.Id));
            lines.Add(texts.Format(ScoutTextResolver.HeldRevealed, names, faction: faction.Name));
        }

        return lines;
    }

    /// <summary>Asks the faction in the open conversation to let the expedition's scouts go.</summary>
    public HeldScoutResult Reclaim(GameState game, string factionId)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var faction = game.FindFaction(factionId);
        if (faction == null) return HeldScoutResult.Rejected("Unknown faction.");
        if (game.Expedition.Status != ExpeditionStatus.Active) return HeldScoutResult.Rejected("Expedition is not active.");
        if (game.ActiveFactionInteraction?.FactionId != faction.Id) return HeldScoutResult.Rejected("The expedition is not talking to this faction.");
        var held = HeldBy(game, faction.Id).ToList();
        if (held.Count == 0) return HeldScoutResult.Rejected("This faction holds none of the expedition's scouts.");

        if (game.ReputationOf(faction) < MissingScoutState.ReleasedFrom)
        {
            var allNames = held.SelectMany(item => item.Members).Select(member => member.Name).ToList();
            return HeldScoutResult.Rejected(texts.Format(ScoutTextResolver.HeldRefused, allNames, faction: faction.Name));
        }

        var lines = new List<string>();
        foreach (var group in held)
        {
            foreach (var member in group.Members)
            {
                var rosterMember = game.Roster.FindMember(member.Id);
                var expeditionMember = game.Expedition.FindMember(member.Id);
                if (expeditionMember == null)
                {
                    expeditionMember = new ExpeditionMemberState(member.Id, member.Name, member.Role, ExpeditionMemberStatus.Available,
                        rosterMember?.Stars ?? member.Stars, rosterMember?.Experience ?? member.Experience);
                    game.Expedition.AddMember(expeditionMember);
                    rosterMember?.SetStatus(ExpeditionMemberStatus.Assigned);
                }

                expeditionMember.SetStatus(ExpeditionMemberStatus.Available);
                expeditionMember.GainExperience(MemberExperience.DangerPoints);
            }

            ScoutMissionResolutionService.Resolve(game, group);
            game.ScoutMissions.FirstOrDefault(mission => mission.Id == group.MissionId)?.SetStatus(ScoutMissionStatus.Returned);
            var text = texts.Format(ScoutTextResolver.HeldReleased, group.Members.Select(member => member.Name).ToList());
            game.Base.AddArchiveEntry($"Welttag {game.World.WorldDay}: {text}");
            lines.Add(text);
        }

        return HeldScoutResult.Released(lines);
    }

    private static IEnumerable<MissingScoutState> HeldBy(GameState game, string factionId) =>
        game.World.MissingScouts.Where(item => string.Equals(item.HeldByFactionId, factionId, StringComparison.Ordinal)).ToList();
}
}
