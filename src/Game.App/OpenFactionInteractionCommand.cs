#nullable enable
using System;
using Game.Core;

namespace Game.App
{

public sealed class OpenFactionInteractionCommand
{
    private readonly AuthoredFactionOfferService? authoredOfferService;
    private readonly FactionContactSceneResolver? sceneResolver;
    private readonly FactionContactProfileService? contactProfileService;
    private readonly FactionProfileDefinitionSet? profiles;
    private readonly HeldScoutService heldScouts;

    public OpenFactionInteractionCommand(AuthoredFactionOfferService? authoredOfferService = null,
        FactionContactSceneResolver? sceneResolver = null, FactionContactProfileService? contactProfileService = null,
        FactionProfileDefinitionSet? profiles = null,
        HeldScoutService? heldScouts = null)
    {
        this.profiles = profiles;
        this.heldScouts = heldScouts ?? new HeldScoutService();
        this.authoredOfferService = authoredOfferService;
        this.sceneResolver = sceneResolver;
        this.contactProfileService = contactProfileService;
    }

    public FactionInteractionResult Execute(GameState game, string factionId, HexCoord coord)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        if (string.IsNullOrWhiteSpace(factionId))
        {
            throw new ArgumentException("Faction id must not be empty.", nameof(factionId));
        }

        var faction = game.FindFaction(factionId);
        if (faction == null)
        {
            return FactionInteractionResult.Rejected("Unknown faction.");
        }

        // Below the level at which these people talk, the encounter stays closed and the player learns why (core concept 5.3).
        var refusal = RefusalFor(game, faction);
        if (refusal != null)
        {
            return FactionInteractionResult.Rejected(refusal);
        }

        var interaction = CreateInteraction(game, faction, coord);
        game.SetActiveFactionInteraction(interaction);
        faction.AddMemory($"interaction-opened:{game.Expedition.ExpeditionNumber}:{game.World.WorldDay}:{coord.Q}:{coord.R}");

        var presentation = sceneResolver?.Resolve(game, interaction);
        var message = presentation?.Scene.Message ?? $"Contact opened with {interaction.Representative.DisplayName}.";
        var held = heldScouts.Reveal(game, faction);
        if (held.Count > 0) message += " " + string.Join(" ", held);
        return FactionInteractionResult.Opened(interaction, message, presentation);
    }

    private FactionInteractionState CreateInteraction(GameState game, FactionState faction, HexCoord coord)
    {
        var authored = contactProfileService?.Resolve(faction) ?? new FactionContactAuthoredPresentation(
            FactionRepresentativeRole.Watcher, "Beobachtende Person",
            "Eine vorsichtige Person tritt vor, deren Stellung innerhalb der Gruppe unklar bleibt.",
            "Wir hören euch an. Was danach geschieht, ist noch offen.");
        var representative = new FactionRepresentativeState(
            $"{faction.Id}-{authored.Role.ToString().ToLowerInvariant()}", faction.Id,
            authored.RepresentativeName, authored.Role, authored.Description);
        return new FactionInteractionState(
            $"interaction-{faction.Id}-{game.Expedition.ExpeditionNumber}-{game.World.WorldDay}",
            faction.Id,
            faction.Name,
            coord,
            representative,
            AttitudeFor(game, faction),
            authored.Dialogue,
            authoredOfferService?.BuildOffers(faction, game.ReputationOf(faction)) ?? Array.Empty<FactionOfferState>());
    }

    /// <summary>Why these people do not talk yet, or null when they do.</summary>
    public string? RefusalFor(GameState game, FactionState faction)
    {
        var level = game.ReputationOf(faction);
        if (level == ReputationLevel.Hostile)
        {
            return $"{faction.Name} sind der Expedition feindlich gesinnt. Niemand redet mit ihr; nur Taten können das wenden.";
        }

        var profile = profiles?.Find(faction.ReactionProfileId);
        var talksFrom = profile?.TalksFrom ?? ReputationLevel.Stranger;
        if (level >= talksFrom) return null;
        return profile?.RefusalText ?? $"Sie reden noch nicht mit der Expedition. Erst ab Ruf „{ReputationRules.Word(talksFrom)}“ bekommt sie ein Wort.";
    }

    private static string AttitudeFor(GameState game, FactionState faction) => FactionContactSceneResolver.AttitudeTag(game, faction) switch
    {
        "attitude:tense" => "Tense",
        "attitude:open" => "Open",
        _ => "Watchful"
    };

}
}
