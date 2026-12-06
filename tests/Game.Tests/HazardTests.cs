#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// Hazards (core concept 3.2 and 8): dangerous paths and weather are world state, are noticed before
/// they matter, show their fixed consequences before a step, and roles soften them. Weather forms
/// from the world seed while the game runs but never strikes without a warning.
/// </summary>
internal sealed class HazardTests
{
    private const string Storm = "hazard-storm";
    private const string Scree = "hazard-scree-pass";
    private const string Swamp = "hazard-fever-swamp";
    private static readonly GameDataCatalog Catalog = GameDataCatalog.LoadFromDirectory(GameDataRoot())
        ?? throw new InvalidOperationException("Game-data catalog was not loaded.");

    public void RunAll()
    {
        PathHazardIsSeenFromTheNeighbourTile();
        EnteringAKnownPathHazardNeedsConfirmation();
        EngineerSecuresTheScreePass();
        FeverSwampInjuresUnlessAMedicIsThere();
        WeatherFormsFromTheSeedAndChangesFromDayToDay();
        ForewarnedStormHoldsTheExpeditionUntilItPasses();
        EnteringAStormShowsHowLongItHolds();
        UnnoticedHazardsNeverStrike();
        StandingStillTheExpeditionIsNeverCaughtUnwarned();
        ScoutSeesWeatherFurther();
        HazardsSurviveTheRuntimeSnapshots();
        NoticeTextNamesBearingAndDrift();
        UnfairHazardContentIsRejected();
        GeneratedWorldsGetPathHazardsAwayFromTheBase();
    }

    private static void PathHazardIsSeenFromTheNeighbourTile()
    {
        var fixture = Fixture();
        fixture.Game.World.AddHazard(PathHazard(Scree, new HexCoord(7, 5)));

        AssertEqual(0, fixture.Service.Observe(fixture.Game).Count, "A dangerous path two tiles away is not yet noticed");
        var step = fixture.Move.Execute(fixture.Game, new HexCoord(6, 5));
        AssertTrue(step.Success, "Stepping next to the path works");
        AssertTrue(step.NoticedHazards.Any(known => known.DefinitionId == Scree), "The dangerous path is noticed from the neighbouring tile");
    }

    private static void EnteringAKnownPathHazardNeedsConfirmation()
    {
        var fixture = Fixture(position: new HexCoord(6, 5));
        fixture.Game.World.AddHazard(PathHazard(Scree, new HexCoord(7, 5)));

        var preview = fixture.Move.Execute(fixture.Game, new HexCoord(7, 5));
        AssertFalse(preview.Success, "The step into a known hazard is not taken without confirmation");
        AssertTrue(preview.NeedsHazardConfirmation, "The result asks for confirmation");
        AssertEqual("Geröllpass: −2 Vorräte", preview.HazardWarningTexts.Single(), "The warning names the fixed consequence");
        AssertEqual(new HexCoord(6, 5), fixture.Game.Expedition.Position, "The expedition stays where it is");
        AssertEqual(10, fixture.Game.Expedition.Supplies, "Nothing is lost before confirmation");

        var go = fixture.Move.Execute(fixture.Game, new HexCoord(7, 5), acceptKnownHazards: true);
        AssertTrue(go.Success, "With confirmation the expedition goes anyway");
        AssertEqual(8, fixture.Game.Expedition.Supplies, "Whoever goes anyway loses exactly the announced supplies");
        AssertEqual(2, go.HazardOutcomes.Single().SuppliesLost, "The outcome reports the loss");
    }

    private static void EngineerSecuresTheScreePass()
    {
        var fixture = Fixture(position: new HexCoord(6, 5), members: new[] { Member(ExpeditionMemberRole.Engineer) });
        fixture.Game.World.AddHazard(PathHazard(Scree, new HexCoord(7, 5)));

        var preview = fixture.Move.Execute(fixture.Game, new HexCoord(7, 5));
        var warning = preview.HazardWarnings.Single();
        AssertTrue(warning.Mitigated, "The engineer softens the scree pass");
        AssertTrue(preview.HazardWarningTexts.Single().StartsWith("Geröllpass: +1 Bewegungspunkt (", StringComparison.Ordinal), "The warning shows the softened cost and why");

        var go = fixture.Move.Execute(fixture.Game, new HexCoord(7, 5), acceptKnownHazards: true);
        AssertTrue(go.Success, "The secured step is taken");
        AssertEqual(10, fixture.Game.Expedition.Supplies, "No supplies are lost with an engineer");
        AssertEqual(2, fixture.Game.Expedition.MaxMovementPoints - fixture.Game.Expedition.MovementPoints, "Securing the path costs one extra movement point");
    }

