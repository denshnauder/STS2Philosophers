using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum CarnapFramework
{
    None,
    Observation,
    Region,
}

internal enum CarnapFrameworkChoiceStage
{
    Rules,
    Evidence,
    ResultTranslated,
    ResultLimited,
    ResultConvenient,
    // Redesigned ENC-233
    RedesignInvitation,
    RedesignTranslateResult,
    RedesignLimitsResult,
    RedesignDeclineResult,
}

internal enum CarnapFrameworkChoiceAction
{
    None,
    ChooseObservation,
    ChooseRegion,
    BuildTranslation,
    PublishLimited,
    KeepConvenient,
    Leave,
    // Redesigned ENC-233
    RedesignTranslate,
    RedesignLimits,
    RedesignDecline,
    ConfirmTranslateTable,
    SkipTranslateTable,
    ConfirmLimitsUpgrade,
    LeaveCarnap,
}

internal enum CarnapFrameworkChoiceOutcome
{
    None,
    Translated,
    Limited,
    Convenient,
}

internal sealed class CarnapFrameworkChoiceState : IEventGoldCostState
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "ARISTOTLE__LANGUAGE_AND_MEANING__CORE";
    public const string RequiredQuestionAct = "2";
    public const decimal RedesignTranslateGoldCost = 15m;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool IsRedesigned { get; set; }
    public string SourceNode { get; set; } = SourceNodeId;
    public bool RequiresResolvedQuestion { get; set; } = true;
    public CarnapFrameworkChoiceStage Stage { get; set; }
    public CarnapFrameworkChoiceAction PendingAction { get; set; }
    public List<CarnapFrameworkChoiceAction> ConfirmedActions { get; set; } = [];
    public CarnapFramework Framework { get; set; }
    public bool TranslationBuilt { get; set; }
    public bool CrossFrameworkLimitShown { get; set; }
    public CarnapFrameworkChoiceOutcome Outcome { get; set; }
    public bool CostAttempted { get; set; }
    public bool CostPaid { get; set; }
    public decimal CostGoldBefore { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;
    public decimal CostGoldAfter { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;
    public bool CardUpgradeResolved { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool GrantsTranslationTable => IsRedesigned && ConfirmedActions is not null
        && ConfirmedActions.Contains(CarnapFrameworkChoiceAction.ConfirmTranslateTable);

    [JsonIgnore]
    public bool GrantsCardUpgrade => IsRedesigned && ConfirmedActions is not null
        && ConfirmedActions.Contains(CarnapFrameworkChoiceAction.ConfirmLimitsUpgrade);

    public static CarnapFrameworkChoiceState Create(string instanceId) => new()
    {
        InstanceId = instanceId,
        Stage = CarnapFrameworkChoiceStage.Rules,
    };

    public static CarnapFrameworkChoiceState CreateRedesigned(string instanceId) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        SourceNode = WittgensteinGameState.AdoptedNodeId,
        RequiresResolvedQuestion = false,
        Stage = CarnapFrameworkChoiceStage.RedesignInvitation,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        SourceNode = string.IsNullOrWhiteSpace(SourceNode) ? SourceNodeId : SourceNode;
        ConfirmedActions ??= [];
    }

    public bool IsUsable()
    {
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || !Enum.IsDefined(Framework) || !Enum.IsDefined(Outcome)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || (CostAttempted && Outcome == CarnapFrameworkChoiceOutcome.None)
            || (CostPaid && !CostAttempted)) return false;

        if (IsRedesigned)
        {
            CarnapFrameworkChoiceStage replay = CarnapFrameworkChoiceStage.RedesignInvitation;
            bool closed = false;
            foreach (CarnapFrameworkChoiceAction action in ConfirmedActions)
            {
                if (closed || !CarnapFrameworkChoiceFlow.Options(replay).Contains(action)) return false;
                replay = CarnapFrameworkChoiceFlow.Next(replay, action);
                closed = CarnapFrameworkChoiceFlow.ClosesEvent(action);
            }
            return replay == Stage && closed == Closed
                && (PendingAction == CarnapFrameworkChoiceAction.None
                    || !Closed && CarnapFrameworkChoiceFlow.Options(Stage).Contains(PendingAction));
        }

        if ((Stage == CarnapFrameworkChoiceStage.Rules) != (Framework == CarnapFramework.None)
            || TranslationBuilt != (Outcome == CarnapFrameworkChoiceOutcome.Translated)
            || CrossFrameworkLimitShown != (Outcome is CarnapFrameworkChoiceOutcome.Limited
                or CarnapFrameworkChoiceOutcome.Convenient)
            || Outcome switch
            {
                CarnapFrameworkChoiceOutcome.None => Stage is not (CarnapFrameworkChoiceStage.Rules
                    or CarnapFrameworkChoiceStage.Evidence),
                CarnapFrameworkChoiceOutcome.Translated =>
                    Stage != CarnapFrameworkChoiceStage.ResultTranslated,
                CarnapFrameworkChoiceOutcome.Limited =>
                    Stage != CarnapFrameworkChoiceStage.ResultLimited,
                CarnapFrameworkChoiceOutcome.Convenient =>
                    Stage != CarnapFrameworkChoiceStage.ResultConvenient,
                _ => true,
            }) return false;

        CarnapFrameworkChoiceStage legacyReplay = CarnapFrameworkChoiceStage.Rules;
        CarnapFramework replayFramework = CarnapFramework.None;
        bool legacyClosed = false;
        foreach (CarnapFrameworkChoiceAction action in ConfirmedActions)
        {
            if (legacyClosed || !CarnapFrameworkChoiceFlow.Options(legacyReplay).Contains(action)) return false;
            replayFramework = action switch
            {
                CarnapFrameworkChoiceAction.ChooseObservation => CarnapFramework.Observation,
                CarnapFrameworkChoiceAction.ChooseRegion => CarnapFramework.Region,
                _ => replayFramework,
            };
            legacyReplay = CarnapFrameworkChoiceFlow.Next(legacyReplay, action);
            legacyClosed = action == CarnapFrameworkChoiceAction.Leave;
        }
        return legacyReplay == Stage && legacyClosed == Closed && replayFramework == Framework
            && (PendingAction == CarnapFrameworkChoiceAction.None
                || !Closed && CarnapFrameworkChoiceFlow.Options(Stage).Contains(PendingAction));
    }

    public decimal Cost => Outcome == CarnapFrameworkChoiceOutcome.Translated ? RedesignTranslateGoldCost : 0m;
}

