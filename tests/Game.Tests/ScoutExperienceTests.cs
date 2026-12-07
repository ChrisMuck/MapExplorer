#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// Scouts and experience (core concept 3.2, 6.1 and 6.3): stars 0 to 5 grow by returning and by coming
/// through dangers; scouts leave from the base or the expedition; only a danger on the route brings
/// chance into play, weighted by experience and behaviour; reports bring places, hazards and borders.
/// </summary>
internal sealed class ScoutExperienceTests
{
    private static readonly GameDataCatalog Catalog = GameDataCatalog.LoadFromDirectory(GameDataRoot())
        ?? throw new InvalidOperationException("Game-data catalog was not loaded.");

    public void RunAll()
    {
        ExperienceEarnsStarsUpToFive();
        ReturningAndDangersGiveExperience();
        RosterKeepsWhatMembersLearned();
        ExperienceImprovesTheOdds();
        UnfairScoutOddsAreRejected();
        ScoutsCanLeaveFromTheBase();
        TheSameWorldGivesTheSameScoutOutcome();
        ExperiencedScoutsComeThroughMoreOften();
        ScoutsComingThroughDangerGainExperience();
        ReportsBringHazardsAndNoReliabilityNumber();
        ExperiencedScoutsNameThePlace();
        BorderCrossingIsNoticedUnlessCautious();
        RiskIsDescribedInWords();
    }

    private static void ExperienceEarnsStarsUpToFive()
    {
        var member = new ExpeditionMemberState("m", "Mara", ExpeditionMemberRole.Scout);
        AssertEqual(0, member.StarLevel, "A new member has no star");
        AssertEqual(0, member.GainExperience(1), "One experience is not yet a star");
        AssertEqual(1, member.GainExperience(1), "Two experience earn the first star");
        member.GainExperience(100);
        AssertEqual(5, member.StarLevel, "Stars stop at five");

        var veteran = new ExpeditionMemberState("v", "Bram", ExpeditionMemberRole.Guard, starLevel: 3);
        AssertEqual(MemberExperience.ExperienceFor(3), veteran.Experience, "A member created with stars has the matching experience");
        AssertThrows(() => new ExpeditionMemberState("x", "X", ExpeditionMemberRole.Guard, starLevel: 6), "More than five stars are not allowed");
    }

    private static void ReturningAndDangersGiveExperience()
    {
        var game = new GameApplication(Catalog).CreateTutorialGame();
        var before = game.Expedition.Members.ToDictionary(member => member.Id, member => member.Experience);
        new CompleteExpeditionCommand().Execute(game);
        foreach (var member in game.Expedition.Members.Where(member => member.Status is not (ExpeditionMemberStatus.Missing or ExpeditionMemberStatus.Dead)))
        {
            AssertEqual(before[member.Id] + MemberExperience.ReturnPoints, member.Experience, $"{member.Name} gains experience by coming home");
        }

        var hazardGame = HazardGame(new[] { new ExpeditionMemberState("c", "Nessa", ExpeditionMemberRole.Carrier) });
        hazardGame.World.AddHazard(new HazardState("h", "hazard-scree-pass", new HazardFootprint(new HexCoord(6, 5), 1, 0)));
        var move = new MoveExpeditionCommand(new MovementCostService(), new KnowledgeService(), null, null, new HazardService(Catalog.Hazards), Catalog.HazardTexts);
        move.Execute(hazardGame, new HexCoord(6, 5), acceptKnownHazards: true);
        AssertEqual(MemberExperience.DangerPoints, hazardGame.Expedition.FindMember("c")!.Experience, "Going through a known hazard is experience too");
    }

    private static void RosterKeepsWhatMembersLearned()
    {
        var roster = new BaseRosterState(new[] { new BaseMemberState("s", "Mara", ExpeditionMemberRole.Scout, stars: 1) });
        var member = roster.FindMember("s")!.ToExpeditionMember();
        AssertEqual(1, member.StarLevel, "The expedition member starts with the roster stars");
        member.GainExperience(10);
        var expedition = new ExpeditionState(1, HexCoord.Zero, new[] { member });
        roster.AbsorbReturningMembers(expedition);
        AssertEqual(member.StarLevel, roster.FindMember("s")!.Stars, "The roster keeps the stars earned on the expedition");
        AssertEqual(member.Experience, roster.FindMember("s")!.Experience, "The roster keeps the experience");
    }

