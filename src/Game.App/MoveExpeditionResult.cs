#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

public sealed class MoveExpeditionResult
{
    private MoveExpeditionResult(bool success, HexCoord? from, HexCoord? to, int cost,
        IEnumerable<SceneDescriptionResult>? arrivalScenes, string? error,
        IEnumerable<HazardWarning>? hazardWarnings = null,
        IEnumerable<string>? hazardWarningTexts = null,
        IEnumerable<HazardOutcome>? hazardOutcomes = null,
        IEnumerable<KnownHazardState>? noticedHazards = null,
        bool needsHazardConfirmation = false,
        IEnumerable<string>? foundMissingScouts = null,
        IEnumerable<string>? followedLeads = null)
    {
        Success = success;
        FollowedLeads = (followedLeads ?? Enumerable.Empty<string>()).ToList();
        FoundMissingScouts = (foundMissingScouts ?? Enumerable.Empty<string>()).ToList();
        HazardWarnings = (hazardWarnings ?? Enumerable.Empty<HazardWarning>()).ToList();
        HazardWarningTexts = (hazardWarningTexts ?? Enumerable.Empty<string>()).ToList();
        HazardOutcomes = (hazardOutcomes ?? Enumerable.Empty<HazardOutcome>()).ToList();
        NoticedHazards = (noticedHazards ?? Enumerable.Empty<KnownHazardState>()).ToList();
        NeedsHazardConfirmation = needsHazardConfirmation;
        From = from;
        To = to;
        Cost = cost;
        ArrivalScenes = (arrivalScenes ?? Enumerable.Empty<SceneDescriptionResult>()).ToList();
        Error = error;
    }

    public bool Success { get; }

    public HexCoord? From { get; }

    public HexCoord? To { get; }

    public int Cost { get; }

    public IReadOnlyList<SceneDescriptionResult> ArrivalScenes { get; }

    public string? Error { get; }

    /// <summary>
    /// The step leads into known hazards and was not taken. The player sees the fixed consequences
    /// and repeats the move with confirmation (core concept 8).
    /// </summary>
    public bool NeedsHazardConfirmation { get; }

    /// <summary>Known hazards on the destination and what they do to this group.</summary>
    public IReadOnlyList<HazardWarning> HazardWarnings { get; }

    /// <summary>Player text for each warning, e.g. "Geröllpass: −2 Vorräte".</summary>
    public IReadOnlyList<string> HazardWarningTexts { get; }

    /// <summary>What the hazards did after the expedition went anyway.</summary>
    public IReadOnlyList<HazardOutcome> HazardOutcomes { get; }

    /// <summary>Hazards the expedition noticed for the first time after this step.</summary>
    public IReadOnlyList<KnownHazardState> NoticedHazards { get; }

    /// <summary>Missing scouts the expedition found next to this step, in words (core concept 6.3).</summary>
    public IReadOnlyList<string> FoundMissingScouts { get; }

    /// <summary>Leads the expedition followed with this step: their places are now known (core concept 4.2).</summary>
    public IReadOnlyList<string> FollowedLeads { get; }

    public static MoveExpeditionResult Moved(HexCoord from, HexCoord to, int cost,
        IEnumerable<SceneDescriptionResult>? arrivalScenes = null,
        IEnumerable<HazardOutcome>? hazardOutcomes = null,
        IEnumerable<KnownHazardState>? noticedHazards = null,
        IEnumerable<string>? foundMissingScouts = null,
        IEnumerable<string>? followedLeads = null)
    {
        return new MoveExpeditionResult(true, from, to, cost, arrivalScenes, null,
            hazardOutcomes: hazardOutcomes, noticedHazards: noticedHazards, foundMissingScouts: foundMissingScouts, followedLeads: followedLeads);
    }

    public static MoveExpeditionResult ConfirmHazards(HexCoord from, HexCoord to, IReadOnlyList<HazardWarning> warnings, IEnumerable<string> warningTexts)
    {
        return new MoveExpeditionResult(false, from, to, 0, null, "The destination has known hazards; confirm to go anyway.",
            warnings, warningTexts, needsHazardConfirmation: true);
    }

    public static MoveExpeditionResult Rejected(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("Rejected movement needs an error message.", nameof(error));
        }

        return new MoveExpeditionResult(false, null, null, 0, null, error);
    }
}
}
