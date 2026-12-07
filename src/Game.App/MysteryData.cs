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

/// <summary>A lead of a mystery: a text and the place of the mystery it points to, shown as a vague area of the given radius.</summary>
public sealed class MysteryLeadDefinition
{
    public const int DefaultRadius = 2;

    public MysteryLeadDefinition(string id, string textId, string targetPlaceId, int radius = DefaultRadius)
    {
        Id = MysteryQuestionDefinition.RequireText(id, "lead id");
        TextId = MysteryQuestionDefinition.RequireText(textId, $"lead '{id}' textId");
        TargetPlaceId = MysteryQuestionDefinition.RequireText(targetPlaceId, $"lead '{id}' targetPlaceId");
        if (radius < 1) throw new ArgumentException($"Lead '{id}' must be vague: its radius is at least 1.");
        Radius = radius;
    }

    public string Id { get; }
    public string TextId { get; }
    public string TargetPlaceId { get; }
    public int Radius { get; }
}

/// <summary>
/// A role in a mystery, such as „Hüter der Höhle“. Options name the role, not a people; the role is
/// bound to a people. On the first island the binding is fixed; the generator will roll it (step 7d).
/// </summary>
public sealed class MysteryRoleDefinition
{
    public MysteryRoleDefinition(string id, string factionId)
    {
        Id = MysteryQuestionDefinition.RequireText(id, "role id");
        FactionId = MysteryQuestionDefinition.RequireText(factionId, $"role '{id}' factionId");
    }

    public string Id { get; }
    public string FactionId { get; }
}

/// <summary>A piece of knowledge the mystery teaches; it becomes an evidence definition.</summary>
public sealed class MysteryKnowledgeDefinition
{
    public MysteryKnowledgeDefinition(string id, string text)
    {
        Id = MysteryQuestionDefinition.RequireText(id, "knowledge id");
        Text = MysteryQuestionDefinition.RequireText(text, $"knowledge '{id}' text");
    }

    public string Id { get; }
    public string Text { get; }
}

/// <summary>
/// A place of a mystery: which location it is, the texts written for it and its options. The options
/// become ordinary location actions and replace the general actions of the location's kind.
/// </summary>
public sealed class MysteryPlaceDefinition
{
    public MysteryPlaceDefinition(string id, string locationId, bool entry, IEnumerable<JObject> options, IEnumerable<JObject> scenes)
    {
        Id = MysteryQuestionDefinition.RequireText(id, "place id");
        LocationId = MysteryQuestionDefinition.RequireText(locationId, $"place '{id}' locationId");
        Entry = entry;
        Options = (options ?? Enumerable.Empty<JObject>()).ToList();
        Scenes = (scenes ?? Enumerable.Empty<JObject>()).ToList();
        OptionIds = Options.Select(option => MysteryQuestionDefinition.RequireText((string?)option["id"], $"place '{id}' option id")).ToList();
        if (OptionIds.Count == 0) throw new ArgumentException($"Place '{id}' needs at least one option.");
    }

    public string Id { get; }

    /// <summary>The location on the first island. In generated worlds the generator binds it (step 7d).</summary>
    public string LocationId { get; }

    /// <summary>Known or easy to find without a lead, such as the first village; every other place needs a lead to it.</summary>
    public bool Entry { get; }

    public IReadOnlyList<JObject> Options { get; }
    public IReadOnlyList<JObject> Scenes { get; }
    public IReadOnlyList<string> OptionIds { get; }
}

