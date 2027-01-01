using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum DeweyPublicExperimentStage { Invitation, ResultExperiment, ResultCommunity, ResultKept }
internal enum DeweyPublicExperimentAction
{
    None,
    PublicExperiment,
    KeepInquiryCommunity,
    KeepPeirce,
    Leave,
    AcceptTrialCharter,
    AcceptUpgrade,
}
internal enum DeweyPublicExperimentStandard { None, Experiment, Community, Peircean }

/// <summary>
/// Dewey's third-act resolution on the fallible-inquiry line. Peirce's second-act
/// room is the prerequisite; the act's single resolution is a question edge
/// (switch to Dewey's public experiment) or keeping Peirce.
/// </summary>
internal sealed class DeweyPublicExperimentState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "CHARLES_SANDERS_PEIRCE__KNOWLEDGE_AND_DOUBT__CORE";
    public const string AdoptedNodeId = "JOHN_DEWEY__KNOWLEDGE_AND_DOUBT__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_070";
    public const string CompletionEdgeId = "WESTERN_EDGE_071";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;

    /// <summary>The act this room occupies; a route may move it to another one.</summary>
    public int ActIndex { get; set; } = 3;

    /// <summary>The edge this room's adoption commits.</summary>
    public bool FixedMode { get; set; }

    public string EdgeId { get; set; } = DeweyPublicExperimentState.CompletionEdgeId;
    /// <summary>True when a route, not the default line, placed this room in its act.</summary>
    public bool RoutePlaced { get; set; }

    /// <summary>The node a route arrives from when it places this room.</summary>
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public DeweyPublicExperimentStage Stage { get; set; }
    public DeweyPublicExperimentAction PendingAction { get; set; }
    public List<DeweyPublicExperimentAction> ConfirmedActions { get; set; } = [];
    public DeweyPublicExperimentStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool QuestionDeclined { get; set; }
    public bool Closed { get; set; }
    public bool GrantsTrialCharter { get; set; }
    public bool NeedsUpgradeReward { get; set; }
    public bool UpgradeRewardApplied { get; set; }

    public bool IsRedesigned => Version == RedesignedVersion;

    public static DeweyPublicExperimentState Create(string instanceId) => new() { InstanceId = instanceId };

    public static DeweyPublicExperimentState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId, FixedMode = true };

    public static DeweyPublicExperimentState CreateRedesigned(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        FixedMode = true,
        EdgeId = CompletionEdgeId,
        Stage = DeweyPublicExperimentStage.Invitation,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version is not (CurrentVersion or RedesignedVersion) || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != DeweyPublicExperimentAction.None
            || PendingAction != DeweyPublicExperimentAction.None
                && !DeweyPublicExperimentFlow.Options(this).Contains(PendingAction)) return false;
        var replay = Version == RedesignedVersion ? CreateRedesigned(InstanceId) : Create(InstanceId);
        foreach (DeweyPublicExperimentAction action in ConfirmedActions)
        {
            if (replay.Closed || !DeweyPublicExperimentFlow.Options(replay).Contains(action)) return false;
            DeweyPublicExperimentFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && QuestionDeclined == replay.QuestionDeclined && Closed == replay.Closed
            && GrantsTrialCharter == replay.GrantsTrialCharter
            && NeedsUpgradeReward == replay.NeedsUpgradeReward;
    }
}

internal static class DeweyPublicExperimentFlow
{
    public static IReadOnlyList<DeweyPublicExperimentAction> Options(DeweyPublicExperimentState state) =>
        state.IsRedesigned ? RedesignedOptions(state.Stage) : Options(state.Stage);

    public static IReadOnlyList<DeweyPublicExperimentAction> RedesignedOptions(DeweyPublicExperimentStage stage) => stage switch
    {
        DeweyPublicExperimentStage.Invitation =>
            [DeweyPublicExperimentAction.PublicExperiment, DeweyPublicExperimentAction.KeepInquiryCommunity,
                DeweyPublicExperimentAction.KeepPeirce],
        DeweyPublicExperimentStage.ResultExperiment =>
            [DeweyPublicExperimentAction.AcceptTrialCharter, DeweyPublicExperimentAction.Leave],
        DeweyPublicExperimentStage.ResultCommunity =>
            [DeweyPublicExperimentAction.AcceptUpgrade],
        DeweyPublicExperimentStage.ResultKept =>
            [DeweyPublicExperimentAction.Leave],
        _ => [],
    };

