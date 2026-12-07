#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

/// <summary>Player-facing words for find items, from the localization with built-in fallbacks.</summary>
public sealed class FindItemTextResolver
{
    public const string Recovered = "find.recovered";
    public const string ScholarOwner = "find.scholar.owner";
    public const string ScholarNobody = "find.scholar.nobody";
    public const string ShownOwner = "find.shown.owner";
    public const string ShownNotOwner = "find.shown.not-owner";
    public const string Returned = "find.returned";
    public const string ReturnRefused = "find.return.refused";
    public const string Stored = "find.stored";
    public const string Archived = "find.archived";
    public const string Lost = "find.lost";
    public const string StudyQueued = "find.study.queued";
    public const string StudiedOwner = "find.studied.owner";
    public const string StudiedNobody = "find.studied.nobody";
    public const string OriginOwner = "find.origin.owner";
    public const string OriginNobody = "find.origin.nobody";
    public const string OriginUnknown = "find.origin.unknown";
    public const string OriginNotFrom = "find.origin.not-from";

    private static readonly Dictionary<string, string> BuiltInTexts = new(StringComparer.Ordinal)
    {
        [Recovered] = "Die Expedition birgt ein Fundstück: {item}.",
        [ScholarOwner] = "{scholar} erkennt das Zeichen darauf: Das Stück gehört zu {faction}.",
        [ScholarNobody] = "{scholar} sieht es sich genau an: Kein Volk hat sein Zeichen darauf gesetzt; es gehört niemandem mehr.",
        [ShownOwner] = "Vorgezeigt bei {faction}: „Das gehört uns.“",
        [ShownNotOwner] = "Vorgezeigt bei {faction}: „Das ist nicht unseres.“",
        [Returned] = "Zurückgegeben an {faction}: {item}. Das wird nicht vergessen.",
        [ReturnRefused] = "{faction} nehmen es nicht an: „{item} gehört uns nicht.“",
        [Stored] = "In die Fundkammer gelegt: {item}.",
        [Archived] = "Dem Archiv übergeben: {item}. Die Auswertung beginnt.",
        [Lost] = "Mit der Expedition verloren: {item}.",
        [StudyQueued] = "Das Archiv sucht nach der Herkunft: {item}.",
        [StudiedOwner] = "Die Auswertung zeigt: {item} gehört zu {faction}.",
        [StudiedNobody] = "Die Auswertung zeigt: {item} gehört keinem Volk.",
        [OriginOwner] = "gehört zu {faction}",
        [OriginNobody] = "gehört niemandem",
        [OriginUnknown] = "Herkunft unbekannt",
        [OriginNotFrom] = "Herkunft unbekannt, nicht von: {factions}"
    };

    public static readonly FindItemTextResolver BuiltIn = new(id => BuiltInTexts.TryGetValue(id, out var text) ? text : id);

    public static IReadOnlyCollection<string> AllTextIds => BuiltInTexts.Keys;

    private readonly Func<string, string> text;

    public FindItemTextResolver(Func<string, string> text)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
    }

    public string Text(string textId, params (string Key, string Value)[] values)
    {
        var result = text(textId);
        if (string.IsNullOrEmpty(result) || result == textId) result = BuiltInTexts.TryGetValue(textId, out var fallback) ? fallback : textId;
        foreach (var (key, value) in values) result = result.Replace("{" + key + "}", value, StringComparison.Ordinal);
        return result;
    }

    public string Word(string textId) => text(textId);
}

public sealed class FindItemResult
{
    private FindItemResult(bool success, IReadOnlyList<string> texts, string? error)
    {
        Success = success;
        Texts = texts;
        Error = error;
    }

    public bool Success { get; }
    public IReadOnlyList<string> Texts { get; }
    public string? Error { get; }

    public static FindItemResult Done(params string[] texts) => new(true, texts, null);
    public static FindItemResult Rejected(string error) => new(false, Array.Empty<string>(), error);
}

/// <summary>
/// Find items (core concept 4.4): recovered at find sites, shown to peoples to learn whose they are,
/// given back for trust, or kept in the base's find store and handed to the archive for Knowledge
/// Points. They only count once they reach the base.
/// </summary>
public sealed class FindItemService
{
    private const string OriginStudyPrefix = "origin-study:";

