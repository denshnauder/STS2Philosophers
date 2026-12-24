using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum MerleauPontyBodyStage
{
    Invitation, ResultBody, ResultObjective, ResultKept,
    // ENC-232 redesigned pages (Version == 2).
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}
internal enum MerleauPontyBodyAction
{
    None, BodyAsSubject, ObjectiveBody, KeepHusserl, Leave,
    // ENC-232 redesigned actions (Version == 2).
    ChooseWalkWithCane,
    ChooseParallelNotes,
    ChooseConfiscateCane,
    ConfirmBodyPerception,
    ConfirmObjectiveContrast,
    ConfirmFarewell,
}
internal enum MerleauPontyBodyStandard { None, Body, Objective, Husserlian }

/// <summary>
/// Heidegger's second-act room on the phenomenology-and-interpretation line.
/// The player either reads being from its situation, describes Dasein's
/// structures, or keeps Husserl and gives up the act's fixed slot.
/// </summary>
internal sealed class MerleauPontyBodyState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const decimal ContrastHealAmount = 14m;
    public const string SourceNodeId = "EDMUND_HUSSERL__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "MAURICE_MERLEAU_PONTY__SELF_AND_OTHER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_074";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    /// <summary>True when a route, not the default line, placed this room in its act.</summary>
    public bool RoutePlaced { get; set; }

    /// <summary>The node a route arrives from when it places this room.</summary>
    public string RouteSourceNodeId { get; set; } = string.Empty;

    public MerleauPontyBodyStage Stage { get; set; }
    public MerleauPontyBodyAction PendingAction { get; set; }
    public List<MerleauPontyBodyAction> ConfirmedActions { get; set; } = [];
    public MerleauPontyBodyStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool HealApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsBlindCane => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(MerleauPontyBodyAction.ConfirmBodyPerception);

    [JsonIgnore]
    public bool GrantsContrastHeal => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && ConfirmedActions.Contains(MerleauPontyBodyAction.ConfirmObjectiveContrast);

    [JsonIgnore]
    public bool OpensBeauvoirAct3 => IsRedesigned && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(MerleauPontyBodyAction.ConfirmBodyPerception)
            || ConfirmedActions.Contains(MerleauPontyBodyAction.ConfirmObjectiveContrast));

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    public static MerleauPontyBodyState Create(string instanceId) => CreateAt(instanceId, 1, CompletionEdgeId);

    public static MerleauPontyBodyState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static MerleauPontyBodyState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        RoutePlaced = true,
        Stage = MerleauPontyBodyStage.RedesignedA,
        PendingAction = MerleauPontyBodyAction.None,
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
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is not (2 or 3)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != MerleauPontyBodyAction.None
                || PendingAction != MerleauPontyBodyAction.None
                    && !MerleauPontyBodyFlow.Options(Stage).Contains(PendingAction))
                return false;
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (MerleauPontyBodyAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !MerleauPontyBodyFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                MerleauPontyBodyFlow.Apply(redesignedReplay, action);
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
            || Closed && PendingAction != MerleauPontyBodyAction.None
            || PendingAction != MerleauPontyBodyAction.None
                && !MerleauPontyBodyFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (MerleauPontyBodyAction action in ConfirmedActions)
        {
            if (replay.Closed || !MerleauPontyBodyFlow.Options(replay.Stage).Contains(action)) return false;
            MerleauPontyBodyFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class MerleauPontyBodyFlow
{
    public static IReadOnlyList<MerleauPontyBodyAction> Options(MerleauPontyBodyStage stage) => stage switch
    {
        MerleauPontyBodyStage.Invitation =>
            [MerleauPontyBodyAction.BodyAsSubject, MerleauPontyBodyAction.ObjectiveBody,
                MerleauPontyBodyAction.KeepHusserl],
        MerleauPontyBodyStage.ResultBody or MerleauPontyBodyStage.ResultObjective
            or MerleauPontyBodyStage.ResultKept =>
            [MerleauPontyBodyAction.Leave],
        MerleauPontyBodyStage.RedesignedA =>
            [MerleauPontyBodyAction.ChooseWalkWithCane, MerleauPontyBodyAction.ChooseParallelNotes, MerleauPontyBodyAction.ChooseConfiscateCane],
        MerleauPontyBodyStage.RedesignedB =>
            [MerleauPontyBodyAction.ConfirmBodyPerception],
        MerleauPontyBodyStage.RedesignedC =>
            [MerleauPontyBodyAction.ConfirmObjectiveContrast],
        MerleauPontyBodyStage.RedesignedD =>
            [MerleauPontyBodyAction.ConfirmFarewell],
        _ => [],
    };

    public static bool TryPrepare(MerleauPontyBodyState state, MerleauPontyBodyAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != MerleauPontyBodyAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(MerleauPontyBodyState state, MerleauPontyBodyAction action)
    {
        switch (action)
        {
            case MerleauPontyBodyAction.BodyAsSubject:
                state.Standard = MerleauPontyBodyStandard.Body;
                state.EdgeCommitted = true;
                state.Stage = MerleauPontyBodyStage.ResultBody;
                break;
            case MerleauPontyBodyAction.ObjectiveBody:
                state.Standard = MerleauPontyBodyStandard.Objective;
                state.EdgeCommitted = true;
                state.Stage = MerleauPontyBodyStage.ResultObjective;
                break;
            case MerleauPontyBodyAction.KeepHusserl:
                state.Standard = MerleauPontyBodyStandard.Husserlian;
                state.FixedDeclined = true;
                state.Stage = MerleauPontyBodyStage.ResultKept;
                break;
            case MerleauPontyBodyAction.Leave:
                state.Closed = true;
                break;
            case MerleauPontyBodyAction.ChooseWalkWithCane:
                state.Stage = MerleauPontyBodyStage.RedesignedB;
                break;
            case MerleauPontyBodyAction.ChooseParallelNotes:
                state.Stage = MerleauPontyBodyStage.RedesignedC;
                break;
            case MerleauPontyBodyAction.ChooseConfiscateCane:
                state.Stage = MerleauPontyBodyStage.RedesignedD;
                break;
            case MerleauPontyBodyAction.ConfirmBodyPerception:
                state.Standard = MerleauPontyBodyStandard.Body;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case MerleauPontyBodyAction.ConfirmObjectiveContrast:
                state.Standard = MerleauPontyBodyStandard.Objective;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case MerleauPontyBodyAction.ConfirmFarewell:
                state.Standard = MerleauPontyBodyStandard.Husserlian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = MerleauPontyBodyAction.None;
    }

    public static bool TryCommitPending(MerleauPontyBodyState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == MerleauPontyBodyAction.None) return false;
        MerleauPontyBodyAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is MerleauPontyBodyAction.ConfirmBodyPerception or MerleauPontyBodyAction.ConfirmObjectiveContrast)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
            }
            else if (action == MerleauPontyBodyAction.ConfirmFarewell)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex))
                    graph.TryDecline(journey, "Fixed", state.ActIndex);
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is MerleauPontyBodyAction.BodyAsSubject or MerleauPontyBodyAction.ObjectiveBody;
        bool declines = action == MerleauPontyBodyAction.KeepHusserl;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        if (declines && !journey.DeclinedFixedActs.Contains(declineAct)
            && !graph.TryDecline(journey, "Fixed", declineAct)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(MerleauPontyBodyState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == (state.RoutePlaced ? state.ActIndex : 2) && !adopted
                && !journey.DeclinedFixedActs.Contains(state.RoutePlaced ? state.ActIndex : 3)
                && (journey.CurrentNodeId == MerleauPontyBodyState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == MerleauPontyBodyState.AdoptedNodeId;
        int declineAct = state.RoutePlaced ? state.ActIndex : 3;
        return !adopted && journey.LastFixedAct == declineAct
            && journey.DeclinedFixedActs.Contains(declineAct)
            && (journey.CurrentNodeId == MerleauPontyBodyState.SourceNodeId || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId);
    }

    public static string DescriptionKey(MerleauPontyBodyState state) => UpperSnake(state.Stage.ToString());

    public static string StageKey(MerleauPontyBodyStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(MerleauPontyBodyAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
