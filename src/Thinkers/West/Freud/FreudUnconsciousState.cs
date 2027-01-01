using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum FreudUnconsciousStage
{
    Invitation, ResultUnconscious, ResultDream, ResultKept,
    // ENC-232 redesigned pages (Version == 2).
    Act1QuestionA,
    Act1QuestionB,
    Act1QuestionC,
    Act2FixedA,
    Act2FixedB,
    Act2FixedC,
    Act2FixedD,
}
internal enum FreudUnconsciousAction
{
    None, Unconscious, DreamWork, KeepDescartes, Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseAct1ProbeSlip,
    ChooseAct1IgnoreSlip,
    ConfirmAct1RecordSlip,
    ConfirmAct1Decline,
    ChooseAct2DecodeDream,
    ChooseAct2CombineSlips,
    ChooseAct2ScrapeInk,
    ConfirmAct2DreamRewrite,
    ConfirmAct2UnconsciousReading,
    ConfirmAct2Farewell,
}
internal enum FreudUnconsciousStandard { None, Unconscious, Dream, Cartesian }

/// <summary>
/// Kierkegaard's first-act room on the self-and-other line. The player either
/// takes the leap of faith, keeps the ethical universal, or stays with Socrates
/// and gives up the act's fixed slot.
/// </summary>
internal sealed class FreudUnconsciousState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "DESCARTES__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "SIGMUND_FREUD__SELF_AND_OTHER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_087";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public FreudUnconsciousStage Stage { get; set; }
    public FreudUnconsciousAction PendingAction { get; set; }
    public List<FreudUnconsciousAction> ConfirmedActions { get; set; } = [];
    public FreudUnconsciousStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsDreamFolder => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(FreudUnconsciousAction.ConfirmAct1RecordSlip)
            || ConfirmedActions.Contains(FreudUnconsciousAction.ConfirmAct2DreamRewrite));

    [JsonIgnore]
    public bool OpensLacanAct2 => IsRedesigned && ActIndex == 1 && Closed && EdgeCommitted
        && ConfirmedActions is not null && ConfirmedActions.Contains(FreudUnconsciousAction.ConfirmAct1RecordSlip);

    [JsonIgnore]
    public bool OpensLacanAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(FreudUnconsciousAction.ConfirmAct2DreamRewrite)
            || ConfirmedActions.Contains(FreudUnconsciousAction.ConfirmAct2UnconsciousReading));

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    // The first-act direction can stand the figure on his or her own node
    // before the second act. These two fields keep that turned handover
    // explicit instead of pretending the default source is still current.
    public string SourceNode { get; set; } = FreudUnconsciousState.SourceNodeId;
    public string TargetNode { get; set; } = FreudUnconsciousState.AdoptedNodeId;

    public static FreudUnconsciousState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static FreudUnconsciousState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static FreudUnconsciousState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        Stage = actIndex == 1 ? FreudUnconsciousStage.Act1QuestionA : FreudUnconsciousStage.Act2FixedA,
        PendingAction = FreudUnconsciousAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        SourceNode = string.IsNullOrWhiteSpace(SourceNode) ? FreudUnconsciousState.SourceNodeId : SourceNode;
        TargetNode = string.IsNullOrWhiteSpace(TargetNode) ? FreudUnconsciousState.AdoptedNodeId : TargetNode;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        ConfirmedActions ??= [];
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
                || Closed && PendingAction != FreudUnconsciousAction.None
                || PendingAction != FreudUnconsciousAction.None
                    && !FreudUnconsciousFlow.Options(Stage).Contains(PendingAction))
                return false;
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (FreudUnconsciousAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !FreudUnconsciousFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                FreudUnconsciousFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != FreudUnconsciousAction.None
            || PendingAction != FreudUnconsciousAction.None
                && !FreudUnconsciousFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (FreudUnconsciousAction action in ConfirmedActions)
        {
            if (replay.Closed || !FreudUnconsciousFlow.Options(replay.Stage).Contains(action)) return false;
            FreudUnconsciousFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class FreudUnconsciousFlow
{
    public static IReadOnlyList<FreudUnconsciousAction> Options(FreudUnconsciousStage stage) => stage switch
    {
        FreudUnconsciousStage.Invitation =>
            [FreudUnconsciousAction.Unconscious, FreudUnconsciousAction.DreamWork,
                FreudUnconsciousAction.KeepDescartes],
        FreudUnconsciousStage.ResultUnconscious or FreudUnconsciousStage.ResultDream
            or FreudUnconsciousStage.ResultKept => [FreudUnconsciousAction.Leave],
        FreudUnconsciousStage.Act1QuestionA =>
            [FreudUnconsciousAction.ChooseAct1ProbeSlip, FreudUnconsciousAction.ChooseAct1IgnoreSlip],
        FreudUnconsciousStage.Act1QuestionB =>
            [FreudUnconsciousAction.ConfirmAct1RecordSlip],
        FreudUnconsciousStage.Act1QuestionC =>
            [FreudUnconsciousAction.ConfirmAct1Decline],
        FreudUnconsciousStage.Act2FixedA =>
            [FreudUnconsciousAction.ChooseAct2DecodeDream, FreudUnconsciousAction.ChooseAct2CombineSlips, FreudUnconsciousAction.ChooseAct2ScrapeInk],
        FreudUnconsciousStage.Act2FixedB =>
            [FreudUnconsciousAction.ConfirmAct2DreamRewrite],
        FreudUnconsciousStage.Act2FixedC =>
            [FreudUnconsciousAction.ConfirmAct2UnconsciousReading],
        FreudUnconsciousStage.Act2FixedD =>
            [FreudUnconsciousAction.ConfirmAct2Farewell],
        _ => [],
    };

    public static bool TryPrepare(FreudUnconsciousState state, FreudUnconsciousAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != FreudUnconsciousAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(FreudUnconsciousState state, FreudUnconsciousAction action)
    {
        switch (action)
        {
            case FreudUnconsciousAction.Unconscious:
                state.Standard = FreudUnconsciousStandard.Unconscious;
                state.EdgeCommitted = true;
                state.Stage = FreudUnconsciousStage.ResultUnconscious;
                break;
            case FreudUnconsciousAction.DreamWork:
                state.Standard = FreudUnconsciousStandard.Dream;
                state.EdgeCommitted = true;
                state.Stage = FreudUnconsciousStage.ResultDream;
                break;
            case FreudUnconsciousAction.KeepDescartes:
                state.Standard = FreudUnconsciousStandard.Cartesian;
                state.FixedDeclined = true;
                state.Stage = FreudUnconsciousStage.ResultKept;
                break;
            case FreudUnconsciousAction.Leave:
                state.Closed = true;
                break;
            case FreudUnconsciousAction.ChooseAct1ProbeSlip:
                state.Stage = FreudUnconsciousStage.Act1QuestionB;
                break;
            case FreudUnconsciousAction.ChooseAct1IgnoreSlip:
                state.Stage = FreudUnconsciousStage.Act1QuestionC;
                break;
            case FreudUnconsciousAction.ConfirmAct1RecordSlip:
                state.Standard = FreudUnconsciousStandard.Dream;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FreudUnconsciousAction.ConfirmAct1Decline:
                state.Standard = FreudUnconsciousStandard.Cartesian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case FreudUnconsciousAction.ChooseAct2DecodeDream:
                state.Stage = FreudUnconsciousStage.Act2FixedB;
                break;
            case FreudUnconsciousAction.ChooseAct2CombineSlips:
                state.Stage = FreudUnconsciousStage.Act2FixedC;
                break;
            case FreudUnconsciousAction.ChooseAct2ScrapeInk:
                state.Stage = FreudUnconsciousStage.Act2FixedD;
                break;
            case FreudUnconsciousAction.ConfirmAct2DreamRewrite:
                state.Standard = FreudUnconsciousStandard.Dream;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FreudUnconsciousAction.ConfirmAct2UnconsciousReading:
                state.Standard = FreudUnconsciousStandard.Unconscious;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FreudUnconsciousAction.ConfirmAct2Farewell:
                state.Standard = FreudUnconsciousStandard.Cartesian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = FreudUnconsciousAction.None;
    }

    public static bool TryCommitPending(FreudUnconsciousState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == FreudUnconsciousAction.None) return false;
        FreudUnconsciousAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is FreudUnconsciousAction.ConfirmAct1RecordSlip
                or FreudUnconsciousAction.ConfirmAct2DreamRewrite
                or FreudUnconsciousAction.ConfirmAct2UnconsciousReading)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action is FreudUnconsciousAction.ConfirmAct1Decline or FreudUnconsciousAction.ConfirmAct2Farewell)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex))
                    graph.TryDecline(journey, "Fixed", state.ActIndex);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is FreudUnconsciousAction.Unconscious or FreudUnconsciousAction.DreamWork;
        bool declines = action == FreudUnconsciousAction.KeepDescartes;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(FreudUnconsciousState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int declined = state.ActIndex;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == state.ActIndex && !adopted && !journey.DeclinedFixedActs.Contains(declined)
                && journey.CurrentNodeId == state.SourceNode;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                && journey.CurrentNodeId == state.TargetNode;
        return !adopted && journey.LastFixedAct == state.ActIndex
            && journey.DeclinedFixedActs.Contains(declined)
            && journey.CurrentNodeId == state.SourceNode;
    }

    public static string DescriptionKey(FreudUnconsciousState state) => UpperSnake(state.Stage.ToString());

    public static string StageKey(FreudUnconsciousStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(FreudUnconsciousAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