    private static void FeverSwampInjuresUnlessAMedicIsThere()
    {
        var without = Fixture(position: new HexCoord(6, 5), members: new[] { Member(ExpeditionMemberRole.Scholar, "scholar"), Member(ExpeditionMemberRole.Carrier, "carrier") });
        without.Game.World.AddHazard(PathHazard(Swamp, new HexCoord(7, 5)));
        var go = without.Move.Execute(without.Game, new HexCoord(7, 5), acceptKnownHazards: true);
        AssertEqual("carrier", go.HazardOutcomes.Single().InjuredMemberId, "The fever strikes the helpers first");
        AssertEqual(ExpeditionMemberStatus.Injured, without.Game.Expedition.FindMember("carrier")!.Status, "The carrier is injured");

        var with = Fixture(position: new HexCoord(6, 5), members: new[] { Member(ExpeditionMemberRole.Medic, "medic"), Member(ExpeditionMemberRole.Carrier, "carrier") });
        with.Game.World.AddHazard(PathHazard(Swamp, new HexCoord(7, 5)));
        var safe = with.Move.Execute(with.Game, new HexCoord(7, 5));
        AssertTrue(safe.Success && !safe.NeedsHazardConfirmation, "With a medic the swamp has no consequence to confirm");
        AssertTrue(with.Game.Expedition.Members.All(member => member.Status == ExpeditionMemberStatus.Available), "Nobody falls ill with a medic");
    }

    private static void WeatherFormsFromTheSeedAndChangesFromDayToDay()
    {
        var first = RunWeather(seed: 7, days: 40);
        var again = RunWeather(seed: 7, days: 40);
        var other = RunWeather(seed: 8, days: 40);

        AssertTrue(first.Count >= 3, "Weather fronts form while the game runs");
        AssertTrue(first.SequenceEqual(again), "The same world seed develops the same weather");
        AssertFalse(first.SequenceEqual(other), "Another world develops other weather");
        AssertTrue(first.Select(item => item.Origin).Distinct().Count() > 1, "Fronts do not keep returning to the same place");

        var world = new WorldState(HexMapState.CreateFilled(new HexMapBounds(12, 12), TerrainType.Hills), random: new DeterministicRandomState(7));
        var service = new HazardService(Catalog.Hazards);
        for (var day = 0; day < 40; day++)
        {
            var formed = service.DevelopWeather(world);
            AssertEqual(0, service.DevelopWeather(world).Count, "Developing the weather twice on one day changes nothing");
            foreach (var hazard in formed)
            {
                AssertTrue(hazard.Footprint.ActiveFromDay > hazard.Footprint.OriginDay, "A front always forms at least a day before it becomes active");
            }

            world.AdvanceDays(1);
        }
    }

    private static void ForewarnedStormHoldsTheExpeditionUntilItPasses()
    {
        var fixture = Fixture();
        fixture.Game.World.AddHazard(Weather(new HexCoord(5, 5), originDay: 1, activeFrom: 2, endsAfter: 3));
        AssertEqual(Storm, fixture.Service.Observe(fixture.Game).Single().DefinitionId, "The forming front is seen the day before");
        AssertTrue(fixture.Move.Execute(fixture.Game, new HexCoord(6, 5)).Success, "Before the storm breaks the expedition can still move");
        AssertTrue(fixture.Move.Execute(fixture.Game, new HexCoord(5, 5)).Success, "Back on the tile the storm will cover, there is nothing yet to confirm");

        var day2 = fixture.EndDay.Execute(fixture.Game);
        AssertEqual("hazard-test-storm", day2.HeldByHazardId, "The announced storm holds the expedition");
        AssertEqual(0, fixture.Game.Expedition.MovementPoints, "A held expedition has no movement today");
        var tryMove = fixture.Move.Execute(fixture.Game, new HexCoord(4, 5));
        AssertFalse(tryMove.Success, "A held expedition cannot move");
        AssertTrue(tryMove.Error!.Contains("Unwetter", StringComparison.Ordinal), "The rejection names the weather");

        AssertEqual("hazard-test-storm", fixture.EndDay.Execute(fixture.Game).HeldByHazardId, "The storm still holds on its last day");
        var day4 = fixture.EndDay.Execute(fixture.Game);
        AssertEqual(null, day4.HeldByHazardId, "When the storm is over the expedition moves on");
        AssertEqual(fixture.Game.Expedition.MaxMovementPoints, fixture.Game.Expedition.MovementPoints, "Full movement after the storm");
        AssertEqual(null, fixture.Game.Knowledge.FindHazard("hazard-test-storm"), "A storm that is over is forgotten");
        AssertEqual(7, fixture.Game.Expedition.Supplies, "Each day held still costs one supply");
    }

