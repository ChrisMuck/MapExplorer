#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// Find sites and find items (core concept 4.4): the generator puts one item on every find site and
/// gives every people at least one; roles decide how an item is recovered; showing it tells whose it is;
/// giving it back earns trust; in the base it waits in the find store or goes to the archive.
/// </summary>
internal sealed class FindItemTests
{
    private static readonly GameDataCatalog Catalog = GameDataCatalog.LoadFromDirectory(GameDataRoot())
        ?? throw new InvalidOperationException("Game-data catalog was not loaded.");

    private static readonly HexCoord Base = new(2, 2);
    private static readonly HexCoord Site = new(3, 2);

    public void RunAll()
    {
        GeneratedWorldsGiveEveryPeopleAnItem();
        GeneratedOwnersDependOnTheSeed();
        TutorialIslandHasOneItemPerPeople();
        RockNicheGivesItsItemToAnyone();
        ScholarRecognizesTheOwnerAtOnce();
        ShelterWithoutEngineerCostsAnInjury();
        DisturbedEarthNeedsAScout();
        ShowingTellsWhoseItIs();
        GivingBackEarnsTrust();
        ReturnedItemsWaitInTheFindStore();
        ArchiveTurnsAnItemIntoKnowledge();
        OriginStudyKeepsTheItem();
        LostExpeditionLosesWhatItCarried();
        SnapshotsKeepItemsAndOrigins();
    }

    private static void GeneratedWorldsGiveEveryPeopleAnItem()
    {
        var app = new GameApplication(Catalog);
        for (uint seed = 1; seed <= 6; seed++)
        {
            var game = app.CreateGeneratedGame(new WorldGenerationRequest { Seed = seed, Width = 40, Height = 30, FactionCount = 3 });
            var sites = game.World.Locations.Where(location => Catalog.FindItems.SiteVariantIds.Contains(location.VariantId ?? "")).ToList();
            AssertTrue(sites.Count >= game.Factions.Count, $"Seed {seed}: at least one find site per people");
            AssertTrue(sites.All(site => game.World.FindItemAtSite(site.Id) != null), $"Seed {seed}: every find site holds an item");
            foreach (var faction in game.Factions)
                AssertTrue(game.World.FindItems.Any(item => item.BelongsTo(faction.Id)), $"Seed {seed}: {faction.Id} has an item to get back");
            foreach (var item in game.World.FindItems)
            {
                var definition = Catalog.FindItems.Find(item.DefinitionId)!;
                AssertTrue(item.OwnerFactionId == null ? definition.CanBelongToNobody : definition.CanBelongToPeople, "Owner fits the kind of item");
                AssertTrue(definition.FitsSite(game.World.Locations.Single(location => location.Id == item.SiteLocationId).VariantId), "Item fits its site");
            }
        }
    }

    private static void GeneratedOwnersDependOnTheSeed()
    {
        var app = new GameApplication(Catalog);
        string Picture(uint seed) => string.Join(";", app.CreateGeneratedGame(new WorldGenerationRequest { Seed = seed, Width = 40, Height = 30, FactionCount = 3 })
            .World.FindItems.Select(item => item.SiteLocationId + "=" + item.DefinitionId + "@" + item.OwnerFactionId));
        AssertEqual(Picture(7), Picture(7), "Same seed, same items and owners");
        AssertTrue(Enumerable.Range(8, 4).Select(seed => Picture((uint)seed)).Distinct().Count() > 1, "Other seeds, other items and owners");
    }

    private static void TutorialIslandHasOneItemPerPeople()
    {
        var game = new GameApplication(Catalog).CreateTutorialGame();
        AssertEqual(3, game.World.FindItems.Count, "The first island has three find items");
        foreach (var faction in game.Factions)
            AssertEqual(1, game.World.FindItems.Count(item => item.BelongsTo(faction.Id)), $"One item for {faction.Id}");
        foreach (var item in game.World.FindItems)
        {
            var site = game.World.Locations.Single(location => location.Id == item.SiteLocationId);
            AssertEqual("holds-item", site.OperationalStateId, "The site starts with its item");
            AssertFalse(game.World.Map.GetTile(site.Coord).IsBlocked, $"{site.Id} lies on open land");
        }
    }

