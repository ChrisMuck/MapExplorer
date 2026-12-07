#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// Reputation levels (core concept 5.3): computed from trust minus anger in bands from the game data,
/// gating conversation, offers, location options and scene text; a faction can turn hostile for good;
/// scouts who vanish in foreign territory are held and come free from "geduldet" on.
/// </summary>
internal sealed class ReputationTests
{
    private static readonly GameDataCatalog Catalog = GameDataCatalog.LoadFromDirectory(GameDataRoot())
        ?? throw new InvalidOperationException("Game-data catalog was not loaded.");

    public void RunAll()
    {
        TrustMinusAngerFallsIntoBands();
        FearDoesNotChangeTheLevel();
        PermanentHostilityOutlastsTrust();
        BandsComeFromTheGameData();
        TutorialFactionsStartAtTheirLevels();
        WardensDoNotTalkToStrangers();
        NobodyTalksWhileHostile();
        FriendsGetSuppliesForFree();
        LocationOptionWaitsForReputation();
        ReputationRequirementLoadsFromJson();
        SceneTextCanDependOnReputation();
        ScoutVanishingInTerritoryIsHeld();
        HeldScoutsComeFreeFromTolerated();
        GeneratedPeoplesRollTheirAttitude();
        ProfilesOfOneAttitudeArePickedBySeed();
    }

    /// <summary>In generated worlds no people is fixed as friend or foe: the seed decides.</summary>
    private static void GeneratedPeoplesRollTheirAttitude()
    {
        var profiles = Catalog.CrossSystem.FactionProfiles;
        AssertTrue(profiles.All.All(profile => profile.Disposition.Length > 0), "Every profile names its attitude");
        var bridge = new WorldGenBridge(factionProfiles: profiles);
        var firstPeople = new HashSet<string>(StringComparer.Ordinal);
        for (uint seed = 1; seed <= 12; seed++)
        {
            var factions = bridge.Generate(new WorldGenerationRequest { Seed = seed, Width = 24, Height = 18, FactionCount = 3 }).Factions;
            firstPeople.Add(factions.OrderBy(faction => faction.Id, StringComparer.Ordinal).First().ReactionProfileId);
        }

        AssertTrue(firstPeople.Count > 1, "The same people stands differently towards the expedition in different worlds");
    }

    /// <summary>More profiles per attitude can be added as data; the seed picks one, reproducibly.</summary>
    private static void ProfilesOfOneAttitudeArePickedBySeed()
    {
        var profiles = new FactionProfileDefinitionSet(new[]
        {
            new FactionProfileDefinition("open-traders", "Händler", disposition: "welcoming"),
            new FactionProfileDefinition("open-hosts", "Gastgeber", disposition: "welcoming"),
            new FactionProfileDefinition("silent-watch", "Wache", disposition: "neutral-cautious"),
            new FactionProfileDefinition("hidden-ones", "Verborgene", disposition: "hostile"),
            new FactionProfileDefinition("raiders", "Plünderer", disposition: "hostile")
        });
        var bridge = new WorldGenBridge(factionProfiles: profiles);
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (uint seed = 1; seed <= 16; seed++)
        {
            var request = new WorldGenerationRequest { Seed = seed, Width = 24, Height = 18, FactionCount = 3, FactionMood = "Gemischt" };
            var first = bridge.Generate(request).Factions.Select(faction => faction.ReactionProfileId).ToList();
            var again = bridge.Generate(request).Factions.Select(faction => faction.ReactionProfileId).ToList();
            AssertTrue(first.SequenceEqual(again), "Same seed, same profiles");
            AssertTrue(first.All(id => profiles.Find(id) != null), "Only profiles from the data are used");
            foreach (var id in first) used.Add(id);
        }

        AssertTrue(used.Contains("open-traders") && used.Contains("open-hosts"), "Both welcoming profiles turn up");
        AssertTrue(used.Contains("hidden-ones") && used.Contains("raiders"), "Both hostile profiles turn up");
    }

