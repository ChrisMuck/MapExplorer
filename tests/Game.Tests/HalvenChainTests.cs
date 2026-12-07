#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// The Halven chain on the first island (step 7b, docs/beispielkette_halven.md): the places A to F with
/// the options of the first expedition. Options replace the general actions of a place, roles name the
/// peoples, flags steer what is offered and what the place text says.
/// </summary>
internal sealed class HalvenChainTests
{
    private const string Halven = "coastal-landing";
    private const string Camp = "abandoned-camp";
    private const string Cave = "drowned-cave";
    private const string Stakes = "border-warning";

    public void RunAll()
    {
        TheChainLoadsWithItsSixPlaces();
        RolesBecomeThePeoplesOfTheIsland();
        HalvenOffersOnlyTheOptionsOfTheChain();
        LeavingTheWeaponsLetsTheExpeditionIntoTheVillage();
        HelpingTheFeverOpensAmasCave();
        SneakingInWithoutTheTideClosesHalven();
        PlaceTextReplacesTheGeneralText();
        TheThoroughSearchFindsSuppliesAndTheWayDown();
        LayingDownArmsAtTheStakesBringsDaro();
        EveryPlaceOfTheIslandOpensOnFirstArrival();
    }

    // Unity opens a place's window on the first arrival only while nobody has dealt with it yet.
    // Halven starts "unapproached" as a contact site; that has to count as well.
    private static void EveryPlaceOfTheIslandOpensOnFirstArrival()
    {
        var (_, game) = At(Halven);
        foreach (var location in game.World.Locations.Where(location => location.ArchetypeId != null))
        {
            AssertTrue(LocationStateIds.Interaction.IsInitial(location.InteractionStateId),
                $"{location.Id} starts in a state that opens its window on arrival ({location.InteractionStateId})");
        }
    }

    private static void TheChainLoadsWithItsSixPlaces()
    {
        var catalog = new GameApplication().DataCatalog ?? throw new InvalidOperationException("The game data did not load.");
        var halven = catalog.Mysteries.Find("mystery-halven") ?? throw new InvalidOperationException("The Halven chain is missing.");
        AssertEqual(6, halven.Places.Count, "Places A to F");
        AssertEqual(10, halven.Knowledge.Count, "Knowledge W1 to W10");
        AssertEqual(1, halven.Places.Count(place => place.Entry), "Only Halven is known from the start");
        AssertEqual("drowned-cave", catalog.Mysteries.TargetLocationOf("lead-halven-cave"), "The cave lead points at the cave");
        AssertEqual("brenn-descent", catalog.Mysteries.TargetLocationOf("lead-halven-descent"), "The descent lead points at Brenn's descent");
        AssertTrue(catalog.Locations.Instances.All(instance => instance.Id != "marked-grave"), "The marked grave has left the island");
    }

    private static void RolesBecomeThePeoplesOfTheIsland()
    {
        var catalog = new GameApplication().DataCatalog!;
        var fever = catalog.Locations.Definitions.OutcomeTables["outcome-action-halven-help-fever"];
        var trust = fever.EffectBundles.SelectMany(bundle => bundle).Single(effect => effect.Kind == LocationEffectKind.ChangeFactionTrust);
        AssertEqual("coastal-people", trust.FactionId, "The role 'coast' is the coastal people");
        var daro = catalog.Locations.Definitions.OutcomeTables["outcome-action-halven-stakes-lay-down-arms"];
        AssertEqual("border-wardens", daro.EffectBundles.SelectMany(bundle => bundle).Single(effect => effect.Kind == LocationEffectKind.ChangeFactionTrust).FactionId,
            "The role 'wardens' is the border wardens");
    }

    private static void HalvenOffersOnlyTheOptionsOfTheChain()
    {
        var (app, game) = At(Halven);
        var interaction = app.GetLocationInteraction(game, Halven).Interaction!;
        AssertTrue(interaction.Options.All(option => option.Action.Id.StartsWith("action-halven-", StringComparison.Ordinal)),
            "Halven offers no general contact actions: " + string.Join(", ", interaction.Options.Select(option => option.Action.Id)));
        AssertTrue(interaction.FindOption("action-halven-leave-weapons")?.IsAvailable == true, "The weapons can be left at the post");
        AssertTrue(interaction.FindOption("action-halven-enter-armed")?.IsAvailable == true, "The expedition can also walk in armed");
        AssertEqual(LocationOptionHiddenReason.FlagMismatch, interaction.FindHiddenOption("action-halven-ask-brenn")?.Reason,
            "Asking about Brenn waits until the expedition is in the village");
    }

