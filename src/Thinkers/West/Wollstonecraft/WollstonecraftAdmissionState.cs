using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum WollstonecraftAdmissionStage
{
    Invitation, Evidence, ResultUnified, ResultFunded, ResultExclusion, ResultKept,
    // ENC-234 redesigned Act 1 ? (3 pages) and Act 2 fixed (4 pages), Version == 2.
    RedesignedAct1A,
    RedesignedAct1B,
    RedesignedAct1C,
    RedesignedAct2A,
    RedesignedAct2B,
    RedesignedAct2C,
    RedesignedAct2D,
}
internal enum WollstonecraftAdmissionAction
{
    None, CompareRecords, UnifyRules, FundBoth, KeepPractice, KeepRousseau, Leave,
    // ENC-234 redesigned Act 1 ? actions.
    ChooseTearSplitExams,
    ChooseDeferSplitExams,
    ConfirmAct1CoSeatPass,
    ConfirmAct1DeclineFromB,
    ConfirmAct1Defer,
    // ENC-234 redesigned Act 2 fixed actions.
    ChooseUnifyExam,
    ChooseFundCatchup,
    ChooseKeepSplitExam,
    ConfirmAct2UnifyCoSeatPass,
    ConfirmAct2FarewellFromB,
    ConfirmAct2CatchupAdopt,
    ConfirmAct2FarewellFromC,
    ConfirmAct2FarewellFromD,
}
internal enum WollstonecraftLoss { None, RecommendationPriority, EvaluationSlot }

internal sealed class WollstonecraftAdmissionState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "ROUSSEAU__HISTORY_AND_POWER__CORE";
    public const string AdoptedNodeId = "MARY_WOLLSTONECRAFT__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_040";
    public const string RivalEdgeId = "WESTERN_EDGE_046";
    public const string OriginalClause = "UNEQUAL_PROOF_CLAUSE";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 2;
    public WollstonecraftAdmissionStage Stage { get; set; }
    public WollstonecraftAdmissionAction PendingAction { get; set; }
    public List<WollstonecraftAdmissionAction> ConfirmedActions { get; set; } = [];
    public string Clause { get; set; } = string.Empty;
    public bool EvidenceChecked { get; set; }
    public WollstonecraftLoss Loss { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsCoSeatPass => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass)
            || ConfirmedActions.Contains(WollstonecraftAdmissionAction.ConfirmAct2UnifyCoSeatPass));

    [JsonIgnore]
    public bool OpensBeauvoirAct2 => IsRedesigned && ActIndex == 1 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass);

    [JsonIgnore]
    public bool OpensBeauvoirAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(WollstonecraftAdmissionAction.ConfirmAct2UnifyCoSeatPass)
            || ConfirmedActions.Contains(WollstonecraftAdmissionAction.ConfirmAct2CatchupAdopt));

    public static WollstonecraftAdmissionState Create(string instanceId) => new() { InstanceId = instanceId };

    public static WollstonecraftAdmissionState CreateRedesignedAct1(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 1,
        Stage = WollstonecraftAdmissionStage.RedesignedAct1A,
        PendingAction = WollstonecraftAdmissionAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public static WollstonecraftAdmissionState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        Stage = WollstonecraftAdmissionStage.RedesignedAct2A,
        PendingAction = WollstonecraftAdmissionAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        Clause ??= string.Empty;
        if (ActIndex is < 1 or > 3) ActIndex = 2;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is < 1 or > 2
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != WollstonecraftAdmissionAction.None
                || PendingAction != WollstonecraftAdmissionAction.None
                    && !WollstonecraftAdmissionFlow.Options(Stage).Contains(PendingAction))
                return false;

            WollstonecraftAdmissionState replay = ActIndex == 1
                ? CreateRedesignedAct1(InstanceId)
                : CreateRedesignedAct2(InstanceId);
            foreach (WollstonecraftAdmissionAction action in ConfirmedActions)
            {
                if (replay.Closed || !WollstonecraftAdmissionFlow.Options(replay.Stage).Contains(action))
                    return false;
                WollstonecraftAdmissionFlow.Apply(replay, action);
            }

            return Stage == replay.Stage
                && EdgeCommitted == replay.EdgeCommitted
                && FixedDeclined == replay.FixedDeclined
                && Closed == replay.Closed;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Loss)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != WollstonecraftAdmissionAction.None
            || PendingAction != WollstonecraftAdmissionAction.None
                && !WollstonecraftAdmissionFlow.Options(Stage).Contains(PendingAction)) return false;

        var legacyReplay = Create(InstanceId);
        foreach (WollstonecraftAdmissionAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !WollstonecraftAdmissionFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            WollstonecraftAdmissionFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Clause == legacyReplay.Clause && EvidenceChecked == legacyReplay.EvidenceChecked
            && Loss == legacyReplay.Loss && EdgeCommitted == legacyReplay.EdgeCommitted
            && FixedDeclined == legacyReplay.FixedDeclined && Closed == legacyReplay.Closed;
    }
}

