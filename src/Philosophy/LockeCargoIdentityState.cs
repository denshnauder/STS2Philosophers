using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum LockeCargoStage
{
    Invitation, Evidence, ResultMemory, ResultSealed, ResultDuty, ResultKept,
    // ENC-232 redesigned pages (Version == 3).
    Act1QuestionA,
    Act1QuestionB,
    Act1QuestionC,
    Act2FixedA,
    Act2FixedB,
    Act2FixedC,
    Act2FixedD,
}

internal enum LockeCargoAction
{
    None, CheckMemory, CheckSignature, CheckMark, ReturnByMemory, SealAndWitness, ConfirmDutyOnly, KeepDescartes, Leave, InspectScreen,
    // ENC-232 redesigned actions (Version == 3).
    ChooseAct1CarveMarks,
    ChooseAct1Decline,
    ConfirmAct1CarveMarks,
    ConfirmAct1Decline,
    ChooseAct2WitnessMemory,
    ChooseAct2ContinuousSignature,
    ChooseAct2ReturnUnclaimed,
    ConfirmAct2WitnessMemory,
    ConfirmAct2ContinuousSignature,
    ConfirmAct2Farewell,
}

internal enum LockeEvidence { None, Memory, Signature, Mark }
internal enum LockeJudgment { None, Identity, Custody }

internal sealed class LockeCargoIdentityState : IJsonOnDeserialized
{
    public const int CurrentVersion = 2;
    public const int RedesignedVersion = 3;
    public const string SourceNodeId = "DESCARTES__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "JOHN_LOCKE__SELF_AND_OTHER__CORE";
    public const string EdgeId = "WESTERN_EDGE_026";
    public const string SecondActEdgeId = "WESTERN_EDGE_091";

    /// <summary>The act this instance was presented in; one means the act-one question.</summary>
    public int ActIndex { get; set; } = 1;

