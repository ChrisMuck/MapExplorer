#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;
using Newtonsoft.Json.Linq;

/// <summary>
/// Building blocks of the mysteries (core concept 4.2): flags in the world, leads and open questions in
/// the knowledge, flag requirements and scene conditions, and the mystery documents that declare them.
/// </summary>
internal sealed class MysteryBuildingBlockTests
{
    private const string Flag = "test-niche-emptied";
    private const string LeadId = "lead-test-to-camp";
    private const string QuestionId = "question-test-owner";
    private const string AnswerEvidence = "evidence-old-structure";
    private static readonly HexCoord Base = new(2, 2);
    private static readonly HexCoord Site = new(3, 2);
    private static readonly HexCoord Camp = new(9, 7);

    public void RunAll()
    {
        FlagsAreWorldTruthAndSurviveSnapshots();
        LeadsAndQuestionsSurviveSnapshots();
        FlagRequirementsHideOptions();
        FlagRequirementsLoadFromJson();
        SceneConditionsReadFlags();
        MysteryDocumentsAreChecked();
        MysteriesAreCheckedAgainstTheContent();
        ContentWithoutMysteriesMayNotUseFlagsOrLeads();
        LocationEffectsSetFlagsGiveLeadsAndRaiseQuestions();
        LeadAreaHoldsTheTargetAndDependsOnTheSeed();
        WalkingToTheTargetFollowsTheLead();
    }

    private static void FlagsAreWorldTruthAndSurviveSnapshots()
    {
        var world = new WorldState(HexMapState.CreateFilled(new HexMapBounds(4, 4), TerrainType.Grassland));
        AssertTrue(world.SetFlag(new WorldFlagState("guard-warned", 3, "bridge")), "A new flag is set");
        AssertFalse(world.SetFlag(new WorldFlagState("guard-warned", 5)), "Setting a flag again keeps the first one");
        AssertEqual(3, world.FindFlag("guard-warned")!.SetOnDay, "The flag keeps the day it was first set");

        var restored = WorldRuntimeSnapshot.Capture(world).Restore(world.Map);
        AssertTrue(restored.HasFlag("guard-warned"), "Flags survive the snapshot");
        AssertEqual("bridge", restored.FindFlag("guard-warned")!.SourceId, "The source survives the snapshot");

        AssertTrue(world.ClearFlag("guard-warned"), "A set flag can be cleared");
        AssertFalse(world.HasFlag("guard-warned"), "A cleared flag is gone");
        AssertFalse(world.ClearFlag("guard-warned"), "Clearing a missing flag changes nothing");
    }

    private static void LeadsAndQuestionsSurviveSnapshots()
    {
        var knowledge = new KnowledgeState();
        knowledge.LearnLead(new KnownLeadState("lead-a", "mystery-a", new HexCoord(4, 5), 2, 3));
        knowledge.LearnLead(new KnownLeadState("lead-b", "mystery-a", new HexCoord(1, 1), 3, 4));
        knowledge.LearnLead(knowledge.FindLead("lead-a")!.Follow(6));
        AssertTrue(knowledge.RaiseQuestion(new OpenQuestionState("question-a", "mystery-a", 2)), "A question is raised");
        AssertFalse(knowledge.RaiseQuestion(new OpenQuestionState("question-a", "mystery-a", 7)), "A question is raised only once");
        AssertEqual("lead-a", knowledge.KnownLeads[0].Id, "Following a lead keeps its place in the list");

        var snapshot = KnowledgeRuntimeSnapshot.Capture(knowledge);
        AssertEqual(6, snapshot.SchemaVersion, "Knowledge snapshots are schema 6");
        var restored = snapshot.Restore();
        var lead = restored.FindLead("lead-a")!;
        AssertTrue(lead.Followed && lead.FollowedOnDay == 6, "A followed lead stays followed");
        AssertEqual(new HexCoord(4, 5), lead.AreaCenter, "The lead area survives the snapshot");
        AssertFalse(restored.FindLead("lead-b")!.Followed, "An open lead stays open");
        AssertEqual(2, restored.FindQuestion("question-a")!.RaisedOnDay, "The question survives the snapshot");

        var older = KnowledgeRuntimeSnapshot.Capture(new KnowledgeState());
        older.SchemaVersion = 5;
        older.KnownLeads = null!;
        older.OpenQuestions = null!;
        AssertEqual(0, older.Restore().KnownLeads.Count, "A schema 5 snapshot without leads still loads");
    }

