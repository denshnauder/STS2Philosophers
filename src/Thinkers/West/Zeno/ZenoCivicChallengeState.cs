using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum ZenoCivicStage
{
    Invitation,
    Rule,
    PublicEvidence,
    ConditionalEvidence,
    ResultDeclined,
    ResultPublicObjection,
    ResultConditionalObjection,
    ResultWithdrawnPublic,
    ResultWithdrawnConditional,
    PublicRule,
    ConditionalException,
    OriginalLock,
}

internal enum ZenoCivicAction
{
    None,
    AcceptInvitation,
    DeclineInvitation,
    DemandPublicRule,
    ProposeConditionalException,
    PublishPublicObjection,
    PublishConditionalObjection,
    WithdrawObjection,
    Leave,
    OpenPublicRule,
    OpenConditionalException,
    KeepOriginalLock,
    ConfirmPublicRule,
    ConfirmConditionalException,
    FarewellZeno,
}

internal sealed class ZenoCivicChallengeState
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const int QuestionAct = 1;
    public const string SourceNodeId = "PLATO__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string EdgeId = "WESTERN_EDGE_019";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public ZenoCivicStage Stage { get; set; }
    public ZenoCivicAction PendingAction { get; set; }
    public List<ZenoCivicAction> ConfirmedActions { get; set; } = [];
    public bool QuestionReserved { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool Closed { get; set; }
    // Null/null is an old encounter. A closed old record cannot acquire a grant.
    public int? SealUpgradeVersion { get; set; }
    public bool? SealUpgradeGranted { get; set; }
    [JsonIgnore] public bool IsRedesigned => Version == RedesignedVersion;
    [JsonIgnore] public bool GrantsBoltSubKey => IsRedesigned && Stage == ZenoCivicStage.PublicRule;
    [JsonIgnore] public ZenoCivicUpgradeBranch SealUpgradeBranch => IsRedesigned
        ? ZenoCivicUpgradeBranch.None
        : Stage switch
        {
            ZenoCivicStage.ResultPublicObjection => ZenoCivicUpgradeBranch.Public,
            ZenoCivicStage.ResultConditionalObjection => ZenoCivicUpgradeBranch.Conditional,
            _ => ZenoCivicUpgradeBranch.None,
        };

    public static ZenoCivicChallengeState Create(string instanceId) => new()
    {
        InstanceId = instanceId,
        QuestionReserved = true,
        SealUpgradeVersion = 1,
        SealUpgradeGranted = false,
    };

    public static ZenoCivicChallengeState CreateRedesigned(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        Stage = ZenoCivicStage.Invitation,
        QuestionReserved = false,
        EdgeCommitted = false,
        Closed = false,
        SealUpgradeVersion = null,
        SealUpgradeGranted = null,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != ZenoCivicAction.None
                || PendingAction != ZenoCivicAction.None
                    && !ZenoCivicChallengeFlow.Options(this).Contains(PendingAction)
                || SealUpgradeVersion is not null || SealUpgradeGranted is not null)
                return false;

            ZenoCivicAction[] redesignedHistory = Closed
                ? ConfirmedActions.Take(ConfirmedActions.Count - 1).ToArray()
                : ConfirmedActions.ToArray();
            if (Closed)
            {
                if (ConfirmedActions.Count != 2) return false;
                ZenoCivicAction expectedClose = Stage switch
                {
                    ZenoCivicStage.PublicRule => ZenoCivicAction.ConfirmPublicRule,
                    ZenoCivicStage.ConditionalException => ZenoCivicAction.ConfirmConditionalException,
                    ZenoCivicStage.OriginalLock => ZenoCivicAction.FarewellZeno,
                    _ => ZenoCivicAction.None,
                };
                if (expectedClose == ZenoCivicAction.None || ConfirmedActions[^1] != expectedClose) return false;
            }
            ZenoCivicAction[] expectedOpen = Stage switch
            {
                ZenoCivicStage.Invitation => [],
                ZenoCivicStage.PublicRule => [ZenoCivicAction.OpenPublicRule],
                ZenoCivicStage.ConditionalException => [ZenoCivicAction.OpenConditionalException],
                ZenoCivicStage.OriginalLock => [ZenoCivicAction.KeepOriginalLock],
                _ => [ZenoCivicAction.None],
            };
            bool expectedCommitted = Closed && Stage is ZenoCivicStage.PublicRule or ZenoCivicStage.ConditionalException;
            return redesignedHistory.SequenceEqual(expectedOpen)
                && EdgeCommitted == expectedCommitted
                && QuestionReserved == expectedCommitted;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !QuestionReserved || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != ZenoCivicAction.None
            || PendingAction != ZenoCivicAction.None
                && !ZenoCivicChallengeFlow.Options(Stage).Contains(PendingAction)
            || (SealUpgradeVersion is null
                ? SealUpgradeGranted is not null
                : SealUpgradeVersion != 1 || !SealUpgradeGranted.HasValue
                    || SealUpgradeGranted.Value != (Closed && EdgeCommitted))) return false;

        ZenoCivicAction[] history = Closed
            ? ConfirmedActions.Take(ConfirmedActions.Count - 1).ToArray()
            : ConfirmedActions.ToArray();
        if (Closed && (ConfirmedActions.Count == 0 || ConfirmedActions[^1] != ZenoCivicAction.Leave)) return false;
        ZenoCivicAction[] expected = Stage switch
        {
            ZenoCivicStage.Invitation => [],
            ZenoCivicStage.Rule => [ZenoCivicAction.AcceptInvitation],
            ZenoCivicStage.PublicEvidence => [ZenoCivicAction.AcceptInvitation, ZenoCivicAction.DemandPublicRule],
            ZenoCivicStage.ConditionalEvidence => [ZenoCivicAction.AcceptInvitation, ZenoCivicAction.ProposeConditionalException],
            ZenoCivicStage.ResultDeclined => [ZenoCivicAction.DeclineInvitation],
            ZenoCivicStage.ResultPublicObjection => [ZenoCivicAction.AcceptInvitation,
                ZenoCivicAction.DemandPublicRule, ZenoCivicAction.PublishPublicObjection],
            ZenoCivicStage.ResultConditionalObjection => [ZenoCivicAction.AcceptInvitation,
                ZenoCivicAction.ProposeConditionalException, ZenoCivicAction.PublishConditionalObjection],
            ZenoCivicStage.ResultWithdrawnPublic => [ZenoCivicAction.AcceptInvitation,
                ZenoCivicAction.DemandPublicRule, ZenoCivicAction.WithdrawObjection],
            ZenoCivicStage.ResultWithdrawnConditional => [ZenoCivicAction.AcceptInvitation,
                ZenoCivicAction.ProposeConditionalException, ZenoCivicAction.WithdrawObjection],
            _ => [],
        };
        bool adopted = Stage is ZenoCivicStage.ResultPublicObjection or ZenoCivicStage.ResultConditionalObjection;
        return history.SequenceEqual(expected) && EdgeCommitted == adopted
            && (!Closed || Stage >= ZenoCivicStage.ResultDeclined);
    }

    public bool TryEnableSealUpgrade()
    {
        if (!IsUsable() || Closed) return false;
        if (IsRedesigned) return true;
        if (SealUpgradeVersion == 1) return true;
        SealUpgradeVersion = 1;
        SealUpgradeGranted = false;
        return true;
    }
}

