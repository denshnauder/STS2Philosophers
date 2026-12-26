using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum BaconSampleLedgerStage
{
    Invitation, Bias, Counterexample, Decision, ResultLimited, ResultControl, ResultKept, ResultDeclined,
    // ENC-234 redesigned Rousseau Empirical line: Act 1 ? (3 pages) & Act 2 fixed (4 pages), Version == 2.
    RedesignedAct1A,
    RedesignedAct1B,
    RedesignedAct1C,
    RedesignedAct2A,
    RedesignedAct2B,
    RedesignedAct2C,
    RedesignedAct2D,
}
internal enum BaconSampleLedgerAction
{
    None, AcceptInvitation, DeclineInvitation, CheckTribe, CheckCave, CheckMarket, CheckTheatre, TakeCounterSample, PublishLimited, TakeControlSample, KeepPrediction, Leave,
    ChooseAct1TestWells,
    ChooseAct1DeferWells,
    ConfirmAct1CounterexampleBox,
    ConfirmAct1DeclineFromB,
    ConfirmAct1Defer,
    ChooseAct2ThreeTables,
    ChooseAct2ColdWaterArchive,
    ChooseAct2StopForWind,
    ConfirmAct2CounterexampleBox,
    ConfirmAct2FarewellFromB,
    ConfirmAct2ColdWaterArchive,
    ConfirmAct2FarewellFromC,
    ConfirmAct2FarewellFromD,
}
internal enum BaconInquiryBias { None, Tribe, Cave, Market, Theatre }
internal enum BaconReportDisposition { None, Limited, Control, Kept }
internal enum BaconObservedSample { WarmRich, ColdPoor, WarmPoor, NormalPoor }

internal sealed class BaconSampleLedgerState : IJsonOnDeserialized
{
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "ARISTOTLE__LANGUAGE_AND_MEANING__CORE";
    public const string AdoptedNodeId = "FRANCIS_BACON__KNOWLEDGE_AND_DOUBT__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_048";
    private bool? _closed;
    public int Version { get; set; }
    public int ActIndex { get; set; } = 3;
    public string InstanceId { get; set; } = string.Empty;
    public string OckhamInstanceId { get; set; } = string.Empty;
    public BaconSampleLedgerStage Stage { get; set; } = (BaconSampleLedgerStage)(-1);
    public BaconSampleLedgerAction PendingAction { get; set; } = (BaconSampleLedgerAction)(-1);
    public List<BaconSampleLedgerAction> ConfirmedActions { get; set; } = null!;
    public List<BaconObservedSample> Samples { get; set; } = null!;
    public BaconInquiryBias Bias { get; set; }
    public BaconReportDisposition Disposition { get; set; }
    public bool FixedSlotResolved { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool Inspecting { get; set; }
    public DiderotPracticeState? Diderot { get; set; }
    public bool Closed { get => _closed ?? false; set => _closed = value; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool IsSocratesLine => IsRedesigned && string.Equals(OckhamInstanceId, "SOCRATES_VERIFY", StringComparison.Ordinal);

    [JsonIgnore]
    public bool GrantsCounterexampleBox => IsRedesigned && Closed && EdgeCommitted && ConfirmedActions is not null
        && (ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct1CounterexampleBox)
            || ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct2CounterexampleBox));

