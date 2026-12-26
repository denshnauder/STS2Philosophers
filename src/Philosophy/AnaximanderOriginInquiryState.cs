namespace STS2Philosophers;

internal enum AnaximanderOriginInquiryStage
{
    Invitation, Observation, DeterminateChallenge, IndefiniteChallenge,
    ResultRevised, ResultKept, ResultStopped, ResultDeclined,
    // ENC-235 redesigned Act 2 question pages (Version == 2).
    SundialTerrace, ApeironRecorded, SeasonalNotes, LeaveSundial,
}

internal enum AnaximanderOriginInquiryAction
{
    None, AcceptInvitation, DeclineInvitation, NameVisibleOrigin, WithholdPriority,
    RecordLimitedQuestion, KeepObservedTension, StopInquiry, Leave,
    // ENC-235 redesigned Act 2 question actions (Version == 2).
    RecordApeiron, KeepSeasonalNotes, LeaveSundial,
    TakeUnmarkedBeaker, BidFarewellFromB, KeepSeasonalReward, BidFarewellFromD,
}

internal sealed class AnaximanderOriginInquiryState
{
    public const int RedesignedVersion = 2;
    public const string RequiredNodeId = "HERACLITUS__BEING_AND_CHANGE__CORE";
    public const string QuestionedNodeId = "ANAXIMANDER__BEING_AND_CHANGE__CORE";
    public const string EdgeId = "WESTERN_EDGE_043";
    public int Version { get; set; } = 1;
    public string InstanceId { get; set; } = string.Empty;
    public AnaximanderOriginInquiryStage Stage { get; set; }
    public AnaximanderOriginInquiryAction PendingAction { get; set; }
    public List<AnaximanderOriginInquiryAction> ConfirmedActions { get; set; } = [];
    public bool HealApplied { get; set; }
    public bool Closed { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool GrantsUnmarkedBeaker => IsRedesigned && Closed
        && ConfirmedActions.Contains(AnaximanderOriginInquiryAction.TakeUnmarkedBeaker);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool NeedsHealReward => IsRedesigned && Closed && !HealApplied
        && ConfirmedActions.Contains(AnaximanderOriginInquiryAction.KeepSeasonalReward);

    public static AnaximanderOriginInquiryState Create(string instanceId) => new() { InstanceId = instanceId };

    public static AnaximanderOriginInquiryState CreateRedesigned(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        Stage = AnaximanderOriginInquiryStage.SundialTerrace,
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
            var rStage = AnaximanderOriginInquiryStage.SundialTerrace;
            bool rClosed = false;
            foreach (var action in ConfirmedActions)
            {
                if (rClosed || !AnaximanderOriginInquiryFlow.Options(rStage).Contains(action)) return false;
                rClosed = AnaximanderOriginInquiryFlow.ClosesRedesigned(action);
                rStage = AnaximanderOriginInquiryFlow.Next(rStage, action);
            }
            return rStage == Stage && rClosed == Closed
                && (PendingAction == AnaximanderOriginInquiryAction.None
                    || (!Closed && AnaximanderOriginInquiryFlow.Options(Stage).Contains(PendingAction)));
        }
        if (Version != 1 || string.IsNullOrWhiteSpace(InstanceId) || ConfirmedActions is null
            || ConfirmedActions.Count > 5 || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
        var replay = AnaximanderOriginInquiryStage.Invitation;
        bool closed = false;
        foreach (var action in ConfirmedActions)
        {
            if (closed || !AnaximanderOriginInquiryFlow.Options(replay).Contains(action)) return false;
            closed = action == AnaximanderOriginInquiryAction.Leave;
            replay = AnaximanderOriginInquiryFlow.Next(replay, action);
        }
        return replay == Stage && closed == Closed
            && (PendingAction == AnaximanderOriginInquiryAction.None
                || (!Closed && AnaximanderOriginInquiryFlow.Options(Stage).Contains(PendingAction)));
    }
}

internal static class AnaximanderOriginInquiryFlow
{
    public static IReadOnlyList<AnaximanderOriginInquiryAction> Options(AnaximanderOriginInquiryStage stage) => stage switch
    {
        AnaximanderOriginInquiryStage.Invitation => [AnaximanderOriginInquiryAction.AcceptInvitation, AnaximanderOriginInquiryAction.DeclineInvitation],
        AnaximanderOriginInquiryStage.Observation => [AnaximanderOriginInquiryAction.NameVisibleOrigin,
            AnaximanderOriginInquiryAction.WithholdPriority, AnaximanderOriginInquiryAction.StopInquiry],
        AnaximanderOriginInquiryStage.DeterminateChallenge or AnaximanderOriginInquiryStage.IndefiniteChallenge =>
            [AnaximanderOriginInquiryAction.RecordLimitedQuestion, AnaximanderOriginInquiryAction.KeepObservedTension,
                AnaximanderOriginInquiryAction.StopInquiry],
        AnaximanderOriginInquiryStage.ResultRevised or AnaximanderOriginInquiryStage.ResultKept
            or AnaximanderOriginInquiryStage.ResultStopped or AnaximanderOriginInquiryStage.ResultDeclined =>
            [AnaximanderOriginInquiryAction.Leave],
        AnaximanderOriginInquiryStage.SundialTerrace =>
            [AnaximanderOriginInquiryAction.RecordApeiron, AnaximanderOriginInquiryAction.KeepSeasonalNotes,
                AnaximanderOriginInquiryAction.LeaveSundial],
        AnaximanderOriginInquiryStage.ApeironRecorded =>
            [AnaximanderOriginInquiryAction.TakeUnmarkedBeaker, AnaximanderOriginInquiryAction.BidFarewellFromB],
        AnaximanderOriginInquiryStage.SeasonalNotes =>
            [AnaximanderOriginInquiryAction.KeepSeasonalReward],
        AnaximanderOriginInquiryStage.LeaveSundial =>
            [AnaximanderOriginInquiryAction.BidFarewellFromD],
        _ => [],
    };