internal static class ZenoCivicChallengeFlow
{
    public static IReadOnlyList<ZenoCivicAction> Options(ZenoCivicChallengeState state) =>
        state.IsRedesigned
            ? state.Stage switch
            {
                ZenoCivicStage.Invitation => [ZenoCivicAction.OpenPublicRule, ZenoCivicAction.OpenConditionalException, ZenoCivicAction.KeepOriginalLock],
                ZenoCivicStage.PublicRule => [ZenoCivicAction.ConfirmPublicRule],
                ZenoCivicStage.ConditionalException => [ZenoCivicAction.ConfirmConditionalException],
                ZenoCivicStage.OriginalLock => [ZenoCivicAction.FarewellZeno],
                _ => [],
            }
            : Options(state.Stage);

    public static IReadOnlyList<ZenoCivicAction> Options(ZenoCivicStage stage) => stage switch
    {
        ZenoCivicStage.Invitation => [ZenoCivicAction.AcceptInvitation, ZenoCivicAction.DeclineInvitation],
        ZenoCivicStage.Rule => [ZenoCivicAction.DemandPublicRule, ZenoCivicAction.ProposeConditionalException],
        ZenoCivicStage.PublicEvidence => [ZenoCivicAction.PublishPublicObjection, ZenoCivicAction.WithdrawObjection],
        ZenoCivicStage.ConditionalEvidence => [ZenoCivicAction.PublishConditionalObjection, ZenoCivicAction.WithdrawObjection],
        >= ZenoCivicStage.ResultDeclined and <= ZenoCivicStage.ResultWithdrawnConditional => [ZenoCivicAction.Leave],
        _ => [],
    };

