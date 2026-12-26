using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum ComtePositivismStage
{
    Invitation, ResultStages, ResultAnomaly, ResultKept,
    // ENC-234 redesigned Act 2 fixed (4 pages) and Act 3 fixed (4 pages), Version == 2.
    RedesignedAct2A,
    RedesignedAct2B,
    RedesignedAct2C,
    RedesignedAct2D,
    RedesignedAct3A,
    RedesignedAct3B,
    RedesignedAct3C,
    RedesignedAct3D,
}
internal enum ComtePositivismAction
{
    None, ThreeStages, KeepAnomaly, KeepBacon, Leave,
    ChooseAct2StageModel,
    ChooseAct2RecordAnomalies,
    ChooseAct2SacrificeOx,
    ConfirmAct2ThreeColumnJournal,
    ConfirmAct2FarewellFromB,
    ConfirmAct2RecordAnomalies,
    ConfirmAct2FarewellFromD,
    ChooseAct3StageModel,
    ChooseAct3AnomalyArchive,
    ChooseAct3SacrificeOx,
    ConfirmAct3ThreeColumnJournal,
    ConfirmAct3FarewellFromB,
    ConfirmAct3AnomalyArchive,
    ConfirmAct3FarewellFromD,
}
internal enum ComtePositivismStandard { None, Stages, Anomaly, Baconian }

internal sealed class ComtePositivismState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "FRANCIS_BACON__KNOWLEDGE_AND_DOUBT__CORE";
    public const string AdoptedNodeId = "COMTE__KNOWLEDGE_AND_DOUBT__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_048";
    public const string CompletionEdgeId = "WESTERN_EDGE_068";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 3;
    public bool FixedMode { get; set; }
    public string EdgeId { get; set; } = CompletionEdgeId;
    public bool RoutePlaced { get; set; }
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public ComtePositivismStage Stage { get; set; }
    public ComtePositivismAction PendingAction { get; set; }
    public List<ComtePositivismAction> ConfirmedActions { get; set; } = [];
    public ComtePositivismStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool QuestionDeclined { get; set; }
    public bool Closed { get; set; }
    public bool TransformApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsThreeColumnJournal => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(ComtePositivismAction.ConfirmAct2ThreeColumnJournal)
            || ConfirmedActions.Contains(ComtePositivismAction.ConfirmAct3ThreeColumnJournal));

    [JsonIgnore]
    public bool GrantsDeckTransform => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(ComtePositivismAction.ConfirmAct3AnomalyArchive);

    [JsonIgnore]
    public bool OpensKuhnAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(ComtePositivismAction.ConfirmAct2ThreeColumnJournal)
            || ConfirmedActions.Contains(ComtePositivismAction.ConfirmAct2RecordAnomalies));

    public static ComtePositivismState Create(string instanceId) => new() { InstanceId = instanceId };

    public static ComtePositivismState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId, FixedMode = true };

    public static ComtePositivismState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = "WESTERN_EDGE_198",
        FixedMode = true,
        RoutePlaced = true,
        Stage = ComtePositivismStage.RedesignedAct2A,
        PendingAction = ComtePositivismAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public static ComtePositivismState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        EdgeId = CompletionEdgeId,
        FixedMode = true,
        RoutePlaced = true,
        Stage = ComtePositivismStage.RedesignedAct3A,
        PendingAction = ComtePositivismAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        if (ActIndex is < 1 or > 3) ActIndex = 3;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is < 2 or > 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != ComtePositivismAction.None
                || PendingAction != ComtePositivismAction.None
                    && !ComtePositivismFlow.Options(Stage).Contains(PendingAction))
                return false;
            ComtePositivismState replay = ActIndex == 2
                ? CreateRedesignedAct2(InstanceId)
                : CreateRedesignedAct3(InstanceId);
            foreach (ComtePositivismAction action in ConfirmedActions)
            {
                if (replay.Closed || !ComtePositivismFlow.Options(replay.Stage).Contains(action)) return false;
                ComtePositivismFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted
                && QuestionDeclined == replay.QuestionDeclined && Closed == replay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != ComtePositivismAction.None
            || PendingAction != ComtePositivismAction.None
                && !ComtePositivismFlow.Options(Stage).Contains(PendingAction)) return false;
        var legacyReplay = Create(InstanceId);
        foreach (ComtePositivismAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !ComtePositivismFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            ComtePositivismFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Standard == legacyReplay.Standard && EdgeCommitted == legacyReplay.EdgeCommitted
            && QuestionDeclined == legacyReplay.QuestionDeclined && Closed == legacyReplay.Closed;
    }
}

