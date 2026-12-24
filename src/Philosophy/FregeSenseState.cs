using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum FregeSenseStage
{
    Invitation,
    ResultSense,
    ResultScript,
    ResultKept,
    // Redesigned ENC-233 stages
    Act1Invitation,
    Act1Aligned,
    Act1Deferred,
    Act2Invitation,
    Act2SenseResult,
    Act2ScriptResult,
    Act2KeepResult,
}

internal enum FregeSenseAction
{
    None,
    SenseAndReference,
    ConceptScript,
    KeepAristotle,
    Leave,
    // Redesigned ENC-233 actions
    Act1Align,
    Act1Defer,
    ConfirmAct1Align,
    DeclineAct1Frege,
    ConfirmAct1Defer,
    Act2Sense,
    Act2Script,
    Act2Keep,
    ConfirmAct2Sense,
    LeaveAct2B,
    ConfirmAct2Script,
    LeaveAct2C,
    LeaveAct2D,
}

internal enum FregeSenseStandard { None, Sense, Script, Aristotelian }

internal sealed class FregeSenseState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "ARISTOTLE__LANGUAGE_AND_MEANING__CORE";
    public const string AdoptedNodeId = "GOTTLOB_FREGE__LANGUAGE_AND_MEANING__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_077";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool IsRedesigned { get; set; }
    public FregeSenseStage Stage { get; set; }
    public FregeSenseAction PendingAction { get; set; }
    public List<FregeSenseAction> ConfirmedActions { get; set; } = [];
    public FregeSenseStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    [JsonIgnore]
    public bool Adopted => IsRedesigned && (
        ConfirmedActions.Contains(FregeSenseAction.ConfirmAct1Align)
        || ConfirmedActions.Contains(FregeSenseAction.ConfirmAct2Sense)
        || ConfirmedActions.Contains(FregeSenseAction.ConfirmAct2Script));

    [JsonIgnore]
    public bool GrantsTwinStarTag => IsRedesigned && (
        ConfirmedActions.Contains(FregeSenseAction.ConfirmAct1Align)
        || ConfirmedActions.Contains(FregeSenseAction.ConfirmAct2Sense));

    public static FregeSenseState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static FregeSenseState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static FregeSenseState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        Stage = actIndex == 1 ? FregeSenseStage.Act1Invitation : FregeSenseStage.Act2Invitation,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != FregeSenseAction.None
            || PendingAction != FregeSenseAction.None
                && !FregeSenseFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = IsRedesigned
            ? CreateRedesignedAt(InstanceId, ActIndex)
            : CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (FregeSenseAction action in ConfirmedActions)
        {
            if (replay.Closed || !FregeSenseFlow.Options(replay.Stage).Contains(action)) return false;
            FregeSenseFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class FregeSenseFlow
{
    public static IReadOnlyList<FregeSenseAction> Options(FregeSenseStage stage) => stage switch
    {
        // Legacy
        FregeSenseStage.Invitation =>
            [FregeSenseAction.SenseAndReference, FregeSenseAction.ConceptScript,
                FregeSenseAction.KeepAristotle],
        FregeSenseStage.ResultSense or FregeSenseStage.ResultScript
            or FregeSenseStage.ResultKept => [FregeSenseAction.Leave],
        // Redesigned Act 1 ?
        FregeSenseStage.Act1Invitation =>
            [FregeSenseAction.Act1Align, FregeSenseAction.Act1Defer],
        FregeSenseStage.Act1Aligned =>
            [FregeSenseAction.ConfirmAct1Align, FregeSenseAction.DeclineAct1Frege],
        FregeSenseStage.Act1Deferred =>
            [FregeSenseAction.ConfirmAct1Defer],
        // Redesigned Act 2 fixed
        FregeSenseStage.Act2Invitation =>
            [FregeSenseAction.Act2Sense, FregeSenseAction.Act2Script, FregeSenseAction.Act2Keep],
        FregeSenseStage.Act2SenseResult =>
            [FregeSenseAction.ConfirmAct2Sense, FregeSenseAction.LeaveAct2B],
        FregeSenseStage.Act2ScriptResult =>
            [FregeSenseAction.ConfirmAct2Script, FregeSenseAction.LeaveAct2C],
        FregeSenseStage.Act2KeepResult =>
            [FregeSenseAction.LeaveAct2D],
        _ => [],
    };

    public static bool TryPrepare(FregeSenseState state, FregeSenseAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != FregeSenseAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(FregeSenseState state, FregeSenseAction action)
    {
        switch (action)
        {
            case FregeSenseAction.SenseAndReference:
                state.Standard = FregeSenseStandard.Sense;
                state.EdgeCommitted = true;
                state.Stage = FregeSenseStage.ResultSense;
                break;
            case FregeSenseAction.ConceptScript:
                state.Standard = FregeSenseStandard.Script;
                state.EdgeCommitted = true;
                state.Stage = FregeSenseStage.ResultScript;
                break;
            case FregeSenseAction.KeepAristotle:
                state.Standard = FregeSenseStandard.Aristotelian;
                state.FixedDeclined = true;
                state.Stage = FregeSenseStage.ResultKept;
                break;
            case FregeSenseAction.Leave:
                state.Closed = true;
                break;
            // Redesigned Act 1
            case FregeSenseAction.Act1Align:
                state.Stage = FregeSenseStage.Act1Aligned;
                break;
            case FregeSenseAction.Act1Defer:
                state.Stage = FregeSenseStage.Act1Deferred;
                break;
            case FregeSenseAction.ConfirmAct1Align:
                state.Standard = FregeSenseStandard.Sense;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FregeSenseAction.DeclineAct1Frege:
            case FregeSenseAction.ConfirmAct1Defer:
                state.Standard = FregeSenseStandard.Aristotelian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            // Redesigned Act 2
            case FregeSenseAction.Act2Sense:
                state.Stage = FregeSenseStage.Act2SenseResult;
                break;
            case FregeSenseAction.Act2Script:
                state.Stage = FregeSenseStage.Act2ScriptResult;
                break;
            case FregeSenseAction.Act2Keep:
                state.Stage = FregeSenseStage.Act2KeepResult;
                break;
            case FregeSenseAction.ConfirmAct2Sense:
                state.Standard = FregeSenseStandard.Sense;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FregeSenseAction.ConfirmAct2Script:
                state.Standard = FregeSenseStandard.Script;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FregeSenseAction.LeaveAct2B:
            case FregeSenseAction.LeaveAct2C:
            case FregeSenseAction.LeaveAct2D:
                state.Standard = FregeSenseStandard.Aristotelian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = FregeSenseAction.None;
    }

    public static bool TryCommitPending(FregeSenseState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == FregeSenseAction.None) return false;
        FregeSenseAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            if (!journey.SeenThinkerIds.Contains("GOTTLOB_FREGE"))
                journey.SeenThinkerIds.Add("GOTTLOB_FREGE");
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is FregeSenseAction.SenseAndReference or FregeSenseAction.ConceptScript;
        bool declines = action == FregeSenseAction.KeepAristotle;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(FregeSenseState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int declined = state.ActIndex;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == state.ActIndex && !adopted && !journey.DeclinedFixedActs.Contains(declined)
                && journey.CurrentNodeId == FregeSenseState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                && journey.CurrentNodeId == FregeSenseState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == state.ActIndex && journey.DeclinedFixedActs.Contains(declined)
            && journey.CurrentNodeId == FregeSenseState.SourceNodeId;
    }

    public static string DescriptionKey(FregeSenseState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(FregeSenseStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(FregeSenseAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
