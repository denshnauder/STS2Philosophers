using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum HusserlEpocheStage
{
    Invitation, ResultAppearance, ResultSuspension, ResultKept, ResultEmbodied,
    // ENC-232 redesigned pages (Version == 2).
    Act3FixedA,
    Act3FixedB,
    Act3FixedC,
    Act3FixedD,
    Act1QuestionA,
    Act1QuestionB,
    Act1QuestionC,
    Act1QuestionD,
    Act2FixedA,
    Act2FixedB,
    Act2FixedC,
    Act2FixedD,
}
internal enum HusserlEpocheAction
{
    None, DescribeAppearance, SuspendThesis, TurnEmbodied, KeepDescartes, Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseAct3DescribeAppearance,
    ChooseAct3SuspendExistence,
    ChooseAct3SoundAlarm,
    ConfirmAct3DescribeAppearance,
    ConfirmAct3SuspendExistence,
    ConfirmAct3Farewell,
    ChooseAct1Appearance,
    ChooseAct1Embodied,
    ChooseAct1StayWindow,
    ConfirmAct1Appearance,
    ConfirmAct1Embodied,
    ConfirmAct1Farewell,
    ChooseAct2Appearance,
    ChooseAct2Embodied,
    ChooseAct2FlatPlan,
    ConfirmAct2Appearance,
    ConfirmAct2Embodied,
    ConfirmAct2Farewell,
}
internal enum HusserlEpocheStandard { None, Appearance, Suspension, Cartesian, Embodied }

