#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.App
{

/// <summary>An open question of a mystery; it counts as answered once the expedition knows one of the evidence ids.</summary>
public sealed class MysteryQuestionDefinition
{
    public MysteryQuestionDefinition(string id, string textId, IEnumerable<string> answeredByKnowledgeAny)
    {
        Id = RequireText(id, "question id");
        TextId = RequireText(textId, $"question '{id}' textId");
        AnsweredByKnowledgeAny = (answeredByKnowledgeAny ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (AnsweredByKnowledgeAny.Count == 0) throw new ArgumentException($"Question '{id}' needs at least one evidence id that answers it.");
    }

    public string Id { get; }
    public string TextId { get; }
    public IReadOnlyList<string> AnsweredByKnowledgeAny { get; }

    internal static string RequireText(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException($"Mystery {name} must not be empty.");
        return value!.Trim();
    }
}

/// <summary>A lead of a mystery: a text and the place it points to, shown as a vague area of the given radius.</summary>
public sealed class MysteryLeadDefinition
{
    public const int DefaultRadius = 2;

    public MysteryLeadDefinition(string id, string textId, string targetLocationId, int radius = DefaultRadius)
    {
        Id = MysteryQuestionDefinition.RequireText(id, "lead id");
        TextId = MysteryQuestionDefinition.RequireText(textId, $"lead '{id}' textId");
        TargetLocationId = MysteryQuestionDefinition.RequireText(targetLocationId, $"lead '{id}' targetLocationId");
        if (radius < 1) throw new ArgumentException($"Lead '{id}' must be vague: its radius is at least 1.");
        Radius = radius;
    }

    public string Id { get; }
    public string TextId { get; }
    public string TargetLocationId { get; }
    public int Radius { get; }
}

/// <summary>
/// A mystery (core concept 4.2): the flags, open questions and leads that tie its places together.
/// Location options set flags and give leads through ordinary location effects.
/// </summary>
public sealed class MysteryDefinition
{
    public MysteryDefinition(string id, string titleTextId, IEnumerable<string> flags,
        IEnumerable<MysteryQuestionDefinition> questions, IEnumerable<MysteryLeadDefinition> leads)
    {
        Id = MysteryQuestionDefinition.RequireText(id, "id");
        TitleTextId = MysteryQuestionDefinition.RequireText(titleTextId, $"'{id}' titleTextId");
        Flags = (flags ?? Enumerable.Empty<string>()).Select(flag => MysteryQuestionDefinition.RequireText(flag, $"'{id}' flag")).ToList();
        Questions = (questions ?? Enumerable.Empty<MysteryQuestionDefinition>()).ToList();
        Leads = (leads ?? Enumerable.Empty<MysteryLeadDefinition>()).ToList();
    }

    public string Id { get; }
    public string TitleTextId { get; }
    public IReadOnlyList<string> Flags { get; }
    public IReadOnlyList<MysteryQuestionDefinition> Questions { get; }
    public IReadOnlyList<MysteryLeadDefinition> Leads { get; }
}

public sealed class MysteryDefinitionSet
{
    public static readonly MysteryDefinitionSet Empty = new(Array.Empty<MysteryDefinition>());

    private readonly Dictionary<string, MysteryDefinition> mysteries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MysteryDefinition Mystery, MysteryLeadDefinition Lead)> leads = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MysteryDefinition Mystery, MysteryQuestionDefinition Question)> questions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MysteryDefinition> flags = new(StringComparer.Ordinal);

    /// <summary>Mystery, flag, question and lead ids are each unique across all mysteries.</summary>
    public MysteryDefinitionSet(IEnumerable<MysteryDefinition> definitions)
    {
        foreach (var mystery in definitions ?? throw new ArgumentNullException(nameof(definitions)))
        {
            if (mysteries.ContainsKey(mystery.Id)) throw new ArgumentException($"Mystery '{mystery.Id}' is defined twice.");
            mysteries.Add(mystery.Id, mystery);
            foreach (var flag in mystery.Flags)
            {
                if (flags.ContainsKey(flag)) throw new ArgumentException($"Flag '{flag}' is declared twice.");
                flags.Add(flag, mystery);
            }

            foreach (var question in mystery.Questions)
            {
                if (questions.ContainsKey(question.Id)) throw new ArgumentException($"Question '{question.Id}' is defined twice.");
                questions.Add(question.Id, (mystery, question));
            }

            foreach (var lead in mystery.Leads)
            {
                if (leads.ContainsKey(lead.Id)) throw new ArgumentException($"Lead '{lead.Id}' is defined twice.");
                leads.Add(lead.Id, (mystery, lead));
            }
        }
    }

    public IReadOnlyList<MysteryDefinition> All => mysteries.Values.OrderBy(mystery => mystery.Id, StringComparer.Ordinal).ToList();

    public IReadOnlyCollection<string> FlagIds => flags.Keys;

    public MysteryDefinition? Find(string? id) => id != null && mysteries.TryGetValue(id, out var mystery) ? mystery : null;

    public MysteryDefinition? MysteryOfFlag(string? flagId) => flagId != null && flags.TryGetValue(flagId, out var mystery) ? mystery : null;

    public (MysteryDefinition Mystery, MysteryLeadDefinition Lead)? FindLead(string? id) =>
        id != null && leads.TryGetValue(id, out var found) ? found : null;

    public (MysteryDefinition Mystery, MysteryQuestionDefinition Question)? FindQuestion(string? id) =>
        id != null && questions.TryGetValue(id, out var found) ? found : null;
}

