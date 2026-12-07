using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

public sealed class ScoutMissionResolutionService
{
    private readonly EvidenceDefinitionSet? evidenceDefinitions;
    private readonly FactionSignatureDefinitionSet? factionSignatures;
    private readonly ScoutContentDefinitionSet? scoutContent;
    private readonly HazardDefinitionSet hazards;
    private readonly HazardTextResolver? hazardTexts;
    private readonly ScoutTextResolver scoutTexts;

    /// <summary>Odds used when no scout odds are authored; they follow the same content rules.</summary>
    private static readonly ScoutDangerOdds[] DefaultOdds =
    {
        new(ScoutMissionBehavior.Cautious, ScoutDangerSeverity.Light, new ScoutOddsPoint(50, 0, 0), new ScoutOddsPoint(10, 0, 0)),
        new(ScoutMissionBehavior.Cautious, ScoutDangerSeverity.Severe, new ScoutOddsPoint(80, 0, 0), new ScoutOddsPoint(30, 0, 0)),
        new(ScoutMissionBehavior.Balanced, ScoutDangerSeverity.Light, new ScoutOddsPoint(35, 10, 0), new ScoutOddsPoint(5, 0, 0)),
        new(ScoutMissionBehavior.Balanced, ScoutDangerSeverity.Severe, new ScoutOddsPoint(45, 25, 0), new ScoutOddsPoint(10, 5, 0)),
        new(ScoutMissionBehavior.Bold, ScoutDangerSeverity.Light, new ScoutOddsPoint(0, 30, 0), new ScoutOddsPoint(0, 5, 0)),
        new(ScoutMissionBehavior.Bold, ScoutDangerSeverity.Severe, new ScoutOddsPoint(0, 45, 10), new ScoutOddsPoint(0, 10, 1))
    };

    public ScoutMissionResolutionService(
        EvidenceDefinitionSet? evidenceDefinitions = null,
        FactionSignatureDefinitionSet? factionSignatures = null,
        ScoutContentDefinitionSet? scoutContent = null,
        HazardDefinitionSet? hazards = null,
        HazardTextResolver? hazardTexts = null,
        ScoutTextResolver? scoutTexts = null)
    {
        this.scoutTexts = scoutTexts ?? ScoutTextResolver.BuiltIn;
        this.evidenceDefinitions = evidenceDefinitions;
        this.factionSignatures = factionSignatures;
        this.scoutContent = scoutContent;
        this.hazards = hazards ?? HazardDefinitionSet.Empty;
        this.hazardTexts = hazardTexts;
    }

    public IReadOnlyList<ScoutMissionResolutionResult> ResolveDueMissions(GameState game)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        var results = new List<ScoutMissionResolutionResult>();
        var day = game.World.WorldDay;
        ReturnMissingScoutsAlone(game, results);
        foreach (var mission in game.ScoutMissions.ToList())
        {
            if (mission.Status == ScoutMissionStatus.Active)
            {
                if (day < mission.ExpectedReturnWorldDay) continue;
                var (outcome, danger) = DecideOnRoute(game, mission);
                if (outcome == ScoutMissionStatus.Missing && danger != null)
                {
                    LeaveMissing(game, mission, danger, results);
                    continue;
                }

                if (outcome != ScoutMissionStatus.Overdue)
                {
                    Finish(game, mission, outcome, wasAlreadyOverdue: false, results);
                    continue;
                }

                if (day < mission.DelayedUntilWorldDay)
                {
                    ApplyMemberOutcome(game, mission, ScoutMissionStatus.Overdue);
                    RecordDeliveredOutcome(game, mission, ScoutMissionStatus.Overdue, null, wasAlreadyOverdue: false);
                    results.Add(new ScoutMissionResolutionResult(mission.Id, ScoutMissionStatus.Overdue, null));
                    continue;
                }
            }
            else if (mission.Status != ScoutMissionStatus.Overdue)
            {
                continue;
            }

            var returnDay = mission.DelayedUntilWorldDay ?? mission.ExpectedReturnWorldDay + 1;
            if (day < returnDay) continue;
            Finish(game, mission, ScoutMissionStatus.Returned, wasAlreadyOverdue: true, results);
        }