    private readonly FindItemDefinitionSet definitions;
    private readonly FindItemTextResolver texts;
    private readonly Func<string, string> resolveText;

    public FindItemService(FindItemDefinitionSet definitions, FindItemTextResolver? texts = null, Func<string, string>? resolveText = null)
    {
        this.definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
        this.texts = texts ?? FindItemTextResolver.BuiltIn;
        this.resolveText = resolveText ?? (id => id);
    }

    public FindItemDefinitionSet Definitions => definitions;

    /// <summary>The item's display name, such as "Geschnitztes Amulett".</summary>
    public string NameOf(FindItemState item)
    {
        var definition = definitions.Find(item.DefinitionId);
        return definition == null ? item.DefinitionId : resolveText(definition.NameTextId);
    }

    public string DescriptionOf(FindItemState item)
    {
        var definition = definitions.Find(item.DefinitionId);
        return definition == null ? "" : resolveText(definition.DescriptionTextId);
    }

    /// <summary>What the expedition knows about whom the item belongs to, in words.</summary>
    public string DescribeOrigin(GameState game, FindItemState item)
    {
        var known = game.Knowledge.FindItemOrigin(item.Id);
        if (known == null) return texts.Text(FindItemTextResolver.OriginUnknown);
        if (known.OwnerKnown)
        {
            return known.OwnerFactionId == null
                ? texts.Text(FindItemTextResolver.OriginNobody)
                : texts.Text(FindItemTextResolver.OriginOwner, ("faction", FactionName(game, known.OwnerFactionId)));
        }

        return known.NotFromFactionIds.Count == 0
            ? texts.Text(FindItemTextResolver.OriginUnknown)
            : texts.Text(FindItemTextResolver.OriginNotFrom, ("factions", string.Join(", ", known.NotFromFactionIds.Select(id => FactionName(game, id)))));
    }

    /// <summary>
    /// Recovers the item lying at a find site. A scholar in the group recognizes at once whom it
    /// belongs to. Called from the location effect RecoverFindItem.
    /// </summary>
    public IReadOnlyList<string> Recover(GameState game, SpecialLocationState location)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (location == null) throw new ArgumentNullException(nameof(location));
        var item = game.World.FindItemAtSite(location.Id);
        if (item == null) return Array.Empty<string>();
        item.Recover(game.World.WorldDay);
        var lines = new List<string> { texts.Text(FindItemTextResolver.Recovered, ("item", NameOf(item))) };
        var scholar = game.Expedition.Members.FirstOrDefault(member =>
            member.Role == ExpeditionMemberRole.Scholar && LocationInteractionService.CanContributeRole(member));
        if (scholar != null)
        {
            Learn(game, KnownItemOriginState.Owner(item.Id, item.OwnerFactionId));
            lines.Add(item.OwnerFactionId == null
                ? texts.Text(FindItemTextResolver.ScholarNobody, ("scholar", scholar.Name))
                : texts.Text(FindItemTextResolver.ScholarOwner, ("scholar", scholar.Name), ("faction", FactionName(game, item.OwnerFactionId))));
        }

