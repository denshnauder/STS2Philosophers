using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum BeauvoirOtherStage
{
    Invitation, Testimony, ResultSubject, ResultAmbiguity, ResultKept,
    // ENC-232 redesigned Act 3 pages & ENC-234 redesigned Act 2 pages (Version == 2).
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
    RedesignedAct2A,
    RedesignedAct2B,
    RedesignedAct2C,
    RedesignedAct2D,
}
internal enum BeauvoirOtherAction
{
    None, HearTestimony, RecognizeSubject, RecordAmbiguity, KeepWollstonecraft, Leave,
    // ENC-232 redesigned Act 3 actions (Version == 2).
    ChooseRefitArmor,
    ChooseRecordDualCondition,
    ChooseRejectRefit,
    ConfirmRecordSubjectSituation,
    ConfirmFarewellFromSubject,
    ConfirmRecordAmbiguity,
    ConfirmFarewell,
    // ENC-234 redesigned Act 2 actions (Version == 2).
    ChooseAuditRollCall,
    ChooseRefitAmbiguityAct2,
    ChooseRejectRefitAct2,
    ConfirmShiftToNormRepetition,
    ConfirmAct2FarewellFromB,
    ConfirmAct2RecordAmbiguity,
    ConfirmAct2FarewellFromD,
}
internal enum BeauvoirJudgment { None, Subject, Ambiguity }

