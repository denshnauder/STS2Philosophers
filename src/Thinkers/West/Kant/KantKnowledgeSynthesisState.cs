using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum KantKnowledgeSynthesisStage
{
    Invitation,
    Evidence,
    ResultSynthetic,
    ResultLimit,
    ResultKept,
    // ENC-232 redesigned pages (Version == 2).
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}

internal enum KantKnowledgeSynthesisAction
{
    None,
    InspectHume,
    Synthesize,
    DrawLimit,
    KeepHume,
    Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseSynthesisLedger,
    ChooseValidBoundary,
    ChooseDiscardLedger,
    ConfirmSynthesisWeigh,
    ConfirmBoundaryUrgent,
    ConfirmFarewellRedesigned,
}

internal enum KantKnowledgeJudgment
{
    None,
    Synthetic,
    Limit,
}

internal sealed class KantKnowledgeSynthesisState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "DESCARTES__KNOWLEDGE_AND_DOUBT__CORE";
    public const string AdoptedNodeId = "IMMANUEL_KANT__KNOWLEDGE_AND_DOUBT__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_014";
    public const string CompletionEdgeId = "WESTERN_EDGE_015";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public KantKnowledgeSynthesisStage Stage { get; set; }
    public KantKnowledgeSynthesisAction PendingAction { get; set; }
    public List<KantKnowledgeSynthesisAction> ConfirmedActions { get; set; } = [];
    public bool EvidenceChecked { get; set; }
    public KantKnowledgeJudgment Judgment { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsGateRule => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(KantKnowledgeSynthesisAction.ConfirmSynthesisWeigh)
            || ConfirmedActions.Contains(KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent));

    [JsonIgnore]
    public KantCityGateRuleVariant GrantedRuleVariant =>
        ConfirmedActions is not null && ConfirmedActions.Contains(KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent)
            ? KantCityGateRuleVariant.Urgent
            : KantCityGateRuleVariant.Weigh;

    public static KantKnowledgeSynthesisState Create(string instanceId) => new() { InstanceId = instanceId };

    public static KantKnowledgeSynthesisState CreateRedesigned(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        Stage = KantKnowledgeSynthesisStage.RedesignedA,
        PendingAction = KantKnowledgeSynthesisAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != KantKnowledgeSynthesisAction.None
                || PendingAction != KantKnowledgeSynthesisAction.None
                    && !KantKnowledgeSynthesisFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesigned(InstanceId);
            foreach (KantKnowledgeSynthesisAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !KantKnowledgeSynthesisFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                KantKnowledgeSynthesisFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || !Enum.IsDefined(Judgment) || ConfirmedActions is null
            || ConfirmedActions.Count > 4 || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != KantKnowledgeSynthesisAction.None
            || PendingAction != KantKnowledgeSynthesisAction.None
                && !KantKnowledgeSynthesisFlow.Options(Stage).Contains(PendingAction)) return false;

        var replay = Create(InstanceId);
        foreach (KantKnowledgeSynthesisAction action in ConfirmedActions)
        {
            if (replay.Closed || !KantKnowledgeSynthesisFlow.Options(replay.Stage).Contains(action)) return false;
            KantKnowledgeSynthesisFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && EvidenceChecked == replay.EvidenceChecked
            && Judgment == replay.Judgment && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class KantKnowledgeSynthesisFlow
{
    public static IReadOnlyList<KantKnowledgeSynthesisAction> Options(KantKnowledgeSynthesisStage stage) => stage switch
    {
        KantKnowledgeSynthesisStage.Invitation =>
            [KantKnowledgeSynthesisAction.InspectHume, KantKnowledgeSynthesisAction.KeepHume],
        KantKnowledgeSynthesisStage.Evidence =>
            [KantKnowledgeSynthesisAction.Synthesize, KantKnowledgeSynthesisAction.DrawLimit],
        KantKnowledgeSynthesisStage.ResultSynthetic or KantKnowledgeSynthesisStage.ResultLimit
            or KantKnowledgeSynthesisStage.ResultKept => [KantKnowledgeSynthesisAction.Leave],
        KantKnowledgeSynthesisStage.RedesignedA =>
            [KantKnowledgeSynthesisAction.ChooseSynthesisLedger, KantKnowledgeSynthesisAction.ChooseValidBoundary, KantKnowledgeSynthesisAction.ChooseDiscardLedger],
        KantKnowledgeSynthesisStage.RedesignedB =>
            [KantKnowledgeSynthesisAction.ConfirmSynthesisWeigh],
        KantKnowledgeSynthesisStage.RedesignedC =>
            [KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent],
        KantKnowledgeSynthesisStage.RedesignedD =>
            [KantKnowledgeSynthesisAction.ConfirmFarewellRedesigned],
        _ => [],
    };

    public static bool TryPrepare(KantKnowledgeSynthesisState state, KantKnowledgeSynthesisAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != KantKnowledgeSynthesisAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(KantKnowledgeSynthesisState state, KantKnowledgeSynthesisAction action)
    {
        switch (action)
        {
            case KantKnowledgeSynthesisAction.InspectHume:
                state.EvidenceChecked = true;
                state.Stage = KantKnowledgeSynthesisStage.Evidence;
                break;
            case KantKnowledgeSynthesisAction.Synthesize:
                state.Judgment = KantKnowledgeJudgment.Synthetic;
                state.EdgeCommitted = true;
                state.Stage = KantKnowledgeSynthesisStage.ResultSynthetic;
                break;
            case KantKnowledgeSynthesisAction.DrawLimit:
                state.Judgment = KantKnowledgeJudgment.Limit;
                state.EdgeCommitted = true;
                state.Stage = KantKnowledgeSynthesisStage.ResultLimit;
                break;
            case KantKnowledgeSynthesisAction.ChooseSynthesisLedger:
                state.Stage = KantKnowledgeSynthesisStage.RedesignedB;
                break;
            case KantKnowledgeSynthesisAction.ChooseValidBoundary:
                state.Stage = KantKnowledgeSynthesisStage.RedesignedC;
                break;
            case KantKnowledgeSynthesisAction.ChooseDiscardLedger:
                state.Stage = KantKnowledgeSynthesisStage.RedesignedD;
                break;
            case KantKnowledgeSynthesisAction.ConfirmSynthesisWeigh:
                state.Judgment = KantKnowledgeJudgment.Synthetic;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent:
                state.Judgment = KantKnowledgeJudgment.Limit;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case KantKnowledgeSynthesisAction.ConfirmFarewellRedesigned:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case KantKnowledgeSynthesisAction.KeepHume:
                state.FixedDeclined = true;
                state.Stage = KantKnowledgeSynthesisStage.ResultKept;
                break;
            case KantKnowledgeSynthesisAction.Leave:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = KantKnowledgeSynthesisAction.None;
    }

    public static bool TryCommitPending(KantKnowledgeSynthesisState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == KantKnowledgeSynthesisAction.None)
            return false;
        KantKnowledgeSynthesisAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is KantKnowledgeSynthesisAction.ConfirmSynthesisWeigh or KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent)
            {
                if (!journey.CompletedEdgeIds.Contains(KantKnowledgeSynthesisState.CompletionEdgeId))
                    graph.TryApply(journey, KantKnowledgeSynthesisState.CompletionEdgeId);
            }
            else if (action == KantKnowledgeSynthesisAction.ConfirmFarewellRedesigned)
            {
                if (!journey.DeclinedFixedActs.Contains(3))
                    graph.TryDecline(journey, "Fixed", 3);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is KantKnowledgeSynthesisAction.Synthesize or KantKnowledgeSynthesisAction.DrawLimit;
        bool declines = action == KantKnowledgeSynthesisAction.KeepHume;
        if (adopts && !journey.CompletedEdgeIds.Contains(KantKnowledgeSynthesisState.CompletionEdgeId)
            && !graph.TryApply(journey, KantKnowledgeSynthesisState.CompletionEdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(3)
            && !graph.TryDecline(journey, "Fixed", 3)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(KantKnowledgeSynthesisState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (!journey.CompletedEdgeIds.Contains(KantKnowledgeSynthesisState.RequiredEdgeId)
            || !journey.ResolvedQuestionActs.Contains(2)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(KantKnowledgeSynthesisState.CompletionEdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct is 2 or 3 && !adopted
                && !journey.DeclinedFixedActs.Contains(3)
                && journey.CurrentNodeId == KantKnowledgeSynthesisState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == KantKnowledgeSynthesisState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == 3
            && journey.CurrentNodeId == KantKnowledgeSynthesisState.SourceNodeId
            && journey.DeclinedFixedActs.Contains(3);
    }

    public static string DescriptionKey(KantKnowledgeSynthesisState state) => state.Stage switch
    {
        KantKnowledgeSynthesisStage.Invitation => "INVITATION",
        KantKnowledgeSynthesisStage.Evidence => "EVIDENCE",
        KantKnowledgeSynthesisStage.ResultSynthetic => "RESULT_SYNTHETIC",
        KantKnowledgeSynthesisStage.ResultLimit => "RESULT_LIMIT",
        KantKnowledgeSynthesisStage.ResultKept => "RESULT_KEPT",
        KantKnowledgeSynthesisStage.RedesignedA => "REDESIGNED_A",
        KantKnowledgeSynthesisStage.RedesignedB => "REDESIGNED_B",
        KantKnowledgeSynthesisStage.RedesignedC => "REDESIGNED_C",
        KantKnowledgeSynthesisStage.RedesignedD => "REDESIGNED_D",
        _ => "INVITATION",
    };

    public static string StageKey(KantKnowledgeSynthesisStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(KantKnowledgeSynthesisAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
