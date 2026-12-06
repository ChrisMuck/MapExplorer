#nullable enable
using System;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

/// <summary>
/// Roles decide what the expedition notices (core concept 3.3): scene text depends on who is in the
/// group and what it knows, names the member who notices, and only announces options that exist.
/// </summary>
internal sealed class NoticingSceneTests
{
    public void RunAll()
    {
        PresentRoleRevealsANamedNotice();
        AbsentRoleHasItsOwnNotice();
        KnowledgeSelectsANotice();
        NoticerNeedsAPresentRole();
        GroupConditionsStayInLocationScenes();
        UnknownRoleIsRejected();
        AnnouncedActionMustNeedTheSameRole();
        TutorialBridgeSpeaksThroughTheEngineer();
    }

    private static void PresentRoleRevealsANamedNotice()
    {
        var resolver = new SceneDescriptionResolver(Catalog());
        var withMedic = resolver.ResolveLocation(View(new SceneGroupView(new[] { (ExpeditionMemberRole.Scout, "Mara"), (ExpeditionMemberRole.Medic, "Jorek") }, Array.Empty<string>())));
        AssertTrue(withMedic.Message.Contains("Jorek hört Husten aus der Hütte.", StringComparison.Ordinal), "A present medic notices the sick man and is named");

        var withoutMedic = resolver.ResolveLocation(View(new SceneGroupView(new[] { (ExpeditionMemberRole.Scout, "Mara") }, Array.Empty<string>())));
        AssertFalse(withoutMedic.Message.Contains("Husten", StringComparison.Ordinal), "Without a medic nobody notices the sick man");
    }

    private static void AbsentRoleHasItsOwnNotice()
    {
        var resolver = new SceneDescriptionResolver(Catalog());
        var noEngineer = resolver.ResolveLocation(View(new SceneGroupView(new[] { (ExpeditionMemberRole.Scout, "Mara") }, Array.Empty<string>())));
        AssertTrue(noEngineer.Message.Contains("Niemand versteht sich auf Stein.", StringComparison.Ordinal), "A missing engineer has its own text");

        var engineer = resolver.ResolveLocation(View(new SceneGroupView(new[] { (ExpeditionMemberRole.Engineer, "Wenna") }, Array.Empty<string>())));
        AssertFalse(engineer.Message.Contains("Niemand versteht sich auf Stein.", StringComparison.Ordinal), "The absent-role text disappears when the role is present");
    }

    private static void KnowledgeSelectsANotice()
    {
        var resolver = new SceneDescriptionResolver(Catalog());
        var known = resolver.ResolveLocation(View(new SceneGroupView(Array.Empty<(ExpeditionMemberRole, string)>(), new[] { "evidence-gift" })));
        AssertTrue(known.Message.Contains("Ihr erinnert euch an die Gaben.", StringComparison.Ordinal), "Known evidence selects its notice");

        var unknown = resolver.ResolveLocation(View(SceneGroupView.Empty));
        AssertFalse(unknown.Message.Contains("Gaben", StringComparison.Ordinal), "Without the knowledge the notice is absent");
    }

    private static void NoticerNeedsAPresentRole()
    {
        AssertRejected(() => SceneDescriptionDataLoader.LoadFromJson(Documents(
            "{ \"id\": \"frag-bad\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 80, \"textId\": \"scene.noticer\" }")),
            "A text naming the noticer without a present role is rejected");
    }

    private static void GroupConditionsStayInLocationScenes()
    {
        AssertRejected(() => SceneDescriptionDataLoader.LoadFromJson(Documents(
            "{ \"id\": \"frag-contact-bad\", \"group\": \"opening\", \"subjectKind\": \"contact\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 80, \"when\": { \"rolePresentAny\": [\"Scholar\"] }, \"textId\": \"scene.plain\" }")),
            "Role conditions outside location scenes are rejected");
    }

    private static void UnknownRoleIsRejected()
    {
        AssertRejected(() => SceneDescriptionDataLoader.LoadFromJson(Documents(
            "{ \"id\": \"frag-role-bad\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 80, \"when\": { \"rolePresentAny\": [\"Wizard\"] }, \"textId\": \"scene.plain\" }")),
            "An unknown role name is rejected");
    }

    private static void AnnouncedActionMustNeedTheSameRole()
    {
        var game = LoadCatalog();
        var mismatch = SceneDescriptionDataLoader.LoadFromJson(Documents(
            "{ \"id\": \"frag-announce-bad\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 80, \"when\": { \"rolePresentAny\": [\"Medic\"] }, \"announcesActionId\": \"action-rebuild-bridge\", \"textId\": \"scene.noticer\" }"));
        AssertRejected(() => SceneDescriptionContentValidator.ValidateReferences(mismatch, game.Locations, game.Authoring),
            "Announcing an action for a role the action does not require is rejected");

        var unknown = SceneDescriptionDataLoader.LoadFromJson(Documents(
            "{ \"id\": \"frag-announce-unknown\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 80, \"when\": { \"rolePresentAny\": [\"Engineer\"] }, \"announcesActionId\": \"action-does-not-exist\", \"textId\": \"scene.noticer\" }"));
        AssertRejected(() => SceneDescriptionContentValidator.ValidateReferences(unknown, game.Locations, game.Authoring),
            "Announcing an unknown action is rejected");
    }