    [JsonIgnore]
    public bool OpensComteAct2 => IsRedesigned && !IsSocratesLine && ActIndex == 1 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct1CounterexampleBox);

    [JsonIgnore]
    public bool OpensComteAct3 => IsRedesigned && !IsSocratesLine && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct2CounterexampleBox)
            || ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct2ColdWaterArchive));

    [JsonIgnore]
    public bool OpensDiderotPool => OpensComteAct3;

    [JsonIgnore]
    public bool OpensNewtonAct2 => IsSocratesLine && ActIndex == 1 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct1CounterexampleBox);

    [JsonIgnore]
    public bool OpensNewtonAct3 => IsSocratesLine && ActIndex == 2 && Closed && EdgeCommitted
        && ConfirmedActions is not null
        && (ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct2CounterexampleBox)
            || ConfirmedActions.Contains(BaconSampleLedgerAction.ConfirmAct2ColdWaterArchive));

    [JsonIgnore]
    public bool OpensCopernicusAndGalileoPool => OpensNewtonAct3;

    public static BaconSampleLedgerState Create(string instanceId, string ockhamInstanceId) =>
        CreateAt(instanceId, 3, ockhamInstanceId);

    public static BaconSampleLedgerState CreateAt(string instanceId, int actIndex, string ockhamInstanceId) => new()
    {
        Version = 1, ActIndex = actIndex, InstanceId = instanceId, OckhamInstanceId = ockhamInstanceId,
        Stage = BaconSampleLedgerStage.Invitation, PendingAction = BaconSampleLedgerAction.None,
        ConfirmedActions = [], Samples = [BaconObservedSample.WarmRich, BaconObservedSample.ColdPoor], Closed = false,
        Diderot = actIndex == 3 ? DiderotPracticeState.Create($"{instanceId}:DIDEROT") : null,
    };

    public static BaconSampleLedgerState CreateRedesignedAct1(string instanceId) => new()
    {
        Version = RedesignedVersion, ActIndex = 1, InstanceId = instanceId, OckhamInstanceId = "ROUSSEAU_EMPIRICAL",
        Stage = BaconSampleLedgerStage.RedesignedAct1A, PendingAction = BaconSampleLedgerAction.None,
        ConfirmedActions = [], Samples = [], Closed = false,
    };

    public static BaconSampleLedgerState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion, ActIndex = 2, InstanceId = instanceId, OckhamInstanceId = "ROUSSEAU_EMPIRICAL",
        Stage = BaconSampleLedgerStage.RedesignedAct2A, PendingAction = BaconSampleLedgerAction.None,
        ConfirmedActions = [], Samples = [], Closed = false,
    };

    public static BaconSampleLedgerState CreateRedesignedSocratesAct1(string instanceId) => new()
    {
        Version = RedesignedVersion, ActIndex = 1, InstanceId = instanceId, OckhamInstanceId = "SOCRATES_VERIFY",
        Stage = BaconSampleLedgerStage.RedesignedAct1A, PendingAction = BaconSampleLedgerAction.None,
        ConfirmedActions = [], Samples = [], Closed = false,
    };

    public static BaconSampleLedgerState CreateRedesignedSocratesAct2(string instanceId) => new()
    {
        Version = RedesignedVersion, ActIndex = 2, InstanceId = instanceId, OckhamInstanceId = "SOCRATES_VERIFY",
        Stage = BaconSampleLedgerStage.RedesignedAct2A, PendingAction = BaconSampleLedgerAction.None,
        ConfirmedActions = [], Samples = [], Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty; OckhamInstanceId ??= string.Empty;
        if (ActIndex is < 1 or > 3) ActIndex = 3;
        Diderot?.NormalizeAfterLoad();
        if (!_closed.HasValue) Version = 0;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (ActIndex is < 1 or > 2 || string.IsNullOrWhiteSpace(InstanceId)
                || !_closed.HasValue || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != BaconSampleLedgerAction.None
                || PendingAction != BaconSampleLedgerAction.None
                    && !BaconSampleLedgerFlow.Options(Stage).Contains(PendingAction))
                return false;
            BaconSampleLedgerState replay = ActIndex == 1
                ? CreateRedesignedAct1(InstanceId)
                : CreateRedesignedAct2(InstanceId);
            foreach (var action in ConfirmedActions)
            {
                if (replay.Closed || !BaconSampleLedgerFlow.Options(replay.Stage).Contains(action)) return false;
                BaconSampleLedgerFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted
                && FixedSlotResolved == replay.FixedSlotResolved && Closed == replay.Closed;
        }
        if (Version != 1 || ActIndex is < 1 or > 3
            || string.IsNullOrWhiteSpace(InstanceId) || string.IsNullOrWhiteSpace(OckhamInstanceId)
            || !_closed.HasValue || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || Inspecting && (Diderot is null || Diderot.Closed)
            || Diderot is not null && !Diderot.IsUsable()
            || ConfirmedActions is null || ConfirmedActions.Count > 5 || Samples is null) return false;
        var legacyReplay = CreateAt(InstanceId, ActIndex, OckhamInstanceId);
        foreach (var action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !BaconSampleLedgerFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            BaconSampleLedgerFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Bias == legacyReplay.Bias && Disposition == legacyReplay.Disposition
            && Samples.SequenceEqual(legacyReplay.Samples) && FixedSlotResolved == legacyReplay.FixedSlotResolved
            && EdgeCommitted == legacyReplay.EdgeCommitted && Closed == legacyReplay.Closed
            && (PendingAction == BaconSampleLedgerAction.None
                || !Closed && BaconSampleLedgerFlow.Options(Stage).Contains(PendingAction));
    }
}

