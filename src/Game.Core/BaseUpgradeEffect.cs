namespace Game.Core
{

/// <summary>
/// The mechanical effect a built base upgrade has. Most catalog entries are structural hooks for
/// later systems (scout range, supply cap) and use <see cref="None"/> until
/// those systems land; <see cref="CheaperHealing"/> and <see cref="ExtraExpeditionSlot"/> are wired today.
/// </summary>
public enum BaseUpgradeEffect
{
    None,
    CheaperHealing,
    ExtraExpeditionSlot,
    BetterScoutReports,
    ScoutRangePlus,
    HigherSupplyCap,
    SlowerSpoilage
}
}
