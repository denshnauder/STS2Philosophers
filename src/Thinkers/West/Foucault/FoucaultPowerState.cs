using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum FoucaultPowerStage
{
    Invitation, ResultPower, ResultDiscipline, ResultKept, Benjamin,
    // ENC-234 redesigned Act 2 fixed (4 pages) and Act 3 fixed (4 pages), Version == 3.
    RedesignedAct2A,
    RedesignedAct2B,
    RedesignedAct2C,
    RedesignedAct2D,
    RedesignedAct3A,
    RedesignedAct3B,
    RedesignedAct3C,
    RedesignedAct3D,
}
internal enum FoucaultPowerAction
{
    None = 0,
    PowerKnowledge = 1,
    Discipline = 2,
    KeepNietzsche = 3,
    Leave = 4,
    BenjaminHistory = 5,
    // ENC-234 Act 2 fixed actions.
    ChooseAct2RemovePeephole = 6,
    ChooseAct2AuditRollCall = 7,
    ChooseAct2KeepPeephole = 8,
    ConfirmAct2Peephole = 9,
    ConfirmAct2FarewellFromB = 10,
    ConfirmAct2AuditRollCall = 11,
    ConfirmAct2FarewellFromC = 12,
    ConfirmAct2FarewellFromD = 13,
    // ENC-234 Act 3 fixed actions.
    ChooseAct3ExposePowerKnowledge = 14,
    ChooseAct3MapDiscipline = 15,
    ChooseAct3KeepScoring = 16,
    ConfirmAct3Peephole = 17,
    ConfirmAct3FarewellFromB = 18,
    ConfirmAct3MapDiscipline = 19,
    ConfirmAct3FarewellFromD = 20,
}
internal enum FoucaultPowerStandard { None, Power, Discipline, Nietzschean }

internal sealed class FoucaultPowerState : IJsonOnDeserialized
{
    public const int CurrentVersion = 2;
    public const int RedesignedVersion = 3;
    public const string SourceNodeId = "FRIEDRICH_NIETZSCHE__HISTORY_AND_POWER__CORE";
    public const string AdoptedNodeId = "MICHEL_FOUCAULT__HISTORY_AND_POWER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_063";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool RoutePlaced { get; set; }
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public FoucaultPowerStage Stage { get; set; }
    public FoucaultPowerAction PendingAction { get; set; }
    public List<FoucaultPowerAction> ConfirmedActions { get; set; } = [];
    public FoucaultPowerStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool RemovalApplied { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public bool LegacyNestedBenjamin { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsPeephole => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(FoucaultPowerAction.ConfirmAct2Peephole)
            || ConfirmedActions.Contains(FoucaultPowerAction.ConfirmAct3Peephole));

    [JsonIgnore]
    public bool GrantsDeckRemoval => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(FoucaultPowerAction.ConfirmAct3MapDiscipline);

    [JsonIgnore]
    public bool OpensArendtAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(FoucaultPowerAction.ConfirmAct2Peephole);

    [JsonIgnore]
    public bool OpensButlerAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(FoucaultPowerAction.ConfirmAct2AuditRollCall);

    [JsonIgnore]
    public bool OpensBenjaminPool => OpensArendtAct3 || OpensButlerAct3;

    public static FoucaultPowerState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static FoucaultPowerState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static FoucaultPowerState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = FoucaultPowerStage.RedesignedAct2A,
        PendingAction = FoucaultPowerAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public static FoucaultPowerState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = FoucaultPowerStage.RedesignedAct3A,
        PendingAction = FoucaultPowerAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        if (Version == 1)
        {
            LegacyNestedBenjamin = true;
            Version = CurrentVersion;
        }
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
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is < 2 or > 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != FoucaultPowerAction.None
                || PendingAction != FoucaultPowerAction.None
                    && !FoucaultPowerFlow.Options(Stage).Contains(PendingAction))
                return false;
            FoucaultPowerState replay = ActIndex == 2
                ? CreateRedesignedAct2(InstanceId)
                : CreateRedesignedAct3(InstanceId);
            foreach (FoucaultPowerAction action in ConfirmedActions)
            {
                if (replay.Closed || !FoucaultPowerFlow.Options(replay.Stage).Contains(action)) return false;
                FoucaultPowerFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted
                && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != FoucaultPowerAction.None
            || PendingAction != FoucaultPowerAction.None
                && !FoucaultPowerFlow.VisibleOptions(this).Contains(PendingAction)) return false;
        var legacyReplay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (FoucaultPowerAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !FoucaultPowerFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            FoucaultPowerFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Standard == legacyReplay.Standard && EdgeCommitted == legacyReplay.EdgeCommitted
            && FixedDeclined == legacyReplay.FixedDeclined && Closed == legacyReplay.Closed;
    }
}

