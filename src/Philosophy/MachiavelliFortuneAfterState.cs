using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum MachiavelliFortuneAfterStage
{
    Invitation, ResultConfirmed, ResultKept,
    // ENC-234 redesigned Act 3 fixed (4 pages), Version == 2.
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}
internal enum MachiavelliFortuneAfterAction
{
    None, KeepPractice, LetFortuneChange, Leave,
    ChooseKeepOldPlan,
    ChooseAdaptNewChannel,
    ChooseRestUntilNextYear,
    ConfirmSluiceModel,
    ConfirmFarewellFromB,
    ConfirmAdaptNewChannel,
    ConfirmFarewellFromD,
}

internal sealed class MachiavelliFortuneAfterState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "NICCOLO_MACHIAVELLI__HISTORY_AND_POWER__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_046";
    public const string RouteId = "FORTUNE_AND_VIRTUE";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public MachiavelliFortuneAfterStage Stage { get; set; }
    public MachiavelliFortuneAfterAction PendingAction { get; set; }
    public List<MachiavelliFortuneAfterAction> ConfirmedActions { get; set; } = [];
    public bool FixedSlotResolved { get; set; }
    public bool Confirmed { get; set; }
    public bool Closed { get; set; }
    public bool TransformApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsSluiceModel => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(MachiavelliFortuneAfterAction.ConfirmSluiceModel);

    [JsonIgnore]
    public bool GrantsDeckTransform => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(MachiavelliFortuneAfterAction.ConfirmAdaptNewChannel);

    public static MachiavelliFortuneAfterState Create(string instanceId) => new() { InstanceId = instanceId };

    public static MachiavelliFortuneAfterState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        Stage = MachiavelliFortuneAfterStage.RedesignedA,
        PendingAction = MachiavelliFortuneAfterAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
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
                || Closed && PendingAction != MachiavelliFortuneAfterAction.None
                || PendingAction != MachiavelliFortuneAfterAction.None
                    && !MachiavelliFortuneAfterFlow.Options(Stage).Contains(PendingAction))
                return false;
            var replay = CreateRedesignedAct3(InstanceId);
            foreach (MachiavelliFortuneAfterAction action in ConfirmedActions)
            {
                if (replay.Closed || !MachiavelliFortuneAfterFlow.Options(replay.Stage).Contains(action)) return false;
                MachiavelliFortuneAfterFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && FixedSlotResolved == replay.FixedSlotResolved
                && Confirmed == replay.Confirmed && Closed == replay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != MachiavelliFortuneAfterAction.None
            || PendingAction != MachiavelliFortuneAfterAction.None
                && !MachiavelliFortuneAfterFlow.Options(Stage).Contains(PendingAction)) return false;
        var legacyReplay = Create(InstanceId);
        foreach (MachiavelliFortuneAfterAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !MachiavelliFortuneAfterFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            MachiavelliFortuneAfterFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && FixedSlotResolved == legacyReplay.FixedSlotResolved
            && Confirmed == legacyReplay.Confirmed && Closed == legacyReplay.Closed;
    }
}

