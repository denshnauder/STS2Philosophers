namespace STS2Philosophers;

internal enum ParmenidesInquiryStage
{
    Invitation, Referent, WholeChallenge, CupChallenge, Boundary,
    ResultAdopted, ResultKept, ResultStopped, ResultDeclined,
    // ENC-235 redesigned Act 1 question pages (Version == 2).
    ForgeThreshold, BeingBoundary, FluxView, LeaveForge,
}

internal enum ParmenidesInquiryAction
{
    None, AcceptInvitation, DeclineInvitation, SpeakOfBeing, SpeakOfCup,
    DistinguishNegation, AdoptBoundary, KeepChange, StopInquiry, Leave,
    // ENC-235 redesigned Act 1 question actions (Version == 2).
    AcceptBeingBoundary, KeepFluxView, LeaveForge,
    TakeFixedCup, BidFarewellFromB, TransformFluxCard, BidFarewellFromD,
}

internal sealed class ParmenidesInquiryState
{
    public const int RedesignedVersion = 2;
    public const string RequiredNodeId = "HERACLITUS__BEING_AND_CHANGE__CORE";
    public const string AdoptedNodeId = "PARMENIDES__BEING_AND_CHANGE__CORE";
    public const string EdgeId = "WESTERN_EDGE_001";
    public int Version { get; set; } = 1;
    public string InstanceId { get; set; } = string.Empty;
    public ParmenidesInquiryStage Stage { get; set; }
    public ParmenidesInquiryAction PendingAction { get; set; }
    public List<ParmenidesInquiryAction> ConfirmedActions { get; set; } = [];
    public bool TransformApplied { get; set; }
    public bool Closed { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool GrantsFixedCup => IsRedesigned && Closed
        && ConfirmedActions.Contains(ParmenidesInquiryAction.TakeFixedCup);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool NeedsDeckTransform => IsRedesigned && Closed && !TransformApplied
        && ConfirmedActions.Contains(ParmenidesInquiryAction.TransformFluxCard);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool OpensDemocritusAct2 => GrantsFixedCup;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool VisitedAndKeptOriginalLine => IsRedesigned && Closed && !GrantsFixedCup;

    public static ParmenidesInquiryState Create(string instanceId) => new() { InstanceId = instanceId };

    public static ParmenidesInquiryState CreateRedesigned(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        Stage = ParmenidesInquiryStage.ForgeThreshold,
    };
    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }
    public bool IsUsable()
    {
        if (Version == RedesignedVersion)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ConfirmedActions is null
                || ConfirmedActions.Count > 2 || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
            var rStage = ParmenidesInquiryStage.ForgeThreshold;
            bool rClosed = false;
            foreach (var action in ConfirmedActions)
            {
                if (rClosed || !ParmenidesInquiryFlow.Options(rStage).Contains(action)) return false;
                rClosed = ParmenidesInquiryFlow.ClosesRedesigned(action);
                rStage = ParmenidesInquiryFlow.Next(rStage, action);
            }
            return rStage == Stage && rClosed == Closed
                && (PendingAction == ParmenidesInquiryAction.None
                    || (!Closed && ParmenidesInquiryFlow.Options(Stage).Contains(PendingAction)));
        }
        if (Version != 1 || string.IsNullOrWhiteSpace(InstanceId) || ConfirmedActions is null
            || ConfirmedActions.Count > 6 || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
        var replay = ParmenidesInquiryStage.Invitation;
        bool closed = false;
        foreach (var action in ConfirmedActions)
        {
            if (closed || !ParmenidesInquiryFlow.Options(replay).Contains(action)) return false;
            closed = action == ParmenidesInquiryAction.Leave;
            replay = ParmenidesInquiryFlow.Next(replay, action);
        }
        return replay == Stage && closed == Closed
            && (PendingAction == ParmenidesInquiryAction.None
                || (!Closed && ParmenidesInquiryFlow.Options(Stage).Contains(PendingAction)));
    }
}