    private static void ExperienceImprovesTheOdds()
    {
        var odds = Catalog.CrossSystem.ScoutContent.FindOdds(ScoutMissionBehavior.Bold, ScoutDangerSeverity.Severe)!;
        AssertTrue(odds.At(0).Injured > odds.At(5).Injured, "An experienced scout is hurt less often");
        AssertTrue(odds.At(0).Missing > odds.At(5).Missing, "An experienced scout goes missing less often");
        AssertEqual(6, Catalog.CrossSystem.ScoutContent.DangerOdds.Count, "Odds exist for every behaviour and severity");
        foreach (var severity in new[] { ScoutDangerSeverity.Light, ScoutDangerSeverity.Severe })
        {
            var cautious = Catalog.CrossSystem.ScoutContent.FindOdds(ScoutMissionBehavior.Cautious, severity)!;
            AssertTrue(cautious.At(0).Injured == 0 && cautious.At(0).Missing == 0, "A cautious scout is never hurt");
        }
    }

    private static void UnfairScoutOddsAreRejected()
    {
        var fair = AllOdds(new ScoutOddsPoint(0, 0, 0));
        AssertEqual(0, ScoutDangerRules.Validate(fair).Count, "Odds without harm are valid");
        var hurtCautious = Replace(fair, ScoutMissionBehavior.Cautious, ScoutDangerSeverity.Light, new ScoutOddsPoint(0, 5, 0));
        AssertTrue(ScoutDangerRules.Validate(hurtCautious).Count > 0, "A cautious scout must not be hurt");
        var missingBalanced = Replace(fair, ScoutMissionBehavior.Balanced, ScoutDangerSeverity.Severe, new ScoutOddsPoint(0, 0, 5));
        AssertTrue(ScoutDangerRules.Validate(missingBalanced).Count > 0, "Only a bold scout can go missing");
        AssertTrue(ScoutDangerRules.Validate(fair.Skip(1)).Count > 0, "Every behaviour and severity needs odds");
    }

    private static void ScoutsCanLeaveFromTheBase()
    {
        var app = new GameApplication(Catalog);
        var game = app.CreateTutorialBasePreparationGame();
        var scout = game.Roster.Available().First(member => member.Role == ExpeditionMemberRole.Scout);

        var sent = app.SendScoutMission(game, new[] { scout.Id }, ScoutDirection.East, 2, ScoutMissionFocus.Survey, ScoutMissionBehavior.Cautious);
        AssertTrue(sent.Success, "A scout can be sent from the base before the expedition departs");
        var mission = game.ScoutMissions.Single();
        AssertTrue(mission.SentFromBase, "The mission is marked as sent from the base");
        AssertEqual(game.Base.Location, mission.Origin, "The scout leaves from the base");
        AssertEqual(ExpeditionMemberStatus.Assigned, scout.Status, "The scout is away from the base roster");

        app.AdvanceBaseTime(game, 2);
        AssertTrue(mission.Status is ScoutMissionStatus.Returned or ScoutMissionStatus.Overdue, "The scout comes back while base time passes");
        if (mission.Status == ScoutMissionStatus.Overdue) app.AdvanceBaseTime(game, 3);
        AssertEqual(ScoutMissionStatus.Returned, mission.Status, "A cautious scout returns to the base");
        AssertEqual(ExpeditionMemberStatus.Available, scout.Status, "The scout is back in the base roster");
        AssertTrue(game.Knowledge.ScoutReports.Any(report => report.MissionId == mission.Id), "The report reaches the shared knowledge");
    }

    private static void TheSameWorldGivesTheSameScoutOutcome()
    {
        var first = RunBoldScoutIntoStorm(seed: 17, stars: 0);
        var again = RunBoldScoutIntoStorm(seed: 17, stars: 0);
        AssertEqual(first, again, "The same world and mission give the same outcome; it cannot be rolled again");
    }

    private static void ExperiencedScoutsComeThroughMoreOften()
    {
        int Hurt(int stars) => Enumerable.Range(1, 200)
            .Select(seed => RunBoldScoutIntoStorm((uint)seed, stars))
            .Count(status => status is ScoutMissionStatus.ReturnedInjured or ScoutMissionStatus.Missing);
        var novice = Hurt(0);
        var veteran = Hurt(5);
        AssertTrue(novice > veteran * 2, $"Inexperienced scouts are hurt far more often in a storm ({novice} vs {veteran} of 200)");
        AssertTrue(novice < 200, "Even inexperienced scouts sometimes come through");
    }