/// <summary>
/// Loads the optional "mystery" documents. Without them the game has no mysteries, and no location
/// content may use flags, leads or questions.
/// </summary>
public static class MysteryDataLoader
{
    public const string DocumentType = "mystery";

    public static MysteryDefinitionSet LoadFromJson(IEnumerable<string> documents, Func<string, bool>? textExists = null)
    {
        var definitions = new List<MysteryDefinition>();
        foreach (var json in documents ?? throw new ArgumentNullException(nameof(documents)))
        {
            var document = JObject.Parse(json);
            if ((string?)document["documentType"] != DocumentType || (int?)document["schemaVersion"] != 1)
                throw new LocationDataException($"Mystery documents require documentType '{DocumentType}' and schemaVersion 1.");
            try
            {
                definitions.Add(Parse(document));
            }
            catch (ArgumentException ex)
            {
                throw new LocationDataException(ex.Message);
            }
        }

        MysteryDefinitionSet set;
        try { set = new MysteryDefinitionSet(definitions); }
        catch (ArgumentException ex) { throw new LocationDataException(ex.Message); }
        if (textExists != null) ValidateTexts(set, textExists);
        return set;
    }

    private static MysteryDefinition Parse(JObject document)
    {
        var id = (string?)document["id"] ?? "";
        return new MysteryDefinition(
            id,
            (string?)document["titleTextId"] ?? "",
            (document["flags"] as JArray ?? new JArray()).Select(value => (string?)value ?? ""),
            (document["questions"] as JArray ?? new JArray()).OfType<JObject>().Select(item => new MysteryQuestionDefinition(
                (string?)item["id"] ?? "",
                (string?)item["textId"] ?? "",
                (item["answeredByKnowledgeAny"] as JArray ?? new JArray()).Select(value => (string?)value ?? ""))),
            (document["leads"] as JArray ?? new JArray()).OfType<JObject>().Select(item => new MysteryLeadDefinition(
                (string?)item["id"] ?? "",
                (string?)item["textId"] ?? "",
                (string?)item["targetLocationId"] ?? "",
                (int?)item["radius"] ?? MysteryLeadDefinition.DefaultRadius)));
    }

    private static void ValidateTexts(MysteryDefinitionSet set, Func<string, bool> textExists)
    {
        foreach (var mystery in set.All)
        {
            var textIds = new[] { mystery.TitleTextId }
                .Concat(mystery.Questions.Select(question => question.TextId))
                .Concat(mystery.Leads.Select(lead => lead.TextId));
            foreach (var textId in textIds)
                if (!textExists(textId)) throw new LocationDataException($"Mystery '{mystery.Id}': text '{textId}' does not exist.");
        }
    }

