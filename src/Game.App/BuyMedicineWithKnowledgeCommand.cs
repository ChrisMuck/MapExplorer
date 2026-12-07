#nullable enable
using System;
using Game.Core;

namespace Game.App
{

/// <summary>
/// Buys extra medicine for the next departure with knowledge points (core concept 7.2: knowledge
/// points pay for specialists, equipment, medicine and upgrades). Supplies are never bought: the
/// group packs as many as it can carry.
/// </summary>
public sealed class BuyMedicineWithKnowledgeCommand
{
    public const int KnowledgeCost = 3;
    public const int MedicinePerPurchase = 2;
    public const int MaxExtraMedicine = 4;

    public BuyMedicineWithKnowledgeResult Execute(GameState game)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        if (game.Expedition.Status == ExpeditionStatus.Active)
        {
            return BuyMedicineWithKnowledgeResult.Rejected("Medizin gibt es nur in der Basis.");
        }

        if (game.Base.PendingExtraMedicine >= MaxExtraMedicine)
        {
            return BuyMedicineWithKnowledgeResult.Rejected("Mehr Medizin nimmt die Expedition nicht mit.");
        }

        if (!game.Base.SpendKnowledgePoints(KnowledgeCost))
        {
            return BuyMedicineWithKnowledgeResult.Rejected($"Zu wenig Wissenspunkte. Nötig: {KnowledgeCost}.");
        }

        game.Base.AddPendingExtraMedicine(MedicinePerPurchase);
        var archiveEntry = $"Base preparation: spent {KnowledgeCost} Knowledge for +{MedicinePerPurchase} medicine on the next expedition.";
        game.Base.AddArchiveEntry(archiveEntry);

        return BuyMedicineWithKnowledgeResult.Bought(
            KnowledgeCost,
            MedicinePerPurchase,
            game.Base.KnowledgePoints,
            game.Base.PendingExtraMedicine,
            archiveEntry);
    }
}
}
