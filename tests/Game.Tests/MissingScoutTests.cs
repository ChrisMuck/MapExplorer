#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// Missing scouts (core concept 6.3): they stay injured at the danger, the map shows a marker on the
/// rough area, an expedition next to the spot finds them injured or, too late, dead, and they may
/// make it back alone.
/// </summary>
internal sealed class MissingScoutTests
{
    private static readonly GameDataCatalog Catalog = GameDataCatalog.LoadFromDirectory(GameDataRoot())
        ?? throw new InvalidOperationException("Game-data catalog was not loaded.");

    private static readonly HexCoord StormCoord = new(6, 5);

    public void RunAll()
    {
        MissingScoutLeavesMarkerOnRoughArea();
        ExpeditionFindsMissingScoutInjured();
        ExpeditionFindsMissingScoutDeadWhenTooLate();
        MissingScoutCanMakeItBackAlone();
        SearchingScoutPinpointsMissingScout();
        MissingScoutRulesAreLoadedAndChecked();
        MissingScoutsSurviveSnapshots();
        ScoutTextsUseNamePlaceholders();
    }

    private static void ScoutTextsUseNamePlaceholders()
    {
        var scenes = Catalog.Scenes.Texts;
        foreach (var id in ScoutTextResolver.AllTextIds)
        {
            AssertTrue(scenes.ContainsInDefaultLocale(id), $"The scout text '{id}' exists in the game data");
            AssertTrue(!scenes.Resolve(id).Contains("Mara", StringComparison.Ordinal), $"The scout text '{id}' names nobody");
        }

        var texts = Catalog.ScoutTexts;
        AssertEqual("Sela verschollen", texts.Format(ScoutTextResolver.MissingMarker, new[] { "Sela" }), "The marker carries the scout's name");
        AssertEqual("Rook hat es verletzt allein zurückgeschafft.", texts.Format(ScoutTextResolver.MissingReturnedAlone, new[] { "Rook" }), "One scout");
        AssertEqual("Rook und Sela haben es verletzt allein zurückgeschafft.", texts.Format(ScoutTextResolver.MissingReturnedAlone, new[] { "Rook", "Sela" }), "Two scouts");

        var (game, _, _) = LoseScout(seed: 3, stars: 0, name: "Oren");
        var marker = game.Knowledge.KnownMissingScouts.Single();
        AssertEqual("Oren verschollen", new GameApplication(Catalog).DescribeMissingScoutMarker(marker), "The marker label names whoever went missing");
        AssertTrue(game.Events.Events.Last().Body.Contains("Oren", StringComparison.Ordinal), "The missing event names whoever went missing");
    }

    private static void MissingScoutLeavesMarkerOnRoughArea()
    {
        var (game, service, _) = LoseScout(seed: 3, stars: 0);
        var missing = game.World.MissingScouts.Single();
        AssertEqual(StormCoord, missing.Coord, "The scout stays where the danger caught them");
        AssertEqual(ExpeditionMemberStatus.Missing, game.Expedition.FindMember("scout")!.Status, "The scout counts as missing");
        AssertEqual(ScoutMissionStatus.Missing, game.ScoutMissions.Single().Status, "The mission is missing");

        var marker = game.Knowledge.FindMissingScout(missing.Id)!;
        AssertTrue(marker.Names.Contains("Mara"), "The marker names the scout");
        AssertEqual(ScoutMissingRules.MarkerRadius, marker.AreaRadius, "The marker covers a rough area, not the exact spot");
        AssertTrue(marker.AreaCenter.DistanceTo(missing.Coord) <= marker.AreaRadius, "The real spot lies inside the marked area");

        var missingEvent = game.Events.Events.Last();
        AssertTrue(missingEvent.Body.Contains("nicht lange durch", StringComparison.Ordinal), "The event warns in words that the scout cannot hold out long");
    }

    private static void ExpeditionFindsMissingScoutInjured()
    {
        var (game, service, _) = LoseScout(seed: 3, stars: 2);
        var before = game.World.MissingScouts.Single().Members.Single().Experience;
        var result = Move(game, service).Execute(game, new HexCoord(5, 6));
        AssertTrue(result.Success, "The expedition moves next to the spot");

        var scout = game.Expedition.FindMember("scout")!;
        AssertEqual(ExpeditionMemberStatus.Injured, scout.Status, "A scout found in time comes along injured");
        AssertEqual(before + MemberExperience.DangerPoints, scout.Experience, "Coming through is experience");
        AssertEqual(0, game.World.MissingScouts.Count, "The scout is no longer missing in the world");
        AssertEqual(0, game.Knowledge.KnownMissingScouts.Count, "The marker is gone");
        AssertTrue(result.FoundMissingScouts.Single().Contains("verletzt", StringComparison.Ordinal), "The finding is told in words");
    }

