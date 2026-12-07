#nullable enable
using System;

namespace Game.App
{

public sealed class BuyMedicineWithKnowledgeResult
{
    private BuyMedicineWithKnowledgeResult(bool success, int knowledgeSpent, int medicine, int remainingKnowledgePoints, int pendingExtraMedicine, string? archiveEntry, string? error)
    {
        Success = success;
        KnowledgeSpent = knowledgeSpent;
        Medicine = medicine;
        RemainingKnowledgePoints = remainingKnowledgePoints;
        PendingExtraMedicine = pendingExtraMedicine;
        ArchiveEntry = archiveEntry;
        Error = error;
    }

    public bool Success { get; }

    public int KnowledgeSpent { get; }

    public int Medicine { get; }

    public int RemainingKnowledgePoints { get; }

    public int PendingExtraMedicine { get; }

    public string? ArchiveEntry { get; }

    public string? Error { get; }

    public static BuyMedicineWithKnowledgeResult Bought(int knowledgeSpent, int medicine, int remainingKnowledgePoints, int pendingExtraMedicine, string archiveEntry)
    {
        if (string.IsNullOrWhiteSpace(archiveEntry))
        {
            throw new ArgumentException("A purchase needs an archive entry.", nameof(archiveEntry));
        }

        return new BuyMedicineWithKnowledgeResult(true, knowledgeSpent, medicine, remainingKnowledgePoints, pendingExtraMedicine, archiveEntry, null);
    }

    public static BuyMedicineWithKnowledgeResult Rejected(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("A rejected purchase needs an error.", nameof(error));
        }

        return new BuyMedicineWithKnowledgeResult(false, 0, 0, 0, 0, null, error);
    }
}
}
