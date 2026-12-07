using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

public sealed class KnowledgeState
{
    private readonly Dictionary<HexCoord, KnowledgeLevel> tileKnowledge = new();
    private readonly Dictionary<string, KnownHazardState> knownHazards = new(StringComparer.Ordinal);
    private readonly Dictionary<string, KnownMissingScoutState> knownMissingScouts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, KnownItemOriginState> knownItemOrigins = new(StringComparer.Ordinal);
    private readonly List<KnownLeadState> knownLeads = new();
    private readonly List<OpenQuestionState> openQuestions = new();
    private readonly List<ScoutReportState> scoutReports = new();
    private readonly List<DeliveredMissionOutcomeState> deliveredMissionOutcomes = new();
    private readonly List<EvidenceState> evidence = new();
    private readonly HashSet<string> claimedKnowledgeSources = new();
    private readonly Dictionary<string, HashSet<string>> knownLocationContextTags = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LocationConditionKnowledgeState> knownLocationConditions = new(StringComparer.Ordinal);

    /// <summary>Hazards the expedition has noticed, as they were observed (core concept 3.2).</summary>
    public IReadOnlyCollection<KnownHazardState> KnownHazards => knownHazards.Values;

    public KnownHazardState? FindHazard(string hazardId) => hazardId != null && knownHazards.TryGetValue(hazardId, out var known) ? known : null;

    /// <summary>Records or refreshes what is known about a hazard.</summary>
    public void LearnHazard(KnownHazardState known)
    {
        if (known == null) throw new ArgumentNullException(nameof(known));
        knownHazards[known.HazardId] = known;
    }

    public int ForgetHazards(Func<KnownHazardState, bool> match)
    {
        var forgotten = knownHazards.Values.Where(match).Select(item => item.HazardId).ToList();
        foreach (var id in forgotten) knownHazards.Remove(id);
        return forgotten.Count;
    }

    /// <summary>Markers for missing scouts: the rough area, or the exact spot once someone found it (core concept 6.3).</summary>
    public IReadOnlyCollection<KnownMissingScoutState> KnownMissingScouts => knownMissingScouts.Values;

    public KnownMissingScoutState? FindMissingScout(string id) => id != null && knownMissingScouts.TryGetValue(id, out var known) ? known : null;

    public void LearnMissingScout(KnownMissingScoutState known)
    {
        if (known == null) throw new ArgumentNullException(nameof(known));
        knownMissingScouts[known.Id] = known;
    }

    public bool ForgetMissingScout(string id) => id != null && knownMissingScouts.Remove(id);

    /// <summary>What the expedition knows about whom its find items belong to (core concept 4.4).</summary>
    public IReadOnlyCollection<KnownItemOriginState> KnownItemOrigins => knownItemOrigins.Values;

    public KnownItemOriginState? FindItemOrigin(string itemId) => itemId != null && knownItemOrigins.TryGetValue(itemId, out var known) ? known : null;

    public void LearnItemOrigin(KnownItemOriginState known)
    {
        if (known == null) throw new ArgumentNullException(nameof(known));
        knownItemOrigins[known.ItemId] = known;
    }

    /// <summary>Leads the expedition has heard of, in the order they came up (core concept 4.2).</summary>
    public IReadOnlyList<KnownLeadState> KnownLeads => knownLeads;

    public KnownLeadState? FindLead(string id) => knownLeads.FirstOrDefault(lead => string.Equals(lead.Id, id, StringComparison.Ordinal));

    /// <summary>Records a new lead or replaces what is known about it, keeping its place in the list.</summary>
    public void LearnLead(KnownLeadState lead)
    {
        if (lead == null) throw new ArgumentNullException(nameof(lead));
        var index = knownLeads.FindIndex(item => string.Equals(item.Id, lead.Id, StringComparison.Ordinal));
        if (index >= 0) knownLeads[index] = lead;
        else knownLeads.Add(lead);
    }

    /// <summary>Questions the expedition has raised, in the order they came up (core concept 4.2).</summary>
    public IReadOnlyList<OpenQuestionState> OpenQuestions => openQuestions;

    public OpenQuestionState? FindQuestion(string id) => openQuestions.FirstOrDefault(question => string.Equals(question.Id, id, StringComparison.Ordinal));

    /// <summary>Raises a question; false when it was already raised.</summary>
    public bool RaiseQuestion(OpenQuestionState question)
    {
        if (question == null) throw new ArgumentNullException(nameof(question));
        if (FindQuestion(question.Id) != null) return false;
        openQuestions.Add(question);
        return true;
    }

    public KnowledgeLevel GetTileKnowledge(HexCoord coord)
    {
        return tileKnowledge.TryGetValue(coord, out var knowledge)
            ? knowledge
            : KnowledgeLevel.Unknown;
    }

    public void SetTileKnowledge(HexCoord coord, KnowledgeLevel knowledge)
    {
        if (knowledge == KnowledgeLevel.Unknown)
        {
            tileKnowledge.Remove(coord);
            return;
        }

        tileKnowledge[coord] = knowledge;
    }

    public bool PromoteTileKnowledge(HexCoord coord, KnowledgeLevel knowledge)
    {
        var current = GetTileKnowledge(coord);
        if (KnowledgeRank(knowledge) <= KnowledgeRank(current))
        {
            return false;
        }

        SetTileKnowledge(coord, knowledge);
        return true;
    }

    public IReadOnlyDictionary<HexCoord, KnowledgeLevel> KnownTiles
    {
        get { return tileKnowledge; }
    }

    public IReadOnlyList<ScoutReportState> ScoutReports
    {
        get { return scoutReports; }
    }

    public IReadOnlyList<DeliveredMissionOutcomeState> DeliveredMissionOutcomes => deliveredMissionOutcomes;