    public static bool IsRouteConsistent(ZenoCivicChallengeState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned)
        {
            if (state.Closed && state.Stage == ZenoCivicStage.OriginalLock)
            {
                // Page D farewell closes Zeno without consuming Act 1 question slot,
                // so Montesquieu may later be drawn in Act 1 (advancing node/ResolvedQuestionActs).
                return !state.EdgeCommitted && !state.QuestionReserved
                    && !journey.CompletedEdgeIds.Contains(ZenoCivicChallengeState.EdgeId);
            }
            if (journey.CurrentNodeId != ZenoCivicChallengeState.SourceNodeId
                || journey.LastFixedAct != ZenoCivicChallengeState.QuestionAct)
                return false;
            if (state.Closed)
            {
                return state.EdgeCommitted && state.QuestionReserved
                    && journey.ResolvedQuestionActs.Contains(ZenoCivicChallengeState.QuestionAct)
                    && journey.CompletedEdgeIds.Contains(ZenoCivicChallengeState.EdgeId);
            }
            return !state.EdgeCommitted && !state.QuestionReserved
                && !journey.ResolvedQuestionActs.Contains(ZenoCivicChallengeState.QuestionAct)
                && !journey.CompletedEdgeIds.Contains(ZenoCivicChallengeState.EdgeId);
        }