internal static class CarnapFrameworkChoiceFlow
{
    public static bool TryPrepare(CarnapFrameworkChoiceState state, CarnapFrameworkChoiceAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != CarnapFrameworkChoiceAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPending(CarnapFrameworkChoiceState state, WesternJourneyState journey)
    {
        if (!IsRouteConsistent(state, journey)
            || state.PendingAction == CarnapFrameworkChoiceAction.None
            || !Options(state.Stage).Contains(state.PendingAction)) return false;
        CarnapFrameworkChoiceAction action = state.PendingAction;
        Apply(state, action);
        state.ConfirmedActions.Add(action);
        state.PendingAction = CarnapFrameworkChoiceAction.None;
        if (state.IsRedesigned && !journey.SeenThinkerIds.Contains("RUDOLF_CARNAP"))
            journey.SeenThinkerIds.Add("RUDOLF_CARNAP");
        return true;
    }

    public static bool ClosesEvent(CarnapFrameworkChoiceAction action) => action is
        CarnapFrameworkChoiceAction.Leave
        or CarnapFrameworkChoiceAction.ConfirmTranslateTable
        or CarnapFrameworkChoiceAction.SkipTranslateTable
        or CarnapFrameworkChoiceAction.ConfirmLimitsUpgrade
        or CarnapFrameworkChoiceAction.LeaveCarnap;

    public static IReadOnlyList<CarnapFrameworkChoiceAction> Options(CarnapFrameworkChoiceStage stage) =>
        stage switch
        {
            // Legacy
            CarnapFrameworkChoiceStage.Rules =>
                [CarnapFrameworkChoiceAction.ChooseObservation, CarnapFrameworkChoiceAction.ChooseRegion],
            CarnapFrameworkChoiceStage.Evidence =>
                [CarnapFrameworkChoiceAction.BuildTranslation,
                    CarnapFrameworkChoiceAction.PublishLimited,
                    CarnapFrameworkChoiceAction.KeepConvenient],
            CarnapFrameworkChoiceStage.ResultTranslated or
            CarnapFrameworkChoiceStage.ResultLimited or
            CarnapFrameworkChoiceStage.ResultConvenient => [CarnapFrameworkChoiceAction.Leave],
            // Redesigned ENC-233
            CarnapFrameworkChoiceStage.RedesignInvitation =>
                [CarnapFrameworkChoiceAction.RedesignTranslate, CarnapFrameworkChoiceAction.RedesignLimits,
                    CarnapFrameworkChoiceAction.RedesignDecline],
            CarnapFrameworkChoiceStage.RedesignTranslateResult =>
                [CarnapFrameworkChoiceAction.ConfirmTranslateTable, CarnapFrameworkChoiceAction.SkipTranslateTable],
            CarnapFrameworkChoiceStage.RedesignLimitsResult =>
                [CarnapFrameworkChoiceAction.ConfirmLimitsUpgrade],
            CarnapFrameworkChoiceStage.RedesignDeclineResult =>
                [CarnapFrameworkChoiceAction.LeaveCarnap],
            _ => [],
        };

    public static CarnapFrameworkChoiceStage Next(CarnapFrameworkChoiceStage stage,
        CarnapFrameworkChoiceAction action) => (stage, action) switch
        {
            (CarnapFrameworkChoiceStage.Rules, CarnapFrameworkChoiceAction.ChooseObservation)
                or (CarnapFrameworkChoiceStage.Rules, CarnapFrameworkChoiceAction.ChooseRegion) =>
                CarnapFrameworkChoiceStage.Evidence,
            (CarnapFrameworkChoiceStage.Evidence, CarnapFrameworkChoiceAction.BuildTranslation) =>
                CarnapFrameworkChoiceStage.ResultTranslated,
            (CarnapFrameworkChoiceStage.Evidence, CarnapFrameworkChoiceAction.PublishLimited) =>
                CarnapFrameworkChoiceStage.ResultLimited,
            (CarnapFrameworkChoiceStage.Evidence, CarnapFrameworkChoiceAction.KeepConvenient) =>
                CarnapFrameworkChoiceStage.ResultConvenient,
            (CarnapFrameworkChoiceStage.ResultTranslated or CarnapFrameworkChoiceStage.ResultLimited
                or CarnapFrameworkChoiceStage.ResultConvenient, CarnapFrameworkChoiceAction.Leave) => stage,
            (CarnapFrameworkChoiceStage.RedesignInvitation, CarnapFrameworkChoiceAction.RedesignTranslate) =>
                CarnapFrameworkChoiceStage.RedesignTranslateResult,
            (CarnapFrameworkChoiceStage.RedesignInvitation, CarnapFrameworkChoiceAction.RedesignLimits) =>
                CarnapFrameworkChoiceStage.RedesignLimitsResult,
            (CarnapFrameworkChoiceStage.RedesignInvitation, CarnapFrameworkChoiceAction.RedesignDecline) =>
                CarnapFrameworkChoiceStage.RedesignDeclineResult,
            (_, CarnapFrameworkChoiceAction.ConfirmTranslateTable
                or CarnapFrameworkChoiceAction.SkipTranslateTable
                or CarnapFrameworkChoiceAction.ConfirmLimitsUpgrade
                or CarnapFrameworkChoiceAction.LeaveCarnap) => stage,
            _ => throw new InvalidOperationException($"Invalid Carnap transition {stage}/{action}."),
        };

    public static bool IsRouteConsistent(CarnapFrameworkChoiceState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        int minimumFixed = state.RequiresResolvedQuestion ? 2 : 3;
        if (journey.CurrentNodeId != state.SourceNode
            || journey.LastFixedAct < minimumFixed
            || state.RequiresResolvedQuestion && !journey.ResolvedQuestionActs.Contains(2)
            || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_029")
            || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_030")
            || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_011")) return false;
        return state.Outcome == CarnapFrameworkChoiceOutcome.None
            || state.ConfirmedActions.Contains(state.Outcome switch
            {
                CarnapFrameworkChoiceOutcome.Translated => CarnapFrameworkChoiceAction.BuildTranslation,
                CarnapFrameworkChoiceOutcome.Limited => CarnapFrameworkChoiceAction.PublishLimited,
                CarnapFrameworkChoiceOutcome.Convenient => CarnapFrameworkChoiceAction.KeepConvenient,
                _ => CarnapFrameworkChoiceAction.None,
            });
    }

    public static string StageKey(CarnapFrameworkChoiceStage stage) => ToUpperSnake(stage.ToString());
    public static string ActionKey(CarnapFrameworkChoiceAction action) => ToUpperSnake(action.ToString());
    public static string DescriptionKey(CarnapFrameworkChoiceState state) => StageKey(state.Stage);

    private static void Apply(CarnapFrameworkChoiceState state, CarnapFrameworkChoiceAction action)
    {
        switch (action)
        {
            case CarnapFrameworkChoiceAction.ChooseObservation:
                state.Framework = CarnapFramework.Observation;
                state.Stage = CarnapFrameworkChoiceStage.Evidence;
                break;
            case CarnapFrameworkChoiceAction.ChooseRegion:
                state.Framework = CarnapFramework.Region;
                state.Stage = CarnapFrameworkChoiceStage.Evidence;
                break;
            case CarnapFrameworkChoiceAction.BuildTranslation:
                state.TranslationBuilt = true;
                state.Outcome = CarnapFrameworkChoiceOutcome.Translated;
                state.Stage = CarnapFrameworkChoiceStage.ResultTranslated;
                break;
            case CarnapFrameworkChoiceAction.PublishLimited:
                state.CrossFrameworkLimitShown = true;
                state.Outcome = CarnapFrameworkChoiceOutcome.Limited;
                state.Stage = CarnapFrameworkChoiceStage.ResultLimited;
                break;
            case CarnapFrameworkChoiceAction.KeepConvenient:
                state.CrossFrameworkLimitShown = true;
                state.Outcome = CarnapFrameworkChoiceOutcome.Convenient;
                state.Stage = CarnapFrameworkChoiceStage.ResultConvenient;
                break;
            case CarnapFrameworkChoiceAction.Leave:
                state.Closed = true;
                break;
            // Redesigned ENC-233
            case CarnapFrameworkChoiceAction.RedesignTranslate:
                state.Stage = CarnapFrameworkChoiceStage.RedesignTranslateResult;
                break;
            case CarnapFrameworkChoiceAction.RedesignLimits:
                state.Stage = CarnapFrameworkChoiceStage.RedesignLimitsResult;
                break;
            case CarnapFrameworkChoiceAction.RedesignDecline:
                state.Stage = CarnapFrameworkChoiceStage.RedesignDeclineResult;
                break;
            case CarnapFrameworkChoiceAction.ConfirmTranslateTable:
                state.TranslationBuilt = true;
                state.Outcome = CarnapFrameworkChoiceOutcome.Translated;
                state.Closed = true;
                break;
            case CarnapFrameworkChoiceAction.SkipTranslateTable:
                state.Outcome = CarnapFrameworkChoiceOutcome.Convenient;
                state.Closed = true;
                break;
            case CarnapFrameworkChoiceAction.ConfirmLimitsUpgrade:
                state.CrossFrameworkLimitShown = true;
                state.Outcome = CarnapFrameworkChoiceOutcome.Limited;
                state.Closed = true;
                break;
            case CarnapFrameworkChoiceAction.LeaveCarnap:
                state.Outcome = CarnapFrameworkChoiceOutcome.Convenient;
                state.Closed = true;
                break;
        }
    }

    private static string ToUpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
