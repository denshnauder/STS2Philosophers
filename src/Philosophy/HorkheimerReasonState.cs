using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum HorkheimerReasonStage
{
    Invitation, ResultReason, ResultCulture, ResultKept,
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
internal enum HorkheimerReasonAction
{
    None, InstrumentalReason, CultureIndustry, KeepMarx, Leave,
    // ENC-234 Act 2 fixed actions.
    ChooseAct2NegativeCritique,
    ChooseAct2PublicDebate,
    ChooseAct2AllowPunchCards,
    ConfirmAct2PunchCard,
    ConfirmAct2FarewellFromB,
    ConfirmAct2PublicDebate,
    ConfirmAct2FarewellFromC,
    ConfirmAct2FarewellFromD,
    // ENC-234 Act 3 fixed actions.
    ChooseAct3TearEfficiency,
    ChooseAct3ExposeCultureIndustry,
    ChooseAct3IgnoreAll,
    ConfirmAct3PunchCard,
    ConfirmAct3FarewellFromB,
    ConfirmAct3ExposeCulture,
    ConfirmAct3FarewellFromD,
}
internal enum HorkheimerReasonStandard { None, Reason, Culture, Marxian }

internal sealed class HorkheimerReasonState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "KARL_MARX__HISTORY_AND_POWER__EARLY";
    public const string AdoptedNodeId = "MAX_HORKHEIMER__HISTORY_AND_POWER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_084";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool RoutePlaced { get; set; }
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public HorkheimerReasonStage Stage { get; set; }
    public HorkheimerReasonAction PendingAction { get; set; }
    public List<HorkheimerReasonAction> ConfirmedActions { get; set; } = [];
    public HorkheimerReasonStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool RemovalApplied { get; set; }

    public int ActIndex { get; set; } = 1;
    public int OpeningFixedAct { get; set; }
    public string EdgeId { get; set; } = CompletionEdgeId;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsPunchCard => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(HorkheimerReasonAction.ConfirmAct2PunchCard)
            || ConfirmedActions.Contains(HorkheimerReasonAction.ConfirmAct3PunchCard));

    [JsonIgnore]
    public bool GrantsDeckRemoval => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(HorkheimerReasonAction.ConfirmAct3ExposeCulture);

    [JsonIgnore]
    public bool OpensAdornoAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(HorkheimerReasonAction.ConfirmAct2PunchCard);

    [JsonIgnore]
    public bool OpensHabermasAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(HorkheimerReasonAction.ConfirmAct2PublicDebate);

    public static HorkheimerReasonState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static HorkheimerReasonState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static HorkheimerReasonState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = HorkheimerReasonStage.RedesignedAct2A,
        PendingAction = HorkheimerReasonAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public static HorkheimerReasonState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = HorkheimerReasonStage.RedesignedAct3A,
        PendingAction = HorkheimerReasonAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        if (OpeningFixedAct is < 0 or > 3) OpeningFixedAct = 0;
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
                || Closed && PendingAction != HorkheimerReasonAction.None
                || PendingAction != HorkheimerReasonAction.None
                    && !HorkheimerReasonFlow.Options(Stage).Contains(PendingAction))
                return false;
            HorkheimerReasonState replay = ActIndex == 2
                ? CreateRedesignedAct2(InstanceId)
                : CreateRedesignedAct3(InstanceId);
            foreach (HorkheimerReasonAction action in ConfirmedActions)
            {
                if (replay.Closed || !HorkheimerReasonFlow.Options(replay.Stage).Contains(action)) return false;
                HorkheimerReasonFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted
                && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != HorkheimerReasonAction.None
            || PendingAction != HorkheimerReasonAction.None
                && !HorkheimerReasonFlow.Options(Stage).Contains(PendingAction)) return false;
        var legacyReplay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (HorkheimerReasonAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !HorkheimerReasonFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            HorkheimerReasonFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Standard == legacyReplay.Standard && EdgeCommitted == legacyReplay.EdgeCommitted
            && FixedDeclined == legacyReplay.FixedDeclined && Closed == legacyReplay.Closed;
    }
}