/// <summary>
/// A mystery (core concept 4.2): its places with their options and texts, the knowledge it teaches,
/// its roles, and the flags, open questions and leads that tie the places together.
/// </summary>
public sealed class MysteryDefinition
{
    public MysteryDefinition(string id, string titleTextId, IEnumerable<string> flags,
        IEnumerable<MysteryQuestionDefinition> questions, IEnumerable<MysteryLeadDefinition> leads,
        IEnumerable<MysteryPlaceDefinition>? places = null, IEnumerable<MysteryRoleDefinition>? roles = null,
        IEnumerable<MysteryKnowledgeDefinition>? knowledge = null)
    {
        Id = MysteryQuestionDefinition.RequireText(id, "id");
        TitleTextId = MysteryQuestionDefinition.RequireText(titleTextId, $"'{id}' titleTextId");
        Flags = (flags ?? Enumerable.Empty<string>()).Select(flag => MysteryQuestionDefinition.RequireText(flag, $"'{id}' flag")).ToList();
        Questions = (questions ?? Enumerable.Empty<MysteryQuestionDefinition>()).ToList();
        Leads = (leads ?? Enumerable.Empty<MysteryLeadDefinition>()).ToList();
        Places = (places ?? Enumerable.Empty<MysteryPlaceDefinition>()).ToList();
        Roles = (roles ?? Enumerable.Empty<MysteryRoleDefinition>()).ToList();
        Knowledge = (knowledge ?? Enumerable.Empty<MysteryKnowledgeDefinition>()).ToList();

        RequireUnique(Places.Select(place => place.Id), "place");
        RequireUnique(Roles.Select(role => role.Id), "role");
        foreach (var lead in Leads)
        {
            if (FindPlace(lead.TargetPlaceId) == null) throw new ArgumentException($"Lead '{lead.Id}' of mystery '{Id}' points to unknown place '{lead.TargetPlaceId}'.");
        }
    }

    public string Id { get; }
    public string TitleTextId { get; }
    public IReadOnlyList<string> Flags { get; }
    public IReadOnlyList<MysteryQuestionDefinition> Questions { get; }
    public IReadOnlyList<MysteryLeadDefinition> Leads { get; }
    public IReadOnlyList<MysteryPlaceDefinition> Places { get; }
    public IReadOnlyList<MysteryRoleDefinition> Roles { get; }
    public IReadOnlyList<MysteryKnowledgeDefinition> Knowledge { get; }

    public MysteryPlaceDefinition? FindPlace(string? id) => Places.FirstOrDefault(place => string.Equals(place.Id, id, StringComparison.Ordinal));

    public MysteryRoleDefinition? FindRole(string? id) => Roles.FirstOrDefault(role => string.Equals(role.Id, id, StringComparison.Ordinal));

    private void RequireUnique(IEnumerable<string> ids, string kind)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids)
            if (!seen.Add(id)) throw new ArgumentException($"Mystery '{Id}' defines {kind} '{id}' twice.");
    }
}

public sealed class MysteryDefinitionSet
{
    public static readonly MysteryDefinitionSet Empty = new(Array.Empty<MysteryDefinition>());

    private readonly Dictionary<string, MysteryDefinition> mysteries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MysteryDefinition Mystery, MysteryLeadDefinition Lead)> leads = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MysteryDefinition Mystery, MysteryQuestionDefinition Question)> questions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MysteryDefinition> flags = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MysteryDefinition Mystery, MysteryPlaceDefinition Place)> placesByLocation = new(StringComparer.Ordinal);
    private readonly HashSet<string> optionIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> knowledgeIds = new(StringComparer.Ordinal);

    /// <summary>Mystery, flag, question, lead, option and knowledge ids are each unique across all mysteries; a location is a place of one mystery at most.</summary>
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

            foreach (var place in mystery.Places)
            {
                if (placesByLocation.ContainsKey(place.LocationId)) throw new ArgumentException($"Location '{place.LocationId}' is a place of two mysteries.");
                placesByLocation.Add(place.LocationId, (mystery, place));
                foreach (var optionId in place.OptionIds)
                    if (!optionIds.Add(optionId)) throw new ArgumentException($"Option '{optionId}' is defined twice.");
            }

            foreach (var knowledge in mystery.Knowledge)
                if (!knowledgeIds.Add(knowledge.Id)) throw new ArgumentException($"Knowledge '{knowledge.Id}' is defined twice.");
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

    /// <summary>The place of a mystery at this location, if any.</summary>
    public (MysteryDefinition Mystery, MysteryPlaceDefinition Place)? PlaceAt(string? locationId) =>
        locationId != null && placesByLocation.TryGetValue(locationId, out var found) ? found : null;

    /// <summary>The location a lead points to.</summary>
    public string? TargetLocationOf(string? leadId)
    {
        var found = FindLead(leadId);
        return found?.Mystery.FindPlace(found.Value.Lead.TargetPlaceId)?.LocationId;
    }

    /// <summary>The options of every mystery place, by location id; they replace the general actions there.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> OptionIdsByLocation =>
        placesByLocation.ToDictionary(pair => pair.Key, pair => pair.Value.Place.OptionIds, StringComparer.Ordinal);
}

