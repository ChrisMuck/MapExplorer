#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>
/// What the expedition currently knows and carries, for knowledge- and item-gated actions
/// (core concept 3.1). Built by the application layer from <c>KnowledgeState</c> and the expedition.
/// </summary>
public sealed class LocationRequirementContext
{
    public static readonly LocationRequirementContext Empty = new(Array.Empty<string>(), Array.Empty<string>());

    public LocationRequirementContext(IEnumerable<string> knownEvidenceDefinitionIds, IEnumerable<string> carriedItemDefinitionIds,
        IReadOnlyDictionary<string, ReputationLevel>? reputations = null, IEnumerable<string>? setFlagIds = null)
    {
        SetFlagIds = new HashSet<string>(setFlagIds ?? Array.Empty<string>(), StringComparer.Ordinal);
        KnownEvidenceDefinitionIds = new HashSet<string>(knownEvidenceDefinitionIds ?? Array.Empty<string>(), StringComparer.Ordinal);
        CarriedItemDefinitionIds = new HashSet<string>(carriedItemDefinitionIds ?? Array.Empty<string>(), StringComparer.Ordinal);
        Reputations = new Dictionary<string, ReputationLevel>(
            reputations ?? new Dictionary<string, ReputationLevel>(), StringComparer.Ordinal);
    }

    /// <summary>Reputation level per faction id (core concept 5.3).</summary>
    public IReadOnlyDictionary<string, ReputationLevel> Reputations { get; }

    /// <summary>The level with a faction; a faction the game does not know counts as stranger.</summary>
    public ReputationLevel ReputationWith(string? factionId) =>
        factionId != null && Reputations.TryGetValue(factionId, out var level) ? level : ReputationLevel.Stranger;

    public IReadOnlyCollection<string> KnownEvidenceDefinitionIds { get; }

    public IReadOnlyCollection<string> CarriedItemDefinitionIds { get; }

    /// <summary>Flags set in the world by earlier decisions (core concept 4.2).</summary>
    public IReadOnlyCollection<string> SetFlagIds { get; }
}

/// <summary>An action that is not offered, with the reason it is hidden.</summary>
public sealed class LocationHiddenOption
{
    public LocationHiddenOption(LocationActionDefinition action, LocationOptionHiddenReason reason)
    {
        Action = action ?? throw new ArgumentNullException(nameof(action));
        Reason = reason;
    }

    public LocationActionDefinition Action { get; }

    public LocationOptionHiddenReason Reason { get; }
}

public sealed class LocationInteractionOption
{
    public LocationInteractionOption(
        LocationActionDefinition action,
        bool isAvailable,
        string? lockedReason,
        int rawRisk,
        LocationRiskBand riskBand,
        LocationEstimateConfidence confidence,
        IEnumerable<string>? unlockedByKnowledge = null)
    {
        Action = action ?? throw new ArgumentNullException(nameof(action));
        IsAvailable = isAvailable;
        LockedReason = lockedReason;
        RawRisk = rawRisk;
        RiskBand = riskBand;
        Confidence = confidence;
        UnlockedByKnowledge = new List<string>(unlockedByKnowledge ?? Enumerable.Empty<string>());
    }

    /// <summary>Evidence definition IDs whose knowledge unlocked this option, for "Weil ihr wisst: …".</summary>
    public IReadOnlyList<string> UnlockedByKnowledge { get; }

    public LocationActionDefinition Action { get; }

    public bool IsAvailable { get; }

    public string? LockedReason { get; }

    public int RawRisk { get; }

    public LocationRiskBand RiskBand { get; }

    public LocationEstimateConfidence Confidence { get; }

    public LocationActionCommitment Commitment => Action.Commitment;
}

public sealed class LocationInteractionModel
{
    public LocationInteractionModel(
        SpecialLocationState location,
        IEnumerable<LocationInteractionOption> options,
        LocationContentProfileDefinition? contentProfile = null,
        IEnumerable<LocationHiddenOption>? hiddenOptions = null)
    {
        Location = location ?? throw new ArgumentNullException(nameof(location));
        Options = new List<LocationInteractionOption>(options ?? throw new ArgumentNullException(nameof(options)));
        ContentProfile = contentProfile;
        HiddenOptions = new List<LocationHiddenOption>(hiddenOptions ?? Enumerable.Empty<LocationHiddenOption>());
    }