        return results;
    }

    /// <summary>
    /// Follows the scouts along their route. Whether they meet a danger follows from the world; only
    /// then does seeded chance, weighted by experience and behaviour, decide how they fare (core
    /// concept 3.2 and 6.3).
    /// </summary>
    private (ScoutMissionStatus Outcome, ScoutDanger? Danger) DecideOnRoute(GameState game, ScoutMissionState mission)
    {
        if (mission.MissionTypeId == "location-surroundings") return (ScoutMissionStatus.Returned, null);
        var dangers = FindDangers(game, mission);
        if (dangers.Count == 0)
        {
            mission.RecordEncounter(false, null);
            return (ScoutMissionStatus.Returned, null);
        }

        var worst = dangers.OrderByDescending(item => item.Severity).ThenBy(item => item.WorldDay).First();
        var stars = mission.ScoutMemberIds.Select(id => ScoutStars(game, mission, id)).DefaultIfEmpty(0).Max();
        var odds = (scoutContent?.FindOdds(mission.Behavior, worst.Severity)
            ?? DefaultOdds.First(item => item.Behavior == mission.Behavior && item.Severity == worst.Severity)).At(stars);
        var roll = SeededChance.Pick(game.World.Random.Seed, 100, "scout-danger", mission.Id, mission.Origin.Q, mission.Origin.R);
        var result = ScoutDangerRules.Resolve(odds, roll);

        if (mission.Behavior != ScoutMissionBehavior.Cautious)
        {
            foreach (var factionId in dangers.Where(item => item.Kind == ScoutDangerKind.Territory).Select(item => item.SourceId).Distinct())
            {
                game.World.EscalateFactionAwareness(factionId, $"scout-route:{mission.Id}");
            }
        }

        mission.RecordEncounter(true, Narrate(game, mission, worst, result));
        switch (result)
        {
            case ScoutDangerResult.Missing:
                return (ScoutMissionStatus.Missing, worst);
            case ScoutDangerResult.Injured:
                return (ScoutMissionStatus.ReturnedInjured, worst);
            case ScoutDangerResult.Late:
                mission.DelayUntil(mission.ExpectedReturnWorldDay + ScoutDangerRules.DelayDays(worst.Severity));
                return (ScoutMissionStatus.Overdue, worst);
            default:
                return (ScoutMissionStatus.Returned, worst);
        }
    }

    /// <summary>Dangers on the route, one step per day: weather and paths from the world, and foreign territory.</summary>
    public IReadOnlyList<ScoutDanger> FindDangers(GameState game, ScoutMissionState mission)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (mission == null) throw new ArgumentNullException(nameof(mission));
        var dangers = new List<ScoutDanger>();
        var offset = mission.Direction.ToScoutOffset();
        var sentDay = mission.ExpectedReturnWorldDay - mission.DurationDays;
        var seenFactions = new HashSet<string>(StringComparer.Ordinal);
        for (var step = 1; step <= mission.DurationDays; step++)
        {
            var tile = OffsetFromOrigin(mission.Origin, offset, step);
            var day = sentDay + step;
            foreach (var hazard in game.World.Hazards.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                var definition = hazards.Find(hazard.DefinitionId);
                if (definition == null || !hazard.Footprint.AffectsOn(tile, day)) continue;
                var severity = definition.Kind == HazardKind.Weather || definition.Effect.InjuresMember
                    ? ScoutDangerSeverity.Severe
                    : ScoutDangerSeverity.Light;
                dangers.Add(new ScoutDanger(definition.Kind == HazardKind.Weather ? ScoutDangerKind.Weather : ScoutDangerKind.Path, severity, tile, day, hazard.Id));
            }

            if (game.World.Map.TryGetTile(tile, out var mapTile) && mapTile?.OwnerId is { } ownerId
                && game.FindFaction(ownerId) is { } faction && seenFactions.Add(faction.Id))
            {
                var severity = faction.Anger > faction.Trust ? ScoutDangerSeverity.Severe : ScoutDangerSeverity.Light;
                dangers.Add(new ScoutDanger(ScoutDangerKind.Territory, severity, tile, day, faction.Id));
            }
        }

        return dangers;
    }

    private void Finish(GameState game, ScoutMissionState mission, ScoutMissionStatus outcome, bool wasAlreadyOverdue, List<ScoutMissionResolutionResult> results)
    {
        mission.SetStatus(outcome);
        ApplyMemberOutcome(game, mission, outcome);
        if (mission.MetDanger && outcome != ScoutMissionStatus.Missing)
        {
            foreach (var memberId in mission.ScoutMemberIds) GainScoutExperience(game, mission, memberId, MemberExperience.DangerPoints);
        }

        ScoutReportState? report = null;
        if (outcome == ScoutMissionStatus.Returned || outcome == ScoutMissionStatus.ReturnedInjured)
        {
            report = DeliverReport(game, mission, outcome, toBase: mission.SentFromBase);
        }

        RecordDeliveredOutcome(game, mission, outcome, report, wasAlreadyOverdue);
        results.Add(new ScoutMissionResolutionResult(mission.Id, outcome, report));
    }

    private ScoutReportState DeliverReport(GameState game, ScoutMissionState mission, ScoutMissionStatus outcome, bool toBase)
    {
        var report = CreateReport(game, mission, outcome);
        game.Knowledge.AddScoutReport(report);
        AddLocationSurroundingsEvidence(game, mission, report);
        AddDirectionalLeadEvidence(game, mission, report);
        if (report.Leads.Count > 0 && game.Knowledge.ClaimKnowledgeSource(ScoutKnowledgeSourceId(mission)))
        {
            var points = outcome == ScoutMissionStatus.ReturnedInjured ? 2 : 3;
            if (toBase) game.Base.AddKnowledgePoints(points);
            else game.Expedition.AddUnsecuredKnowledge(points);
        }

        return report;
    }

    /// <summary>
    /// The scouts stay injured where the danger caught them (core concept 6.3). Whether and when they
    /// make it back alone is seeded chance weighted by experience; the map gets a marker on the rough area.
    /// </summary>
    private void LeaveMissing(GameState game, ScoutMissionState mission, ScoutDanger danger, List<ScoutMissionResolutionResult> results)
    {
        mission.SetStatus(ScoutMissionStatus.Missing);
        ApplyMemberOutcome(game, mission, ScoutMissionStatus.Missing);
        var rules = scoutContent?.MissingRules ?? ScoutMissingRules.Default;
        var seed = game.World.Random.Seed;
        var today = game.World.WorldDay;
        var members = mission.ScoutMemberIds.Select(id => MissingMember(game, mission, id)).ToList();
        var holdsOutUntil = danger.WorldDay + rules.HoldOutDays;
        var sentDay = mission.ExpectedReturnWorldDay - mission.DurationDays;
        var steps = Math.Max(1, danger.WorldDay - sentDay);
        int? selfReturnDay = null;
        if (SeededChance.Pick(seed, 100, "scout-missing-return", mission.Id) < rules.SelfReturnChanceAt(members.Max(member => member.Stars)))
        {
            var wayBack = danger.WorldDay + steps * 2 + SeededChance.Pick(seed, 3, "scout-missing-way", mission.Id);
            selfReturnDay = Math.Min(holdsOutUntil, Math.Max(today + 1, wayBack));
        }

        // Whoever vanishes in foreign territory is held by its people and comes free in conversation (core concept 6.3).
        var heldBy = danger.Kind == ScoutDangerKind.Territory ? danger.SourceId : null;
        if (heldBy != null) selfReturnDay = null;
        var id = $"missing-{mission.Id}";
        game.World.AddMissingScout(new MissingScoutState(id, mission.Id, members, danger.Coord, danger.WorldDay, holdsOutUntil,
            selfReturnDay, mission.SentFromBase, game.Expedition.ExpeditionNumber, heldBy));

        // The marker covers the rough area; the real spot lies inside it, not necessarily in its middle.
        var around = new[] { danger.Coord }.Concat(danger.Coord.Neighbors()).ToList();
        var center = around[SeededChance.Pick(seed, around.Count, "scout-missing-area", mission.Id)];
        game.Knowledge.LearnMissingScout(new KnownMissingScoutState(id, members.Select(member => member.Name), center, ScoutMissingRules.MarkerRadius, danger.WorldDay));

        RecordDeliveredOutcome(game, mission, ScoutMissionStatus.Missing, null, wasAlreadyOverdue: false);
        results.Add(new ScoutMissionResolutionResult(mission.Id, ScoutMissionStatus.Missing, null, mission.EncounterSummary));
    }

    /// <summary>Missing scouts whose day has come make it back alone, injured, to whoever sent them.</summary>
    private void ReturnMissingScoutsAlone(GameState game, List<ScoutMissionResolutionResult> results)
    {
        var day = game.World.WorldDay;
        foreach (var missing in game.World.MissingScouts.Where(item => item.SelfReturnDay <= day).ToList())
        {
            var mission = game.ScoutMissions.FirstOrDefault(item => item.Id == missing.MissionId);
            var toExpedition = !missing.SentFromBase && game.Expedition.Status == ExpeditionStatus.Active
                && game.Expedition.ExpeditionNumber == missing.ExpeditionNumber;
            foreach (var member in missing.Members)
            {
                if (toExpedition && game.Expedition.FindMember(member.Id) is { } expeditionMember)
                {
                    expeditionMember.SetStatus(ExpeditionMemberStatus.Injured);
                    expeditionMember.GainExperience(MemberExperience.DangerPoints);
                }
                else if (game.Roster.FindMember(member.Id) is { } rosterMember)
                {
                    rosterMember.SetStatus(ExpeditionMemberStatus.Injured);
                    rosterMember.GainExperience(MemberExperience.DangerPoints);
                }
            }

            Resolve(game, missing);
            if (mission == null) continue;
            var names = missing.Members.Select(member => member.Name).ToList();
            mission.RecordEncounter(true, scoutTexts.Format(ScoutTextResolver.MissingReturnedAlone, names));
            mission.SetStatus(ScoutMissionStatus.ReturnedInjured);
            var report = DeliverReport(game, mission, ScoutMissionStatus.ReturnedInjured, toBase: !toExpedition);
            RecordDeliveredOutcome(game, mission, ScoutMissionStatus.ReturnedInjured, report, wasAlreadyOverdue: true);
            results.Add(new ScoutMissionResolutionResult(mission.Id, ScoutMissionStatus.ReturnedInjured, report));
        }
    }

    /// <summary>
    /// An expedition that comes next to a missing scout's spot finds them: injured while they hold
    /// out, dead afterwards (core concept 6.3). Returns what was found, in words.
    /// </summary>
    public IReadOnlyList<string> FindMissingScoutsNear(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var found = new List<string>();
        if (game.Expedition.Status != ExpeditionStatus.Active) return found;
        var day = game.World.WorldDay;
        foreach (var missing in game.World.MissingScouts.Where(item => item.HeldByFactionId == null && item.Coord.DistanceTo(game.Expedition.Position) <= 1).ToList())
        {
            var alive = missing.IsAliveOn(day);
            var mission = game.ScoutMissions.FirstOrDefault(item => item.Id == missing.MissionId);
            foreach (var member in missing.Members)
            {
                var rosterMember = game.Roster.FindMember(member.Id);
                var expeditionMember = game.Expedition.FindMember(member.Id);
                if (alive)
                {
                    if (expeditionMember == null)
                    {
                        expeditionMember = new ExpeditionMemberState(member.Id, member.Name, member.Role, ExpeditionMemberStatus.Injured,
                            rosterMember?.Stars ?? member.Stars, rosterMember?.Experience ?? member.Experience);
                        game.Expedition.AddMember(expeditionMember);
                        rosterMember?.SetStatus(ExpeditionMemberStatus.Assigned);
                    }

                    expeditionMember.SetStatus(ExpeditionMemberStatus.Injured);
                    expeditionMember.GainExperience(MemberExperience.DangerPoints);
                }
                else
                {
                    expeditionMember?.SetStatus(ExpeditionMemberStatus.Dead);
                    rosterMember?.SetStatus(ExpeditionMemberStatus.Dead);
                }
            }

            Resolve(game, missing);
            var names = missing.Members.Select(member => member.Name).ToList();
            var text = scoutTexts.Format(alive ? ScoutTextResolver.MissingFoundAlive : ScoutTextResolver.MissingFoundDead, names);
            if (alive && mission != null) mission.SetStatus(ScoutMissionStatus.ReturnedInjured);
            game.Base.AddArchiveEntry($"Welttag {day}: {text}");
            found.Add(text);
        }

        return found;
    }

    internal static void Resolve(GameState game, MissingScoutState missing)
    {
        game.World.RemoveMissingScout(missing.Id);
        game.Knowledge.ForgetMissingScout(missing.Id);
    }

    private static MissingScoutMember MissingMember(GameState game, ScoutMissionState mission, string memberId)
    {
        if (mission.SentFromBase && game.Roster.FindMember(memberId) is { } rosterMember)
            return new MissingScoutMember(rosterMember.Id, rosterMember.Name, rosterMember.Role, rosterMember.Stars, rosterMember.Experience);
        if (!mission.SentFromBase && game.Expedition.FindMember(memberId) is { } expeditionMember)
            return new MissingScoutMember(expeditionMember.Id, expeditionMember.Name, expeditionMember.Role, expeditionMember.StarLevel, expeditionMember.Experience);
        return new MissingScoutMember(memberId, memberId, ExpeditionMemberRole.Scout, 0, 0);
    }

    private string Narrate(GameState game, ScoutMissionState mission, ScoutDanger danger, ScoutDangerResult result)
    {
        var names = mission.ScoutMemberIds.Select(id => ScoutName(game, mission, id)).ToList();
        string what;
        switch (danger.Kind)
        {
            case ScoutDangerKind.Territory:
                var faction = game.FindFaction(danger.SourceId);
                what = faction != null && faction.ContactStatus != FactionContactStatus.Unknown
                    ? scoutTexts.Text(ScoutTextResolver.DangerFactionTerritory, ("faction", faction.Name))
                    : scoutTexts.Text(ScoutTextResolver.DangerForeignTerritory);
                break;
            default:
                var definition = hazards.Find(game.World.FindHazard(danger.SourceId)?.DefinitionId ?? string.Empty);
                what = definition == null ? scoutTexts.Text(ScoutTextResolver.DangerUnknown) : hazardTexts?.Name(definition) ?? definition.Id;
                break;
        }

        var opening = scoutTexts.Text(ScoutTextResolver.DangerOpening, ("direction", DirectionText(mission.Direction)), ("danger", what));
        var outcome = result switch
        {
            ScoutDangerResult.Late => ScoutTextResolver.DangerLate,
            ScoutDangerResult.Injured => ScoutTextResolver.DangerInjured,
            ScoutDangerResult.Missing when danger.Kind == ScoutDangerKind.Territory => ScoutTextResolver.MissingVanishedTerritory,
            ScoutDangerResult.Missing => ScoutTextResolver.MissingVanished,
            _ => ScoutTextResolver.DangerThrough
        };
        return $"{opening} {scoutTexts.Format(outcome, names)}";
    }

    private static int ScoutStars(GameState game, ScoutMissionState mission, string memberId) => mission.SentFromBase
        ? game.Roster.FindMember(memberId)?.Stars ?? 0
        : game.Expedition.FindMember(memberId)?.StarLevel ?? 0;

    private static string ScoutName(GameState game, ScoutMissionState mission, string memberId) => mission.SentFromBase
        ? game.Roster.FindMember(memberId)?.Name ?? memberId
        : game.Expedition.FindMember(memberId)?.Name ?? memberId;

    private static void GainScoutExperience(GameState game, ScoutMissionState mission, string memberId, int points)
    {
        if (mission.SentFromBase) game.Roster.FindMember(memberId)?.GainExperience(points);
        else game.Expedition.FindMember(memberId)?.GainExperience(points);
    }

    /// <summary>
    /// Resolves reconnaissance around the current location immediately. It deliberately creates no
    /// travelling mission: local scouting spends today's movement but does not take a scout away
    /// from the expedition or advance world time.
    /// </summary>
    public ScoutReportState ResolveLocalSurroundings(GameState game, string locationId, IReadOnlyList<string> scoutMemberIds)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (string.IsNullOrWhiteSpace(locationId)) throw new ArgumentException("Location id must not be empty.", nameof(locationId));
        if (scoutMemberIds == null || scoutMemberIds.Count == 0) throw new ArgumentException("At least one scout is required.", nameof(scoutMemberIds));

        var mission = new ScoutMissionState(
            $"scout-local-{game.Knowledge.ScoutReports.Count + 1}",
            scoutMemberIds,
            game.Expedition.Position,
            ScoutDirection.North,
            durationDays: 1,
            expectedReturnWorldDay: game.World.WorldDay,
            ScoutMissionFocus.FactionSigns,
            ScoutMissionBehavior.Cautious,
            targetLocationId: locationId,
            missionTypeId: "location-surroundings");
        var report = CreateReport(game, mission, ScoutMissionStatus.Returned);
        game.Knowledge.AddScoutReport(report);
        RecordDeliveredOutcome(game, mission, ScoutMissionStatus.Returned, report, wasAlreadyOverdue: false);
        AddLocationSurroundingsEvidence(game, mission, report);
        if (report.Leads.Count > 0 && game.Knowledge.ClaimKnowledgeSource(ScoutKnowledgeSourceId(mission)))
        {
            game.Expedition.AddUnsecuredKnowledge(3);
        }

        return report;
    }

    private static void RecordDeliveredOutcome(GameState game, ScoutMissionState mission, ScoutMissionStatus outcome,
        ScoutReportState? report, bool wasAlreadyOverdue)
    {
        var returned = outcome is ScoutMissionStatus.Returned or ScoutMissionStatus.ReturnedInjured;
        var deliveredStatus = outcome switch
        {
            ScoutMissionStatus.Returned => DeliveredScoutStatus.Unhurt,
            ScoutMissionStatus.ReturnedInjured => DeliveredScoutStatus.Injured,
            ScoutMissionStatus.Overdue => DeliveredScoutStatus.Overdue,
            ScoutMissionStatus.Missing => DeliveredScoutStatus.Missing,
            _ => DeliveredScoutStatus.Missing
        };
        var actualReturnWorldDay = returned ? game.World.WorldDay : (int?)null;
        var wasOverdue = outcome == ScoutMissionStatus.Overdue || wasAlreadyOverdue ||
            actualReturnWorldDay > mission.ExpectedReturnWorldDay;
        var participants = mission.ScoutMemberIds.Select(memberId =>
            new DeliveredMissionParticipantOutcome(memberId, returned, deliveredStatus));
        game.Knowledge.RecordDeliveredMissionOutcome(new DeliveredMissionOutcomeState(
            $"{mission.Id}:delivery:{game.World.WorldDay}:{outcome}", mission.Id, outcome,
            mission.ExpectedReturnWorldDay, game.World.WorldDay, actualReturnWorldDay, wasOverdue,
            participants, deliveredReportIds: report == null ? null : new[] { report.Id }));
    }

    private static void ApplyMemberOutcome(GameState game, ScoutMissionState mission, ScoutMissionStatus outcome)
    {
        foreach (var memberId in mission.ScoutMemberIds)
        {
            ExpeditionMemberStatus? status = outcome switch
            {
                ScoutMissionStatus.Returned => ExpeditionMemberStatus.Available,
                ScoutMissionStatus.ReturnedInjured => ExpeditionMemberStatus.Injured,
                ScoutMissionStatus.Missing => ExpeditionMemberStatus.Missing,
                ScoutMissionStatus.Overdue => ExpeditionMemberStatus.Assigned,
                _ => null
            };
            if (!status.HasValue) continue;
            if (mission.SentFromBase) game.Roster.FindMember(memberId)?.SetStatus(status.Value);
            else game.Expedition.FindMember(memberId)?.SetStatus(status.Value);
        }
    }

    private ScoutReportState CreateReport(GameState game, ScoutMissionState mission, ScoutMissionStatus outcome)
    {
        var sampledCoords = BuildRelatedCoords(game, mission);
        var reliability = ReliabilityFor(game, mission, outcome);
        var template = scoutContent?.FindReport(mission, outcome);
        var title = template?.Title ?? $"Scout report: {mission.Direction} {mission.Focus}";
        var body = template?.Body ?? (outcome == ScoutMissionStatus.ReturnedInjured
            ? "Die Kundschafter kamen verletzt zurück. Ihre Notizen sind lückenhaft, nennen aber Zeichen, die sich zu prüfen lohnen."
            : "Die Kundschafter berichten von Gelände, Zeichen und möglichen Wegen.");
        if (mission.EncounterSummary != null) body = mission.EncounterSummary + " " + body;

        // A report tells hints, never solutions; what it says is true (core concept 6.3).
        var hints = new List<string> { template?.Hint ?? HintFor(mission) };
        var leads = BuildLeads(game, mission, sampledCoords, reliability);
        hints.AddRange(leads.Select(lead => lead.Summary));
        hints.AddRange(LearnRouteHazards(game, mission));
        hints.AddRange(PinpointMissingScouts(game, mission));

        return new ScoutReportState(
            $"scout-report-{game.Knowledge.ScoutReports.Count + 1}",
            mission.Id,
            title,
            body,
            reliability,
            Array.Empty<HexCoord>(),
            hints,
            leads);
    }

    /// <summary>Scouts looking for missing people find the exact spot of missing scouts near their route.</summary>
    private IEnumerable<string> PinpointMissingScouts(GameState game, ScoutMissionState mission)
    {
        if (mission.MissionTypeId != "directional-recon" || mission.Focus != ScoutMissionFocus.MissingPersons) yield break;
        var offset = mission.Direction.ToScoutOffset();
        foreach (var missing in game.World.MissingScouts.Where(item => item.MissionId != mission.Id).ToList())
        {
            var near = Enumerable.Range(1, mission.DurationDays)
                .Any(step => OffsetFromOrigin(mission.Origin, offset, step).DistanceTo(missing.Coord) <= ScoutMissingRules.SearchRange);
            if (!near) continue;
            var names = missing.Members.Select(member => member.Name).ToList();
            if (missing.HeldByFactionId != null)
            {
                var known = game.Knowledge.FindMissingScout(missing.Id);
                game.Knowledge.LearnMissingScout(new KnownMissingScoutState(missing.Id, names, known?.AreaCenter ?? missing.Coord,
                    known?.AreaRadius ?? ScoutMissingRules.MarkerRadius, game.World.WorldDay, missing.HeldByFactionId));
                var faction = game.FindFaction(missing.HeldByFactionId);
                yield return scoutTexts.Format(ScoutTextResolver.MissingTracedToFaction, names, DirectionText(mission.Direction), faction?.Name ?? missing.HeldByFactionId);
                continue;
            }

            game.Knowledge.LearnMissingScout(new KnownMissingScoutState(missing.Id, names, missing.Coord, 0, game.World.WorldDay));
            yield return scoutTexts.Format(ScoutTextResolver.MissingPinpointed, names, DirectionText(mission.Direction));
        }
    }

    /// <summary>Weather and dangerous paths the scouts saw along their route become known hazards.</summary>
    private IEnumerable<string> LearnRouteHazards(GameState game, ScoutMissionState mission)
    {
        if (mission.MissionTypeId != "directional-recon") yield break;
        var range = mission.Focus == ScoutMissionFocus.Hazards ? 2 : 1;
        var offset = mission.Direction.ToScoutOffset();
        var sentDay = mission.ExpectedReturnWorldDay - mission.DurationDays;
        var today = game.World.WorldDay;
        foreach (var hazard in game.World.Hazards.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var definition = hazards.Find(hazard.DefinitionId);
            if (definition == null || hazard.Footprint.IsOverOn(today) || game.Knowledge.FindHazard(hazard.Id) != null) continue;
            int? seenDay = null;
            for (var step = 1; step <= mission.DurationDays && seenDay == null; step++)
            {
                var day = sentDay + step;
                if (hazard.Footprint.WithinRangeOn(OffsetFromOrigin(mission.Origin, offset, step), range, day)) seenDay = day;
            }

            if (seenDay == null) continue;
            game.Knowledge.LearnHazard(new KnownHazardState(hazard.Id, hazard.DefinitionId, hazard.Footprint, seenDay.Value, HazardKnowledgeSource.Scout));
            yield return $"Gesehen im {DirectionText(mission.Direction)}: {hazardTexts?.Name(definition) ?? definition.Id}.";
        }
    }

    private IReadOnlyList<ScoutLeadState> BuildLeads(GameState game, ScoutMissionState mission, IReadOnlyList<HexCoord> sampledCoords, int reliability)
    {
        if (mission.MissionTypeId == "location-surroundings")
        {
            var location = game.World.Locations.FirstOrDefault(item => item.Id == mission.TargetLocationId);
            if (location == null) return Array.Empty<ScoutLeadState>();
            var relation = location.FactionRelations.FirstOrDefault();
            var faction = relation == null ? null : game.FindFaction(relation.FactionId);
            var symbolId = factionSignatures?.FindForProfile(faction?.SignatureProfileId)?.Id;
            var summary = relation == null
                ? "In der unmittelbaren Umgebung finden sich keine eindeutigen Spuren regelmaessiger Kontrolle."
                : "In der unmittelbaren Umgebung finden sich wiederkehrende Zeichen, Nutzungsspuren oder Beobachtungspunkte.";
            return new[] { new ScoutLeadState(ScoutLeadKind.LocalContext, ScoutLeadScope.Local, mission.Direction, reliability, summary, symbolId, location.Id) };
        }

        var leads = new List<ScoutLeadState>();
        foreach (var location in game.World.Locations)
        {
            if (!location.Anchor.Coords.Any(sampledCoords.Contains) || game.Knowledge.GetTileKnowledge(location.Coord) == KnowledgeLevel.Confirmed)
            {
                continue;
            }

            // Experienced or bold scouts, or those looking for places, bring the name and the spot.
            var stars = mission.ScoutMemberIds.Select(id => ScoutStars(game, mission, id)).DefaultIfEmpty(0).Max();
            var named = stars >= 3 || mission.Behavior == ScoutMissionBehavior.Bold || mission.Focus == ScoutMissionFocus.Ruins;
            if (named) game.Knowledge.PromoteTileKnowledge(location.Coord, KnowledgeLevel.Reported);
            leads.Add(new ScoutLeadState(
                ScoutLeadKind.LocationSighting,
                ScoutLeadScope.Directional,
                mission.Direction,
                reliability,
                named
                    ? $"Im {DirectionText(mission.Direction)} liegt {location.Name}."
                    : $"Irgendwo im {DirectionText(mission.Direction)} liegt eine auffällige Struktur oder Spur. Sie ist nicht bestätigt.",
                sourceLocationId: named ? location.Id : null));
            break;
        }

        foreach (var danger in FindDangers(game, mission).Where(item => item.Kind == ScoutDangerKind.Territory))
        {
            var faction = game.FindFaction(danger.SourceId);
            var symbolId = factionSignatures?.FindForProfile(faction?.SignatureProfileId)?.Id;
            var owner = faction != null && faction.ContactStatus != FactionContactStatus.Unknown ? $"das Gebiet von {faction.Name}" : "fremdes Gebiet";
            leads.Add(new ScoutLeadState(ScoutLeadKind.FactionSignature, ScoutLeadScope.Directional, mission.Direction, reliability,
                $"Im {DirectionText(mission.Direction)} beginnt {owner}. Grenzzeichen und Spuren sind zu sehen.", symbolId));
        }

        if (leads.Count == 0)
        {
            leads.Add(new ScoutLeadState(LeadKindFor(mission.Focus), ScoutLeadScope.Directional, mission.Direction, reliability, HintFor(mission)));
        }

        return leads;
    }

    private static IReadOnlyList<HexCoord> BuildRelatedCoords(GameState game, ScoutMissionState mission)
    {
        var coords = new List<HexCoord>();
        var seen = new HashSet<HexCoord>();
        var offset = mission.Direction.ToScoutOffset();
        for (var step = 1; step <= mission.DurationDays; step++)
        {
            var routeCenter = OffsetFromOrigin(mission.Origin, offset, step);
            AddReportedCoord(game, coords, seen, routeCenter);

            foreach (var neighbor in routeCenter.Neighbors())
            {
                AddReportedCoord(game, coords, seen, neighbor);
            }
        }

        return coords;
    }

    private static HexCoord OffsetFromOrigin(HexCoord origin, HexCoord offset, int steps)
    {
        return new HexCoord(origin.Q + offset.Q * steps, origin.R + offset.R * steps);
    }

    private static void AddReportedCoord(GameState game, List<HexCoord> coords, HashSet<HexCoord> seen, HexCoord coord)
    {
        if (!game.World.Map.Contains(coord) || !seen.Add(coord))
        {
            return;
        }

        coords.Add(coord);
    }

    private static string ScoutKnowledgeSourceId(ScoutMissionState mission)
    {
        return $"scout-report:{mission.MissionTypeId}:{mission.TargetLocationId ?? "directional"}:{mission.Origin.Q}:{mission.Origin.R}:{mission.Direction}:{mission.DurationDays}:{mission.Focus}";
    }

    private static int ReliabilityFor(GameState game, ScoutMissionState mission, ScoutMissionStatus outcome)
    {
        var starLevel = mission.ScoutMemberIds
            .Select(id => ScoutStars(game, mission, id))
            .DefaultIfEmpty(0)
            .Average();
        var reliability = 58 + (int)Math.Round(starLevel * 11) + (mission.Behavior == ScoutMissionBehavior.Cautious ? 8 : 0) - Math.Max(0, mission.DurationDays - 1) * 4;
        if (outcome == ScoutMissionStatus.ReturnedInjured)
        {
            reliability -= 20;
        }
        return Math.Max(25, Math.Min(92, reliability));
    }

    private static string HintFor(ScoutMissionState mission)
    {
        switch (mission.Focus)
        {
            case ScoutMissionFocus.Route:
                return "Route signs suggest a possible path, but obstacles may be missing from the report.";
            case ScoutMissionFocus.Resources:
                return "The scouts noted resource traces near the edge of their route.";
            case ScoutMissionFocus.FactionSigns:
                return "The scouts found signs that may mark faction presence or territorial warnings.";
            case ScoutMissionFocus.Ruins:
                return "The scouts describe old stonework and sealed structures, but details are uncertain.";
            case ScoutMissionFocus.Hazards:
                return "Die Kundschafter achteten auf Wetter, Hänge und Sümpfe entlang des Weges.";
            case ScoutMissionFocus.MissingPersons:
                return "Die Kundschafter suchten entlang des Weges nach Spuren von Vermissten.";
            default:
                return "The scouts sketched terrain and visibility from the route.";
        }
    }

    private static ScoutLeadKind LeadKindFor(ScoutMissionFocus focus)
    {
        return focus switch
        {
            ScoutMissionFocus.Route => ScoutLeadKind.RouteHint,
            ScoutMissionFocus.FactionSigns => ScoutLeadKind.FactionSignature,
            ScoutMissionFocus.Ruins => ScoutLeadKind.LocationSighting,
            ScoutMissionFocus.Resources => ScoutLeadKind.EnvironmentalChange,
            ScoutMissionFocus.Hazards => ScoutLeadKind.HazardIndication,
            _ => ScoutLeadKind.WitnessTrace
        };
    }

    private static string DirectionText(ScoutDirection direction)
    {
        return direction switch
        {
            ScoutDirection.North => "Norden",
            ScoutDirection.NorthEast => "Nordosten",
            ScoutDirection.East => "Osten",
            ScoutDirection.SouthEast => "Südosten",
            ScoutDirection.South => "Süden",
            ScoutDirection.SouthWest => "Südwesten",
            ScoutDirection.West => "Westen",
            ScoutDirection.NorthWest => "Nordwesten",
            _ => "gewählten Sektor"
        };
    }

    private void AddLocationSurroundingsEvidence(GameState game, ScoutMissionState mission, ScoutReportState report)
    {
        if (string.IsNullOrWhiteSpace(mission.TargetLocationId))
        {
            return;
        }

        var location = game.World.Locations.FirstOrDefault(item => item.Id == mission.TargetLocationId);
        if (location == null)
        {
            return;
        }

        var relation = location.FactionRelations.FirstOrDefault();
        var definitionId = relation == null
            ? "evidence-location-surroundings-quiet"
            : location.EvidenceSeedIds.FirstOrDefault() ?? "evidence-location-surroundings-signs";
        var fallbackText = relation == null
            ? "Die Scouts fanden keine eindeutigen Zeichen, dass jemand diesen Ort regelmaessig kontrolliert."
            : "Die Scouts fanden wiederkehrende Zeichen, Wege oder Spuren. Jemand scheint diesen Ort zu beachten.";
        var definition = evidenceDefinitions?.Find(definitionId);
        var text = definition?.ScoutReportText ?? fallbackText;
        var signatureId = definition?.SymbolId;
        if (relation != null)
        {
            var faction = game.FindFaction(relation.FactionId);
            signatureId = factionSignatures?.FindForProfile(faction?.SignatureProfileId)?.Id ?? signatureId;
        }
        var evidenceId = $"evidence-scout-{report.Id}-{location.Id}";
        game.Knowledge.AddEvidence(new EvidenceState(
            evidenceId,
            definitionId,
            EvidenceSourceKind.ScoutReport,
            EvidenceKnowledgeState.Reported,
            text,
            subjectLocationId: location.Id,
            symbolId: signatureId,
            confidence: report.Reliability));

        if (relation != null)
        {
            game.World.EscalateFactionAwareness(relation.FactionId, $"location-region:{location.Id}");
        }
    }

    private void AddDirectionalLeadEvidence(GameState game, ScoutMissionState mission, ScoutReportState report)
    {
        if (mission.MissionTypeId != "directional-recon" || report.Leads.Count == 0) return;
        var lead = report.Leads[0];
        var definitionId = lead.Kind switch
        {
            ScoutLeadKind.LocationSighting => "evidence-directional-location-sighting",
            ScoutLeadKind.RouteHint => "evidence-directional-route-hint",
            ScoutLeadKind.FactionSignature => "evidence-directional-sign-trace",
            ScoutLeadKind.EnvironmentalChange => "evidence-directional-environmental-change",
            ScoutLeadKind.HazardIndication => "evidence-directional-hazard-trace",
            _ => "evidence-directional-witness-trace"
        };
        var definition = evidenceDefinitions?.Find(definitionId);
        var text = definition?.ScoutReportText ?? lead.Summary;
        game.Knowledge.AddEvidence(new EvidenceState(
            $"evidence-scout-{report.Id}-directional",
            definitionId,
            EvidenceSourceKind.ScoutReport,
            EvidenceKnowledgeState.Reported,
            text,
            symbolId: lead.SymbolId,
            confidence: lead.Confidence));
    }
}
}