/// <summary>The location, evidence and scene documents a set of mysteries turns into.</summary>
public sealed class MysteryContentDocuments
{
    public MysteryContentDocuments(IReadOnlyList<string> locationDocuments, IReadOnlyList<string> crossSystemDocuments, IReadOnlyList<string> sceneDocuments)
    {
        LocationDocuments = locationDocuments;
        CrossSystemDocuments = crossSystemDocuments;
        SceneDocuments = sceneDocuments;
    }

    public IReadOnlyList<string> LocationDocuments { get; }
    public IReadOnlyList<string> CrossSystemDocuments { get; }
    public IReadOnlyList<string> SceneDocuments { get; }
}

/// <summary>
/// Loads the optional "mystery" documents. Without them the game has no mysteries, and no location
/// content may use flags, leads or questions.
/// </summary>
public static class MysteryDataLoader
{
    public const string DocumentType = "mystery";

    private static readonly HashSet<string> OptionFields = new(StringComparer.Ordinal)
    {
        "id", "label", "description", "hardRequirements", "costs", "commitment", "repeatPolicy", "actionTags", "riskProfile", "effects"
    };

    private static readonly HashSet<string> SceneFields = new(StringComparer.Ordinal)
    {
        "id", "group", "textId", "when", "priority", "announcesActionId", "source"
    };