    private static void TrustMinusAngerFallsIntoBands()
    {
        var rules = ReputationRules.Default;
        AssertEqual(ReputationLevel.Hostile, rules.LevelFor(0, 20), "Up to −20 is hostile");
        AssertEqual(ReputationLevel.Stranger, rules.LevelFor(0, 19), "Above −20 is stranger");
        AssertEqual(ReputationLevel.Stranger, rules.LevelFor(9, 0), "Up to 9 is stranger");
        AssertEqual(ReputationLevel.Tolerated, rules.LevelFor(10, 0), "From 10 the expedition is tolerated");
        AssertEqual(ReputationLevel.Tolerated, rules.LevelFor(29, 0), "Up to 29 is tolerated");
        AssertEqual(ReputationLevel.Welcome, rules.LevelFor(30, 0), "From 30 the expedition is welcome");
        AssertEqual(ReputationLevel.Welcome, rules.LevelFor(80, 21), "Up to 59 is welcome");
        AssertEqual(ReputationLevel.Friend, rules.LevelFor(60, 0), "From 60 the expedition is a friend");
        AssertThrows(() => new ReputationRules(10, 5, 29, 59), "Bands must rise");
        AssertThrows(() => new ReputationRules(-20, 9, 29, 100), "The friend band must be reachable");
    }

    private static void FearDoesNotChangeTheLevel()
    {
        var calm = new FactionState("a", "A", trust: 15, fear: 0);
        var afraid = new FactionState("b", "B", trust: 15, fear: 90);
        AssertEqual(ReputationRules.Default.LevelOf(calm), ReputationRules.Default.LevelOf(afraid), "Fear acts on reactions, not on the level");
    }

    private static void PermanentHostilityOutlastsTrust()
    {
        var faction = new FactionState("wardens", "Grenzwächter", trust: 100);
        AssertEqual(ReputationLevel.Friend, ReputationRules.Default.LevelOf(faction), "Full trust makes friends");
        faction.MarkPermanentlyHostile();
        AssertEqual(ReputationLevel.Hostile, ReputationRules.Default.LevelOf(faction), "A broken promise makes them hostile for good");
        faction.Adjust(trustDelta: 50, angerDelta: -100);
        AssertEqual(ReputationLevel.Hostile, ReputationRules.Default.LevelOf(faction), "No amount of trust turns it back");
    }

    private static void BandsComeFromTheGameData()
    {
        var rules = Catalog.CrossSystem.ReputationRules;
        AssertEqual(-20, rules.HostileUpTo, "Hostile band from the data");
        AssertEqual(59, rules.WelcomeUpTo, "Welcome band from the data");
        AssertEqual(ReputationLevel.Tolerated, Catalog.CrossSystem.FactionProfiles.Find("neutral-cautious")!.TalksFrom, "Wardens talk from tolerated on");
        AssertEqual(ReputationLevel.Stranger, Catalog.CrossSystem.FactionProfiles.Find("welcoming")!.TalksFrom, "Open people talk to strangers");
        AssertTrue(ReputationRules.TryParseLevel("willkommen", out var level) && level == ReputationLevel.Welcome, "German level names are read from data");
    }

    private static void TutorialFactionsStartAtTheirLevels()
    {
        var app = new GameApplication(Catalog);
        var game = app.CreateTutorialGame();
        AssertEqual("geduldet", app.DescribeReputation(game, "coastal-people"), "The coastal people tolerate the expedition");
        AssertEqual("fremd", app.DescribeReputation(game, "border-wardens"), "The wardens see strangers");
        AssertEqual("fremd", app.DescribeReputation(game, "hidden-ones"), "The hidden ones see strangers");
    }

    private static void WardensDoNotTalkToStrangers()
    {
        var app = new GameApplication(Catalog);
        var game = app.CreateTutorialGame();
        var refused = app.OpenFactionInteraction(game, "border-wardens", game.Expedition.Position);
        AssertFalse(refused.Success, "Wardens do not talk to strangers");
        AssertTrue(refused.Error!.Contains("Mit Fremden wird hier nicht gesprochen", StringComparison.Ordinal), "The player learns why");

        game.FindFaction("border-wardens")!.Adjust(trustDelta: 20);
        AssertTrue(app.OpenFactionInteraction(game, "border-wardens", game.Expedition.Position).Success, "Once tolerated, the wardens talk");
    }

    private static void NobodyTalksWhileHostile()
    {
        var app = new GameApplication(Catalog);
        var game = app.CreateTutorialGame();
        var coastal = game.FindFaction("coastal-people")!;
        coastal.MarkPermanentlyHostile();
        var refused = app.OpenFactionInteraction(game, "coastal-people", game.Expedition.Position);
        AssertFalse(refused.Success, "Hostile people refuse to talk");
        AssertTrue(refused.Error!.Contains("nur Taten", StringComparison.Ordinal), "Only deeds can turn it");
    }

