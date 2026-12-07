using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// The archive holds what the base has secured; the journal holds what the running expedition has
/// recorded since it left. A new game starts with both empty.
/// </summary>
internal sealed class ArchiveJournalTests
{
    public void RunAll()
    {
        ANewTutorialStartsWithAnEmptyArchiveAndJournal();
        EntriesOfTheRunningExpeditionAreItsJournalUntilSecured();
    }

    private static void ANewTutorialStartsWithAnEmptyArchiveAndJournal()
    {
        var app = new GameApplication();
        foreach (var game in new[] { app.CreateTutorialGame(), TutorialGameFactory.Create() })
        {
            AssertEqual(0, game.Base.Archive.Count, "No archive entry before anything happened");
            AssertEqual(0, game.Base.CurrentExpeditionArchive.Count, "The journal starts empty");
        }
    }

    private static void EntriesOfTheRunningExpeditionAreItsJournalUntilSecured()
    {
        var state = new BaseState(new HexCoord(0, 0));
        state.AddArchiveEntry(new ArchiveEntryState("Altes Wissen", ArchiveEntryKind.Notiz, "Basis", 1, ArchiveReliability.Hoch));
        state.MarkExpeditionDepartureArchivePoint();
        state.AddArchiveEntry(new ArchiveEntryState("Ein Lager am Grauen Wasser", ArchiveEntryKind.Notiz, "Expedition", 3, ArchiveReliability.Mittel));

        AssertEqual("Altes Wissen", state.SecuredArchive.Single().Text, "Before the departure the entry is secured");
        AssertEqual("Ein Lager am Grauen Wasser", state.CurrentExpeditionArchive.Single().Text, "Since the departure the entry is the journal's");

        state.SecureCurrentExpeditionArchiveEntries();
        AssertEqual(2, state.SecuredArchive.Count, "Back at the base the journal is secured");
        AssertEqual(0, state.CurrentExpeditionArchive.Count, "The next journal starts empty");
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"{message}: expected {expected}, got {actual}.");
    }
}