    private static readonly string[] RiskBands = { "Low", "Moderate", "High", "Extreme" };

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
            Array(document, "flags").Select(value => (string?)value ?? ""),
            Objects(document, "questions").Select(item => new MysteryQuestionDefinition(
                (string?)item["id"] ?? "",
                (string?)item["textId"] ?? "",
                Array(item, "answeredByKnowledgeAny").Select(value => (string?)value ?? ""))),
            Objects(document, "leads").Select(item => new MysteryLeadDefinition(
                (string?)item["id"] ?? "",
                (string?)item["textId"] ?? "",
                (string?)item["targetPlaceId"] ?? "",
                (int?)item["radius"] ?? MysteryLeadDefinition.DefaultRadius)),
            Objects(document, "places").Select(item => new MysteryPlaceDefinition(
                (string?)item["id"] ?? "",
                (string?)item["locationId"] ?? "",
                (bool?)item["entry"] ?? false,
                Objects(item, "options"),
                Objects(item, "scenes"))),
            Objects(document, "roles").Select(item => new MysteryRoleDefinition((string?)item["id"] ?? "", (string?)item["factionId"] ?? "")),
            Objects(document, "knowledge").Select(item => new MysteryKnowledgeDefinition((string?)item["id"] ?? "", (string?)item["text"] ?? "")));
    }

    private static IEnumerable<JToken> Array(JObject item, string field) => item[field] as JArray ?? new JArray();

    private static IEnumerable<JObject> Objects(JObject item, string field) => Array(item, field).OfType<JObject>();

    public static void ValidateTexts(MysteryDefinitionSet set, Func<string, bool> textExists)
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
    /// Turns the mysteries into ordinary content: every option becomes a location action with its own
    /// outcome table (one fixed result, no dice), every piece of knowledge an evidence definition, and
    /// every place text a scene fragment for that one location. Roles in options become the peoples
    /// they are bound to.
    /// </summary>
    public static MysteryContentDocuments ToContentDocuments(MysteryDefinitionSet set)
    {
        if (set == null) throw new ArgumentNullException(nameof(set));
        var actions = new JArray();
        var tables = new JArray();
        var evidence = new JArray();
        var fragments = new JArray();
        foreach (var mystery in set.All)
        {
            foreach (var knowledge in mystery.Knowledge)
                evidence.Add(new JObject { ["id"] = knowledge.Id, ["scoutReportText"] = knowledge.Text });

            foreach (var place in mystery.Places)
            {
                foreach (var option in place.Options)
                {
                    var (action, table) = ToAction(mystery, place, option);
                    actions.Add(action);
                    tables.Add(table);
                }

                foreach (var scene in place.Scenes) fragments.Add(ToFragment(place, scene));
            }
        }

        var locationDocuments = actions.Count == 0 ? new List<string>() : new List<string>
        {
            Document("location-actions", actions),
            Document("location-outcome-tables", tables)
        };
        var crossSystemDocuments = evidence.Count == 0 ? new List<string>() : new List<string> { Document("evidence-definitions", evidence) };
        var sceneDocuments = fragments.Count == 0 ? new List<string>() : new List<string> { Document("scene-fragments", fragments) };
        return new MysteryContentDocuments(locationDocuments, crossSystemDocuments, sceneDocuments);
    }

    private static string Document(string documentType, JArray items) =>
        new JObject { ["documentType"] = documentType, ["schemaVersion"] = 1, ["contentVersion"] = 1, ["items"] = items }.ToString();

    private static (JObject Action, JObject Table) ToAction(MysteryDefinition mystery, MysteryPlaceDefinition place, JObject option)
    {
        var optionId = (string)option["id"]!;
        var source = $"Option '{optionId}' of place '{place.Id}'";
        foreach (var property in option.Properties())
            if (!OptionFields.Contains(property.Name)) throw new LocationDataException($"{source} has unknown field '{property.Name}'.");

        var action = (JObject)option.DeepClone();
        action.Remove("effects");
        var tableId = "outcome-" + optionId;
        action["outcomeTableId"] = tableId;
        action["repeatPolicy"] ??= "OncePerLocation";
        action["riskProfile"] ??= new JObject { ["baseRisk"] = 0, ["confidence"] = "Confirmed" };
        var requirements = action["hardRequirements"] as JArray ?? new JArray();
        foreach (var requirement in requirements.OfType<JObject>()) BindRole(mystery, requirement, source);
        if (!requirements.OfType<JObject>().Any(requirement => (string?)requirement["kind"] == nameof(LocationRequirementKind.PositionOnOrAdjacent)))
        {
            requirements.Insert(0, new JObject
            {
                ["kind"] = nameof(LocationRequirementKind.PositionOnOrAdjacent),
                ["unmetReason"] = "Die Expedition muss am Ort oder angrenzend sein."
            });
        }

        action["hardRequirements"] = requirements;

        var effects = option["effects"] as JArray;
        if (effects == null || effects.Count == 0) throw new LocationDataException($"{source} has no effects; use a Narrate effect for words only.");
        var bound = new JArray();
        foreach (var effect in effects.OfType<JObject>())
        {
            var copy = (JObject)effect.DeepClone();
            BindRole(mystery, copy, source);
            bound.Add(copy);
        }

        var tiers = new JObject();
        foreach (var band in RiskBands) tiers[band] = new JArray(new JObject { ["tier"] = "Success", ["weight"] = 100 });
        var table = new JObject
        {
            ["id"] = tableId,
            ["allowsFactionEffects"] = true,
            ["tiers"] = tiers,
            ["effectBundles"] = new JObject { ["Success"] = bound }
        };
        return (action, table);
    }

    /// <summary>Replaces "factionRole" by the people the role is bound to. Options never name a people directly.</summary>
    private static void BindRole(MysteryDefinition mystery, JObject item, string source)
    {
        if (item["factionId"] != null) throw new LocationDataException($"{source} names a people directly; name a role of the mystery with 'factionRole'.");
        var roleId = (string?)item["factionRole"];
        if (roleId == null) return;
        var role = mystery.FindRole(roleId) ?? throw new LocationDataException($"{source} names unknown role '{roleId}'.");
        item.Remove("factionRole");
        item["factionId"] = role.FactionId;
    }

    private static JObject ToFragment(MysteryPlaceDefinition place, JObject scene)
    {
        foreach (var property in scene.Properties())
            if (!SceneFields.Contains(property.Name)) throw new LocationDataException($"Scene of place '{place.Id}' has unknown field '{property.Name}'.");
        var fragment = (JObject)scene.DeepClone();
        var group = MysteryQuestionDefinition.RequireText((string?)fragment["group"], $"place '{place.Id}' scene group");
        fragment["subjectKind"] = "location";
        fragment["appliesTo"] = new JObject { ["locationIds"] = new JArray(place.LocationId) };
        // Place text is what the expedition saw there; a remote view of the known place shows it too.
        fragment["source"] ??= new JObject { ["kind"] = "stored-observation" };
        fragment["priority"] ??= 90;
        return fragment;
    }

    /// <summary>
    /// Checks the mysteries against the rest of the content: every flag, lead and question a location
    /// effect, requirement or scene names is declared by a mystery; every declared flag is set by some
    /// effect, so no option or text waits for a flag that can never come; every piece of knowledge is
    /// learned somewhere and needed somewhere; every place but an entry is reached by a lead; questions
    /// are answered by existing evidence and places are existing locations.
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
        var givenLeads = new HashSet<string>(StringComparer.Ordinal);
        var learned = new HashSet<string>(StringComparer.Ordinal);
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
                    givenLeads.Add(effect.ReferenceId!);
                    break;
                case LocationEffectKind.RaiseQuestion:
                    if (set.FindQuestion(effect.ReferenceId) == null)
                        throw new LocationDataException($"{source} effect '{effect.Id}' raises unknown question '{effect.ReferenceId ?? "<missing>"}'.");
                    break;
                case LocationEffectKind.AddEvidence:
                    if (effect.ReferenceId != null) learned.Add(effect.ReferenceId);
                    break;
            }
        }

        var needed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in locations.Definitions.Actions.Values)
        {
            foreach (var requirement in action.HardRequirements)
            {
                if (requirement.Kind == LocationRequirementKind.KnowledgeKnownAny) needed.UnionWith(requirement.Values);
                if (requirement.Kind != LocationRequirementKind.FlagSetAny && requirement.Kind != LocationRequirementKind.FlagNotSet) continue;
                if (requirement.Values.Count == 0) throw new LocationDataException($"Action '{action.Id}' has a flag requirement without flags.");
                foreach (var flag in requirement.Values) RequireDeclaredFlag(set, flag, $"Action '{action.Id}' requirement");
            }
        }

        foreach (var fragment in scenes?.Fragments.Values ?? Enumerable.Empty<SceneFragmentDefinition>())
        {
            foreach (var flag in fragment.When.FlagsSetAny.Concat(fragment.When.FlagsNotSetAll))
                RequireDeclaredFlag(set, flag, $"Scene fragment '{fragment.Id}'");
            needed.UnionWith(fragment.When.KnowledgeKnownAny);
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
                needed.UnionWith(question.AnsweredByKnowledgeAny);
                foreach (var evidence in question.AnsweredByKnowledgeAny)
                    if (crossSystem.Evidence.Find(evidence) == null)
                        throw new LocationDataException($"Question '{question.Id}' of mystery '{mystery.Id}' is answered by unknown evidence '{evidence}'.");
            }

            foreach (var place in mystery.Places)
            {
                if (!locationIds.Contains(place.LocationId))
                    throw new LocationDataException($"Place '{place.Id}' of mystery '{mystery.Id}' is unknown location '{place.LocationId}'.");
                if (!place.Entry && !mystery.Leads.Any(lead => lead.TargetPlaceId == place.Id && givenLeads.Contains(lead.Id)))
                    throw new LocationDataException($"Place '{place.Id}' of mystery '{mystery.Id}' is no entry and no lead that any option gives points to it.");
            }

            foreach (var knowledge in mystery.Knowledge)
            {
                if (!learned.Contains(knowledge.Id))
                    throw new LocationDataException($"Knowledge '{knowledge.Id}' of mystery '{mystery.Id}' is never learned.");
                if (!needed.Contains(knowledge.Id))
                    throw new LocationDataException($"Knowledge '{knowledge.Id}' of mystery '{mystery.Id}' is never needed by an option, a scene or a question.");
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