    private static void FriendsGetSuppliesForFree()
    {
        var app = new GameApplication(Catalog);
        var game = app.CreateTutorialGame();
        game.FindFaction("coastal-people")!.Adjust(trustDelta: 60);
        app.OpenFactionInteraction(game, "coastal-people", game.Expedition.Position);
        var supplies = game.ActiveFactionInteraction!.Offers.Single(offer => offer.Id == "offer-knowledge-for-supplies");
        AssertTrue(supplies.IsAvailable, "Friends may have supplies");
        AssertEqual(0, supplies.KnowledgeCost, "Friends get supplies for free");
        var medicine = game.ActiveFactionInteraction.Offers.Single(offer => offer.Id == "offer-knowledge-for-medicine");
        AssertTrue(medicine.KnowledgeCost > 0, "Offers without a free level keep their cost");
    }

    private static void LocationOptionWaitsForReputation()
    {
        var near = new LocationRequirementDefinition("req-near", LocationRequirementKind.PositionOnOrAdjacent);
        var askCave = new LocationActionDefinition("action-ask-cave", "Nach der Höhle fragen", "Um Zugang bitten.", new[]
        {
            near,
            new LocationRequirementDefinition("req-welcome", LocationRequirementKind.ReputationAtLeast, unmetReason: "Erst ab Ruf „willkommen“.",
                factionId: "coastal-people", minimumReputation: ReputationLevel.Welcome)
        });
        var service = new LocationInteractionService(new LocationInteractionDefinitionSet(
            new[] { new LocationArchetypeDefinition("test-site", new[] { askCave.Id }) },
            Array.Empty<LocationVariantDefinition>(), Array.Empty<LocationModifierDefinition>(), new[] { askCave }));
        var coord = new HexCoord(2, 2);
        var location = new SpecialLocationState("cave", LocationKind.Landmark, coord, "Höhle", LocationAnchor.Point(coord), "test-site", null);
        var expedition = new ExpeditionState(1, coord, new[] { new ExpeditionMemberState("m", "Mara", ExpeditionMemberRole.Scout) });

        var tolerated = service.BuildInteraction(location, expedition, context: Context(ReputationLevel.Tolerated)).FindOption(askCave.Id);
        AssertTrue(tolerated != null && !tolerated.IsAvailable, "Below the level the option is shown locked");
        AssertEqual("Erst ab Ruf „willkommen“.", tolerated!.LockedReason, "The locked option names the level");
        var welcome = service.BuildInteraction(location, expedition, context: Context(ReputationLevel.Welcome)).FindOption(askCave.Id);
        AssertTrue(welcome?.IsAvailable == true, "At the level the option is open");
    }

    private static void ReputationRequirementLoadsFromJson()
    {
        const string archetypes = "{\"documentType\":\"location-archetypes\",\"schemaVersion\":1,\"items\":[{\"id\":\"test-site\",\"defaultActionIds\":[\"action-json-cave\"]}]}";
        const string actions = "{\"documentType\":\"location-actions\",\"schemaVersion\":1,\"items\":[{\"id\":\"action-json-cave\",\"label\":\"Höhle\",\"description\":\"Um Zugang bitten.\"," +
            "\"hardRequirements\":[{\"kind\":\"ReputationAtLeast\",\"factionId\":\"coastal-people\",\"reputation\":\"willkommen\"}]}]}";
        var requirement = LocationDataLoader.LoadFromJson(new[] { archetypes, actions }).Definitions.Actions["action-json-cave"].HardRequirements.Single();
        AssertEqual(LocationRequirementKind.ReputationAtLeast, requirement.Kind, "The requirement kind is read");
        AssertEqual("coastal-people", requirement.FactionId, "The faction is read");
        AssertEqual(ReputationLevel.Welcome, requirement.MinimumReputation, "The level is read");
        AssertEqual("Erst ab Ruf „willkommen“.", requirement.UnmetReason, "Without an authored reason the level is named");

        const string broken = "{\"documentType\":\"location-actions\",\"schemaVersion\":1,\"items\":[{\"id\":\"action-json-cave\",\"label\":\"Höhle\",\"description\":\"x\"," +
            "\"hardRequirements\":[{\"kind\":\"ReputationAtLeast\",\"reputation\":\"willkommen\"}]}]}";
        AssertThrows<LocationDataException>(() => LocationDataLoader.LoadFromJson(new[] { archetypes, broken }), "A reputation requirement needs a faction");
    }

