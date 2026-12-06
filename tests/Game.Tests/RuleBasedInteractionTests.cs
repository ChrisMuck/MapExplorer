#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// Rules instead of dice (core concept 3.1 to 3.3): knowledge and items unlock options, missing roles
/// hide options, and outcomes do not vary between identical situations.
/// </summary>
internal sealed class RuleBasedInteractionTests
{
    private const string Archetype = "test-site";
    private const string GiftAction = "action-test-gift";
    private const string TreatAction = "action-test-treat";
    private const string OfferAction = "action-test-offer-item";
    private const string ObserveAction = "action-test-observe";
    private const string GiftKnowledge = "evidence-test-gift-custom";
    private const string ShellItem = "finding-test-shell";

    public void RunAll()
    {
        KnowledgeGatedOptionIsHiddenUntilKnown();
        ContradictedKnowledgeNoLongerUnlocks();
        ItemGatedOptionNeedsTheItem();
        RoleOnScoutMissionDoesNotCount();
        InjuredRoleDoesNotCount();
        PositionStillLocksVisibly();
        RecoveryFollowsTheMedicRule();
        KnowledgeRequirementLoadsFromJson();
    }

    private static void KnowledgeGatedOptionIsHiddenUntilKnown()
    {
        var service = new LocationInteractionService(Definitions());
        var location = Location();
        var expedition = Expedition(location.Coord, Member(ExpeditionMemberRole.Scout));

        var unknown = service.BuildInteraction(location, expedition);
        AssertTrue(unknown.FindOption(GiftAction) == null, "Knowledge-gated option is not offered without the knowledge");
        AssertEqual(LocationOptionHiddenReason.MissingKnowledge, unknown.FindHiddenOption(GiftAction)?.Reason, "Option is hidden for missing knowledge");

        var known = service.BuildInteraction(location, expedition, context: Context(knowledge: new[] { GiftKnowledge }));
        var option = known.FindOption(GiftAction);
        AssertTrue(option != null && option.IsAvailable, "Knowledge-gated option is offered once the knowledge is known");
        AssertEqual(GiftKnowledge, option!.UnlockedByKnowledge.SingleOrDefault(), "Option names the knowledge that unlocked it");
    }

    private static void ContradictedKnowledgeNoLongerUnlocks()
    {
        var game = TutorialGameFactory.Create();
        game.Knowledge.AddEvidence(new EvidenceState("e1", GiftKnowledge, EvidenceSourceKind.LocationInspection, EvidenceKnowledgeState.Confirmed, "Gaben ehren die Toten."));
        var context = LocationRequirementContexts.FromGame(game, game.Expedition);
        AssertTrue(context.KnownEvidenceDefinitionIds.Contains(GiftKnowledge), "Confirmed evidence counts as knowledge");

        game.Knowledge.FindEvidence("e1")!.UpdateKnowledge(EvidenceKnowledgeState.Contradicted, 0);
        context = LocationRequirementContexts.FromGame(game, game.Expedition);
        AssertFalse(context.KnownEvidenceDefinitionIds.Contains(GiftKnowledge), "Contradicted evidence no longer counts as knowledge");
    }

    private static void ItemGatedOptionNeedsTheItem()
    {
        var service = new LocationInteractionService(Definitions());
        var location = Location();
        var expedition = Expedition(location.Coord, Member(ExpeditionMemberRole.Scout));

        AssertEqual(LocationOptionHiddenReason.MissingItem, service.BuildInteraction(location, expedition).FindHiddenOption(OfferAction)?.Reason,
            "Item-gated option is hidden without the item");
        var carrying = service.BuildInteraction(location, expedition, context: Context(items: new[] { ShellItem }));
        AssertTrue(carrying.FindOption(OfferAction)?.IsAvailable == true, "Item-gated option is offered while the item is carried");
    }

    private static void RoleOnScoutMissionDoesNotCount()
    {
        var service = new LocationInteractionService(Definitions());
        var location = Location();
        var present = service.BuildInteraction(location, Expedition(location.Coord, Member(ExpeditionMemberRole.Medic)));
        AssertTrue(present.FindOption(TreatAction)?.IsAvailable == true, "A present medic offers the treatment");

        var away = service.BuildInteraction(location, Expedition(location.Coord, Member(ExpeditionMemberRole.Medic, ExpeditionMemberStatus.Assigned)));
        AssertEqual(LocationOptionHiddenReason.MissingRole, away.FindHiddenOption(TreatAction)?.Reason,
            "A member away on a scout mission is missing from the group");
    }

    private static void InjuredRoleDoesNotCount()
    {
        var service = new LocationInteractionService(Definitions());
        var location = Location();
        var injured = service.BuildInteraction(location, Expedition(location.Coord, Member(ExpeditionMemberRole.Medic, ExpeditionMemberStatus.Injured)));
        AssertEqual(LocationOptionHiddenReason.MissingRole, injured.FindHiddenOption(TreatAction)?.Reason, "An injured member cannot contribute their role");

        var exhausted = service.BuildInteraction(location, Expedition(location.Coord, Member(ExpeditionMemberRole.Medic, ExpeditionMemberStatus.Exhausted)));
        AssertTrue(exhausted.FindOption(TreatAction)?.IsAvailable == true, "An exhausted member still contributes their role");
    }

