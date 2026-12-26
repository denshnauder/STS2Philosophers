using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum BenthamUtilityStage
{
    Invitation, ResultUtility, ResultBoundary, ResultKept,
    RedesignedAct1A, RedesignedAct1B, RedesignedAct1C,
    RedesignedAct2A, RedesignedAct2B, RedesignedAct2C, RedesignedAct2D,
}
internal enum BenthamUtilityAction
{
    None, AggregateUtility, KeepIndividualBoundary, KeepSocrates, Leave,
    ChooseAct1Calculate, ChooseAct1Defer,
    ConfirmAct1UtilityBoard, ConfirmAct1DeclineFromB, ConfirmAct1DeclineFromC,
    ChooseAct2Aggregate, ChooseAct2Boundary, ChooseAct2DrawLots,
    ConfirmAct2UtilityBoard, ConfirmAct2DeclineFromB,
    ConfirmAct2Boundary, ConfirmAct2DeclineFromC,
    ConfirmAct2DeclineFromD,
}
internal enum BenthamUtilityStandard { None, Utility, Boundary, Socratic }

/// <summary>
/// Kierkegaard's first-act room on the self-and-other line. The player either
/// takes the leap of faith, keeps the ethical universal, or stays with Socrates
/// and gives up the act's fixed slot.
/// </summary>
internal sealed class BenthamUtilityState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "SOCRATES__VIRTUE_AND_HAPPINESS__CORE";
    public const string AdoptedNodeId = "BENTHAM__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_065";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public BenthamUtilityStage Stage { get; set; }
    public BenthamUtilityAction PendingAction { get; set; }
    public List<BenthamUtilityAction> ConfirmedActions { get; set; } = [];
    public BenthamUtilityStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool EarlySwitchToMillAct2 { get; set; }
    public bool OpensMillAct3 { get; set; }
    public bool GrantsUtilityBoard { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public string TargetNodeId { get; set; } = AdoptedNodeId;
    public string RoomSourceNodeId { get; set; } = SourceNodeId;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    public static BenthamUtilityState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static BenthamUtilityState CreateAt(string instanceId, int actIndex, string edgeId,
        string? targetNodeId = null, string? roomSourceNodeId = null) => new()
    {
        InstanceId = instanceId,
        ActIndex = actIndex,
        EdgeId = edgeId,
        TargetNodeId = targetNodeId ?? AdoptedNodeId,
        RoomSourceNodeId = roomSourceNodeId ?? SourceNodeId,
    };

    public static BenthamUtilityState CreateRedesignedAct1(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 1,
        EdgeId = "WESTERN_EDGE_168",
        Stage = BenthamUtilityStage.RedesignedAct1A,
    };

    public static BenthamUtilityState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = CompletionEdgeId,
        Stage = BenthamUtilityStage.RedesignedAct2A,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        TargetNodeId = string.IsNullOrWhiteSpace(TargetNodeId) ? AdoptedNodeId : TargetNodeId;
        RoomSourceNodeId = string.IsNullOrWhiteSpace(RoomSourceNodeId) ? SourceNodeId : RoomSourceNodeId;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is not (1 or 2)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(a => !Enum.IsDefined(a))
                || Closed && PendingAction != BenthamUtilityAction.None
                || PendingAction != BenthamUtilityAction.None
                    && !BenthamUtilityFlow.Options(Stage).Contains(PendingAction))
                return false;
            var r = ActIndex == 1 ? CreateRedesignedAct1(InstanceId) : CreateRedesignedAct2(InstanceId);
            foreach (BenthamUtilityAction action in ConfirmedActions)
            {
                if (r.Closed || !BenthamUtilityFlow.Options(r.Stage).Contains(action)) return false;
                BenthamUtilityFlow.Apply(r, action);
            }
            return Stage == r.Stage && Closed == r.Closed
                && EarlySwitchToMillAct2 == r.EarlySwitchToMillAct2
                && OpensMillAct3 == r.OpensMillAct3
                && GrantsUtilityBoard == r.GrantsUtilityBoard;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != BenthamUtilityAction.None
            || PendingAction != BenthamUtilityAction.None
                && !BenthamUtilityFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (BenthamUtilityAction action in ConfirmedActions)
        {
            if (replay.Closed || !BenthamUtilityFlow.Options(replay.Stage).Contains(action)) return false;
            BenthamUtilityFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class BenthamUtilityFlow
{
    public static IReadOnlyList<BenthamUtilityAction> Options(BenthamUtilityStage stage) => stage switch
    {
        BenthamUtilityStage.Invitation =>
            [BenthamUtilityAction.AggregateUtility, BenthamUtilityAction.KeepIndividualBoundary,
                BenthamUtilityAction.KeepSocrates],
        BenthamUtilityStage.ResultUtility or BenthamUtilityStage.ResultBoundary
            or BenthamUtilityStage.ResultKept => [BenthamUtilityAction.Leave],
        BenthamUtilityStage.RedesignedAct1A =>
            [BenthamUtilityAction.ChooseAct1Calculate, BenthamUtilityAction.ChooseAct1Defer],
        BenthamUtilityStage.RedesignedAct1B =>
            [BenthamUtilityAction.ConfirmAct1UtilityBoard, BenthamUtilityAction.ConfirmAct1DeclineFromB],
        BenthamUtilityStage.RedesignedAct1C =>
            [BenthamUtilityAction.ConfirmAct1DeclineFromC],
        BenthamUtilityStage.RedesignedAct2A =>
            [BenthamUtilityAction.ChooseAct2Aggregate, BenthamUtilityAction.ChooseAct2Boundary,
                BenthamUtilityAction.ChooseAct2DrawLots],
        BenthamUtilityStage.RedesignedAct2B =>
            [BenthamUtilityAction.ConfirmAct2UtilityBoard, BenthamUtilityAction.ConfirmAct2DeclineFromB],
        BenthamUtilityStage.RedesignedAct2C =>
            [BenthamUtilityAction.ConfirmAct2Boundary, BenthamUtilityAction.ConfirmAct2DeclineFromC],
        BenthamUtilityStage.RedesignedAct2D =>
            [BenthamUtilityAction.ConfirmAct2DeclineFromD],
        _ => [],
    };

    public static bool TryPrepare(BenthamUtilityState state, BenthamUtilityAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != BenthamUtilityAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(BenthamUtilityState state, BenthamUtilityAction action)
    {
        switch (action)
        {
            case BenthamUtilityAction.AggregateUtility:
                state.Standard = BenthamUtilityStandard.Utility;
                state.EdgeCommitted = true;
                state.Stage = BenthamUtilityStage.ResultUtility;
                break;
            case BenthamUtilityAction.KeepIndividualBoundary:
                state.Standard = BenthamUtilityStandard.Boundary;
                state.EdgeCommitted = true;
                state.Stage = BenthamUtilityStage.ResultBoundary;
                break;
            case BenthamUtilityAction.KeepSocrates:
                state.Standard = BenthamUtilityStandard.Socratic;
                state.FixedDeclined = true;
                state.Stage = BenthamUtilityStage.ResultKept;
                break;
            case BenthamUtilityAction.Leave:
                state.Closed = true;
                break;
            case BenthamUtilityAction.ChooseAct1Calculate:
                state.Stage = BenthamUtilityStage.RedesignedAct1B;
                break;
            case BenthamUtilityAction.ChooseAct1Defer:
                state.Stage = BenthamUtilityStage.RedesignedAct1C;
                break;
            case BenthamUtilityAction.ConfirmAct1UtilityBoard:
                state.EarlySwitchToMillAct2 = true;
                state.GrantsUtilityBoard = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case BenthamUtilityAction.ConfirmAct1DeclineFromB:
            case BenthamUtilityAction.ConfirmAct1DeclineFromC:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case BenthamUtilityAction.ChooseAct2Aggregate:
                state.Stage = BenthamUtilityStage.RedesignedAct2B;
                break;
            case BenthamUtilityAction.ChooseAct2Boundary:
                state.Stage = BenthamUtilityStage.RedesignedAct2C;
                break;
            case BenthamUtilityAction.ChooseAct2DrawLots:
                state.Stage = BenthamUtilityStage.RedesignedAct2D;
                break;
            case BenthamUtilityAction.ConfirmAct2UtilityBoard:
                state.OpensMillAct3 = true;
                state.GrantsUtilityBoard = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case BenthamUtilityAction.ConfirmAct2Boundary:
                state.OpensMillAct3 = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case BenthamUtilityAction.ConfirmAct2DeclineFromB:
            case BenthamUtilityAction.ConfirmAct2DeclineFromC:
            case BenthamUtilityAction.ConfirmAct2DeclineFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = BenthamUtilityAction.None;
    }

    public static bool TryCommitPending(BenthamUtilityState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == BenthamUtilityAction.None) return false;
        BenthamUtilityAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is BenthamUtilityAction.AggregateUtility or BenthamUtilityAction.KeepIndividualBoundary;
        bool declines = action == BenthamUtilityAction.KeepSocrates;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(BenthamUtilityState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int declined = state.ActIndex;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == state.ActIndex && !adopted && !journey.DeclinedFixedActs.Contains(declined)
                && journey.CurrentNodeId == state.RoomSourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                && journey.CurrentNodeId == state.TargetNodeId;
        return !adopted && journey.LastFixedAct == state.ActIndex && journey.DeclinedFixedActs.Contains(declined)
            && journey.CurrentNodeId == state.RoomSourceNodeId;
    }

    public static string DescriptionKey(BenthamUtilityState state) => state.Stage switch
    {
        BenthamUtilityStage.Invitation => "INVITATION",
        BenthamUtilityStage.ResultUtility => "RESULT_UTILITY",
        BenthamUtilityStage.ResultBoundary => "RESULT_BOUNDARY",
        BenthamUtilityStage.ResultKept => "RESULT_KEPT",
        _ => UpperSnake(state.Stage.ToString()),
    };

    public static string StageKey(BenthamUtilityStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(BenthamUtilityAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