    public string CompletionEdgeId => ActIndex == 2 ? SecondActEdgeId : EdgeId;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public LockeCargoStage Stage { get; set; }
    public LockeCargoAction PendingAction { get; set; }
    public List<LockeCargoAction> ConfirmedActions { get; set; } = [];
    public LockeEvidence Evidence { get; set; }
    public LockeJudgment Judgment { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool QuestionDeclined { get; set; }
    public bool Inspecting { get; set; }
    public BerkeleyPerceivedMarkState? Berkeley { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsLedger => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(LockeCargoAction.ConfirmAct1CarveMarks)
            || ConfirmedActions.Contains(LockeCargoAction.ConfirmAct2WitnessMemory)
            || ConfirmedActions.Contains(LockeCargoAction.ConfirmAct2ContinuousSignature));

    [JsonIgnore]
    public LockeCargoLedgerVariant GrantedLedgerVariant =>
        ConfirmedActions is not null && ConfirmedActions.Contains(LockeCargoAction.ConfirmAct2ContinuousSignature)
            ? LockeCargoLedgerVariant.ContinuousSignature
            : LockeCargoLedgerVariant.WitnessMemory;

    public static LockeCargoIdentityState Create(string instanceId) => CreateAt(instanceId, 1);

    public static LockeCargoIdentityState CreateAt(string instanceId, int actIndex) => new()
    {
        InstanceId = instanceId,
        Berkeley = BerkeleyPerceivedMarkState.Create($"{instanceId}:BERKELEY"),
        ActIndex = actIndex,
    };

    public static LockeCargoIdentityState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex == 1 ? 1 : 2,
        Stage = actIndex == 1 ? LockeCargoStage.Act1QuestionA : LockeCargoStage.Act2FixedA,
        PendingAction = LockeCargoAction.None,
        ConfirmedActions = [],
        Berkeley = null,
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        if (Version == 1)
        {
            if (Berkeley is not null)
            {
                static LockeCargoAction Migrate(LockeCargoAction action) => (int)action switch
                {
                    8 => LockeCargoAction.InspectScreen,
                    9 => LockeCargoAction.Leave,
                    _ => action,
                };
                PendingAction = Migrate(PendingAction);
                if (ConfirmedActions is not null) ConfirmedActions = ConfirmedActions.Select(Migrate).ToList();
            }
            Version = CurrentVersion;
        }
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        Berkeley?.NormalizeAfterLoad();
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is not (1 or 2)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != LockeCargoAction.None
                || PendingAction != LockeCargoAction.None
                    && !LockeCargoIdentityFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (LockeCargoAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !LockeCargoIdentityFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                LockeCargoIdentityFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && QuestionDeclined == redesignedReplay.QuestionDeclined
                && Closed == redesignedReplay.Closed;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || !Enum.IsDefined(Evidence) || !Enum.IsDefined(Judgment)
            || ConfirmedActions is null || ConfirmedActions.Count > 5
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Inspecting && (Berkeley is null || Berkeley.Closed)
            || Berkeley is not null && !Berkeley.IsUsable()
            || Closed && PendingAction != LockeCargoAction.None
            || PendingAction != LockeCargoAction.None
                && !LockeCargoIdentityFlow.Options(Stage).Contains(PendingAction)) return false;

        var replay = Create(InstanceId);
        foreach (LockeCargoAction action in ConfirmedActions)
        {
            if (replay.Closed || !LockeCargoIdentityFlow.Options(replay.Stage).Contains(action)
                || action == LockeCargoAction.ReturnByMemory && replay.Evidence != LockeEvidence.Memory) return false;
            LockeCargoIdentityFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Evidence == replay.Evidence && Judgment == replay.Judgment
            && EdgeCommitted == replay.EdgeCommitted && QuestionDeclined == replay.QuestionDeclined
            && Closed == replay.Closed;
    }
}

internal static class LockeCargoIdentityFlow
{
    public static IReadOnlyList<LockeCargoAction> Options(LockeCargoStage stage) => stage switch
    {
        // Legacy Version 2
        LockeCargoStage.Invitation =>
            [LockeCargoAction.CheckMemory, LockeCargoAction.CheckSignature, LockeCargoAction.CheckMark, LockeCargoAction.KeepDescartes],
        LockeCargoStage.Evidence =>
            [LockeCargoAction.ReturnByMemory, LockeCargoAction.SealAndWitness, LockeCargoAction.ConfirmDutyOnly],
        LockeCargoStage.ResultMemory or LockeCargoStage.ResultSealed or LockeCargoStage.ResultDuty or LockeCargoStage.ResultKept =>
            [LockeCargoAction.InspectScreen, LockeCargoAction.Leave],
        // Redesigned Version 3 (ENC-232)
        LockeCargoStage.Act1QuestionA =>
            [LockeCargoAction.ChooseAct1CarveMarks, LockeCargoAction.ChooseAct1Decline],
        LockeCargoStage.Act1QuestionB =>
            [LockeCargoAction.ConfirmAct1CarveMarks],
        LockeCargoStage.Act1QuestionC =>
            [LockeCargoAction.ConfirmAct1Decline],
        LockeCargoStage.Act2FixedA =>
            [LockeCargoAction.ChooseAct2WitnessMemory, LockeCargoAction.ChooseAct2ContinuousSignature, LockeCargoAction.ChooseAct2ReturnUnclaimed],
        LockeCargoStage.Act2FixedB =>
            [LockeCargoAction.ConfirmAct2WitnessMemory],
        LockeCargoStage.Act2FixedC =>
            [LockeCargoAction.ConfirmAct2ContinuousSignature],
        LockeCargoStage.Act2FixedD =>
            [LockeCargoAction.ConfirmAct2Farewell],
        _ => [],
    };

