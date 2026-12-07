#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

public sealed class ExpeditionState
{
    /// <summary>
    /// Movement points of a day on the road. Grassland and coast cost 1 per field, forest and hills 2,
    /// mountains and swamp 3. On the first island this puts Halven two days from the base, the camp at the
    /// Grey Water three and Brenn's descent three to four (balancing, 7 December 2026).
    /// </summary>
    public const int MovementPointsPerDay = 6;

    private readonly List<ExpeditionMemberState> members;
    private readonly List<FieldFindingState> fieldFindings = new();

    public ExpeditionState(
        int expeditionNumber,
        HexCoord position,
        IEnumerable<ExpeditionMemberState> members,
        int expeditionDay = 1,
        int movementPoints = 4,
        int maxMovementPoints = 4,
        int supplies = 20,
        int medicine = 3,
        int morale = 70,
        int capacity = 20,
        ExpeditionStatus status = ExpeditionStatus.Active,
        int unsecuredKnowledge = 0)
    {
        // Number zero represents the base-preparation placeholder before the campaign's first
        // departure. It is never an active expedition and lets the normal start command create
        // Expedition 1 without inventing a completed predecessor.
        if (expeditionNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(expeditionNumber), expeditionNumber, "Expedition number must not be negative.");
        }

        if (expeditionDay < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(expeditionDay), expeditionDay, "Expedition day must be at least 1.");
        }

        if (movementPoints < 0 || maxMovementPoints < 0 || supplies < 0 || medicine < 0 || morale < 0 || capacity < 0 || unsecuredKnowledge < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(movementPoints), "Expedition resources must not be negative.");
        }

        if (movementPoints > maxMovementPoints)
        {
            throw new ArgumentOutOfRangeException(nameof(movementPoints), movementPoints, "Movement points must not exceed max movement points.");
        }

        ExpeditionNumber = expeditionNumber;
        Position = position;
        ExpeditionDay = expeditionDay;
        MovementPoints = movementPoints;
        MaxMovementPoints = maxMovementPoints;
        Supplies = supplies;
        Medicine = medicine;
        Morale = morale;
        Capacity = capacity;
        Status = status;
        UnsecuredKnowledge = unsecuredKnowledge;
        this.members = new List<ExpeditionMemberState>(members ?? throw new ArgumentNullException(nameof(members)));
    }

    public int ExpeditionNumber { get; }

    public HexCoord Position { get; private set; }

    public int ExpeditionDay { get; private set; }

    public int MovementPoints { get; private set; }

    public int MaxMovementPoints { get; }

    public int Supplies { get; private set; }

    public int Medicine { get; private set; }

    public int Morale { get; private set; }

    public int Capacity { get; private set; }

    public ExpeditionStatus Status { get; private set; }

    public int UnsecuredKnowledge { get; private set; }

    public IReadOnlyList<ExpeditionMemberState> Members
    {
        get { return members; }
    }

    /// <summary>Unsecured concrete finds that must survive the return trip before base analysis can begin.</summary>
    public IReadOnlyList<FieldFindingState> FieldFindings => fieldFindings;

    public ExpeditionMemberState? FindMember(string memberId)
    {
        return members.FirstOrDefault(member => member.Id == memberId);
    }

    /// <summary>Someone joins on the way, such as a missing scout the expedition found (core concept 6.3).</summary>
    public void AddMember(ExpeditionMemberState member)
    {
        if (member == null) throw new ArgumentNullException(nameof(member));
        if (FindMember(member.Id) != null) throw new InvalidOperationException($"Member '{member.Id}' is already with the expedition.");
        members.Add(member);
    }

    public void AddFieldFinding(FieldFindingState finding)
    {
        if (finding == null) throw new ArgumentNullException(nameof(finding));
        if (fieldFindings.Any(existing => existing.Id == finding.Id)) return;
        fieldFindings.Add(finding);
    }

    public IReadOnlyList<FieldFindingState> ClearFieldFindings()
    {
        var transferred = fieldFindings.ToList();
        fieldFindings.Clear();
        return transferred;
    }

    public void SetPosition(HexCoord position)
    {
        Position = position;
    }

    public void SetStatus(ExpeditionStatus status)
    {
        Status = status;
    }

    public void SpendMovementPoints(int cost)
    {
        if (cost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cost), cost, "Movement cost must not be negative.");
        }

        if (cost > MovementPoints)
        {
            throw new InvalidOperationException("Not enough movement points.");
        }

        MovementPoints -= cost;
    }

    public void AdvanceExpeditionDay()
    {
        ExpeditionDay += 1;
        MovementPoints = MaxMovementPoints;
    }

    public void ConsumeSupplies(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Supply consumption must not be negative.");
        }

        Supplies = Math.Max(0, Supplies - amount);
    }

    public void ConsumeMedicine(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Medicine consumption must not be negative.");
        }

        Medicine = Math.Max(0, Medicine - amount);
    }

    public void AddSupplies(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Supply amount must not be negative.");
        }

        Supplies += amount;
    }

    public void AddMedicine(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Medicine amount must not be negative.");
        }

        Medicine += amount;
    }

    public void AdjustMorale(int amount)
    {
        Morale = Math.Max(0, Morale + amount);
    }

    public void AddUnsecuredKnowledge(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Knowledge amount must not be negative.");
        }

        UnsecuredKnowledge += amount;
    }

    public int ClearUnsecuredKnowledge()
    {
        var secured = UnsecuredKnowledge;
        UnsecuredKnowledge = 0;
        return secured;
    }
}
}
