using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum HumeInductionStage
{
    Invitation, Test, ResultRepair, ResultKeep, ResultRisk, ResultKept,
    // ENC-232 redesigned pages (Version == 3).
    Act2FixedA,
    Act2FixedB,
    Act2FixedC,
    Act2FixedD,
    Act3FixedA,
    Act3FixedB,
    Act3FixedC,
    Act3FixedD,
}

internal enum HumeInductionAction
{
    None, TestOnce, BuyPass, RepairFirst, KeepPrediction, RetractNecessity, KeepLocke, Leave,
    // ENC-232 redesigned actions (Version == 3).
    ChooseAct2KnowledgeCondition,
    ChooseAct2AppearanceCondition,
    ChooseAct2BlindDispatch,
    ConfirmAct2KnowledgeCondition,
    ConfirmAct2AppearanceCondition,
    ConfirmAct2Farewell,
    ChooseAct3LimitedInference,
    ChooseAct3EmpiricalBoundary,
    ChooseAct3NecessityOrder,
    ConfirmAct3LimitedInference,
    ConfirmAct3EmpiricalBoundary,
    ConfirmAct3Farewell,
}

internal enum HumeBasis { None, Tested, Habit }

internal sealed class HumeInductionState : IJsonOnDeserialized, IEventGoldCostState
{
    public const int CurrentVersion = 2;
    public const int RedesignedVersion = 3;
    public const string SourceNodeId = "JOHN_LOCKE__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "DAVID_HUME__SELF_AND_OTHER__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_026";
    public const string CompletionEdgeId = "WESTERN_EDGE_027";
    public const string SecondActEdgeId = "WESTERN_EDGE_093";

    public int ActIndex { get; set; } = 2;