internal static class BaconSampleLedgerFlow
{
    public static IReadOnlyList<BaconSampleLedgerAction> Options(BaconSampleLedgerStage stage) => stage switch
    {
        BaconSampleLedgerStage.Invitation => [BaconSampleLedgerAction.AcceptInvitation, BaconSampleLedgerAction.DeclineInvitation],
        BaconSampleLedgerStage.Bias => [BaconSampleLedgerAction.CheckTribe, BaconSampleLedgerAction.CheckCave, BaconSampleLedgerAction.CheckMarket, BaconSampleLedgerAction.CheckTheatre],
        BaconSampleLedgerStage.Counterexample => [BaconSampleLedgerAction.TakeCounterSample],
        BaconSampleLedgerStage.Decision => [BaconSampleLedgerAction.PublishLimited, BaconSampleLedgerAction.TakeControlSample, BaconSampleLedgerAction.KeepPrediction],
        >= BaconSampleLedgerStage.ResultLimited and <= BaconSampleLedgerStage.ResultDeclined => [BaconSampleLedgerAction.Leave],
        BaconSampleLedgerStage.RedesignedAct1A => [BaconSampleLedgerAction.ChooseAct1TestWells, BaconSampleLedgerAction.ChooseAct1DeferWells],
        BaconSampleLedgerStage.RedesignedAct1B => [BaconSampleLedgerAction.ConfirmAct1CounterexampleBox, BaconSampleLedgerAction.ConfirmAct1DeclineFromB],
        BaconSampleLedgerStage.RedesignedAct1C => [BaconSampleLedgerAction.ConfirmAct1Defer],
        BaconSampleLedgerStage.RedesignedAct2A => [BaconSampleLedgerAction.ChooseAct2ThreeTables, BaconSampleLedgerAction.ChooseAct2ColdWaterArchive, BaconSampleLedgerAction.ChooseAct2StopForWind],
        BaconSampleLedgerStage.RedesignedAct2B => [BaconSampleLedgerAction.ConfirmAct2CounterexampleBox, BaconSampleLedgerAction.ConfirmAct2FarewellFromB],
        BaconSampleLedgerStage.RedesignedAct2C => [BaconSampleLedgerAction.ConfirmAct2ColdWaterArchive, BaconSampleLedgerAction.ConfirmAct2FarewellFromC],
        BaconSampleLedgerStage.RedesignedAct2D => [BaconSampleLedgerAction.ConfirmAct2FarewellFromD],
        _ => [],
    };
    internal static void Apply(BaconSampleLedgerState state, BaconSampleLedgerAction action)
    {
        switch (action)
        {
            case BaconSampleLedgerAction.AcceptInvitation: state.Stage = BaconSampleLedgerStage.Bias; break;
            case BaconSampleLedgerAction.DeclineInvitation:
                state.Stage = BaconSampleLedgerStage.ResultDeclined; state.FixedSlotResolved = true; break;
            case BaconSampleLedgerAction.CheckTribe: ChooseBias(state, BaconInquiryBias.Tribe); break;
            case BaconSampleLedgerAction.CheckCave: ChooseBias(state, BaconInquiryBias.Cave); break;
            case BaconSampleLedgerAction.CheckMarket: ChooseBias(state, BaconInquiryBias.Market); break;
            case BaconSampleLedgerAction.CheckTheatre: ChooseBias(state, BaconInquiryBias.Theatre); break;
            case BaconSampleLedgerAction.TakeCounterSample:
                state.Samples.Add(BaconObservedSample.WarmPoor); state.Stage = BaconSampleLedgerStage.Decision; break;
            case BaconSampleLedgerAction.PublishLimited:
                state.Disposition = BaconReportDisposition.Limited; state.Stage = BaconSampleLedgerStage.ResultLimited;
                state.FixedSlotResolved = state.EdgeCommitted = true; break;
            case BaconSampleLedgerAction.TakeControlSample:
                state.Samples.Add(BaconObservedSample.NormalPoor); state.Disposition = BaconReportDisposition.Control;
                state.Stage = BaconSampleLedgerStage.ResultControl; state.FixedSlotResolved = state.EdgeCommitted = true; break;
            case BaconSampleLedgerAction.KeepPrediction:
                state.Disposition = BaconReportDisposition.Kept; state.Stage = BaconSampleLedgerStage.ResultKept;
                state.FixedSlotResolved = true; break;
            case BaconSampleLedgerAction.Leave: state.Closed = true; break;
            case BaconSampleLedgerAction.ChooseAct1TestWells: state.Stage = BaconSampleLedgerStage.RedesignedAct1B; break;
            case BaconSampleLedgerAction.ChooseAct1DeferWells: state.Stage = BaconSampleLedgerStage.RedesignedAct1C; break;
            case BaconSampleLedgerAction.ConfirmAct1CounterexampleBox:
                state.FixedSlotResolved = state.EdgeCommitted = state.Closed = true; break;
            case BaconSampleLedgerAction.ConfirmAct1DeclineFromB:
            case BaconSampleLedgerAction.ConfirmAct1Defer:
                state.FixedSlotResolved = state.Closed = true; break;
            case BaconSampleLedgerAction.ChooseAct2ThreeTables: state.Stage = BaconSampleLedgerStage.RedesignedAct2B; break;
            case BaconSampleLedgerAction.ChooseAct2ColdWaterArchive: state.Stage = BaconSampleLedgerStage.RedesignedAct2C; break;
            case BaconSampleLedgerAction.ChooseAct2StopForWind: state.Stage = BaconSampleLedgerStage.RedesignedAct2D; break;
            case BaconSampleLedgerAction.ConfirmAct2CounterexampleBox:
            case BaconSampleLedgerAction.ConfirmAct2ColdWaterArchive:
                state.FixedSlotResolved = state.EdgeCommitted = state.Closed = true; break;
            case BaconSampleLedgerAction.ConfirmAct2FarewellFromB:
            case BaconSampleLedgerAction.ConfirmAct2FarewellFromC:
            case BaconSampleLedgerAction.ConfirmAct2FarewellFromD:
                state.FixedSlotResolved = state.Closed = true; break;
        }
        state.ConfirmedActions.Add(action); state.PendingAction = BaconSampleLedgerAction.None;
    }
    private static void ChooseBias(BaconSampleLedgerState state, BaconInquiryBias bias)
    { state.Bias = bias; state.Stage = BaconSampleLedgerStage.Counterexample; }