internal static class HorkheimerReasonFlow
{
    public static IReadOnlyList<HorkheimerReasonAction> Options(HorkheimerReasonStage stage) => stage switch
    {
        HorkheimerReasonStage.Invitation =>
            [HorkheimerReasonAction.InstrumentalReason, HorkheimerReasonAction.CultureIndustry,
                HorkheimerReasonAction.KeepMarx],
        HorkheimerReasonStage.ResultReason or HorkheimerReasonStage.ResultCulture
            or HorkheimerReasonStage.ResultKept =>
            [HorkheimerReasonAction.Leave],
        HorkheimerReasonStage.RedesignedAct2A =>
            [HorkheimerReasonAction.ChooseAct2NegativeCritique, HorkheimerReasonAction.ChooseAct2PublicDebate, HorkheimerReasonAction.ChooseAct2AllowPunchCards],
        HorkheimerReasonStage.RedesignedAct2B =>
            [HorkheimerReasonAction.ConfirmAct2PunchCard, HorkheimerReasonAction.ConfirmAct2FarewellFromB],
        HorkheimerReasonStage.RedesignedAct2C =>
            [HorkheimerReasonAction.ConfirmAct2PublicDebate, HorkheimerReasonAction.ConfirmAct2FarewellFromC],
        HorkheimerReasonStage.RedesignedAct2D =>
            [HorkheimerReasonAction.ConfirmAct2FarewellFromD],
        HorkheimerReasonStage.RedesignedAct3A =>
            [HorkheimerReasonAction.ChooseAct3TearEfficiency, HorkheimerReasonAction.ChooseAct3ExposeCultureIndustry, HorkheimerReasonAction.ChooseAct3IgnoreAll],
        HorkheimerReasonStage.RedesignedAct3B =>
            [HorkheimerReasonAction.ConfirmAct3PunchCard, HorkheimerReasonAction.ConfirmAct3FarewellFromB],
        HorkheimerReasonStage.RedesignedAct3C =>
            [HorkheimerReasonAction.ConfirmAct3ExposeCulture],
        HorkheimerReasonStage.RedesignedAct3D =>
            [HorkheimerReasonAction.ConfirmAct3FarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(HorkheimerReasonState state, HorkheimerReasonAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != HorkheimerReasonAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(HorkheimerReasonState state, HorkheimerReasonAction action)
    {
        switch (action)
        {
            case HorkheimerReasonAction.InstrumentalReason:
                state.Standard = HorkheimerReasonStandard.Reason;
                state.EdgeCommitted = true;
                state.Stage = HorkheimerReasonStage.ResultReason;
                break;
            case HorkheimerReasonAction.CultureIndustry:
                state.Standard = HorkheimerReasonStandard.Culture;
                state.EdgeCommitted = true;
                state.Stage = HorkheimerReasonStage.ResultCulture;
                break;
            case HorkheimerReasonAction.KeepMarx:
                state.Standard = HorkheimerReasonStandard.Marxian;
                state.FixedDeclined = true;
                state.Stage = HorkheimerReasonStage.ResultKept;
                break;
            case HorkheimerReasonAction.Leave:
                state.Closed = true;
                break;
            case HorkheimerReasonAction.ChooseAct2NegativeCritique:
                state.Stage = HorkheimerReasonStage.RedesignedAct2B;
                break;
            case HorkheimerReasonAction.ChooseAct2PublicDebate:
                state.Stage = HorkheimerReasonStage.RedesignedAct2C;
                break;
            case HorkheimerReasonAction.ChooseAct2AllowPunchCards:
                state.Stage = HorkheimerReasonStage.RedesignedAct2D;
                break;
            case HorkheimerReasonAction.ConfirmAct2PunchCard:
                state.Standard = HorkheimerReasonStandard.Reason;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HorkheimerReasonAction.ConfirmAct2PublicDebate:
                state.Standard = HorkheimerReasonStandard.Culture;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HorkheimerReasonAction.ConfirmAct2FarewellFromB:
            case HorkheimerReasonAction.ConfirmAct2FarewellFromC:
            case HorkheimerReasonAction.ConfirmAct2FarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case HorkheimerReasonAction.ChooseAct3TearEfficiency:
                state.Stage = HorkheimerReasonStage.RedesignedAct3B;
                break;
            case HorkheimerReasonAction.ChooseAct3ExposeCultureIndustry:
                state.Stage = HorkheimerReasonStage.RedesignedAct3C;
                break;
            case HorkheimerReasonAction.ChooseAct3IgnoreAll:
                state.Stage = HorkheimerReasonStage.RedesignedAct3D;
                break;
            case HorkheimerReasonAction.ConfirmAct3PunchCard:
                state.Standard = HorkheimerReasonStandard.Reason;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HorkheimerReasonAction.ConfirmAct3ExposeCulture:
                state.Standard = HorkheimerReasonStandard.Culture;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case HorkheimerReasonAction.ConfirmAct3FarewellFromB:
            case HorkheimerReasonAction.ConfirmAct3FarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = HorkheimerReasonAction.None;
    }

    public static bool TryCommitPending(HorkheimerReasonState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == HorkheimerReasonAction.None) return false;
        HorkheimerReasonAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is HorkheimerReasonAction.ConfirmAct2PunchCard
                or HorkheimerReasonAction.ConfirmAct2PublicDebate
                or HorkheimerReasonAction.ConfirmAct3PunchCard
                or HorkheimerReasonAction.ConfirmAct3ExposeCulture)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action is HorkheimerReasonAction.ConfirmAct2FarewellFromB
                or HorkheimerReasonAction.ConfirmAct2FarewellFromC
                or HorkheimerReasonAction.ConfirmAct2FarewellFromD
                or HorkheimerReasonAction.ConfirmAct3FarewellFromB
                or HorkheimerReasonAction.ConfirmAct3FarewellFromD)
            {
                int declinedAct = state.ActIndex == 2 ? 2 : 3;
                if (!journey.DeclinedFixedActs.Contains(declinedAct))
                    graph.TryDecline(journey, "Fixed", declinedAct);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is HorkheimerReasonAction.InstrumentalReason or HorkheimerReasonAction.CultureIndustry;
        bool declines = action == HorkheimerReasonAction.KeepMarx;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        int declineAct = state.RoutePlaced
            ? (state.OpeningFixedAct > 0 && state.OpeningFixedAct < state.ActIndex
                ? Math.Min(3, state.OpeningFixedAct + 1)
                : state.ActIndex)
            : 3;
        if (declines && !journey.DeclinedFixedActs.Contains(declineAct)
            && !graph.TryDecline(journey, "Fixed", declineAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(HorkheimerReasonState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int opening = state.RoutePlaced
            ? (state.OpeningFixedAct > 0 ? state.OpeningFixedAct : state.ActIndex)
            : 2;
        int completed = state.RoutePlaced
            ? (state.OpeningFixedAct > 0 && state.OpeningFixedAct < state.ActIndex
                ? Math.Min(3, state.OpeningFixedAct + 1)
                : state.ActIndex)
            : 3;
        int legacyCompleted = Math.Min(3, opening + 1);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == opening && !adopted && !journey.DeclinedFixedActs.Contains(completed)
                && (journey.CurrentNodeId == HorkheimerReasonState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted
                && (journey.LastFixedAct == completed || journey.LastFixedAct == legacyCompleted)
                && journey.CurrentNodeId == HorkheimerReasonState.AdoptedNodeId;
        bool declinedRecorded = journey.LastFixedAct == completed && journey.DeclinedFixedActs.Contains(completed)
            || journey.LastFixedAct == legacyCompleted && journey.DeclinedFixedActs.Contains(legacyCompleted);
        return !adopted && declinedRecorded
            && (journey.CurrentNodeId == HorkheimerReasonState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(HorkheimerReasonState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(HorkheimerReasonStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(HorkheimerReasonAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