    private static void EnteringAStormShowsHowLongItHolds()
    {
        var fixture = Fixture(position: new HexCoord(7, 5));
        fixture.Game.World.AddHazard(Weather(new HexCoord(5, 5), originDay: 1, activeFrom: 1, endsAfter: 2));

        var preview = fixture.Move.Execute(fixture.Game, new HexCoord(6, 5));
        AssertTrue(preview.NeedsHazardConfirmation, "Stepping into an active storm needs confirmation");
        AssertEqual("Unwetter: die Expedition sitzt fest, bis das Unwetter weiterzieht (2 Tage)", preview.HazardWarningTexts.Single(), "The warning says how long the storm will hold");

        var go = fixture.Move.Execute(fixture.Game, new HexCoord(6, 5), acceptKnownHazards: true);
        AssertTrue(go.Success && go.HazardOutcomes.Single().Halted, "Entering the storm halts the expedition");
        AssertEqual(0, fixture.Game.Expedition.MovementPoints, "The day ends in the storm");
    }

    private static void UnnoticedHazardsNeverStrike()
    {
        var fixture = Fixture();
        fixture.Game.World.AddHazard(Weather(new HexCoord(5, 5), originDay: 1, activeFrom: 1, endsAfter: 5));

        AssertEqual(null, fixture.Service.HoldingWeather(fixture.Game), "A storm the expedition has not noticed does not hold it");
        AssertEqual(0, fixture.Service.WarningsFor(fixture.Game, new HexCoord(6, 5)).Count, "Warnings come from knowledge only");
        AssertEqual(0, fixture.Service.ApplyEntry(fixture.Game, Array.Empty<HazardWarning>()).Count, "Without a known hazard nothing is applied");
    }

    private static void StandingStillTheExpeditionIsNeverCaughtUnwarned()
    {
        var heldDays = 0;
        foreach (var seed in new uint[] { 1, 2, 3, 4, 5 })
        {
            var fixture = Fixture(map: HexMapState.CreateFilled(new HexMapBounds(9, 9), TerrainType.Hills), seed: seed, position: new HexCoord(4, 4), supplies: 100);
            for (var day = 0; day < 60; day++)
            {
                var result = fixture.EndDay.Execute(fixture.Game);
                if (result.HeldByHazardId == null) continue;
                heldDays++;
                var known = fixture.Game.Knowledge.FindHazard(result.HeldByHazardId)!;
                AssertTrue(known.ObservedDay < fixture.Game.World.WorldDay, "Every storm that holds the expedition was noticed on an earlier day");
            }
        }

        AssertTrue(heldDays > 0, "The check saw storms holding the expedition");
    }

    private static void ScoutSeesWeatherFurther()
    {
        var far = new HexCoord(11, 5);
        var plain = Fixture();
        plain.Game.World.AddHazard(Weather(far, originDay: 1, activeFrom: 2, endsAfter: 4));
        AssertEqual(0, plain.Service.Observe(plain.Game).Count, "Without a scout a front six tiles away is not seen");

        var scouted = Fixture(members: new[] { Member(ExpeditionMemberRole.Scout) });
        scouted.Game.World.AddHazard(Weather(far, originDay: 1, activeFrom: 2, endsAfter: 4));
        AssertEqual(1, scouted.Service.Observe(scouted.Game).Count, "A scout sees the front earlier");
    }

