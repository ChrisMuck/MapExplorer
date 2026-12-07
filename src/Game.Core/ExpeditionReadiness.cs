using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

/// <summary>
/// Derived readiness of a planned departure: who goes and how many supplies they carry. Computed
/// here in Core so the UI only displays it and never re-derives the rules (core concept 7.1, 8):
/// every person carries one supply, a carrier four; the expedition eats one supply per travel day.
/// Medicine is not part of the load.
/// </summary>
public sealed class ExpeditionReadiness
{
    public const int SuppliesPerPerson = 1;
    public const int SuppliesPerCarrier = 4;
    public const int SuppliesPerTravelDay = 1;

    /// <summary>Medicine every expedition takes along; more can be bought with knowledge points.</summary>
    public const int StartingMedicine = 3;

    private ExpeditionReadiness(int heads, int carryCapacity, int supplies, int medicine)
    {
        Heads = heads;
        CarryCapacity = carryCapacity;
        Supplies = supplies;
        Medicine = medicine;
    }

    public int Heads { get; }

    public int CarryCapacity { get; }

    public int Supplies { get; }

    public int Medicine { get; }

    public bool Overload => Supplies > CarryCapacity;

    /// <summary>How many travel days the packed supplies last.</summary>
    public int TravelDays => Supplies / SuppliesPerTravelDay;

    public static int CarryCapacityFor(IEnumerable<ExpeditionMemberRole> roles)
    {
        return (roles ?? Enumerable.Empty<ExpeditionMemberRole>())
            .Sum(role => role == ExpeditionMemberRole.Carrier ? SuppliesPerCarrier : SuppliesPerPerson);
    }

    public static ExpeditionReadiness Compute(IReadOnlyList<ExpeditionMemberRole> roles, int supplies, int medicine = StartingMedicine)
    {
        var list = roles ?? new List<ExpeditionMemberRole>();
        return new ExpeditionReadiness(list.Count, CarryCapacityFor(list), supplies < 0 ? 0 : supplies, medicine < 0 ? 0 : medicine);
    }
}
}