    private static void RockNicheGivesItsItemToAnyone()
    {
        var (app, game, item) = Game("rock-niche", "find-item-carved-amulet", "people-a", ExpeditionMemberRole.Guard);
        var options = Options(app, game);
        AssertTrue(options.Contains("action-take-find"), "Anyone can take what lies in a niche");
        var result = app.ResolveLocationAction(game, "site", "action-take-find");
        AssertTrue(result.Success, "Taking the item works");
        AssertEqual(FindItemStatus.Carried, item.Status, "The expedition carries the item");
        AssertTrue(result.EffectTexts.Any(text => text.Contains("Geschnitztes Amulett", StringComparison.Ordinal)), "The item is named");
        AssertEqual("emptied", game.World.Locations.Single().OperationalStateId, "The site is empty now");
        AssertFalse(Options(app, game).Contains("action-take-find"), "Nothing left to take");
        AssertTrue(game.Knowledge.FindItemOrigin(item.Id) == null, "Without a scholar nobody knows whose it is");
        AssertEqual("Herkunft unbekannt", app.FindItems!.DescribeOrigin(game, item), "The player sees that the origin is open");
    }

    private static void ScholarRecognizesTheOwnerAtOnce()
    {
        var (app, game, item) = Game("rock-niche", "find-item-carved-amulet", "people-a", ExpeditionMemberRole.Scholar);
        var result = app.ResolveLocationAction(game, "site", "action-take-find");
        AssertTrue(result.EffectTexts.Any(text => text.StartsWith("Ilse erkennt das Zeichen", StringComparison.Ordinal)), "The scholar, by name, recognizes the sign");
        AssertEqual("people-a", game.Knowledge.FindItemOrigin(item.Id)!.OwnerFactionId, "The owner is known");
        AssertEqual("gehört zu Volk A", app.FindItems!.DescribeOrigin(game, item), "The player sees whose it is");
    }

    private static void ShelterWithoutEngineerCostsAnInjury()
    {
        var (app, game, item) = Game("collapsed-shelter", "find-item-signal-horn", "people-a", ExpeditionMemberRole.Guard);
        var options = Options(app, game);
        AssertFalse(options.Contains("action-shore-up-and-recover"), "Without an engineer the safe way is not offered");
        AssertTrue(options.Contains("action-dig-out-unsecured"), "Crawling in without props is possible");
        AssertTrue(app.ResolveLocationAction(game, "site", "action-dig-out-unsecured").Success, "Crawling in works");
        AssertEqual(ExpeditionMemberStatus.Injured, game.Expedition.Members.Single().Status, "Someone is hurt, as the option said");
        AssertEqual(FindItemStatus.Carried, item.Status, "The item is recovered");

        var (engineerApp, engineerGame, engineerItem) = Game("collapsed-shelter", "find-item-signal-horn", "people-a", ExpeditionMemberRole.Engineer);
        AssertTrue(Options(engineerApp, engineerGame).Contains("action-shore-up-and-recover"), "An engineer can shore it up");
        AssertTrue(engineerApp.ResolveLocationAction(engineerGame, "site", "action-shore-up-and-recover").Success, "Shoring up works");
        AssertEqual(ExpeditionMemberStatus.Available, engineerGame.Expedition.Members.Single().Status, "Nobody is hurt");
        AssertEqual(FindItemStatus.Carried, engineerItem.Status, "The item is recovered safely");
    }

    private static void DisturbedEarthNeedsAScout()
    {
        var (app, game, _) = Game("disturbed-earth", "find-item-ancestor-staff", "people-a", ExpeditionMemberRole.Guard);
        AssertFalse(Options(app, game).Contains("action-dig-up-earth"), "Without a scout nobody notices the earth");
        var (scoutApp, scoutGame, item) = Game("disturbed-earth", "find-item-ancestor-staff", "people-a", ExpeditionMemberRole.Scout);
        AssertTrue(Options(scoutApp, scoutGame).Contains("action-dig-up-earth"), "A scout notices it");
        AssertTrue(scoutApp.ResolveLocationAction(scoutGame, "site", "action-dig-up-earth").Success, "Digging works");
        AssertEqual(FindItemStatus.Carried, item.Status, "The item is recovered");
    }