internal static class ParmenidesInquiryFlow
{
    public static IReadOnlyList<ParmenidesInquiryAction> Options(ParmenidesInquiryStage stage) => stage switch
    {
        ParmenidesInquiryStage.Invitation => [ParmenidesInquiryAction.AcceptInvitation, ParmenidesInquiryAction.DeclineInvitation],
        ParmenidesInquiryStage.Referent => [ParmenidesInquiryAction.SpeakOfBeing, ParmenidesInquiryAction.SpeakOfCup, ParmenidesInquiryAction.StopInquiry],
        ParmenidesInquiryStage.WholeChallenge or ParmenidesInquiryStage.Boundary =>
            [ParmenidesInquiryAction.AdoptBoundary, ParmenidesInquiryAction.KeepChange, ParmenidesInquiryAction.StopInquiry],
        ParmenidesInquiryStage.CupChallenge =>
            [ParmenidesInquiryAction.DistinguishNegation, ParmenidesInquiryAction.AdoptBoundary, ParmenidesInquiryAction.StopInquiry],
        ParmenidesInquiryStage.ResultAdopted or ParmenidesInquiryStage.ResultKept
            or ParmenidesInquiryStage.ResultStopped or ParmenidesInquiryStage.ResultDeclined => [ParmenidesInquiryAction.Leave],
        ParmenidesInquiryStage.ForgeThreshold =>
            [ParmenidesInquiryAction.AcceptBeingBoundary, ParmenidesInquiryAction.KeepFluxView, ParmenidesInquiryAction.LeaveForge],
        ParmenidesInquiryStage.BeingBoundary =>
            [ParmenidesInquiryAction.TakeFixedCup, ParmenidesInquiryAction.BidFarewellFromB],
        ParmenidesInquiryStage.FluxView =>
            [ParmenidesInquiryAction.TransformFluxCard],
        ParmenidesInquiryStage.LeaveForge =>
            [ParmenidesInquiryAction.BidFarewellFromD],
        _ => [],
    };
    internal static bool ClosesRedesigned(ParmenidesInquiryAction action) => action is
        ParmenidesInquiryAction.TakeFixedCup or ParmenidesInquiryAction.BidFarewellFromB
        or ParmenidesInquiryAction.TransformFluxCard or ParmenidesInquiryAction.BidFarewellFromD;
    internal static ParmenidesInquiryStage Next(ParmenidesInquiryStage stage, ParmenidesInquiryAction action) => action switch
    {
        ParmenidesInquiryAction.AcceptInvitation => ParmenidesInquiryStage.Referent,
        ParmenidesInquiryAction.DeclineInvitation => ParmenidesInquiryStage.ResultDeclined,
        ParmenidesInquiryAction.SpeakOfBeing => ParmenidesInquiryStage.WholeChallenge,
        ParmenidesInquiryAction.SpeakOfCup => ParmenidesInquiryStage.CupChallenge,
        ParmenidesInquiryAction.DistinguishNegation => ParmenidesInquiryStage.Boundary,
        ParmenidesInquiryAction.AdoptBoundary => ParmenidesInquiryStage.ResultAdopted,
        ParmenidesInquiryAction.KeepChange => ParmenidesInquiryStage.ResultKept,
        ParmenidesInquiryAction.StopInquiry => ParmenidesInquiryStage.ResultStopped,
        ParmenidesInquiryAction.AcceptBeingBoundary => ParmenidesInquiryStage.BeingBoundary,
        ParmenidesInquiryAction.KeepFluxView => ParmenidesInquiryStage.FluxView,
        ParmenidesInquiryAction.LeaveForge => ParmenidesInquiryStage.LeaveForge,
        _ => stage,
    };
    public static bool TryCommitPendingRedesigned(ParmenidesInquiryState state)
    {
        if (!state.IsRedesigned || !state.IsUsable() || state.Closed
            || state.PendingAction == ParmenidesInquiryAction.None) return false;
        var action = state.PendingAction;
        state.Stage = Next(state.Stage, action);
        state.Closed = ClosesRedesigned(action);
        state.ConfirmedActions.Add(action);
        state.PendingAction = ParmenidesInquiryAction.None;
        return state.IsUsable();
    }
    public static bool TryPrepare(ParmenidesInquiryState state, ParmenidesInquiryAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != ParmenidesInquiryAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }
    public static bool TryCommitPending(ParmenidesInquiryState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction == ParmenidesInquiryAction.None
            || journey.LastFixedAct != 1 || !journey.ResolvedQuestionActs.Contains(1)) return false;
        bool adopted = state.ConfirmedActions.Contains(ParmenidesInquiryAction.AdoptBoundary);
        bool alreadyAdopted = journey.CurrentNodeId == ParmenidesInquiryState.AdoptedNodeId
            && journey.CompletedEdgeIds.Contains(ParmenidesInquiryState.EdgeId);
        var action = state.PendingAction;
        if (adopted ? !alreadyAdopted : journey.CurrentNodeId != ParmenidesInquiryState.RequiredNodeId
            && !(action == ParmenidesInquiryAction.AdoptBoundary && alreadyAdopted)) return false;
        if (action == ParmenidesInquiryAction.AdoptBoundary && !alreadyAdopted
            && !graph.TryCompleteReservedQuestion(journey, ParmenidesInquiryState.EdgeId)) return false;
        state.Stage = Next(state.Stage, action);
        state.Closed = action == ParmenidesInquiryAction.Leave;
        state.ConfirmedActions.Add(action);
        state.PendingAction = ParmenidesInquiryAction.None;
        return true;
    }
    public static string StageKey(ParmenidesInquiryStage stage) => ToUpperSnake(stage.ToString());
    public static string ActionKey(ParmenidesInquiryAction action) => ToUpperSnake(action.ToString());
    private static string ToUpperSnake(string value) => string.Concat(value.SelectMany((character, index) =>
        index > 0 && char.IsUpper(character) ? new[] { '_', character } : new[] { char.ToUpperInvariant(character) }));
}