    public SpecialLocationState Location { get; }

    /// <summary>Options the player sees: available ones and ones locked only by costs or position.</summary>
    public IReadOnlyList<LocationInteractionOption> Options { get; }

    /// <summary>Options not offered because a role, knowledge, item or state is missing (core concept 3.3).</summary>
    public IReadOnlyList<LocationHiddenOption> HiddenOptions { get; }

    public LocationHiddenOption? FindHiddenOption(string actionId)
    {
        return HiddenOptions.FirstOrDefault(option => option.Action.Id == actionId);
    }

    /// <summary>Authored presentation for this location, or null when no content profile is set.</summary>
    public LocationContentProfileDefinition? ContentProfile { get; }

    public LocationInteractionOption? FindOption(string actionId)
    {
        foreach (var option in Options)
        {
            if (option.Action.Id == actionId)
            {
                return option;
            }
        }

        return null;
    }
}

public sealed class LocationInteractionService
{
    private readonly LocationInteractionDefinitionSet definitions;

    public LocationInteractionService(LocationInteractionDefinitionSet definitions)
    {
        this.definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
    }

    public LocationInteractionDefinitionSet Definitions => definitions;

    /// <summary>
    /// Resolves an action's outcome table for the given risk band into a concrete tier + effect bundle.
    /// Rules, not dice (core concept 3.2): the same action in the same band always has the same result,
    /// the tier with the highest authored weight in that band's row (the first one on a tie). Different
    /// results come from different situations (state, modifiers, faction attitude) and different actions.
    /// Returns null when the action has no outcome table (e.g. project actions). A forced tier is for
    /// tests and development scenarios.
    /// </summary>
    public LocationOutcomeResolution? ResolveOutcome(
        LocationActionDefinition action,
        LocationRiskBand band,
        LocationOutcomeTier? forcedTier = null)
    {
        if (action == null)
        {
            throw new ArgumentNullException(nameof(action));
        }

        var table = definitions.FindOutcomeTable(action.OutcomeTableId);
        if (table == null)
        {
            return null;
        }

        var tier = forcedTier ?? DeterminedTier(table.WeightsForBand(band));
        return new LocationOutcomeResolution(tier, table.EffectsForTier(tier));
    }

    private static LocationOutcomeTier DeterminedTier(IReadOnlyList<LocationOutcomeTierWeight> weights)
    {
        if (weights.Count == 0)
        {
            return LocationOutcomeTier.Success;
        }

        var determined = weights[0];
        foreach (var weight in weights)
        {
            if (weight.Weight > determined.Weight)
            {
                determined = weight;
            }
        }

        return determined.Tier;
    }

    public LocationInteractionModel BuildInteraction(
        SpecialLocationState location,
        ExpeditionState expedition,
        IReadOnlyList<FactionState>? linkedFactions = null,
        IReadOnlyList<string>? scenarioBaseActionIds = null,
        LocationRequirementContext? context = null)
    {
        context ??= LocationRequirementContext.Empty;
        if (location == null)
        {
            throw new ArgumentNullException(nameof(location));
        }

        if (expedition == null)
        {
            throw new ArgumentNullException(nameof(expedition));
        }

        var contentProfile = definitions.FindContentProfile(location.ContentProfileId);
        if (string.IsNullOrWhiteSpace(location.ArchetypeId))
        {
            return new LocationInteractionModel(location, Enumerable.Empty<LocationInteractionOption>(), contentProfile);
        }

        if (!definitions.Archetypes.TryGetValue(location.ArchetypeId, out var archetype))
        {
            return new LocationInteractionModel(location, Enumerable.Empty<LocationInteractionOption>(), contentProfile);
        }

        var activeModifiers = ActiveModifiers(location).ToList();
        var actionIds = ResolveActionIds(location, archetype, activeModifiers, scenarioBaseActionIds);
        var options = new List<LocationInteractionOption>();
        var hidden = new List<LocationHiddenOption>();

        foreach (var actionId in actionIds)
        {
            if (!definitions.Actions.TryGetValue(actionId, out var action))
            {
                continue;
            }

            // Repeat policy (§7.6): an exhausted action disappears instead of being farmed.
            if (IsRepeatExhausted(action, location))
            {
                hidden.Add(new LocationHiddenOption(action, LocationOptionHiddenReason.AlreadyResolved));
                continue;
            }

            // A missing role, knowledge, item or state hides the option (core concept 3.3). Only
            // position and costs lock a visible option, so the player learns what is needed.
            var hiddenReason = FirstHidingRequirement(action, location, expedition, activeModifiers, context);
            if (hiddenReason.HasValue)
            {
                hidden.Add(new LocationHiddenOption(action, hiddenReason.Value));
                continue;
            }

            var lockedReason = FirstLockingRequirement(action, location, expedition, activeModifiers, context)
                ?? FirstUnpayableCost(action, expedition);
            var rawRisk = CalculateRawRisk(action, location, activeModifiers, linkedFactions);
            options.Add(new LocationInteractionOption(
                action,
                string.IsNullOrWhiteSpace(lockedReason),
                lockedReason,
                rawRisk,
                ToBand(rawRisk),
                action.RiskProfile.Confidence,
                UnlockingKnowledge(action, context)));
        }

        return new LocationInteractionModel(location, options, contentProfile, hidden);
    }