internal sealed class BeauvoirOtherState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "MARY_WOLLSTONECRAFT__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string SartreSourceNodeId = "JEAN_PAUL_SARTRE__SELF_AND_OTHER__CORE";
    public const string MerleauSourceNodeId = "MAURICE_MERLEAU_PONTY__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "SIMONE_DE_BEAUVOIR__SELF_AND_OTHER__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_041";
    public const string CompletionEdgeId = "WESTERN_EDGE_042";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 3;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public bool FixedMode { get; set; }
    public BeauvoirOtherStage Stage { get; set; }
    public BeauvoirOtherAction PendingAction { get; set; }
    public List<BeauvoirOtherAction> ConfirmedActions { get; set; } = [];
    public BeauvoirJudgment Judgment { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool TransformApplied { get; set; }
    public bool FromWollstonecraftOrSartre { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsTwoSignatures => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(BeauvoirOtherAction.ConfirmRecordSubjectSituation)
            || ConfirmedActions.Contains(BeauvoirOtherAction.ConfirmShiftToNormRepetition));

    [JsonIgnore]
    public bool GrantsDeckTransform => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(BeauvoirOtherAction.ConfirmRecordAmbiguity)
            || ConfirmedActions.Contains(BeauvoirOtherAction.ConfirmAct2RecordAmbiguity));

    [JsonIgnore]
    public bool OpensButlerAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(BeauvoirOtherAction.ConfirmShiftToNormRepetition);

    public static BeauvoirOtherState Create(string instanceId) => CreateAt(instanceId, 3, CompletionEdgeId, fixedMode: false);

    public static BeauvoirOtherState CreateAt(string instanceId, int actIndex, string edgeId, bool fixedMode) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId, FixedMode = fixedMode };

    public static BeauvoirOtherState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = CompletionEdgeId,
        FixedMode = true,
        Stage = BeauvoirOtherStage.RedesignedAct2A,
        PendingAction = BeauvoirOtherAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public static BeauvoirOtherState CreateRedesignedAct3(string instanceId, bool fromWollstonecraftOrSartre = false) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        EdgeId = CompletionEdgeId,
        FixedMode = true,
        FromWollstonecraftOrSartre = fromWollstonecraftOrSartre,
        Stage = BeauvoirOtherStage.RedesignedA,
        PendingAction = BeauvoirOtherAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        if (ActIndex is < 2 or > 3) ActIndex = 3;
        ConfirmedActions ??= [];
    }
    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is < 2 or > 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != BeauvoirOtherAction.None
                || PendingAction != BeauvoirOtherAction.None
                    && !BeauvoirOtherFlow.Options(Stage).Contains(PendingAction))
                return false;
            BeauvoirOtherState redesignedReplay = ActIndex == 2
                ? CreateRedesignedAct2(InstanceId)
                : CreateRedesignedAct3(InstanceId, FromWollstonecraftOrSartre);
            foreach (BeauvoirOtherAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !BeauvoirOtherFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                BeauvoirOtherFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Judgment)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != BeauvoirOtherAction.None
            || PendingAction != BeauvoirOtherAction.None
                && !BeauvoirOtherFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId, FixedMode);
        foreach (BeauvoirOtherAction action in ConfirmedActions)
        {
            if (replay.Closed || !BeauvoirOtherFlow.Options(replay.Stage).Contains(action)) return false;
            BeauvoirOtherFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Judgment == replay.Judgment && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class BeauvoirOtherFlow
{
    public static IReadOnlyList<BeauvoirOtherAction> Options(BeauvoirOtherStage stage) => stage switch
    {
        BeauvoirOtherStage.Invitation => [BeauvoirOtherAction.HearTestimony, BeauvoirOtherAction.KeepWollstonecraft],
        BeauvoirOtherStage.Testimony => [BeauvoirOtherAction.RecognizeSubject, BeauvoirOtherAction.RecordAmbiguity],
        BeauvoirOtherStage.ResultSubject or BeauvoirOtherStage.ResultAmbiguity or BeauvoirOtherStage.ResultKept =>
            [BeauvoirOtherAction.Leave],
        BeauvoirOtherStage.RedesignedA =>
            [BeauvoirOtherAction.ChooseRefitArmor, BeauvoirOtherAction.ChooseRecordDualCondition, BeauvoirOtherAction.ChooseRejectRefit],
        BeauvoirOtherStage.RedesignedB =>
            [BeauvoirOtherAction.ConfirmRecordSubjectSituation, BeauvoirOtherAction.ConfirmFarewellFromSubject],
        BeauvoirOtherStage.RedesignedC =>
            [BeauvoirOtherAction.ConfirmRecordAmbiguity],
        BeauvoirOtherStage.RedesignedD =>
            [BeauvoirOtherAction.ConfirmFarewell],
        BeauvoirOtherStage.RedesignedAct2A =>
            [BeauvoirOtherAction.ChooseAuditRollCall, BeauvoirOtherAction.ChooseRefitAmbiguityAct2, BeauvoirOtherAction.ChooseRejectRefitAct2],
        BeauvoirOtherStage.RedesignedAct2B =>
            [BeauvoirOtherAction.ConfirmShiftToNormRepetition, BeauvoirOtherAction.ConfirmAct2FarewellFromB],
        BeauvoirOtherStage.RedesignedAct2C =>
            [BeauvoirOtherAction.ConfirmAct2RecordAmbiguity],
        BeauvoirOtherStage.RedesignedAct2D =>
            [BeauvoirOtherAction.ConfirmAct2FarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(BeauvoirOtherState state, BeauvoirOtherAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != BeauvoirOtherAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(BeauvoirOtherState state, BeauvoirOtherAction action)
    {
        switch (action)
        {
            case BeauvoirOtherAction.HearTestimony: state.Stage = BeauvoirOtherStage.Testimony; break;
            case BeauvoirOtherAction.RecognizeSubject:
                state.Judgment = BeauvoirJudgment.Subject; state.EdgeCommitted = true;
                state.Stage = BeauvoirOtherStage.ResultSubject; break;
            case BeauvoirOtherAction.RecordAmbiguity:
                state.Judgment = BeauvoirJudgment.Ambiguity; state.EdgeCommitted = true;
                state.Stage = BeauvoirOtherStage.ResultAmbiguity; break;
            case BeauvoirOtherAction.KeepWollstonecraft:
                state.FixedDeclined = true; state.Stage = BeauvoirOtherStage.ResultKept; break;
            case BeauvoirOtherAction.Leave: state.Closed = true; break;
            case BeauvoirOtherAction.ChooseRefitArmor:
                state.Stage = BeauvoirOtherStage.RedesignedB; break;
            case BeauvoirOtherAction.ChooseRecordDualCondition:
                state.Stage = BeauvoirOtherStage.RedesignedC; break;
            case BeauvoirOtherAction.ChooseRejectRefit:
                state.Stage = BeauvoirOtherStage.RedesignedD; break;
            case BeauvoirOtherAction.ConfirmRecordSubjectSituation:
                state.Judgment = BeauvoirJudgment.Subject;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case BeauvoirOtherAction.ConfirmFarewellFromSubject:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case BeauvoirOtherAction.ConfirmRecordAmbiguity:
                state.Judgment = BeauvoirJudgment.Ambiguity;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case BeauvoirOtherAction.ConfirmFarewell:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case BeauvoirOtherAction.ChooseAuditRollCall:
                state.Stage = BeauvoirOtherStage.RedesignedAct2B;
                break;
            case BeauvoirOtherAction.ChooseRefitAmbiguityAct2:
                state.Stage = BeauvoirOtherStage.RedesignedAct2C;
                break;
            case BeauvoirOtherAction.ChooseRejectRefitAct2:
                state.Stage = BeauvoirOtherStage.RedesignedAct2D;
                break;
            case BeauvoirOtherAction.ConfirmShiftToNormRepetition:
                state.Judgment = BeauvoirJudgment.Subject;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case BeauvoirOtherAction.ConfirmAct2RecordAmbiguity:
                state.Judgment = BeauvoirJudgment.Ambiguity;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case BeauvoirOtherAction.ConfirmAct2FarewellFromB:
            case BeauvoirOtherAction.ConfirmAct2FarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = BeauvoirOtherAction.None;
    }

    public static bool TryCommitPending(BeauvoirOtherState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == BeauvoirOtherAction.None) return false;
        BeauvoirOtherAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is BeauvoirOtherAction.ConfirmRecordSubjectSituation
                or BeauvoirOtherAction.ConfirmRecordAmbiguity
                or BeauvoirOtherAction.ConfirmShiftToNormRepetition
                or BeauvoirOtherAction.ConfirmAct2RecordAmbiguity)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action is BeauvoirOtherAction.ConfirmFarewellFromSubject
                or BeauvoirOtherAction.ConfirmFarewell
                or BeauvoirOtherAction.ConfirmAct2FarewellFromB
                or BeauvoirOtherAction.ConfirmAct2FarewellFromD)
            {
                int declinedAct = state.ActIndex == 2 ? 2 : 3;
                if (!journey.DeclinedFixedActs.Contains(declinedAct))
                    graph.TryDecline(journey, "Fixed", declinedAct);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is BeauvoirOtherAction.RecognizeSubject or BeauvoirOtherAction.RecordAmbiguity;
        bool declines = action == BeauvoirOtherAction.KeepWollstonecraft;
        int fixedAct = state.FixedMode && state.ActIndex is 2 or 3 ? state.ActIndex : 3;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(fixedAct)
            && !graph.TryDecline(journey, "Fixed", fixedAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(BeauvoirOtherState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (state.FixedMode)
        {
            bool source = journey.CurrentNodeId is BeauvoirOtherState.SourceNodeId
                or BeauvoirOtherState.SartreSourceNodeId or BeauvoirOtherState.MerleauSourceNodeId;
            int expectedAct = state.ActIndex is 2 or 3 ? state.ActIndex : 3;
            bool declined = journey.DeclinedFixedActs.Contains(expectedAct);
            if (!state.EdgeCommitted && !declined)
                return (expectedAct == 2 ? journey.LastFixedAct == 2 : journey.LastFixedAct is 2 or 3)
                    && !adopted && source;
            if (state.EdgeCommitted)
                return adopted && journey.LastFixedAct == expectedAct
                    && journey.CurrentNodeId == BeauvoirOtherState.AdoptedNodeId;
            return !adopted && declined && journey.LastFixedAct == expectedAct && source;
        }
        if (!journey.CompletedEdgeIds.Contains(BeauvoirOtherState.RequiredEdgeId)) return false;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct >= 2 && !adopted && !journey.DeclinedFixedActs.Contains(3)
                && journey.CurrentNodeId == BeauvoirOtherState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == BeauvoirOtherState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == 3
            && journey.CurrentNodeId == BeauvoirOtherState.SourceNodeId
            && journey.DeclinedFixedActs.Contains(3);
    }

    public static string DescriptionKey(BeauvoirOtherState state) => state.Stage switch
    {
        BeauvoirOtherStage.Invitation => "INVITATION",
        BeauvoirOtherStage.Testimony => "TESTIMONY",
        BeauvoirOtherStage.ResultSubject => "RESULT_SUBJECT",
        BeauvoirOtherStage.ResultAmbiguity => "RESULT_AMBIGUITY",
        BeauvoirOtherStage.ResultKept => "RESULT_KEPT",
        BeauvoirOtherStage.RedesignedA => "REDESIGNED_A",
        BeauvoirOtherStage.RedesignedB => "REDESIGNED_B",
        BeauvoirOtherStage.RedesignedC => "REDESIGNED_C",
        BeauvoirOtherStage.RedesignedD => "REDESIGNED_D",
        BeauvoirOtherStage.RedesignedAct2A => "REDESIGNED_ACT2_A",
        BeauvoirOtherStage.RedesignedAct2B => "REDESIGNED_ACT2_B",
        BeauvoirOtherStage.RedesignedAct2C => "REDESIGNED_ACT2_C",
        BeauvoirOtherStage.RedesignedAct2D => "REDESIGNED_ACT2_D",
        _ => "INVITATION",
    };

    public static string StageKey(BeauvoirOtherStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(BeauvoirOtherAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
