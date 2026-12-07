#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{

public sealed class SendScoutMissionCommand
{
    private const int MinDurationDays = 1;
    private const int MaxDurationDays = 5;
    private readonly ScoutContentDefinitionSet? scoutContent;

    public SendScoutMissionCommand(ScoutContentDefinitionSet? scoutContent = null)
    {
        this.scoutContent = scoutContent;
    }

    public SendScoutMissionResult Execute(
        GameState game,
        IReadOnlyList<string> scoutMemberIds,
        ScoutDirection direction,
        int durationDays,
        ScoutMissionFocus focus,
        ScoutMissionBehavior behavior)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        // With an active expedition the scouts leave the group; otherwise they leave from the base
        // roster before the next departure (core concept 6.3).
        var fromBase = game.Expedition.Status != ExpeditionStatus.Active;

        if (scoutMemberIds == null || scoutMemberIds.Count == 0)
        {
            return SendScoutMissionResult.Rejected("Select at least one scout.");
        }

        var distinctIds = scoutMemberIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        if (distinctIds.Count != scoutMemberIds.Count)
        {
            return SendScoutMissionResult.Rejected("Scout selection contains duplicate or empty member ids.");
        }

        var missionDefinition = FindMissionDefinition("directional-recon");
        if (missionDefinition == null && scoutContent?.HasMissionTypeDefinitions == true)
        {
            return SendScoutMissionResult.Rejected("Directional reconnaissance is not configured.");
        }

        var maxScouts = missionDefinition?.MaxScouts ?? 2;
        if (distinctIds.Count > maxScouts)
        {
            return SendScoutMissionResult.Rejected($"This scout mission can use at most {maxScouts} scouts.");
        }

        var minDuration = missionDefinition?.MinDurationDays ?? MinDurationDays;
        var maxDuration = missionDefinition?.MaxDurationDays ?? MaxDurationDays;
        if (durationDays < minDuration || durationDays > maxDuration)
        {
            return SendScoutMissionResult.Rejected($"Scout mission duration must be between {minDuration} and {maxDuration} days.");
        }

        if (missionDefinition != null && !missionDefinition.Allows(focus))
        {
            return SendScoutMissionResult.Rejected("This focus is not available for directional reconnaissance.");
        }

        var focusDefinition = scoutContent?.FindFocus(focus);
        if (focusDefinition != null && !focusDefinition.Allows("directional-recon"))
        {
            return SendScoutMissionResult.Rejected("This focus is not compatible with directional reconnaissance.");
        }

        foreach (var memberId in distinctIds)
        {
            var found = fromBase
                ? game.Roster.FindMember(memberId) is { } rosterMember ? (rosterMember.Name, rosterMember.Role, rosterMember.Status) : ((string, ExpeditionMemberRole, ExpeditionMemberStatus)?)null
                : game.Expedition.FindMember(memberId) is { } expeditionMember ? (expeditionMember.Name, expeditionMember.Role, expeditionMember.Status) : null;
            if (found == null)
            {
                return SendScoutMissionResult.Rejected(fromBase ? $"Unknown base member '{memberId}'." : $"Unknown expedition member '{memberId}'.");
            }

            var (name, role, status) = found.Value;
            if (role != ExpeditionMemberRole.Scout)
            {
                return SendScoutMissionResult.Rejected($"{name} is not a scout.");
            }

            if (status != ExpeditionMemberStatus.Available)
            {
                return SendScoutMissionResult.Rejected($"{name} is not available.");
            }
        }

        var mission = new ScoutMissionState(
            $"scout-mission-{game.ScoutMissions.Count + 1}",
            distinctIds,
            fromBase ? game.Base.Location : game.Expedition.Position,
            direction,
            durationDays,
            game.World.WorldDay + durationDays,
            focus,
            behavior,
            missionTypeId: "directional-recon",
            sentFromBase: fromBase);

        foreach (var memberId in distinctIds)
        {
            if (fromBase) game.Roster.FindMember(memberId)!.SetStatus(ExpeditionMemberStatus.Assigned);
            else game.Expedition.FindMember(memberId)!.SetStatus(ExpeditionMemberStatus.Assigned);
        }

        game.AddScoutMission(mission);
        return SendScoutMissionResult.Sent(mission);
    }

    private ScoutMissionTypeDefinition? FindMissionDefinition(string missionTypeId)
    {
        return scoutContent?.FindMissionType(missionTypeId);
    }
}
}
