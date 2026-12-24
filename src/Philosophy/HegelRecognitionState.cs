using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum HegelRecognitionStage
{
    Invitation, ResultRecognition, ResultInstrumental, ResultExit,
    // ENC-232 redesigned pages (Version == 2).
    Act2FixedA,
    Act2FixedB,
    Act2FixedC,
    Act2FixedD,
    Act3FixedA,
    Act3FixedB,
    Act3FixedC,
    Act3FixedD,
}
internal enum HegelRecognitionAction
{
    None, Renegotiate, KeepArrangement, AbandonOrder, Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseDualStamp,
    ChooseRevokeMasterRule,
    ChooseKeepSingleStamp,
    ConfirmDualStamp,
    ConfirmRevokeMasterRule,
    ConfirmFarewellRedesigned,
}
internal enum HegelRecognitionStandard { None, Recognition, Instrumental, Exit }

/// <summary>
/// Hegel's fixed room on the autonomy-and-history line. The workshop order is
/// already signed; the player either reopens its terms, keeps the arrangement,
/// or gives up the order and the act's fixed slot.
/// </summary>
internal sealed class HegelRecognitionState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "IMMANUEL_KANT__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "GEORG_WILHELM_FRIEDRICH_HEGEL__HISTORY_AND_POWER__CORE";
    public const string DefaultEdgeId = "WESTERN_EDGE_096";
    public const string EarlyEdgeId = "WESTERN_EDGE_154";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;

    /// <summary>The act this room occupies: the default third act or the early second.</summary>
    public int ActIndex { get; set; } = 3;

    /// <summary>The edge this room's adoption commits.</summary>
    public string EdgeId { get; set; } = DefaultEdgeId;

    /// <summary>True when the route, not the default line, placed this room in its act.</summary>
    public bool RoutePlaced { get; set; } = true;

    /// <summary>The node a route arrives from when it places this room.</summary>
    public string RouteSourceNodeId { get; set; } = SourceNodeId;

    public HegelRecognitionStage Stage { get; set; }
    public HegelRecognitionAction PendingAction { get; set; }
    public List<HegelRecognitionAction> ConfirmedActions { get; set; } = [];
    public HegelRecognitionStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool CardRemoved { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsHammerMark => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HegelRecognitionAction.ConfirmDualStamp);

    [JsonIgnore]
    public bool GrantsCardRemoval => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HegelRecognitionAction.ConfirmRevokeMasterRule);

    public static HegelRecognitionState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static HegelRecognitionState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex == 2 ? 2 : 3,
        EdgeId = actIndex == 2 ? EarlyEdgeId : DefaultEdgeId,
        Stage = actIndex == 2 ? HegelRecognitionStage.Act2FixedA : HegelRecognitionStage.Act3FixedA,
        PendingAction = HegelRecognitionAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        if (ActIndex is < 2 or > 3) ActIndex = 3;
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
                || Closed && PendingAction != HegelRecognitionAction.None
                || PendingAction != HegelRecognitionAction.None
                    && !HegelRecognitionFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (HegelRecognitionAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !HegelRecognitionFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                HegelRecognitionFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || ActIndex is < 2 or > 3
            || !((ActIndex == 3 && EdgeId == DefaultEdgeId) || (ActIndex == 2 && EdgeId == EarlyEdgeId))
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != HegelRecognitionAction.None
            || PendingAction != HegelRecognitionAction.None
                && !HegelRecognitionFlow.Options(Stage).Contains(PendingAction)) return false;

        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (HegelRecognitionAction action in ConfirmedActions)
        {
            if (replay.Closed || !HegelRecognitionFlow.Options(replay.Stage).Contains(action)) return false;
            HegelRecognitionFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class HegelRecognitionFlow
{
    public static IReadOnlyList<HegelRecognitionAction> Options(HegelRecognitionStage stage) => stage switch
    {
        HegelRecognitionStage.Invitation =>
            [HegelRecognitionAction.Renegotiate, HegelRecognitionAction.KeepArrangement,
                HegelRecognitionAction.AbandonOrder],
        HegelRecognitionStage.ResultRecognition or HegelRecognitionStage.ResultInstrumental
            or HegelRecognitionStage.ResultExit => [HegelRecognitionAction.Leave],
        HegelRecognitionStage.Act2FixedA or HegelRecognitionStage.Act3FixedA =>
            [HegelRecognitionAction.ChooseDualStamp, HegelRecognitionAction.ChooseRevokeMasterRule, HegelRecognitionAction.ChooseKeepSingleStamp],
        HegelRecognitionStage.Act2FixedB or HegelRecognitionStage.Act3FixedB =>
            [HegelRecognitionAction.ConfirmDualStamp],
        HegelRecognitionStage.Act2FixedC or HegelRecognitionStage.Act3FixedC =>
            [HegelRecognitionAction.ConfirmRevokeMasterRule],
        HegelRecognitionStage.Act2FixedD or HegelRecognitionStage.Act3FixedD =>
            [HegelRecognitionAction.ConfirmFarewellRedesigned],
        _ => [],
    };

    public static bool TryPrepare(HegelRecognitionState state, HegelRecognitionAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != HegelRecognitionAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(HegelRecognitionState state, HegelRecognitionAction action)
    {
        switch (action)
        {
            case HegelRecognitionAction.Renegotiate:
                state.Standard = HegelRecognitionStandard.Recognition;
                state.EdgeCommitted = true;
                state.Stage = HegelRecognitionStage.ResultRecognition;
                break;
            case HegelRecognitionAction.KeepArrangement:
                state.Standard = HegelRecognitionStandard.Instrumental;
                state.EdgeCommitted = true;
                state.Stage = HegelRecognitionStage.ResultInstrumental;
                break;
            case HegelRecognitionAction.AbandonOrder:
                state.Standard = HegelRecognitionStandard.Exit;
                state.FixedDeclined = true;
                state.Stage = HegelRecognitionStage.ResultExit;
                break;
            case HegelRecognitionAction.Leave:
                state.Closed = true;
                break;
            case HegelRecognitionAction.ChooseDualStamp:
                state.Stage = state.ActIndex == 2 ? HegelRecognitionStage.Act2FixedB : HegelRecognitionStage.Act3FixedB;
                break;
            case HegelRecognitionAction.ChooseRevokeMasterRule:
                state.Stage = state.ActIndex == 2 ? HegelRecognitionStage.Act2FixedC : HegelRecognitionStage.Act3FixedC;
                break;
            case HegelRecognitionAction.ChooseKeepSingleStamp:
                state.Stage = state.ActIndex == 2 ? HegelRecognitionStage.Act2FixedD : HegelRecognitionStage.Act3FixedD;
                break;
            case HegelRecognitionAction.ConfirmDualStamp:
                state.Standard = HegelRecognitionStandard.Recognition;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HegelRecognitionAction.ConfirmRevokeMasterRule:
                state.Standard = HegelRecognitionStandard.Instrumental;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HegelRecognitionAction.ConfirmFarewellRedesigned:
                state.Standard = HegelRecognitionStandard.Exit;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = HegelRecognitionAction.None;
    }

    public static bool TryCommitPending(HegelRecognitionState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == HegelRecognitionAction.None) return false;
        HegelRecognitionAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is HegelRecognitionAction.ConfirmDualStamp or HegelRecognitionAction.ConfirmRevokeMasterRule)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action == HegelRecognitionAction.ConfirmFarewellRedesigned)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex))
                    graph.TryDecline(journey, "Fixed", state.ActIndex);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is HegelRecognitionAction.Renegotiate or HegelRecognitionAction.KeepArrangement;
        bool declines = action == HegelRecognitionAction.AbandonOrder;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(HegelRecognitionState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        int act = state.RoutePlaced ? state.ActIndex : 3;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        bool declined = journey.DeclinedFixedActs.Contains(act);
        if (state.EdgeCommitted)
            // The third act's fixed slot is the last one; the graph caps
            // LastFixedAct at three after either placement.
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, act + 1)
                && journey.CurrentNodeId == HegelRecognitionState.AdoptedNodeId;
        if (state.FixedDeclined)
            return !adopted && declined && journey.LastFixedAct == act
                && journey.CurrentNodeId == HegelRecognitionState.SourceNodeId;
        return journey.LastFixedAct == act && !adopted && !declined
            && journey.CurrentNodeId == HegelRecognitionState.SourceNodeId;
    }

    public static string DescriptionKey(HegelRecognitionState state) => state.Stage switch
    {
        HegelRecognitionStage.Invitation => "INVITATION",
        HegelRecognitionStage.ResultRecognition => "RESULT_RECOGNITION",
        HegelRecognitionStage.ResultInstrumental => "RESULT_INSTRUMENTAL",
        HegelRecognitionStage.ResultExit => "RESULT_EXIT",
        HegelRecognitionStage.Act2FixedA => "ACT2_FIXED_A",
        HegelRecognitionStage.Act2FixedB => "ACT2_FIXED_B",
        HegelRecognitionStage.Act2FixedC => "ACT2_FIXED_C",
        HegelRecognitionStage.Act2FixedD => "ACT2_FIXED_D",
        HegelRecognitionStage.Act3FixedA => "ACT3_FIXED_A",
        HegelRecognitionStage.Act3FixedB => "ACT3_FIXED_B",
        HegelRecognitionStage.Act3FixedC => "ACT3_FIXED_C",
        HegelRecognitionStage.Act3FixedD => "ACT3_FIXED_D",
        _ => "INVITATION",
    };

    public static string StageKey(HegelRecognitionStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(HegelRecognitionAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
