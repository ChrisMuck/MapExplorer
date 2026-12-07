#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

public sealed class GameState
{
    private readonly List<FactionState> factions;
    private readonly List<ScoutMissionState> scoutMissions = new();

    public GameState(
        WorldState world,
        KnowledgeState knowledge,
        PlayerNotesState playerNotes,
        ExpeditionState expedition,
        BaseState baseState,
        EventQueueState? eventQueue = null,
        IEnumerable<FactionState>? factions = null,
        LeverageInventoryState? leverageItems = null,
        BaseRosterState? roster = null)
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        Knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
        PlayerNotes = playerNotes ?? throw new ArgumentNullException(nameof(playerNotes));
        Expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
        Base = baseState ?? throw new ArgumentNullException(nameof(baseState));
        Events = eventQueue ?? new EventQueueState();
        this.factions = new List<FactionState>(factions ?? Enumerable.Empty<FactionState>());
        LeverageItems = leverageItems ?? new LeverageInventoryState();
        Roster = roster ?? new BaseRosterState();
    }

    public WorldState World { get; }

    public KnowledgeState Knowledge { get; }

    public PlayerNotesState PlayerNotes { get; }

    public ExpeditionState Expedition { get; private set; }

    public BaseState Base { get; }

    public EventQueueState Events { get; }

    public LeverageInventoryState LeverageItems { get; }

    public BaseRosterState Roster { get; }

    public FactionInteractionState? ActiveFactionInteraction { get; private set; }

    public IReadOnlyList<FactionState> Factions
    {
        get { return factions; }
    }

    /// <summary>How trust and anger turn into reputation levels; authored in the game data.</summary>
    public ReputationRules ReputationRules { get; private set; } = ReputationRules.Default;

    public void UseReputationRules(ReputationRules rules) => ReputationRules = rules ?? throw new ArgumentNullException(nameof(rules));

    /// <summary>The reputation level with a faction, computed from its trust and anger (core concept 5.3).</summary>
    public ReputationLevel ReputationOf(FactionState faction) => ReputationRules.LevelOf(faction);

    public FactionState? FindFaction(string factionId)
    {
        foreach (var faction in factions)
        {
            if (faction.Id == factionId)
            {
                return faction;
            }
        }

        return null;
    }

    /// <summary>
    /// Scout missions of the whole campaign. They outlive an expedition: scouts sent from the base
    /// may still be out when the next expedition departs (core concept 6.3).
    /// </summary>
    public IReadOnlyList<ScoutMissionState> ScoutMissions => scoutMissions;

    public void AddScoutMission(ScoutMissionState mission)
    {
        scoutMissions.Add(mission ?? throw new ArgumentNullException(nameof(mission)));
    }

    public void SetExpedition(ExpeditionState expedition)
    {
        Expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
    }

    public void SetActiveFactionInteraction(FactionInteractionState interaction)
    {
        ActiveFactionInteraction = interaction ?? throw new ArgumentNullException(nameof(interaction));
    }

    public void ClearActiveFactionInteraction()
    {
        ActiveFactionInteraction = null;
    }
}
}