    /// <summary>
    /// Checks the mysteries against the rest of the content: every flag, lead and question a location
    /// effect, requirement or scene names is declared by a mystery; every declared flag is set by some
    /// effect, so no option or text waits for a flag that can never come; questions are answered by
    /// existing evidence and leads point to existing locations.
    /// </summary>
    public static void ValidateAgainstContent(
        MysteryDefinitionSet set,
        LocationDataBundle locations,
        CrossSystemDataBundle crossSystem,
        SceneDescriptionCatalog? scenes = null)
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        if (locations == null) throw new ArgumentNullException(nameof(locations));
        if (crossSystem == null) throw new ArgumentNullException(nameof(crossSystem));

        var effects = locations.Definitions.Actions.Values
            .SelectMany(action => action.ProjectCompletionEffects.Select(effect => (Source: $"Action '{action.Id}'", Effect: effect)))
            .Concat(locations.Definitions.OutcomeTables.Values
                .SelectMany(table => table.EffectBundles.SelectMany(bundle => bundle.Select(effect => (Source: $"Outcome table '{table.Id}'", Effect: effect)))))
            .ToList();
        var setFlags = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (source, effect) in effects)
        {
            switch (effect.Kind)
            {
                case LocationEffectKind.SetFlag:
                case LocationEffectKind.ClearFlag:
                    RequireDeclaredFlag(set, effect.ReferenceId, $"{source} effect '{effect.Id}'");
                    if (effect.Kind == LocationEffectKind.SetFlag) setFlags.Add(effect.ReferenceId!);
                    break;
                case LocationEffectKind.AddLead:
                    if (set.FindLead(effect.ReferenceId) == null)
                        throw new LocationDataException($"{source} effect '{effect.Id}' gives unknown lead '{effect.ReferenceId ?? "<missing>"}'.");
                    break;
                case LocationEffectKind.RaiseQuestion:
                    if (set.FindQuestion(effect.ReferenceId) == null)
                        throw new LocationDataException($"{source} effect '{effect.Id}' raises unknown question '{effect.ReferenceId ?? "<missing>"}'.");
                    break;
            }
        }

        foreach (var action in locations.Definitions.Actions.Values)
        {
            foreach (var requirement in action.HardRequirements.Where(item =>
                item.Kind == LocationRequirementKind.FlagSetAny || item.Kind == LocationRequirementKind.FlagNotSet))
            {
                if (requirement.Values.Count == 0) throw new LocationDataException($"Action '{action.Id}' has a flag requirement without flags.");
                foreach (var flag in requirement.Values) RequireDeclaredFlag(set, flag, $"Action '{action.Id}' requirement");
            }
        }

        foreach (var fragment in scenes?.Fragments.Values ?? Enumerable.Empty<SceneFragmentDefinition>())
        {
            foreach (var flag in fragment.When.FlagsSetAny.Concat(fragment.When.FlagsNotSetAll))
                RequireDeclaredFlag(set, flag, $"Scene fragment '{fragment.Id}'");
        }

        foreach (var flag in set.FlagIds.OrderBy(flag => flag, StringComparer.Ordinal))
        {
            if (!setFlags.Contains(flag)) throw new LocationDataException($"Flag '{flag}' of mystery '{set.MysteryOfFlag(flag)!.Id}' is never set by any effect.");
        }

        var locationIds = new HashSet<string>(locations.Instances.Select(location => location.Id), StringComparer.Ordinal);
        foreach (var mystery in set.All)
        {
            foreach (var question in mystery.Questions)
            {
                foreach (var evidence in question.AnsweredByKnowledgeAny)
                    if (crossSystem.Evidence.Find(evidence) == null)
                        throw new LocationDataException($"Question '{question.Id}' of mystery '{mystery.Id}' is answered by unknown evidence '{evidence}'.");
            }

            foreach (var lead in mystery.Leads)
            {
                if (!locationIds.Contains(lead.TargetLocationId))
                    throw new LocationDataException($"Lead '{lead.Id}' of mystery '{mystery.Id}' points to unknown location '{lead.TargetLocationId}'.");
            }
        }
    }

    private static void RequireDeclaredFlag(MysteryDefinitionSet set, string? flag, string source)
    {
        if (set.MysteryOfFlag(flag) == null)
            throw new LocationDataException($"{source} names flag '{flag ?? "<missing>"}', which no mystery declares.");
    }
}
}