    private static void ScoutsComingThroughDangerGainExperience()
    {
        for (uint seed = 1; seed < 50; seed++)
        {
            var (game, status) = RunBoldScoutIntoStormGame(seed, stars: 2);
            var scout = game.Expedition.FindMember("scout")!;
            if (status == ScoutMissionStatus.Missing)
            {
                AssertEqual(MemberExperience.ExperienceFor(2), scout.Experience, "A missing scout gains nothing");
                continue;
            }

            AssertEqual(MemberExperience.ExperienceFor(2) + MemberExperience.DangerPoints, scout.Experience, "Coming through a danger is experience");
            return;
        }

        throw new InvalidOperationException("No scout came back from the storm in 50 worlds.");
    }

    private static void ReportsBringHazardsAndNoReliabilityNumber()
    {
        var game = HazardGame(new[] { new ExpeditionMemberState("scout", "Mara", ExpeditionMemberRole.Scout) });
        game.World.AddHazard(new HazardState("h-swamp", "hazard-fever-swamp", new HazardFootprint(new HexCoord(8, 6), 1, 0)));
        new SendScoutMissionCommand().Execute(game, new[] { "scout" }, ScoutDirection.East, 3, ScoutMissionFocus.Hazards, ScoutMissionBehavior.Cautious);
        var endDay = EndDay();
        for (var day = 0; day < 6 && game.ScoutMissions.Single().Status is ScoutMissionStatus.Active or ScoutMissionStatus.Overdue; day++) endDay.Execute(game);

        var known = game.Knowledge.FindHazard("h-swamp");
        AssertTrue(known != null && known.Source == HazardKnowledgeSource.Scout, "The fever swamp the scout saw becomes known, from the scout");
        var report = game.Knowledge.ScoutReports.Single();
        AssertTrue(report.Hints.Any(hint => hint.Contains("Fiebersumpf", StringComparison.Ordinal)), "The report names the hazard");
        AssertFalse(report.Hints.Any(hint => hint.Contains("/100", StringComparison.Ordinal) || hint.Contains("Reliability", StringComparison.Ordinal)), "The report shows no reliability number");
    }

    private static void ExperiencedScoutsNameThePlace()
    {
        foreach (var (stars, named) in new[] { (0, false), (4, true) })
        {
            var location = new SpecialLocationState("loc", LocationKind.Ruin, new HexCoord(7, 5), "Steinkreis am Hang");
            var game = HazardGame(new[] { new ExpeditionMemberState("scout", "Mara", ExpeditionMemberRole.Scout, starLevel: stars) }, locations: new[] { location });
            new SendScoutMissionCommand().Execute(game, new[] { "scout" }, ScoutDirection.East, 2, ScoutMissionFocus.Survey, ScoutMissionBehavior.Cautious);
            EndDay().Execute(game);
            EndDay().Execute(game);
            var lead = game.Knowledge.ScoutReports.Single().Leads.First(item => item.Kind == ScoutLeadKind.LocationSighting);
            AssertEqual(named, lead.Summary.Contains("Steinkreis am Hang", StringComparison.Ordinal), $"A scout with {stars} stars {(named ? "names" : "does not name")} the place");
            AssertEqual(named ? KnowledgeLevel.Reported : KnowledgeLevel.Unknown, game.Knowledge.GetTileKnowledge(location.Coord), "Only a named place is marked on the map");
        }
    }

    private static void BorderCrossingIsNoticedUnlessCautious()
    {
        foreach (var behavior in new[] { ScoutMissionBehavior.Cautious, ScoutMissionBehavior.Balanced })
        {
            var game = HazardGame(new[] { new ExpeditionMemberState("scout", "Mara", ExpeditionMemberRole.Scout, starLevel: 5) },
                factions: new[] { new FactionState("wardens", "Grenzwächter") });
            var tile = game.World.Map.GetTile(new HexCoord(6, 5));
            game.World.Map.SetTile(tile.WithOwner("wardens"));
            new SendScoutMissionCommand().Execute(game, new[] { "scout" }, ScoutDirection.East, 1, ScoutMissionFocus.FactionSigns, behavior);
            EndDay().Execute(game);
            for (var day = 0; day < 3 && game.ScoutMissions.Single().Status == ScoutMissionStatus.Overdue; day++) EndDay().Execute(game);

            var noticed = game.World.FactionAwareness.Any(item => item.FactionId == "wardens");
            AssertEqual(behavior != ScoutMissionBehavior.Cautious, noticed, $"A {behavior} scout crossing the border {(noticed ? "is" : "is not")} noticed by the faction");
            AssertTrue(game.Knowledge.ScoutReports.Single().Leads.Any(lead => lead.Kind == ScoutLeadKind.FactionSignature), "The report tells of the border");
        }
    }

