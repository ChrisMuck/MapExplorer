#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.App
{

public sealed class GameApplication
{
    public HexMapBounds DefaultPrototypeBounds { get; } = new(40, 30);
    /// <summary>Shared authored content used by this application instance when loaded through the catalog.</summary>
    public GameDataCatalog? DataCatalog { get; }
    private readonly MovementCostService movementCostService = new MovementCostService();
    private readonly MoveExpeditionCommand moveExpeditionCommand;
    private readonly LocationInteractionDefinitionSet locationInteractionDefinitions;
    private readonly IReadOnlyList<SpecialLocationState>? locationInstances;
    private readonly EndDayCommand endDayCommand;
    private readonly AddMapMarkerCommand addMapMarkerCommand = new AddMapMarkerCommand();
    private readonly AddMapNoteCommand addMapNoteCommand = new AddMapNoteCommand();
    private readonly SendScoutMissionCommand sendScoutMissionCommand;
    private readonly ScoutLocationSurroundingsCommand scoutLocationSurroundingsCommand;
    private readonly InspectLocationCommand inspectLocationCommand;
    private readonly ResolveEventCommand resolveEventCommand;
    private readonly CompleteExpeditionCommand completeExpeditionCommand;
    private readonly FailExpeditionCommand failExpeditionCommand = new FailExpeditionCommand();
    private readonly AdvanceBaseTimeCommand advanceBaseTimeCommand;
    private readonly StartNewExpeditionCommand startNewExpeditionCommand = new StartNewExpeditionCommand();
    private readonly StartBaseActionCommand startBaseActionCommand = new StartBaseActionCommand();
    private readonly StartUpgradeCommand startUpgradeCommand = new StartUpgradeCommand();
    private readonly EvaluateKnowledgeItemCommand evaluateKnowledgeItemCommand = new EvaluateKnowledgeItemCommand();
    private readonly PrepareSuppliesWithKnowledgeCommand prepareSuppliesWithKnowledgeCommand = new PrepareSuppliesWithKnowledgeCommand();
    private readonly RecoverLostExpeditionCommand recoverLostExpeditionCommand = new RecoverLostExpeditionCommand();
    private readonly OpenFactionInteractionCommand openFactionInteractionCommand;
    private readonly FactionContactSceneResolver? factionSceneResolver;
    private readonly ScoutReturnSceneResolver? scoutReturnSceneResolver;
    private readonly ReportEventSceneResolver? reportEventSceneResolver;
    private readonly BaseReturnSceneResolver? baseReturnSceneResolver;
    private readonly ExpeditionMemorialSceneResolver? expeditionMemorialSceneResolver;
    private readonly PurchaseFactionOfferCommand purchaseFactionOfferCommand = new PurchaseFactionOfferCommand();
    private readonly CloseFactionInteractionCommand closeFactionInteractionCommand = new CloseFactionInteractionCommand();
    private readonly GetLocationInteractionCommand getLocationInteractionCommand;
    private readonly ResolveLocationActionCommand resolveLocationActionCommand;
    private readonly AdvanceLocationProjectCommand advanceLocationProjectCommand;
    private readonly WorldGenBridge worldGenBridge;
    private readonly HazardService? hazardService;

    public GameApplication()
        : this(null, null, null)
    {
    }

    /// <summary>Builds the application facade from the one shared content catalog.</summary>
    public GameApplication(GameDataCatalog catalog)
        : this(
            catalog?.Locations ?? throw new ArgumentNullException(nameof(catalog)),
            catalog.CrossSystem,
            catalog)
    {
    }

    /// <summary>
    /// Builds the app facade. Location content comes from the supplied JSON bundle (concept Section 17)
    /// when provided; otherwise it is auto-loaded from the StreamingAssets game-data folder if that
    /// folder can be found on disk, and finally falls back to the in-code definitions (Section 17.10).
    /// </summary>
    public GameApplication(LocationDataBundle? locationData)
        : this(locationData, null, null)
    {
    }

    public GameApplication(LocationDataBundle? locationData, CrossSystemDataBundle? crossSystemData)
        : this(locationData, crossSystemData, null)
    {
    }

    private GameApplication(LocationDataBundle? locationData, CrossSystemDataBundle? crossSystemData, GameDataCatalog? dataCatalog)
    {
        if (locationData == null || crossSystemData == null)
        {
            dataCatalog ??= TryLoadDefaultCatalog();
            locationData ??= dataCatalog?.Locations;
            crossSystemData ??= dataCatalog?.CrossSystem;
        }
        DataCatalog = dataCatalog;
        if (locationData != null && crossSystemData != null)
        {
            CrossSystemContentValidator.Validate(locationData, crossSystemData, dataCatalog?.Authoring);
        }

        findItemService = dataCatalog == null || dataCatalog.FindItems.All.Count == 0 ? null
            : new FindItemService(dataCatalog.FindItems, dataCatalog.FindItemTexts, textId => dataCatalog.Scenes.Texts.Resolve(textId));
        mysteryService = dataCatalog == null || dataCatalog.Mysteries.All.Count == 0 ? null
            : new MysteryService(dataCatalog.Mysteries, textId => dataCatalog.Scenes.Texts.ContainsInDefaultLocale(textId) ? dataCatalog.Scenes.Texts.Resolve(textId) : textId);
        worldGenBridge = new WorldGenBridge(crossSystemData?.FactionSignatures, crossSystemData?.FactionProfiles, dataCatalog?.Placement, dataCatalog?.VariantLabels, dataCatalog?.VariantInitialStates,
            dataCatalog?.FindItems.All.Count > 0 ? dataCatalog.FindItems : null);
        factionSceneResolver = dataCatalog == null ? null : new FactionContactSceneResolver(
            dataCatalog.Scenes, crossSystemData?.FactionSignatures, dataCatalog.Authoring);
        scoutReturnSceneResolver = dataCatalog == null ? null : new ScoutReturnSceneResolver(dataCatalog.Scenes);
        reportEventSceneResolver = dataCatalog == null ? null : new ReportEventSceneResolver(dataCatalog.Scenes);
        baseReturnSceneResolver = dataCatalog == null ? null : new BaseReturnSceneResolver(dataCatalog.Scenes);
        expeditionMemorialSceneResolver = dataCatalog == null ? null : new ExpeditionMemorialSceneResolver(dataCatalog.Scenes);
        var contactProfileService = dataCatalog == null || crossSystemData == null ? null
            : new FactionContactProfileService(dataCatalog.Scenes, crossSystemData.FactionProfiles);
        heldScoutService = new HeldScoutService(dataCatalog?.ScoutTexts);
        openFactionInteractionCommand = crossSystemData != null && dataCatalog?.Authoring.FactionOffers.Count > 0
            ? new OpenFactionInteractionCommand(new AuthoredFactionOfferService(crossSystemData, dataCatalog.Authoring), factionSceneResolver, contactProfileService, crossSystemData.FactionProfiles, heldScoutService)
            : new OpenFactionInteractionCommand(sceneResolver: factionSceneResolver, contactProfileService: contactProfileService, profiles: crossSystemData?.FactionProfiles, heldScouts: heldScoutService);
        resolveEventCommand = new ResolveEventCommand(new AddMapMarkerCommand(), openFactionInteractionCommand);
        if (locationData != null)
        {
            locationInteractionDefinitions = locationData.Definitions;
            locationInstances = locationData.Instances;
        }
        else
        {
            locationInteractionDefinitions = LocationInteractionContent.CreateDefinitionSet();
            locationInstances = null;
        }

        var locationInteractionService = new LocationInteractionService(locationInteractionDefinitions);
        var scenarioActionResolver = dataCatalog?.Authoring.ScenarioProfiles.Count > 0
            ? new LocationScenarioActionResolver(dataCatalog.Authoring, placeOptions: dataCatalog.Mysteries.OptionIdsByLocation)
            : null;
        var findingAcquisitionService = dataCatalog?.Authoring.Findings.Count > 0
            ? new LocationFindingAcquisitionService(dataCatalog.Authoring, findItemService, mysteryService)
            : null;
        var findingAnalysisHandoffService = dataCatalog?.Authoring.Findings.Count > 0
            ? new FindingAnalysisHandoffService(dataCatalog.Authoring)
            : null;
        var locationPresentationResolver = new LocationInspectionPresentationResolver(
            locationInteractionDefinitions, dataCatalog?.Authoring, dataCatalog?.Scenes);
        inspectLocationCommand = new InspectLocationCommand(
            findingAcquisitionService,
            locationPresentationResolver);
        completeExpeditionCommand = new CompleteExpeditionCommand(findingAnalysisHandoffService, findItemService);
        sendScoutMissionCommand = new SendScoutMissionCommand(crossSystemData?.ScoutContent);
        scoutLocationSurroundingsCommand = new ScoutLocationSurroundingsCommand(
            crossSystemData?.ScoutContent,
            crossSystemData?.Evidence,
            crossSystemData?.FactionSignatures);
        getLocationInteractionCommand = new GetLocationInteractionCommand(locationInteractionService, scenarioActionResolver, dataCatalog?.Scenes);
        resolveLocationActionCommand = new ResolveLocationActionCommand(locationInteractionService, scenarioActionResolver, findingAcquisitionService);
        advanceLocationProjectCommand = new AdvanceLocationProjectCommand(locationInteractionDefinitions, findingAcquisitionService);
        var worldPhaseService = new WorldPhaseService(crossSystemData, dataCatalog?.Authoring);
        hazardService = dataCatalog == null || dataCatalog.Hazards.All.Count == 0 ? null : new HazardService(dataCatalog.Hazards);
        var scoutResolution = new ScoutMissionResolutionService(crossSystemData?.Evidence, crossSystemData?.FactionSignatures, crossSystemData?.ScoutContent,
            dataCatalog?.Hazards, dataCatalog?.HazardTexts, dataCatalog?.ScoutTexts);
        moveExpeditionCommand = new MoveExpeditionCommand(
            movementCostService,
            new KnowledgeService(),
            new FactionTerritoryEntryResolver(crossSystemData),
            locationPresentationResolver,
            hazardService,
            dataCatalog?.HazardTexts,
            scoutResolution,
            mysteryService);
        endDayCommand = new EndDayCommand(
            scoutMissionResolutionService: scoutResolution,
            worldPhaseService: worldPhaseService,
            hazardService: hazardService,
            hazardTexts: dataCatalog?.HazardTexts);
        advanceBaseTimeCommand = new AdvanceBaseTimeCommand(worldPhaseService, hazardService, scoutResolution);
        reputationRules = crossSystemData?.ReputationRules ?? ReputationRules.Default;
    }

    private readonly ReputationRules reputationRules;
    private readonly HeldScoutService heldScoutService;
    private readonly FindItemService? findItemService;
    private readonly MysteryService? mysteryService;

    /// <summary>Leads and open questions of the mysteries (core concept 4.2); null when the game data has none.</summary>
    public MysteryService? Mysteries => mysteryService;

    /// <summary>Find items (core concept 4.4); null when the game data has none.</summary>
    public FindItemService? FindItems => findItemService;

    /// <summary>Shows a carried find item to the people in the open conversation; they say whether it is theirs.</summary>
    public FindItemResult ShowFindItem(GameState game, string factionId, string itemId) =>
        findItemService?.Show(game, factionId, itemId) ?? FindItemResult.Rejected("No find items in this game.");

    /// <summary>Gives a carried find item back to the people it belongs to.</summary>
    public FindItemResult GiveBackFindItem(GameState game, string factionId, string itemId) =>
        findItemService?.GiveBack(game, factionId, itemId) ?? FindItemResult.Rejected("No find items in this game.");

    /// <summary>Packs an item from the find store for the next expedition.</summary>
    public FindItemResult TakeFindItemAlong(GameState game, string itemId) =>
        findItemService?.TakeAlong(game, itemId) ?? FindItemResult.Rejected("No find items in this game.");

    public FindItemResult PutFindItemBack(GameState game, string itemId) =>
        findItemService?.PutBack(game, itemId) ?? FindItemResult.Rejected("No find items in this game.");

    /// <summary>Hands an item from the find store to the archive for Knowledge Points.</summary>
    public FindItemResult HandFindItemToArchive(GameState game, string itemId) =>
        findItemService?.HandToArchive(game, itemId) ?? FindItemResult.Rejected("No find items in this game.");

    /// <summary>Lets the archive study whom an item in the find store belongs to.</summary>
    public FindItemResult StudyFindItemOrigin(GameState game, string itemId) =>
        findItemService?.StudyOrigin(game, itemId) ?? FindItemResult.Rejected("No find items in this game.");

    /// <summary>Asks the faction in the open conversation to let the expedition's scouts go (core concept 6.3).</summary>
    public HeldScoutResult ReclaimHeldScouts(GameState game, string factionId) => heldScoutService.Reclaim(game, factionId);

    /// <summary>The player-facing reputation level with a faction, such as "geduldet". The numbers stay hidden.</summary>
    public string DescribeReputation(GameState game, string factionId)
    {
        var faction = game?.FindFaction(factionId) ?? throw new ArgumentException("Unknown faction.", nameof(factionId));
        return ReputationRules.Word(game.ReputationOf(faction));
    }

    public GameState CreateTutorialGame()
    {
        var game = WithRules(TutorialGameFactory.Create(locationInstances, DataCatalog?.Tutorial));
        if (DataCatalog != null) FindItemService.PlaceAuthored(game.World, game.Factions, DataCatalog.FindItems);
        return game;
    }

    /// <summary>
    /// Creates the player-facing tutorial entry state before Expedition 1 has departed. The
    /// simulation session uses this entry point; the active fixture above remains available for
    /// focused command tests and developer scenarios.
    /// </summary>
    public GameState CreateTutorialBasePreparationGame()
    {
        return WithRules(TutorialGameFactory.CreateAtBasePreparation(locationInstances, DataCatalog?.Tutorial));
    }

    /// <summary>Starts a campaign from an unseen generated world. Player-facing generation UI belongs in Unity.</summary>
    public GameState CreateGeneratedGame(WorldGenerationRequest request)
    {
        var game = WithRules(TutorialGameFactory.CreateGenerated(worldGenBridge.Generate(request)));
        hazardService?.PlacePathHazards(game.World, game.Base.Location);
        return game;
    }

    /// <summary>Reputation bands come from the game data (core concept 5.3).</summary>
    private GameState WithRules(GameState game)
    {
        game.UseReputationRules(reputationRules);
        return game;
    }

    private static GameDataCatalog? TryLoadDefaultCatalog()
    {
        foreach (var root in CandidateGameDataRoots())
        {
            var catalog = GameDataCatalog.LoadFromDirectory(root);
            if (catalog != null) return catalog;
        }

        return null;
    }

    private static IEnumerable<string> CandidateGameDataRoots()
    {
        const string relative = "UnityHexMapView/Assets/StreamingAssets/GameData";
        yield return Path.Combine(Directory.GetCurrentDirectory(), relative);

        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
        {
            yield return Path.Combine(dir, relative);
            dir = Directory.GetParent(dir)?.FullName;
        }
    }

    public MoveExpeditionResult MoveExpedition(GameState game, HexCoord destination)
    {
        return moveExpeditionCommand.Execute(game, destination);
    }

    /// <summary>Moves into a tile with known hazards after the player has seen the warnings.</summary>
    public MoveExpeditionResult MoveExpedition(GameState game, HexCoord destination, bool acceptKnownHazards)
    {
        return moveExpeditionCommand.Execute(game, destination, acceptKnownHazards);
    }

    /// <summary>What the player can tell before sending scouts: experience, behaviour, known dangers on the route.</summary>
    public IReadOnlyList<string> DescribeScoutRisk(GameState game, IReadOnlyList<string> scoutMemberIds, ScoutDirection direction, int durationDays, ScoutMissionBehavior behavior)
    {
        return ScoutRiskDescription.Describe(game, scoutMemberIds, direction, durationDays, behavior, DataCatalog?.Hazards, DataCatalog?.HazardTexts, DataCatalog?.ScoutTexts);
    }

    /// <summary>Label for a missing-scout marker on the map, such as "Mara verschollen". Knowledge only.</summary>
    public string DescribeMissingScoutMarker(KnownMissingScoutState marker)
    {
        if (marker == null) throw new ArgumentNullException(nameof(marker));
        return (DataCatalog?.ScoutTexts ?? ScoutTextResolver.BuiltIn).Format(ScoutTextResolver.MissingMarker, marker.Names);
    }

    /// <summary>Warnings for known hazards on a tile today, for the map and the move preview. Knowledge only.</summary>
    public IReadOnlyList<string> GetHazardWarnings(GameState game, HexCoord coord)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (hazardService == null || DataCatalog == null) return Array.Empty<string>();
        return hazardService.WarningsFor(game, coord)
            .Select(warning => DataCatalog.HazardTexts.Warning(warning, coord, game.World.WorldDay))
            .ToList();
    }

    public EndDayResult EndDay(GameState game)
    {
        return endDayCommand.Execute(game);
    }

    public MapAnnotationResult AddMapMarker(GameState game, HexCoord coord, PlayerMapMarkerKind kind, string label, string? factionId = null)
    {
        return addMapMarkerCommand.Execute(game, coord, kind, label, factionId);
    }

    public MapAnnotationResult AddMapNote(GameState game, HexCoord coord, string text)
    {
        return addMapNoteCommand.Execute(game, coord, text);
    }

    public SendScoutMissionResult SendScoutMission(
        GameState game,
        IReadOnlyList<string> scoutMemberIds,
        ScoutDirection direction,
        int durationDays,
        ScoutMissionFocus focus,
        ScoutMissionBehavior behavior)
    {
        return sendScoutMissionCommand.Execute(game, scoutMemberIds, direction, durationDays, focus, behavior);
    }

    public SendScoutMissionResult ScoutLocationSurroundings(GameState game, string locationId, IReadOnlyList<string> scoutMemberIds)
    {
        return scoutLocationSurroundingsCommand.Execute(game, locationId, scoutMemberIds);
    }

    public InspectLocationResult InspectLocation(GameState game, HexCoord coord)
    {
        return inspectLocationCommand.Execute(game, coord);
    }

    public LocationInteractionQueryResult GetLocationInteraction(GameState game, string locationId)
    {
        return getLocationInteractionCommand.Execute(game, locationId);
    }

    /// <summary>Read-only preview of location options for a proposed expedition composition.</summary>
    public LocationInteractionQueryResult GetLocationInteraction(GameState game, string locationId, ExpeditionState expedition)
    {
        return getLocationInteractionCommand.Execute(game, locationId, expedition);
    }

    public LocationActionResult ResolveLocationAction(
        GameState game,
        string locationId,
        string actionId,
        LocationOutcomeTier? forcedTier = null,
        LocationRecoveryOutcome? forcedRecovery = null)
    {
        return resolveLocationActionCommand.Execute(game, locationId, actionId, forcedTier, forcedRecovery);
    }

    public LocationActionResult AdvanceLocationProject(GameState game, string locationId)
    {
        return advanceLocationProjectCommand.Execute(game, locationId);
    }

    public ResolveEventResult ResolveEvent(GameState game, string eventId, string optionId)
    {
        return resolveEventCommand.Execute(game, eventId, optionId);
    }

    public CompleteExpeditionResult CompleteExpedition(GameState game)
    {
        return completeExpeditionCommand.Execute(game);
    }

    public SceneDescriptionResult? GetBaseReturnPresentation(CompleteExpeditionResult result, string? locale = null)
    {
        if (result == null) throw new ArgumentNullException(nameof(result));
        return !result.Success || baseReturnSceneResolver == null ? null : baseReturnSceneResolver.Resolve(result, locale);
    }

    public SceneDescriptionResult? GetExpeditionMemorialPresentation(GameState game, string expeditionId, string? locale = null)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (string.IsNullOrWhiteSpace(expeditionId)) throw new ArgumentException("Expedition id is required.", nameof(expeditionId));
        var record = game.Base.LostExpeditions.FirstOrDefault(item => item.ExpeditionId == expeditionId);
        return record == null || expeditionMemorialSceneResolver == null
            ? null : expeditionMemorialSceneResolver.Resolve(record, locale);
    }

    public FailExpeditionResult FailExpedition(GameState game, string reason)
    {
        return failExpeditionCommand.Execute(game, reason);
    }

    public AdvanceBaseTimeResult AdvanceBaseTime(GameState game, int days = 1)
    {
        return advanceBaseTimeCommand.Execute(game, days);
    }

    public StartNewExpeditionResult StartNewExpedition(GameState game)
    {
        return startNewExpeditionCommand.Execute(game);
    }

    public StartNewExpeditionResult StartNewExpedition(GameState game, IReadOnlyList<string> memberIds)
    {
        return startNewExpeditionCommand.Execute(game, memberIds);
    }

    public StartNewExpeditionResult StartNewExpedition(
        GameState game,
        IReadOnlyList<string>? memberIds,
        IReadOnlyList<string>? unitIds,
        int rations,
        int medicine)
    {
        return startNewExpeditionCommand.Execute(game, memberIds, unitIds, rations, medicine);
    }

    /// <summary>Derives readiness for a planned loadout without starting the expedition (UI preview).</summary>
    public ExpeditionReadiness ComputeReadiness(GameState game, int memberCount, IReadOnlyList<string>? unitIds, int rations, int medicine)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        var units = new List<BaseUnitState>();
        if (unitIds != null)
        {
            foreach (var id in unitIds)
            {
                var unit = game.Base.UnitStock.FindUnit(id);
                if (unit != null)
                {
                    units.Add(unit);
                }
            }
        }

        return ExpeditionReadiness.Compute(memberCount, units, rations, medicine);
    }

    public StartBaseActionResult StartBaseAction(GameState game, BaseActionKind kind, string? memberId = null)
    {
        return startBaseActionCommand.Execute(game, kind, memberId);
    }

    public StartUpgradeResult StartUpgrade(GameState game, string upgradeId)
    {
        return startUpgradeCommand.Execute(game, upgradeId);
    }

    public EvaluateKnowledgeItemResult EvaluateKnowledgeItem(GameState game, string itemId)
    {
        var result = evaluateKnowledgeItemCommand.Execute(game, itemId);
        // Studying a find item tells whom it belongs to (core concept 4.4).
        if (result.Success) findItemService?.OnEvaluated(game, itemId);
        return result;
    }

    public PrepareSuppliesWithKnowledgeResult PrepareSuppliesWithKnowledge(GameState game)
    {
        return prepareSuppliesWithKnowledgeCommand.Execute(game);
    }

    public RecoverLostExpeditionResult RecoverLostExpedition(GameState game, HexCoord coord)
    {
        return recoverLostExpeditionCommand.Execute(game, coord);
    }

    public FactionInteractionResult OpenFactionInteraction(GameState game, string factionId, HexCoord coord)
    {
        return openFactionInteractionCommand.Execute(game, factionId, coord);
    }

    public FactionContactPresentation? GetActiveFactionContactPresentation(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (game.ActiveFactionInteraction == null || factionSceneResolver == null) return null;
        return factionSceneResolver.Resolve(game, game.ActiveFactionInteraction);
    }

    public FactionContactPresentation? GetCurrentEventContactPresentation(GameState game)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        return game.Events.Current == null || factionSceneResolver == null
            ? null
            : factionSceneResolver.ResolveDeliveredEvent(game, game.Events.Current);
    }

    public SceneDescriptionResult? GetCurrentEventScenePresentation(GameState game, string? locale = null)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        var eventState = game.Events.Current;
        if (eventState == null) return null;
        var contact = factionSceneResolver?.ResolveDeliveredEvent(game, eventState);
        return contact?.Scene ?? reportEventSceneResolver?.Resolve(eventState, locale);
    }

    public SceneDescriptionResult? GetScoutReturnPresentation(GameState game, string deliveryId, string? locale = null)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (string.IsNullOrWhiteSpace(deliveryId)) throw new ArgumentException("Delivery id is required.", nameof(deliveryId));
        var outcome = game.Knowledge.DeliveredMissionOutcomes.FirstOrDefault(item => item.DeliveryId == deliveryId);
        return outcome == null || scoutReturnSceneResolver == null ? null : scoutReturnSceneResolver.Resolve(game, outcome, locale);
    }

    public SceneDescriptionResult? GetScoutReturnPresentationForReport(GameState game, string reportId, string? locale = null)
    {
        if (game == null) throw new ArgumentNullException(nameof(game));
        if (string.IsNullOrWhiteSpace(reportId)) throw new ArgumentException("Report id is required.", nameof(reportId));
        var outcome = game.Knowledge.DeliveredMissionOutcomes
            .Where(item => item.DeliveredReportIds.Contains(reportId, StringComparer.Ordinal))
            .OrderByDescending(item => item.DeliveredWorldDay)
            .ThenByDescending(item => item.DeliveryId, StringComparer.Ordinal)
            .FirstOrDefault();
        return outcome == null || scoutReturnSceneResolver == null ? null : scoutReturnSceneResolver.Resolve(game, outcome, locale);
    }

    public FactionOfferResult PurchaseFactionOffer(GameState game, string offerId)
    {
        return purchaseFactionOfferCommand.Execute(game, offerId);
    }

    public FactionInteractionResult CloseFactionInteraction(GameState game)
    {
        return closeFactionInteractionCommand.Execute(game);
    }
}
}