    private static void LeavingTheWeaponsLetsTheExpeditionIntoTheVillage()
    {
        var (app, game) = At(Halven);
        var trustBefore = game.FindFaction("coastal-people")!.Trust;
        var result = app.ResolveLocationAction(game, Halven, "action-halven-leave-weapons");
        AssertTrue(result.Success, "Leaving the weapons works: " + result.Error);
        AssertTrue(game.World.HasFlag("flag-halven-weapons-left"), "The world remembers it");
        AssertTrue(game.Knowledge.Evidence.Any(item => item.DefinitionId == "knowledge-halven-weapons"), "The weapon rule is known (W1)");
        AssertTrue(game.FindFaction("coastal-people")!.Trust > trustBefore, "The coastal people trust the expedition more");
        AssertTrue(game.FindFaction("coastal-people")!.HasBeenMet, "Walking into Halven means meeting the coastal people");
        AssertFalse(result.EffectTexts.Any(text => text.Contains("merkt sich", StringComparison.Ordinal)), "A flag is not read out to the player");

        var inside = app.GetLocationInteraction(game, Halven).Interaction!;
        AssertEqual(LocationOptionHiddenReason.FlagMismatch, inside.FindHiddenOption("action-halven-enter-armed")?.Reason, "Walking in armed is no longer offered");
        AssertTrue(inside.FindOption("action-halven-talk-lio")?.IsAvailable == true, "Unarmed, Lio may talk to the expedition");

        var asked = app.ResolveLocationAction(game, Halven, "action-halven-ask-brenn");
        AssertTrue(asked.Success, "Asking about Brenn works: " + asked.Error);
        AssertTrue(game.Knowledge.FindQuestion("question-halven-brenn-took") != null, "The question what Brenn took is open");
        AssertTrue(game.Knowledge.FindQuestion("question-halven-brenn-where") != null, "The question where Brenn went is open");
    }

    private static void HelpingTheFeverOpensAmasCave()
    {
        var (app, game) = At(Cave);
        var before = app.GetLocationInteraction(game, Cave).Interaction!.FindOption("action-halven-cave-ask");
        AssertTrue(before != null && !before.IsAvailable, "Ama's cave is shown, but closed to strangers");
        AssertTrue(before!.LockedReason!.Contains("Ama", StringComparison.Ordinal), "The reason names Ama: " + before.LockedReason);

        Place(game, Halven);
        AssertTrue(app.ResolveLocationAction(game, Halven, "action-halven-leave-weapons").Success, "The expedition enters Halven");
        var medicine = game.Expedition.Medicine;
        var fever = app.ResolveLocationAction(game, Halven, "action-halven-help-fever");
        AssertTrue(fever.Success, "Jorek helps the sick: " + fever.Error);
        AssertEqual(medicine - 2, game.Expedition.Medicine, "Helping costs two medicine");
        AssertTrue(game.Knowledge.FindLead("lead-halven-grey-water") != null && game.Knowledge.FindLead("lead-halven-cave") != null, "Lio names the grey water and the cave");
        AssertTrue(game.Knowledge.Evidence.Any(item => item.DefinitionId == "knowledge-halven-low-tide"), "Lio tells about the low tide (W3)");
        AssertEqual(ReputationLevel.Welcome, game.ReputationOf(game.FindFaction("coastal-people")!), "Halven welcomes the expedition");

        app.EndDay(game);
        Place(game, Cave);
        var entry = app.ResolveLocationAction(game, Cave, "action-halven-cave-ask");
        AssertTrue(entry.Success, "Ama lets the expedition in: " + entry.Error);
        AssertTrue(game.World.HasFlag("flag-halven-cave-inside"), "The expedition is inside the cave");
        var inside = app.GetLocationInteraction(game, Cave).Interaction!;
        AssertTrue(inside.FindOption("action-halven-cave-copy-sign")?.IsAvailable == true, "Inside, the scholar can copy the sign");
        AssertEqual(LocationOptionHiddenReason.FlagMismatch, inside.FindHiddenOption("action-halven-cave-sneak")?.Reason, "Nobody sneaks into a cave they stand in");
    }

    private static void SneakingInWithoutTheTideClosesHalven()
    {
        var (app, game) = At(Cave);
        var options = app.GetLocationInteraction(game, Cave).Interaction!;
        AssertEqual(LocationOptionHiddenReason.MissingKnowledge, options.FindHiddenOption("action-halven-cave-sneak-low-tide")?.Reason,
            "Without knowing the tide the safe way in is not offered");
        var caught = app.ResolveLocationAction(game, Cave, "action-halven-cave-sneak");
        AssertTrue(caught.Success, "The attempt resolves: " + caught.Error);
        AssertEqual(ReputationLevel.Hostile, game.ReputationOf(game.FindFaction("coastal-people")!), "The coastal people turn hostile");

        Place(game, Halven);
        var village = app.GetLocationInteraction(game, Halven).Interaction!;
        AssertEqual(LocationOptionHiddenReason.FlagMismatch, village.FindHiddenOption("action-halven-leave-weapons")?.Reason, "Halven is closed");
        AssertTrue(SceneFragments(app, game, Halven).Contains("frag-halven-a-closed"), "The place text says the village is closed");
    }