    private static void ExpeditionFindsMissingScoutDeadWhenTooLate()
    {
        var (game, service, _) = LoseScout(seed: 3, stars: 0);
        var missing = game.World.MissingScouts.Single();
        game.World.AdvanceDays(missing.HoldsOutUntilDay - game.World.WorldDay + 1);
        var result = Move(game, service).Execute(game, new HexCoord(5, 6));

        AssertEqual(ExpeditionMemberStatus.Dead, game.Expedition.FindMember("scout")!.Status, "A scout found too late is dead");
        AssertTrue(result.FoundMissingScouts.Single().Contains("zu spät", StringComparison.Ordinal), "The finding is told in words");
        AssertEqual(0, game.World.MissingScouts.Count, "The scout is no longer missing");
    }

    private static void MissingScoutCanMakeItBackAlone()
    {
        var returning = 0;
        for (uint seed = 1; seed <= 40; seed++)
        {
            var (game, service, endDay) = LoseScout(seed, stars: 5);
            var missing = game.World.MissingScouts.Single();
            AssertTrue(missing.SelfReturnDay == null || missing.SelfReturnDay <= missing.HoldsOutUntilDay, "Nobody makes it back after they stopped holding out");
            if (missing.SelfReturnDay is not { } day) continue;
            returning++;

            while (game.World.WorldDay < day) endDay.Execute(game);
            var scout = game.Expedition.FindMember("scout")!;
            AssertEqual(ExpeditionMemberStatus.Injured, scout.Status, "The scout makes it back to the expedition, injured");
            AssertEqual(ScoutMissionStatus.ReturnedInjured, game.ScoutMissions.Single().Status, "The mission ends with the injured return");
            AssertTrue(game.Knowledge.ScoutReports.Single().Body.Contains("allein zurückgeschafft", StringComparison.Ordinal), "The report tells how they came back");
            AssertEqual(0, game.Knowledge.KnownMissingScouts.Count, "The marker is gone");
        }

        AssertTrue(returning > 15, $"Experienced scouts often make it back alone ({returning} of 40)");
        AssertTrue(returning < 40, "Not every missing scout makes it back alone");
    }

    private static void SearchingScoutPinpointsMissingScout()
    {
        var (game, _, endDay) = LoseScout(seed: 3, stars: 0, extraMembers: new[] { new ExpeditionMemberState("seeker", "Tovin", ExpeditionMemberRole.Scout) });
        var missing = game.World.MissingScouts.Single();
        new SendScoutMissionCommand().Execute(game, new[] { "seeker" }, ScoutDirection.East, 1, ScoutMissionFocus.MissingPersons, ScoutMissionBehavior.Cautious);
        var search = game.ScoutMissions.Last();
        for (var day = 0; day < 5 && search.Status is ScoutMissionStatus.Active or ScoutMissionStatus.Overdue; day++) endDay.Execute(game);

        var marker = game.Knowledge.FindMissingScout(missing.Id);
        AssertTrue(marker != null && marker.Pinpointed && marker.AreaCenter == missing.Coord, "A scout looking for missing people marks the exact spot");
        AssertTrue(game.Knowledge.ScoutReports.Last().Hints.Any(hint => hint.Contains("Mara", StringComparison.Ordinal)), "The report names the missing scout");
    }

    private static void MissingScoutRulesAreLoadedAndChecked()
    {
        var rules = Catalog.CrossSystem.ScoutContent.MissingRules;
        AssertEqual(15, rules.HoldOutDays, "Missing scouts hold out as long as the data says");
        AssertTrue(rules.SelfReturnChanceAt(5) > rules.SelfReturnChanceAt(0), "Experienced scouts make it back alone more often");
        AssertEqual(0, ScoutMissingRules.Default.Validate().Count, "The default rules are valid");
        AssertTrue(new ScoutMissingRules(5, 25, 75).Validate().Count > 0, "Scouts must hold out long enough to make it back alone");
        AssertTrue(new ScoutMissingRules(15, 80, 20).Validate().Count > 0, "Experience must not make the way back harder");
    }