    private static void HazardsSurviveTheRuntimeSnapshots()
    {
        var fixture = Fixture();
        fixture.Game.World.AddHazard(new HazardState("hazard-drifting", Storm,
            new HazardFootprint(new HexCoord(5, 5), 1, 1, HexDirection.West, 2, 2, 6)));
        fixture.Game.World.AddHazard(PathHazard(Scree, new HexCoord(6, 5)));
        fixture.Service.Observe(fixture.Game);

        var world = WorldRuntimeSnapshotSerializer.Deserialize(WorldRuntimeSnapshotSerializer.Serialize(fixture.Game.World), fixture.Game.World.Map);
        var knowledge = KnowledgeRuntimeSnapshotSerializer.Deserialize(KnowledgeRuntimeSnapshotSerializer.Serialize(fixture.Game.Knowledge));

        AssertEqual(2, world.Hazards.Count, "World hazards are restored");
        AssertEqual(2, knowledge.KnownHazards.Count, "Known hazards are restored");
        var restored = knowledge.FindHazard("hazard-drifting")!;
        AssertEqual(new HexCoord(3, 5), restored.Footprint.CenterOn(5), "The restored forecast still predicts the drift");
        AssertEqual(world.FindHazard("hazard-drifting")!.Footprint.CenterOn(5), restored.Footprint.CenterOn(5), "Forecast and world agree after loading");
        AssertEqual(1, restored.ObservedDay, "The observation day is kept");
    }

    private static void NoticeTextNamesBearingAndDrift()
    {
        var definition = Catalog.Hazards.Find(Storm)!;
        var known = new KnownHazardState("h", Storm, new HazardFootprint(new HexCoord(8, 5), 1, 1, HexDirection.West, 2, 2, 4), 1, HazardKnowledgeSource.Sighted);
        AssertEqual("Im Osten türmt sich eine Wolkenwand auf. Der Wind treibt sie nach Westen.",
            Catalog.HazardTexts.Notice(definition, known, new HexCoord(5, 5), 1), "The omen says where the front is and where it drifts");
        AssertEqual(HexDirection.NorthWest, HazardTextResolver.Bearing(new HexCoord(5, 5), new HexCoord(5, 3)), "Bearings follow the hex directions");
    }

    private static void UnfairHazardContentIsRejected()
    {
        AssertThrows(() => Load(@"{ ""id"": ""x"", ""kind"": ""weather"", ""nameTextId"": ""n"", ""noticeTextId"": ""n"", ""terrains"": [""Hills""], ""effect"": { ""haltsTravel"": true },
            ""radius"": 3, ""warningDays"": 1, ""minActiveDays"": 1, ""maxActiveDays"": 2, ""driftIntervalDays"": 1, ""dailyFormationPercent"": 10, ""maxConcurrent"": 1 }"),
            "A front too large to be seen a day ahead is rejected");
        AssertThrows(() => Load(@"{ ""id"": ""x"", ""kind"": ""weather"", ""nameTextId"": ""n"", ""noticeTextId"": ""n"", ""terrains"": [""Hills""], ""effect"": { ""haltsTravel"": true },
            ""radius"": 1, ""warningDays"": 0, ""minActiveDays"": 1, ""maxActiveDays"": 2, ""driftIntervalDays"": 1, ""dailyFormationPercent"": 10, ""maxConcurrent"": 1 }"),
            "Weather without a warning day is rejected");
        AssertThrows(() => Load(@"{ ""id"": ""x"", ""kind"": ""path"", ""nameTextId"": ""n"", ""noticeTextId"": ""n"", ""terrains"": [""Hills""], ""effect"": { ""haltsTravel"": true } }"),
            "A path hazard that traps the expedition is rejected");
        AssertThrows(() => Load(@"{ ""id"": ""x"", ""kind"": ""path"", ""nameTextId"": ""missing"", ""noticeTextId"": ""n"", ""terrains"": [""Hills""], ""effect"": { ""supplyLoss"": 1 } }", text => text == "n"),
            "Missing texts are rejected");
    }

