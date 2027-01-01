namespace STS2Philosophers;

internal enum AnaximenesBreathInvitationStage
{
    Invitation, Accepted, Declined,
    // ENC-235 redesigned Act 3 question pages (Version == 2).
    ValleyWindGap, CondenseAndDisperse, KeepOriginalPractice, LeaveWindGap,
}
internal enum AnaximenesBreathInvitationAction
{
    None, Accept, Decline, Leave,
    // ENC-235 redesigned Act 3 question actions (Version == 2).
    FollowBreathRhythm, KeepOriginalRhythm, LeaveWindGap,
    LearnBreath, LeaveFromB, KeepPracticeReward, LeaveFromD,
}

internal sealed class AnaximenesBreathInvitationState
{
    public const int RedesignedVersion = 2;
    public const string RequiredNodeId = "HERACLITUS__BEING_AND_CHANGE__CORE";
    public int Version { get; set; } = 1;
    public string InstanceId { get; set; } = string.Empty;
    public AnaximenesBreathInvitationStage Stage { get; set; }
    public AnaximenesBreathInvitationAction PendingAction { get; set; }
    public List<AnaximenesBreathInvitationAction> ConfirmedActions { get; set; } = [];
    public bool HealApplied { get; set; }
    public bool Closed { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool GrantsRedesignedBreath => IsRedesigned && Closed
        && ConfirmedActions.Contains(AnaximenesBreathInvitationAction.LearnBreath);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool NeedsHealReward => IsRedesigned && Closed && !HealApplied
        && ConfirmedActions.Contains(AnaximenesBreathInvitationAction.KeepPracticeReward);

    public static AnaximenesBreathInvitationState Create(string id) => new() { InstanceId = id };

    public static AnaximenesBreathInvitationState CreateRedesigned(string id) => new()
    {
        Version = RedesignedVersion,
        InstanceId = id,
        Stage = AnaximenesBreathInvitationStage.ValleyWindGap,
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
            var rStage = AnaximenesBreathInvitationStage.ValleyWindGap;
            bool rClosed = false;
            foreach (AnaximenesBreathInvitationAction action in ConfirmedActions)
            {
                if (rClosed || !AnaximenesBreathInvitationFlow.Options(rStage).Contains(action)) return false;
                rStage = AnaximenesBreathInvitationFlow.Next(rStage, action);
                rClosed = AnaximenesBreathInvitationFlow.ClosesRedesigned(action);
            }
            return rStage == Stage && rClosed == Closed
                && (PendingAction == AnaximenesBreathInvitationAction.None
                    || !Closed && AnaximenesBreathInvitationFlow.Options(Stage).Contains(PendingAction));
        }
        if (Version != 1 || string.IsNullOrWhiteSpace(InstanceId) || ConfirmedActions is null
            || ConfirmedActions.Count > 2 || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
        var stage = AnaximenesBreathInvitationStage.Invitation;
        bool closed = false;
        foreach (AnaximenesBreathInvitationAction action in ConfirmedActions)
        {
            if (closed || !AnaximenesBreathInvitationFlow.Options(stage).Contains(action)) return false;
            stage = AnaximenesBreathInvitationFlow.Next(stage, action);
            closed = action == AnaximenesBreathInvitationAction.Leave;
        }
        return stage == Stage && closed == Closed
            && (PendingAction == AnaximenesBreathInvitationAction.None
                || !Closed && AnaximenesBreathInvitationFlow.Options(Stage).Contains(PendingAction));
    }
}

internal static class AnaximenesBreathInvitationFlow
{
    public static IReadOnlyList<AnaximenesBreathInvitationAction> Options(AnaximenesBreathInvitationStage stage) => stage switch
    {
        AnaximenesBreathInvitationStage.Invitation =>
            [AnaximenesBreathInvitationAction.Accept, AnaximenesBreathInvitationAction.Decline],
        AnaximenesBreathInvitationStage.Accepted or AnaximenesBreathInvitationStage.Declined =>
            [AnaximenesBreathInvitationAction.Leave],
        AnaximenesBreathInvitationStage.ValleyWindGap =>
            [AnaximenesBreathInvitationAction.FollowBreathRhythm, AnaximenesBreathInvitationAction.KeepOriginalRhythm,
                AnaximenesBreathInvitationAction.LeaveWindGap],
        AnaximenesBreathInvitationStage.CondenseAndDisperse =>
            [AnaximenesBreathInvitationAction.LearnBreath, AnaximenesBreathInvitationAction.LeaveFromB],
        AnaximenesBreathInvitationStage.KeepOriginalPractice =>
            [AnaximenesBreathInvitationAction.KeepPracticeReward],
        AnaximenesBreathInvitationStage.LeaveWindGap =>
            [AnaximenesBreathInvitationAction.LeaveFromD],
        _ => [],
    };