    /// <summary>Whether a member can contribute their role right now: not injured, away on a scout mission, missing or dead.</summary>
    public static bool CanContributeRole(ExpeditionMemberState member)
    {
        return member.Status == ExpeditionMemberStatus.Available || member.Status == ExpeditionMemberStatus.Exhausted;
    }

    public static bool HasContributingRole(ExpeditionState expedition, ExpeditionMemberRole role)
    {
        return expedition.Members.Any(member => member.Role == role && CanContributeRole(member));
    }

    /// <summary>Repeat-policy key for consumed-action tracking (§7.6).</summary>
    public static string RepeatKey(LocationActionDefinition action, SpecialLocationState location)
    {
        return action.RepeatPolicy == LocationActionRepeatPolicy.OncePerState
            ? $"{action.Id}@{location.OperationalStateId}"
            : action.Id;
    }

    private static bool IsRepeatExhausted(LocationActionDefinition action, SpecialLocationState location)
    {
        switch (action.RepeatPolicy)
        {
            case LocationActionRepeatPolicy.OncePerLocation:
            case LocationActionRepeatPolicy.OncePerState:
                return location.HasResolvedAction(RepeatKey(action, location));
            default:
                return false;
        }
    }

    public IReadOnlyList<LocationModifierDefinition> ActiveModifiers(SpecialLocationState location)
    {
        var result = new List<LocationModifierDefinition>();
        foreach (var modifierId in location.ModifierIds)
        {
            if (definitions.Modifiers.TryGetValue(modifierId, out var modifier) && modifier.AppliesTo(location))
            {
                result.Add(modifier);
            }
        }

        return result;
    }

    private IReadOnlyList<string> ResolveActionIds(
        SpecialLocationState location,
        LocationArchetypeDefinition archetype,
        IReadOnlyList<LocationModifierDefinition> activeModifiers,
        IReadOnlyList<string>? scenarioBaseActionIds)
    {
        var usesScenarioProfile = scenarioBaseActionIds != null;
        var actionIds = new List<string>(scenarioBaseActionIds ?? archetype.DefaultActionIds);

        if (!usesScenarioProfile && !string.IsNullOrWhiteSpace(location.VariantId) && definitions.Variants.TryGetValue(location.VariantId, out var variant))
        {
            ApplySequentialLayer(actionIds, variant.AddedActionIds, variant.RemovedActionIds);
        }

        var modifierAdds = new HashSet<string>();
        var modifierRemoves = new HashSet<string>();
        foreach (var modifier in activeModifiers)
        {
            foreach (var actionId in modifier.AddedActionIds)
            {
                modifierAdds.Add(actionId);
            }

            foreach (var actionId in modifier.RemovedActionIds)
            {
                modifierRemoves.Add(actionId);
            }
        }

        foreach (var actionId in modifierAdds)
        {
            if (!modifierRemoves.Contains(actionId) && !actionIds.Contains(actionId))
            {
                actionIds.Add(actionId);
            }
        }

        foreach (var actionId in modifierRemoves)
        {
            actionIds.Remove(actionId);
        }

        return actionIds;
    }