    private static void SceneTextCanDependOnReputation()
    {
        var fragments = "{ \"id\": \"frag-open\", \"group\": \"opening\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 80, \"textId\": \"scene.plain\" }," +
            "{ \"id\": \"frag-welcome\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 83, \"when\": { \"reputationAtLeast\": { \"faction\": \"coastal-people\", \"level\": \"willkommen\" } }, \"textId\": \"scene.welcome\" }";
        var catalog = SceneDescriptionDataLoader.LoadFromJson(new[]
        {
            "{ \"documentType\": \"scene-fragments\", \"schemaVersion\": 1, \"contentVersion\": 1, \"items\": [" + fragments + "] }",
            "{ \"documentType\": \"scene-policies\", \"schemaVersion\": 1, \"contentVersion\": 1, \"items\": [" +
            "{ \"id\": \"policy-test\", \"subjectKind\": \"location\", \"archetypeId\": \"test-archetype\", \"questionTextId\": \"scene.question\", " +
            "\"questionResolvedWhen\": { \"knownInteractionStatesAny\": [\"resolved\"] }, \"ordering\": [\"opening\", \"notice\"], " +
            "\"paragraphing\": [[\"opening\"], [\"notice\"]], \"maxFragments\": 6, \"maxPerGroup\": {} }] }",
            "{ \"documentType\": \"scene-localization\", \"schemaVersion\": 1, \"contentVersion\": 1, \"locale\": \"de\", \"fallbackLocale\": null, \"isDefault\": true, \"items\": [" +
            "{ \"id\": \"scene.plain\", \"text\": \"Ein Dorf am Strand.\" }, { \"id\": \"scene.welcome\", \"text\": \"Kinder winken euch zu.\" }, { \"id\": \"scene.question\", \"text\": \"Was nun?\" }] }"
        });
        var resolver = new SceneDescriptionResolver(catalog);
        LocationSceneView View(ReputationLevel level) => new("rep-test", SceneTrigger.Arrival, "test-archetype", "test-variant", "Halven", null, null,
            "untouched", "open", "unknown", 1, null, KnowledgeLevel.Confirmed, null, null, null,
            group: new SceneGroupView(Array.Empty<(ExpeditionMemberRole, string)>(), Array.Empty<string>(), Context(level)));

        AssertTrue(resolver.ResolveLocation(View(ReputationLevel.Welcome)).Message.Contains("Kinder winken", StringComparison.Ordinal), "Welcome visitors see the waving children");
        AssertFalse(resolver.ResolveLocation(View(ReputationLevel.Tolerated)).Message.Contains("Kinder winken", StringComparison.Ordinal), "Tolerated visitors do not");
    }

    private static void ScoutVanishingInTerritoryIsHeld()
    {
        var (game, service, _) = LoseScoutInTerritory(trust: 0, anger: 8);
        var held = game.World.MissingScouts.Single();
        AssertEqual("wardens", held.HeldByFactionId, "The scout is held by the faction whose territory it was");
        AssertTrue(held.SelfReturnDay == null, "Held scouts do not come back alone");
        AssertTrue(held.IsAliveOn(game.World.WorldDay + 100), "Held scouts do not die");
        AssertFalse(game.Events.Events.Last().Body.Contains("nicht lange", StringComparison.Ordinal), "Nobody is told a held scout cannot hold out");

        var found = new MoveExpeditionCommand(new MovementCostService(), new KnowledgeService(), null, null, null, null, service)
            .Execute(game, new HexCoord(5, 6));
        AssertEqual(0, found.FoundMissingScouts.Count, "Searching the spot does not find a held scout");
        AssertEqual(1, game.World.MissingScouts.Count, "The scout is still held");
    }