        return journey.CurrentNodeId == ZenoCivicChallengeState.SourceNodeId
            && journey.LastFixedAct == ZenoCivicChallengeState.QuestionAct
            && journey.ResolvedQuestionActs.Contains(ZenoCivicChallengeState.QuestionAct)
            && journey.CompletedEdgeIds.Contains(ZenoCivicChallengeState.EdgeId) == state.EdgeCommitted;
    }

    public static bool TryPrepare(ZenoCivicChallengeState state, ZenoCivicAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != ZenoCivicAction.None
            || !Options(state).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPending(ZenoCivicChallengeState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == ZenoCivicAction.None) return false;
        ZenoCivicAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            bool commitsBranch = action is ZenoCivicAction.ConfirmPublicRule or ZenoCivicAction.ConfirmConditionalException;
            bool farewell = action == ZenoCivicAction.FarewellZeno;
            if (commitsBranch)
            {
                if (!journey.ResolvedQuestionActs.Contains(ZenoCivicChallengeState.QuestionAct)
                    && !graph.TryReserveQuestion(journey, ZenoCivicChallengeState.QuestionAct))
                    return false;
                if (!journey.CompletedEdgeIds.Contains(ZenoCivicChallengeState.EdgeId)
                    && !graph.TryCompleteReservedQuestion(journey, ZenoCivicChallengeState.EdgeId))
                    return false;
                state.QuestionReserved = true;
                state.EdgeCommitted = true;
            }
            state.Stage = action switch
            {
                ZenoCivicAction.OpenPublicRule => ZenoCivicStage.PublicRule,
                ZenoCivicAction.OpenConditionalException => ZenoCivicStage.ConditionalException,
                ZenoCivicAction.KeepOriginalLock => ZenoCivicStage.OriginalLock,
                ZenoCivicAction.ConfirmPublicRule or ZenoCivicAction.ConfirmConditionalException
                    or ZenoCivicAction.FarewellZeno => state.Stage,
                _ => throw new InvalidOperationException("Invalid redesigned civic challenge action."),
            };
            state.Closed = commitsBranch || farewell;
            state.ConfirmedActions.Add(action);
            state.PendingAction = ZenoCivicAction.None;
            return IsRouteConsistent(state, journey);
        }

        bool publishes = action is ZenoCivicAction.PublishPublicObjection
            or ZenoCivicAction.PublishConditionalObjection;
        if (publishes && !graph.TryCompleteReservedQuestion(journey, ZenoCivicChallengeState.EdgeId)) return false;
        state.Stage = action switch
        {
            ZenoCivicAction.AcceptInvitation => ZenoCivicStage.Rule,
            ZenoCivicAction.DeclineInvitation => ZenoCivicStage.ResultDeclined,
            ZenoCivicAction.DemandPublicRule => ZenoCivicStage.PublicEvidence,
            ZenoCivicAction.ProposeConditionalException => ZenoCivicStage.ConditionalEvidence,
            ZenoCivicAction.PublishPublicObjection => ZenoCivicStage.ResultPublicObjection,
            ZenoCivicAction.PublishConditionalObjection => ZenoCivicStage.ResultConditionalObjection,
            ZenoCivicAction.WithdrawObjection when state.Stage == ZenoCivicStage.PublicEvidence =>
                ZenoCivicStage.ResultWithdrawnPublic,
            ZenoCivicAction.WithdrawObjection when state.Stage == ZenoCivicStage.ConditionalEvidence =>
                ZenoCivicStage.ResultWithdrawnConditional,
            ZenoCivicAction.Leave => state.Stage,
            _ => throw new InvalidOperationException("Invalid civic challenge action."),
        };
        state.EdgeCommitted |= publishes;
        state.Closed = action == ZenoCivicAction.Leave;
        if (state.SealUpgradeVersion == 1) state.SealUpgradeGranted = state.Closed && state.EdgeCommitted;
        state.ConfirmedActions.Add(action);
        state.PendingAction = ZenoCivicAction.None;
        return IsRouteConsistent(state, journey);
    }

    public static string StageKey(ZenoCivicChallengeState state) => state.IsRedesigned
        ? state.Stage switch
        {
            ZenoCivicStage.Invitation => "REDESIGN_A",
            ZenoCivicStage.PublicRule => "REDESIGN_B",
            ZenoCivicStage.ConditionalException => "REDESIGN_C",
            ZenoCivicStage.OriginalLock => "REDESIGN_D",
            _ => "REDESIGN_A",
        }
        : StageKey(state.Stage);

    public static string StageKey(ZenoCivicStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(ZenoCivicAction action) => UpperSnake(action.ToString());
    public static string DescriptionKey(ZenoCivicChallengeState state)
    {
        if (state.IsRedesigned)
        {
            return state.Stage switch
            {
                ZenoCivicStage.Invitation => "REDESIGN_A",
                ZenoCivicStage.PublicRule => state.Closed ? "REDESIGN_B_RESULT" : "REDESIGN_B",
                ZenoCivicStage.ConditionalException => state.Closed ? "REDESIGN_C_RESULT" : "REDESIGN_C",
                ZenoCivicStage.OriginalLock => state.Closed ? "REDESIGN_D_RESULT" : "REDESIGN_D",
                _ => "REDESIGN_A",
            };
        }
        return StageKey(state.Stage)
            + (state.Closed && state.SealUpgradeBranch != ZenoCivicUpgradeBranch.None
                ? state.SealUpgradeVersion == 1 && state.SealUpgradeGranted == true ? "_CONFIRMED" : "_LEGACY"
                : string.Empty);
    }
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((character, index) =>
        index > 0 && char.IsUpper(character) ? new[] { '_', character } : new[] { char.ToUpperInvariant(character) }));
}