internal static class FoucaultPowerFlow
{
    public static IReadOnlyList<FoucaultPowerAction> Options(FoucaultPowerStage stage) => stage switch
    {
        FoucaultPowerStage.Invitation =>
            [FoucaultPowerAction.PowerKnowledge, FoucaultPowerAction.Discipline,
                FoucaultPowerAction.KeepNietzsche],
        FoucaultPowerStage.ResultPower or FoucaultPowerStage.ResultDiscipline
            or FoucaultPowerStage.ResultKept =>
            [FoucaultPowerAction.BenjaminHistory, FoucaultPowerAction.Leave],
        FoucaultPowerStage.Benjamin => [FoucaultPowerAction.Leave],
        FoucaultPowerStage.RedesignedAct2A =>
            [FoucaultPowerAction.ChooseAct2RemovePeephole, FoucaultPowerAction.ChooseAct2AuditRollCall, FoucaultPowerAction.ChooseAct2KeepPeephole],
        FoucaultPowerStage.RedesignedAct2B =>
            [FoucaultPowerAction.ConfirmAct2Peephole, FoucaultPowerAction.ConfirmAct2FarewellFromB],
        FoucaultPowerStage.RedesignedAct2C =>
            [FoucaultPowerAction.ConfirmAct2AuditRollCall, FoucaultPowerAction.ConfirmAct2FarewellFromC],
        FoucaultPowerStage.RedesignedAct2D =>
            [FoucaultPowerAction.ConfirmAct2FarewellFromD],
        FoucaultPowerStage.RedesignedAct3A =>
            [FoucaultPowerAction.ChooseAct3ExposePowerKnowledge, FoucaultPowerAction.ChooseAct3MapDiscipline, FoucaultPowerAction.ChooseAct3KeepScoring],
        FoucaultPowerStage.RedesignedAct3B =>
            [FoucaultPowerAction.ConfirmAct3Peephole, FoucaultPowerAction.ConfirmAct3FarewellFromB],
        FoucaultPowerStage.RedesignedAct3C =>
            [FoucaultPowerAction.ConfirmAct3MapDiscipline],
        FoucaultPowerStage.RedesignedAct3D =>
            [FoucaultPowerAction.ConfirmAct3FarewellFromD],
        _ => [],
    };

    public static IReadOnlyList<FoucaultPowerAction> VisibleOptions(FoucaultPowerState state) =>
        Options(state.Stage)
            .Where(action => action != FoucaultPowerAction.BenjaminHistory
                || state.LegacyNestedBenjamin || state.Stage == FoucaultPowerStage.Benjamin)
            .ToArray();