    public static IReadOnlyList<DeweyPublicExperimentAction> Options(DeweyPublicExperimentStage stage) => stage switch
    {
        DeweyPublicExperimentStage.Invitation =>
            [DeweyPublicExperimentAction.PublicExperiment, DeweyPublicExperimentAction.KeepInquiryCommunity,
                DeweyPublicExperimentAction.KeepPeirce],
        DeweyPublicExperimentStage.ResultExperiment or DeweyPublicExperimentStage.ResultCommunity
            or DeweyPublicExperimentStage.ResultKept => [DeweyPublicExperimentAction.Leave],
        _ => [],
    };

    public static bool TryPrepare(DeweyPublicExperimentState state, DeweyPublicExperimentAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != DeweyPublicExperimentAction.None
            || !Options(state).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(DeweyPublicExperimentState state, DeweyPublicExperimentAction action)
    {
        switch (action)
        {
            case DeweyPublicExperimentAction.PublicExperiment:
                state.Standard = DeweyPublicExperimentStandard.Experiment;
                if (!state.IsRedesigned) state.EdgeCommitted = true;
                state.Stage = DeweyPublicExperimentStage.ResultExperiment;
                break;
            case DeweyPublicExperimentAction.KeepInquiryCommunity:
                state.Standard = DeweyPublicExperimentStandard.Community;
                if (!state.IsRedesigned) state.EdgeCommitted = true;
                state.Stage = DeweyPublicExperimentStage.ResultCommunity;
                break;
            case DeweyPublicExperimentAction.KeepPeirce:
                state.Standard = DeweyPublicExperimentStandard.Peircean;
                if (!state.IsRedesigned) state.QuestionDeclined = true;
                state.Stage = DeweyPublicExperimentStage.ResultKept;
                break;
            case DeweyPublicExperimentAction.AcceptTrialCharter:
                state.GrantsTrialCharter = true;
                state.Closed = true;
                break;
            case DeweyPublicExperimentAction.AcceptUpgrade:
                state.NeedsUpgradeReward = true;
                state.Closed = true;
                break;
            case DeweyPublicExperimentAction.Leave:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = DeweyPublicExperimentAction.None;
    }

    public static bool TryCommitPending(DeweyPublicExperimentState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == DeweyPublicExperimentAction.None) return false;
        DeweyPublicExperimentAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is DeweyPublicExperimentAction.PublicExperiment or DeweyPublicExperimentAction.KeepInquiryCommunity;
        bool declines = action == DeweyPublicExperimentAction.KeepPeirce;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines)
        {
            if (state.FixedMode)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex)
                    && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
            }
            else if (!journey.ResolvedQuestionActs.Contains(state.ActIndex)
                && !graph.TryDecline(journey, "Question", state.ActIndex)) return false;
        }
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(DeweyPublicExperimentState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (!state.RoutePlaced && !journey.CompletedEdgeIds.Contains(DeweyPublicExperimentState.RequiredEdgeId)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        bool atSource = journey.CurrentNodeId == DeweyPublicExperimentState.SourceNodeId
            || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId;
        if (!state.EdgeCommitted && !state.QuestionDeclined)
        {
            bool slotAvailable = state.FixedMode
                ? !journey.DeclinedFixedActs.Contains(state.ActIndex)
                : !journey.ResolvedQuestionActs.Contains(state.ActIndex);
            return journey.LastFixedAct == state.ActIndex && !adopted && slotAvailable && atSource;
        }
        if (state.EdgeCommitted)
        {
            bool slotConsumed = state.FixedMode
                ? journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                : journey.ResolvedQuestionActs.Contains(state.ActIndex);
            return !state.QuestionDeclined && adopted && slotConsumed
                && journey.CurrentNodeId == DeweyPublicExperimentState.AdoptedNodeId;
        }
        bool declined = state.FixedMode
            ? journey.DeclinedFixedActs.Contains(state.ActIndex)
            : journey.ResolvedQuestionActs.Contains(state.ActIndex);
        return !adopted && journey.LastFixedAct == state.ActIndex && declined && atSource;
    }

    public static string DescriptionKey(DeweyPublicExperimentState state) => state.Stage switch
    {
        DeweyPublicExperimentStage.Invitation => "INVITATION",
        DeweyPublicExperimentStage.ResultExperiment => "RESULT_EXPERIMENT",
        DeweyPublicExperimentStage.ResultCommunity => "RESULT_COMMUNITY",
        DeweyPublicExperimentStage.ResultKept => "RESULT_KEPT",
        _ => "INVITATION",
    };

    public static string StageKey(DeweyPublicExperimentStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(DeweyPublicExperimentAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
