using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum SchellingNatureStage
{
    Invitation, ResultSpirit, ResultMechanism, ResultKept,
    // ENC-235 redesigned Act 2 fixed pages (Version == 2).
    Act2ForestryWorkshop, Act2SelfOrganize, Act2Mechanical, Act2Decline,
    // ENC-235 redesigned Act 3 fixed pages (Version == 3).
    Act3HerbGarden, Act3SelfOrganize, Act3Mechanical, Act3Decline,
}
internal enum SchellingNatureAction
{
    None, NatureAsSpirit, NatureAsMechanism, KeepSpinoza, Leave,
    // ENC-235 redesigned Act 2 fixed actions (Version == 2).
    MixForestry, MechanicalGrid, AbandonForest,
    AdoptSelfOrganizeAct2, BidFarewellAct2B, KeepMechanismAct2, BidFarewellAct2C, BidFarewellAct2D,
    // ENC-235 redesigned Act 3 fixed actions (Version == 3).
    FosterHabitat, CopperGreenhouse, LeaveGarden,
    AdoptSelfOrganizeAct3, BidFarewellAct3B, KeepMechanismAct3, BidFarewellAct3D,
}
internal enum SchellingNatureStandard { None, Spirit, Mechanism, Spinoza }

/// <summary>
/// Schelling's second-act room on the being-and-change line. The player either
/// adopts nature as visible spirit or as mechanism, or keeps Spinoza and gives
/// up the act's fixed slot.
/// </summary>
internal sealed class SchellingNatureState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedAct2Version = 2;
    public const int RedesignedAct3Version = 3;
    public const string SourceNodeId = "BARUCH_SPINOZA__BEING_AND_CHANGE__CORE";
    public const string AdoptedNodeId = "FRIEDRICH_WILHELM_JOSEPH_SCHELLING__BEING_AND_CHANGE__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_057";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;

    /// <summary>The act this room occupies; a route may move it to another one.</summary>
    public int ActIndex { get; set; } = 2;

    /// <summary>The edge this room's adoption commits.</summary>
    public string EdgeId { get; set; } = SchellingNatureState.CompletionEdgeId;
    /// <summary>True when a route, not the default line, placed this room in its act.</summary>
    public bool RoutePlaced { get; set; }

    /// <summary>The node a route arrives from when it places this room.</summary>
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public SchellingNatureStage Stage { get; set; }
    public SchellingNatureAction PendingAction { get; set; }
    public List<SchellingNatureAction> ConfirmedActions { get; set; } = [];
    public SchellingNatureStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool IsRedesignedAct2 => Version == RedesignedAct2Version;

    [JsonIgnore]
    public bool IsRedesignedAct3 => Version == RedesignedAct3Version;

    [JsonIgnore]
    public bool IsRedesigned => IsRedesignedAct2 || IsRedesignedAct3;

    [JsonIgnore]
    public bool GrantsSproutingMold => Closed && ConfirmedActions is not null
        && ((IsRedesignedAct2 && ConfirmedActions.Contains(SchellingNatureAction.AdoptSelfOrganizeAct2))
            || (IsRedesignedAct3 && ConfirmedActions.Contains(SchellingNatureAction.AdoptSelfOrganizeAct3)));

    [JsonIgnore]
    public bool OpensDeleuzeAct3 => IsRedesignedAct2 && Closed && ConfirmedActions is not null
        && (ConfirmedActions.Contains(SchellingNatureAction.AdoptSelfOrganizeAct2)
            || ConfirmedActions.Contains(SchellingNatureAction.KeepMechanismAct2));

    [JsonIgnore]
    public bool OpensAnaximenesAct3Question => IsRedesignedAct3 && Closed && ConfirmedActions is not null
        && (ConfirmedActions.Contains(SchellingNatureAction.AdoptSelfOrganizeAct3)
            || ConfirmedActions.Contains(SchellingNatureAction.KeepMechanismAct3));

    public static SchellingNatureState Create(string instanceId) => new() { InstanceId = instanceId };

    public static SchellingNatureState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedAct2Version,
        InstanceId = instanceId,
        ActIndex = 2,
        Stage = SchellingNatureStage.Act2ForestryWorkshop,
    };

    public static SchellingNatureState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedAct3Version,
        InstanceId = instanceId,
        ActIndex = 3,
        Stage = SchellingNatureStage.Act3HerbGarden,
    };

    public static SchellingNatureState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        if (ActIndex is < 2 or > 3) ActIndex = 2;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version is RedesignedAct2Version or RedesignedAct3Version)
        {
            if (string.IsNullOrWhiteSpace(InstanceId)
                || ActIndex is < 2 or > 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != SchellingNatureAction.None
                || PendingAction != SchellingNatureAction.None
                    && !SchellingNatureFlow.Options(Stage).Contains(PendingAction)) return false;
            var r = Version == RedesignedAct2Version
                ? CreateRedesignedAct2(InstanceId)
                : CreateRedesignedAct3(InstanceId);
            foreach (SchellingNatureAction action in ConfirmedActions)
            {
                if (r.Closed || !SchellingNatureFlow.Options(r.Stage).Contains(action)) return false;
                SchellingNatureFlow.Apply(r, action);
            }
            return Stage == r.Stage && Closed == r.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || ActIndex is < 2 or > 3
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != SchellingNatureAction.None
            || PendingAction != SchellingNatureAction.None
                && !SchellingNatureFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = Create(InstanceId);
        foreach (SchellingNatureAction action in ConfirmedActions)
        {
            if (replay.Closed || !SchellingNatureFlow.Options(replay.Stage).Contains(action)) return false;
            SchellingNatureFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class SchellingNatureFlow
{
    public static IReadOnlyList<SchellingNatureAction> Options(SchellingNatureStage stage) => stage switch
    {
        SchellingNatureStage.Invitation =>
            [SchellingNatureAction.NatureAsSpirit, SchellingNatureAction.NatureAsMechanism,
                SchellingNatureAction.KeepSpinoza],
        SchellingNatureStage.ResultSpirit or SchellingNatureStage.ResultMechanism
            or SchellingNatureStage.ResultKept => [SchellingNatureAction.Leave],
        SchellingNatureStage.Act2ForestryWorkshop =>
            [SchellingNatureAction.MixForestry, SchellingNatureAction.MechanicalGrid, SchellingNatureAction.AbandonForest],
        SchellingNatureStage.Act2SelfOrganize =>
            [SchellingNatureAction.AdoptSelfOrganizeAct2, SchellingNatureAction.BidFarewellAct2B],
        SchellingNatureStage.Act2Mechanical =>
            [SchellingNatureAction.KeepMechanismAct2, SchellingNatureAction.BidFarewellAct2C],
        SchellingNatureStage.Act2Decline =>
            [SchellingNatureAction.BidFarewellAct2D],
        SchellingNatureStage.Act3HerbGarden =>
            [SchellingNatureAction.FosterHabitat, SchellingNatureAction.CopperGreenhouse, SchellingNatureAction.LeaveGarden],
        SchellingNatureStage.Act3SelfOrganize =>
            [SchellingNatureAction.AdoptSelfOrganizeAct3, SchellingNatureAction.BidFarewellAct3B],
        SchellingNatureStage.Act3Mechanical =>
            [SchellingNatureAction.KeepMechanismAct3],
        SchellingNatureStage.Act3Decline =>
            [SchellingNatureAction.BidFarewellAct3D],
        _ => [],
    };

    public static bool TryPrepare(SchellingNatureState state, SchellingNatureAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != SchellingNatureAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(SchellingNatureState state, SchellingNatureAction action)
    {
        switch (action)
        {
            case SchellingNatureAction.NatureAsSpirit:
                state.Standard = SchellingNatureStandard.Spirit;
                state.EdgeCommitted = true;
                state.Stage = SchellingNatureStage.ResultSpirit;
                break;
            case SchellingNatureAction.NatureAsMechanism:
                state.Standard = SchellingNatureStandard.Mechanism;
                state.EdgeCommitted = true;
                state.Stage = SchellingNatureStage.ResultMechanism;
                break;
            case SchellingNatureAction.KeepSpinoza:
                state.Standard = SchellingNatureStandard.Spinoza;
                state.FixedDeclined = true;
                state.Stage = SchellingNatureStage.ResultKept;
                break;
            case SchellingNatureAction.Leave:
                state.Closed = true;
                break;
            case SchellingNatureAction.MixForestry:
                state.Stage = SchellingNatureStage.Act2SelfOrganize;
                break;
            case SchellingNatureAction.MechanicalGrid:
                state.Stage = SchellingNatureStage.Act2Mechanical;
                break;
            case SchellingNatureAction.AbandonForest:
                state.Stage = SchellingNatureStage.Act2Decline;
                break;
            case SchellingNatureAction.FosterHabitat:
                state.Stage = SchellingNatureStage.Act3SelfOrganize;
                break;
            case SchellingNatureAction.CopperGreenhouse:
                state.Stage = SchellingNatureStage.Act3Mechanical;
                break;
            case SchellingNatureAction.LeaveGarden:
                state.Stage = SchellingNatureStage.Act3Decline;
                break;
            case SchellingNatureAction.AdoptSelfOrganizeAct2:
            case SchellingNatureAction.BidFarewellAct2B:
            case SchellingNatureAction.KeepMechanismAct2:
            case SchellingNatureAction.BidFarewellAct2C:
            case SchellingNatureAction.BidFarewellAct2D:
            case SchellingNatureAction.AdoptSelfOrganizeAct3:
            case SchellingNatureAction.BidFarewellAct3B:
            case SchellingNatureAction.KeepMechanismAct3:
            case SchellingNatureAction.BidFarewellAct3D:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = SchellingNatureAction.None;
    }

    public static bool TryCommitPendingRedesigned(SchellingNatureState state)
    {
        if (!state.IsRedesigned || !state.IsUsable() || state.Closed
            || state.PendingAction == SchellingNatureAction.None) return false;
        Apply(state, state.PendingAction);
        return state.IsUsable();
    }

    public static bool TryCommitPending(SchellingNatureState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (state.IsRedesigned) return TryCommitPendingRedesigned(state);
        if (!IsRouteConsistent(state, journey) || state.PendingAction == SchellingNatureAction.None) return false;
        SchellingNatureAction action = state.PendingAction;
        bool adopts = action is SchellingNatureAction.NatureAsSpirit or SchellingNatureAction.NatureAsMechanism;
        bool declines = action == SchellingNatureAction.KeepSpinoza;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(SchellingNatureState state, WesternJourneyState journey)
    {
        if (state.IsRedesigned) return state.IsUsable();
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        int act = state.RoutePlaced ? state.ActIndex : 2;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == act && !adopted
                && !journey.DeclinedFixedActs.Contains(act)
                && (journey.CurrentNodeId == SchellingNatureState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            // The third act's fixed slot is already the last one, so the graph
            // cannot move LastFixedAct from three to four. Both placements end
            // on the same capped slot after adoption.
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, act + 1)
                && journey.CurrentNodeId == SchellingNatureState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == act
            && journey.DeclinedFixedActs.Contains(act)
            && (journey.CurrentNodeId == SchellingNatureState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(SchellingNatureState state) => state.Stage switch
    {
        SchellingNatureStage.Invitation => "INVITATION",
        SchellingNatureStage.ResultSpirit => "RESULT_SPIRIT",
        SchellingNatureStage.ResultMechanism => "RESULT_MECHANISM",
        SchellingNatureStage.ResultKept => "RESULT_KEPT",
        SchellingNatureStage.Act2ForestryWorkshop => "ACT2_FORESTRY_WORKSHOP",
        SchellingNatureStage.Act2SelfOrganize => "ACT2_SELF_ORGANIZE",
        SchellingNatureStage.Act2Mechanical => "ACT2_MECHANICAL",
        SchellingNatureStage.Act2Decline => "ACT2_DECLINE",
        SchellingNatureStage.Act3HerbGarden => "ACT3_HERB_GARDEN",
        SchellingNatureStage.Act3SelfOrganize => "ACT3_SELF_ORGANIZE",
        SchellingNatureStage.Act3Mechanical => "ACT3_MECHANICAL",
        SchellingNatureStage.Act3Decline => "ACT3_DECLINE",
        _ => "INVITATION",
    };

    public static string StageKey(SchellingNatureStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(SchellingNatureAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
