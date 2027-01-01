using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum MontesquieuBalanceStage { Invitation, ResultSeparation, ResultBalance, ResultPrivilege }
internal enum MontesquieuBalanceAction { None, SeparatePowers, BalanceFactions, PreservePrivilege, Leave }
internal enum MontesquieuBalanceStandard { None, Separation, Balance, Privilege }

/// <summary>
/// Montesquieu's event on the Checks and Justice (分职) line.
/// - Act 1 question (ActIndex == 1, EdgeId == WESTERN_EDGE_171): 3 pages (A -> B Interlock / C Decline).
/// - Act 2 fixed (ActIndex == 2, EdgeId == WESTERN_EDGE_114): 4 pages (A -> B Division / C Interlock / D Leave).
/// </summary>
internal sealed class MontesquieuBalanceState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "PLATO__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string AdoptedNodeId = "MONTESQUIEU__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_051";
    public const string EarlyQuestionEdgeId = "WESTERN_EDGE_171";
    public const string ActTwoFixedEdgeId = "WESTERN_EDGE_114";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    /// <summary>The act this instance occupies: 1 for the Act 1 question, 2 for the Act 2 fixed event.</summary>
    public int ActIndex { get; set; } = 1;
    /// <summary>The edge this instance commits, chosen by the act it serves.</summary>
    public string EdgeId { get; set; } = CompletionEdgeId;
    public MontesquieuBalanceStage Stage { get; set; }
    public MontesquieuBalanceAction PendingAction { get; set; }
    public List<MontesquieuBalanceAction> ConfirmedActions { get; set; } = [];
    public MontesquieuBalanceStandard Standard { get; set; }
    public bool Inspecting { get; set; }
    public VoltaireToleranceState? Voltaire { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    public bool IsEarlyQuestion => ActIndex == 1 && EdgeId == EarlyQuestionEdgeId;

    public static MontesquieuBalanceState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static MontesquieuBalanceState CreateActOneQuestion(string instanceId) =>
        CreateAt(instanceId, 1, EarlyQuestionEdgeId);

    public static MontesquieuBalanceState CreateActTwoFixed(string instanceId) =>
        CreateAt(instanceId, 2, ActTwoFixedEdgeId);

    public static MontesquieuBalanceState CreateAt(string instanceId, int actIndex, string edgeId) => new()
    {
        InstanceId = instanceId,
        ActIndex = actIndex,
        EdgeId = edgeId,
        Voltaire = VoltaireToleranceState.Create($"{instanceId}:VOLTAIRE"),
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        ConfirmedActions ??= [];
        Voltaire?.NormalizeAfterLoad();
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || string.IsNullOrWhiteSpace(EdgeId)
            || Inspecting && (Voltaire is null || Voltaire.Closed)
            || Voltaire is not null && !Voltaire.IsUsable()
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != MontesquieuBalanceAction.None
            || PendingAction != MontesquieuBalanceAction.None
                && !MontesquieuBalanceFlow.Options(this).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (MontesquieuBalanceAction action in ConfirmedActions)
        {
            if (replay.Closed || !MontesquieuBalanceFlow.Options(replay).Contains(action)) return false;
            MontesquieuBalanceFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class MontesquieuBalanceFlow
{
    public static IReadOnlyList<MontesquieuBalanceAction> Options(MontesquieuBalanceStage stage) =>
        Options(stage, isEarlyQuestion: false);

    public static IReadOnlyList<MontesquieuBalanceAction> Options(MontesquieuBalanceState state) =>
        Options(state.Stage, state.IsEarlyQuestion);

    public static IReadOnlyList<MontesquieuBalanceAction> Options(
        MontesquieuBalanceStage stage,
        bool isEarlyQuestion) => stage switch
    {
        MontesquieuBalanceStage.Invitation when isEarlyQuestion =>
            [MontesquieuBalanceAction.BalanceFactions, MontesquieuBalanceAction.PreservePrivilege],
        MontesquieuBalanceStage.Invitation =>
            [MontesquieuBalanceAction.SeparatePowers, MontesquieuBalanceAction.BalanceFactions,
                MontesquieuBalanceAction.PreservePrivilege],
        MontesquieuBalanceStage.ResultSeparation or MontesquieuBalanceStage.ResultBalance
            or MontesquieuBalanceStage.ResultPrivilege => [MontesquieuBalanceAction.Leave],
        _ => [],
    };

    public static bool TryPrepare(MontesquieuBalanceState state, MontesquieuBalanceAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != MontesquieuBalanceAction.None
            || !Options(state).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(MontesquieuBalanceState state, MontesquieuBalanceAction action)
    {
        switch (action)
        {
            case MontesquieuBalanceAction.SeparatePowers:
                state.Standard = MontesquieuBalanceStandard.Separation;
                state.EdgeCommitted = true;
                state.Stage = MontesquieuBalanceStage.ResultSeparation;
                break;
            case MontesquieuBalanceAction.BalanceFactions:
                state.Standard = MontesquieuBalanceStandard.Balance;
                state.EdgeCommitted = true;
                state.Stage = MontesquieuBalanceStage.ResultBalance;
                break;
            case MontesquieuBalanceAction.PreservePrivilege:
                state.Standard = MontesquieuBalanceStandard.Privilege;
                state.FixedDeclined = true;
                state.Stage = MontesquieuBalanceStage.ResultPrivilege;
                break;
            case MontesquieuBalanceAction.Leave:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = MontesquieuBalanceAction.None;
    }

    public static bool TryCommitPending(MontesquieuBalanceState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == MontesquieuBalanceAction.None) return false;
        MontesquieuBalanceAction action = state.PendingAction;
        bool adopts = action is MontesquieuBalanceAction.SeparatePowers or MontesquieuBalanceAction.BalanceFactions;
        bool declines = action == MontesquieuBalanceAction.PreservePrivilege;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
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

    public static bool IsRouteConsistent(MontesquieuBalanceState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (state.IsEarlyQuestion)
        {
            if (!state.EdgeCommitted && !state.FixedDeclined)
                return journey.LastFixedAct == 1 && !adopted && !journey.ResolvedQuestionActs.Contains(1)
                    && journey.CurrentNodeId == MontesquieuBalanceState.SourceNodeId;
            if (state.EdgeCommitted)
                return !state.FixedDeclined && adopted && journey.ResolvedQuestionActs.Contains(1)
                    && journey.CurrentNodeId == MontesquieuBalanceState.AdoptedNodeId;
            return !adopted && journey.ResolvedQuestionActs.Contains(1)
                && journey.CurrentNodeId == MontesquieuBalanceState.SourceNodeId;
        }

        int declined = state.ActIndex;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == state.ActIndex && !adopted && !journey.DeclinedFixedActs.Contains(declined)
                && journey.CurrentNodeId == MontesquieuBalanceState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                && journey.CurrentNodeId == MontesquieuBalanceState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == state.ActIndex && journey.DeclinedFixedActs.Contains(declined)
            && journey.CurrentNodeId == MontesquieuBalanceState.SourceNodeId;
    }

    public static string DescriptionKey(MontesquieuBalanceState state)
    {
        if (state.Closed)
        {
            if (state.IsEarlyQuestion)
                return state.Standard == MontesquieuBalanceStandard.Balance ? "ACT1_B_RESULT" : "ACT1_C_RESULT";
            return state.Standard switch
            {
                MontesquieuBalanceStandard.Separation => "ACT2_B_RESULT",
                MontesquieuBalanceStandard.Balance => "ACT2_C_RESULT",
                _ => "ACT2_D_RESULT",
            };
        }

        if (state.IsEarlyQuestion)
        {
            return state.Stage switch
            {
                MontesquieuBalanceStage.Invitation => "ACT1_INVITATION",
                MontesquieuBalanceStage.ResultBalance => "ACT1_RESULT_BALANCE",
                MontesquieuBalanceStage.ResultPrivilege => "ACT1_RESULT_PRIVILEGE",
                _ => "ACT1_INVITATION",
            };
        }

        return state.Stage switch
        {
            MontesquieuBalanceStage.Invitation => "INVITATION",
            MontesquieuBalanceStage.ResultSeparation => "RESULT_SEPARATION",
            MontesquieuBalanceStage.ResultBalance => "RESULT_BALANCE",
            MontesquieuBalanceStage.ResultPrivilege => "RESULT_PRIVILEGE",
            _ => "INVITATION",
        };
    }

    public static string StageKey(MontesquieuBalanceState state) =>
        state.IsEarlyQuestion ? $"ACT1_{UpperSnake(state.Stage.ToString())}" : UpperSnake(state.Stage.ToString());

    public static string StageKey(MontesquieuBalanceStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(MontesquieuBalanceAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