internal static class ComtePositivismFlow
{
    public static IReadOnlyList<ComtePositivismAction> Options(ComtePositivismStage stage) => stage switch
    {
        ComtePositivismStage.Invitation =>
            [ComtePositivismAction.ThreeStages, ComtePositivismAction.KeepAnomaly,
                ComtePositivismAction.KeepBacon],
        ComtePositivismStage.ResultStages or ComtePositivismStage.ResultAnomaly
            or ComtePositivismStage.ResultKept => [ComtePositivismAction.Leave],
        ComtePositivismStage.RedesignedAct2A =>
            [ComtePositivismAction.ChooseAct2StageModel, ComtePositivismAction.ChooseAct2RecordAnomalies, ComtePositivismAction.ChooseAct2SacrificeOx],
        ComtePositivismStage.RedesignedAct2B =>
            [ComtePositivismAction.ConfirmAct2ThreeColumnJournal, ComtePositivismAction.ConfirmAct2FarewellFromB],
        ComtePositivismStage.RedesignedAct2C =>
            [ComtePositivismAction.ConfirmAct2RecordAnomalies],
        ComtePositivismStage.RedesignedAct2D =>
            [ComtePositivismAction.ConfirmAct2FarewellFromD],
        ComtePositivismStage.RedesignedAct3A =>
            [ComtePositivismAction.ChooseAct3StageModel, ComtePositivismAction.ChooseAct3AnomalyArchive, ComtePositivismAction.ChooseAct3SacrificeOx],
        ComtePositivismStage.RedesignedAct3B =>
            [ComtePositivismAction.ConfirmAct3ThreeColumnJournal, ComtePositivismAction.ConfirmAct3FarewellFromB],
        ComtePositivismStage.RedesignedAct3C =>
            [ComtePositivismAction.ConfirmAct3AnomalyArchive],
        ComtePositivismStage.RedesignedAct3D =>
            [ComtePositivismAction.ConfirmAct3FarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(ComtePositivismState state, ComtePositivismAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != ComtePositivismAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(ComtePositivismState state, ComtePositivismAction action)
    {
        switch (action)
        {
            case ComtePositivismAction.ThreeStages:
                state.Standard = ComtePositivismStandard.Stages;
                state.EdgeCommitted = true;
                state.Stage = ComtePositivismStage.ResultStages;
                break;
            case ComtePositivismAction.KeepAnomaly:
                state.Standard = ComtePositivismStandard.Anomaly;
                state.EdgeCommitted = true;
                state.Stage = ComtePositivismStage.ResultAnomaly;
                break;
            case ComtePositivismAction.KeepBacon:
                state.Standard = ComtePositivismStandard.Baconian;
                state.QuestionDeclined = true;
                state.Stage = ComtePositivismStage.ResultKept;
                break;
            case ComtePositivismAction.Leave:
                state.Closed = true;
                break;
            case ComtePositivismAction.ChooseAct2StageModel:
                state.Stage = ComtePositivismStage.RedesignedAct2B;
                break;
            case ComtePositivismAction.ChooseAct2RecordAnomalies:
                state.Stage = ComtePositivismStage.RedesignedAct2C;
                break;
            case ComtePositivismAction.ChooseAct2SacrificeOx:
                state.Stage = ComtePositivismStage.RedesignedAct2D;
                break;
            case ComtePositivismAction.ConfirmAct2ThreeColumnJournal:
                state.Standard = ComtePositivismStandard.Stages;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case ComtePositivismAction.ConfirmAct2RecordAnomalies:
                state.Standard = ComtePositivismStandard.Anomaly;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case ComtePositivismAction.ConfirmAct2FarewellFromB:
            case ComtePositivismAction.ConfirmAct2FarewellFromD:
                state.QuestionDeclined = true;
                state.Closed = true;
                break;
            case ComtePositivismAction.ChooseAct3StageModel:
                state.Stage = ComtePositivismStage.RedesignedAct3B;
                break;
            case ComtePositivismAction.ChooseAct3AnomalyArchive:
                state.Stage = ComtePositivismStage.RedesignedAct3C;
                break;
            case ComtePositivismAction.ChooseAct3SacrificeOx:
                state.Stage = ComtePositivismStage.RedesignedAct3D;
                break;
            case ComtePositivismAction.ConfirmAct3ThreeColumnJournal:
                state.Standard = ComtePositivismStandard.Stages;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case ComtePositivismAction.ConfirmAct3AnomalyArchive:
                state.Standard = ComtePositivismStandard.Anomaly;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case ComtePositivismAction.ConfirmAct3FarewellFromB:
            case ComtePositivismAction.ConfirmAct3FarewellFromD:
                state.QuestionDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = ComtePositivismAction.None;
    }

    public static bool TryCommitPending(ComtePositivismState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == ComtePositivismAction.None) return false;
        ComtePositivismAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is ComtePositivismAction.ThreeStages or ComtePositivismAction.KeepAnomaly;
        bool declines = action == ComtePositivismAction.KeepBacon;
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

    public static bool IsRouteConsistent(ComtePositivismState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (!state.RoutePlaced && !journey.CompletedEdgeIds.Contains(ComtePositivismState.RequiredEdgeId)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        bool atSource = journey.CurrentNodeId == ComtePositivismState.SourceNodeId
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
                && journey.CurrentNodeId == ComtePositivismState.AdoptedNodeId;
        }
        bool declined = state.FixedMode
            ? journey.DeclinedFixedActs.Contains(state.ActIndex)
            : journey.ResolvedQuestionActs.Contains(state.ActIndex);
        return !adopted && journey.LastFixedAct == state.ActIndex && declined && atSource;
    }

    public static string DescriptionKey(ComtePositivismState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(ComtePositivismStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(ComtePositivismAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
