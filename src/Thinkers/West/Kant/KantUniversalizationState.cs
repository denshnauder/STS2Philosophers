using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum KantUniversalizationStage
{
    Invitation, Maxim, ResultUniversal, ResultEmergency, ResultPrivate, ResultKept,
    // ENC-229 redesigned pages (Version == 2).
    RedesignedOpening,
    RedesignedWeigh,
    RedesignedUrgent,
    RedesignedDeclined,
}
internal enum KantUniversalizationAction
{
    None, StateMaxim, UniversalRule, PublicEmergencyException, PrivateException, KeepRousseau, Leave,
    // ENC-229 redesigned actions (Version == 2).
    ChooseWeighBranch,
    ChooseUrgentBranch,
    ChooseDeclineBranch,
    ConfirmWeighRule,
    ConfirmUrgentRule,
    BidFarewellRedesigned,
}
internal enum KantMaxim { None, Universal, EmergencyOnly, SelfOnly }
internal enum KantUniversalizationLoss { None, Exemption, VerificationSlot }
internal enum KantRedesignedEntryKind { None, Act2GateRule, Act3GateRule, Act3GranaryIou }

internal sealed class KantUniversalizationState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "ROUSSEAU__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string AdoptedNodeId = "IMMANUEL_KANT__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_021";
    public const string CompletionEdgeId = "WESTERN_EDGE_022";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public KantUniversalizationStage Stage { get; set; }
    public KantUniversalizationAction PendingAction { get; set; }
    public List<KantUniversalizationAction> ConfirmedActions { get; set; } = [];
    public KantMaxim Maxim { get; set; }
    public KantUniversalizationLoss Loss { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }

    public int ActIndex { get; set; } = 3;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public bool RoutePlaced { get; set; }
    public string RouteSourceNodeId { get; set; } = string.Empty;
    public KantRedesignedEntryKind EntryKind { get; set; } = KantRedesignedEntryKind.None;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsGateRule => IsRedesigned && Closed && ConfirmedActions is not null
        && (ConfirmedActions.Contains(KantUniversalizationAction.ConfirmWeighRule)
            || ConfirmedActions.Contains(KantUniversalizationAction.ConfirmUrgentRule));

    [JsonIgnore]
    public KantCityGateRuleVariant GrantedRuleVariant =>
        ConfirmedActions is not null && ConfirmedActions.Contains(KantUniversalizationAction.ConfirmUrgentRule)
            ? KantCityGateRuleVariant.Urgent
            : KantCityGateRuleVariant.Weigh;

    [JsonIgnore]
    public bool OpensRawls => IsRedesigned && EntryKind == KantRedesignedEntryKind.Act2GateRule
        && ActIndex == 2 && GrantsGateRule;

    public static KantUniversalizationState Create(string instanceId) => CreateAt(instanceId, 3, CompletionEdgeId);

    public static KantUniversalizationState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static KantUniversalizationState CreateRedesigned(string instanceId, KantRedesignedEntryKind entryKind) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = entryKind == KantRedesignedEntryKind.Act2GateRule ? 2 : 3,
        EdgeId = entryKind == KantRedesignedEntryKind.Act2GateRule ? "WESTERN_EDGE_172" : CompletionEdgeId,
        RoutePlaced = true,
        EntryKind = entryKind,
        Stage = KantUniversalizationStage.RedesignedOpening,
        PendingAction = KantUniversalizationAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        RouteSourceNodeId ??= string.Empty;
        if (ActIndex is < 1 or > 3) ActIndex = 3;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version == RedesignedVersion) return IsUsableRedesigned();
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || !Enum.IsDefined(Maxim) || !Enum.IsDefined(Loss)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != KantUniversalizationAction.None
            || PendingAction != KantUniversalizationAction.None
                && !KantUniversalizationFlow.Options(Stage).Contains(PendingAction)) return false;

        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (KantUniversalizationAction action in ConfirmedActions)
        {
            if (replay.Closed || !KantUniversalizationFlow.Options(replay.Stage).Contains(action)) return false;
            KantUniversalizationFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Maxim == replay.Maxim && Loss == replay.Loss
            && EdgeCommitted == replay.EdgeCommitted && FixedDeclined == replay.FixedDeclined
            && Closed == replay.Closed;
    }

    private bool IsUsableRedesigned()
    {
        if (string.IsNullOrWhiteSpace(InstanceId)
            || EntryKind == KantRedesignedEntryKind.None || !Enum.IsDefined(EntryKind)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || ConfirmedActions is null || ConfirmedActions.Count > 2
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != KantUniversalizationAction.None
            || PendingAction != KantUniversalizationAction.None
                && !KantUniversalizationFlow.Options(Stage).Contains(PendingAction)) return false;

        var replay = CreateRedesigned(InstanceId, EntryKind);
        foreach (KantUniversalizationAction action in ConfirmedActions)
        {
            if (replay.Closed || !KantUniversalizationFlow.Options(replay.Stage).Contains(action)) return false;
            KantUniversalizationFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class KantUniversalizationFlow
{
    public static IReadOnlyList<KantUniversalizationAction> Options(KantUniversalizationStage stage) => stage switch
    {
        KantUniversalizationStage.Invitation => [KantUniversalizationAction.StateMaxim, KantUniversalizationAction.KeepRousseau],
        KantUniversalizationStage.Maxim => [KantUniversalizationAction.UniversalRule, KantUniversalizationAction.PublicEmergencyException, KantUniversalizationAction.PrivateException],
        KantUniversalizationStage.ResultUniversal or KantUniversalizationStage.ResultEmergency
            or KantUniversalizationStage.ResultPrivate or KantUniversalizationStage.ResultKept =>
            [KantUniversalizationAction.Leave],
        // ENC-229 redesigned options.
        KantUniversalizationStage.RedesignedOpening =>
            [KantUniversalizationAction.ChooseWeighBranch, KantUniversalizationAction.ChooseUrgentBranch, KantUniversalizationAction.ChooseDeclineBranch],
        KantUniversalizationStage.RedesignedWeigh => [KantUniversalizationAction.ConfirmWeighRule],
        KantUniversalizationStage.RedesignedUrgent => [KantUniversalizationAction.ConfirmUrgentRule],
        KantUniversalizationStage.RedesignedDeclined => [KantUniversalizationAction.BidFarewellRedesigned],
        _ => [],
    };

    public static bool TryPrepare(KantUniversalizationState state, KantUniversalizationAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != KantUniversalizationAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(KantUniversalizationState state, KantUniversalizationAction action)
    {
        switch (action)
        {
            case KantUniversalizationAction.StateMaxim:
                state.Stage = KantUniversalizationStage.Maxim;
                break;
            case KantUniversalizationAction.UniversalRule:
                state.Maxim = KantMaxim.Universal;
                state.Loss = KantUniversalizationLoss.Exemption;
                state.EdgeCommitted = true;
                state.Stage = KantUniversalizationStage.ResultUniversal;
                break;
            case KantUniversalizationAction.PublicEmergencyException:
                state.Maxim = KantMaxim.EmergencyOnly;
                state.Loss = KantUniversalizationLoss.VerificationSlot;
                state.EdgeCommitted = true;
                state.Stage = KantUniversalizationStage.ResultEmergency;
                break;
            case KantUniversalizationAction.PrivateException:
                state.Maxim = KantMaxim.SelfOnly;
                state.Loss = KantUniversalizationLoss.None;
                state.EdgeCommitted = true;
                state.Stage = KantUniversalizationStage.ResultPrivate;
                break;
            case KantUniversalizationAction.KeepRousseau:
                state.FixedDeclined = true;
                state.Stage = KantUniversalizationStage.ResultKept;
                break;
            case KantUniversalizationAction.Leave:
                state.Closed = true;
                break;
            // ENC-229 redesigned transitions.
            case KantUniversalizationAction.ChooseWeighBranch:
                state.Stage = KantUniversalizationStage.RedesignedWeigh;
                break;
            case KantUniversalizationAction.ChooseUrgentBranch:
                state.Stage = KantUniversalizationStage.RedesignedUrgent;
                break;
            case KantUniversalizationAction.ChooseDeclineBranch:
                state.Stage = KantUniversalizationStage.RedesignedDeclined;
                break;
            case KantUniversalizationAction.ConfirmWeighRule:
                state.Maxim = KantMaxim.Universal;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case KantUniversalizationAction.ConfirmUrgentRule:
                state.Maxim = KantMaxim.EmergencyOnly;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case KantUniversalizationAction.BidFarewellRedesigned:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = KantUniversalizationAction.None;
    }

    public static bool TryCommitPending(KantUniversalizationState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == KantUniversalizationAction.None) return false;
        KantUniversalizationAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            if (action is KantUniversalizationAction.ConfirmWeighRule or KantUniversalizationAction.ConfirmUrgentRule)
            {
                if (!journey.CompletedEdgeIds.Contains(state.EdgeId))
                    graph.TryApply(journey, state.EdgeId);
                if (journey.LastFixedAct < state.ActIndex) journey.LastFixedAct = state.ActIndex;
            }
            else if (action == KantUniversalizationAction.BidFarewellRedesigned)
            {
                if (!journey.DeclinedFixedActs.Contains(state.ActIndex))
                    graph.TryDecline(journey, "Fixed", state.ActIndex);
                if (journey.LastFixedAct < state.ActIndex) journey.LastFixedAct = state.ActIndex;
            }
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }

        bool adopts = action is KantUniversalizationAction.UniversalRule
            or KantUniversalizationAction.PublicEmergencyException or KantUniversalizationAction.PrivateException;
        bool declines = action == KantUniversalizationAction.KeepRousseau;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId))
        {
            if (state.RoutePlaced && state.RouteSourceNodeId == AristotleCivicInquiryState.RequiredNodeId
                && journey.CurrentNodeId == AristotleCivicInquiryState.RequiredNodeId)
            {
                journey.CompletedEdgeIds.Add(state.EdgeId);
                journey.SeenThinkerIds.Add("IMMANUEL_KANT");
                journey.CurrentNodeId = KantUniversalizationState.AdoptedNodeId;
                journey.LastFixedAct = Math.Min(3, Math.Max(journey.LastFixedAct, state.ActIndex));
            }
            else if (!graph.TryApply(journey, state.EdgeId))
            {
                return false;
            }
        }
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex))
        {
            if (state.RoutePlaced && state.RouteSourceNodeId == AristotleCivicInquiryState.RequiredNodeId
                && journey.CurrentNodeId == AristotleCivicInquiryState.RequiredNodeId
                && journey.LastFixedAct < state.ActIndex - 1)
            {
                journey.LastFixedAct = state.ActIndex;
                journey.DeclinedFixedActs.Add(state.ActIndex);
            }
            else if (!graph.TryDecline(journey, "Fixed", state.ActIndex))
            {
                return false;
            }
        }
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(KantUniversalizationState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        int act = state.ActIndex;
        bool onRoute = state.RoutePlaced;
        bool isChecksReturn = onRoute && state.RouteSourceNodeId == AristotleCivicInquiryState.RequiredNodeId;
        bool atSource = journey.CurrentNodeId == KantUniversalizationState.SourceNodeId
            || state.RouteSourceNodeId.Length > 0 && journey.CurrentNodeId == state.RouteSourceNodeId;
        if (!onRoute && !journey.CompletedEdgeIds.Contains(KantUniversalizationState.RequiredEdgeId)) return false;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct >= (isChecksReturn ? 1 : onRoute ? act : 2) && !adopted
                && !journey.DeclinedFixedActs.Contains(act)
                && (onRoute || atSource);
        int advanced = Math.Min(3, act + 1);
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == advanced
                && (onRoute || journey.CurrentNodeId == KantUniversalizationState.AdoptedNodeId);
        return !adopted && journey.LastFixedAct == act
            && (onRoute || atSource)
            && journey.DeclinedFixedActs.Contains(act);
    }

    public static string EntryPrefix(KantRedesignedEntryKind kind) => kind switch
    {
        KantRedesignedEntryKind.Act2GateRule => "ACT2_GATE",
        KantRedesignedEntryKind.Act3GateRule => "ACT3_GATE",
        KantRedesignedEntryKind.Act3GranaryIou => "ACT3_GRANARY",
        _ => "ACT3_GATE",
    };

    public static string DescriptionKey(KantUniversalizationState state)
    {
        if (state.IsRedesigned)
        {
            string prefix = EntryPrefix(state.EntryKind);
            return state.Stage switch
            {
                KantUniversalizationStage.RedesignedOpening => $"{prefix}_A",
                KantUniversalizationStage.RedesignedWeigh => $"{prefix}_B",
                KantUniversalizationStage.RedesignedUrgent => $"{prefix}_C",
                KantUniversalizationStage.RedesignedDeclined => $"{prefix}_D",
                _ => $"{prefix}_A",
            };
        }
        return state.Stage switch
        {
            KantUniversalizationStage.Invitation => "INVITATION",
            KantUniversalizationStage.Maxim => "MAXIM",
            KantUniversalizationStage.ResultUniversal => "RESULT_UNIVERSAL",
            KantUniversalizationStage.ResultEmergency => "RESULT_EMERGENCY",
            KantUniversalizationStage.ResultPrivate => "RESULT_PRIVATE",
            KantUniversalizationStage.ResultKept => "RESULT_KEPT",
            _ => "INVITATION",
        };
    }

    public static string StageKey(KantUniversalizationStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(KantUniversalizationAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
