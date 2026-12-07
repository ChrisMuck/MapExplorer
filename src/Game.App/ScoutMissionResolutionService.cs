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
        HazardTextResolver? hazardTexts = null)
    {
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
        foreach (var mission in game.ScoutMissions.ToList())
        {
            if (mission.Status == ScoutMissionStatus.Active)
            {
                if (day < mission.ExpectedReturnWorldDay) continue;
                var outcome = DecideOnRoute(game, mission);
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
    private ScoutMissionStatus DecideOnRoute(GameState game, ScoutMissionState mission)
    {
        if (mission.MissionTypeId == "location-surroundings") return ScoutMissionStatus.Returned;
        var dangers = FindDangers(game, mission);
        if (dangers.Count == 0)
        {
            mission.RecordEncounter(false, null);
            return ScoutMissionStatus.Returned;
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
                return ScoutMissionStatus.Missing;
            case ScoutDangerResult.Injured:
                return ScoutMissionStatus.ReturnedInjured;
            case ScoutDangerResult.Late:
                mission.DelayUntil(mission.ExpectedReturnWorldDay + ScoutDangerRules.DelayDays(worst.Severity));
                return ScoutMissionStatus.Overdue;
            default:
                return ScoutMissionStatus.Returned;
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
            report = CreateReport(game, mission, outcome);
            game.Knowledge.AddScoutReport(report);
            AddLocationSurroundingsEvidence(game, mission, report);
            AddDirectionalLeadEvidence(game, mission, report);
            if (report.Leads.Count > 0 && game.Knowledge.ClaimKnowledgeSource(ScoutKnowledgeSourceId(mission)))
            {
                var points = outcome == ScoutMissionStatus.ReturnedInjured ? 2 : 3;
                if (mission.SentFromBase) game.Base.AddKnowledgePoints(points);
                else game.Expedition.AddUnsecuredKnowledge(points);
            }
        }

        RecordDeliveredOutcome(game, mission, outcome, report, wasAlreadyOverdue);
        results.Add(new ScoutMissionResolutionResult(mission.Id, outcome, report));
    }

    private string Narrate(GameState game, ScoutMissionState mission, ScoutDanger danger, ScoutDangerResult result)
    {
        var names = mission.ScoutMemberIds.Select(id => ScoutName(game, mission, id)).ToList();
        var who = string.Join(" und ", names);
        var plural = names.Count > 1;
        string what;
        switch (danger.Kind)
        {
            case ScoutDangerKind.Territory:
                var faction = game.FindFaction(danger.SourceId);
                what = faction != null && faction.ContactStatus != FactionContactStatus.Unknown ? $"das Gebiet von {faction.Name}" : "fremdes Gebiet";
                break;
            default:
                var definition = hazards.Find(game.World.FindHazard(danger.SourceId)?.DefinitionId ?? string.Empty);
                what = definition == null ? "eine Gefahr" : hazardTexts?.Name(definition) ?? definition.Id;
                break;
        }

        var opening = $"Auf dem Weg nach {DirectionText(mission.Direction)} drohte Gefahr: {what}.";
        return result switch
        {
            ScoutDangerResult.Late => $"{opening} {who} {(plural ? "mussten warten und kamen" : "musste warten und kam")} später zurück.",
            ScoutDangerResult.Injured => $"{opening} {who} {(plural ? "haben sich dabei verletzt" : "hat sich dabei verletzt")}.",
            ScoutDangerResult.Missing => $"{opening} Von {who} fehlt seitdem jede Spur.",
            _ => $"{opening} {who} {(plural ? "kamen" : "kam")} gut hindurch."
        };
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
