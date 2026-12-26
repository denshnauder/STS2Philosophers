using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum NietzscheRevaluationStage
{
    Invitation, ResultRevalue, ResultGenealogy, ResultKept,
    // ENC-234 redesigned Act 1 ? (3 pages) and Act 2 fixed (4 pages), Version == 2.
    RedesignedAct1A,
    RedesignedAct1B,
    RedesignedAct1C,
    RedesignedAct2A,
    RedesignedAct2B,
    RedesignedAct2C,
    RedesignedAct2D,
    // ENC-236 redesigned Act 3 fixed (4 pages) after Schopenhauer.
    RedesignedAct3A,
    RedesignedAct3B,
    RedesignedAct3C,
    RedesignedAct3D,
}
internal enum NietzscheRevaluationAction
{
    None, RevalueAllValues, GenealogyExposure, KeepRousseau, Leave,
    ChooseAct1QuestionVirtue,
    ChooseAct1DeferPlaque,
    ConfirmAct1PriceTag,
    ConfirmAct1DeclineFromB,
    ConfirmAct1Defer,
    ChooseAct2SmashPlaque,
    ChooseAct2TraceGenealogy,
    ChooseAct2KeepPlaque,
    ConfirmAct2PriceTag,
    ConfirmAct2FarewellFromB,
    ConfirmAct2TraceGenealogy,
    ConfirmAct2FarewellFromC,
    ConfirmAct2FarewellFromD,
    ChooseAct3Revalue,
    ChooseAct3Genealogy,
    ChooseAct3KeepLaw,
    ConfirmAct3PriceTag,
    ConfirmAct3DeclineFromB,
    ConfirmAct3Genealogy,
    ConfirmAct3DeclineFromD,
}
internal enum NietzscheRevaluationStandard { None, Revaluation, Genealogy, Rousseauvian }

internal sealed class NietzscheRevaluationState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "ROUSSEAU__HISTORY_AND_POWER__CORE";
    public const string AdoptedNodeId = "FRIEDRICH_NIETZSCHE__HISTORY_AND_POWER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_062";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool RoutePlaced { get; set; }
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public NietzscheRevaluationStage Stage { get; set; }
    public NietzscheRevaluationAction PendingAction { get; set; }
    public List<NietzscheRevaluationAction> ConfirmedActions { get; set; } = [];
    public NietzscheRevaluationStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsPriceTag => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct1PriceTag)
            || ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct2PriceTag)
            || ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct3PriceTag));

    [JsonIgnore]
    public bool OpensCamusAct3 => IsRedesigned && ActIndex == 3 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct3PriceTag)
            || ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct3Genealogy));

    [JsonIgnore]
    public bool OpensFoucaultAct2 => IsRedesigned && ActIndex == 1 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct1PriceTag);

    [JsonIgnore]
    public bool OpensFoucaultAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct2PriceTag)
            || ConfirmedActions.Contains(NietzscheRevaluationAction.ConfirmAct2TraceGenealogy));

    public static NietzscheRevaluationState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static NietzscheRevaluationState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static NietzscheRevaluationState CreateRedesignedAct1(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 1,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = NietzscheRevaluationStage.RedesignedAct1A,
        PendingAction = NietzscheRevaluationAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public static NietzscheRevaluationState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = NietzscheRevaluationStage.RedesignedAct2A,
        PendingAction = NietzscheRevaluationAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public static NietzscheRevaluationState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        EdgeId = "WESTERN_EDGE_151",
        RoutePlaced = true,
        Stage = NietzscheRevaluationStage.RedesignedAct3A,
        PendingAction = NietzscheRevaluationAction.None,
        ConfirmedActions = [],
        Closed = false,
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
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is < 1 or > 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != NietzscheRevaluationAction.None
                || PendingAction != NietzscheRevaluationAction.None
                    && !NietzscheRevaluationFlow.Options(Stage).Contains(PendingAction))
                return false;
            NietzscheRevaluationState replay = ActIndex switch
            {
                1 => CreateRedesignedAct1(InstanceId),
                2 => CreateRedesignedAct2(InstanceId),
                _ => CreateRedesignedAct3(InstanceId),
            };
            foreach (NietzscheRevaluationAction action in ConfirmedActions)
            {
                if (replay.Closed || !NietzscheRevaluationFlow.Options(replay.Stage).Contains(action)) return false;
                NietzscheRevaluationFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted
                && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != NietzscheRevaluationAction.None
            || PendingAction != NietzscheRevaluationAction.None
                && !NietzscheRevaluationFlow.Options(Stage).Contains(PendingAction)) return false;
        var legacyReplay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (NietzscheRevaluationAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !NietzscheRevaluationFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            NietzscheRevaluationFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Standard == legacyReplay.Standard && EdgeCommitted == legacyReplay.EdgeCommitted
            && FixedDeclined == legacyReplay.FixedDeclined && Closed == legacyReplay.Closed;
    }
}

