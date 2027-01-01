using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum RussellAnalysisStage
{
    Invitation, ResultDescription, ResultAtomism, ResultKept,
    // Redesigned ENC-233 stages
    Act2Invitation,
    Act2Description,
    Act2Atomism,
    Act2Declined,
    Act3Invitation,
    Act3Description,
    Act3Atomism,
    Act3Declined,
}

internal enum RussellAnalysisAction
{
    None, DefiniteDescription, LogicalAtomism, KeepFrege, Leave,
    // Redesigned ENC-233 actions
    Act2Describe,
    Act2AtomismChoice,
    Act2Decline,
    ConfirmAct2Description,
    LeaveAct2B,
    ConfirmAct2Atomism,
    LeaveAct2C,
    LeaveAct2D,
    Act3Describe,
    Act3AtomismChoice,
    Act3Decline,
    ConfirmAct3Description,
    LeaveAct3B,
    ConfirmAct3Atomism,
    LeaveAct3D,
}

internal enum RussellAnalysisStandard { None, Description, Atomism, Fregean }

internal sealed class RussellAnalysisState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "GOTTLOB_FREGE__LANGUAGE_AND_MEANING__CORE";
    public const string AdoptedNodeId = "BERTRAND_RUSSELL__LANGUAGE_AND_MEANING__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_078";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool IsRedesigned { get; set; }
    public bool RoutePlaced { get; set; }
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public RussellAnalysisStage Stage { get; set; }
    public RussellAnalysisAction PendingAction { get; set; }
    public List<RussellAnalysisAction> ConfirmedActions { get; set; } = [];
    public RussellAnalysisStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    [JsonIgnore]
    public bool Adopted => IsRedesigned && GrantedBadgeVariant is not null;

    [JsonIgnore]
    public RussellDefiniteBadgeVariant? GrantedBadgeVariant
    {
        get
        {
            if (!IsRedesigned || ConfirmedActions is null) return null;
            if (ConfirmedActions.Contains(RussellAnalysisAction.ConfirmAct2Description)
                || ConfirmedActions.Contains(RussellAnalysisAction.ConfirmAct3Description))
                return RussellDefiniteBadgeVariant.DefiniteDescription;
            if (ConfirmedActions.Contains(RussellAnalysisAction.ConfirmAct2Atomism)
                || ConfirmedActions.Contains(RussellAnalysisAction.ConfirmAct3Atomism))
                return RussellDefiniteBadgeVariant.LogicalAtomism;
            return null;
        }
    }

    public static RussellAnalysisState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static RussellAnalysisState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static RussellAnalysisState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        Stage = actIndex == 2 ? RussellAnalysisStage.Act2Invitation : RussellAnalysisStage.Act3Invitation,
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
            || Closed && PendingAction != RussellAnalysisAction.None
            || PendingAction != RussellAnalysisAction.None
                && !RussellAnalysisFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = IsRedesigned
            ? CreateRedesignedAt(InstanceId, ActIndex)
            : CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (RussellAnalysisAction action in ConfirmedActions)
        {
            if (replay.Closed || !RussellAnalysisFlow.Options(replay.Stage).Contains(action)) return false;
            RussellAnalysisFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class RussellAnalysisFlow
{
    public static IReadOnlyList<RussellAnalysisAction> Options(RussellAnalysisStage stage) => stage switch
    {
        // Legacy
        RussellAnalysisStage.Invitation =>
            [RussellAnalysisAction.DefiniteDescription, RussellAnalysisAction.LogicalAtomism,
                RussellAnalysisAction.KeepFrege],
        RussellAnalysisStage.ResultDescription or RussellAnalysisStage.ResultAtomism
            or RussellAnalysisStage.ResultKept =>
            [RussellAnalysisAction.Leave],
        // Redesigned Act 2
        RussellAnalysisStage.Act2Invitation =>
            [RussellAnalysisAction.Act2Describe, RussellAnalysisAction.Act2AtomismChoice,
                RussellAnalysisAction.Act2Decline],
        RussellAnalysisStage.Act2Description =>
            [RussellAnalysisAction.ConfirmAct2Description, RussellAnalysisAction.LeaveAct2B],
        RussellAnalysisStage.Act2Atomism =>
            [RussellAnalysisAction.ConfirmAct2Atomism, RussellAnalysisAction.LeaveAct2C],
        RussellAnalysisStage.Act2Declined =>
            [RussellAnalysisAction.LeaveAct2D],
        // Redesigned Act 3
        RussellAnalysisStage.Act3Invitation =>
            [RussellAnalysisAction.Act3Describe, RussellAnalysisAction.Act3AtomismChoice,
                RussellAnalysisAction.Act3Decline],
        RussellAnalysisStage.Act3Description =>
            [RussellAnalysisAction.ConfirmAct3Description, RussellAnalysisAction.LeaveAct3B],
        RussellAnalysisStage.Act3Atomism =>
            [RussellAnalysisAction.ConfirmAct3Atomism],
        RussellAnalysisStage.Act3Declined =>
            [RussellAnalysisAction.LeaveAct3D],
        _ => [],
    };

    public static bool TryPrepare(RussellAnalysisState state, RussellAnalysisAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != RussellAnalysisAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(RussellAnalysisState state, RussellAnalysisAction action)
    {
        switch (action)
        {
            case RussellAnalysisAction.DefiniteDescription:
                state.Standard = RussellAnalysisStandard.Description;
                state.EdgeCommitted = true;
                state.Stage = RussellAnalysisStage.ResultDescription;
                break;
            case RussellAnalysisAction.LogicalAtomism:
                state.Standard = RussellAnalysisStandard.Atomism;
                state.EdgeCommitted = true;
                state.Stage = RussellAnalysisStage.ResultAtomism;
                break;
            case RussellAnalysisAction.KeepFrege:
                state.Standard = RussellAnalysisStandard.Fregean;
                state.FixedDeclined = true;
                state.Stage = RussellAnalysisStage.ResultKept;
                break;
            case RussellAnalysisAction.Leave:
                state.Closed = true;
                break;
            // Redesigned Act 2
            case RussellAnalysisAction.Act2Describe:
                state.Stage = RussellAnalysisStage.Act2Description;
                break;
            case RussellAnalysisAction.Act2AtomismChoice:
                state.Stage = RussellAnalysisStage.Act2Atomism;
                break;
            case RussellAnalysisAction.Act2Decline:
                state.Stage = RussellAnalysisStage.Act2Declined;
                break;
            case RussellAnalysisAction.ConfirmAct2Description:
                state.Standard = RussellAnalysisStandard.Description;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case RussellAnalysisAction.ConfirmAct2Atomism:
                state.Standard = RussellAnalysisStandard.Atomism;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case RussellAnalysisAction.LeaveAct2B:
            case RussellAnalysisAction.LeaveAct2C:
            case RussellAnalysisAction.LeaveAct2D:
                state.Standard = RussellAnalysisStandard.Fregean;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            // Redesigned Act 3
            case RussellAnalysisAction.Act3Describe:
                state.Stage = RussellAnalysisStage.Act3Description;
                break;
            case RussellAnalysisAction.Act3AtomismChoice:
                state.Stage = RussellAnalysisStage.Act3Atomism;
                break;
            case RussellAnalysisAction.Act3Decline:
                state.Stage = RussellAnalysisStage.Act3Declined;
                break;
            case RussellAnalysisAction.ConfirmAct3Description:
                state.Standard = RussellAnalysisStandard.Description;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case RussellAnalysisAction.ConfirmAct3Atomism:
                state.Standard = RussellAnalysisStandard.Atomism;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case RussellAnalysisAction.LeaveAct3B:
            case RussellAnalysisAction.LeaveAct3D:
                state.Standard = RussellAnalysisStandard.Fregean;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = RussellAnalysisAction.None;
    }

    public static bool TryCommitPending(RussellAnalysisState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == RussellAnalysisAction.None) return false;
        RussellAnalysisAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            if (!journey.SeenThinkerIds.Contains("BERTRAND_RUSSELL"))
                journey.SeenThinkerIds.Add("BERTRAND_RUSSELL");
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is RussellAnalysisAction.DefiniteDescription or RussellAnalysisAction.LogicalAtomism;
        bool declines = action == RussellAnalysisAction.KeepFrege;
        int declineAct = state.RoutePlaced && state.ActIndex is 2 or 3 ? state.ActIndex : 3;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(declineAct)
            && !graph.TryDecline(journey, "Fixed", declineAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(RussellAnalysisState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int expectedAct = state.RoutePlaced && state.ActIndex is 2 or 3 ? state.ActIndex : 3;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == (state.RoutePlaced ? state.ActIndex : 2) && !adopted && !journey.DeclinedFixedActs.Contains(expectedAct)
                && (journey.CurrentNodeId == RussellAnalysisState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == expectedAct
                && journey.CurrentNodeId == RussellAnalysisState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == expectedAct && journey.DeclinedFixedActs.Contains(expectedAct)
            && (journey.CurrentNodeId == RussellAnalysisState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(RussellAnalysisState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(RussellAnalysisStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(RussellAnalysisAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