    private static void PlaceTextReplacesTheGeneralText()
    {
        var (app, game) = At(Halven);
        var scene = app.InspectLocation(game, Location(game, Halven).Coord).Scene!;
        AssertEqual("Halven", scene.Title, "The scene is titled with the village's name");
        var fragments = scene.Paragraphs.SelectMany(paragraph => paragraph.FragmentIds).ToList();
        AssertTrue(fragments.Contains("frag-halven-a-opening"), "Halven opens with its own words");
        AssertTrue(fragments.Contains("frag-halven-a-mara-spears"), "The scout notices the spears");
        var scout = game.Expedition.Members.First(member => member.Role == ExpeditionMemberRole.Scout).Name;
        AssertTrue(scene.Message.Contains(scout + ": „Ihre eigenen Jäger", StringComparison.Ordinal),
            "The scout who notices the spears is named after the expedition's own scout: " + scene.Message);
        AssertFalse(scene.Message.Contains("Mara", StringComparison.Ordinal), "No name from the text prototype remains");
        AssertTrue(fragments.All(id => id.StartsWith("frag-halven-", StringComparison.Ordinal) || id.StartsWith("modifier:", StringComparison.Ordinal)),
            "No general text of contact sites is mixed in: " + string.Join(", ", fragments));

        app.ResolveLocationAction(game, Halven, "action-halven-leave-weapons");
        var after = SceneFragments(app, game, Halven);
        AssertTrue(after.Contains("frag-halven-a-inside-unarmed") && !after.Contains("frag-halven-a-opening"), "Inside, the text tells of the village");
        AssertTrue(after.Contains("frag-halven-a-fever"), "The medic hears the coughing");
    }

    private static void TheThoroughSearchFindsSuppliesAndTheWayDown()
    {
        var (app, game) = At(Camp);
        var supplies = game.Expedition.Supplies;
        var search = app.ResolveLocationAction(game, Camp, "action-halven-camp-thorough-search");
        AssertTrue(search.Success, "The thorough search works: " + search.Error);
        AssertEqual(supplies + 2, game.Expedition.Supplies, "The cache holds supplies for two days");
        AssertTrue(game.Knowledge.FindLead("lead-halven-descent") != null, "The sketch leads to Brenn's descent");
        AssertTrue(game.Knowledge.Evidence.Any(item => item.DefinitionId == "knowledge-halven-rope-short"), "The diary warns of the short rope (W9)");
        AssertEqual(LocationOptionHiddenReason.FlagMismatch,
            app.GetLocationInteraction(game, Camp).Interaction!.FindHiddenOption("action-halven-camp-quick-search")?.Reason, "The camp is searched only once");
    }

    private static void LayingDownArmsAtTheStakesBringsDaro()
    {
        var (app, game) = At(Stakes);
        var wardens = game.FindFaction("border-wardens")!;
        var trust = wardens.Trust;
        var result = app.ResolveLocationAction(game, Stakes, "action-halven-stakes-lay-down-arms");
        AssertTrue(result.Success, "Waiting unarmed works: " + result.Error);
        AssertTrue(wardens.Trust > trust, "The wardens accept the word");
        AssertTrue(game.World.HasFlag("flag-halven-wardens-promise"), "The world remembers the promise");
        AssertTrue(game.Knowledge.FindLead("lead-halven-guard-post") != null, "Daro sends the expedition to the guard post");
        AssertEqual(LocationOptionHiddenReason.FlagMismatch,
            app.GetLocationInteraction(game, Stakes).Interaction!.FindHiddenOption("action-halven-stakes-go-armed")?.Reason, "After the promise nobody walks on armed");
    }

    private static (GameApplication App, GameState Game) At(string locationId)
    {
        var app = new GameApplication();
        var game = app.CreateTutorialGame();
        Place(game, locationId);
        return (app, game);
    }

    private static void Place(GameState game, string locationId)
    {
        var location = Location(game, locationId);
        game.Expedition.SetPosition(location.Coord);
        new KnowledgeService().RevealFromExpedition(game.World.Map, game.Knowledge, location.Coord);
    }

    private static SpecialLocationState Location(GameState game, string locationId) =>
        game.World.Locations.Single(location => location.Id == locationId);

    private static IReadOnlyList<string> SceneFragments(GameApplication app, GameState game, string locationId) =>
        app.InspectLocation(game, Location(game, locationId).Coord).Scene!.Paragraphs.SelectMany(paragraph => paragraph.FragmentIds).ToList();

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void AssertFalse(bool condition, string message) => AssertTrue(!condition, message);

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"{message}: expected {expected}, got {actual}.");
    }
}