    private static void MissingScoutsSurviveSnapshots()
    {
        var (game, _, _) = LoseScout(seed: 3, stars: 1);
        var world = WorldRuntimeSnapshot.Capture(game.World).Restore(game.World.Map);
        var original = game.World.MissingScouts.Single();
        var restored = world.MissingScouts.Single();
        AssertEqual(original.Coord, restored.Coord, "The spot survives the snapshot");
        AssertEqual(original.SelfReturnDay, restored.SelfReturnDay, "The way back survives the snapshot");
        AssertEqual(original.Members.Single().Stars, restored.Members.Single().Stars, "The scout's stars survive the snapshot");

        var knowledge = KnowledgeRuntimeSnapshot.Capture(game.Knowledge).Restore();
        var marker = knowledge.FindMissingScout(original.Id)!;
        AssertEqual(game.Knowledge.FindMissingScout(original.Id)!.AreaCenter, marker.AreaCenter, "The marker survives the snapshot");
    }

    /// <summary>A bold scout walks into a storm with odds that leave them missing for sure.</summary>
    private static (GameState Game, ScoutMissionResolutionService Service, EndDayCommand EndDay) LoseScout(
        uint seed, int stars, IEnumerable<ExpeditionMemberState>? extraMembers = null, string name = "Mara")
    {
        var members = new List<ExpeditionMemberState> { new("scout", name, ExpeditionMemberRole.Scout, starLevel: stars) };
        members.AddRange(extraMembers ?? Enumerable.Empty<ExpeditionMemberState>());
        var world = new WorldState(HexMapState.CreateFilled(new HexMapBounds(16, 12), TerrainType.Grassland), random: new DeterministicRandomState(seed));
        world.AddHazard(new HazardState("h-storm", "hazard-storm", new HazardFootprint(StormCoord, 1, 0, null, 0, 1, 30)));
        var game = new GameState(world, new KnowledgeState(), new PlayerNotesState(),
            new ExpeditionState(1, new HexCoord(5, 5), members, supplies: 40), new BaseState(new HexCoord(0, 0)));

        var service = new ScoutMissionResolutionService(Catalog.CrossSystem.Evidence, Catalog.CrossSystem.FactionSignatures,
            new ScoutContentDefinitionSet(SureLoss(), missingRules: ScoutMissingRules.Default), Catalog.Hazards, Catalog.HazardTexts, Catalog.ScoutTexts);
        var endDay = new EndDayCommand(scoutMissionResolutionService: service);
        new SendScoutMissionCommand().Execute(game, new[] { "scout" }, ScoutDirection.East, 1, ScoutMissionFocus.Survey, ScoutMissionBehavior.Bold);
        endDay.Execute(game);
        if (game.World.MissingScouts.Count != 1) throw new InvalidOperationException("The scout was expected to go missing.");
        return (game, service, endDay);
    }

    private static MoveExpeditionCommand Move(GameState game, ScoutMissionResolutionService service) =>
        new(new MovementCostService(), new KnowledgeService(), null, null, new HazardService(Catalog.Hazards), Catalog.HazardTexts, service);

    private static List<ScoutDangerOdds> SureLoss()
    {
        var odds = new List<ScoutDangerOdds>();
        foreach (var behavior in new[] { ScoutMissionBehavior.Cautious, ScoutMissionBehavior.Balanced, ScoutMissionBehavior.Bold })
        foreach (var severity in new[] { ScoutDangerSeverity.Light, ScoutDangerSeverity.Severe })
        {
            var point = behavior == ScoutMissionBehavior.Bold && severity == ScoutDangerSeverity.Severe
                ? new ScoutOddsPoint(0, 0, 100)
                : new ScoutOddsPoint(0, 0, 0);
            odds.Add(new ScoutDangerOdds(behavior, severity, point, point));
        }

        return odds;
    }

    private static string GameDataRoot()
    {
        var root = Path.Combine(Directory.GetCurrentDirectory(), "UnityHexMapView", "Assets", "StreamingAssets", "GameData");
        if (!Directory.Exists(root)) throw new InvalidOperationException("Game-data root was not found for tests.");
        return root;
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}.");
    }
}
