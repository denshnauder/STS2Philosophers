using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum ArendtBeginningStage
{
    Invitation, Deliberation, ResultAlone, ResultInvited, ResultSigned,
    // ENC-226 redesigned Act 3 fixed pages (Version == 2).
    StepsRoundSeat,
    JointWatchPact,
    AssignByOrder,
    DispersedSeat,
}
internal enum ArendtBeginningAction
{
    None, ObserveWaypoint, FinishAlone, InviteProposal, SignOrder, Leave,
    // ENC-226 redesigned Act 3 fixed actions (Version == 2).
    StampCoRepairPact,
    SignQuartermasterOrders,
    DeferToCouncil,
    LaunchPublicInitiative,
    BidFarewellFromPact,
    MaintainStandingOrder,
    BidFarewellFromDispersed,
}
internal enum ArendtJudgment { None, Alone, Invited, Signed }
internal enum ArendtOpeningSource { MillSmith, Foucault }

internal sealed class ArendtBeginningState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string AdoptedNodeId = "HANNAH_ARENDT__FREEDOM_AND_INSTITUTIONS__CORE";

    public const string MillRequiredEdgeId = "WESTERN_EDGE_175";
    public const string MillCompletionEdgeId = "WESTERN_EDGE_176";
    public const string EarlyMillRequiredEdgeId = "WESTERN_EDGE_055";
    public const string EarlyMillCompletionEdgeId = "WESTERN_EDGE_056";
    public const string FoucaultRequiredEdgeId = "WESTERN_EDGE_181";
    public const string FoucaultCompletionEdgeId = "WESTERN_EDGE_182";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 3;
    public ArendtBeginningStage Stage { get; set; }
    public ArendtBeginningAction PendingAction { get; set; }
    public List<ArendtBeginningAction> ConfirmedActions { get; set; } = [];
    public ArendtJudgment Judgment { get; set; }
    public ArendtOpeningSource OpeningSource { get; set; } = ArendtOpeningSource.MillSmith;
    public string RequiredEdgeId { get; set; } = MillRequiredEdgeId;
    public bool EdgeCommitted { get; set; }
    public bool Closed { get; set; }

    public bool Answered => ArendtBeginningFlow.AnsweredOf(InstanceId);

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsBlankSeat => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(ArendtBeginningAction.LaunchPublicInitiative);

    public static ArendtBeginningState Create(string instanceId, string requiredEdgeId) => new()
    {
        InstanceId = instanceId,
        RequiredEdgeId = requiredEdgeId is MillRequiredEdgeId or FoucaultRequiredEdgeId or EarlyMillRequiredEdgeId
            ? requiredEdgeId : MillRequiredEdgeId,
    };

    public static ArendtBeginningState CreateRedesigned(string instanceId, ArendtOpeningSource openingSource) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        Stage = ArendtBeginningStage.StepsRoundSeat,
        PendingAction = ArendtBeginningAction.None,
        ConfirmedActions = [],
        Judgment = ArendtJudgment.None,
        OpeningSource = openingSource,
        RequiredEdgeId = openingSource == ArendtOpeningSource.Foucault ? FoucaultRequiredEdgeId : MillRequiredEdgeId,
        EdgeCommitted = false,
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        if (RequiredEdgeId is not (MillRequiredEdgeId or FoucaultRequiredEdgeId or EarlyMillRequiredEdgeId)) RequiredEdgeId = MillRequiredEdgeId;
        if (ActIndex is < 1 or > 3) ActIndex = 3;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version == RedesignedVersion) return IsUsableRedesigned();
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || ActIndex is < 1 or > 3
            || RequiredEdgeId is not (MillRequiredEdgeId or FoucaultRequiredEdgeId or EarlyMillRequiredEdgeId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Judgment)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != ArendtBeginningAction.None
            || PendingAction != ArendtBeginningAction.None
                && !ArendtBeginningFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = Create(InstanceId, RequiredEdgeId);
        replay.ActIndex = ActIndex;
        foreach (ArendtBeginningAction action in ConfirmedActions)
        {
            if (replay.Closed || !ArendtBeginningFlow.Options(replay.Stage).Contains(action)) return false;
            ArendtBeginningFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Judgment == replay.Judgment && EdgeCommitted == replay.EdgeCommitted
            && Closed == replay.Closed;
    }

    private bool IsUsableRedesigned()
    {
        if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex != 3
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(OpeningSource)
            || ConfirmedActions is null || ConfirmedActions.Count > 2
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != ArendtBeginningAction.None
            || PendingAction != ArendtBeginningAction.None
                && !ArendtBeginningFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateRedesigned(InstanceId, OpeningSource);
        foreach (ArendtBeginningAction action in ConfirmedActions)
        {
            if (replay.Closed || !ArendtBeginningFlow.Options(replay.Stage).Contains(action)) return false;
            ArendtBeginningFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted && Closed == replay.Closed;
    }
}

