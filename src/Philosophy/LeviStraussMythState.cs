using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum LeviStraussMythStage
{
    Invitation, ResultStructure, ResultHistory, ResultKept,
    // Redesigned ENC-233 Act 2 fixed
    Act2Invitation,
    Act2StructureResult,
    Act2HistoryResult,
    Act2KeepResult,
    // Redesigned ENC-233 Act 3 fixed
    Act3Invitation,
    Act3StructureResult,
    Act3HistoryResult,
    Act3KeepResult,
}

internal enum LeviStraussMythAction
{
    None, StructuralReading, HistoricalReading, KeepSaussure, Leave,
    // Act 2 fixed
    Act2Structure,
    Act2History,
    Act2Keep,
    ConfirmAct2Structure,
    LeaveAct2B,
    ConfirmAct2History,
    LeaveAct2C,
    LeaveAct2D,
    // Act 3 fixed
    Act3Structure,
    Act3History,
    Act3Keep,
    ConfirmAct3Structure,
    LeaveAct3B,
    ConfirmAct3History,
    LeaveAct3D,
}

internal enum LeviStraussMythStandard { None, Structure, History, Saussurean }

internal sealed class LeviStraussMythState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "FERDINAND_DE_SAUSSURE__LANGUAGE_AND_MEANING__CORE";
    public const string AdoptedNodeId = "CLAUDE_LEVI_STRAUSS__LANGUAGE_AND_MEANING__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_081";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool IsRedesigned { get; set; }
    public bool RoutePlaced { get; set; }
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public LeviStraussMythStage Stage { get; set; }
    public LeviStraussMythAction PendingAction { get; set; }
    public List<LeviStraussMythAction> ConfirmedActions { get; set; } = [];
    public LeviStraussMythStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool ColorlessRewardResolved { get; set; }
    public bool Closed { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    [JsonIgnore]
    public bool Adopted => IsRedesigned && ConfirmedActions is not null
        && (ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct2Structure)
            || ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct2History)
            || ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct3Structure)
            || ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct3History));

    [JsonIgnore]
    public bool GrantsWovenSpline => IsRedesigned && ConfirmedActions is not null
        && (ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct2Structure)
            || ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct3Structure));

    [JsonIgnore]
    public bool GrantsColorlessCard => IsRedesigned && ConfirmedActions is not null
        && (ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct2History)
            || ConfirmedActions.Contains(LeviStraussMythAction.ConfirmAct3History));

    public static LeviStraussMythState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static LeviStraussMythState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static LeviStraussMythState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        Stage = actIndex == 2 ? LeviStraussMythStage.Act2Invitation : LeviStraussMythStage.Act3Invitation,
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
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != LeviStraussMythAction.None
            || PendingAction != LeviStraussMythAction.None
                && !LeviStraussMythFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = IsRedesigned
            ? CreateRedesignedAt(InstanceId, ActIndex)
            : CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (LeviStraussMythAction action in ConfirmedActions)
        {
            if (replay.Closed || !LeviStraussMythFlow.Options(replay.Stage).Contains(action)) return false;
            LeviStraussMythFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class LeviStraussMythFlow
{
    public static IReadOnlyList<LeviStraussMythAction> Options(LeviStraussMythStage stage) => stage switch
    {
        // Legacy
        LeviStraussMythStage.Invitation =>
            [LeviStraussMythAction.StructuralReading, LeviStraussMythAction.HistoricalReading,
                LeviStraussMythAction.KeepSaussure],
        LeviStraussMythStage.ResultStructure or LeviStraussMythStage.ResultHistory
            or LeviStraussMythStage.ResultKept =>
            [LeviStraussMythAction.Leave],
        // Act 2 fixed
        LeviStraussMythStage.Act2Invitation =>
            [LeviStraussMythAction.Act2Structure, LeviStraussMythAction.Act2History,
                LeviStraussMythAction.Act2Keep],
        LeviStraussMythStage.Act2StructureResult =>
            [LeviStraussMythAction.ConfirmAct2Structure, LeviStraussMythAction.LeaveAct2B],
        LeviStraussMythStage.Act2HistoryResult =>
            [LeviStraussMythAction.ConfirmAct2History, LeviStraussMythAction.LeaveAct2C],
        LeviStraussMythStage.Act2KeepResult =>
            [LeviStraussMythAction.LeaveAct2D],
        // Act 3 fixed
        LeviStraussMythStage.Act3Invitation =>
            [LeviStraussMythAction.Act3Structure, LeviStraussMythAction.Act3History,
                LeviStraussMythAction.Act3Keep],
        LeviStraussMythStage.Act3StructureResult =>
            [LeviStraussMythAction.ConfirmAct3Structure, LeviStraussMythAction.LeaveAct3B],
        LeviStraussMythStage.Act3HistoryResult =>
            [LeviStraussMythAction.ConfirmAct3History],
        LeviStraussMythStage.Act3KeepResult =>
            [LeviStraussMythAction.LeaveAct3D],
        _ => [],
    };

    public static bool TryPrepare(LeviStraussMythState state, LeviStraussMythAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != LeviStraussMythAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(LeviStraussMythState state, LeviStraussMythAction action)
    {
        switch (action)
        {
            case LeviStraussMythAction.StructuralReading:
                state.Standard = LeviStraussMythStandard.Structure;
                state.EdgeCommitted = true;
                state.Stage = LeviStraussMythStage.ResultStructure;
                break;
            case LeviStraussMythAction.HistoricalReading:
                state.Standard = LeviStraussMythStandard.History;
                state.EdgeCommitted = true;
                state.Stage = LeviStraussMythStage.ResultHistory;
                break;
            case LeviStraussMythAction.KeepSaussure:
                state.Standard = LeviStraussMythStandard.Saussurean;
                state.FixedDeclined = true;
                state.Stage = LeviStraussMythStage.ResultKept;
                break;
            case LeviStraussMythAction.Leave:
                state.Closed = true;
                break;
            // Act 2 fixed
            case LeviStraussMythAction.Act2Structure:
                state.Stage = LeviStraussMythStage.Act2StructureResult;
                break;
            case LeviStraussMythAction.Act2History:
                state.Stage = LeviStraussMythStage.Act2HistoryResult;
                break;
            case LeviStraussMythAction.Act2Keep:
                state.Stage = LeviStraussMythStage.Act2KeepResult;
                break;
            case LeviStraussMythAction.ConfirmAct2Structure:
                state.Standard = LeviStraussMythStandard.Structure;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case LeviStraussMythAction.ConfirmAct2History:
                state.Standard = LeviStraussMythStandard.History;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case LeviStraussMythAction.LeaveAct2B:
            case LeviStraussMythAction.LeaveAct2C:
            case LeviStraussMythAction.LeaveAct2D:
                state.Standard = LeviStraussMythStandard.Saussurean;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            // Act 3 fixed
            case LeviStraussMythAction.Act3Structure:
                state.Stage = LeviStraussMythStage.Act3StructureResult;
                break;
            case LeviStraussMythAction.Act3History:
                state.Stage = LeviStraussMythStage.Act3HistoryResult;
                break;
            case LeviStraussMythAction.Act3Keep:
                state.Stage = LeviStraussMythStage.Act3KeepResult;
                break;
            case LeviStraussMythAction.ConfirmAct3Structure:
                state.Standard = LeviStraussMythStandard.Structure;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case LeviStraussMythAction.ConfirmAct3History:
                state.Standard = LeviStraussMythStandard.History;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case LeviStraussMythAction.LeaveAct3B:
            case LeviStraussMythAction.LeaveAct3D:
                state.Standard = LeviStraussMythStandard.Saussurean;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = LeviStraussMythAction.None;
    }

    public static bool TryCommitPending(LeviStraussMythState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == LeviStraussMythAction.None) return false;
        LeviStraussMythAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            if (!journey.SeenThinkerIds.Contains("CLAUDE_LEVI_STRAUSS"))
                journey.SeenThinkerIds.Add("CLAUDE_LEVI_STRAUSS");
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is LeviStraussMythAction.StructuralReading or LeviStraussMythAction.HistoricalReading;
        bool declines = action == LeviStraussMythAction.KeepSaussure;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(declineAct)
            && !graph.TryDecline(journey, "Fixed", declineAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(LeviStraussMythState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == (state.RoutePlaced ? state.ActIndex : 2) && !adopted && !journey.DeclinedFixedActs.Contains(declineAct)
                && (journey.CurrentNodeId == LeviStraussMythState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == LeviStraussMythState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == declineAct && journey.DeclinedFixedActs.Contains(declineAct)
            && (journey.CurrentNodeId == LeviStraussMythState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(LeviStraussMythState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(LeviStraussMythStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(LeviStraussMythAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