    public static bool TryPrepare(LockeCargoIdentityState state, LockeCargoAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != LockeCargoAction.None
            || !Options(state.Stage).Contains(action)
            || !state.IsRedesigned && action == LockeCargoAction.ReturnByMemory && state.Evidence != LockeEvidence.Memory)
            return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(LockeCargoIdentityState state, LockeCargoAction action)
    {
        switch (action)
        {
            // Legacy Version 2
            case LockeCargoAction.CheckMemory: state.Evidence = LockeEvidence.Memory; state.Stage = LockeCargoStage.Evidence; break;
            case LockeCargoAction.CheckSignature: state.Evidence = LockeEvidence.Signature; state.Stage = LockeCargoStage.Evidence; break;
            case LockeCargoAction.CheckMark: state.Evidence = LockeEvidence.Mark; state.Stage = LockeCargoStage.Evidence; break;
            case LockeCargoAction.ReturnByMemory:
                state.Judgment = LockeJudgment.Identity; state.Stage = LockeCargoStage.ResultMemory; state.EdgeCommitted = true; break;
            case LockeCargoAction.SealAndWitness:
                state.Judgment = LockeJudgment.Identity; state.Stage = LockeCargoStage.ResultSealed; state.EdgeCommitted = true; break;
            case LockeCargoAction.ConfirmDutyOnly:
                state.Judgment = LockeJudgment.Custody; state.Stage = LockeCargoStage.ResultDuty; state.EdgeCommitted = true; break;
            case LockeCargoAction.KeepDescartes:
                state.QuestionDeclined = true; state.Stage = LockeCargoStage.ResultKept; break;
            case LockeCargoAction.InspectScreen:
                state.Inspecting = true; break;
            case LockeCargoAction.Leave:
                state.Closed = true; break;

            // Redesigned Version 3 (ENC-232)
            case LockeCargoAction.ChooseAct1CarveMarks:
                state.Stage = LockeCargoStage.Act1QuestionB; break;
            case LockeCargoAction.ChooseAct1Decline:
                state.Stage = LockeCargoStage.Act1QuestionC; break;
            case LockeCargoAction.ConfirmAct1CarveMarks:
                state.EdgeCommitted = true; state.Closed = true; break;
            case LockeCargoAction.ConfirmAct1Decline:
                state.QuestionDeclined = true; state.Closed = true; break;
            case LockeCargoAction.ChooseAct2WitnessMemory:
                state.Stage = LockeCargoStage.Act2FixedB; break;
            case LockeCargoAction.ChooseAct2ContinuousSignature:
                state.Stage = LockeCargoStage.Act2FixedC; break;
            case LockeCargoAction.ChooseAct2ReturnUnclaimed:
                state.Stage = LockeCargoStage.Act2FixedD; break;
            case LockeCargoAction.ConfirmAct2WitnessMemory:
            case LockeCargoAction.ConfirmAct2ContinuousSignature:
                state.EdgeCommitted = true; state.Closed = true; break;
            case LockeCargoAction.ConfirmAct2Farewell:
                state.QuestionDeclined = true; state.Closed = true; break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = LockeCargoAction.None;
    }

    public static bool TryApplyBerkeley(LockeCargoIdentityState state, BerkeleyMarkAction action)
    {
        if (!state.IsUsable() || !state.Inspecting || state.Berkeley is not { } berkeley
            || berkeley.Closed || !BerkeleyPerceivedMarkFlow.TryPrepare(berkeley, action)) return false;
        BerkeleyPerceivedMarkFlow.Apply(berkeley, action);
        if (berkeley.Closed) state.Inspecting = false;
        return state.IsUsable();
    }

    public static bool TryCommitPending(LockeCargoIdentityState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == LockeCargoAction.None) return false;
        LockeCargoAction action = state.PendingAction;

        if (state.IsRedesigned)
        {
            if (action is LockeCargoAction.ConfirmAct1CarveMarks
                or LockeCargoAction.ConfirmAct2WitnessMemory
                or LockeCargoAction.ConfirmAct2ContinuousSignature)
            {
                if (!journey.CompletedEdgeIds.Contains(state.CompletionEdgeId))
                    graph.TryApply(journey, state.CompletionEdgeId);
            }
            else if (action is LockeCargoAction.ConfirmAct1Decline or LockeCargoAction.ConfirmAct2Farewell)
            {
                if (!Refused(journey, state.ActIndex))
                    graph.TryDecline(journey, state.ActIndex == 1 ? "Question" : "Fixed", state.ActIndex);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }

        bool adopts = action is LockeCargoAction.ReturnByMemory or LockeCargoAction.SealAndWitness or LockeCargoAction.ConfirmDutyOnly;
        bool declines = action == LockeCargoAction.KeepDescartes;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.CompletionEdgeId)
            && !graph.TryApply(journey, state.CompletionEdgeId)) return false;
        if (declines && !Refused(journey, state.ActIndex)
            && !graph.TryDecline(journey, state.ActIndex == 1 ? "Question" : "Fixed", state.ActIndex))
            return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(LockeCargoIdentityState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;

        int act = state.ActIndex;
        bool adopted = journey.CompletedEdgeIds.Contains(state.CompletionEdgeId);
        int position = adopted && act > 1 ? Math.Min(3, act + 1) : act;
        if (!(journey.LastFixedAct == position
                || act == 2 && adopted && journey.LastFixedAct == 2
                || act == 2 && !adopted && !state.QuestionDeclined && journey.LastFixedAct == 1)) return false;
        bool asked = act == 1 && journey.ResolvedQuestionActs.Contains(1);
        bool named = act != 1 || asked;
        if (!state.EdgeCommitted && !state.QuestionDeclined)
            return !adopted && !asked && journey.CurrentNodeId == LockeCargoIdentityState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.QuestionDeclined && adopted && named
                && journey.CurrentNodeId == LockeCargoIdentityState.AdoptedNodeId;
        return !adopted && named && Refused(journey, act)
            && journey.CurrentNodeId == LockeCargoIdentityState.SourceNodeId;
    }