    public const string ReleasedActThreeEdgeId = "WESTERN_EDGE_201";
    public string EdgeId { get; set; } = string.Empty;
    public string CompletionEdgeIdFor => string.IsNullOrEmpty(EdgeId)
        ? (ActIndex == 2 ? SecondActEdgeId : CompletionEdgeId) : EdgeId;
    public const decimal RepairFirstGoldCost = 75m;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public HumeInductionStage Stage { get; set; }
    public HumeInductionAction PendingAction { get; set; }
    public List<HumeInductionAction> ConfirmedActions { get; set; } = [];
    public HumeBasis Basis { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool CostAttempted { get; set; }
    public bool CostPaid { get; set; }
    public decimal CostGoldBefore { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;
    public decimal CostGoldAfter { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsHumeLedger => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(HumeInductionAction.ConfirmAct2KnowledgeCondition)
            || ConfirmedActions.Contains(HumeInductionAction.ConfirmAct2AppearanceCondition)
            || ConfirmedActions.Contains(HumeInductionAction.ConfirmAct3LimitedInference)
            || ConfirmedActions.Contains(HumeInductionAction.ConfirmAct3EmpiricalBoundary));

    [JsonIgnore]
    public HumeRouteLedgerVariant GrantedLedgerVariant =>
        ConfirmedActions is not null && ConfirmedActions.Contains(HumeInductionAction.ConfirmAct2AppearanceCondition)
            ? HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock
            : ConfirmedActions is not null && ConfirmedActions.Contains(HumeInductionAction.ConfirmAct3EmpiricalBoundary)
                ? HumeRouteLedgerVariant.EmpiricalBoundary
                : HumeRouteLedgerVariant.LimitedInference;

    [JsonIgnore]
    public bool OpensKantKnowledge => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null && ConfirmedActions.Contains(HumeInductionAction.ConfirmAct2KnowledgeCondition);

    [JsonIgnore]
    public bool OpensHusserlAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null && ConfirmedActions.Contains(HumeInductionAction.ConfirmAct2AppearanceCondition);

    public decimal Cost => !IsRedesigned && Stage == HumeInductionStage.ResultRepair ? RepairFirstGoldCost : 0m;

    public static HumeInductionState Create(string instanceId) => new() { InstanceId = instanceId };

    public static HumeInductionState CreateAt(string instanceId, int actIndex) =>
        new() { InstanceId = instanceId, ActIndex = actIndex };

    public static HumeInductionState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex == 2 ? 2 : 3,
        Stage = actIndex == 2 ? HumeInductionStage.Act2FixedA : HumeInductionStage.Act3FixedA,
        PendingAction = HumeInductionAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        if (Version < CurrentVersion)
        {
            if (Stage == HumeInductionStage.ResultRepair)
            {
                CostAttempted = true;
                CostPaid = true;
            }
            CostGoldBefore = EventGoldCostProtocol.NoGoldSnapshot;
            CostGoldAfter = EventGoldCostProtocol.NoGoldSnapshot;
            Version = CurrentVersion;
        }
        EdgeId ??= string.Empty;
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is not (2 or 3)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != HumeInductionAction.None
                || PendingAction != HumeInductionAction.None
                    && !HumeInductionFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (HumeInductionAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !HumeInductionFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                HumeInductionFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }

        if (Version != CurrentVersion || ActIndex is not (2 or 3)
            || !string.IsNullOrEmpty(EdgeId) && (ActIndex == 2
                ? EdgeId is not (CompletionEdgeId or SecondActEdgeId)
                : EdgeId is not (CompletionEdgeId or ReleasedActThreeEdgeId))
            || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Basis)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != HumeInductionAction.None
            || PendingAction != HumeInductionAction.None
                && !HumeInductionFlow.Options(Stage).Contains(PendingAction)) return false;

        var replay = Create(InstanceId);
        foreach (HumeInductionAction action in ConfirmedActions)
        {
            if (replay.Closed || !HumeInductionFlow.Options(replay.Stage).Contains(action)) return false;
            HumeInductionFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Basis == replay.Basis && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class HumeInductionFlow
{
    public static IReadOnlyList<HumeInductionAction> Options(HumeInductionStage stage) => stage switch
    {
        // Legacy Version 2
        HumeInductionStage.Invitation => [HumeInductionAction.TestOnce, HumeInductionAction.BuyPass, HumeInductionAction.KeepLocke],
        HumeInductionStage.Test => [HumeInductionAction.RepairFirst, HumeInductionAction.KeepPrediction, HumeInductionAction.RetractNecessity],
        HumeInductionStage.ResultRepair or HumeInductionStage.ResultKeep or HumeInductionStage.ResultRisk or HumeInductionStage.ResultKept =>
            [HumeInductionAction.Leave],
        // Redesigned Version 3 (ENC-232)
        HumeInductionStage.Act2FixedA =>
            [HumeInductionAction.ChooseAct2KnowledgeCondition, HumeInductionAction.ChooseAct2AppearanceCondition, HumeInductionAction.ChooseAct2BlindDispatch],
        HumeInductionStage.Act2FixedB =>
            [HumeInductionAction.ConfirmAct2KnowledgeCondition],
        HumeInductionStage.Act2FixedC =>
            [HumeInductionAction.ConfirmAct2AppearanceCondition],
        HumeInductionStage.Act2FixedD =>
            [HumeInductionAction.ConfirmAct2Farewell],
        HumeInductionStage.Act3FixedA =>
            [HumeInductionAction.ChooseAct3LimitedInference, HumeInductionAction.ChooseAct3EmpiricalBoundary, HumeInductionAction.ChooseAct3NecessityOrder],
        HumeInductionStage.Act3FixedB =>
            [HumeInductionAction.ConfirmAct3LimitedInference, HumeInductionAction.ConfirmAct3Farewell],
        HumeInductionStage.Act3FixedC =>
            [HumeInductionAction.ConfirmAct3EmpiricalBoundary],
        HumeInductionStage.Act3FixedD =>
            [HumeInductionAction.ConfirmAct3Farewell],
        _ => [],
    };

    public static bool TryPrepare(HumeInductionState state, HumeInductionAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != HumeInductionAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(HumeInductionState state, HumeInductionAction action)
    {
        switch (action)
        {
            // Legacy Version 2
            case HumeInductionAction.TestOnce: state.Basis = HumeBasis.Tested; state.Stage = HumeInductionStage.Test; break;
            case HumeInductionAction.BuyPass: state.Basis = HumeBasis.Habit; state.Stage = HumeInductionStage.ResultRisk; state.EdgeCommitted = true; break;
            case HumeInductionAction.RepairFirst: state.Stage = HumeInductionStage.ResultRepair; state.EdgeCommitted = true; break;
            case HumeInductionAction.KeepPrediction: state.Stage = HumeInductionStage.ResultKeep; state.EdgeCommitted = true; break;
            case HumeInductionAction.RetractNecessity: state.Stage = HumeInductionStage.ResultRisk; state.EdgeCommitted = true; break;
            case HumeInductionAction.KeepLocke: state.FixedDeclined = true; state.Stage = HumeInductionStage.ResultKept; break;
            case HumeInductionAction.Leave: state.Closed = true; break;

            // Redesigned Version 3 (ENC-232)
            case HumeInductionAction.ChooseAct2KnowledgeCondition: state.Stage = HumeInductionStage.Act2FixedB; break;
            case HumeInductionAction.ChooseAct2AppearanceCondition: state.Stage = HumeInductionStage.Act2FixedC; break;
            case HumeInductionAction.ChooseAct2BlindDispatch: state.Stage = HumeInductionStage.Act2FixedD; break;
            case HumeInductionAction.ConfirmAct2KnowledgeCondition:
            case HumeInductionAction.ConfirmAct2AppearanceCondition:
                state.EdgeCommitted = true; state.Closed = true; break;
            case HumeInductionAction.ConfirmAct2Farewell:
                state.FixedDeclined = true; state.Closed = true; break;
            case HumeInductionAction.ChooseAct3LimitedInference: state.Stage = HumeInductionStage.Act3FixedB; break;
            case HumeInductionAction.ChooseAct3EmpiricalBoundary: state.Stage = HumeInductionStage.Act3FixedC; break;
            case HumeInductionAction.ChooseAct3NecessityOrder: state.Stage = HumeInductionStage.Act3FixedD; break;
            case HumeInductionAction.ConfirmAct3LimitedInference:
            case HumeInductionAction.ConfirmAct3EmpiricalBoundary:
                state.EdgeCommitted = true; state.Closed = true; break;
            case HumeInductionAction.ConfirmAct3Farewell:
                state.FixedDeclined = true; state.Closed = true; break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = HumeInductionAction.None;
    }

    public static bool TryCommitPending(HumeInductionState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == HumeInductionAction.None) return false;
        HumeInductionAction action = state.PendingAction;

        if (state.IsRedesigned)
        {
            if (action is HumeInductionAction.ConfirmAct2KnowledgeCondition
                or HumeInductionAction.ConfirmAct2AppearanceCondition
                or HumeInductionAction.ConfirmAct3LimitedInference
                or HumeInductionAction.ConfirmAct3EmpiricalBoundary)
            {
                if (!journey.CompletedEdgeIds.Contains(state.CompletionEdgeIdFor))
                    graph.TryApply(journey, state.CompletionEdgeIdFor);
            }
            else if (action is HumeInductionAction.ConfirmAct2Farewell or HumeInductionAction.ConfirmAct3Farewell)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex))
                    graph.TryDecline(journey, "Fixed", state.ActIndex);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }

        bool adopts = action is HumeInductionAction.BuyPass or HumeInductionAction.RepairFirst
            or HumeInductionAction.KeepPrediction or HumeInductionAction.RetractNecessity;
        bool declines = action == HumeInductionAction.KeepLocke;
        string edgeId = state.CompletionEdgeIdFor;
        if (adopts && !journey.CompletedEdgeIds.Contains(edgeId) && !graph.TryApply(journey, edgeId))
            return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex))
            return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(HumeInductionState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;

        int act = state.ActIndex;
        string edgeId = state.CompletionEdgeIdFor;
        bool adopted = journey.CompletedEdgeIds.Contains(edgeId);
        bool hasPredecessor = journey.CompletedEdgeIds.Contains(HumeInductionState.RequiredEdgeId)
            || journey.CompletedEdgeIds.Contains(HumeInductionState.SecondActEdgeId)
            || journey.CompletedEdgeIds.Contains(LockeCargoIdentityState.SecondActEdgeId);
        if (!hasPredecessor) return false;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return !adopted && !journey.DeclinedFixedActs.Contains(act)
                && journey.CurrentNodeId == HumeInductionState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.CurrentNodeId == HumeInductionState.AdoptedNodeId;
        return !adopted && journey.DeclinedFixedActs.Contains(act)
            && journey.CurrentNodeId == HumeInductionState.SourceNodeId;
    }

    public static string DescriptionKey(HumeInductionState state) => state.Stage switch
    {
        HumeInductionStage.Act2FixedA => "ACT2_FIXED_A",
        HumeInductionStage.Act2FixedB => "ACT2_FIXED_B",
        HumeInductionStage.Act2FixedC => "ACT2_FIXED_C",
        HumeInductionStage.Act2FixedD => "ACT2_FIXED_D",
        HumeInductionStage.Act3FixedA => "ACT3_FIXED_A",
        HumeInductionStage.Act3FixedB => "ACT3_FIXED_B",
        HumeInductionStage.Act3FixedC => "ACT3_FIXED_C",
        HumeInductionStage.Act3FixedD => "ACT3_FIXED_D",
        HumeInductionStage.Invitation when state.ActIndex == 3 => "INVITATION_FIXED",
        HumeInductionStage.ResultKept when state.ActIndex == 3 => "RESULT_KEPT_FIXED",
        HumeInductionStage.Invitation => "INVITATION",
        HumeInductionStage.Test => "TEST",
        HumeInductionStage.ResultRepair => "RESULT_REPAIR",
        HumeInductionStage.ResultKeep => "RESULT_KEEP",
        HumeInductionStage.ResultRisk => "RESULT_RISK",
        HumeInductionStage.ResultKept => "RESULT_KEPT",
        _ => "INVITATION",
    };

    public static string StageKey(HumeInductionStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(HumeInductionAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
