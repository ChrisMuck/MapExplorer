#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.App
{

/// <summary>Who a kind of find item can belong to when the generator places it.</summary>
public enum FindItemOwnership
{
    /// <summary>Always belongs to a people; the generator decides which one.</summary>
    People,
    /// <summary>Belongs to nobody.</summary>
    Nobody,
    /// <summary>Can be either.</summary>
    Either
}

/// <summary>
/// A kind of find item (core concept 4.4). It names no people: whose it is the generator rolls with the
/// world seed, so new items and new peoples can be added as data.
/// </summary>
public sealed class FindItemDefinition
{
    public FindItemDefinition(string id, string nameTextId, string descriptionTextId, FindItemOwnership ownership,
        IEnumerable<string> siteVariantIds, int trustOnReturn, int knowledgePoints, int analysisDays)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Find item id must not be empty.", nameof(id));
        Id = id.Trim();
        NameTextId = RequireText(nameTextId, "nameTextId");
        DescriptionTextId = RequireText(descriptionTextId, "descriptionTextId");
        Ownership = ownership;
        SiteVariantIds = (siteVariantIds ?? Enumerable.Empty<string>()).Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (SiteVariantIds.Count == 0) throw new ArgumentException($"Find item '{Id}' needs at least one site variant.");
        if (trustOnReturn < 0 || knowledgePoints < 0 || analysisDays < 0) throw new ArgumentException($"Find item '{Id}' needs values of 0 or more.");
        if (ownership == FindItemOwnership.Nobody && trustOnReturn > 0) throw new ArgumentException($"Find item '{Id}' belongs to nobody and cannot be given back.");
        TrustOnReturn = trustOnReturn;
        KnowledgePoints = knowledgePoints;
        AnalysisDays = analysisDays;
    }

    public string Id { get; }
    public string NameTextId { get; }
    public string DescriptionTextId { get; }
    public FindItemOwnership Ownership { get; }
    public IReadOnlyList<string> SiteVariantIds { get; }

    /// <summary>Trust the owning people gains when the item comes back.</summary>
    public int TrustOnReturn { get; }

    /// <summary>Knowledge Points from the archive's study of it.</summary>
    public int KnowledgePoints { get; }

    /// <summary>Base days the archive's study takes.</summary>
    public int AnalysisDays { get; }

    public bool CanBelongToPeople => Ownership != FindItemOwnership.Nobody;
    public bool CanBelongToNobody => Ownership != FindItemOwnership.People;
    public bool FitsSite(string? variantId) => variantId != null && SiteVariantIds.Contains(variantId, StringComparer.Ordinal);

    private static string RequireText(string? value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException($"Find item {field} must not be empty.") : value!.Trim();
}

/// <summary>A find item laid down by hand in an authored world such as the first island.</summary>
public sealed class AuthoredFindItemPlacement
{
    public AuthoredFindItemPlacement(string locationId, string itemId, string? ownerFactionId)
    {
        LocationId = string.IsNullOrWhiteSpace(locationId) ? throw new ArgumentException("Placement needs a location.") : locationId.Trim();
        ItemId = string.IsNullOrWhiteSpace(itemId) ? throw new ArgumentException("Placement needs an item.") : itemId.Trim();
        OwnerFactionId = string.IsNullOrWhiteSpace(ownerFactionId) ? null : ownerFactionId!.Trim();
    }

    public string LocationId { get; }
    public string ItemId { get; }
    public string? OwnerFactionId { get; }
}

public sealed class FindItemDefinitionSet
{
    public static readonly FindItemDefinitionSet Empty = new(Array.Empty<FindItemDefinition>());

    private readonly Dictionary<string, FindItemDefinition> definitions;

    public FindItemDefinitionSet(IEnumerable<FindItemDefinition> definitions, IEnumerable<AuthoredFindItemPlacement>? authoredPlacements = null,
        int originStudyDays = 1)
    {
        this.definitions = new Dictionary<string, FindItemDefinition>(StringComparer.Ordinal);
        foreach (var definition in definitions ?? throw new ArgumentNullException(nameof(definitions)))
        {
            if (this.definitions.ContainsKey(definition.Id)) throw new ArgumentException($"Find item '{definition.Id}' is defined more than once.");
            this.definitions[definition.Id] = definition;
        }

        AuthoredPlacements = (authoredPlacements ?? Enumerable.Empty<AuthoredFindItemPlacement>()).ToList();
        if (originStudyDays < 1) throw new ArgumentException("Studying an origin takes at least one day.");
        OriginStudyDays = originStudyDays;
    }

    /// <summary>All kinds of items, in a stable order so seeded picks are reproducible.</summary>
    public IReadOnlyList<FindItemDefinition> All => definitions.Values.OrderBy(item => item.Id, StringComparer.Ordinal).ToList();

    public IReadOnlyList<AuthoredFindItemPlacement> AuthoredPlacements { get; }

    /// <summary>Base days to find out whom an item belongs to without giving it away.</summary>
    public int OriginStudyDays { get; }

    /// <summary>Location variants that are find sites.</summary>
    public IReadOnlyCollection<string> SiteVariantIds => definitions.Values.SelectMany(item => item.SiteVariantIds).Distinct(StringComparer.Ordinal).ToList();

    public FindItemDefinition? Find(string? id) => id != null && definitions.TryGetValue(id, out var definition) ? definition : null;
}

public static class FindItemDataLoader
{
    public const string DocumentType = "find-items";

    public static FindItemDefinitionSet LoadFromJson(IEnumerable<string> documents, Func<string, bool>? textExists = null)
    {
        var definitions = new List<FindItemDefinition>();
        var placements = new List<AuthoredFindItemPlacement>();
        int? originStudyDays = null;
        foreach (var json in documents ?? throw new ArgumentNullException(nameof(documents)))
        {
            var document = JObject.Parse(json);
            if ((string?)document["documentType"] != DocumentType || (int?)document["schemaVersion"] != 1)
                throw new LocationDataException($"Find item documents require documentType '{DocumentType}' and schemaVersion 1.");
            if (document["originStudyDays"] != null)
            {
                if (originStudyDays != null) throw new LocationDataException("originStudyDays is defined more than once.");
                originStudyDays = (int)document["originStudyDays"]!;
            }

            try
            {
                foreach (var item in (document["items"] as JArray ?? new JArray()).OfType<JObject>()) definitions.Add(Parse(item));
                foreach (var item in (document["authoredPlacements"] as JArray ?? new JArray()).OfType<JObject>())
                    placements.Add(new AuthoredFindItemPlacement((string?)item["locationId"] ?? "", (string?)item["itemId"] ?? "", (string?)item["ownerFactionId"]));
            }
            catch (ArgumentException ex)
            {
                throw new LocationDataException(ex.Message);
            }
        }

        FindItemDefinitionSet set;
        try { set = new FindItemDefinitionSet(definitions, placements, originStudyDays ?? 1); }
        catch (ArgumentException ex) { throw new LocationDataException(ex.Message); }
        Validate(set, textExists);
        return set;
    }

    private static FindItemDefinition Parse(JObject item)
    {
        var ownership = ((string?)item["ownership"])?.Trim().ToLowerInvariant() switch
        {
            "people" => FindItemOwnership.People,
            "nobody" => FindItemOwnership.Nobody,
            "either" => FindItemOwnership.Either,
            var other => throw new LocationDataException($"Find item '{(string?)item["id"]}' has unknown ownership '{other}'.")
        };
        return new FindItemDefinition(
            (string?)item["id"] ?? "",
            (string?)item["nameTextId"] ?? "",
            (string?)item["descriptionTextId"] ?? "",
            ownership,
            (item["siteVariantIds"] as JArray ?? new JArray()).Select(value => (string?)value ?? ""),
            (int?)item["trustOnReturn"] ?? 0,
            (int?)item["knowledgePoints"] ?? 0,
            (int?)item["analysisDays"] ?? 1);
    }

    /// <summary>
    /// Every text exists, and every find site can hold an item that belongs to a people as well as one
    /// that belongs to nobody, so the generator can always give each people one item.
    /// </summary>
    public static void Validate(FindItemDefinitionSet set, Func<string, bool>? textExists = null, Func<string, bool>? variantExists = null)
    {
        foreach (var definition in set.All)
        {
            if (textExists != null)
            {
                foreach (var textId in new[] { definition.NameTextId, definition.DescriptionTextId })
                    if (!textExists(textId)) throw new LocationDataException($"Find item '{definition.Id}': text '{textId}' does not exist.");
            }

            if (variantExists != null)
            {
                foreach (var variant in definition.SiteVariantIds)
                    if (!variantExists(variant)) throw new LocationDataException($"Find item '{definition.Id}': site variant '{variant}' does not exist.");
            }
        }

        foreach (var variant in set.SiteVariantIds)
        {
            if (!set.All.Any(item => item.FitsSite(variant) && item.CanBelongToPeople))
                throw new LocationDataException($"Find site '{variant}' holds no item that can belong to a people.");
        }

        foreach (var placement in set.AuthoredPlacements)
        {
            var definition = set.Find(placement.ItemId) ?? throw new LocationDataException($"Authored find item placement names unknown item '{placement.ItemId}'.");
            if (placement.OwnerFactionId == null ? !definition.CanBelongToNobody : !definition.CanBelongToPeople)
                throw new LocationDataException($"Authored placement of '{placement.ItemId}' gives it an owner its kind cannot have.");
        }
    }
}
}