    private static void TutorialBridgeSpeaksThroughTheEngineer()
    {
        var app = new GameApplication(LoadCatalog());
        var game = app.CreateTutorialGame();
        var bridge = game.World.Locations.Single(item => item.Id == "broken-ravine");
        game.Expedition.SetPosition(new HexCoord(15, 17));
        var withoutEngineer = app.MoveExpedition(game, bridge.Anchor.Coords[0]);
        var ids = withoutEngineer.ArrivalScenes.SelectMany(scene => scene.Paragraphs).SelectMany(paragraph => paragraph.FragmentIds).ToList();
        AssertTrue(ids.Contains("frag-notice-broken-bridge-no-engineer"), "Without an engineer the bridge hints that someone who knows stone is needed");
        AssertFalse(ids.Contains("frag-notice-broken-bridge-engineer"), "Without an engineer nobody announces the rebuild");

        var withEngineerGame = app.CreateTutorialGame();
        var members = withEngineerGame.Expedition.Members
            .Concat(new[] { new ExpeditionMemberState("engineer-test", "Wenna", ExpeditionMemberRole.Engineer) })
            .ToList();
        var e = withEngineerGame.Expedition;
        withEngineerGame.SetExpedition(new ExpeditionState(e.ExpeditionNumber, new HexCoord(15, 17), members, e.ExpeditionDay, e.MovementPoints,
            e.MaxMovementPoints, e.Supplies, e.Medicine, e.Morale, e.Capacity, e.Status, e.UnsecuredKnowledge));
        var withEngineer = app.MoveExpedition(withEngineerGame, bridge.Anchor.Coords[0]);
        var message = string.Join(" ", withEngineer.ArrivalScenes.Select(scene => scene.Message));
        AssertTrue(message.Contains("Wenna klopft die Pfeiler ab", StringComparison.Ordinal), "The engineer notices the rebuild and is named");
        AssertTrue(app.GetLocationInteraction(withEngineerGame, bridge.Id).Interaction!.FindOption("action-rebuild-bridge") != null,
            "The announced rebuild is offered to the group that noticed it");
    }

    private static SceneDescriptionCatalog Catalog()
    {
        return SceneDescriptionDataLoader.LoadFromJson(Documents(
            "{ \"id\": \"frag-notice-medic\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 85, \"when\": { \"rolePresentAny\": [\"Medic\"] }, \"textId\": \"scene.noticer\" }",
            "{ \"id\": \"frag-notice-no-engineer\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 84, \"when\": { \"roleAbsentAll\": [\"Engineer\"] }, \"textId\": \"scene.no-engineer\" }",
            "{ \"id\": \"frag-notice-gift\", \"group\": \"notice\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 83, \"when\": { \"knowledgeKnownAny\": [\"evidence-gift\"] }, \"textId\": \"scene.gift\" }"));
    }

    private static string[] Documents(params string[] extraFragments)
    {
        var fragments = string.Join(",", new[] { "{ \"id\": \"frag-open\", \"group\": \"opening\", \"subjectKind\": \"location\", \"source\": { \"kind\": \"direct-observation\" }, \"priority\": 80, \"textId\": \"scene.plain\" }" }.Concat(extraFragments));
        return new[]
        {
            "{ \"documentType\": \"scene-fragments\", \"schemaVersion\": 1, \"contentVersion\": 1, \"items\": [" + fragments + "] }",
            "{ \"documentType\": \"scene-policies\", \"schemaVersion\": 1, \"contentVersion\": 1, \"items\": [" +
            "{ \"id\": \"policy-test\", \"subjectKind\": \"location\", \"archetypeId\": \"test-archetype\", \"questionTextId\": \"scene.question\", " +
            "\"questionResolvedWhen\": { \"knownInteractionStatesAny\": [\"resolved\"] }, \"ordering\": [\"opening\", \"notice\"], " +
            "\"paragraphing\": [[\"opening\"], [\"notice\"]], \"maxFragments\": 6, \"maxPerGroup\": {} }] }",
            "{ \"documentType\": \"scene-localization\", \"schemaVersion\": 1, \"contentVersion\": 1, \"locale\": \"de\", \"fallbackLocale\": null, \"isDefault\": true, \"items\": [" +
            "{ \"id\": \"scene.plain\", \"text\": \"Ein Dorf am Strand.\" }, { \"id\": \"scene.noticer\", \"text\": \"{noticer} hört Husten aus der Hütte.\" }, " +
            "{ \"id\": \"scene.no-engineer\", \"text\": \"Niemand versteht sich auf Stein.\" }, { \"id\": \"scene.gift\", \"text\": \"Ihr erinnert euch an die Gaben.\" }, " +
            "{ \"id\": \"scene.question\", \"text\": \"Was nun?\" }] }"
        };
    }

    private static LocationSceneView View(SceneGroupView group)
    {
        return new LocationSceneView("notice-test", SceneTrigger.Arrival, "test-archetype", "test-variant", "Halven", null, null,
            "untouched", "open", "unknown", 1, null, KnowledgeLevel.Confirmed, null, null, null, group: group);
    }

    private static GameDataCatalog LoadCatalog()
    {
        var root = Path.Combine(Directory.GetCurrentDirectory(), "UnityHexMapView", "Assets", "StreamingAssets", "GameData");
        return GameDataCatalog.LoadFromDirectory(root) ?? throw new InvalidOperationException("Game data was not loaded.");
    }

    private static void AssertRejected(Action action, string message)
    {
        try
        {
            action();
        }
        catch (LocationDataException)
        {
            return;
        }

        throw new InvalidOperationException(message + ": expected a validation error.");
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message + ": expected true.");
    }

    private static void AssertFalse(bool condition, string message)
    {
        if (condition) throw new InvalidOperationException(message + ": expected false.");
    }
}
