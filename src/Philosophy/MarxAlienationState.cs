using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum MarxAlienationStage
{
    Invitation, ResultAlienation, ResultProgress, ResultKept,
    // ENC-232 redesigned pages (Version == 2).
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}
internal enum MarxAlienationAction
{
    None, AlienatedLabor, HistoricalProgress, KeepHegel, Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseRecordAlienation,
    ChooseProductionConditions,
    ChoosePayStewardFixed,
    ConfirmLaborLedger,
    ConfirmProductionGold,
    ConfirmFarewellRedesigned,
}
internal enum MarxAlienationStandard { None, Alienation, Progress, Hegelian }

/// <summary>
/// Marx's third-act resolution on the history-and-power line. Hegel's fixed
/// second act is the prerequisite; the third act's single resolution is the
/// existing question edge 039 (switch to early Marx) or keeping Hegel.
/// </summary>
internal sealed class MarxAlienationState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const decimal ProductionConditionsGold = 90m;
    public const string SourceNodeId = "GEORG_WILHELM_FRIEDRICH_HEGEL__HISTORY_AND_POWER__CORE";
    public const string RousseauSourceNodeId = "ROUSSEAU__HISTORY_AND_POWER__CORE";
    public const string AdoptedNodeId = "KARL_MARX__HISTORY_AND_POWER__EARLY";
    public const string RequiredEdgeId = "WESTERN_EDGE_038";
    public const string CompletionEdgeId = "WESTERN_EDGE_039";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;

    /// <summary>True when a route, not the default line, placed this room in its act.</summary>
    public bool RoutePlaced { get; set; }

    /// <summary>The node a route arrives from when it places this room.</summary>
    public string RouteSourceNodeId { get; set; } = string.Empty;

    /// <summary>True when the boundary opens this room as a fixed slot, not a question.</summary>
    public bool FixedMode { get; set; }
    public MarxAlienationStage Stage { get; set; }
    public MarxAlienationAction PendingAction { get; set; }
    public List<MarxAlienationAction> ConfirmedActions { get; set; } = [];
    public MarxAlienationStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool QuestionDeclined { get; set; }
    public bool Closed { get; set; }
    public bool GoldRewardApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsLaborLedger => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(MarxAlienationAction.ConfirmLaborLedger);

    [JsonIgnore]
    public bool GrantsProductionGold => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(MarxAlienationAction.ConfirmProductionGold);

    public int ActIndex { get; set; } = 3;
    public string EdgeId { get; set; } = CompletionEdgeId;

    public bool IsRousseauSource => RouteSourceNodeId == RousseauSourceNodeId;

    public static MarxAlienationState Create(string instanceId) => CreateAt(instanceId, 3, CompletionEdgeId);

    public static MarxAlienationState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static MarxAlienationState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        EdgeId = CompletionEdgeId,
        FixedMode = true,
        RoutePlaced = true,
        Stage = MarxAlienationStage.RedesignedA,
        PendingAction = MarxAlienationAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex != 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != MarxAlienationAction.None
                || PendingAction != MarxAlienationAction.None
                    && !MarxAlienationFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesignedAct3(InstanceId);
            foreach (MarxAlienationAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !MarxAlienationFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                MarxAlienationFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && QuestionDeclined == redesignedReplay.QuestionDeclined
                && Closed == redesignedReplay.Closed;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != MarxAlienationAction.None
            || PendingAction != MarxAlienationAction.None
                && !MarxAlienationFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (MarxAlienationAction action in ConfirmedActions)
        {
            if (replay.Closed || !MarxAlienationFlow.Options(replay.Stage).Contains(action)) return false;
            MarxAlienationFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && QuestionDeclined == replay.QuestionDeclined && Closed == replay.Closed;
    }
}

internal static class MarxAlienationFlow
{
    public static IReadOnlyList<MarxAlienationAction> Options(MarxAlienationStage stage) => stage switch
    {
        MarxAlienationStage.Invitation =>
            [MarxAlienationAction.AlienatedLabor, MarxAlienationAction.HistoricalProgress,
                MarxAlienationAction.KeepHegel],
        MarxAlienationStage.ResultAlienation or MarxAlienationStage.ResultProgress
            or MarxAlienationStage.ResultKept => [MarxAlienationAction.Leave],
        MarxAlienationStage.RedesignedA =>
            [MarxAlienationAction.ChooseRecordAlienation, MarxAlienationAction.ChooseProductionConditions, MarxAlienationAction.ChoosePayStewardFixed],
        MarxAlienationStage.RedesignedB =>
            [MarxAlienationAction.ConfirmLaborLedger],
        MarxAlienationStage.RedesignedC =>
            [MarxAlienationAction.ConfirmProductionGold],
        MarxAlienationStage.RedesignedD =>
            [MarxAlienationAction.ConfirmFarewellRedesigned],
        _ => [],
    };