    private static void ApplySequentialLayer(List<string> actionIds, IReadOnlyList<string> adds, IReadOnlyList<string> removes)
    {
        foreach (var actionId in removes)
        {
            actionIds.Remove(actionId);
        }

        foreach (var actionId in adds)
        {
            if (!actionIds.Contains(actionId))
            {
                actionIds.Add(actionId);
            }
        }
    }

    private static LocationOptionHiddenReason? FirstHidingRequirement(
        LocationActionDefinition action,
        SpecialLocationState location,
        ExpeditionState expedition,
        IReadOnlyList<LocationModifierDefinition> activeModifiers,
        LocationRequirementContext context)
    {
        foreach (var requirement in action.HardRequirements)
        {
            var reason = HidingReason(requirement);
            if (reason.HasValue && !IsRequirementMet(requirement, location, expedition, activeModifiers, context))
            {
                return reason;
            }
        }

        return null;
    }

    private static string? FirstLockingRequirement(
        LocationActionDefinition action,
        SpecialLocationState location,
        ExpeditionState expedition,
        IReadOnlyList<LocationModifierDefinition> activeModifiers,
        LocationRequirementContext context)
    {
        foreach (var requirement in action.HardRequirements)
        {
            if (!HidingReason(requirement).HasValue && !IsRequirementMet(requirement, location, expedition, activeModifiers, context))
            {
                return requirement.UnmetReason;
            }
        }

        return null;
    }

    /// <summary>
    /// The hiding reason for a requirement kind, or null when an unmet requirement of this kind only
    /// locks the option (position). Requirements authored as hidden until supported always hide.
    /// </summary>
    private static LocationOptionHiddenReason? HidingReason(LocationRequirementDefinition requirement)
    {
        switch (requirement.Kind)
        {
            case LocationRequirementKind.RolePresent:
                return LocationOptionHiddenReason.MissingRole;
            case LocationRequirementKind.KnowledgeKnownAny:
                return LocationOptionHiddenReason.MissingKnowledge;
            case LocationRequirementKind.ItemCarriedAny:
                return LocationOptionHiddenReason.MissingItem;
            case LocationRequirementKind.OperationalStateAny:
                return LocationOptionHiddenReason.StateMismatch;
            case LocationRequirementKind.ModifierActive:
                return LocationOptionHiddenReason.ModifierInactive;
            case LocationRequirementKind.AnchorKind:
                return LocationOptionHiddenReason.AnchorMismatch;
            case LocationRequirementKind.FlagSetAny:
            case LocationRequirementKind.FlagNotSet:
                return LocationOptionHiddenReason.FlagMismatch;
            default:
                return requirement.Disclosure == LocationRequirementDisclosure.HiddenUntilSupported
                    ? LocationOptionHiddenReason.NotYetDisclosed
                    : null;
        }
    }