    private static void HeldScoutsComeFreeFromTolerated()
    {
        var (game, _, _) = LoseScoutInTerritory(trust: 0, anger: 8);
        var app = new GameApplication(Catalog);
        game.UseReputationRules(Catalog.CrossSystem.ReputationRules);
        var wardens = game.FindFaction("wardens")!;
        wardens.Adjust(trustDelta: 12);
        AssertEqual(ReputationLevel.Stranger, game.ReputationOf(wardens), "Still strangers");

        // The welcoming profile talks to strangers, so the conversation opens, but the wardens keep Mara.
        var opened = app.OpenFactionInteraction(game, "wardens", game.Expedition.Position);
        AssertTrue(opened.Success, "The conversation opens");
        AssertTrue(opened.Message!.Contains("Mara", StringComparison.Ordinal), "Talking reveals who they hold");
        AssertEqual("wardens", game.Knowledge.KnownMissingScouts.Single().HeldByFactionId, "The marker now names the faction");
        var refused = app.ReclaimHeldScouts(game, "wardens");
        AssertFalse(refused.Success, "Strangers do not get their scout back");
        AssertTrue(refused.Error!.Contains("geduldet", StringComparison.Ordinal), "The player learns what it takes");

        wardens.Adjust(trustDelta: 10);
        var released = app.ReclaimHeldScouts(game, "wardens");
        AssertTrue(released.Success, "Once tolerated, the scout comes free");
        AssertEqual(ExpeditionMemberStatus.Available, game.Expedition.FindMember("scout")!.Status, "The scout rejoins unhurt");
        AssertEqual(0, game.World.MissingScouts.Count, "Nobody is held any more");
        AssertEqual(0, game.Knowledge.KnownMissingScouts.Count, "The marker is gone");
        AssertTrue(released.Texts.Single().StartsWith("Mara darf gehen", StringComparison.Ordinal), "The release names the scout");
    }

    private static (GameState Game, ScoutMissionResolutionService Service, EndDayCommand EndDay) LoseScoutInTerritory(int trust, int anger)
    {
        var map = HexMapState.CreateFilled(new HexMapBounds(16, 12), TerrainType.Grassland);
        map.SetTile(map.GetTile(new HexCoord(6, 5)).WithOwner("wardens"));
        var world = new WorldState(map, random: new DeterministicRandomState(3));
        var faction = new FactionState("wardens", "Grenzwächter", FactionContactStatus.Contacted, trust, anger, reactionProfileId: "welcoming");
        var game = new GameState(world, new KnowledgeState(), new PlayerNotesState(),
            new ExpeditionState(1, new HexCoord(5, 5), new[] { new ExpeditionMemberState("scout", "Mara", ExpeditionMemberRole.Scout) }, supplies: 20),
            new BaseState(new HexCoord(0, 0)), factions: new[] { faction });
        var service = new ScoutMissionResolutionService(Catalog.CrossSystem.Evidence, Catalog.CrossSystem.FactionSignatures,
            new ScoutContentDefinitionSet(SureLoss()), Catalog.Hazards, Catalog.HazardTexts, Catalog.ScoutTexts);
        var endDay = new EndDayCommand(scoutMissionResolutionService: service);
        new SendScoutMissionCommand().Execute(game, new[] { "scout" }, ScoutDirection.East, 1, ScoutMissionFocus.Survey, ScoutMissionBehavior.Bold);
        endDay.Execute(game);
        if (game.World.MissingScouts.Count != 1) throw new InvalidOperationException("The scout was expected to go missing.");
        return (game, service, endDay);
    }

    private static List<ScoutDangerOdds> SureLoss()
    {
        var odds = new List<ScoutDangerOdds>();
        foreach (var behavior in new[] { ScoutMissionBehavior.Cautious, ScoutMissionBehavior.Balanced, ScoutMissionBehavior.Bold })
        foreach (var severity in new[] { ScoutDangerSeverity.Light, ScoutDangerSeverity.Severe })
        {
            var point = behavior == ScoutMissionBehavior.Bold && severity == ScoutDangerSeverity.Severe ? new ScoutOddsPoint(0, 0, 100) : new ScoutOddsPoint(0, 0, 0);
            odds.Add(new ScoutDangerOdds(behavior, severity, point, point));
        }

        return odds;
    }

    private static LocationRequirementContext Context(ReputationLevel coastal) =>
        new(Array.Empty<string>(), Array.Empty<string>(), new Dictionary<string, ReputationLevel> { ["coastal-people"] = coastal });

    private static string GameDataRoot()
    {
        var root = Path.Combine(Directory.GetCurrentDirectory(), "UnityHexMapView", "Assets", "StreamingAssets", "GameData");
        if (!Directory.Exists(root)) throw new InvalidOperationException("Game-data root was not found for tests.");
        return root;
    }

    private static void AssertThrows(Action action, string message) => AssertThrows<ArgumentException>(action, message);

    private static void AssertThrows<TException>(Action action, string message) where TException : Exception
    {
        try { action(); }
        catch (TException) { return; }
        throw new InvalidOperationException(message + ": expected an error.");
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message + ": expected true.");
    }

    private static void AssertFalse(bool condition, string message) => AssertTrue(!condition, message);

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}.");
    }
}