internal static class NietzscheRevaluationFlow
{
    public static IReadOnlyList<NietzscheRevaluationAction> Options(NietzscheRevaluationStage stage) => stage switch
    {
        NietzscheRevaluationStage.Invitation =>
            [NietzscheRevaluationAction.RevalueAllValues, NietzscheRevaluationAction.GenealogyExposure,
                NietzscheRevaluationAction.KeepRousseau],
        NietzscheRevaluationStage.ResultRevalue or NietzscheRevaluationStage.ResultGenealogy
            or NietzscheRevaluationStage.ResultKept => [NietzscheRevaluationAction.Leave],
        NietzscheRevaluationStage.RedesignedAct1A =>
            [NietzscheRevaluationAction.ChooseAct1QuestionVirtue, NietzscheRevaluationAction.ChooseAct1DeferPlaque],
        NietzscheRevaluationStage.RedesignedAct1B =>
            [NietzscheRevaluationAction.ConfirmAct1PriceTag, NietzscheRevaluationAction.ConfirmAct1DeclineFromB],
        NietzscheRevaluationStage.RedesignedAct1C =>
            [NietzscheRevaluationAction.ConfirmAct1Defer],
        NietzscheRevaluationStage.RedesignedAct2A =>
            [NietzscheRevaluationAction.ChooseAct2SmashPlaque, NietzscheRevaluationAction.ChooseAct2TraceGenealogy, NietzscheRevaluationAction.ChooseAct2KeepPlaque],
        NietzscheRevaluationStage.RedesignedAct2B =>
            [NietzscheRevaluationAction.ConfirmAct2PriceTag, NietzscheRevaluationAction.ConfirmAct2FarewellFromB],
        NietzscheRevaluationStage.RedesignedAct2C =>
            [NietzscheRevaluationAction.ConfirmAct2TraceGenealogy, NietzscheRevaluationAction.ConfirmAct2FarewellFromC],
        NietzscheRevaluationStage.RedesignedAct2D =>
            [NietzscheRevaluationAction.ConfirmAct2FarewellFromD],
        NietzscheRevaluationStage.RedesignedAct3A =>
            [NietzscheRevaluationAction.ChooseAct3Revalue, NietzscheRevaluationAction.ChooseAct3Genealogy, NietzscheRevaluationAction.ChooseAct3KeepLaw],
        NietzscheRevaluationStage.RedesignedAct3B =>
            [NietzscheRevaluationAction.ConfirmAct3PriceTag, NietzscheRevaluationAction.ConfirmAct3DeclineFromB],
        NietzscheRevaluationStage.RedesignedAct3C =>
            [NietzscheRevaluationAction.ConfirmAct3Genealogy],
        NietzscheRevaluationStage.RedesignedAct3D =>
            [NietzscheRevaluationAction.ConfirmAct3DeclineFromD],
        _ => [],
    };