/// <summary>
/// Kierkegaard's first-act room on the self-and-other line. The player either
/// takes the leap of faith, keeps the ethical universal, or stays with Socrates
/// and gives up the act's fixed slot.
/// </summary>
internal sealed class HusserlEpocheState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const decimal Act3SuspendHealAmount = 15m;
    public const string SourceNodeId = "DESCARTES__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "EDMUND_HUSSERL__SELF_AND_OTHER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_072";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public HusserlEpocheStage Stage { get; set; }
    public HusserlEpocheAction PendingAction { get; set; }
    public List<HusserlEpocheAction> ConfirmedActions { get; set; } = [];
    public HusserlEpocheStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool HealApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsEpocheClip => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct3DescribeAppearance)
            || ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct1Appearance)
            || ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct2Appearance));

    [JsonIgnore]
    public bool GrantsAct3Heal => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct3SuspendExistence);

    [JsonIgnore]
    public bool OpensHeideggerAct2 => IsRedesigned && ActIndex == 1 && Closed && EdgeCommitted
        && ConfirmedActions is not null && ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct1Appearance);

    [JsonIgnore]
    public bool OpensMerleauPontyAct2 => IsRedesigned && ActIndex == 1 && Closed && EdgeCommitted
        && ConfirmedActions is not null && ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct1Embodied);

    [JsonIgnore]
    public bool OpensHeideggerAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null && ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct2Appearance);

    [JsonIgnore]
    public bool OpensMerleauPontyAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null && ConfirmedActions.Contains(HusserlEpocheAction.ConfirmAct2Embodied);

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    // The first-act direction can stand the figure on his or her own node
    // before the second act. These two fields keep that turned handover
    // explicit instead of pretending the default source is still current.
    public string SourceNode { get; set; } = HusserlEpocheState.SourceNodeId;
    public string TargetNode { get; set; } = HusserlEpocheState.AdoptedNodeId;

    // The room opens at the first act's question node, standing on Descartes:
    // the fixed link it commits is the first act's, so its position is one.
    public static HusserlEpocheState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static HusserlEpocheState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static HusserlEpocheState CreateRedesignedAct3(string instanceId) => CreateRedesignedAt(instanceId, 3);

    public static HusserlEpocheState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        Stage = actIndex switch
        {
            1 => HusserlEpocheStage.Act1QuestionA,
            2 => HusserlEpocheStage.Act2FixedA,
            _ => HusserlEpocheStage.Act3FixedA,
        },
        PendingAction = HusserlEpocheAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        SourceNode = string.IsNullOrWhiteSpace(SourceNode) ? HusserlEpocheState.SourceNodeId : SourceNode;
        TargetNode = string.IsNullOrWhiteSpace(TargetNode) ? HusserlEpocheState.AdoptedNodeId : TargetNode;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is < 1 or > 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != HusserlEpocheAction.None
                || PendingAction != HusserlEpocheAction.None
                    && !HusserlEpocheFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (HusserlEpocheAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !HusserlEpocheFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                HusserlEpocheFlow.Apply(redesignedReplay, action);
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
            || Closed && PendingAction != HusserlEpocheAction.None
            || PendingAction != HusserlEpocheAction.None
                && !HusserlEpocheFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (HusserlEpocheAction action in ConfirmedActions)
        {
            if (replay.Closed || !HusserlEpocheFlow.Options(replay.Stage).Contains(action)) return false;
            HusserlEpocheFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class HusserlEpocheFlow
{
    public static IReadOnlyList<HusserlEpocheAction> Options(HusserlEpocheStage stage) => stage switch
    {
        HusserlEpocheStage.Invitation =>
            [HusserlEpocheAction.DescribeAppearance, HusserlEpocheAction.SuspendThesis,
                HusserlEpocheAction.TurnEmbodied, HusserlEpocheAction.KeepDescartes],
        HusserlEpocheStage.ResultAppearance or HusserlEpocheStage.ResultSuspension
            or HusserlEpocheStage.ResultKept or HusserlEpocheStage.ResultEmbodied
            => [HusserlEpocheAction.Leave],
        HusserlEpocheStage.Act3FixedA =>
            [HusserlEpocheAction.ChooseAct3DescribeAppearance, HusserlEpocheAction.ChooseAct3SuspendExistence, HusserlEpocheAction.ChooseAct3SoundAlarm],
        HusserlEpocheStage.Act3FixedB =>
            [HusserlEpocheAction.ConfirmAct3DescribeAppearance],
        HusserlEpocheStage.Act3FixedC =>
            [HusserlEpocheAction.ConfirmAct3SuspendExistence],
        HusserlEpocheStage.Act3FixedD =>
            [HusserlEpocheAction.ConfirmAct3Farewell],
        HusserlEpocheStage.Act1QuestionA =>
            [HusserlEpocheAction.ChooseAct1Appearance, HusserlEpocheAction.ChooseAct1Embodied, HusserlEpocheAction.ChooseAct1StayWindow],
        HusserlEpocheStage.Act1QuestionB =>
            [HusserlEpocheAction.ConfirmAct1Appearance],
        HusserlEpocheStage.Act1QuestionC =>
            [HusserlEpocheAction.ConfirmAct1Embodied],
        HusserlEpocheStage.Act1QuestionD =>
            [HusserlEpocheAction.ConfirmAct1Farewell],
        HusserlEpocheStage.Act2FixedA =>
            [HusserlEpocheAction.ChooseAct2Appearance, HusserlEpocheAction.ChooseAct2Embodied, HusserlEpocheAction.ChooseAct2FlatPlan],
        HusserlEpocheStage.Act2FixedB =>
            [HusserlEpocheAction.ConfirmAct2Appearance],
        HusserlEpocheStage.Act2FixedC =>
            [HusserlEpocheAction.ConfirmAct2Embodied],
        HusserlEpocheStage.Act2FixedD =>
            [HusserlEpocheAction.ConfirmAct2Farewell],
        _ => [],
    };

    public static bool TryPrepare(HusserlEpocheState state, HusserlEpocheAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != HusserlEpocheAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(HusserlEpocheState state, HusserlEpocheAction action)
    {
        switch (action)
        {
            case HusserlEpocheAction.DescribeAppearance:
                state.Standard = HusserlEpocheStandard.Appearance;
                state.EdgeCommitted = true;
                state.Stage = HusserlEpocheStage.ResultAppearance;
                break;
            case HusserlEpocheAction.SuspendThesis:
                state.Standard = HusserlEpocheStandard.Suspension;
                state.EdgeCommitted = true;
                state.Stage = HusserlEpocheStage.ResultSuspension;
                break;
            case HusserlEpocheAction.TurnEmbodied:
                state.Standard = HusserlEpocheStandard.Embodied;
                state.EdgeCommitted = true;
                state.Stage = HusserlEpocheStage.ResultEmbodied;
                break;
            case HusserlEpocheAction.KeepDescartes:
                state.Standard = HusserlEpocheStandard.Cartesian;
                state.FixedDeclined = true;
                state.Stage = HusserlEpocheStage.ResultKept;
                break;
            case HusserlEpocheAction.Leave:
                state.Closed = true;
                break;
            case HusserlEpocheAction.ChooseAct3DescribeAppearance:
                state.Stage = HusserlEpocheStage.Act3FixedB;
                break;
            case HusserlEpocheAction.ChooseAct3SuspendExistence:
                state.Stage = HusserlEpocheStage.Act3FixedC;
                break;
            case HusserlEpocheAction.ChooseAct3SoundAlarm:
                state.Stage = HusserlEpocheStage.Act3FixedD;
                break;
            case HusserlEpocheAction.ConfirmAct3DescribeAppearance:
                state.Standard = HusserlEpocheStandard.Appearance;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ConfirmAct3SuspendExistence:
                state.Standard = HusserlEpocheStandard.Suspension;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ConfirmAct3Farewell:
                state.Standard = HusserlEpocheStandard.Cartesian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ChooseAct1Appearance:
                state.Stage = HusserlEpocheStage.Act1QuestionB;
                break;
            case HusserlEpocheAction.ChooseAct1Embodied:
                state.Stage = HusserlEpocheStage.Act1QuestionC;
                break;
            case HusserlEpocheAction.ChooseAct1StayWindow:
                state.Stage = HusserlEpocheStage.Act1QuestionD;
                break;
            case HusserlEpocheAction.ConfirmAct1Appearance:
                state.Standard = HusserlEpocheStandard.Appearance;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ConfirmAct1Embodied:
                state.Standard = HusserlEpocheStandard.Embodied;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ConfirmAct1Farewell:
                state.Standard = HusserlEpocheStandard.Cartesian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ChooseAct2Appearance:
                state.Stage = HusserlEpocheStage.Act2FixedB;
                break;
            case HusserlEpocheAction.ChooseAct2Embodied:
                state.Stage = HusserlEpocheStage.Act2FixedC;
                break;
            case HusserlEpocheAction.ChooseAct2FlatPlan:
                state.Stage = HusserlEpocheStage.Act2FixedD;
                break;
            case HusserlEpocheAction.ConfirmAct2Appearance:
                state.Standard = HusserlEpocheStandard.Appearance;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ConfirmAct2Embodied:
                state.Standard = HusserlEpocheStandard.Embodied;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HusserlEpocheAction.ConfirmAct2Farewell:
                state.Standard = HusserlEpocheStandard.Cartesian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = HusserlEpocheAction.None;
    }

    public static bool TryCommitPending(HusserlEpocheState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == HusserlEpocheAction.None) return false;
        HusserlEpocheAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is HusserlEpocheAction.ConfirmAct3DescribeAppearance
                or HusserlEpocheAction.ConfirmAct3SuspendExistence
                or HusserlEpocheAction.ConfirmAct1Appearance
                or HusserlEpocheAction.ConfirmAct1Embodied
                or HusserlEpocheAction.ConfirmAct2Appearance
                or HusserlEpocheAction.ConfirmAct2Embodied)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
                if (action is HusserlEpocheAction.ConfirmAct1Embodied or HusserlEpocheAction.ConfirmAct2Embodied)
                    graph.TryNameRoute(journey, "EMBODIED_PERCEPTION");
                else if (action is HusserlEpocheAction.ConfirmAct1Appearance or HusserlEpocheAction.ConfirmAct2Appearance)
                    graph.TryNameRoute(journey, "APPEARANCE_AND_INTERPRETATION");
            }
            else if (action is HusserlEpocheAction.ConfirmAct3Farewell
                or HusserlEpocheAction.ConfirmAct1Farewell
                or HusserlEpocheAction.ConfirmAct2Farewell)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex))
                    graph.TryDecline(journey, "Fixed", state.ActIndex);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is HusserlEpocheAction.DescribeAppearance
            or HusserlEpocheAction.SuspendThesis or HusserlEpocheAction.TurnEmbodied;
        bool declines = action == HusserlEpocheAction.KeepDescartes;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        // Husserl stands on two lines of this entry. The first act's step cannot
        // tell them apart, so the room's answer names the one it entered: the
        // appearance line, or the embodied line the direction option asks for.
        if (adopts) graph.TryNameRoute(journey, action == HusserlEpocheAction.TurnEmbodied
            ? "EMBODIED_PERCEPTION" : "APPEARANCE_AND_INTERPRETATION");
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(HusserlEpocheState state, WesternJourneyState journey)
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
        return !adopted && journey.LastFixedAct == state.ActIndex && journey.DeclinedFixedActs.Contains(declined)
            && journey.CurrentNodeId == state.SourceNode;
    }

    public static string DescriptionKey(HusserlEpocheState state) => UpperSnake(state.Stage.ToString());

    public static string StageKey(HusserlEpocheStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(HusserlEpocheAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
