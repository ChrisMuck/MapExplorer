#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

/// <summary>
/// Leads and open questions of the mysteries (core concept 4.2). A lead becomes an archive note and a
/// vague area on the map; once the expedition stands on or next to the place it points to, the lead
/// is followed and the place is known. A question is answered as soon as the expedition knows one of
/// the evidence ids its mystery names.
/// </summary>
public sealed class MysteryService
{
    public const string LeadLearned = "mystery.lead.learned";
    public const string LeadFollowed = "mystery.lead.followed";
    public const string QuestionRaised = "mystery.question.raised";
    public const string ArchiveSource = "mystery.archive.source";

    private static readonly Dictionary<string, string> BuiltInTexts = new(StringComparer.Ordinal)
    {
        [LeadLearned] = "Eine Spur: {lead}",
        [LeadFollowed] = "Der Spur gefolgt: {location} liegt vor der Expedition.",
        [QuestionRaised] = "Eine offene Frage: {question}",
        [ArchiveSource] = "Spur"
    };

    public static IReadOnlyCollection<string> AllTextIds => BuiltInTexts.Keys;

    private readonly Func<string, string> text;

    public MysteryService(MysteryDefinitionSet definitions, Func<string, string>? text = null)
    {
        Definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
        this.text = text ?? (id => id);
    }

    public MysteryDefinitionSet Definitions { get; }

    /// <summary>
    /// Gives the expedition a lead: an archive note and a map area around the place it points to.
    /// The place lies inside the area, not necessarily in its middle; the world seed decides the offset.
    /// Nothing happens when the lead is already known or its place does not exist in this world.
    /// </summary>
    public IReadOnlyList<string> AddLead(GameState game, string leadId)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var found = Definitions.FindLead(leadId);
        if (found == null) throw new InvalidOperationException($"Lead '{leadId}' is not defined.");
        if (game.Knowledge.FindLead(found.Value.Lead.Id) != null) return Array.Empty<string>();
        var (mystery, lead) = found.Value;
        var target = FindLocation(game, lead.TargetLocationId);
        if (target == null) return Array.Empty<string>();

        var center = AreaCenter(game, lead, target);
        game.Knowledge.LearnLead(new KnownLeadState(lead.Id, mystery.Id, center, lead.Radius, game.World.WorldDay));
        var leadText = Text(lead.TextId);
        game.Base.AddArchiveEntry(new ArchiveEntryState(leadText, ArchiveEntryKind.Notiz, Text(ArchiveSource), game.World.WorldDay, ArchiveReliability.Mittel));
        var texts = new List<string> { Text(LeadLearned, ("lead", leadText)) };
        texts.AddRange(FollowLeads(game));
        return texts;
    }

    /// <summary>Raises an open question once; returns its words, or nothing when it was already raised.</summary>
    public IReadOnlyList<string> RaiseQuestion(GameState game, string questionId)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var found = Definitions.FindQuestion(questionId);
        if (found == null) throw new InvalidOperationException($"Question '{questionId}' is not defined.");
        var (mystery, question) = found.Value;
        if (!game.Knowledge.RaiseQuestion(new OpenQuestionState(question.Id, mystery.Id, game.World.WorldDay))) return Array.Empty<string>();
        return new[] { Text(QuestionRaised, ("question", Text(question.TextId))) };
    }

    /// <summary>A question counts as answered once the expedition knows one of its evidence ids, and the evidence is not contradicted.</summary>
    public bool IsAnswered(GameState game, string questionId)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var question = Definitions.FindQuestion(questionId)?.Question;
        if (question == null) return false;
        return game.Knowledge.Evidence.Any(item => item.KnowledgeState != EvidenceKnowledgeState.Contradicted &&
            question.AnsweredByKnowledgeAny.Contains(item.DefinitionId, StringComparer.Ordinal));
    }

    /// <summary>
    /// Follows every known lead whose place the expedition now stands on or next to: the place is
    /// discovered and its condition observed. Returns what the player reads.
    /// </summary>
    public IReadOnlyList<string> FollowLeads(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var texts = new List<string>();
        var position = game.Expedition.Position;
        foreach (var known in game.Knowledge.KnownLeads.Where(lead => !lead.Followed).ToList())
        {
            var lead = Definitions.FindLead(known.Id)?.Lead;
            if (lead == null) continue;
            var target = FindLocation(game, lead.TargetLocationId);
            if (target == null || !target.Anchor.Coords.Any(coord => coord.DistanceTo(position) <= 1)) continue;

            var day = game.World.WorldDay;
            game.Knowledge.LearnLead(known.Follow(day));
            target.Discover(day);
            game.Knowledge.ObserveLocationCondition(target, day);
            var followed = Text(LeadFollowed, ("location", target.Name));
            game.Base.AddArchiveEntry(new ArchiveEntryState(followed, ArchiveEntryKind.Notiz, Text(ArchiveSource), day, ArchiveReliability.Hoch));
            texts.Add(followed);
        }

        return texts;
    }

    /// <summary>The words of a known lead, for the archive and the map marker.</summary>
    public string DescribeLead(KnownLeadState lead)
    {
        if (lead == null) throw new ArgumentNullException(nameof(lead));
        var definition = Definitions.FindLead(lead.Id)?.Lead;
        return definition == null ? lead.Id : Text(definition.TextId);
    }

    /// <summary>The words of a raised question.</summary>
    public string DescribeQuestion(OpenQuestionState question)
    {
        if (question == null) throw new ArgumentNullException(nameof(question));
        var definition = Definitions.FindQuestion(question.Id)?.Question;
        return definition == null ? question.Id : Text(definition.TextId);
    }

    /// <summary>The title of a mystery, such as „Brenns Scheibe“.</summary>
    public string DescribeMystery(string mysteryId)
    {
        var mystery = Definitions.Find(mysteryId);
        return mystery == null ? mysteryId : Text(mystery.TitleTextId);
    }

    /// <summary>
    /// The middle of the lead's map area: a hex no farther than radius − 1 from the place, so the place
    /// lies inside the area. The world seed and the lead id decide which one.
    /// </summary>
    private static HexCoord AreaCenter(GameState game, MysteryLeadDefinition lead, SpecialLocationState target)
    {
        var anchor = target.Anchor.Coords.Count > 0 ? target.Anchor.Coords[0] : target.Coord;
        var reach = lead.Radius - 1;
        var candidates = new List<HexCoord>();
        for (var dq = -reach; dq <= reach; dq++)
        {
            for (var dr = -reach; dr <= reach; dr++)
            {
                var coord = new HexCoord(anchor.Q + dq, anchor.R + dr);
                if (coord.DistanceTo(anchor) <= reach && game.World.Map.TryGetTile(coord, out _)) candidates.Add(coord);
            }
        }

        if (candidates.Count == 0) return anchor;
        return candidates[SeededChance.Pick(game.World.Random.Seed, candidates.Count, "lead-area", lead.Id)];
    }

    private static SpecialLocationState? FindLocation(GameState game, string locationId) =>
        game.World.Locations.FirstOrDefault(location => string.Equals(location.Id, locationId, StringComparison.Ordinal));

    private string Text(string textId, params (string Key, string Value)[] values)
    {
        var result = text(textId);
        if (string.IsNullOrEmpty(result) || result == textId) result = BuiltInTexts.TryGetValue(textId, out var fallback) ? fallback : textId;
        foreach (var (key, value) in values) result = result.Replace("{" + key + "}", value, StringComparison.Ordinal);
        return result;
    }
}
}
