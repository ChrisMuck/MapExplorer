#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

public sealed class StartNewExpeditionCommand
{
    private readonly KnowledgeService knowledgeService = new KnowledgeService();

    /// <summary>Departure with full packs: the group carries as many supplies as it can (core concept 7.1).</summary>
    public StartNewExpeditionResult Execute(GameState game)
    {
        return Execute(game, null);
    }

    /// <summary>Departure with the chosen members and full packs.</summary>
    public StartNewExpeditionResult Execute(GameState game, IReadOnlyList<string>? selectedMemberIds)
    {
        return Depart(game, selectedMemberIds, supplies: null);
    }

    /// <summary>
    /// Departure with the chosen members and the supplies the player packed. Every person carries
    /// one supply, a carrier four; more than the group can carry is rejected. Medicine is not part
    /// of the load: every expedition takes the starting medicine plus what the base bought.
    /// </summary>
    public StartNewExpeditionResult Execute(GameState game, IReadOnlyList<string>? selectedMemberIds, int supplies)
    {
        return Depart(game, selectedMemberIds, supplies);
    }

    private StartNewExpeditionResult Depart(GameState game, IReadOnlyList<string>? selectedMemberIds, int? supplies)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        if (game.Expedition.Status == ExpeditionStatus.Active)
        {
            return StartNewExpeditionResult.Rejected("Current expedition is still active.");
        }

        if (!game.Base.CanStartNextExpedition(game.World.WorldDay))
        {
            var waitDays = Math.Max(0, game.Base.NextExpeditionAvailableWorldDay - game.World.WorldDay);
            return StartNewExpeditionResult.Rejected($"Next expedition is not ready. Wait {waitDays} day(s).");
        }

        var nextNumber = game.Expedition.ExpeditionNumber + 1;
        if (!TryBuildMembers(game, selectedMemberIds, nextNumber, out var members, out var memberError))
        {
            return StartNewExpeditionResult.Rejected(memberError!);
        }

        var memberList = members.ToList();
        if (memberList.Count == 0)
        {
            return StartNewExpeditionResult.Rejected("Select at least one expedition member.");
        }

        var capacity = ExpeditionReadiness.CarryCapacityFor(memberList.Select(member => member.Role));
        var packed = supplies ?? capacity;
        if (packed < 0)
        {
            return StartNewExpeditionResult.Rejected("Supplies must not be negative.");
        }

        if (packed > capacity)
        {
            return StartNewExpeditionResult.Rejected($"Die Gruppe kann nur {capacity} Vorräte tragen.");
        }

        var medicine = ExpeditionReadiness.StartingMedicine + game.Base.ConsumePendingExtraMedicine();
        var expedition = new ExpeditionState(
            nextNumber,
            game.Base.Location,
            memberList,
            expeditionDay: 1,
            movementPoints: ExpeditionState.MovementPointsPerDay,
            maxMovementPoints: ExpeditionState.MovementPointsPerDay,
            supplies: packed,
            medicine: medicine,
            morale: 70,
            capacity: capacity);

        game.SetExpedition(expedition);
        knowledgeService.RevealFromExpedition(game.World.Map, game.Knowledge, game.Base.Location);

        var archiveEntry =
            $"Expedition {nextNumber} departed with {memberList.Count} member(s), {packed} supplies and {medicine} medicine on world day {game.World.WorldDay}.";
        game.Base.AddArchiveEntry(archiveEntry);
        game.Base.MarkExpeditionDepartureArchivePoint();

        return StartNewExpeditionResult.Started(nextNumber, game.Base.Location, archiveEntry);
    }

    private static bool TryBuildMembers(
        GameState game,
        IReadOnlyList<string>? selectedMemberIds,
        int nextNumber,
        out IEnumerable<ExpeditionMemberState> members,
        out string? error)
    {
        error = null;
        if (selectedMemberIds != null && selectedMemberIds.Count > 0)
        {
            // More people wait at the base than there are places (core concept 7.1).
            if (selectedMemberIds.Count > game.Base.ExpeditionSlots)
            {
                members = Array.Empty<ExpeditionMemberState>();
                error = $"Die Expedition hat nur {game.Base.ExpeditionSlots} Plätze.";
                return false;
            }

            var built = new List<ExpeditionMemberState>();
            foreach (var id in selectedMemberIds)
            {
                var rosterMember = game.Roster.FindMember(id);
                if (rosterMember == null)
                {
                    members = Array.Empty<ExpeditionMemberState>();
                    error = $"Unknown roster member '{id}'.";
                    return false;
                }

                if (!rosterMember.IsAvailable)
                {
                    members = Array.Empty<ExpeditionMemberState>();
                    error = $"{rosterMember.Name} is not available for the expedition.";
                    return false;
                }

                built.Add(rosterMember.ToExpeditionMember());
            }

            members = built;
            return true;
        }

        members = CreateNextMembers(game.Expedition, game.Base.LastExpeditionOutcome, nextNumber);
        return true;
    }

    private static IEnumerable<ExpeditionMemberState> CreateNextMembers(ExpeditionState previous, ExpeditionStatus? outcome, int expeditionNumber)
    {
        if (outcome == ExpeditionStatus.Returned)
        {
            var returningMembers = previous.Members
                .Where(member => member.Status != ExpeditionMemberStatus.Dead && member.Status != ExpeditionMemberStatus.Missing)
                .Select(member => new ExpeditionMemberState(member.Id, member.Name, member.Role, starLevel: member.StarLevel, experience: member.Experience))
                .ToList();

            if (returningMembers.Count > 0)
            {
                return returningMembers;
            }
        }

        return new[]
        {
            new ExpeditionMemberState($"scout-{expeditionNumber}-1", "Mira", ExpeditionMemberRole.Scout),
            new ExpeditionMemberState($"scout-{expeditionNumber}-2", "Tovin", ExpeditionMemberRole.Scout),
            new ExpeditionMemberState($"guard-{expeditionNumber}-1", "Bram", ExpeditionMemberRole.Guard),
            new ExpeditionMemberState($"guard-{expeditionNumber}-2", "Ilyra", ExpeditionMemberRole.Guard),
            new ExpeditionMemberState($"carrier-{expeditionNumber}-1", "Nessa", ExpeditionMemberRole.Carrier),
            new ExpeditionMemberState($"carrier-{expeditionNumber}-2", "Oren", ExpeditionMemberRole.Carrier),
            new ExpeditionMemberState($"medic-{expeditionNumber}-1", "Sela", ExpeditionMemberRole.Medic),
            new ExpeditionMemberState($"scholar-{expeditionNumber}-1", "Rook", ExpeditionMemberRole.Scholar)
        };
    }
}
}
