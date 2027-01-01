using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum SartreExistenceStage
{
    Invitation, ResultExistence, ResultFreedom, ResultKept,
    RedesignedAct2A, RedesignedAct2B, RedesignedAct2C, RedesignedAct2D,
    RedesignedAct3A, RedesignedAct3B, RedesignedAct3C, RedesignedAct3D,
}
internal enum SartreExistenceAction
{
    None, ExistencePrecedesEssence, FreedomInSituation, KeepKierkegaard, Leave,
    ChooseAct2BearFreedom, ChooseAct2RecordLimits, ChooseAct2FlipCoin,
    ConfirmAct2UnsignedPass, ConfirmAct2DeclineFromB,
    ConfirmAct2MaxHp, ConfirmAct2DeclineFromC,
    ConfirmAct2DeclineFromD,
    ChooseAct3BearFreedom, ChooseAct3RecordLimits, ChooseAct3DrawLots,
    ConfirmAct3UnsignedPass, ConfirmAct3DeclineFromB,
    ConfirmAct3MaxHp,
    ConfirmAct3DeclineFromD,
}
internal enum SartreExistenceStandard { None, Existence, Freedom, Kierkegaardian }

/// <summary>
/// Kierkegaard's first-act room on the self-and-other line. The player either
/// takes the leap of faith, keeps the ethical universal, or stays with Socrates
/// and gives up the act's fixed slot.
/// </summary>
internal sealed class SartreExistenceState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const decimal SituationMaxHpReward = 6m;
    public const string SourceNodeId = "SOREN_KIERKEGAARD__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "JEAN_PAUL_SARTRE__SELF_AND_OTHER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_060";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    /// <summary>True when a route, not the default line, placed this room in its act.</summary>
    public bool RoutePlaced { get; set; }

    /// <summary>The node a route arrives from when it places this room.</summary>
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public SartreExistenceStage Stage { get; set; }
    public SartreExistenceAction PendingAction { get; set; }
    public List<SartreExistenceAction> ConfirmedActions { get; set; } = [];
    public SartreExistenceStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool GrantsUnsignedPass { get; set; }
    public bool NeedsMaxHpReward { get; set; }
    public bool MaxHpRewardApplied { get; set; }
    public bool OpensBeauvoirAct3 { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    public static SartreExistenceState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static SartreExistenceState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static SartreExistenceState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = SartreExistenceStage.RedesignedAct2A,
    };

    public static SartreExistenceState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        EdgeId = "WESTERN_EDGE_113",
        RoutePlaced = true,
        Stage = SartreExistenceStage.RedesignedAct3A,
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
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is not (2 or 3)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != SartreExistenceAction.None
                || PendingAction != SartreExistenceAction.None
                    && !SartreExistenceFlow.Options(Stage).Contains(PendingAction))
                return false;
            var r = ActIndex == 2 ? CreateRedesignedAct2(InstanceId) : CreateRedesignedAct3(InstanceId);
            foreach (SartreExistenceAction action in ConfirmedActions)
            {
                if (r.Closed || !SartreExistenceFlow.Options(r.Stage).Contains(action)) return false;
                SartreExistenceFlow.Apply(r, action);
            }
            return Stage == r.Stage && Closed == r.Closed
                && GrantsUnsignedPass == r.GrantsUnsignedPass
                && NeedsMaxHpReward == r.NeedsMaxHpReward
                && OpensBeauvoirAct3 == r.OpensBeauvoirAct3;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != SartreExistenceAction.None
            || PendingAction != SartreExistenceAction.None
                && !SartreExistenceFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (SartreExistenceAction action in ConfirmedActions)
        {
            if (replay.Closed || !SartreExistenceFlow.Options(replay.Stage).Contains(action)) return false;
            SartreExistenceFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class SartreExistenceFlow
{
    public static IReadOnlyList<SartreExistenceAction> Options(SartreExistenceStage stage) => stage switch
    {
        SartreExistenceStage.Invitation =>
            [SartreExistenceAction.ExistencePrecedesEssence, SartreExistenceAction.FreedomInSituation,
                SartreExistenceAction.KeepKierkegaard],
        SartreExistenceStage.ResultExistence or SartreExistenceStage.ResultFreedom
            or SartreExistenceStage.ResultKept => [SartreExistenceAction.Leave],
        SartreExistenceStage.RedesignedAct2A =>
            [SartreExistenceAction.ChooseAct2BearFreedom, SartreExistenceAction.ChooseAct2RecordLimits,
                SartreExistenceAction.ChooseAct2FlipCoin],
        SartreExistenceStage.RedesignedAct2B =>
            [SartreExistenceAction.ConfirmAct2UnsignedPass, SartreExistenceAction.ConfirmAct2DeclineFromB],
        SartreExistenceStage.RedesignedAct2C =>
            [SartreExistenceAction.ConfirmAct2MaxHp, SartreExistenceAction.ConfirmAct2DeclineFromC],
        SartreExistenceStage.RedesignedAct2D =>
            [SartreExistenceAction.ConfirmAct2DeclineFromD],
        SartreExistenceStage.RedesignedAct3A =>
            [SartreExistenceAction.ChooseAct3BearFreedom, SartreExistenceAction.ChooseAct3RecordLimits,
                SartreExistenceAction.ChooseAct3DrawLots],
        SartreExistenceStage.RedesignedAct3B =>
            [SartreExistenceAction.ConfirmAct3UnsignedPass, SartreExistenceAction.ConfirmAct3DeclineFromB],
        SartreExistenceStage.RedesignedAct3C =>
            [SartreExistenceAction.ConfirmAct3MaxHp],
        SartreExistenceStage.RedesignedAct3D =>
            [SartreExistenceAction.ConfirmAct3DeclineFromD],
        _ => [],
    };

    public static bool TryPrepare(SartreExistenceState state, SartreExistenceAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != SartreExistenceAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(SartreExistenceState state, SartreExistenceAction action)
    {
        switch (action)
        {
            case SartreExistenceAction.ExistencePrecedesEssence:
                state.Standard = SartreExistenceStandard.Existence;
                state.EdgeCommitted = true;
                state.Stage = SartreExistenceStage.ResultExistence;
                break;
            case SartreExistenceAction.FreedomInSituation:
                state.Standard = SartreExistenceStandard.Freedom;
                state.EdgeCommitted = true;
                state.Stage = SartreExistenceStage.ResultFreedom;
                break;
            case SartreExistenceAction.KeepKierkegaard:
                state.Standard = SartreExistenceStandard.Kierkegaardian;
                state.FixedDeclined = true;
                state.Stage = SartreExistenceStage.ResultKept;
                break;
            case SartreExistenceAction.Leave:
                state.Closed = true;
                break;
            case SartreExistenceAction.ChooseAct2BearFreedom:
                state.Stage = SartreExistenceStage.RedesignedAct2B;
                break;
            case SartreExistenceAction.ChooseAct2RecordLimits:
                state.Stage = SartreExistenceStage.RedesignedAct2C;
                break;
            case SartreExistenceAction.ChooseAct2FlipCoin:
                state.Stage = SartreExistenceStage.RedesignedAct2D;
                break;
            case SartreExistenceAction.ConfirmAct2UnsignedPass:
                state.GrantsUnsignedPass = true;
                state.OpensBeauvoirAct3 = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case SartreExistenceAction.ConfirmAct2MaxHp:
                state.NeedsMaxHpReward = true;
                state.OpensBeauvoirAct3 = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case SartreExistenceAction.ConfirmAct2DeclineFromB:
            case SartreExistenceAction.ConfirmAct2DeclineFromC:
            case SartreExistenceAction.ConfirmAct2DeclineFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case SartreExistenceAction.ChooseAct3BearFreedom:
                state.Stage = SartreExistenceStage.RedesignedAct3B;
                break;
            case SartreExistenceAction.ChooseAct3RecordLimits:
                state.Stage = SartreExistenceStage.RedesignedAct3C;
                break;
            case SartreExistenceAction.ChooseAct3DrawLots:
                state.Stage = SartreExistenceStage.RedesignedAct3D;
                break;
            case SartreExistenceAction.ConfirmAct3UnsignedPass:
                state.GrantsUnsignedPass = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case SartreExistenceAction.ConfirmAct3MaxHp:
                state.NeedsMaxHpReward = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case SartreExistenceAction.ConfirmAct3DeclineFromB:
            case SartreExistenceAction.ConfirmAct3DeclineFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = SartreExistenceAction.None;
    }

    public static bool TryCommitPending(SartreExistenceState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == SartreExistenceAction.None) return false;
        SartreExistenceAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is SartreExistenceAction.ExistencePrecedesEssence or SartreExistenceAction.FreedomInSituation;
        bool declines = action == SartreExistenceAction.KeepKierkegaard;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        if (declines && !journey.DeclinedFixedActs.Contains(declineAct)
            && !graph.TryDecline(journey, "Fixed", declineAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(SartreExistenceState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == (state.RoutePlaced ? state.ActIndex : 2) && !adopted && !journey.DeclinedFixedActs.Contains(3)
                && (journey.CurrentNodeId == SartreExistenceState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == SartreExistenceState.AdoptedNodeId;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        return !adopted && journey.LastFixedAct == declineAct
            && journey.DeclinedFixedActs.Contains(declineAct)
            && (journey.CurrentNodeId == SartreExistenceState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(SartreExistenceState state) => UpperSnake(state.Stage.ToString());

    public static string StageKey(SartreExistenceStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(SartreExistenceAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