internal static class ArendtBeginningFlow
{
    public static string SourceNodeIdOf(string requiredEdgeId) => requiredEdgeId == ArendtBeginningState.EarlyMillRequiredEdgeId
        ? "JOHN_STUART_MILL__FREEDOM_AND_INSTITUTIONS__CORE"
        : requiredEdgeId == ArendtBeginningState.FoucaultRequiredEdgeId
        ? "MICHEL_FOUCAULT__HISTORY_AND_POWER__CORE"
        : "JOHN_STUART_MILL__FREEDOM_AND_INSTITUTIONS__CORE";

    public static string CompletionEdgeIdOf(string requiredEdgeId) => requiredEdgeId == ArendtBeginningState.EarlyMillRequiredEdgeId
        ? ArendtBeginningState.EarlyMillCompletionEdgeId
        : requiredEdgeId == ArendtBeginningState.FoucaultRequiredEdgeId
            ? ArendtBeginningState.FoucaultCompletionEdgeId : ArendtBeginningState.MillCompletionEdgeId;

    public static bool AnsweredOf(string instanceId)
    {
        ulong hash = 1469598103934665603UL;
        foreach (char c in instanceId ?? string.Empty)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }
        return (hash & 1UL) == 0UL;
    }

    public static IReadOnlyList<ArendtBeginningAction> Options(ArendtBeginningStage stage) => stage switch
    {
        ArendtBeginningStage.Invitation => [ArendtBeginningAction.ObserveWaypoint],
        ArendtBeginningStage.Deliberation =>
            [ArendtBeginningAction.FinishAlone, ArendtBeginningAction.InviteProposal, ArendtBeginningAction.SignOrder],
        ArendtBeginningStage.ResultAlone or ArendtBeginningStage.ResultInvited or ArendtBeginningStage.ResultSigned =>
            [ArendtBeginningAction.Leave],
        // ENC-226 redesigned Act 3 fixed options.
        ArendtBeginningStage.StepsRoundSeat =>
            [ArendtBeginningAction.StampCoRepairPact, ArendtBeginningAction.SignQuartermasterOrders, ArendtBeginningAction.DeferToCouncil],
        ArendtBeginningStage.JointWatchPact =>
            [ArendtBeginningAction.LaunchPublicInitiative, ArendtBeginningAction.BidFarewellFromPact],
        ArendtBeginningStage.AssignByOrder => [ArendtBeginningAction.MaintainStandingOrder],
        ArendtBeginningStage.DispersedSeat => [ArendtBeginningAction.BidFarewellFromDispersed],
        _ => [],
    };

    public static bool TryPrepare(ArendtBeginningState state, ArendtBeginningAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != ArendtBeginningAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(ArendtBeginningState state, ArendtBeginningAction action)
    {
        switch (action)
        {
            case ArendtBeginningAction.ObserveWaypoint: state.Stage = ArendtBeginningStage.Deliberation; break;
            case ArendtBeginningAction.FinishAlone:
                state.Judgment = ArendtJudgment.Alone; state.EdgeCommitted = true;
                state.Stage = ArendtBeginningStage.ResultAlone; break;
            case ArendtBeginningAction.InviteProposal:
                state.Judgment = ArendtJudgment.Invited; state.EdgeCommitted = true;
                state.Stage = ArendtBeginningStage.ResultInvited; break;
            case ArendtBeginningAction.SignOrder:
                state.Judgment = ArendtJudgment.Signed; state.EdgeCommitted = true;
                state.Stage = ArendtBeginningStage.ResultSigned; break;
            case ArendtBeginningAction.Leave: state.Closed = true; break;
            // ENC-226 redesigned transitions.
            case ArendtBeginningAction.StampCoRepairPact: state.Stage = ArendtBeginningStage.JointWatchPact; break;
            case ArendtBeginningAction.SignQuartermasterOrders: state.Stage = ArendtBeginningStage.AssignByOrder; break;
            case ArendtBeginningAction.DeferToCouncil: state.Stage = ArendtBeginningStage.DispersedSeat; break;
            case ArendtBeginningAction.LaunchPublicInitiative:
                state.EdgeCommitted = true; state.Closed = true; break;
            case ArendtBeginningAction.BidFarewellFromPact:
            case ArendtBeginningAction.MaintainStandingOrder:
            case ArendtBeginningAction.BidFarewellFromDispersed:
                state.Closed = true; break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = ArendtBeginningAction.None;
    }

    public static bool TryCommitPending(ArendtBeginningState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == ArendtBeginningAction.None) return false;
        ArendtBeginningAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action == ArendtBeginningAction.LaunchPublicInitiative)
            {
                string comp = CompletionEdgeIdOf(state.RequiredEdgeId);
                if (!journey.CompletedEdgeIds.Contains(comp))
                    graph.TryApply(journey, comp);
                if (journey.LastFixedAct < 3) journey.LastFixedAct = 3;
            }
            else if (action is ArendtBeginningAction.BidFarewellFromPact or ArendtBeginningAction.MaintainStandingOrder or ArendtBeginningAction.BidFarewellFromDispersed)
            {
                if (journey.LastFixedAct < 3) journey.LastFixedAct = 3;
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        string completion = CompletionEdgeIdOf(state.RequiredEdgeId);
        bool adopts = action is ArendtBeginningAction.FinishAlone or ArendtBeginningAction.InviteProposal
            or ArendtBeginningAction.SignOrder;
        if (adopts && !journey.CompletedEdgeIds.Contains(completion) && !graph.TryApply(journey, completion))
            return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(ArendtBeginningState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (!journey.CompletedEdgeIds.Contains(state.RequiredEdgeId)) return false;
        string completion = CompletionEdgeIdOf(state.RequiredEdgeId);
        string source = SourceNodeIdOf(state.RequiredEdgeId);
        if (journey.CurrentNodeId == ArendtBeginningState.AdoptedNodeId
            && journey.CompletedEdgeIds.Contains(completion))
            return journey.LastFixedAct == 3;
        bool adopted = journey.CompletedEdgeIds.Contains(completion);
        if (!state.EdgeCommitted)
            return journey.LastFixedAct >= 2 && !adopted
                && journey.CurrentNodeId == source;
        return adopted && journey.LastFixedAct == 3
            && journey.CurrentNodeId == ArendtBeginningState.AdoptedNodeId;
    }

    public static string DescriptionKey(ArendtBeginningState state) => state.Stage switch
    {
        ArendtBeginningStage.Invitation => "INVITATION",
        ArendtBeginningStage.Deliberation => "DELIBERATION",
        ArendtBeginningStage.ResultAlone => "RESULT_ALONE",
        ArendtBeginningStage.ResultInvited => state.Answered ? "RESULT_INVITED_RESPONDED" : "RESULT_INVITED_SILENT",
        ArendtBeginningStage.ResultSigned => "RESULT_SIGNED",
        ArendtBeginningStage.StepsRoundSeat => state.OpeningSource == ArendtOpeningSource.Foucault
            ? "STEPS_ROUND_SEAT_FOUCAULT" : "STEPS_ROUND_SEAT_MILL",
        _ => StageKey(state.Stage),
    };

    public static string StageKey(ArendtBeginningStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(ArendtBeginningAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
