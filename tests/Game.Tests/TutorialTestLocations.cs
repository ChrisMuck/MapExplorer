using Game.App;
using Game.Core;

/// <summary>
/// Locations the first island no longer carries but whose kind the tests still exercise. The marked
/// grave left the island when the Halven chain moved in (step 7b); its variant lives on in the generator.
/// </summary>
internal static class TutorialTestLocations
{
    public const string GraveId = "marked-grave";

    public static SpecialLocationState MarkedGrave() => new(
        GraveId,
        LocationKind.MarkedGrave,
        new HexCoord(12, 18),
        "Markiertes Grab",
        LocationAnchor.Point(new HexCoord(12, 18)),
        "investigation-site",
        "marked-grave",
        new[] { "modifier-sacred", "modifier-faction-owned" },
        contentProfileId: "content-marked-grave",
        operationalStateId: LocationStateIds.Operational.Sealed,
        presenceStateId: LocationStateIds.Presence.Empty,
        factionIds: new[] { "border-wardens" });

    public const string BorderSignId = "test-border-warning";

    /// <summary>A plain border warning sign of the wardens, watched by them; no mystery uses it.</summary>
    public static SpecialLocationState BorderSign()
    {
        var sign = new SpecialLocationState(
            BorderSignId,
            LocationKind.Landmark,
            new HexCoord(12, 18),
            "Grenzwarnung",
            LocationAnchor.Point(new HexCoord(12, 18)),
            "territorial-marker",
            "border-warning-sign",
            new[] { "modifier-faction-owned", "modifier-watched" },
            contentProfileId: "content-border-warning",
            operationalStateId: "standing",
            presenceStateId: LocationStateIds.Presence.Watched,
            factionIds: new[] { "border-wardens" });
        sign.AddFactionRelation(new LocationFactionRelationState("border-wardens", LocationFactionRelationKind.Watched, new[] { "boundary-signature", "watched-route" }));
        return sign;
    }

    /// <summary>A tutorial world whose only interaction location is a plain border warning sign.</summary>
    public static GameState GameWithBorderSign() => TutorialGameFactory.Create(new[] { BorderSign() });

    /// <summary>A tutorial world whose only interaction location is a marked grave.</summary>
    public static GameState GameWithGrave() => TutorialGameFactory.Create(new[] { MarkedGrave() });
}