    private static IReadOnlyList<string> UnlockingKnowledge(LocationActionDefinition action, LocationRequirementContext context)
    {
        return action.HardRequirements
            .Where(requirement => requirement.Kind == LocationRequirementKind.KnowledgeKnownAny)
            .SelectMany(requirement => requirement.Values)
            .Where(context.KnownEvidenceDefinitionIds.Contains)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static string? FirstUnpayableCost(LocationActionDefinition action, ExpeditionState expedition)
    {
        if (action.Commitment == LocationActionCommitment.DayOperation && expedition.MovementPoints == 0)
        {
            return "Keine Tageskapazitaet mehr. Die Expedition muss den Tag beenden, bevor sie diese Arbeit beginnen kann.";
        }

        foreach (var cost in action.Costs)
        {
            if (cost.Amount <= 0)
            {
                continue;
            }

            switch (cost.Kind)
            {
                case LocationCostKind.MovementPoints:
                    if (expedition.MovementPoints < cost.Amount)
                    {
                        return "Nicht genug Bewegungspunkte.";
                    }

                    break;
                case LocationCostKind.Supplies:
                    if (expedition.Supplies < cost.Amount)
                    {
                        return "Nicht genug Vorraete.";
                    }

                    break;
                case LocationCostKind.Medicine:
                    if (expedition.Medicine < cost.Amount)
                    {
                        return "Nicht genug Medizin.";
                    }

                    break;
                case LocationCostKind.Morale:
                    if (expedition.Morale < cost.Amount)
                    {
                        return "Nicht genug Moral.";
                    }

                    break;
            }
        }

        return null;
    }

    private static bool IsRequirementMet(
        LocationRequirementDefinition requirement,
        SpecialLocationState location,
        ExpeditionState expedition,
        IReadOnlyList<LocationModifierDefinition> activeModifiers,
        LocationRequirementContext context)
    {
        switch (requirement.Kind)
        {
            case LocationRequirementKind.OperationalStateAny:
                return requirement.Values.Contains(location.OperationalStateId);
            case LocationRequirementKind.ModifierActive:
                return activeModifiers.Any(modifier => requirement.Values.Contains(modifier.Id));
            case LocationRequirementKind.RolePresent:
                return requirement.RequiredRole.HasValue && HasContributingRole(expedition, requirement.RequiredRole.Value);
            case LocationRequirementKind.PositionOnOrAdjacent:
                return location.Anchor.Coords.Any(coord => expedition.Position == coord || expedition.Position.DistanceTo(coord) == 1);
            case LocationRequirementKind.AnchorKind:
                return requirement.RequiredAnchorKind.HasValue && location.Anchor.Kind == requirement.RequiredAnchorKind.Value;
            case LocationRequirementKind.KnowledgeKnownAny:
                return requirement.Values.Any(context.KnownEvidenceDefinitionIds.Contains);
            case LocationRequirementKind.ItemCarriedAny:
                return requirement.Values.Any(context.CarriedItemDefinitionIds.Contains);
            case LocationRequirementKind.FlagSetAny:
                return requirement.Values.Any(context.SetFlagIds.Contains);
            case LocationRequirementKind.FlagNotSet:
                return !requirement.Values.Any(context.SetFlagIds.Contains);
            case LocationRequirementKind.ReputationAtLeast:
                return requirement.MinimumReputation.HasValue && context.ReputationWith(requirement.FactionId) >= requirement.MinimumReputation.Value;
            default:
                return false;
        }
    }

    private static int CalculateRawRisk(
        LocationActionDefinition action,
        SpecialLocationState location,
        IReadOnlyList<LocationModifierDefinition> activeModifiers,
        IReadOnlyList<FactionState>? linkedFactions)
    {
        var risk = action.RiskProfile.BaseRisk;
        if (action.RiskProfile.BaseRiskByOperationalStateId.TryGetValue(location.OperationalStateId, out var stateRisk))
        {
            risk = stateRisk;
        }

        foreach (var modifier in activeModifiers)
        {
            if (modifier.RiskAdjustmentsByActionId.TryGetValue(action.Id, out var delta))
            {
                risk += delta;
            }
        }

        // Social risk (§9.4B): faction attitude drives risk for social actions rather than danger.
        if (action.SocialRisk && linkedFactions != null)
        {
            foreach (var faction in linkedFactions)
            {
                risk += Round(faction.Anger, 4) + Round(faction.Fear, 4) - Round(faction.Trust, 4);
            }
        }

        return Math.Max(0, risk);
    }

    private static int Round(int value, int divisor)
    {
        return (int)Math.Round(value / (double)divisor, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Recovery (§9.9), as a rule instead of a roll (core concept 3.2): when a member-ending effect would
    /// apply, a medic who can help spares the member; without one the effect applies. Forced value for tests.
    /// </summary>
    public LocationRecoveryOutcome ResolveRecovery(bool medicCanHelp, LocationRecoveryOutcome? forced = null)
    {
        if (forced.HasValue)
        {
            return forced.Value;
        }

        return medicCanHelp ? LocationRecoveryOutcome.Preserved : LocationRecoveryOutcome.Lost;
    }

    private static LocationRiskBand ToBand(int rawRisk)
    {
        if (rawRisk <= 0)
        {
            return LocationRiskBand.None;
        }

        if (rawRisk < 25)
        {
            return LocationRiskBand.Low;
        }

        if (rawRisk < 45)
        {
            return LocationRiskBand.Moderate;
        }

        if (rawRisk < 70)
        {
            return LocationRiskBand.High;
        }

        return LocationRiskBand.Extreme;
    }
}
}
