using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum SmithSympathyStage { Invitation, ResultSympathy, ResultExchange, ResultArrangement }
internal enum SmithSympathyAction { None, SympathyOrder, ExchangeOrder, PreserveArrangement, Leave }
internal enum SmithSympathyStandard { None, Sympathy, Exchange, Arrangement }

/// <summary>
/// Adam Smith's event on the Sympathy and Public Action (互换) line.
/// - Act 1 question (ActIndex == 1, EdgeId == WESTERN_EDGE_174): 3 pages (A -> B Sympathy / C Decline).
/// - Act 2 fixed (ActIndex == 2, EdgeId == WESTERN_EDGE_116): 4 pages (A -> B Sympathy / C Exchange / D Leave).
/// </summary>
internal sealed class SmithSympathyState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "PLATO__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string AdoptedNodeId = "ADAM_SMITH__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_054";
    public const string EarlyQuestionEdgeId = "WESTERN_EDGE_174";
    public const string ActTwoFixedEdgeId = "WESTERN_EDGE_116";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public SmithSympathyStage Stage { get; set; }
    public SmithSympathyAction PendingAction { get; set; }
    public List<SmithSympathyAction> ConfirmedActions { get; set; } = [];
    public SmithSympathyStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public string TargetNodeId { get; set; } = AdoptedNodeId;
    public string RoomSourceNodeId { get; set; } = SourceNodeId;

    public bool IsEarlyQuestion => ActIndex == 1 && EdgeId == EarlyQuestionEdgeId;

    public static SmithSympathyState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static SmithSympathyState CreateActOneQuestion(string instanceId) =>
        CreateAt(instanceId, 1, EarlyQuestionEdgeId, AdoptedNodeId, SourceNodeId);

    public static SmithSympathyState CreateActTwoFixed(string instanceId) =>
        CreateAt(instanceId, 2, ActTwoFixedEdgeId, AdoptedNodeId, SourceNodeId);

    public static SmithSympathyState CreateAt(string instanceId, int actIndex, string edgeId,
        string? targetNodeId = null, string? roomSourceNodeId = null) => new()
    {
        InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId,
        TargetNodeId = targetNodeId ?? AdoptedNodeId,
        RoomSourceNodeId = roomSourceNodeId ?? SourceNodeId,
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
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != SmithSympathyAction.None
            || PendingAction != SmithSympathyAction.None
                && !SmithSympathyFlow.Options(this).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId, TargetNodeId, RoomSourceNodeId);
        foreach (SmithSympathyAction action in ConfirmedActions)
        {
            if (replay.Closed || !SmithSympathyFlow.Options(replay).Contains(action)) return false;
            SmithSympathyFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class SmithSympathyFlow
{
    public static IReadOnlyList<SmithSympathyAction> Options(SmithSympathyStage stage) =>
        Options(stage, isEarlyQuestion: false);

    public static IReadOnlyList<SmithSympathyAction> Options(SmithSympathyState state) =>
        Options(state.Stage, state.IsEarlyQuestion);

    public static IReadOnlyList<SmithSympathyAction> Options(
        SmithSympathyStage stage,
        bool isEarlyQuestion) => stage switch
    {
        SmithSympathyStage.Invitation when isEarlyQuestion =>
            [SmithSympathyAction.SympathyOrder, SmithSympathyAction.PreserveArrangement],
        SmithSympathyStage.Invitation =>
            [SmithSympathyAction.SympathyOrder, SmithSympathyAction.ExchangeOrder,
                SmithSympathyAction.PreserveArrangement],
        SmithSympathyStage.ResultSympathy or SmithSympathyStage.ResultExchange
            or SmithSympathyStage.ResultArrangement => [SmithSympathyAction.Leave],
        _ => [],
    };

    public static bool TryPrepare(SmithSympathyState state, SmithSympathyAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != SmithSympathyAction.None
            || !Options(state).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(SmithSympathyState state, SmithSympathyAction action)
    {
        switch (action)
        {
            case SmithSympathyAction.SympathyOrder:
                state.Standard = SmithSympathyStandard.Sympathy;
                state.EdgeCommitted = true;
                state.Stage = SmithSympathyStage.ResultSympathy;
                break;
            case SmithSympathyAction.ExchangeOrder:
                state.Standard = SmithSympathyStandard.Exchange;
                state.EdgeCommitted = true;
                state.Stage = SmithSympathyStage.ResultExchange;
                break;
            case SmithSympathyAction.PreserveArrangement:
                state.Standard = SmithSympathyStandard.Arrangement;
                state.FixedDeclined = true;
                state.Stage = SmithSympathyStage.ResultArrangement;
                break;
            case SmithSympathyAction.Leave:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = SmithSympathyAction.None;
    }

    public static bool TryCommitPending(SmithSympathyState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == SmithSympathyAction.None) return false;
        SmithSympathyAction action = state.PendingAction;
        bool adopts = action is SmithSympathyAction.SympathyOrder or SmithSympathyAction.ExchangeOrder;
        bool declines = action == SmithSympathyAction.PreserveArrangement;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (adopts && state.IsEarlyQuestion && journey.TurnedAct == 0)
            journey.TurnedAct = 1;
        if (declines)
        {
            if (state.IsEarlyQuestion)
            {
                if (!journey.ResolvedQuestionActs.Contains(1))
                    graph.TryReserveQuestion(journey, 1);
            }
            else if (!journey.DeclinedFixedActs.Contains(state.ActIndex)
                && !graph.TryDecline(journey, "Fixed", state.ActIndex))
            {
                return false;
            }
        }
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(SmithSympathyState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (state.IsEarlyQuestion)
        {
            if (!state.EdgeCommitted && !state.FixedDeclined)
                return journey.LastFixedAct == 1 && !adopted && !journey.ResolvedQuestionActs.Contains(1)
                    && journey.CurrentNodeId == state.RoomSourceNodeId;
            if (state.EdgeCommitted)
                return !state.FixedDeclined && adopted && journey.ResolvedQuestionActs.Contains(1)
                    && journey.CurrentNodeId == state.TargetNodeId;
            return !adopted && journey.ResolvedQuestionActs.Contains(1)
                && journey.CurrentNodeId == state.RoomSourceNodeId;
        }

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

    public static string DescriptionKey(SmithSympathyState state)
    {
        if (state.Closed)
        {
            if (state.IsEarlyQuestion)
                return state.Standard == SmithSympathyStandard.Sympathy ? "ACT1_B_RESULT" : "ACT1_C_RESULT";
            return state.Standard switch
            {
                SmithSympathyStandard.Sympathy => "ACT2_B_RESULT",
                SmithSympathyStandard.Exchange => "ACT2_C_RESULT",
                _ => "ACT2_D_RESULT",
            };
        }

        if (state.IsEarlyQuestion)
        {
            return state.Stage switch
            {
                SmithSympathyStage.Invitation => "ACT1_INVITATION",
                SmithSympathyStage.ResultSympathy => "ACT1_RESULT_SYMPATHY",
                SmithSympathyStage.ResultArrangement => "ACT1_RESULT_ARRANGEMENT",
                _ => "ACT1_INVITATION",
            };
        }

        return state.Stage switch
        {
            SmithSympathyStage.Invitation => "INVITATION",
            SmithSympathyStage.ResultSympathy => "RESULT_SYMPATHY",
            SmithSympathyStage.ResultExchange => "RESULT_EXCHANGE",
            SmithSympathyStage.ResultArrangement => "RESULT_ARRANGEMENT",
            _ => "INVITATION",
        };
    }

    public static string StageKey(SmithSympathyState state) =>
        state.IsEarlyQuestion ? $"ACT1_{UpperSnake(state.Stage.ToString())}" : UpperSnake(state.Stage.ToString());

    public static string StageKey(SmithSympathyStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(SmithSympathyAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
