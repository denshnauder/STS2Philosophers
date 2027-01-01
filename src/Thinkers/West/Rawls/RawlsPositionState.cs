using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum RawlsPositionStage
{
    Invitation, RuleFrozen, ResultExecuted, ResultAmended, ResultWithdrawn,
    // ENC-231 redesigned pages (Version == 2).
    BlindRationSacks,
    ColdestParapetFirst,
    DifferenceProviso,
    OpenDrawRations,
}

internal enum RawlsPositionAction
{
    None, DraftMinimum, DraftTotalDiscount, DraftLottery, Execute, AmendUniversally, Withdraw, Leave,
    // ENC-231 redesigned actions (Version == 2).
    ChooseColdestParapet,
    ChooseDifferenceProviso,
    ChooseOpenDraw,
    GuaranteeMinimum,
    FarewellRedesigned,
    RecordDistributionDifference,
}

internal enum RawlsRule { None, Minimum, TotalDiscount, Lottery }
internal enum RawlsStanding { Frail, Merchant, Wealthy }
internal enum RawlsOpeningSource { None, KantInstitutions, MillBentham }

// Saved state for Rawls's scene.
// Version 2 (ENC-231) presents the four-page blind ration distribution scene with two
// independent openings (Kant Act 2 Gate Rule vs Mill from Bentham with Balance Weight)
// and optional 【遮名布】 (RawlsVeilCloth) reward on Page B.
// Version 1 preserves legacy saves unchanged.
internal sealed class RawlsPositionState : IJsonOnDeserialized, IEventGoldCostState
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string AdoptedNodeId = "RAWLS__FREEDOM_AND_INSTITUTIONS__CORE";

    // Reopening a published scheme for everyone, not just for the one standing
    // the player happens to hold (legacy Version 1).
    public const decimal AmendGoldCost = 25m;

    // The two lines that reach Rawls: the act-three fixed room after Kant's
    // institutions, and after Mill's freedom. The required edge names the line.
    public const string KantRequiredEdgeId = "WESTERN_EDGE_172";
    public const string KantCompletionEdgeId = "WESTERN_EDGE_173";
    public const string MillRequiredEdgeId = "WESTERN_EDGE_169";
    public const string MillCompletionEdgeId = "WESTERN_EDGE_170";
    // The early Bentham turn reaches Mill in act two on 066 and Rawls on 170.
    public const string EarlyMillRequiredEdgeId = "WESTERN_EDGE_066";
    public const string EarlyMillCompletionEdgeId = "WESTERN_EDGE_170";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 3;
    public RawlsPositionStage Stage { get; set; }
    public RawlsPositionAction PendingAction { get; set; }
    public List<RawlsPositionAction> ConfirmedActions { get; set; } = [];
    public RawlsRule Rule { get; set; }
    public string RequiredEdgeId { get; set; } = KantRequiredEdgeId;
    public RawlsOpeningSource OpeningSource { get; set; } = RawlsOpeningSource.None;
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool CostAttempted { get; set; }
    public bool CostPaid { get; set; }
    public decimal CostGoldBefore { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;
    public decimal CostGoldAfter { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsVeilCloth => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(RawlsPositionAction.GuaranteeMinimum);

    public decimal Cost => !IsRedesigned && Stage == RawlsPositionStage.ResultAmended ? AmendGoldCost : 0m;

    // Fixed when the room opened, so restoring the save cannot redraw it (legacy Version 1).
    public RawlsStanding Standing => RawlsPositionFlow.StandingOf(InstanceId);

    // An unknown line falls back to the Kant edge; IsRouteConsistent then requires
    // that edge to be completed, so a corrupted record blocks the room instead of
    // showing it on the wrong line.
    public static RawlsPositionState Create(string instanceId, string requiredEdgeId) => new()
    {
        InstanceId = instanceId,
        RequiredEdgeId = requiredEdgeId is KantRequiredEdgeId or MillRequiredEdgeId or EarlyMillRequiredEdgeId
            ? requiredEdgeId : KantRequiredEdgeId,
    };

    public static RawlsPositionState CreateRedesigned(
        string instanceId,
        string requiredEdgeId,
        RawlsOpeningSource openingSource) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 3,
        RequiredEdgeId = requiredEdgeId is KantRequiredEdgeId or MillRequiredEdgeId or EarlyMillRequiredEdgeId
            ? requiredEdgeId
            : (openingSource == RawlsOpeningSource.MillBentham ? EarlyMillRequiredEdgeId : KantRequiredEdgeId),
        OpeningSource = openingSource,
        Stage = RawlsPositionStage.BlindRationSacks,
        PendingAction = RawlsPositionAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        if (RequiredEdgeId is not (KantRequiredEdgeId or MillRequiredEdgeId or EarlyMillRequiredEdgeId))
            RequiredEdgeId = KantRequiredEdgeId;
        if (ActIndex is < 1 or > 3) ActIndex = 3;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex != 3
                || OpeningSource is not (RawlsOpeningSource.KantInstitutions or RawlsOpeningSource.MillBentham)
                || RequiredEdgeId is not (KantRequiredEdgeId or MillRequiredEdgeId or EarlyMillRequiredEdgeId)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != RawlsPositionAction.None
                || PendingAction != RawlsPositionAction.None
                    && !RawlsPositionFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesigned(InstanceId, RequiredEdgeId, OpeningSource);
            foreach (RawlsPositionAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !RawlsPositionFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                RawlsPositionFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && EdgeCommitted == redesignedReplay.EdgeCommitted
                && FixedDeclined == redesignedReplay.FixedDeclined
                && Closed == redesignedReplay.Closed;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || ActIndex is < 1 or > 3
            || RequiredEdgeId is not (KantRequiredEdgeId or MillRequiredEdgeId or EarlyMillRequiredEdgeId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Rule)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != RawlsPositionAction.None
            || PendingAction != RawlsPositionAction.None
                && !RawlsPositionFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = Create(InstanceId, RequiredEdgeId);
        replay.ActIndex = ActIndex;
        foreach (RawlsPositionAction action in ConfirmedActions)
        {
            if (replay.Closed || !RawlsPositionFlow.Options(replay.Stage).Contains(action)) return false;
            RawlsPositionFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Rule == replay.Rule && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class RawlsPositionFlow
{
    public static string SourceNodeIdOf(string requiredEdgeId) => requiredEdgeId is RawlsPositionState.MillRequiredEdgeId or RawlsPositionState.EarlyMillRequiredEdgeId
        ? "JOHN_STUART_MILL__FREEDOM_AND_INSTITUTIONS__CORE"
        : "IMMANUEL_KANT__FREEDOM_AND_INSTITUTIONS__CORE";

    public static string CompletionEdgeIdOf(string requiredEdgeId) => requiredEdgeId == RawlsPositionState.EarlyMillRequiredEdgeId
        ? RawlsPositionState.EarlyMillCompletionEdgeId
        : requiredEdgeId == RawlsPositionState.MillRequiredEdgeId
            ? RawlsPositionState.MillCompletionEdgeId : RawlsPositionState.KantCompletionEdgeId;

    // The standing is a stable function of the instance id the run fixed when the
    // room opened. The rule is published first, so the player drafts it without
    // knowing which standing they will hold, and a reload cannot redraw the draw.
    public static RawlsStanding StandingOf(string instanceId)
    {
        ulong hash = 1469598103934665603UL;
        foreach (char c in instanceId ?? string.Empty)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }
        return (RawlsStanding)(hash % 3UL);
    }

    public static IReadOnlyList<RawlsPositionAction> Options(RawlsPositionStage stage) => stage switch
    {
        // Legacy Version 1
        RawlsPositionStage.Invitation =>
            [RawlsPositionAction.DraftMinimum, RawlsPositionAction.DraftTotalDiscount, RawlsPositionAction.DraftLottery],
        RawlsPositionStage.RuleFrozen =>
            [RawlsPositionAction.Execute, RawlsPositionAction.AmendUniversally, RawlsPositionAction.Withdraw],
        RawlsPositionStage.ResultExecuted or RawlsPositionStage.ResultAmended or RawlsPositionStage.ResultWithdrawn =>
            [RawlsPositionAction.Leave],
        // Redesigned Version 2 (ENC-231)
        RawlsPositionStage.BlindRationSacks =>
            [RawlsPositionAction.ChooseColdestParapet, RawlsPositionAction.ChooseDifferenceProviso, RawlsPositionAction.ChooseOpenDraw],
        RawlsPositionStage.ColdestParapetFirst =>
            [RawlsPositionAction.GuaranteeMinimum, RawlsPositionAction.FarewellRedesigned],
        RawlsPositionStage.DifferenceProviso =>
            [RawlsPositionAction.RecordDistributionDifference],
        RawlsPositionStage.OpenDrawRations =>
            [RawlsPositionAction.FarewellRedesigned],
        _ => [],
    };

    public static bool TryPrepare(RawlsPositionState state, RawlsPositionAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != RawlsPositionAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(RawlsPositionState state, RawlsPositionAction action)
    {
        switch (action)
        {
            // Legacy Version 1
            case RawlsPositionAction.DraftMinimum:
                state.Rule = RawlsRule.Minimum; state.Stage = RawlsPositionStage.RuleFrozen; break;
            case RawlsPositionAction.DraftTotalDiscount:
                state.Rule = RawlsRule.TotalDiscount; state.Stage = RawlsPositionStage.RuleFrozen; break;
            case RawlsPositionAction.DraftLottery:
                state.Rule = RawlsRule.Lottery; state.Stage = RawlsPositionStage.RuleFrozen; break;
            case RawlsPositionAction.Execute:
                state.EdgeCommitted = true; state.Stage = RawlsPositionStage.ResultExecuted; break;
            case RawlsPositionAction.AmendUniversally:
                state.EdgeCommitted = true; state.Stage = RawlsPositionStage.ResultAmended; break;
            case RawlsPositionAction.Withdraw:
                state.FixedDeclined = true; state.Stage = RawlsPositionStage.ResultWithdrawn; break;
            case RawlsPositionAction.Leave: state.Closed = true; break;

            // Redesigned Version 2 (ENC-231)
            case RawlsPositionAction.ChooseColdestParapet:
                state.Stage = RawlsPositionStage.ColdestParapetFirst; break;
            case RawlsPositionAction.ChooseDifferenceProviso:
                state.Stage = RawlsPositionStage.DifferenceProviso; break;
            case RawlsPositionAction.ChooseOpenDraw:
                state.Stage = RawlsPositionStage.OpenDrawRations; break;
            case RawlsPositionAction.GuaranteeMinimum:
            case RawlsPositionAction.RecordDistributionDifference:
                state.EdgeCommitted = true; state.Closed = true; break;
            case RawlsPositionAction.FarewellRedesigned:
                state.FixedDeclined = true; state.Closed = true; break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = RawlsPositionAction.None;
    }

    public static bool TryCommitPending(RawlsPositionState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == RawlsPositionAction.None) return false;
        RawlsPositionAction action = state.PendingAction;
        string completion = CompletionEdgeIdOf(state.RequiredEdgeId);

        if (state.IsRedesigned)
        {
            if (action is RawlsPositionAction.GuaranteeMinimum or RawlsPositionAction.RecordDistributionDifference)
            {
                if (!journey.CompletedEdgeIds.Contains(completion))
                    graph.TryApply(journey, completion);
            }
            else if (action == RawlsPositionAction.FarewellRedesigned)
            {
                bool alreadyArrived = journey.CurrentNodeId == RawlsPositionState.AdoptedNodeId
                    && journey.CompletedEdgeIds.Contains(completion);
                if (!alreadyArrived && !journey.DeclinedFixedActs.Contains(3))
                    graph.TryDecline(journey, "Fixed", 3);
            }

            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }

        bool adopts = action is RawlsPositionAction.Execute or RawlsPositionAction.AmendUniversally;
        bool declines = action == RawlsPositionAction.Withdraw;
        bool arrived = journey.CurrentNodeId == RawlsPositionState.AdoptedNodeId
            && journey.CompletedEdgeIds.Contains(completion);
        if (adopts && !journey.CompletedEdgeIds.Contains(completion) && !graph.TryApply(journey, completion))
            return false;
        if (declines && !arrived && !journey.DeclinedFixedActs.Contains(3)
            && !graph.TryDecline(journey, "Fixed", 3)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(RawlsPositionState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;

        if (state.IsRedesigned)
        {
            if (state.OpeningSource == RawlsOpeningSource.MillBentham
                && !journey.CompletedEdgeIds.Contains(state.RequiredEdgeId)
                && !(journey.RouteId == "CONSEQUENCE_AND_FREEDOM" && journey.DeclinedFixedActs.Contains(2)))
            {
                return false;
            }
            return true;
        }

        if (!journey.CompletedEdgeIds.Contains(state.RequiredEdgeId)) return false;
        string completion = CompletionEdgeIdOf(state.RequiredEdgeId);
        string source = SourceNodeIdOf(state.RequiredEdgeId);
        if (journey.CurrentNodeId == RawlsPositionState.AdoptedNodeId
            && journey.CompletedEdgeIds.Contains(completion))
            return journey.LastFixedAct == 3;
        bool adopted = journey.CompletedEdgeIds.Contains(completion);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct >= 2 && !adopted && !journey.DeclinedFixedActs.Contains(3)
                && journey.CurrentNodeId == source;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == 3
                && journey.CurrentNodeId == RawlsPositionState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == 3 && journey.CurrentNodeId == source
            && journey.DeclinedFixedActs.Contains(3);
    }

    public static string DescriptionKey(RawlsPositionState state) => state.Stage switch
    {
        RawlsPositionStage.BlindRationSacks =>
            state.OpeningSource == RawlsOpeningSource.MillBentham
                ? "BLIND_RATION_SACKS_MILL"
                : "BLIND_RATION_SACKS_KANT",
        RawlsPositionStage.ColdestParapetFirst => "COLDEST_PARAPET_FIRST",
        RawlsPositionStage.DifferenceProviso => "DIFFERENCE_PROVISO",
        RawlsPositionStage.OpenDrawRations => "OPEN_DRAW_RATIONS",
        RawlsPositionStage.Invitation => "INVITATION",
        RawlsPositionStage.RuleFrozen => "RULE_FROZEN_" + RuleKey(state.Rule) + "_" + state.Standing.ToString().ToUpperInvariant(),
        RawlsPositionStage.ResultExecuted => "RESULT_EXECUTED_" + RuleKey(state.Rule) + "_" + state.Standing.ToString().ToUpperInvariant(),
        RawlsPositionStage.ResultAmended => "RESULT_AMENDED_" + state.Standing.ToString().ToUpperInvariant(),
        RawlsPositionStage.ResultWithdrawn => "RESULT_WITHDRAWN",
        _ => "INVITATION",
    };

    public static string RuleKey(RawlsRule rule) => rule switch
    {
        RawlsRule.Minimum => "MINIMUM",
        RawlsRule.TotalDiscount => "TOTAL_DISCOUNT",
        RawlsRule.Lottery => "LOTTERY",
        _ => "MINIMUM",
    };

    public static string StageKey(RawlsPositionStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(RawlsPositionAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