internal static class WollstonecraftAdmissionFlow
{
    public static IReadOnlyList<WollstonecraftAdmissionAction> Options(WollstonecraftAdmissionStage stage) => stage switch
    {
        WollstonecraftAdmissionStage.Invitation => [WollstonecraftAdmissionAction.CompareRecords, WollstonecraftAdmissionAction.KeepRousseau],
        WollstonecraftAdmissionStage.Evidence => [WollstonecraftAdmissionAction.UnifyRules, WollstonecraftAdmissionAction.FundBoth, WollstonecraftAdmissionAction.KeepPractice],
        WollstonecraftAdmissionStage.ResultUnified or WollstonecraftAdmissionStage.ResultFunded
            or WollstonecraftAdmissionStage.ResultExclusion or WollstonecraftAdmissionStage.ResultKept =>
            [WollstonecraftAdmissionAction.Leave],
        WollstonecraftAdmissionStage.RedesignedAct1A =>
            [WollstonecraftAdmissionAction.ChooseTearSplitExams, WollstonecraftAdmissionAction.ChooseDeferSplitExams],
        WollstonecraftAdmissionStage.RedesignedAct1B =>
            [WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass, WollstonecraftAdmissionAction.ConfirmAct1DeclineFromB],
        WollstonecraftAdmissionStage.RedesignedAct1C =>
            [WollstonecraftAdmissionAction.ConfirmAct1Defer],
        WollstonecraftAdmissionStage.RedesignedAct2A =>
            [WollstonecraftAdmissionAction.ChooseUnifyExam, WollstonecraftAdmissionAction.ChooseFundCatchup, WollstonecraftAdmissionAction.ChooseKeepSplitExam],
        WollstonecraftAdmissionStage.RedesignedAct2B =>
            [WollstonecraftAdmissionAction.ConfirmAct2UnifyCoSeatPass, WollstonecraftAdmissionAction.ConfirmAct2FarewellFromB],
        WollstonecraftAdmissionStage.RedesignedAct2C =>
            [WollstonecraftAdmissionAction.ConfirmAct2CatchupAdopt, WollstonecraftAdmissionAction.ConfirmAct2FarewellFromC],
        WollstonecraftAdmissionStage.RedesignedAct2D =>
            [WollstonecraftAdmissionAction.ConfirmAct2FarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(WollstonecraftAdmissionState state, WollstonecraftAdmissionAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != WollstonecraftAdmissionAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(WollstonecraftAdmissionState state, WollstonecraftAdmissionAction action)
    {
        switch (action)
        {
            case WollstonecraftAdmissionAction.CompareRecords:
                state.Clause = WollstonecraftAdmissionState.OriginalClause;
                state.EvidenceChecked = true;
                state.Stage = WollstonecraftAdmissionStage.Evidence;
                break;
            case WollstonecraftAdmissionAction.UnifyRules:
                state.Loss = WollstonecraftLoss.RecommendationPriority;
                state.EdgeCommitted = true;
                state.Stage = WollstonecraftAdmissionStage.ResultUnified;
                break;
            case WollstonecraftAdmissionAction.FundBoth:
                state.Loss = WollstonecraftLoss.EvaluationSlot;
                state.EdgeCommitted = true;
                state.Stage = WollstonecraftAdmissionStage.ResultFunded;
                break;
            case WollstonecraftAdmissionAction.KeepPractice:
                state.Loss = WollstonecraftLoss.None;
                state.FixedDeclined = true;
                state.Stage = WollstonecraftAdmissionStage.ResultExclusion;
                break;
            case WollstonecraftAdmissionAction.KeepRousseau:
                state.FixedDeclined = true;
                state.Stage = WollstonecraftAdmissionStage.ResultKept;
                break;
            case WollstonecraftAdmissionAction.Leave:
                state.Closed = true;
                break;
            case WollstonecraftAdmissionAction.ChooseTearSplitExams:
                state.Stage = WollstonecraftAdmissionStage.RedesignedAct1B;
                break;
            case WollstonecraftAdmissionAction.ChooseDeferSplitExams:
                state.Stage = WollstonecraftAdmissionStage.RedesignedAct1C;
                break;
            case WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass:
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case WollstonecraftAdmissionAction.ConfirmAct1DeclineFromB:
            case WollstonecraftAdmissionAction.ConfirmAct1Defer:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case WollstonecraftAdmissionAction.ChooseUnifyExam:
                state.Stage = WollstonecraftAdmissionStage.RedesignedAct2B;
                break;
            case WollstonecraftAdmissionAction.ChooseFundCatchup:
                state.Stage = WollstonecraftAdmissionStage.RedesignedAct2C;
                break;
            case WollstonecraftAdmissionAction.ChooseKeepSplitExam:
                state.Stage = WollstonecraftAdmissionStage.RedesignedAct2D;
                break;
            case WollstonecraftAdmissionAction.ConfirmAct2UnifyCoSeatPass:
            case WollstonecraftAdmissionAction.ConfirmAct2CatchupAdopt:
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case WollstonecraftAdmissionAction.ConfirmAct2FarewellFromB:
            case WollstonecraftAdmissionAction.ConfirmAct2FarewellFromC:
            case WollstonecraftAdmissionAction.ConfirmAct2FarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = WollstonecraftAdmissionAction.None;
    }

    public static bool TryCommitPending(WollstonecraftAdmissionState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == WollstonecraftAdmissionAction.None) return false;
        WollstonecraftAdmissionAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass
                or WollstonecraftAdmissionAction.ConfirmAct2UnifyCoSeatPass
                or WollstonecraftAdmissionAction.ConfirmAct2CatchupAdopt)
            {
                if (!journey.CompletedEdgeIds.Contains(WollstonecraftAdmissionState.CompletionEdgeId))
                    graph.TryApply(journey, WollstonecraftAdmissionState.CompletionEdgeId);
            }
            else if (action is WollstonecraftAdmissionAction.ConfirmAct2FarewellFromB
                or WollstonecraftAdmissionAction.ConfirmAct2FarewellFromC
                or WollstonecraftAdmissionAction.ConfirmAct2FarewellFromD)
            {
                if (!journey.DeclinedFixedActs.Contains(2))
                    graph.TryDecline(journey, "Fixed", 2);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is WollstonecraftAdmissionAction.UnifyRules
            or WollstonecraftAdmissionAction.FundBoth;
        bool declines = action is WollstonecraftAdmissionAction.KeepRousseau
            or WollstonecraftAdmissionAction.KeepPractice;
        if (adopts && !journey.CompletedEdgeIds.Contains(WollstonecraftAdmissionState.CompletionEdgeId)
            && !graph.TryApply(journey, WollstonecraftAdmissionState.CompletionEdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(2)
            && !graph.TryDecline(journey, "Fixed", 2)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(WollstonecraftAdmissionState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (journey.CompletedEdgeIds.Contains(WollstonecraftAdmissionState.RivalEdgeId)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(WollstonecraftAdmissionState.CompletionEdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct is 1 or 2 && !adopted
                && !journey.DeclinedFixedActs.Contains(2)
                && journey.CurrentNodeId == WollstonecraftAdmissionState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct is 2 or 3
                && journey.CurrentNodeId == WollstonecraftAdmissionState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct is 2 or 3
            && journey.CurrentNodeId == WollstonecraftAdmissionState.SourceNodeId
            && journey.DeclinedFixedActs.Contains(2);
    }

    public static string DescriptionKey(WollstonecraftAdmissionState state) => state.Stage switch
    {
        WollstonecraftAdmissionStage.Invitation => "INVITATION",
        WollstonecraftAdmissionStage.Evidence => "EVIDENCE",
        WollstonecraftAdmissionStage.ResultUnified => "RESULT_UNIFIED",
        WollstonecraftAdmissionStage.ResultFunded => "RESULT_FUNDED",
        WollstonecraftAdmissionStage.ResultExclusion => "RESULT_EXCLUSION",
        WollstonecraftAdmissionStage.ResultKept => "RESULT_KEPT",
        WollstonecraftAdmissionStage.RedesignedAct1A => "REDESIGNED_ACT1_A",
        WollstonecraftAdmissionStage.RedesignedAct1B => "REDESIGNED_ACT1_B",
        WollstonecraftAdmissionStage.RedesignedAct1C => "REDESIGNED_ACT1_C",
        WollstonecraftAdmissionStage.RedesignedAct2A => "REDESIGNED_ACT2_A",
        WollstonecraftAdmissionStage.RedesignedAct2B => "REDESIGNED_ACT2_B",
        WollstonecraftAdmissionStage.RedesignedAct2C => "REDESIGNED_ACT2_C",
        WollstonecraftAdmissionStage.RedesignedAct2D => "REDESIGNED_ACT2_D",
        _ => "INVITATION",
    };

    public static string StageKey(WollstonecraftAdmissionStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(WollstonecraftAdmissionAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