    private static void FlagRequirementsHideOptions()
    {
        var near = new LocationRequirementDefinition("req-near", LocationRequirementKind.PositionOnOrAdjacent, unmetReason: "Zu weit entfernt.");
        var actions = new[]
        {
            new LocationActionDefinition("action-after", "Nachfragen", "Nach dem Gewarnten fragen.", new[]
            {
                near, new LocationRequirementDefinition("req-flag", LocationRequirementKind.FlagSetAny, new[] { "guard-warned" })
            }),
            new LocationActionDefinition("action-before", "Warnen", "Den Wächter warnen.", new[]
            {
                near, new LocationRequirementDefinition("req-no-flag", LocationRequirementKind.FlagNotSet, new[] { "guard-warned" })
            })
        };
        var definitions = new LocationInteractionDefinitionSet(
            new[] { new LocationArchetypeDefinition("test-site", actions.Select(action => action.Id)) },
            Array.Empty<LocationVariantDefinition>(), Array.Empty<LocationModifierDefinition>(), actions);
        var service = new LocationInteractionService(definitions);
        var coord = new HexCoord(2, 2);
        var location = new SpecialLocationState("bridge", LocationKind.Settlement, coord, "Brücke", LocationAnchor.Point(coord), "test-site", null);
        var expedition = new ExpeditionState(1, coord, new[] { new ExpeditionMemberState("m", "Bren", ExpeditionMemberRole.Guard) });

        var before = service.BuildInteraction(location, expedition, context: new LocationRequirementContext(Array.Empty<string>(), Array.Empty<string>()));
        AssertTrue(before.FindOption("action-before")?.IsAvailable == true, "Without the flag the earlier option is offered");
        AssertEqual(LocationOptionHiddenReason.FlagMismatch, before.FindHiddenOption("action-after")?.Reason, "Without the flag the later option is hidden");

        var after = service.BuildInteraction(location, expedition,
            context: new LocationRequirementContext(Array.Empty<string>(), Array.Empty<string>(), setFlagIds: new[] { "guard-warned" }));
        AssertTrue(after.FindOption("action-after")?.IsAvailable == true, "With the flag the later option is offered");
        AssertEqual(LocationOptionHiddenReason.FlagMismatch, after.FindHiddenOption("action-before")?.Reason, "With the flag the earlier option is hidden");

        var game = TutorialGameFactory.Create();
        game.World.SetFlag(new WorldFlagState("guard-warned", 1));
        AssertTrue(LocationRequirementContexts.FromGame(game, game.Expedition).SetFlagIds.Contains("guard-warned"), "The game context carries the world's flags");
    }

    private static void FlagRequirementsLoadFromJson()
    {
        const string archetypes = "{\"documentType\":\"location-archetypes\",\"schemaVersion\":1,\"items\":[{\"id\":\"test-site\",\"defaultActionIds\":[\"action-json-warn\"]}]}";
        const string actions = "{\"documentType\":\"location-actions\",\"schemaVersion\":1,\"items\":[{\"id\":\"action-json-warn\",\"label\":\"Warnen\",\"description\":\"Den Wächter warnen.\"," +
            "\"hardRequirements\":[{\"kind\":\"FlagNotSet\",\"values\":[\"guard-warned\"]},{\"kind\":\"FlagSetAny\",\"values\":[\"bridge-seen\"]}]}]}";
        var action = LocationDataLoader.LoadFromJson(new[] { archetypes, actions }).Definitions.Actions["action-json-warn"];
        AssertEqual(LocationRequirementKind.FlagNotSet, action.HardRequirements[0].Kind, "FlagNotSet is read from JSON");
        AssertEqual(LocationRequirementKind.FlagSetAny, action.HardRequirements[1].Kind, "FlagSetAny is read from JSON");
        AssertEqual("bridge-seen", action.HardRequirements[1].Values.Single(), "Flag requirement values are read from JSON");
    }