internal static class MachiavelliFortuneAfterFlow
{
    public static IReadOnlyList<MachiavelliFortuneAfterAction> Options(MachiavelliFortuneAfterStage stage) => stage switch
    {
        MachiavelliFortuneAfterStage.Invitation =>
            [MachiavelliFortuneAfterAction.KeepPractice, MachiavelliFortuneAfterAction.LetFortuneChange],
        MachiavelliFortuneAfterStage.ResultConfirmed or MachiavelliFortuneAfterStage.ResultKept =>
            [MachiavelliFortuneAfterAction.Leave],
        MachiavelliFortuneAfterStage.RedesignedA =>
            [MachiavelliFortuneAfterAction.ChooseKeepOldPlan, MachiavelliFortuneAfterAction.ChooseAdaptNewChannel, MachiavelliFortuneAfterAction.ChooseRestUntilNextYear],
        MachiavelliFortuneAfterStage.RedesignedB =>
            [MachiavelliFortuneAfterAction.ConfirmSluiceModel, MachiavelliFortuneAfterAction.ConfirmFarewellFromB],
        MachiavelliFortuneAfterStage.RedesignedC =>
            [MachiavelliFortuneAfterAction.ConfirmAdaptNewChannel],
        MachiavelliFortuneAfterStage.RedesignedD =>
            [MachiavelliFortuneAfterAction.ConfirmFarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(MachiavelliFortuneAfterState state, MachiavelliFortuneAfterAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != MachiavelliFortuneAfterAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(MachiavelliFortuneAfterState state, MachiavelliFortuneAfterAction action)
    {
        switch (action)
        {
            case MachiavelliFortuneAfterAction.KeepPractice:
                state.Confirmed = true;
                state.FixedSlotResolved = true;
                state.Stage = MachiavelliFortuneAfterStage.ResultConfirmed;
                break;
            case MachiavelliFortuneAfterAction.LetFortuneChange:
                state.Confirmed = false;
                state.FixedSlotResolved = true;
                state.Stage = MachiavelliFortuneAfterStage.ResultKept;
                break;
            case MachiavelliFortuneAfterAction.Leave:
                state.Closed = true;
                break;
            case MachiavelliFortuneAfterAction.ChooseKeepOldPlan:
                state.Stage = MachiavelliFortuneAfterStage.RedesignedB;
                break;
            case MachiavelliFortuneAfterAction.ChooseAdaptNewChannel:
                state.Stage = MachiavelliFortuneAfterStage.RedesignedC;
                break;
            case MachiavelliFortuneAfterAction.ChooseRestUntilNextYear:
                state.Stage = MachiavelliFortuneAfterStage.RedesignedD;
                break;
            case MachiavelliFortuneAfterAction.ConfirmSluiceModel:
            case MachiavelliFortuneAfterAction.ConfirmAdaptNewChannel:
                state.Confirmed = true;
                state.FixedSlotResolved = true;
                state.Closed = true;
                break;
            case MachiavelliFortuneAfterAction.ConfirmFarewellFromB:
            case MachiavelliFortuneAfterAction.ConfirmFarewellFromD:
                state.Confirmed = false;
                state.FixedSlotResolved = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = MachiavelliFortuneAfterAction.None;
    }

    public static bool IsRouteConsistent(MachiavelliFortuneAfterState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (journey.RouteId != MachiavelliFortuneAfterState.RouteId
            || journey.CurrentNodeId != MachiavelliFortuneAfterState.SourceNodeId
            || !journey.CompletedEdgeIds.Contains(MachiavelliFortuneAfterState.RequiredEdgeId)
            || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_040")) return false;
        if (!state.FixedSlotResolved)
            return !state.Closed && journey.LastFixedAct is 2 or 3
                && !journey.DeclinedFixedActs.Contains(3);
        if (journey.LastFixedAct != 3) return false;
        return state.Confirmed
            ? !journey.DeclinedFixedActs.Contains(3)
            : journey.DeclinedFixedActs.Contains(3);
    }

    public static bool TryCommitPending(MachiavelliFortuneAfterState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.Closed
            || state.PendingAction == MachiavelliFortuneAfterAction.None) return false;
        MachiavelliFortuneAfterAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool committed = action switch
        {
            MachiavelliFortuneAfterAction.KeepPractice => graph.TryConfirmFixedSlot(journey, 3),
            MachiavelliFortuneAfterAction.LetFortuneChange => graph.TryDecline(journey, "Fixed", 3),
            MachiavelliFortuneAfterAction.Leave => true,
            _ => false,
        };
        if (!committed) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static string StageKey(MachiavelliFortuneAfterStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(MachiavelliFortuneAfterAction action) => UpperSnake(action.ToString());
    public static string DescriptionKey(MachiavelliFortuneAfterState state) => UpperSnake(state.Stage.ToString());

    private static string UpperSnake(string value) => string.Concat(value.SelectMany((character, index) =>
        index > 0 && char.IsUpper(character) ? new[] { '_', character } : new[] { char.ToUpperInvariant(character) }));
}
