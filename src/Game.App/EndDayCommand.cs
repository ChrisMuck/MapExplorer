#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

public sealed class EndDayCommand
{
    /// <summary>Morale lost for each day the supplies do not cover.</summary>
    public const int HungerMoraleLoss = 10;

    private readonly int suppliesPerDay;
    private readonly ScoutMissionResolutionService scoutMissionResolutionService;
    private readonly WorldPhaseService worldPhaseService;
    private readonly HazardService? hazardService;
    private readonly HazardTextResolver? hazardTexts;

    /// <param name="suppliesPerDay">Supplies the whole expedition eats per day away from base (core concept 8: one per day).</param>
    public EndDayCommand(
        int suppliesPerDay = 1,
        ScoutMissionResolutionService? scoutMissionResolutionService = null,
        WorldPhaseService? worldPhaseService = null,
        HazardService? hazardService = null,
        HazardTextResolver? hazardTexts = null)
    {
        this.hazardService = hazardService;
        this.hazardTexts = hazardTexts;
        if (suppliesPerDay < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(suppliesPerDay), suppliesPerDay, "Supply consumption must not be negative.");
        }

        this.suppliesPerDay = suppliesPerDay;
        this.scoutMissionResolutionService = scoutMissionResolutionService ?? new ScoutMissionResolutionService();
        this.worldPhaseService = worldPhaseService ?? new WorldPhaseService();
    }

    public EndDayResult Execute(GameState game)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        if (game.Expedition.Status != ExpeditionStatus.Active)
        {
            return EndDayResult.Rejected("Expedition is not active.");
        }

        var isAtBase = game.Expedition.Position == game.Base.Location;
        var consumed = isAtBase ? 0 : Math.Min(game.Expedition.Supplies, suppliesPerDay);
        var hungry = !isAtBase && suppliesPerDay > 0 && game.Expedition.Supplies < suppliesPerDay;
        if (!isAtBase)
        {
            game.Expedition.ConsumeSupplies(suppliesPerDay);
        }

        game.Expedition.AdvanceExpeditionDay();
        game.World.AdvanceDays(1);
        worldPhaseService.Resolve(game);

        // Weather develops with the world; the expedition looks at the sky and may be held in place.
        IReadOnlyList<KnownHazardState> noticed = Array.Empty<KnownHazardState>();
        string? heldBy = null;
        if (hazardService != null)
        {
            hazardService.DevelopWeather(game.World);
            noticed = hazardService.Observe(game);
            foreach (var known in noticed)
            {
                var definition = hazardService.Definitions.Find(known.DefinitionId);
                if (definition?.Kind == HazardKind.Weather) EnqueueWarningSign(game, definition, known);
            }

            var holding = hazardService.HoldingWeather(game);
            if (holding != null)
            {
                heldBy = holding.Known.HazardId;
                if (game.Expedition.MovementPoints > 0) game.Expedition.SpendMovementPoints(game.Expedition.MovementPoints);
            }
        }

        // Hunger instead of instant loss (core concept 8): the expedition is weakened, not lost.
        string? weakenedMemberId = null;
        if (hungry)
        {
            weakenedMemberId = ApplyHunger(game);
        }

        var scoutResolutions = scoutMissionResolutionService.ResolveDueMissions(game);
        foreach (var resolution in scoutResolutions)
        {
            game.Events.Enqueue(CreateScoutEvent(game, resolution));
        }

        return EndDayResult.Advanced(game.World.WorldDay, game.Expedition.ExpeditionDay, consumed, scoutResolutions,
            hungerDay: hungry, weakenedMemberId: weakenedMemberId, noticedHazards: noticed, heldByHazardId: heldBy);
    }

    private void EnqueueWarningSign(GameState game, HazardDefinition definition, KnownHazardState known)
    {
        var body = hazardTexts?.Notice(definition, known, game.Expedition.Position, game.World.WorldDay) ?? definition.Id;
        game.Events.Enqueue(new EventState(
            $"event-{game.Events.Events.Count + 1}",
            EventKind.WarningSign,
            hazardTexts?.Name(definition) ?? definition.Id,
            "Expedition",
            body,
            new[] { new EventOptionState("acknowledge", "Weiter", "Die Expedition hat das Vorzeichen gesehen.", EventOptionEffectKind.None) }));
    }

    private static string? ApplyHunger(GameState game)
    {
        game.Expedition.AdjustMorale(-HungerMoraleLoss);
        var weakened = ExpeditionHardship.WeakenFirstMember(game.Expedition);

        var body = weakened == null
            ? "Die Vorräte reichen nicht mehr. Alle hungern, die Stimmung sinkt."
            : $"Die Vorräte reichen nicht mehr. {weakened.Name} ist vom Hunger geschwächt und kann nicht mehr mit anpacken. Die Stimmung sinkt.";
        game.Events.Enqueue(new EventState(
            $"event-{game.Events.Events.Count + 1}",
            EventKind.Hunger,
            "Hunger",
            "Expedition",
            body,
            new[] { new EventOptionState("acknowledge", "Weiter", "Die Expedition zieht hungrig weiter.", EventOptionEffectKind.None) },
            game.Expedition.Position));
        return weakened?.Id;
    }

    private static EventState CreateScoutEvent(GameState game, ScoutMissionResolutionResult resolution)
    {
        var eventId = $"event-{game.Events.Events.Count + 1}";
        // Scout reports contain deliberately approximate leads. An event must not turn their
        // unseen sampled corridor into an exact player-visible map coordinate.
        HexCoord? coord = null;

        switch (resolution.Status)
        {
            case ScoutMissionStatus.Returned:
                return new EventState(
                    eventId,
                    EventKind.ScoutReport,
                    "Scout Report Returned",
                    "Scouts",
                    resolution.Report != null ? resolution.Report.Body : "A scout returned with a report.",
                    new[]
                    {
                        new EventOptionState("read", "Read report", "The scout report is ready in the reports panel.", EventOptionEffectKind.None),
                        new EventOptionState("archive", "Archive summary", "A scout report summary was archived.", EventOptionEffectKind.Archive)
                    },
                    coord);
            case ScoutMissionStatus.ReturnedInjured:
                return new EventState(
                    eventId,
                    EventKind.ScoutReport,
                    "Scout Returned Injured",
                    "Scouts",
                    resolution.Report != null ? resolution.Report.Body : "A scout returned injured.",
                    new[]
                    {
                        new EventOptionState("treat", "Treat and read report", "The injured scout's report was reviewed.", EventOptionEffectKind.None),
                        new EventOptionState("archive", "Archive injury note", "An injury note from the scout mission was archived.", EventOptionEffectKind.Archive)
                    },
                    coord);
            case ScoutMissionStatus.Overdue:
                return new EventState(
                    eventId,
                    EventKind.ScoutOverdue,
                    "Scout Overdue",
                    "Scouts",
                    "A scout has missed the expected return day. The route may be harder or more dangerous than reported.",
                    new[]
                    {
                        new EventOptionState("wait", "Wait one more day", "The expedition will wait and watch for the overdue scout.", EventOptionEffectKind.None),
                        new EventOptionState("archive", "Record risk", "The overdue scout was recorded as a route risk.", EventOptionEffectKind.Archive)
                    });
            case ScoutMissionStatus.Missing:
                return new EventState(
                    eventId,
                    EventKind.ScoutOverdue,
                    "Scout Missing",
                    "Scouts",
                    resolution.Summary ?? "A scout did not return. Their last route is now a dangerous unknown.",
                    new[]
                    {
                        new EventOptionState("archive", "Archive loss", "A missing scout has been added to the expedition archive.", EventOptionEffectKind.Archive),
                        new EventOptionState("acknowledge", "Acknowledge", "The expedition acknowledges the loss and continues.", EventOptionEffectKind.None)
                    });
            default:
                return new EventState(
                    eventId,
                    EventKind.ScoutReport,
                    "Scout Update",
                    "Scouts",
                    "The scout mission status changed.",
                    new[]
                    {
                        new EventOptionState("acknowledge", "Acknowledge", "The scout update was acknowledged.", EventOptionEffectKind.None)
                    },
                    coord);
        }
    }
}
}
