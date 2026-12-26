using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum HabermasCommunicationStage
{
    Invitation, ResultAction, ResultEthics, ResultKept,
    // ENC-234 redesigned Act 3 fixed (4 pages), Version == 2.
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}
internal enum HabermasCommunicationAction
{
    None, CommunicativeAction, DiscourseEthics, KeepHorkheimer, Leave,
    ChooseCommunicativeAction,
    ChooseDiscourseNorms,
    ChooseCountHandsOnly,
    ConfirmCouncilPlacard,
    ConfirmFarewellFromB,
    ConfirmDiscourseNorms,
    ConfirmFarewellFromD,
}
internal enum HabermasCommunicationStandard { None, Action, Ethics, Horkheimerian }

internal sealed class HabermasCommunicationState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "MAX_HORKHEIMER__HISTORY_AND_POWER__CORE";
    public const string AdoptedNodeId = "JURGEN_HABERMAS__HISTORY_AND_POWER__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_084";
    public const string CompletionEdgeId = "WESTERN_EDGE_086";
    public const string FixedCompletionEdgeId = "WESTERN_EDGE_200";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public bool FixedMode { get; set; }
    public bool FixedDeclined { get; set; }
    public HabermasCommunicationStage Stage { get; set; }
    public HabermasCommunicationAction PendingAction { get; set; }
    public List<HabermasCommunicationAction> ConfirmedActions { get; set; } = [];
    public HabermasCommunicationStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool QuestionDeclined { get; set; }
    public bool Closed { get; set; }
    public bool ColorlessRewardResolved { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsCouncilPlacard => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HabermasCommunicationAction.ConfirmCouncilPlacard);

    [JsonIgnore]
    public bool GrantsColorlessCard => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HabermasCommunicationAction.ConfirmDiscourseNorms);

    public static HabermasCommunicationState Create(string instanceId) =>
        CreateAt(instanceId, CompletionEdgeId, fixedMode: false);

    public static HabermasCommunicationState CreateAt(string instanceId, string edgeId, bool fixedMode) =>
        new() { InstanceId = instanceId, EdgeId = edgeId, FixedMode = fixedMode };

    public static HabermasCommunicationState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        EdgeId = FixedCompletionEdgeId,
        FixedMode = true,
        Stage = HabermasCommunicationStage.RedesignedA,
        PendingAction = HabermasCommunicationAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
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
                || Closed && PendingAction != HabermasCommunicationAction.None
                || PendingAction != HabermasCommunicationAction.None
                    && !HabermasCommunicationFlow.Options(Stage).Contains(PendingAction))
                return false;
            var replay = CreateRedesignedAct3(InstanceId);
            foreach (HabermasCommunicationAction action in ConfirmedActions)
            {
                if (replay.Closed || !HabermasCommunicationFlow.Options(replay.Stage).Contains(action)) return false;
                HabermasCommunicationFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted
                && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != HabermasCommunicationAction.None
            || PendingAction != HabermasCommunicationAction.None
                && !HabermasCommunicationFlow.Options(Stage).Contains(PendingAction)) return false;
        var legacyReplay = CreateAt(InstanceId, EdgeId, FixedMode);
        foreach (HabermasCommunicationAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !HabermasCommunicationFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            HabermasCommunicationFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Standard == legacyReplay.Standard && EdgeCommitted == legacyReplay.EdgeCommitted
            && QuestionDeclined == legacyReplay.QuestionDeclined && FixedDeclined == legacyReplay.FixedDeclined
            && Closed == legacyReplay.Closed;
    }
}