    public static bool TryPrepare(MarxAlienationState state, MarxAlienationAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != MarxAlienationAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(MarxAlienationState state, MarxAlienationAction action)
    {
        switch (action)
        {
            case MarxAlienationAction.AlienatedLabor:
                state.Standard = MarxAlienationStandard.Alienation;
                state.EdgeCommitted = true;
                state.Stage = MarxAlienationStage.ResultAlienation;
                break;
            case MarxAlienationAction.HistoricalProgress:
                state.Standard = MarxAlienationStandard.Progress;
                state.EdgeCommitted = true;
                state.Stage = MarxAlienationStage.ResultProgress;
                break;
            case MarxAlienationAction.KeepHegel:
                state.Standard = MarxAlienationStandard.Hegelian;
                state.QuestionDeclined = true;
                state.Stage = MarxAlienationStage.ResultKept;
                break;
            case MarxAlienationAction.Leave:
                state.Closed = true;
                break;
            case MarxAlienationAction.ChooseRecordAlienation:
                state.Stage = MarxAlienationStage.RedesignedB;
                break;
            case MarxAlienationAction.ChooseProductionConditions:
                state.Stage = MarxAlienationStage.RedesignedC;
                break;
            case MarxAlienationAction.ChoosePayStewardFixed:
                state.Stage = MarxAlienationStage.RedesignedD;
                break;
            case MarxAlienationAction.ConfirmLaborLedger:
                state.Standard = MarxAlienationStandard.Alienation;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case MarxAlienationAction.ConfirmProductionGold:
                state.Standard = MarxAlienationStandard.Progress;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case MarxAlienationAction.ConfirmFarewellRedesigned:
                state.Standard = MarxAlienationStandard.Hegelian;
                state.QuestionDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = MarxAlienationAction.None;
    }

    public static bool TryCommitPending(MarxAlienationState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == MarxAlienationAction.None) return false;
        MarxAlienationAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is MarxAlienationAction.ConfirmLaborLedger or MarxAlienationAction.ConfirmProductionGold)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action == MarxAlienationAction.ConfirmFarewellRedesigned)
            {
                if (!journey.DeclinedFixedActs.Contains(3))
                    graph.TryDecline(journey, "Fixed", 3);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is MarxAlienationAction.AlienatedLabor or MarxAlienationAction.HistoricalProgress;
        bool declines = action == MarxAlienationAction.KeepHegel;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && state.FixedMode)
        {
            if (!journey.DeclinedFixedActs.Contains(state.ActIndex)
                && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        }
        else if (declines && !journey.ResolvedQuestionActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Question", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(MarxAlienationState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        int act = state.ActIndex;
        // A route may place this room in act two, where the boundary opens it
        // directly and there is no act-three question to answer.
        bool onRoute = state.RoutePlaced || act != 3;
        bool atSource = journey.CurrentNodeId == MarxAlienationState.SourceNodeId
            || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId;
        if (!state.RoutePlaced && !journey.CompletedEdgeIds.Contains(MarxAlienationState.RequiredEdgeId)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        bool asked = journey.ResolvedQuestionActs.Contains(act);
        if (state.FixedMode)
        {
            if (!state.EdgeCommitted && !state.QuestionDeclined)
                return journey.LastFixedAct == act && !adopted
                    && (onRoute || atSource);
            if (state.EdgeCommitted)
                return !state.QuestionDeclined && adopted
                    && journey.LastFixedAct >= Math.Min(3, act + 1)
                    && journey.CurrentNodeId == MarxAlienationState.AdoptedNodeId;
            return !adopted && journey.DeclinedFixedActs.Contains(act)
                && journey.LastFixedAct == act && (onRoute || atSource);
        }
        if (!state.EdgeCommitted && !state.QuestionDeclined)
            return journey.LastFixedAct == act && !adopted && !asked
                && (onRoute || atSource);
        if (state.EdgeCommitted)
            return !state.QuestionDeclined && adopted && journey.LastFixedAct == act && asked
                && (onRoute || journey.CurrentNodeId == MarxAlienationState.AdoptedNodeId);
        return !adopted && journey.LastFixedAct == act && asked
            && (onRoute || atSource);
    }

    public static string DescriptionKey(MarxAlienationState state) => state.Stage switch
    {
        MarxAlienationStage.Invitation => state.IsRousseauSource ? "INVITATION_ROUSSEAU" : "INVITATION",
        MarxAlienationStage.ResultAlienation => "RESULT_ALIENATION",
        MarxAlienationStage.ResultProgress => "RESULT_PROGRESS",
        MarxAlienationStage.ResultKept => state.IsRousseauSource ? "RESULT_KEPT_ROUSSEAU" : "RESULT_KEPT",
        MarxAlienationStage.RedesignedA => "REDESIGNED_A",
        MarxAlienationStage.RedesignedB => "REDESIGNED_B",
        MarxAlienationStage.RedesignedC => "REDESIGNED_C",
        MarxAlienationStage.RedesignedD => "REDESIGNED_D",
        _ => "INVITATION",
    };

    /// <summary>The page whose option keys belong to this saved source and stage.</summary>
    public static string PageKey(MarxAlienationState state) => state.Stage switch
    {
        MarxAlienationStage.Invitation => state.IsRousseauSource ? "INVITATION_ROUSSEAU" : "INVITATION",
        MarxAlienationStage.ResultKept => state.IsRousseauSource ? "RESULT_KEPT_ROUSSEAU" : "RESULT_KEPT",
        _ => StageKey(state.Stage),
    };

    public static string StageKey(MarxAlienationStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(MarxAlienationState state, MarxAlienationAction action) =>
        action == MarxAlienationAction.KeepHegel && state.IsRousseauSource
            ? "KEEP_ROUSSEAU" : UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
