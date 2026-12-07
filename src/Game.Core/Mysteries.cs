#nullable enable
using System;

namespace Game.Core
{

/// <summary>
/// A flag ("Merker") as world truth: something that happened because of a decision, such as a warned
/// bridge guard or a grave left untouched (core concept 4.2). Later options and scenes ask for it.
/// </summary>
public sealed class WorldFlagState
{
    public WorldFlagState(string id, int setOnDay, string? sourceId = null)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Flag id must not be empty.", nameof(id));
        Id = id.Trim();
        SetOnDay = setOnDay;
        SourceId = string.IsNullOrWhiteSpace(sourceId) ? null : sourceId!.Trim();
    }

    public string Id { get; }
    public int SetOnDay { get; }

    /// <summary>What set the flag, such as a location id; for the review and development tools.</summary>
    public string? SourceId { get; }
}

/// <summary>
/// A lead ("Spur") the expedition knows: a text in the archive and a vague area on the map. The place it
/// points to lies inside the area, not necessarily in its middle. Where the lead points is world truth
/// and stays in the mystery definition; once the expedition stands on or next to it, the lead is followed
/// and the place becomes a known location (core concept 4.2).
/// </summary>
public sealed class KnownLeadState
{
    public KnownLeadState(string id, string mysteryId, HexCoord areaCenter, int areaRadius, int learnedOnDay, int? followedOnDay = null)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Lead id must not be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(mysteryId)) throw new ArgumentException("Mystery id must not be empty.", nameof(mysteryId));
        if (areaRadius < 0) throw new ArgumentOutOfRangeException(nameof(areaRadius));
        Id = id.Trim();
        MysteryId = mysteryId.Trim();
        AreaCenter = areaCenter;
        AreaRadius = areaRadius;
        LearnedOnDay = learnedOnDay;
        FollowedOnDay = followedOnDay;
    }

    public string Id { get; }
    public string MysteryId { get; }
    public HexCoord AreaCenter { get; }
    public int AreaRadius { get; }
    public int LearnedOnDay { get; }
    public int? FollowedOnDay { get; }
    public bool Followed => FollowedOnDay.HasValue;

    public KnownLeadState Follow(int day) => new(Id, MysteryId, AreaCenter, AreaRadius, LearnedOnDay, day);
}

/// <summary>
/// An open question the expedition has raised. Whether it is answered follows from the evidence the
/// expedition knows; the question itself only remembers when it came up (core concept 4.2).
/// </summary>
public sealed class OpenQuestionState
{
    public OpenQuestionState(string id, string mysteryId, int raisedOnDay)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Question id must not be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(mysteryId)) throw new ArgumentException("Mystery id must not be empty.", nameof(mysteryId));
        Id = id.Trim();
        MysteryId = mysteryId.Trim();
        RaisedOnDay = raisedOnDay;
    }

    public string Id { get; }
    public string MysteryId { get; }
    public int RaisedOnDay { get; }
}
}