    private static void GeneratedWorldsGetPathHazardsAwayFromTheBase()
    {
        var game = new GameApplication(Catalog).CreateGeneratedGame(new WorldGenerationRequest { Seed = 11, Width = 60, Height = 45, FactionCount = 3 });
        var paths = game.World.Hazards.Where(hazard => Catalog.Hazards.Find(hazard.DefinitionId)?.Kind == HazardKind.Path).ToList();
        AssertTrue(paths.Count > 0, "A generated world has dangerous paths");
        AssertTrue(paths.All(hazard => hazard.Footprint.Origin.DistanceTo(game.Base.Location) > 1), "The base and its neighbours stay free of hazards");
        var anchors = game.World.Locations.SelectMany(location => location.Anchor.Coords).ToHashSet();
        AssertTrue(paths.All(hazard => !anchors.Contains(hazard.Footprint.Origin)), "Authored places stay free of hazards");
    }

    private static List<HazardFootprintRecord> RunWeather(uint seed, int days)
    {
        var world = new WorldState(HexMapState.CreateFilled(new HexMapBounds(12, 12), TerrainType.Hills), random: new DeterministicRandomState(seed));
        var service = new HazardService(Catalog.Hazards);
        var formed = new List<HazardFootprintRecord>();
        for (var day = 0; day < days; day++)
        {
            formed.AddRange(service.DevelopWeather(world).Select(hazard => new HazardFootprintRecord(hazard.Id, hazard.Footprint.Origin, hazard.Footprint.DriftDirection, hazard.Footprint.EndsAfterDay)));
            world.AdvanceDays(1);
        }

        return formed;
    }

    private sealed record HazardFootprintRecord(string Id, HexCoord Origin, HexDirection? Drift, int? EndsAfter);

    private static (GameState Game, HazardService Service, MoveExpeditionCommand Move, EndDayCommand EndDay) Fixture(
        HexMapState? map = null,
        uint seed = 1,
        HexCoord? position = null,
        int supplies = 10,
        IEnumerable<ExpeditionMemberState>? members = null)
    {
        var world = new WorldState(map ?? HexMapState.CreateFilled(new HexMapBounds(14, 12), TerrainType.Grassland), random: new DeterministicRandomState(seed));
        var expedition = new ExpeditionState(1, position ?? new HexCoord(5, 5), members ?? new[] { Member(ExpeditionMemberRole.Carrier) }, supplies: supplies);
        var game = new GameState(world, new KnowledgeState(), new PlayerNotesState(), expedition, new BaseState(new HexCoord(0, 0)));
        var service = new HazardService(Catalog.Hazards);
        var move = new MoveExpeditionCommand(new MovementCostService(), new KnowledgeService(), null, null, service, Catalog.HazardTexts);
        var endDay = new EndDayCommand(hazardService: service, hazardTexts: Catalog.HazardTexts);
        return (game, service, move, endDay);
    }

    private static HazardState PathHazard(string definitionId, HexCoord coord) =>
        new HazardState($"hazard-test-{definitionId}", definitionId, new HazardFootprint(coord, 1, 0));

    private static HazardState Weather(HexCoord center, int originDay, int activeFrom, int endsAfter) =>
        new HazardState("hazard-test-storm", Storm, new HazardFootprint(center, originDay, 1, null, 0, activeFrom, endsAfter));

    private static ExpeditionMemberState Member(ExpeditionMemberRole role, string? id = null) =>
        new ExpeditionMemberState(id ?? role.ToString().ToLowerInvariant(), role.ToString(), role);

    private static void Load(string item, Func<string, bool>? textExists = null) =>
        HazardDataLoader.LoadFromJson(new[] { $@"{{ ""documentType"": ""hazard-definitions"", ""schemaVersion"": 1, ""items"": [ {item} ] }}" }, textExists);

    private static string GameDataRoot()
    {
        var root = Path.Combine(Directory.GetCurrentDirectory(), "UnityHexMapView", "Assets", "StreamingAssets", "GameData");
        if (!Directory.Exists(root)) throw new InvalidOperationException("Game-data root was not found for tests.");
        return root;
    }

    private static void AssertThrows(Action action, string message)
    {
        try { action(); }
        catch (LocationDataException) { return; }
        throw new InvalidOperationException(message);
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void AssertFalse(bool condition, string message) => AssertTrue(!condition, message);

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}.");
    }
}