    public static bool TryPrepare(FoucaultPowerState state, FoucaultPowerAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != FoucaultPowerAction.None
            || !VisibleOptions(state).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(FoucaultPowerState state, FoucaultPowerAction action)
    {
        switch (action)
        {
            case FoucaultPowerAction.PowerKnowledge:
                state.Standard = FoucaultPowerStandard.Power;
                state.EdgeCommitted = true;
                state.Stage = FoucaultPowerStage.ResultPower;
                break;
            case FoucaultPowerAction.Discipline:
                state.Standard = FoucaultPowerStandard.Discipline;
                state.EdgeCommitted = true;
                state.Stage = FoucaultPowerStage.ResultDiscipline;
                break;
            case FoucaultPowerAction.KeepNietzsche:
                state.Standard = FoucaultPowerStandard.Nietzschean;
                state.FixedDeclined = true;
                state.Stage = FoucaultPowerStage.ResultKept;
                break;
            case FoucaultPowerAction.BenjaminHistory:
                state.Stage = FoucaultPowerStage.Benjamin;
                break;
            case FoucaultPowerAction.Leave:
                state.Closed = true;
                break;
            case FoucaultPowerAction.ChooseAct2RemovePeephole:
                state.Stage = FoucaultPowerStage.RedesignedAct2B;
                break;
            case FoucaultPowerAction.ChooseAct2AuditRollCall:
                state.Stage = FoucaultPowerStage.RedesignedAct2C;
                break;
            case FoucaultPowerAction.ChooseAct2KeepPeephole:
                state.Stage = FoucaultPowerStage.RedesignedAct2D;
                break;
            case FoucaultPowerAction.ConfirmAct2Peephole:
                state.Standard = FoucaultPowerStandard.Power;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FoucaultPowerAction.ConfirmAct2AuditRollCall:
                state.Standard = FoucaultPowerStandard.Discipline;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FoucaultPowerAction.ConfirmAct2FarewellFromB:
            case FoucaultPowerAction.ConfirmAct2FarewellFromC:
            case FoucaultPowerAction.ConfirmAct2FarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case FoucaultPowerAction.ChooseAct3ExposePowerKnowledge:
                state.Stage = FoucaultPowerStage.RedesignedAct3B;
                break;
            case FoucaultPowerAction.ChooseAct3MapDiscipline:
                state.Stage = FoucaultPowerStage.RedesignedAct3C;
                break;
            case FoucaultPowerAction.ChooseAct3KeepScoring:
                state.Stage = FoucaultPowerStage.RedesignedAct3D;
                break;
            case FoucaultPowerAction.ConfirmAct3Peephole:
                state.Standard = FoucaultPowerStandard.Power;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FoucaultPowerAction.ConfirmAct3MapDiscipline:
                state.Standard = FoucaultPowerStandard.Discipline;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case FoucaultPowerAction.ConfirmAct3FarewellFromB:
            case FoucaultPowerAction.ConfirmAct3FarewellFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = FoucaultPowerAction.None;
    }

    public static bool TryCommitPending(FoucaultPowerState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == FoucaultPowerAction.None) return false;
        FoucaultPowerAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is FoucaultPowerAction.ConfirmAct2Peephole
                or FoucaultPowerAction.ConfirmAct2AuditRollCall
                or FoucaultPowerAction.ConfirmAct3Peephole
                or FoucaultPowerAction.ConfirmAct3MapDiscipline)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action is FoucaultPowerAction.ConfirmAct2FarewellFromB
                or FoucaultPowerAction.ConfirmAct2FarewellFromC
                or FoucaultPowerAction.ConfirmAct2FarewellFromD
                or FoucaultPowerAction.ConfirmAct3FarewellFromB
                or FoucaultPowerAction.ConfirmAct3FarewellFromD)
            {
                int declinedAct = state.ActIndex == 2 ? 2 : 3;
                if (!journey.DeclinedFixedActs.Contains(declinedAct))
                    graph.TryDecline(journey, "Fixed", declinedAct);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is FoucaultPowerAction.PowerKnowledge or FoucaultPowerAction.Discipline;
        bool declines = action == FoucaultPowerAction.KeepNietzsche;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        if (declines && !journey.DeclinedFixedActs.Contains(declineAct)
            && !graph.TryDecline(journey, "Fixed", declineAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(FoucaultPowerState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == (state.RoutePlaced ? state.ActIndex : 2)
                && !adopted && !journey.DeclinedFixedActs.Contains(declineAct)
                && (journey.CurrentNodeId == FoucaultPowerState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == FoucaultPowerState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == declineAct && journey.DeclinedFixedActs.Contains(declineAct)
            && (journey.CurrentNodeId == FoucaultPowerState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(FoucaultPowerState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(FoucaultPowerStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(FoucaultPowerAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