    public static bool ClosesRedesigned(AnaximenesBreathInvitationAction action) => action is
        AnaximenesBreathInvitationAction.LearnBreath or AnaximenesBreathInvitationAction.LeaveFromB
        or AnaximenesBreathInvitationAction.KeepPracticeReward or AnaximenesBreathInvitationAction.LeaveFromD;

    public static AnaximenesBreathInvitationStage Next(
        AnaximenesBreathInvitationStage stage, AnaximenesBreathInvitationAction action) => action switch
    {
        AnaximenesBreathInvitationAction.Accept => AnaximenesBreathInvitationStage.Accepted,
        AnaximenesBreathInvitationAction.Decline => AnaximenesBreathInvitationStage.Declined,
        AnaximenesBreathInvitationAction.FollowBreathRhythm => AnaximenesBreathInvitationStage.CondenseAndDisperse,
        AnaximenesBreathInvitationAction.KeepOriginalRhythm => AnaximenesBreathInvitationStage.KeepOriginalPractice,
        AnaximenesBreathInvitationAction.LeaveWindGap => AnaximenesBreathInvitationStage.LeaveWindGap,
        _ => stage,
    };

    public static bool TryPrepare(AnaximenesBreathInvitationState state, AnaximenesBreathInvitationAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != AnaximenesBreathInvitationAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPendingRedesigned(AnaximenesBreathInvitationState state)
    {
        if (!state.IsRedesigned || !state.IsUsable() || state.Closed
            || state.PendingAction == AnaximenesBreathInvitationAction.None) return false;
        var action = state.PendingAction;
        state.Stage = Next(state.Stage, action);
        state.Closed = ClosesRedesigned(action);
        state.ConfirmedActions.Add(action);
        state.PendingAction = AnaximenesBreathInvitationAction.None;
        return state.IsUsable();
    }

    public static bool TryCommitPending(AnaximenesBreathInvitationState state, bool hasPracticeRelic)
    {
        if (state.IsRedesigned) return TryCommitPendingRedesigned(state);
        if (!state.IsUsable() || state.Closed || state.PendingAction == AnaximenesBreathInvitationAction.None)
            return false;
        var action = state.PendingAction;
        if (action == AnaximenesBreathInvitationAction.Accept && !hasPracticeRelic
            || action == AnaximenesBreathInvitationAction.Decline && hasPracticeRelic
            || action == AnaximenesBreathInvitationAction.Leave
                && (state.Stage == AnaximenesBreathInvitationStage.Accepted) != hasPracticeRelic)
            return false;
        state.Stage = Next(state.Stage, action);
        state.Closed = action == AnaximenesBreathInvitationAction.Leave;
        state.ConfirmedActions.Add(action);
        state.PendingAction = AnaximenesBreathInvitationAction.None;
        return true;
    }

    public static string StageKey(AnaximenesBreathInvitationStage stage) => ToUpperSnake(stage.ToString());
    public static string ActionKey(AnaximenesBreathInvitationAction action) => ToUpperSnake(action.ToString());
    private static string ToUpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