    internal static bool ClosesRedesigned(AnaximanderOriginInquiryAction action) => action is
        AnaximanderOriginInquiryAction.TakeUnmarkedBeaker or AnaximanderOriginInquiryAction.BidFarewellFromB
        or AnaximanderOriginInquiryAction.KeepSeasonalReward or AnaximanderOriginInquiryAction.BidFarewellFromD;

    internal static AnaximanderOriginInquiryStage Next(
        AnaximanderOriginInquiryStage stage, AnaximanderOriginInquiryAction action) => action switch
    {
        AnaximanderOriginInquiryAction.AcceptInvitation => AnaximanderOriginInquiryStage.Observation,
        AnaximanderOriginInquiryAction.DeclineInvitation => AnaximanderOriginInquiryStage.ResultDeclined,
        AnaximanderOriginInquiryAction.NameVisibleOrigin => AnaximanderOriginInquiryStage.DeterminateChallenge,
        AnaximanderOriginInquiryAction.WithholdPriority => AnaximanderOriginInquiryStage.IndefiniteChallenge,
        AnaximanderOriginInquiryAction.RecordLimitedQuestion => AnaximanderOriginInquiryStage.ResultRevised,
        AnaximanderOriginInquiryAction.KeepObservedTension => AnaximanderOriginInquiryStage.ResultKept,
        AnaximanderOriginInquiryAction.StopInquiry => AnaximanderOriginInquiryStage.ResultStopped,
        AnaximanderOriginInquiryAction.RecordApeiron => AnaximanderOriginInquiryStage.ApeironRecorded,
        AnaximanderOriginInquiryAction.KeepSeasonalNotes => AnaximanderOriginInquiryStage.SeasonalNotes,
        AnaximanderOriginInquiryAction.LeaveSundial => AnaximanderOriginInquiryStage.LeaveSundial,
        _ => stage,
    };

    public static bool TryPrepare(AnaximanderOriginInquiryState state, AnaximanderOriginInquiryAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != AnaximanderOriginInquiryAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPendingRedesigned(AnaximanderOriginInquiryState state)
    {
        if (!state.IsRedesigned || !state.IsUsable() || state.Closed
            || state.PendingAction == AnaximanderOriginInquiryAction.None) return false;
        var action = state.PendingAction;
        state.Stage = Next(state.Stage, action);
        state.Closed = ClosesRedesigned(action);
        state.ConfirmedActions.Add(action);
        state.PendingAction = AnaximanderOriginInquiryAction.None;
        return state.IsUsable();
    }

    public static bool TryCommitPending(
        AnaximanderOriginInquiryState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (state.IsRedesigned) return TryCommitPendingRedesigned(state);
        if (!state.IsUsable() || state.Closed || state.PendingAction == AnaximanderOriginInquiryAction.None
            || journey.LastFixedAct != 2 || journey.CurrentNodeId != AnaximanderOriginInquiryState.RequiredNodeId
            || !journey.DeclinedFixedActs.Contains(2) || !journey.ResolvedQuestionActs.Contains(1)
            || !journey.ResolvedQuestionActs.Contains(2)) return false;

        bool revised = state.ConfirmedActions.Contains(AnaximanderOriginInquiryAction.RecordLimitedQuestion);
        bool alreadyRecorded = journey.CompletedEdgeIds.Contains(AnaximanderOriginInquiryState.EdgeId)
            && journey.SeenThinkerIds.Contains("ANAXIMANDER");
        var action = state.PendingAction;
        if (revised ? !alreadyRecorded : alreadyRecorded && action != AnaximanderOriginInquiryAction.RecordLimitedQuestion)
            return false;
        if (action == AnaximanderOriginInquiryAction.RecordLimitedQuestion && !alreadyRecorded
            && !graph.TryCompleteReservedQuestion(journey, AnaximanderOriginInquiryState.EdgeId)) return false;
        state.Stage = Next(state.Stage, action);
        state.Closed = action == AnaximanderOriginInquiryAction.Leave;
        state.ConfirmedActions.Add(action);
        state.PendingAction = AnaximanderOriginInquiryAction.None;
        return true;
    }

    public static string StageKey(AnaximanderOriginInquiryStage stage) => ToUpperSnake(stage.ToString());
    public static string ActionKey(AnaximanderOriginInquiryAction action) => ToUpperSnake(action.ToString());
    private static string ToUpperSnake(string value) => string.Concat(value.SelectMany((character, index) =>
        index > 0 && char.IsUpper(character) ? new[] { '_', character } : new[] { char.ToUpperInvariant(character) }));
}