    public IReadOnlyList<EvidenceState> Evidence
    {
        get { return evidence; }
    }

    public IReadOnlyCollection<LocationConditionKnowledgeState> KnownLocationConditions => knownLocationConditions.Values;

    public IReadOnlyCollection<string> ClaimedKnowledgeSources => claimedKnowledgeSources;

    public IReadOnlyDictionary<string, IReadOnlyCollection<string>> KnownLocationContexts =>
        knownLocationContextTags.ToDictionary(pair => pair.Key, pair => (IReadOnlyCollection<string>)pair.Value.ToArray(), StringComparer.Ordinal);

    public void ObserveLocationCondition(SpecialLocationState location, int worldDay)
    {
        if (location == null) throw new ArgumentNullException(nameof(location));
        knownLocationConditions[location.Id] = new LocationConditionKnowledgeState(
            location.Id, location.InteractionStateId, location.OperationalStateId, location.PresenceStateId, worldDay);
    }

    public LocationConditionKnowledgeState? FindLocationCondition(string locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId)) return null;
        return knownLocationConditions.TryGetValue(locationId.Trim(), out var condition) ? condition : null;
    }

    public void RestoreLocationCondition(LocationConditionKnowledgeState condition)
    {
        if (condition == null) throw new ArgumentNullException(nameof(condition));
        if (knownLocationConditions.ContainsKey(condition.LocationId))
            throw new InvalidOperationException($"Location condition '{condition.LocationId}' occurs more than once in saved knowledge.");
        knownLocationConditions.Add(condition.LocationId, condition);
    }

    public bool MarkLocationConditionDoubtful(string locationId)
    {
        var condition = FindLocationCondition(locationId);
        if (condition == null || condition.IsDoubtful) return false;
        condition.MarkDoubtful();
        return true;
    }

    public bool ClaimKnowledgeSource(string sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            throw new ArgumentException("Knowledge source id must not be empty.", nameof(sourceId));
        }

        return claimedKnowledgeSources.Add(sourceId);
    }

    public bool HasClaimedKnowledgeSource(string sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            throw new ArgumentException("Knowledge source id must not be empty.", nameof(sourceId));
        }

        return claimedKnowledgeSources.Contains(sourceId);
    }

    public void AddScoutReport(ScoutReportState report)
    {
        scoutReports.Add(report ?? throw new ArgumentNullException(nameof(report)));
    }

    public void RecordDeliveredMissionOutcome(DeliveredMissionOutcomeState outcome)
    {
        if (outcome == null) throw new ArgumentNullException(nameof(outcome));
        if (deliveredMissionOutcomes.Any(item => item.DeliveryId == outcome.DeliveryId))
            throw new InvalidOperationException($"Mission delivery '{outcome.DeliveryId}' is already recorded.");
        deliveredMissionOutcomes.Add(outcome);
    }

    public DeliveredMissionOutcomeState? LatestDeliveredMissionOutcome(string missionId) =>
        deliveredMissionOutcomes.Where(item => item.MissionId == missionId)
            .OrderByDescending(item => item.DeliveredWorldDay).ThenByDescending(item => item.DeliveryId, StringComparer.Ordinal)
            .FirstOrDefault();

    public bool AddEvidence(EvidenceState item)
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        if (evidence.Any(existing => existing.Id == item.Id))
        {
            return false;
        }

        evidence.Add(item);
        return true;
    }

    /// <summary>
    /// Records a context conclusion that the expedition has actually earned for one location.
    /// It deliberately does not mirror generated WorldState context tags.
    /// </summary>
    public bool LearnLocationContextTag(string locationId, string contextTag)
    {
        if (string.IsNullOrWhiteSpace(locationId)) throw new ArgumentException("Location id must not be empty.", nameof(locationId));
        if (string.IsNullOrWhiteSpace(contextTag)) throw new ArgumentException("Context tag must not be empty.", nameof(contextTag));
        if (!knownLocationContextTags.TryGetValue(locationId.Trim(), out var tags))
        {
            tags = new HashSet<string>(StringComparer.Ordinal);
            knownLocationContextTags.Add(locationId.Trim(), tags);
        }

        return tags.Add(contextTag.Trim());
    }

    public bool KnowsLocationContextTag(string locationId, string contextTag)
    {
        return !string.IsNullOrWhiteSpace(locationId)
            && !string.IsNullOrWhiteSpace(contextTag)
            && knownLocationContextTags.TryGetValue(locationId.Trim(), out var tags)
            && tags.Contains(contextTag.Trim());
    }

    public IReadOnlyCollection<string> KnownLocationContextTags(string locationId)
    {
        return !string.IsNullOrWhiteSpace(locationId)
            && knownLocationContextTags.TryGetValue(locationId.Trim(), out var tags)
            ? tags.ToArray()
            : Array.Empty<string>();
    }

    public EvidenceState? FindEvidence(string evidenceId)
    {
        foreach (var item in evidence)
        {
            if (item.Id == evidenceId)
            {
                return item;
            }
        }

        return null;
    }

    public void Clear()
    {
        tileKnowledge.Clear();
        scoutReports.Clear();
        evidence.Clear();
        claimedKnowledgeSources.Clear();
        knownLocationContextTags.Clear();
        knownLocationConditions.Clear();
    }

    private static int KnowledgeRank(KnowledgeLevel knowledge)
    {
        switch (knowledge)
        {
            case KnowledgeLevel.Unknown:
                return 0;
            case KnowledgeLevel.OldOrDoubtful:
                return 1;
            case KnowledgeLevel.Reported:
                return 2;
            case KnowledgeLevel.Confirmed:
                return 3;
            default:
                throw new ArgumentOutOfRangeException(nameof(knowledge), knowledge, "Unknown knowledge level.");
        }
    }
}
}