        game.World.RecordTrace(SimulationTraceKind.KnowledgeObserved, $"Find item '{item.Id}' recovered at '{location.Id}'.", subjectIds: new[] { item.Id, location.Id });
        return lines;
    }

    /// <summary>Shows a carried item to the people in the open conversation; they say whether it is theirs.</summary>
    public FindItemResult Show(GameState game, string factionId, string itemId)
    {
        var (faction, item, error) = InConversation(game, factionId, itemId);
        if (error != null) return FindItemResult.Rejected(error);
        if (item!.BelongsTo(faction!.Id))
        {
            Learn(game, KnownItemOriginState.Owner(item.Id, faction.Id));
            return FindItemResult.Done(texts.Text(FindItemTextResolver.ShownOwner, ("faction", faction.Name), ("item", NameOf(item))));
        }

        LearnNotFrom(game, item.Id, faction.Id);
        return FindItemResult.Done(texts.Text(FindItemTextResolver.ShownNotOwner, ("faction", faction.Name), ("item", NameOf(item))));
    }

    /// <summary>Gives a carried item back to the people it belongs to; they trust the expedition more.</summary>
    public FindItemResult GiveBack(GameState game, string factionId, string itemId)
    {
        var (faction, item, error) = InConversation(game, factionId, itemId);
        if (error != null) return FindItemResult.Rejected(error);
        if (!item!.BelongsTo(faction!.Id))
        {
            LearnNotFrom(game, item.Id, faction.Id);
            return FindItemResult.Rejected(texts.Text(FindItemTextResolver.ReturnRefused, ("faction", faction.Name), ("item", NameOf(item))));
        }

        var definition = definitions.Find(item.DefinitionId);
        item.GiveBack();
        Learn(game, KnownItemOriginState.Owner(item.Id, faction.Id));
        faction.Adjust(trustDelta: definition?.TrustOnReturn ?? 0);
        var text = texts.Text(FindItemTextResolver.Returned, ("faction", faction.Name), ("item", NameOf(item)));
        game.Base.AddArchiveEntry($"Welttag {game.World.WorldDay}: {text}");
        return FindItemResult.Done(text);
    }

    /// <summary>The expedition reached the base: what it carries goes into the find store.</summary>
    public IReadOnlyList<string> StoreReturned(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var lines = new List<string>();
        foreach (var item in game.World.FindItemsWith(FindItemStatus.Carried))
        {
            item.Store();
            var text = texts.Text(FindItemTextResolver.Stored, ("item", NameOf(item)));
            game.Base.AddArchiveEntry(new ArchiveEntryState(text, ArchiveEntryKind.Bericht, "Rückkehrende Expedition", game.World.WorldDay, ArchiveReliability.Hoch));
            lines.Add(text);
        }

        return lines;
    }

    /// <summary>Items an expedition carried are lost with it; they only count once they reach the base.</summary>
    public static IReadOnlyList<FindItemState> LoseCarried(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var lost = game.World.FindItemsWith(FindItemStatus.Carried);
        foreach (var item in lost) item.Lose();
        return lost;
    }

    /// <summary>Takes an item from the find store onto the next expedition, to give it back.</summary>
    public FindItemResult TakeAlong(GameState game, string itemId)
    {
        var (item, error) = InBase(game, itemId, FindItemStatus.InStore);
        if (error != null) return FindItemResult.Rejected(error);
        if (OriginStudyQueued(game, item!.Id)) return FindItemResult.Rejected("The archive is still studying where it comes from.");
        item.TakeAlong();
        return FindItemResult.Done();
    }

    /// <summary>Puts a packed item back into the find store.</summary>
    public FindItemResult PutBack(GameState game, string itemId)
    {
        var (item, error) = InBase(game, itemId, FindItemStatus.Carried);
        if (error != null) return FindItemResult.Rejected(error);
        item!.PutBack();
        return FindItemResult.Done();
    }

    /// <summary>Hands an item to the archive: it is studied over base days for Knowledge Points and gone for good.</summary>
    public FindItemResult HandToArchive(GameState game, string itemId)
    {
        var (item, error) = InBase(game, itemId, FindItemStatus.InStore);
        if (error != null) return FindItemResult.Rejected(error);
        var definition = definitions.Find(item!.DefinitionId);
        item.Archive();
        var name = NameOf(item);
        game.Base.EvaluationQueue.Add(new EvaluationItemState(item.Id, name, "Fundkammer",
            definition?.AnalysisDays ?? 1, definition?.KnowledgePoints ?? 0, DescriptionOf(item)));
        var text = texts.Text(FindItemTextResolver.Archived, ("item", name));
        game.Base.AddArchiveEntry(new ArchiveEntryState(text, ArchiveEntryKind.Bericht, "Fundkammer", game.World.WorldDay, ArchiveReliability.Hoch));
        return FindItemResult.Done(text);
    }

    /// <summary>Lets the archive find out whom an item belongs to, without giving it away; it takes base days.</summary>
    public FindItemResult StudyOrigin(GameState game, string itemId)
    {
        var (item, error) = InBase(game, itemId, FindItemStatus.InStore);
        if (error != null) return FindItemResult.Rejected(error);
        if (game.Knowledge.FindItemOrigin(item!.Id)?.OwnerKnown == true) return FindItemResult.Rejected("Whom it belongs to is already known.");
        if (OriginStudyQueued(game, item.Id)) return FindItemResult.Rejected("The archive is already studying it.");
        var name = NameOf(item);
        var text = texts.Text(FindItemTextResolver.StudyQueued, ("item", name));
        game.Base.EvaluationQueue.Add(new EvaluationItemState(OriginStudyPrefix + item.Id, name, "Fundkammer", definitions.OriginStudyDays, 0, text));
        return FindItemResult.Done(text);
    }

    /// <summary>
    /// An evaluation finished in the base. Studying an item, whether handed to the archive or only
    /// studied for its origin, tells whom it belongs to.
    /// </summary>
    public IReadOnlyList<string> OnEvaluated(GameState game, string evaluationItemId)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (string.IsNullOrWhiteSpace(evaluationItemId)) return Array.Empty<string>();
        var itemId = evaluationItemId.StartsWith(OriginStudyPrefix, StringComparison.Ordinal)
            ? evaluationItemId.Substring(OriginStudyPrefix.Length)
            : evaluationItemId;
        var item = game.World.FindFindItem(itemId);
        if (item == null) return Array.Empty<string>();
        Learn(game, KnownItemOriginState.Owner(item.Id, item.OwnerFactionId));
        var text = item.OwnerFactionId == null
            ? texts.Text(FindItemTextResolver.StudiedNobody, ("item", NameOf(item)))
            : texts.Text(FindItemTextResolver.StudiedOwner, ("item", NameOf(item)), ("faction", FactionName(game, item.OwnerFactionId)));
        game.Base.AddArchiveEntry(new ArchiveEntryState(text, ArchiveEntryKind.Erkenntnis, "Auswertung", game.World.WorldDay, ArchiveReliability.Bestaetigt));
        return new[] { text };
    }

    /// <summary>
    /// Puts one item on every find site of a generated world. Which item and whose is rolled with the
    /// world seed; every people gets at least one item, as long as there are enough sites.
    /// </summary>
    public static IReadOnlyList<FindItemState> PlaceGenerated(WorldState world, IReadOnlyList<FactionState> factions, FindItemDefinitionSet definitions, uint seed)
    {
        if (world == null) throw new ArgumentNullException(nameof(world));
        if (definitions == null || definitions.All.Count == 0) return Array.Empty<FindItemState>();
        var siteVariants = new HashSet<string>(definitions.SiteVariantIds, StringComparer.Ordinal);
        var sites = world.Locations
            .Where(location => location.VariantId != null && siteVariants.Contains(location.VariantId) && world.FindItemAtSite(location.Id) == null)
            .OrderBy(location => location.Id, StringComparer.Ordinal)
            .ToList();
        Shuffle(sites, seed, "find-sites");
        var owners = (factions ?? Array.Empty<FactionState>()).Select(faction => faction.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();
        Shuffle(owners, seed, "find-owners");

        var used = new HashSet<string>(StringComparer.Ordinal);
        var placed = new List<FindItemState>();
        for (var index = 0; index < sites.Count; index++)
        {
            var site = sites[index];
            // The first sites go to the peoples, one each; the rest belong to whoever the seed says.
            string? owner = index < owners.Count ? owners[index]
                : owners.Count > 0 && SeededChance.Pick(seed, 2, "find-owned", site.Id) == 0 ? owners[SeededChance.Pick(seed, owners.Count, "find-owner", site.Id)] : null;
            var candidates = Candidates(definitions, site.VariantId, owner != null);
            if (candidates.Count == 0 && index >= owners.Count)
            {
                // The site only fits the other kind of item: switch owner rather than leave it empty.
                owner = owner != null ? null : owners.Count > 0 ? owners[SeededChance.Pick(seed, owners.Count, "find-owner", site.Id)] : null;
                candidates = Candidates(definitions, site.VariantId, owner != null);
            }

            if (candidates.Count == 0) continue;
            var fresh = candidates.Where(item => !used.Contains(item.Id)).ToList();
            var pool = fresh.Count > 0 ? fresh : candidates;
            var definition = pool[SeededChance.Pick(seed, pool.Count, "find-item", site.Id)];
            used.Add(definition.Id);
            var state = new FindItemState(world.RuntimeIds.Allocate("find-item"), definition.Id, owner, site.Id);
            world.AddFindItem(state);
            placed.Add(state);
        }

        return placed;
    }

    /// <summary>Lays down the hand-placed items of an authored world, such as the first island.</summary>
    public static IReadOnlyList<FindItemState> PlaceAuthored(WorldState world, IEnumerable<FactionState> factions, FindItemDefinitionSet definitions)
    {
        if (world == null) throw new ArgumentNullException(nameof(world));
        var factionIds = new HashSet<string>((factions ?? Enumerable.Empty<FactionState>()).Select(faction => faction.Id), StringComparer.Ordinal);
        var placed = new List<FindItemState>();
        foreach (var placement in definitions?.AuthoredPlacements ?? Array.Empty<AuthoredFindItemPlacement>())
        {
            if (!world.Locations.Any(location => location.Id == placement.LocationId) || world.FindItemAtSite(placement.LocationId) != null) continue;
            if (placement.OwnerFactionId != null && !factionIds.Contains(placement.OwnerFactionId)) continue;
            var state = new FindItemState(world.RuntimeIds.Allocate("find-item"), placement.ItemId, placement.OwnerFactionId, placement.LocationId);
            world.AddFindItem(state);
            placed.Add(state);
        }

        return placed;
    }

    private static List<FindItemDefinition> Candidates(FindItemDefinitionSet definitions, string? variantId, bool owned) =>
        definitions.All.Where(item => item.FitsSite(variantId) && (owned ? item.CanBelongToPeople : item.CanBelongToNobody)).ToList();

    private static void Shuffle<T>(IList<T> list, uint seed, string salt)
    {
        for (var index = list.Count - 1; index > 0; index--)
        {
            var swap = SeededChance.Pick(seed, index + 1, salt, index);
            (list[index], list[swap]) = (list[swap], list[index]);
        }
    }

    private static bool OriginStudyQueued(GameState game, string itemId)
    {
        var study = game.Base.EvaluationQueue.FindItem(OriginStudyPrefix + itemId);
        return study != null && !study.IsEvaluated;
    }

    private static void Learn(GameState game, KnownItemOriginState known) => game.Knowledge.LearnItemOrigin(known);

    private static void LearnNotFrom(GameState game, string itemId, string factionId)
    {
        var known = game.Knowledge.FindItemOrigin(itemId) ?? new KnownItemOriginState(itemId, false, null);
        game.Knowledge.LearnItemOrigin(known.WithNotFrom(factionId));
    }

    private static string FactionName(GameState game, string factionId) => game.FindFaction(factionId)?.Name ?? factionId;

    private static (FactionState? Faction, FindItemState? Item, string? Error) InConversation(GameState game, string factionId, string itemId)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var faction = game.FindFaction(factionId);
        if (faction == null) return (null, null, "Unknown faction.");
        if (game.Expedition.Status != ExpeditionStatus.Active) return (null, null, "Expedition is not active.");
        if (game.ActiveFactionInteraction?.FactionId != faction.Id) return (null, null, "The expedition is not talking to this faction.");
        var item = game.World.FindFindItem(itemId);
        if (item == null || item.Status != FindItemStatus.Carried) return (null, null, "The expedition does not carry this item.");
        return (faction, item, null);
    }

    private static (FindItemState? Item, string? Error) InBase(GameState game, string itemId, FindItemStatus required)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (game.Expedition.Status == ExpeditionStatus.Active) return (null, "Only in the base, between expeditions.");
        var item = game.World.FindFindItem(itemId);
        if (item == null || item.Status != required) return (null, required == FindItemStatus.InStore ? "The item is not in the find store." : "The item is not packed.");
        return (item, null);
    }
}
}
