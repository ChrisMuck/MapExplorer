#nullable enable
using System;
using System.Collections.Generic;

namespace Game.Core
{

/// <summary>Reputation with a faction in five levels (core concept 5.3), lowest first.</summary>
public enum ReputationLevel
{
    /// <summary>feindlich: village closed, conversation refused; only deeds can turn it.</summary>
    Hostile,
    /// <summary>fremd</summary>
    Stranger,
    /// <summary>geduldet</summary>
    Tolerated,
    /// <summary>willkommen</summary>
    Welcome,
    /// <summary>befreundet</summary>
    Friend
}

/// <summary>
/// Turns trust and anger into a reputation level (core concept 5.3). Reputation is no value of its
/// own: trust minus anger falls into bands authored in the game data. Fear never changes the level.
/// A faction that turned hostile for good stays hostile.
/// </summary>
public sealed class ReputationRules
{
    /// <summary>The bands decided on 7 December 2026: up to −20 hostile, up to 9 stranger, up to 29 tolerated, up to 59 welcome.</summary>
    public static readonly ReputationRules Default = new(-20, 9, 29, 59);

    public ReputationRules(int hostileUpTo, int strangerUpTo, int toleratedUpTo, int welcomeUpTo)
    {
        HostileUpTo = hostileUpTo;
        StrangerUpTo = strangerUpTo;
        ToleratedUpTo = toleratedUpTo;
        WelcomeUpTo = welcomeUpTo;
        var errors = Validate();
        if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors));
    }

    public int HostileUpTo { get; }
    public int StrangerUpTo { get; }
    public int ToleratedUpTo { get; }
    public int WelcomeUpTo { get; }

    public ReputationLevel LevelFor(int trust, int anger, bool permanentlyHostile = false)
    {
        if (permanentlyHostile) return ReputationLevel.Hostile;
        var standing = trust - anger;
        if (standing <= HostileUpTo) return ReputationLevel.Hostile;
        if (standing <= StrangerUpTo) return ReputationLevel.Stranger;
        if (standing <= ToleratedUpTo) return ReputationLevel.Tolerated;
        if (standing <= WelcomeUpTo) return ReputationLevel.Welcome;
        return ReputationLevel.Friend;
    }

    public ReputationLevel LevelOf(FactionState faction)
    {
        if (faction == null) throw new ArgumentNullException(nameof(faction));
        return LevelFor(faction.Trust, faction.Anger, faction.PermanentlyHostile);
    }

    private List<string> Validate()
    {
        var errors = new List<string>();
        // Trust and anger lie between 0 and 100, so trust minus anger lies between −100 and 100.
        if (HostileUpTo < -100) errors.Add("The hostile band must be reachable.");
        if (!(HostileUpTo < StrangerUpTo && StrangerUpTo < ToleratedUpTo && ToleratedUpTo < WelcomeUpTo))
            errors.Add("Reputation bands must rise from hostile to friend.");
        if (WelcomeUpTo >= 100) errors.Add("The friend band must be reachable.");
        return errors;
    }

    /// <summary>Reads a level from game data: German names or the English enum names.</summary>
    public static bool TryParseLevel(string? text, out ReputationLevel level)
    {
        switch (text?.Trim().ToLowerInvariant())
        {
            case "feindlich": level = ReputationLevel.Hostile; return true;
            case "fremd": level = ReputationLevel.Stranger; return true;
            case "geduldet": level = ReputationLevel.Tolerated; return true;
            case "willkommen": level = ReputationLevel.Welcome; return true;
            case "befreundet": level = ReputationLevel.Friend; return true;
        }

        return Enum.TryParse(text, ignoreCase: true, out level) && Enum.IsDefined(typeof(ReputationLevel), level);
    }

    /// <summary>The German word the player sees.</summary>
    public static string Word(ReputationLevel level) => level switch
    {
        ReputationLevel.Hostile => "feindlich",
        ReputationLevel.Stranger => "fremd",
        ReputationLevel.Tolerated => "geduldet",
        ReputationLevel.Welcome => "willkommen",
        _ => "befreundet"
    };
}
}
