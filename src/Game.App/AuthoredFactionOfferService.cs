#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

/// <summary>Resolves profile-based authored offers for one generated faction instance.</summary>
public sealed class AuthoredFactionOfferService
{
    private readonly CrossSystemDataBundle crossSystem;
    private readonly CrossSystemAuthoringBundle authoring;

    public AuthoredFactionOfferService(CrossSystemDataBundle crossSystem, CrossSystemAuthoringBundle authoring)
    {
        this.crossSystem = crossSystem ?? throw new ArgumentNullException(nameof(crossSystem));
        this.authoring = authoring ?? throw new ArgumentNullException(nameof(authoring));
    }

    /// <summary>
    /// The faction's offers at this reputation (core concept 5.3). Offers above the current level are
    /// shown locked with the level they need, so the player learns the rule; from the free level on
    /// they cost nothing.
    /// </summary>
    public IEnumerable<FactionOfferState> BuildOffers(FactionState faction, ReputationLevel reputation)
    {
        var profile = crossSystem.FactionProfiles.Find(faction.ReactionProfileId);
        if (profile == null) yield break;

        foreach (var offer in authoring.FactionOffers.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            if (!offer.EligibleProfileTags.Any(profile.Values.Contains)) continue;
            var effect = offer.Effects[0];
            var available = reputation >= offer.RequiredReputation;
            var free = offer.FreeFromReputation.HasValue && reputation >= offer.FreeFromReputation.Value;
            yield return new FactionOfferState(
                offer.Id,
                offer.Title,
                offer.Description,
                ToEffectKind(effect.Kind),
                knowledgeCost: free ? 0 : offer.KnowledgePointCost,
                supplyReward: effect.Supplies,
                repeatable: string.Equals(offer.RepeatPolicy, "repeatable", StringComparison.Ordinal),
                isAvailable: available,
                lockedReason: available ? null : $"Erst ab Ruf „{ReputationRules.Word(offer.RequiredReputation)}“.",
                medicineReward: effect.Medicine);
        }
    }

    private static FactionOfferEffectKind ToEffectKind(string kind) => kind switch
    {
        "grant-supplies" => FactionOfferEffectKind.SuppliesForKnowledge,
        "grant-medicine" => FactionOfferEffectKind.MedicineForKnowledge,
        "grant-contact-report" => FactionOfferEffectKind.ContactReport,
        "grant-access" => FactionOfferEffectKind.AccessHint,
        _ => throw new LocationDataException($"Faction offer effect '{kind}' has no runtime resolver.")
    };
}
}