    private static void ShowingTellsWhoseItIs()
    {
        var (app, game, item) = Carrying("people-a");
        Talk(app, game, "people-b");
        var notTheirs = app.ShowFindItem(game, "people-b", item.Id);
        AssertTrue(notTheirs.Success && notTheirs.Texts.Single().Contains("nicht unseres", StringComparison.Ordinal), "People B say it is not theirs");
        AssertEqual("Herkunft unbekannt, nicht von: Volk B", app.FindItems!.DescribeOrigin(game, item), "The player knows whose it is not");

        Talk(app, game, "people-a");
        var theirs = app.ShowFindItem(game, "people-a", item.Id);
        AssertTrue(theirs.Texts.Single().Contains("gehört uns", StringComparison.Ordinal), "People A recognize it");
        AssertEqual("people-a", game.Knowledge.FindItemOrigin(item.Id)!.OwnerFactionId, "The owner is known now");
        AssertEqual(FindItemStatus.Carried, item.Status, "Showing does not give it away");
    }

    private static void GivingBackEarnsTrust()
    {
        var (app, game, item) = Carrying("people-a");
        Talk(app, game, "people-b");
        var refused = app.GiveBackFindItem(game, "people-b", item.Id);
        AssertFalse(refused.Success, "People B do not take what is not theirs");
        AssertEqual(FindItemStatus.Carried, item.Status, "The expedition keeps it");

        var owner = game.FindFaction("people-a")!;
        AssertEqual(ReputationLevel.Stranger, game.ReputationOf(owner), "Strangers at first");
        Talk(app, game, "people-a");
        var returned = app.GiveBackFindItem(game, "people-a", item.Id);
        AssertTrue(returned.Success, "The owner takes it back");
        AssertEqual(FindItemStatus.Returned, item.Status, "The item is back with its people");
        AssertEqual(12, owner.Trust, "Trust grows by the item's value");
        AssertEqual(ReputationLevel.Tolerated, game.ReputationOf(owner), "One returned item turns strangers into tolerated guests");
        AssertTrue(game.Base.ArchiveEntries.Any(entry => entry.Contains("Zurückgegeben an Volk A", StringComparison.Ordinal)), "The archive remembers it");
    }

    private static void ReturnedItemsWaitInTheFindStore()
    {
        var (app, game, item) = Carrying("people-a");
        AssertTrue(app.CompleteExpedition(game).Success, "The expedition comes home");
        AssertEqual(FindItemStatus.InStore, item.Status, "The item waits in the find store");
        AssertTrue(game.Base.ArchiveEntries.Any(entry => entry.Contains("Fundkammer", StringComparison.Ordinal)), "The archive notes it");

        AssertTrue(app.TakeFindItemAlong(game, item.Id).Success, "It can be packed for the next expedition");
        AssertEqual(FindItemStatus.Carried, item.Status, "Packed");
        AssertTrue(app.PutFindItemBack(game, item.Id).Success, "And put back");
        AssertEqual(FindItemStatus.InStore, item.Status, "Back in the store");
    }

    private static void ArchiveTurnsAnItemIntoKnowledge()
    {
        var (app, game, item) = Carrying("people-a");
        app.CompleteExpedition(game);
        var before = game.Base.KnowledgePoints;
        AssertTrue(app.HandFindItemToArchive(game, item.Id).Success, "The item goes to the archive");
        AssertEqual(FindItemStatus.Archived, item.Status, "It is gone for good");
        AssertFalse(app.TakeFindItemAlong(game, item.Id).Success, "It cannot be taken along any more");
        var evaluation = game.Base.EvaluationQueue.FindItem(item.Id)!;
        AssertEqual(2, evaluation.RequiredDays, "Studying it takes the item's days");
        app.AdvanceBaseTime(game, 2);
        AssertTrue(app.EvaluateKnowledgeItem(game, item.Id).Success, "The study finishes");
        AssertEqual(before + 5, game.Base.KnowledgePoints, "It brings the item's Knowledge Points");
        AssertEqual("people-a", game.Knowledge.FindItemOrigin(item.Id)!.OwnerFactionId, "The study also tells whose it was");
    }

    private static void OriginStudyKeepsTheItem()
    {
        var (app, game, item) = Carrying("people-a");
        app.CompleteExpedition(game);
        var study = app.StudyFindItemOrigin(game, item.Id);
        AssertTrue(study.Success, "The archive can study the origin");
        AssertFalse(app.TakeFindItemAlong(game, item.Id).Success, "While studied, it stays in the base");
        app.AdvanceBaseTime(game, Catalog.FindItems.OriginStudyDays);
        var evaluationId = game.Base.EvaluationQueue.Items.Single(entry => entry.Id.EndsWith(item.Id, StringComparison.Ordinal)).Id;
        var points = game.Base.KnowledgePoints;
        AssertTrue(app.EvaluateKnowledgeItem(game, evaluationId).Success, "The study finishes");
        AssertEqual(points, game.Base.KnowledgePoints, "Finding the origin brings no points");
        AssertEqual("people-a", game.Knowledge.FindItemOrigin(item.Id)!.OwnerFactionId, "The owner is known");
        AssertEqual(FindItemStatus.InStore, item.Status, "The item is still there to give back");
        AssertTrue(app.TakeFindItemAlong(game, item.Id).Success, "Now it can go along");
    }