internal static class HabermasCommunicationFlow
{
    public static IReadOnlyList<HabermasCommunicationAction> Options(HabermasCommunicationStage stage) => stage switch
    {
        HabermasCommunicationStage.Invitation =>
            [HabermasCommunicationAction.CommunicativeAction, HabermasCommunicationAction.DiscourseEthics,
                HabermasCommunicationAction.KeepHorkheimer],
        HabermasCommunicationStage.ResultAction or HabermasCommunicationStage.ResultEthics
            or HabermasCommunicationStage.ResultKept => [HabermasCommunicationAction.Leave],
        HabermasCommunicationStage.RedesignedA =>
            [HabermasCommunicationAction.ChooseCommunicativeAction, HabermasCommunicationAction.ChooseDiscourseNorms, HabermasCommunicationAction.ChooseCountHandsOnly],
        HabermasCommunicationStage.RedesignedB =>
            [HabermasCommunicationAction.ConfirmCouncilPlacard, HabermasCommunicationAction.ConfirmFarewellFromB],
        HabermasCommunicationStage.RedesignedC =>
            [HabermasCommunicationAction.ConfirmDiscourseNorms],
        HabermasCommunicationStage.RedesignedD =>
            [HabermasCommunicationAction.ConfirmFarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(HabermasCommunicationState state, HabermasCommunicationAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != HabermasCommunicationAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(HabermasCommunicationState state, HabermasCommunicationAction action)
    {
        switch (action)
        {
            case HabermasCommunicationAction.CommunicativeAction:
                state.Standard = HabermasCommunicationStandard.Action;
                state.EdgeCommitted = true;
                state.Stage = HabermasCommunicationStage.ResultAction;
                break;
            case HabermasCommunicationAction.DiscourseEthics:
                state.Standard = HabermasCommunicationStandard.Ethics;
                state.EdgeCommitted = true;
                state.Stage = HabermasCommunicationStage.ResultEthics;
                break;
            case HabermasCommunicationAction.KeepHorkheimer:
                state.Standard = HabermasCommunicationStandard.Horkheimerian;
                if (state.FixedMode) state.FixedDeclined = true;
                else state.QuestionDeclined = true;
                state.Stage = HabermasCommunicationStage.ResultKept;
                break;
            case HabermasCommunicationAction.Leave:
                state.Closed = true;
                break;
            case HabermasCommunicationAction.ChooseCommunicativeAction:
                state.Stage = HabermasCommunicationStage.RedesignedB;
                break;
            case HabermasCommunicationAction.ChooseDiscourseNorms:
                state.Stage = HabermasCommunicationStage.RedesignedC;
                break;
            case HabermasCommunicationAction.ChooseCountHandsOnly:
                state.Stage = HabermasCommunicationStage.RedesignedD;
                break;
            case HabermasCommunicationAction.ConfirmCouncilPlacard:
                state.Standard = HabermasCommunicationStandard.Action;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HabermasCommunicationAction.ConfirmDiscourseNorms:
                state.Standard = HabermasCommunicationStandard.Ethics;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HabermasCommunicationAction.ConfirmFarewellFromB:
            case HabermasCommunicationAction.ConfirmFarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = HabermasCommunicationAction.None;
    }

    public static bool TryCommitPending(HabermasCommunicationState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == HabermasCommunicationAction.None) return false;
        HabermasCommunicationAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is HabermasCommunicationAction.ConfirmCouncilPlacard or HabermasCommunicationAction.ConfirmDiscourseNorms)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action is HabermasCommunicationAction.ConfirmFarewellFromB or HabermasCommunicationAction.ConfirmFarewellFromD)
            {
                if (!journey.DeclinedFixedActs.Contains(3))
                    graph.TryDecline(journey, "Fixed", 3);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is HabermasCommunicationAction.CommunicativeAction or HabermasCommunicationAction.DiscourseEthics;
        bool declines = action == HabermasCommunicationAction.KeepHorkheimer;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && state.FixedMode && !journey.DeclinedFixedActs.Contains(3)
            && !graph.TryDecline(journey, "Fixed", 3)) return false;
        if (declines && !state.FixedMode && !journey.ResolvedQuestionActs.Contains(3)
            && !graph.TryDecline(journey, "Question", 3)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(HabermasCommunicationState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (!journey.CompletedEdgeIds.Contains(HabermasCommunicationState.RequiredEdgeId)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (state.FixedMode)
        {
            if (!state.EdgeCommitted && !state.FixedDeclined)
                return journey.LastFixedAct == 3 && !adopted && !journey.DeclinedFixedActs.Contains(3)
                    && journey.CurrentNodeId == HabermasCommunicationState.SourceNodeId;
            if (state.EdgeCommitted)
                return adopted && !state.FixedDeclined && journey.LastFixedAct == 3
                    && journey.CurrentNodeId == HabermasCommunicationState.AdoptedNodeId;
            return !adopted && journey.DeclinedFixedActs.Contains(3) && journey.LastFixedAct == 3
                && journey.CurrentNodeId == HabermasCommunicationState.SourceNodeId;
        }
        if (!state.EdgeCommitted && !state.QuestionDeclined)
            return journey.LastFixedAct == 3 && !adopted && !journey.ResolvedQuestionActs.Contains(3)
                && journey.CurrentNodeId == HabermasCommunicationState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.QuestionDeclined && adopted && journey.LastFixedAct == 3
                && journey.ResolvedQuestionActs.Contains(3)
                && journey.CurrentNodeId == HabermasCommunicationState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == 3
            && journey.ResolvedQuestionActs.Contains(3)
            && journey.CurrentNodeId == HabermasCommunicationState.SourceNodeId;
    }

    public static string DescriptionKey(HabermasCommunicationState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(HabermasCommunicationStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(HabermasCommunicationAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