    private static void RiskIsDescribedInWords()
    {
        var game = HazardGame(new[] { new ExpeditionMemberState("scout", "Tovin", ExpeditionMemberRole.Scout) });
        var storm = new HazardState("h-storm", "hazard-storm", new HazardFootprint(new HexCoord(6, 5), 1, 0, null, 0, 2, 4));
        game.World.AddHazard(storm);
        game.Knowledge.LearnHazard(new KnownHazardState(storm.Id, storm.DefinitionId, storm.Footprint, 1, HazardKnowledgeSource.Sighted));

        var lines = ScoutRiskDescription.Describe(game, new[] { "scout" }, ScoutDirection.East, 2, ScoutMissionBehavior.Bold, Catalog.Hazards, Catalog.HazardTexts);
        AssertTrue(lines.Contains("Tovin ist unerfahren (0 Sterne)."), "The experience is told in words");
        AssertTrue(lines.Any(line => line.Contains("Unwetter", StringComparison.Ordinal)), "Known dangers on the route are named");
        AssertTrue(lines.Contains("Für unerfahrene Kundschafter wird es dort gefährlich."), "The danger for an inexperienced scout is spelled out");
        AssertFalse(lines.Any(line => line.Contains('%')), "No percentages are shown");
    }

    private static ScoutMissionStatus RunBoldScoutIntoStorm(uint seed, int stars) => RunBoldScoutIntoStormGame(seed, stars).Status;

    private static (GameState Game, ScoutMissionStatus Status) RunBoldScoutIntoStormGame(uint seed, int stars)
    {
        var game = HazardGame(new[] { new ExpeditionMemberState("scout", "Mara", ExpeditionMemberRole.Scout, starLevel: stars) }, seed: seed);
        game.World.AddHazard(new HazardState("h-storm", "hazard-storm", new HazardFootprint(new HexCoord(6, 5), 1, 0, null, 0, 1, 9)));
        new SendScoutMissionCommand().Execute(game, new[] { "scout" }, ScoutDirection.East, 1, ScoutMissionFocus.Survey, ScoutMissionBehavior.Bold);
        EndDay().Execute(game);
        return (game, game.ScoutMissions.Single().Status);
    }

    private static EndDayCommand EndDay() => new EndDayCommand(scoutMissionResolutionService: new ScoutMissionResolutionService(
        Catalog.CrossSystem.Evidence, Catalog.CrossSystem.FactionSignatures, Catalog.CrossSystem.ScoutContent, Catalog.Hazards, Catalog.HazardTexts));

    private static GameState HazardGame(IEnumerable<ExpeditionMemberState> members, uint seed = 1, IEnumerable<FactionState>? factions = null, IEnumerable<SpecialLocationState>? locations = null)
    {
        var world = new WorldState(HexMapState.CreateFilled(new HexMapBounds(16, 12), TerrainType.Grassland), locations: locations, random: new DeterministicRandomState(seed));
        var expedition = new ExpeditionState(1, new HexCoord(5, 5), members, supplies: 20);
        return new GameState(world, new KnowledgeState(), new PlayerNotesState(), expedition, new BaseState(new HexCoord(0, 0)), factions: factions);
    }

    private static List<ScoutDangerOdds> AllOdds(ScoutOddsPoint point)
    {
        var odds = new List<ScoutDangerOdds>();
        foreach (var behavior in new[] { ScoutMissionBehavior.Cautious, ScoutMissionBehavior.Balanced, ScoutMissionBehavior.Bold })
        foreach (var severity in new[] { ScoutDangerSeverity.Light, ScoutDangerSeverity.Severe })
            odds.Add(new ScoutDangerOdds(behavior, severity, point, point));
        return odds;
    }

    private static List<ScoutDangerOdds> Replace(List<ScoutDangerOdds> odds, ScoutMissionBehavior behavior, ScoutDangerSeverity severity, ScoutOddsPoint point) =>
        odds.Select(item => item.Behavior == behavior && item.Severity == severity ? new ScoutDangerOdds(behavior, severity, point, point) : item).ToList();

    private static string GameDataRoot()
    {
        var root = Path.Combine(Directory.GetCurrentDirectory(), "UnityHexMapView", "Assets", "StreamingAssets", "GameData");
        if (!Directory.Exists(root)) throw new InvalidOperationException("Game-data root was not found for tests.");
        return root;
    }

    private static void AssertThrows(Action action, string message)
    {
        try { action(); }
        catch (ArgumentException) { return; }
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