    private static bool Refused(WesternJourneyState journey, int act) => act == 1
        ? journey.ResolvedQuestionActs.Contains(1)
        : journey.DeclinedFixedActs.Contains(act);

    public static string DescriptionKey(LockeCargoIdentityState state) => state.Stage switch
    {
        LockeCargoStage.Act1QuestionA => "ACT1_QUESTION_A",
        LockeCargoStage.Act1QuestionB => "ACT1_QUESTION_B",
        LockeCargoStage.Act1QuestionC => "ACT1_QUESTION_C",
        LockeCargoStage.Act2FixedA => "ACT2_FIXED_A",
        LockeCargoStage.Act2FixedB => "ACT2_FIXED_B",
        LockeCargoStage.Act2FixedC => "ACT2_FIXED_C",
        LockeCargoStage.Act2FixedD => "ACT2_FIXED_D",
        LockeCargoStage.Invitation when state.ActIndex == 2 => "INVITATION_FIXED",
        LockeCargoStage.ResultKept when state.ActIndex == 2 => "RESULT_KEPT_FIXED",
        LockeCargoStage.Invitation => "INVITATION",
        LockeCargoStage.Evidence => state.Evidence switch
        {
            LockeEvidence.Memory => "EVIDENCE_MEMORY",
            LockeEvidence.Signature => "EVIDENCE_SIGNATURE",
            _ => "EVIDENCE_MARK",
        },
        LockeCargoStage.ResultMemory => "RESULT_MEMORY",
        LockeCargoStage.ResultSealed => "RESULT_SEALED",
        LockeCargoStage.ResultDuty => "RESULT_DUTY",
        LockeCargoStage.ResultKept => "RESULT_KEPT",
        _ => "INVITATION",
    };

    public static string StageKey(LockeCargoStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(LockeCargoAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