    private static void SceneConditionsReadFlags()
    {
        var condition = new SceneFragmentConditionDefinition(JObject.Parse("{\"flagsSetAny\":[\"a\",\"b\"],\"flagsNotSetAll\":[\"c\"]}"));
        AssertEqual(2, condition.FlagsSetAny.Count, "flagsSetAny is read");
        AssertEqual("c", condition.FlagsNotSetAll.Single(), "flagsNotSetAll is read");
        AssertTrue(condition.UsesGroupConditions, "Flag conditions only belong to location scenes");
        ExpectFailure(() => new SceneFragmentConditionDefinition(JObject.Parse("{\"flagsSetAny\":[\"a\"],\"flagsNotSetAll\":[\"a\"]}")),
            "set and not set", "A flag cannot be required set and not set at once");
    }

    private static void MysteryDocumentsAreChecked()
    {
        var set = MysteryDataLoader.LoadFromJson(new[] { MysteryJson() });
        AssertEqual(Flag, set.FlagIds.Single(), "The flag is declared");
        AssertEqual("mystery-test", set.FindLead(LeadId)!.Value.Mystery.Id, "The lead belongs to its mystery");
        AssertEqual(3, set.FindLead(LeadId)!.Value.Lead.Radius, "The lead radius is read");
        AssertEqual(AnswerEvidence, set.FindQuestion(QuestionId)!.Value.Question.AnsweredByKnowledgeAny.Single(), "The answering evidence is read");

        ExpectFailure(() => MysteryDataLoader.LoadFromJson(new[] { MysteryJson(), MysteryJson().Replace("\"mystery-test\"", "\"mystery-other\"") }),
            "declared twice", "A flag is declared by one mystery only");
        ExpectFailure(() => MysteryDataLoader.LoadFromJson(new[] { MysteryJson().Replace("\"radius\": 3", "\"radius\": 0") }),
            "vague", "A lead is never exact");
        ExpectFailure(() => MysteryDataLoader.LoadFromJson(new[] { MysteryJson().Replace("[\"" + AnswerEvidence + "\"]", "[]") }),
            "answers it", "A question needs evidence that answers it");
        ExpectFailure(() => MysteryDataLoader.LoadFromJson(new[] { MysteryJson() }, textId => textId != "mystery.test.lead"),
            "does not exist", "Mystery texts must exist");
        ExpectFailure(() => MysteryDataLoader.LoadFromJson(new[] { MysteryJson().Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2") }),
            "schemaVersion 1", "The schema version is checked");
    }

    private static void MysteriesAreCheckedAgainstTheContent()
    {
        var catalog = GameDataCatalog.LoadFromDirectory(GameDataRoot()) ?? throw new InvalidOperationException("Game-data catalog was not loaded.");
        AssertTrue(catalog.Mysteries.Find("mystery-halven") != null, "The first island carries the Halven chain");
        MysteryDataLoader.ValidateAgainstContent(catalog.Mysteries, catalog.Locations, catalog.CrossSystem, catalog.Scenes);

        // The test mystery sits beside the Halven chain, at a place the chain does not use.
        var halven = File.ReadAllText(Path.Combine(GameDataRoot(), "Mysteries", "halven.json"));
        void Check(string mystery) => MysteryDataLoader.ValidateAgainstContent(MysteryDataLoader.LoadFromJson(new[] { halven, mystery }),
            catalog.Locations, catalog.CrossSystem, catalog.Scenes);
        var beside = MysteryJson().Replace("\"abandoned-camp\"", "\"sealed-gate\"");
        ExpectFailure(() => Check(beside), "never set", "A declared flag that no effect sets is rejected");

        var withoutFlag = beside.Replace("\"flags\": [\"" + Flag + "\"]", "\"flags\": []");
        Check(withoutFlag);
        ExpectFailure(() => Check(withoutFlag.Replace("\"sealed-gate\"", "\"flying-island\"")), "unknown location", "A place is an existing location");
        ExpectFailure(() => Check(withoutFlag.Replace("\"entry\": true", "\"entry\": false")), "no lead", "A place that is no entry needs a lead to it");
        ExpectFailure(() => Check(withoutFlag.Replace(AnswerEvidence, "evidence-made-up")), "unknown evidence", "A question is answered by existing evidence");
        ExpectFailure(() => MysteryDataLoader.ValidateAgainstContent(MysteryDataLoader.LoadFromJson(new[] { withoutFlag }),
            catalog.Locations, catalog.CrossSystem, catalog.Scenes), "no mystery declares", "Flags the shipped options set must be declared");
    }

    private static void ContentWithoutMysteriesMayNotUseFlagsOrLeads()
    {
        var root = CopyGameData(withMystery: false);
        try
        {
            ExpectFailure(() => GameDataCatalog.LoadFromDirectory(root), "no mystery declares", "An effect may only set a declared flag");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void LocationEffectsSetFlagsGiveLeadsAndRaiseQuestions()
    {
        WithMysteryCatalog(catalog =>
        {
            AssertEqual(1, catalog.Mysteries.All.Count, "The mystery document loads with the catalog");
            var (app, game) = Game(catalog, seed: 5);
            AssertTrue(app.Mysteries != null, "The application offers the mystery service");
            var result = app.ResolveLocationAction(game, "site", "action-take-find");
            AssertTrue(result.Success, "Taking the find works: " + result.Error);

            var flag = game.World.FindFlag(Flag);
            AssertTrue(flag != null && flag.SourceId == "site" && flag.SetOnDay == game.World.WorldDay, "The effect sets the flag with its source and day");
            var lead = game.Knowledge.FindLead(LeadId);
            AssertTrue(lead != null && !lead.Followed && lead.MysteryId == "mystery-test", "The effect gives the lead");
            AssertTrue(result.EffectTexts.Contains("Eine Spur: Rauch steigt im Osten auf."), "The player reads the lead in its own words");
            AssertTrue(result.EffectTexts.Contains("Eine offene Frage: Wem gehörte das Stück?"), "The player reads the question in its own words");
            AssertTrue(game.Base.Archive.Any(entry => entry.Title == "Rauch steigt im Osten auf." && entry.Source == "Spur"), "The lead is noted in the archive");
            AssertTrue(game.Knowledge.FindQuestion(QuestionId) != null, "The effect raises the question");
            AssertFalse(app.Mysteries!.IsAnswered(game, QuestionId), "The question is open without the evidence");

            game.Knowledge.AddEvidence(new EvidenceState("e-answer", AnswerEvidence, EvidenceSourceKind.LocationInspection, EvidenceKnowledgeState.Reported, "Alte Mauern."));
            AssertTrue(app.Mysteries.IsAnswered(game, QuestionId), "Known evidence answers the question");
            game.Knowledge.FindEvidence("e-answer")!.UpdateKnowledge(EvidenceKnowledgeState.Contradicted, 0);
            AssertFalse(app.Mysteries.IsAnswered(game, QuestionId), "Contradicted evidence answers nothing");

            AssertEqual(0, app.Mysteries.AddLead(game, LeadId).Count, "A known lead is not given twice");
            AssertEqual(0, app.Mysteries.RaiseQuestion(game, QuestionId).Count, "A raised question is not raised twice");
            AssertEqual("Ein Test", app.Mysteries.DescribeMystery("mystery-test"), "The mystery has its title");
        });
    }

    private static void LeadAreaHoldsTheTargetAndDependsOnTheSeed()
    {
        WithMysteryCatalog(catalog =>
        {
            var centers = new HashSet<HexCoord>();
            for (uint seed = 1; seed <= 12; seed++)
            {
                var (app, game) = Game(catalog, seed);
                app.Mysteries!.AddLead(game, LeadId);
                var lead = game.Knowledge.FindLead(LeadId)!;
                AssertTrue(lead.AreaCenter.DistanceTo(Camp) <= lead.AreaRadius - 1, "The target lies well inside the lead area (seed " + seed + ")");
                centers.Add(lead.AreaCenter);

                var (_, again) = Game(catalog, seed);
                app.Mysteries.AddLead(again, LeadId);
                AssertEqual(lead.AreaCenter, again.Knowledge.FindLead(LeadId)!.AreaCenter, "The same seed gives the same area");
            }

            AssertTrue(centers.Count > 1, "The area is not always centred on the target");
        });
    }

    private static void WalkingToTheTargetFollowsTheLead()
    {
        WithMysteryCatalog(catalog =>
        {
            var (app, game) = Game(catalog, seed: 5);
            app.Mysteries!.AddLead(game, LeadId);
            var camp = game.World.Locations.Single(location => location.Id == "abandoned-camp");
            AssertFalse(camp.IsDiscovered, "The camp is not known before the lead is followed");

            game.Expedition.SetPosition(new HexCoord(Camp.Q - 3, Camp.R));
            var first = app.MoveExpedition(game, new HexCoord(Camp.Q - 2, Camp.R));
            AssertTrue(first.Success && first.FollowedLeads.Count == 0, "Two steps away the lead is not yet followed");
            var second = app.MoveExpedition(game, new HexCoord(Camp.Q - 1, Camp.R));
            AssertTrue(second.Success, "The second step works: " + second.Error);
            AssertEqual("Der Spur gefolgt: Altes Lager liegt vor der Expedition.", second.FollowedLeads.SingleOrDefault(), "Next to the place the lead is followed");
            AssertTrue(game.Knowledge.FindLead(LeadId)!.Followed, "The lead counts as followed");
            AssertTrue(camp.IsDiscovered, "The place is now a known location");
            AssertTrue(game.Knowledge.FindLocationCondition("abandoned-camp") != null, "Its condition is observed");
        });
    }

    private static (GameApplication App, GameState Game) Game(GameDataCatalog catalog, uint seed)
    {
        var site = new SpecialLocationState("site", LocationKind.Ruin, Site, "Fundort", LocationAnchor.Point(Site), "investigation-site", "rock-niche",
            interactionStateId: "untouched", operationalStateId: "holds-item", presenceStateId: "abandoned");
        var camp = new SpecialLocationState("abandoned-camp", LocationKind.Ruin, Camp, "Altes Lager", LocationAnchor.Point(Camp), "investigation-site", "rock-niche",
            interactionStateId: "untouched", operationalStateId: "holds-item", presenceStateId: "abandoned");
        var world = new WorldState(HexMapState.CreateFilled(new HexMapBounds(14, 12), TerrainType.Grassland), locations: new[] { site, camp },
            random: new DeterministicRandomState(seed));
        world.AddFindItem(new FindItemState("item-1", "find-item-carved-amulet", null, "site"));
        var knowledge = new KnowledgeState();
        knowledge.SetTileKnowledge(Site, KnowledgeLevel.Confirmed);
        var game = new GameState(world, knowledge, new PlayerNotesState(),
            new ExpeditionState(1, Base, new[] { new ExpeditionMemberState("member-1", "Bren", ExpeditionMemberRole.Guard) }, supplies: 12),
            new BaseState(Base));
        game.UseReputationRules(catalog.CrossSystem.ReputationRules);
        return (new GameApplication(catalog), game);
    }

    private static string MysteryJson() => @"{
  ""documentType"": ""mystery"",
  ""schemaVersion"": 1,
  ""id"": ""mystery-test"",
  ""titleTextId"": ""mystery.test.title"",
  ""flags"": [""" + Flag + @"""],
  ""questions"": [{ ""id"": """ + QuestionId + @""", ""textId"": ""mystery.test.question"", ""answeredByKnowledgeAny"": [""" + AnswerEvidence + @"""] }],
  ""leads"": [{ ""id"": """ + LeadId + @""", ""textId"": ""mystery.test.lead"", ""targetPlaceId"": ""place-camp"", ""radius"": 3 }],
  ""places"": [{ ""id"": ""place-camp"", ""locationId"": ""abandoned-camp"", ""entry"": true,
    ""options"": [{ ""id"": ""action-test-camp-look"", ""label"": ""Umsehen"", ""description"": ""Sich im Lager umsehen."",
      ""effects"": [{ ""kind"": ""Narrate"", ""text"": ""Nichts rührt sich."" }] }] }]
}";

    private static void WithMysteryCatalog(Action<GameDataCatalog> test)
    {
        var root = CopyGameData(withMystery: true);
        try
        {
            test(GameDataCatalog.LoadFromDirectory(root) ?? throw new InvalidOperationException("The test catalog was not loaded."));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// A copy of the game data whose take-find outcome sets a flag, gives a lead and raises a question;
    /// with or without the mystery document that declares them.
    /// </summary>
    private static string CopyGameData(bool withMystery)
    {
        var source = GameDataRoot();
        var target = Path.Combine(Path.GetTempPath(), "maptest-mystery-" + Guid.NewGuid().ToString("N"));
        foreach (var sourcePath in Directory.EnumerateFiles(source, "*.json", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, sourcePath);
            if (string.Equals(relative, "game-data-manifest.json", StringComparison.OrdinalIgnoreCase)) continue;
            // The shipped mysteries stay behind; the copy carries only the test mystery.
            if (relative.StartsWith("Mysteries", StringComparison.OrdinalIgnoreCase)) continue;
            var targetPath = Path.Combine(target, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            File.Copy(sourcePath, targetPath);
        }

        var tablesPath = Path.Combine(target, "Locations", "OutcomeTables", "outcome-tables.json");
        var tables = JObject.Parse(File.ReadAllText(tablesPath));
        var takeFind = tables["items"]!.OfType<JObject>().Single(item => (string?)item["id"] == "outcome-take-find");
        var success = (JArray)takeFind["effectBundles"]!["Success"]!;
        success.Add(JObject.Parse("{\"kind\":\"SetFlag\",\"referenceId\":\"" + Flag + "\",\"text\":\"Die Nische ist leer.\"}"));
        success.Add(JObject.Parse("{\"kind\":\"AddLead\",\"referenceId\":\"" + LeadId + "\",\"text\":\"Eine Spur.\"}"));
        success.Add(JObject.Parse("{\"kind\":\"RaiseQuestion\",\"referenceId\":\"" + QuestionId + "\",\"text\":\"Eine Frage.\"}"));
        File.WriteAllText(tablesPath, tables.ToString());

        if (withMystery)
        {
            Directory.CreateDirectory(Path.Combine(target, "Mysteries"));
            File.WriteAllText(Path.Combine(target, "Mysteries", "test-mystery.json"), MysteryJson());
            var localePath = Path.Combine(target, "Scenes", "Locales", "de.json");
            var locale = JObject.Parse(File.ReadAllText(localePath));
            var items = (JArray)locale["items"]!;
            items.Add(JObject.Parse("{\"id\":\"mystery.test.title\",\"text\":\"Ein Test\"}"));
            items.Add(JObject.Parse("{\"id\":\"mystery.test.lead\",\"text\":\"Rauch steigt im Osten auf.\"}"));
            items.Add(JObject.Parse("{\"id\":\"mystery.test.question\",\"text\":\"Wem gehörte das Stück?\"}"));
            File.WriteAllText(localePath, locale.ToString());
        }

        return target;
    }

    private static string GameDataRoot() => Path.Combine(Directory.GetCurrentDirectory(), "UnityHexMapView", "Assets", "StreamingAssets", "GameData");

    private static void ExpectFailure(Action action, string expected, string message)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception is LocationDataException || exception is ArgumentException)
        {
            AssertTrue(exception.Message.Contains(expected, StringComparison.Ordinal), message + ": message '" + exception.Message + "' lacks '" + expected + "'");
            return;
        }

        throw new InvalidOperationException(message + ": nothing was rejected.");
    }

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