    private static void PositionStillLocksVisibly()
    {
        var service = new LocationInteractionService(Definitions());
        var location = Location();
        var far = service.BuildInteraction(location, Expedition(new HexCoord(10, 10), Member(ExpeditionMemberRole.Scout)));
        var observe = far.FindOption(ObserveAction);
        AssertTrue(observe != null && !observe.IsAvailable, "An option out of reach stays visible but locked");
        AssertEqual("Zu weit entfernt.", observe!.LockedReason, "The lock explains what is needed");
    }

    private static void RecoveryFollowsTheMedicRule()
    {
        var service = new LocationInteractionService(Definitions());
        AssertEqual(LocationRecoveryOutcome.Preserved, service.ResolveRecovery(true), "A medic who can help spares the member");
        AssertEqual(LocationRecoveryOutcome.Lost, service.ResolveRecovery(false), "Without a medic the effect applies");
        AssertEqual(LocationRecoveryOutcome.PartiallyPreserved, service.ResolveRecovery(false, LocationRecoveryOutcome.PartiallyPreserved), "Forced value is honored for tests");
    }

    private static void KnowledgeRequirementLoadsFromJson()
    {
        const string archetypes = "{\"documentType\":\"location-archetypes\",\"schemaVersion\":1,\"items\":[{\"id\":\"test-site\",\"defaultActionIds\":[\"action-json-gift\"]}]}";
        const string actions = "{\"documentType\":\"location-actions\",\"schemaVersion\":1,\"items\":[{\"id\":\"action-json-gift\",\"label\":\"Gabe\",\"description\":\"Eine Gabe hinterlassen.\"," +
            "\"hardRequirements\":[{\"kind\":\"KnowledgeKnownAny\",\"values\":[\"evidence-test-gift-custom\"]},{\"kind\":\"ItemCarriedAny\",\"values\":[\"finding-test-shell\"]}]}]}";
        var bundle = LocationDataLoader.LoadFromJson(new[] { archetypes, actions });
        var action = bundle.Definitions.Actions["action-json-gift"];
        AssertEqual(LocationRequirementKind.KnowledgeKnownAny, action.HardRequirements[0].Kind, "KnowledgeKnownAny is read from JSON");
        AssertEqual(GiftKnowledge, action.HardRequirements[0].Values.Single(), "Knowledge requirement values are read from JSON");
        AssertEqual(LocationRequirementKind.ItemCarriedAny, action.HardRequirements[1].Kind, "ItemCarriedAny is read from JSON");
    }

    private static LocationInteractionDefinitionSet Definitions()
    {
        var near = new LocationRequirementDefinition("req-near", LocationRequirementKind.PositionOnOrAdjacent, unmetReason: "Zu weit entfernt.");
        var actions = new[]
        {
            new LocationActionDefinition(ObserveAction, "Beobachten", "Hinsehen.", new[] { near }),
            new LocationActionDefinition(GiftAction, "Gabe hinterlassen", "Eine Gabe für die Toten.", new[]
            {
                near,
                new LocationRequirementDefinition("req-know-gift", LocationRequirementKind.KnowledgeKnownAny, new[] { GiftKnowledge })
            }),
            new LocationActionDefinition(TreatAction, "Kranke versorgen", "Fieber behandeln.", new[]
            {
                near,
                new LocationRequirementDefinition("req-medic", LocationRequirementKind.RolePresent, requiredRole: ExpeditionMemberRole.Medic)
            }),
            new LocationActionDefinition(OfferAction, "Muschel geben", "Die Muschel überreichen.", new[]
            {
                near,
                new LocationRequirementDefinition("req-shell", LocationRequirementKind.ItemCarriedAny, new[] { ShellItem })
            })
        };
        return new LocationInteractionDefinitionSet(
            new[] { new LocationArchetypeDefinition(Archetype, actions.Select(action => action.Id)) },
            Array.Empty<LocationVariantDefinition>(),
            Array.Empty<LocationModifierDefinition>(),
            actions);
    }

    private static SpecialLocationState Location()
    {
        var coord = new HexCoord(2, 2);
        return new SpecialLocationState("test-location", LocationKind.Settlement, coord, "Halven", LocationAnchor.Point(coord), Archetype, null);
    }

    private static ExpeditionMemberState Member(ExpeditionMemberRole role, ExpeditionMemberStatus status = ExpeditionMemberStatus.Available)
    {
        return new ExpeditionMemberState("member-" + role, role.ToString(), role, status);
    }

    private static ExpeditionState Expedition(HexCoord position, params ExpeditionMemberState[] members)
    {
        return new ExpeditionState(1, position, members);
    }

    private static LocationRequirementContext Context(IEnumerable<string>? knowledge = null, IEnumerable<string>? items = null)
    {
        return new LocationRequirementContext(knowledge ?? Array.Empty<string>(), items ?? Array.Empty<string>());
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message + ": expected true.");
    }

    private static void AssertFalse(bool condition, string message)
    {
        if (condition) throw new InvalidOperationException(message + ": expected false.");
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}.");
        }
    }
}
