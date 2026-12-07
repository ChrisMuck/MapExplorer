#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>Where a find item is (core concept 4.4).</summary>
public enum FindItemStatus
{
    /// <summary>Still lying at its find site.</summary>
    AtSite,
    /// <summary>Carried by the active expedition; it only counts once it reaches the base.</summary>
    Carried,
    /// <summary>In the base's find store, waiting to be handed to the archive or taken back out.</summary>
    InStore,
    /// <summary>Handed to the archive: it is studied for Knowledge Points and gone for good.</summary>
    Archived,
    /// <summary>Given back to the people it belongs to.</summary>
    Returned,
    /// <summary>Lost with an expedition that did not come back.</summary>
    Lost
}

/// <summary>
/// A find item as world truth: what it is, who it belongs to (a faction or nobody) and where it is.
/// The generator decides owner and place with the world seed; the expedition learns the owner only by
/// a scholar, by showing it to a people, or by study in the base (KnowledgeState).
/// </summary>
public sealed class FindItemState
{
    public FindItemState(string id, string definitionId, string? ownerFactionId, string siteLocationId,
        FindItemStatus status = FindItemStatus.AtSite, int? recoveredOnDay = null)
    {
        Id = RequireText(id, nameof(id));
        DefinitionId = RequireText(definitionId, nameof(definitionId));
        OwnerFactionId = string.IsNullOrWhiteSpace(ownerFactionId) ? null : ownerFactionId!.Trim();
        SiteLocationId = RequireText(siteLocationId, nameof(siteLocationId));
        Status = status;
        RecoveredOnDay = recoveredOnDay;
    }

    public string Id { get; }
    public string DefinitionId { get; }

    /// <summary>The people it belongs to; null when it belongs to nobody.</summary>
    public string? OwnerFactionId { get; }

    public string SiteLocationId { get; }
    public FindItemStatus Status { get; private set; }
    public int? RecoveredOnDay { get; private set; }

    public bool BelongsTo(string? factionId) => OwnerFactionId != null && string.Equals(OwnerFactionId, factionId, StringComparison.Ordinal);

    public void Recover(int worldDay)
    {
        Require(FindItemStatus.AtSite, "recovered");
        Status = FindItemStatus.Carried;
        RecoveredOnDay = worldDay;
    }

    /// <summary>The expedition reached the base with it.</summary>
    public void Store()
    {
        Require(FindItemStatus.Carried, "stored");
        Status = FindItemStatus.InStore;
    }

    /// <summary>Taken out of the store onto the next expedition, to give it back.</summary>
    public void TakeAlong()
    {
        Require(FindItemStatus.InStore, "taken along");
        Status = FindItemStatus.Carried;
    }

    /// <summary>Put back into the store before the expedition sets out.</summary>
    public void PutBack()
    {
        Require(FindItemStatus.Carried, "put back");
        Status = FindItemStatus.InStore;
    }

    public void Archive()
    {
        Require(FindItemStatus.InStore, "archived");
        Status = FindItemStatus.Archived;
    }

    public void GiveBack()
    {
        Require(FindItemStatus.Carried, "given back");
        Status = FindItemStatus.Returned;
    }

    public void Lose()
    {
        Require(FindItemStatus.Carried, "lost");
        Status = FindItemStatus.Lost;
    }

    private void Require(FindItemStatus expected, string action)
    {
        if (Status != expected) throw new InvalidOperationException($"Find item '{Id}' cannot be {action} while {Status}.");
    }

    private static string RequireText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value must not be empty.", name);
        return value.Trim();
    }
}

/// <summary>
/// What the expedition knows about whom a find item belongs to. Either the owner is known (a faction or
/// nobody), or only which peoples it does not belong to, from showing it around.
/// </summary>
public sealed class KnownItemOriginState
{
    private readonly List<string> notFromFactionIds;

    public KnownItemOriginState(string itemId, bool ownerKnown, string? ownerFactionId, IEnumerable<string>? notFromFactionIds = null)
    {
        if (string.IsNullOrWhiteSpace(itemId)) throw new ArgumentException("Item id must not be empty.", nameof(itemId));
        ItemId = itemId.Trim();
        OwnerKnown = ownerKnown;
        OwnerFactionId = ownerKnown && !string.IsNullOrWhiteSpace(ownerFactionId) ? ownerFactionId!.Trim() : null;
        this.notFromFactionIds = (notFromFactionIds ?? Enumerable.Empty<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim())
            .Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToList();
    }

    public string ItemId { get; }

    /// <summary>True once the owner is known; OwnerFactionId null then means it belongs to nobody.</summary>
    public bool OwnerKnown { get; }

    public string? OwnerFactionId { get; }

    public IReadOnlyList<string> NotFromFactionIds => notFromFactionIds;

    public static KnownItemOriginState Owner(string itemId, string? ownerFactionId) => new(itemId, true, ownerFactionId);

    public KnownItemOriginState WithNotFrom(string factionId) =>
        OwnerKnown ? this : new KnownItemOriginState(ItemId, false, null, notFromFactionIds.Append(factionId));
}
}
