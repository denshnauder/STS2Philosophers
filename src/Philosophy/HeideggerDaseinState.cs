using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum HeideggerDaseinStage
{
    Invitation, ResultSituation, ResultDasein, ResultKept,
    // ENC-232 redesigned pages (Version == 2).
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}
internal enum HeideggerDaseinAction
{
    None, BeingInSituation, DescribeDasein, KeepHusserl, Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseTraceWorkflow,
    ChooseRecordCareLedger,
    ChooseMeasureBrokenHammer,
    ConfirmRecordSituation,
    ConfirmRecordDasein,
    ConfirmFarewell,
}
internal enum HeideggerDaseinStandard { None, Situation, Dasein, Husserlian }

/// <summary>
/// Heidegger's second-act room on the phenomenology-and-interpretation line.
/// The player either reads being from its situation, describes Dasein's
/// structures, or keeps Husserl and gives up the act's fixed slot.
/// </summary>
internal sealed class HeideggerDaseinState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "EDMUND_HUSSERL__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "MARTIN_HEIDEGGER__SELF_AND_OTHER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_073";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    /// <summary>True when a route, not the default line, placed this room in its act.</summary>
    public bool RoutePlaced { get; set; }

    /// <summary>The node a route arrives from when it places this room.</summary>
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public HeideggerDaseinStage Stage { get; set; }
    public HeideggerDaseinAction PendingAction { get; set; }
    public List<HeideggerDaseinAction> ConfirmedActions { get; set; } = [];
    public HeideggerDaseinStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool UpgradeApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsNotchedHammer => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HeideggerDaseinAction.ConfirmRecordSituation);

    [JsonIgnore]
    public bool GrantsDeckUpgrade => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HeideggerDaseinAction.ConfirmRecordDasein);

    [JsonIgnore]
    public bool OpensGadamerAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(HeideggerDaseinAction.ConfirmRecordSituation)
            || ConfirmedActions.Contains(HeideggerDaseinAction.ConfirmRecordDasein));

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    public static HeideggerDaseinState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static HeideggerDaseinState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static HeideggerDaseinState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = HeideggerDaseinStage.RedesignedA,
        PendingAction = HeideggerDaseinAction.None,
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
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is not (2 or 3)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != HeideggerDaseinAction.None
                || PendingAction != HeideggerDaseinAction.None
                    && !HeideggerDaseinFlow.Options(Stage).Contains(PendingAction))
                return false;
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (HeideggerDaseinAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !HeideggerDaseinFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                HeideggerDaseinFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != HeideggerDaseinAction.None
            || PendingAction != HeideggerDaseinAction.None
                && !HeideggerDaseinFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (HeideggerDaseinAction action in ConfirmedActions)
        {
            if (replay.Closed || !HeideggerDaseinFlow.Options(replay.Stage).Contains(action)) return false;
            HeideggerDaseinFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class HeideggerDaseinFlow
{
    public static IReadOnlyList<HeideggerDaseinAction> Options(HeideggerDaseinStage stage) => stage switch
    {
        HeideggerDaseinStage.Invitation =>
            [HeideggerDaseinAction.BeingInSituation, HeideggerDaseinAction.DescribeDasein,
                HeideggerDaseinAction.KeepHusserl],
        HeideggerDaseinStage.ResultSituation or HeideggerDaseinStage.ResultDasein
            or HeideggerDaseinStage.ResultKept =>
            [HeideggerDaseinAction.Leave],
        HeideggerDaseinStage.RedesignedA =>
            [HeideggerDaseinAction.ChooseTraceWorkflow, HeideggerDaseinAction.ChooseRecordCareLedger, HeideggerDaseinAction.ChooseMeasureBrokenHammer],
        HeideggerDaseinStage.RedesignedB =>
            [HeideggerDaseinAction.ConfirmRecordSituation],
        HeideggerDaseinStage.RedesignedC =>
            [HeideggerDaseinAction.ConfirmRecordDasein],
        HeideggerDaseinStage.RedesignedD =>
            [HeideggerDaseinAction.ConfirmFarewell],
        _ => [],
    };

    public static bool TryPrepare(HeideggerDaseinState state, HeideggerDaseinAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != HeideggerDaseinAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(HeideggerDaseinState state, HeideggerDaseinAction action)
    {
        switch (action)
        {
            case HeideggerDaseinAction.BeingInSituation:
                state.Standard = HeideggerDaseinStandard.Situation;
                state.EdgeCommitted = true;
                state.Stage = HeideggerDaseinStage.ResultSituation;
                break;
            case HeideggerDaseinAction.DescribeDasein:
                state.Standard = HeideggerDaseinStandard.Dasein;
                state.EdgeCommitted = true;
                state.Stage = HeideggerDaseinStage.ResultDasein;
                break;
            case HeideggerDaseinAction.KeepHusserl:
                state.Standard = HeideggerDaseinStandard.Husserlian;
                state.FixedDeclined = true;
                state.Stage = HeideggerDaseinStage.ResultKept;
                break;
            case HeideggerDaseinAction.Leave:
                state.Closed = true;
                break;
            case HeideggerDaseinAction.ChooseTraceWorkflow:
                state.Stage = HeideggerDaseinStage.RedesignedB;
                break;
            case HeideggerDaseinAction.ChooseRecordCareLedger:
                state.Stage = HeideggerDaseinStage.RedesignedC;
                break;
            case HeideggerDaseinAction.ChooseMeasureBrokenHammer:
                state.Stage = HeideggerDaseinStage.RedesignedD;
                break;
            case HeideggerDaseinAction.ConfirmRecordSituation:
                state.Standard = HeideggerDaseinStandard.Situation;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HeideggerDaseinAction.ConfirmRecordDasein:
                state.Standard = HeideggerDaseinStandard.Dasein;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HeideggerDaseinAction.ConfirmFarewell:
                state.Standard = HeideggerDaseinStandard.Husserlian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = HeideggerDaseinAction.None;
    }

    public static bool TryCommitPending(HeideggerDaseinState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == HeideggerDaseinAction.None) return false;
        HeideggerDaseinAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is HeideggerDaseinAction.ConfirmRecordSituation or HeideggerDaseinAction.ConfirmRecordDasein)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action == HeideggerDaseinAction.ConfirmFarewell)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex))
                    graph.TryDecline(journey, "Fixed", state.ActIndex);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is HeideggerDaseinAction.BeingInSituation or HeideggerDaseinAction.DescribeDasein;
        bool declines = action == HeideggerDaseinAction.KeepHusserl;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        if (declines && !journey.DeclinedFixedActs.Contains(declineAct)
            && !graph.TryDecline(journey, "Fixed", declineAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(HeideggerDaseinState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == (state.RoutePlaced ? state.ActIndex : 2) && !adopted && !journey.DeclinedFixedActs.Contains(3)
                && (journey.CurrentNodeId == HeideggerDaseinState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == HeideggerDaseinState.AdoptedNodeId;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        return !adopted && journey.LastFixedAct == declineAct
            && journey.DeclinedFixedActs.Contains(declineAct)
            && (journey.CurrentNodeId == HeideggerDaseinState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(HeideggerDaseinState state) => UpperSnake(state.Stage.ToString());

    public static string StageKey(HeideggerDaseinStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(HeideggerDaseinAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