    public static WesternJourneyState OckhamHistoryJourney(WesternJourneyState journey) => new()
    {
        CurrentNodeId = BaconSampleLedgerState.SourceNodeId, LastFixedAct = 2,
        SeenThinkerIds = journey.SeenThinkerIds.Where(id => id != "FRANCIS_BACON").ToHashSet(StringComparer.Ordinal),
        CompletedEdgeIds = journey.CompletedEdgeIds.Where(id => id != BaconSampleLedgerState.CompletionEdgeId).ToHashSet(StringComparer.Ordinal),
        ResolvedQuestionActs = new(journey.ResolvedQuestionActs),
        DeclinedFixedActs = journey.DeclinedFixedActs.Where(act => act != 3).ToHashSet(),
    };
    public static bool IsRouteConsistent(BaconSampleLedgerState state, WesternJourneyState journey,
        OckhamNamesInquiryState? ockham, GorgiasSpeechInquiryState? gorgias)
    {
        if (state.IsRedesigned)
            return state.IsUsable() && !journey.RetainedEnding;
        if (state.ActIndex == 1)
        {
            if (!state.IsUsable() || journey.RetainedEnding) return false;
            if (!state.FixedSlotResolved)
                return journey.LastFixedAct == 1
                    && journey.CurrentNodeId == BaconSampleLedgerState.AdoptedNodeId
                    && !journey.ResolvedQuestionActs.Contains(2);
            return journey.LastFixedAct == 1
                && journey.CurrentNodeId == BaconSampleLedgerState.AdoptedNodeId
                && (state.EdgeCommitted || journey.DeclinedFixedActs.Contains(1));
        }
        if (state.ActIndex == 2)
        {
            if (!state.IsUsable() || journey.RetainedEnding) return false;
            bool laterEdge = journey.CompletedEdgeIds.Contains("WESTERN_EDGE_198")
                || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_166");
            if (!state.FixedSlotResolved)
                return !laterEdge && journey.LastFixedAct is 1 or 2
                    && journey.CurrentNodeId == BaconSampleLedgerState.AdoptedNodeId
                    && !journey.ResolvedQuestionActs.Contains(2);
            return journey.LastFixedAct == 2
                && journey.CurrentNodeId == BaconSampleLedgerState.AdoptedNodeId
                && !journey.ResolvedQuestionActs.Contains(2);
        }
        if (ockham is null || gorgias is null
            || !state.IsUsable() || !ockham.IsUsable() || !ockham.Closed || !ockham.QuestionReserved
            || !ockham.SecondFixedDeclined || state.OckhamInstanceId != ockham.InstanceId
            || ockham.Disposition is not (OckhamNamesDisposition.Annotated or OckhamNamesDisposition.Named or OckhamNamesDisposition.Kept)
            || !OckhamNamesInquiryFlow.IsRouteConsistent(ockham, OckhamHistoryJourney(journey), gorgias)
            || journey.ResolvedQuestionActs.Contains(3)) return false;
        bool edge = journey.CompletedEdgeIds.Contains(BaconSampleLedgerState.CompletionEdgeId);
        bool seen = journey.SeenThinkerIds.Contains("FRANCIS_BACON");
        if (!state.FixedSlotResolved)
            return !edge && !seen && !journey.RetainedEnding && journey.LastFixedAct >= 2
                && journey.CurrentNodeId == BaconSampleLedgerState.SourceNodeId && !journey.DeclinedFixedActs.Contains(3);
        return journey.LastFixedAct == 3 && (state.EdgeCommitted
            ? edge && seen && !journey.RetainedEnding && !journey.DeclinedFixedActs.Contains(3)
                && journey.CurrentNodeId == BaconSampleLedgerState.AdoptedNodeId
            : !edge && !seen && journey.RetainedEnding && journey.DeclinedFixedActs.Contains(3)
                && journey.CurrentNodeId == BaconSampleLedgerState.SourceNodeId);
    }
    public static bool TryPrepare(BaconSampleLedgerState state, BaconSampleLedgerAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != BaconSampleLedgerAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action; return true;
    }
    public static bool TryCommitPending(BaconSampleLedgerState state, WesternJourneyState journey,
        OckhamNamesInquiryState? ockham, GorgiasSpeechInquiryState? gorgias, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey, ockham, gorgias) || state.Closed || state.PendingAction == BaconSampleLedgerAction.None) return false;
        var action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            return IsRouteConsistent(state, journey, ockham, gorgias);
        }
        bool adopts = action is BaconSampleLedgerAction.PublishLimited or BaconSampleLedgerAction.TakeControlSample;
        bool declines = action is BaconSampleLedgerAction.DeclineInvitation or BaconSampleLedgerAction.KeepPrediction;
        if (state.ActIndex == 1)
        {
            if (declines && !graph.TryDecline(journey, "Fixed", 1)) return false;
            Apply(state, action);
            return IsRouteConsistent(state, journey, ockham, gorgias);
        }
        if (state.ActIndex == 2)
        {
            if (adopts && journey.LastFixedAct < 2 && !graph.TryReserveFixed(journey, 2)
                || declines && !graph.TryDecline(journey, "Fixed", 2)) return false;
            Apply(state, action);
            if (adopts) state.EdgeCommitted = true;
            return IsRouteConsistent(state, journey, ockham, gorgias);
        }
        if (adopts && !graph.TryApply(journey, BaconSampleLedgerState.CompletionEdgeId)
            || declines && (!graph.TryDecline(journey, "Fixed", 3) || !graph.TryRetainEnding(journey))) return false;
        Apply(state, action); return IsRouteConsistent(state, journey, ockham, gorgias);
    }
    public static string StageKey(BaconSampleLedgerStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(BaconSampleLedgerAction action) => UpperSnake(action.ToString());
    public static string DescriptionKey(BaconSampleLedgerState state) =>
        state.IsRedesigned
            ? StageKey(state.Stage)
            : state.Stage is BaconSampleLedgerStage.Counterexample or BaconSampleLedgerStage.Decision
                or BaconSampleLedgerStage.ResultLimited or BaconSampleLedgerStage.ResultControl or BaconSampleLedgerStage.ResultKept
                ? $"{StageKey(state.Stage)}_{UpperSnake(state.Bias.ToString())}" : StageKey(state.Stage);
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((character, index) =>
        index > 0 && char.IsUpper(character) ? new[] { '_', character } : new[] { char.ToUpperInvariant(character) }));
}
