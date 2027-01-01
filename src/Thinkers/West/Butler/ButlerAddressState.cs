using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum ButlerAddressStage
{
    Invitation, Ledger, ResultAmended, ResultAlternative, ResultKept,
    // ENC-232 redesigned pages (Version == 2).
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}
internal enum ButlerAddressAction
{
    None, ObserveLedger, AmendRegistry, AlternativeProcess, KeepLedger, Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseReprintNewColumns,
    ChooseSelfDeclaredProcess,
    ChooseKeepTwoColumns,
    ConfirmReregister,
    ConfirmFarewellFromReregister,
    ConfirmSelfDeclaredProcess,
    ConfirmFarewell,
}
internal enum ButlerAddressJudgment { None, Amended, Alternative, Kept }

// Saved state for Butler's scene. It records only what the player changed in
// public and what the newcomer chose to disclose; the run never stores anything
// about a real player's identity, and the excluded person is never the answer to
// a puzzle. The record says which act it belongs to so the same body can serve
// the act-three fixed room.
internal sealed class ButlerAddressState : IJsonOnDeserialized, IEventGoldCostState
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "SIMONE_DE_BEAUVOIR__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "JUDITH_BUTLER__SELF_AND_OTHER__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_193";
    public const string CompletionEdgeId = "WESTERN_EDGE_194";
    // The same room also closes the unconscious-and-norm line after Lacan.
    public const string LacanSourceNodeId = "JACQUES_LACAN__SELF_AND_OTHER__CORE";
    public const string LacanRequiredEdgeId = "WESTERN_EDGE_190";
    public const string LacanCompletionEdgeId = "WESTERN_EDGE_191";

    // Reprinting the sign-off table is the price of changing the procedure
    // instead of only explaining it to the person it excludes.
    public const decimal ReprintGoldCost = 15m;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 3;
    public ButlerAddressStage Stage { get; set; }
    public ButlerAddressAction PendingAction { get; set; }
    public List<ButlerAddressAction> ConfirmedActions { get; set; } = [];
    public ButlerAddressJudgment Judgment { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool UpgradeApplied { get; set; }
    public bool CostAttempted { get; set; }
    /// <summary>True when this room follows Lacan's 190/191 line instead of Beauvoir's 193/194.</summary>
    public bool FromLacan { get; set; }
    public bool FromBeauvoirOrFoucault { get; set; }
    public bool CostPaid { get; set; }
    public decimal CostGoldBefore { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;
    public decimal CostGoldAfter { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsReprintedRegistry => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(ButlerAddressAction.ConfirmReregister);

    [JsonIgnore]
    public bool GrantsDeckUpgrade => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(ButlerAddressAction.ConfirmSelfDeclaredProcess);

    public decimal Cost => !IsRedesigned && Judgment == ButlerAddressJudgment.Amended ? ReprintGoldCost : 0m;

    public static ButlerAddressState Create(string instanceId) => new() { InstanceId = instanceId };

    public static ButlerAddressState CreateRedesignedAct3(string instanceId, bool fromBeauvoirOrFoucault = false) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        FromLacan = !fromBeauvoirOrFoucault,
        FromBeauvoirOrFoucault = fromBeauvoirOrFoucault,
        Stage = ButlerAddressStage.RedesignedA,
        PendingAction = ButlerAddressAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public string EffectiveSourceNodeId => FromLacan ? LacanSourceNodeId : SourceNodeId;
    public string EffectiveRequiredEdgeId => FromLacan ? LacanRequiredEdgeId : RequiredEdgeId;
    public string EffectiveCompletionEdgeId => FromLacan ? LacanCompletionEdgeId : CompletionEdgeId;

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        if (ActIndex is < 1 or > 3) ActIndex = 3;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex != 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != ButlerAddressAction.None
                || PendingAction != ButlerAddressAction.None
                    && !ButlerAddressFlow.Options(Stage).Contains(PendingAction))
                return false;
            var redesignedReplay = CreateRedesignedAct3(InstanceId, FromBeauvoirOrFoucault);
            foreach (ButlerAddressAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !ButlerAddressFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                ButlerAddressFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || ActIndex is < 1 or > 3
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Judgment)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != ButlerAddressAction.None
            || PendingAction != ButlerAddressAction.None
                && !ButlerAddressFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = Create(InstanceId);
        replay.ActIndex = ActIndex;
        foreach (ButlerAddressAction action in ConfirmedActions)
        {
            if (replay.Closed || !ButlerAddressFlow.Options(replay.Stage).Contains(action)) return false;
            ButlerAddressFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Judgment == replay.Judgment && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class ButlerAddressFlow
{
    public static IReadOnlyList<ButlerAddressAction> Options(ButlerAddressStage stage) => stage switch
    {
        ButlerAddressStage.Invitation => [ButlerAddressAction.ObserveLedger, ButlerAddressAction.KeepLedger],
        ButlerAddressStage.Ledger =>
            [ButlerAddressAction.AmendRegistry, ButlerAddressAction.AlternativeProcess, ButlerAddressAction.KeepLedger],
        ButlerAddressStage.ResultAmended or ButlerAddressStage.ResultAlternative or ButlerAddressStage.ResultKept =>
            [ButlerAddressAction.Leave],
        ButlerAddressStage.RedesignedA =>
            [ButlerAddressAction.ChooseReprintNewColumns, ButlerAddressAction.ChooseSelfDeclaredProcess, ButlerAddressAction.ChooseKeepTwoColumns],
        ButlerAddressStage.RedesignedB =>
            [ButlerAddressAction.ConfirmReregister, ButlerAddressAction.ConfirmFarewellFromReregister],
        ButlerAddressStage.RedesignedC =>
            [ButlerAddressAction.ConfirmSelfDeclaredProcess],
        ButlerAddressStage.RedesignedD =>
            [ButlerAddressAction.ConfirmFarewell],
        _ => [],
    };

    public static bool TryPrepare(ButlerAddressState state, ButlerAddressAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != ButlerAddressAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(ButlerAddressState state, ButlerAddressAction action)
    {
        switch (action)
        {
            case ButlerAddressAction.ObserveLedger: state.Stage = ButlerAddressStage.Ledger; break;
            case ButlerAddressAction.AmendRegistry:
                state.Judgment = ButlerAddressJudgment.Amended; state.EdgeCommitted = true;
                state.Stage = ButlerAddressStage.ResultAmended; break;
            case ButlerAddressAction.AlternativeProcess:
                state.Judgment = ButlerAddressJudgment.Alternative; state.EdgeCommitted = true;
                state.Stage = ButlerAddressStage.ResultAlternative; break;
            case ButlerAddressAction.KeepLedger:
                state.Judgment = ButlerAddressJudgment.Kept; state.FixedDeclined = true;
                state.Stage = ButlerAddressStage.ResultKept; break;
            case ButlerAddressAction.Leave: state.Closed = true; break;
            case ButlerAddressAction.ChooseReprintNewColumns:
                state.Stage = ButlerAddressStage.RedesignedB; break;
            case ButlerAddressAction.ChooseSelfDeclaredProcess:
                state.Stage = ButlerAddressStage.RedesignedC; break;
            case ButlerAddressAction.ChooseKeepTwoColumns:
                state.Stage = ButlerAddressStage.RedesignedD; break;
            case ButlerAddressAction.ConfirmReregister:
                state.Judgment = ButlerAddressJudgment.Amended;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case ButlerAddressAction.ConfirmFarewellFromReregister:
                state.Judgment = ButlerAddressJudgment.Kept;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case ButlerAddressAction.ConfirmSelfDeclaredProcess:
                state.Judgment = ButlerAddressJudgment.Alternative;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case ButlerAddressAction.ConfirmFarewell:
                state.Judgment = ButlerAddressJudgment.Kept;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = ButlerAddressAction.None;
    }

    public static bool TryCommitPending(ButlerAddressState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == ButlerAddressAction.None) return false;
        ButlerAddressAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is ButlerAddressAction.ConfirmReregister or ButlerAddressAction.ConfirmSelfDeclaredProcess)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EffectiveCompletionEdgeId))
                    graph.TryApply(journey, state.EffectiveCompletionEdgeId);
            }
            else if (action is ButlerAddressAction.ConfirmFarewellFromReregister or ButlerAddressAction.ConfirmFarewell)
            {
                if (!journey.DeclinedFixedActs.Contains(3))
                    graph.TryDecline(journey, "Fixed", 3);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is ButlerAddressAction.AmendRegistry or ButlerAddressAction.AlternativeProcess;
        bool declines = action == ButlerAddressAction.KeepLedger;
        string completionEdge = state.EffectiveCompletionEdgeId;
        if (adopts && !journey.CompletedEdgeIds.Contains(completionEdge)
            && !graph.TryApply(journey, completionEdge)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(3)
            && !graph.TryDecline(journey, "Fixed", 3)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(ButlerAddressState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (!journey.CompletedEdgeIds.Contains(state.EffectiveRequiredEdgeId)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EffectiveCompletionEdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct >= 2 && !adopted && !journey.DeclinedFixedActs.Contains(3)
                && journey.CurrentNodeId == state.EffectiveSourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == ButlerAddressState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == 3
            && journey.CurrentNodeId == state.EffectiveSourceNodeId
            && journey.DeclinedFixedActs.Contains(3);
    }

    public static string DescriptionKey(ButlerAddressState state) => state.Stage switch
    {
        ButlerAddressStage.Invitation => "INVITATION",
        ButlerAddressStage.Ledger => "LEDGER",
        ButlerAddressStage.ResultAmended => "RESULT_AMENDED",
        ButlerAddressStage.ResultAlternative => "RESULT_ALTERNATIVE",
        ButlerAddressStage.ResultKept => "RESULT_KEPT",
        ButlerAddressStage.RedesignedA => "REDESIGNED_A",
        ButlerAddressStage.RedesignedB => "REDESIGNED_B",
        ButlerAddressStage.RedesignedC => "REDESIGNED_C",
        ButlerAddressStage.RedesignedD => "REDESIGNED_D",
        _ => "INVITATION",
    };

    public static string StageKey(ButlerAddressStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(ButlerAddressAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