    private static void LostExpeditionLosesWhatItCarried()
    {
        var (app, game, item) = Carrying("people-a");
        app.FailExpedition(game, "test");
        AssertEqual(FindItemStatus.Lost, item.Status, "Items only count once they reach the base");
    }

    private static void SnapshotsKeepItemsAndOrigins()
    {
        var (app, game, item) = Carrying("people-a");
        Talk(app, game, "people-b");
        app.ShowFindItem(game, "people-b", item.Id);
        var world = WorldRuntimeSnapshot.Capture(game.World).Restore(game.World.Map, game.World.Paths, game.World.Locations);
        var restored = world.FindFindItem(item.Id)!;
        AssertEqual(FindItemStatus.Carried, restored.Status, "Status survives");
        AssertEqual("people-a", restored.OwnerFactionId, "Owner survives");
        AssertEqual("site", restored.SiteLocationId, "Site survives");
        var knowledge = KnowledgeRuntimeSnapshot.Capture(game.Knowledge).Restore();
        AssertEqual("people-b", knowledge.FindItemOrigin(item.Id)!.NotFromFactionIds.Single(), "What is known about the origin survives");
    }

    private static (GameApplication App, GameState Game, FindItemState Item) Carrying(string ownerId)
    {
        var (app, game, item) = Game("rock-niche", "find-item-carved-amulet", ownerId, ExpeditionMemberRole.Guard);
        AssertTrue(app.ResolveLocationAction(game, "site", "action-take-find").Success, "Taking the item works");
        return (app, game, item);
    }

    private static (GameApplication App, GameState Game, FindItemState Item) Game(string variant, string itemId, string? ownerId, ExpeditionMemberRole role)
    {
        var site = new SpecialLocationState("site", LocationKind.Ruin, Site, "Fundort", LocationAnchor.Point(Site), "investigation-site", variant,
            interactionStateId: "untouched", operationalStateId: "holds-item", presenceStateId: "abandoned");
        var world = new WorldState(HexMapState.CreateFilled(new HexMapBounds(8, 8), TerrainType.Grassland), locations: new[] { site },
            random: new DeterministicRandomState(5));
        var item = new FindItemState("item-1", itemId, ownerId, "site");
        world.AddFindItem(item);
        var knowledge = new KnowledgeState();
        knowledge.SetTileKnowledge(Site, KnowledgeLevel.Confirmed);
        var name = role == ExpeditionMemberRole.Scholar ? "Ilse" : "Bren";
        var game = new GameState(world, knowledge, new PlayerNotesState(),
            new ExpeditionState(1, Base, new[] { new ExpeditionMemberState("member-1", name, role) }, supplies: 12),
            new BaseState(Base),
            factions: new[]
            {
                new FactionState("people-a", "Volk A", FactionContactStatus.Contacted, reactionProfileId: "welcoming"),
                new FactionState("people-b", "Volk B", FactionContactStatus.Contacted, reactionProfileId: "welcoming")
            });
        game.UseReputationRules(Catalog.CrossSystem.ReputationRules);
        return (new GameApplication(Catalog), game, item);
    }

    private static void Talk(GameApplication app, GameState game, string factionId) =>
        AssertTrue(app.OpenFactionInteraction(game, factionId, game.Expedition.Position).Success, "The conversation with " + factionId + " opens");

    private static IReadOnlyList<string> Options(GameApplication app, GameState game)
    {
        var interaction = app.GetLocationInteraction(game, "site");
        AssertTrue(interaction.Success, "The site can be looked at: " + interaction.Error);
        return interaction.Interaction!.Options.Select(option => option.Action.Id).ToList();
    }

    private static string GameDataRoot() => Path.Combine(Directory.GetCurrentDirectory(), "UnityHexMapView", "Assets", "StreamingAssets", "GameData");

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