    public static bool TryPrepare(NietzscheRevaluationState state, NietzscheRevaluationAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != NietzscheRevaluationAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(NietzscheRevaluationState state, NietzscheRevaluationAction action)
    {
        switch (action)
        {
            case NietzscheRevaluationAction.RevalueAllValues:
                state.Standard = NietzscheRevaluationStandard.Revaluation;
                state.EdgeCommitted = true;
                state.Stage = NietzscheRevaluationStage.ResultRevalue;
                break;
            case NietzscheRevaluationAction.GenealogyExposure:
                state.Standard = NietzscheRevaluationStandard.Genealogy;
                state.EdgeCommitted = true;
                state.Stage = NietzscheRevaluationStage.ResultGenealogy;
                break;
            case NietzscheRevaluationAction.KeepRousseau:
                state.Standard = NietzscheRevaluationStandard.Rousseauvian;
                state.FixedDeclined = true;
                state.Stage = NietzscheRevaluationStage.ResultKept;
                break;
            case NietzscheRevaluationAction.Leave:
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ChooseAct1QuestionVirtue:
                state.Stage = NietzscheRevaluationStage.RedesignedAct1B;
                break;
            case NietzscheRevaluationAction.ChooseAct1DeferPlaque:
                state.Stage = NietzscheRevaluationStage.RedesignedAct1C;
                break;
            case NietzscheRevaluationAction.ConfirmAct1PriceTag:
                state.Standard = NietzscheRevaluationStandard.Revaluation;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ConfirmAct1DeclineFromB:
            case NietzscheRevaluationAction.ConfirmAct1Defer:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ChooseAct2SmashPlaque:
                state.Stage = NietzscheRevaluationStage.RedesignedAct2B;
                break;
            case NietzscheRevaluationAction.ChooseAct2TraceGenealogy:
                state.Stage = NietzscheRevaluationStage.RedesignedAct2C;
                break;
            case NietzscheRevaluationAction.ChooseAct2KeepPlaque:
                state.Stage = NietzscheRevaluationStage.RedesignedAct2D;
                break;
            case NietzscheRevaluationAction.ConfirmAct2PriceTag:
                state.Standard = NietzscheRevaluationStandard.Revaluation;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ConfirmAct2TraceGenealogy:
                state.Standard = NietzscheRevaluationStandard.Genealogy;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ConfirmAct2FarewellFromB:
            case NietzscheRevaluationAction.ConfirmAct2FarewellFromC:
            case NietzscheRevaluationAction.ConfirmAct2FarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ChooseAct3Revalue:
                state.Stage = NietzscheRevaluationStage.RedesignedAct3B;
                break;
            case NietzscheRevaluationAction.ChooseAct3Genealogy:
                state.Stage = NietzscheRevaluationStage.RedesignedAct3C;
                break;
            case NietzscheRevaluationAction.ChooseAct3KeepLaw:
                state.Stage = NietzscheRevaluationStage.RedesignedAct3D;
                break;
            case NietzscheRevaluationAction.ConfirmAct3PriceTag:
                state.Standard = NietzscheRevaluationStandard.Revaluation;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ConfirmAct3Genealogy:
                state.Standard = NietzscheRevaluationStandard.Genealogy;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case NietzscheRevaluationAction.ConfirmAct3DeclineFromB:
            case NietzscheRevaluationAction.ConfirmAct3DeclineFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = NietzscheRevaluationAction.None;
    }

    public static bool TryCommitPending(NietzscheRevaluationState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == NietzscheRevaluationAction.None) return false;
        NietzscheRevaluationAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is NietzscheRevaluationAction.ConfirmAct1PriceTag
                or NietzscheRevaluationAction.ConfirmAct2PriceTag
                or NietzscheRevaluationAction.ConfirmAct2TraceGenealogy)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action is NietzscheRevaluationAction.ConfirmAct2FarewellFromB
                or NietzscheRevaluationAction.ConfirmAct2FarewellFromC
                or NietzscheRevaluationAction.ConfirmAct2FarewellFromD)
            {
                if (!journey.DeclinedFixedActs.Contains(2))
                    graph.TryDecline(journey, "Fixed", 2);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is NietzscheRevaluationAction.RevalueAllValues or NietzscheRevaluationAction.GenealogyExposure;
        bool declines = action == NietzscheRevaluationAction.KeepRousseau;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(NietzscheRevaluationState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int declined = state.ActIndex;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return (journey.LastFixedAct == state.ActIndex || state.EdgeId == "WESTERN_EDGE_151" && journey.LastFixedAct == 2) && !adopted && !journey.DeclinedFixedActs.Contains(declined)
                && (journey.CurrentNodeId == NietzscheRevaluationState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                && journey.CurrentNodeId == NietzscheRevaluationState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == state.ActIndex && journey.DeclinedFixedActs.Contains(declined)
            && (journey.CurrentNodeId == NietzscheRevaluationState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(NietzscheRevaluationState state) => state.Stage switch
    {
        NietzscheRevaluationStage.Invitation => "INVITATION",
        NietzscheRevaluationStage.ResultRevalue => "RESULT_REVALUE",
        NietzscheRevaluationStage.ResultGenealogy => "RESULT_GENEALOGY",
        NietzscheRevaluationStage.ResultKept when state.EdgeId == "WESTERN_EDGE_151" => "RESULT_KEPT_WILL",
        NietzscheRevaluationStage.ResultKept => "RESULT_KEPT",
        _ => UpperSnake(state.Stage.ToString()),
    };

    public static string StageKey(NietzscheRevaluationStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(NietzscheRevaluationAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
