using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum KierkegaardFaithStage
{
    Invitation, ResultFaith, ResultEthical, ResultKept,
    RedesignedAct1A, RedesignedAct1B, RedesignedAct1C,
    RedesignedAct2A, RedesignedAct2B, RedesignedAct2C, RedesignedAct2D,
}
internal enum KierkegaardFaithAction
{
    None, FaithLeap, EthicalUniversal, KeepSocrates, Leave,
    ChooseAct1Cross, ChooseAct1Defer,
    ConfirmAct1Voucher, ConfirmAct1DeclineFromB, ConfirmAct1DeclineFromC,
    ChooseAct2OpenGate, ChooseAct2UniversalLaw, ChooseAct2DeferElders,
    ConfirmAct2Voucher, ConfirmAct2DeclineFromB,
    ConfirmAct2Universal, ConfirmAct2DeclineFromC,
    ConfirmAct2DeclineFromD,
}
internal enum KierkegaardFaithStandard { None, Faith, Ethical, Socratic }

/// <summary>
/// Kierkegaard's first-act room on the self-and-other line. The player either
/// takes the leap of faith, keeps the ethical universal, or stays with Socrates
/// and gives up the act's fixed slot.
/// </summary>
internal sealed class KierkegaardFaithState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "SOCRATES__VIRTUE_AND_HAPPINESS__CORE";
    public const string AdoptedNodeId = "SOREN_KIERKEGAARD__SELF_AND_OTHER__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_059";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public KierkegaardFaithStage Stage { get; set; }
    public KierkegaardFaithAction PendingAction { get; set; }
    public List<KierkegaardFaithAction> ConfirmedActions { get; set; } = [];
    public KierkegaardFaithStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool FixedDeclined { get; set; }
    public bool Closed { get; set; }
    public bool EarlySwitchToSartreAct2 { get; set; }
    public bool OpensSartreAct3 { get; set; }
    public bool GrantsBridgeVoucher { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    public static KierkegaardFaithState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static KierkegaardFaithState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static KierkegaardFaithState CreateRedesignedAct1(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 1,
        EdgeId = "WESTERN_EDGE_158",
        Stage = KierkegaardFaithStage.RedesignedAct1A,
    };

    public static KierkegaardFaithState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        EdgeId = CompletionEdgeId,
        Stage = KierkegaardFaithStage.RedesignedAct2A,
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
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is not (1 or 2)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != KierkegaardFaithAction.None
                || PendingAction != KierkegaardFaithAction.None
                    && !KierkegaardFaithFlow.Options(Stage).Contains(PendingAction))
                return false;
            var r = ActIndex == 1 ? CreateRedesignedAct1(InstanceId) : CreateRedesignedAct2(InstanceId);
            foreach (KierkegaardFaithAction action in ConfirmedActions)
            {
                if (r.Closed || !KierkegaardFaithFlow.Options(r.Stage).Contains(action)) return false;
                KierkegaardFaithFlow.Apply(r, action);
            }
            return Stage == r.Stage && Closed == r.Closed
                && EarlySwitchToSartreAct2 == r.EarlySwitchToSartreAct2
                && OpensSartreAct3 == r.OpensSartreAct3
                && GrantsBridgeVoucher == r.GrantsBridgeVoucher;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != KierkegaardFaithAction.None
            || PendingAction != KierkegaardFaithAction.None
                && !KierkegaardFaithFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (KierkegaardFaithAction action in ConfirmedActions)
        {
            if (replay.Closed || !KierkegaardFaithFlow.Options(replay.Stage).Contains(action)) return false;
            KierkegaardFaithFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && FixedDeclined == replay.FixedDeclined && Closed == replay.Closed;
    }
}

internal static class KierkegaardFaithFlow
{
    public static IReadOnlyList<KierkegaardFaithAction> Options(KierkegaardFaithStage stage) => stage switch
    {
        KierkegaardFaithStage.Invitation =>
            [KierkegaardFaithAction.FaithLeap, KierkegaardFaithAction.EthicalUniversal,
                KierkegaardFaithAction.KeepSocrates],
        KierkegaardFaithStage.ResultFaith or KierkegaardFaithStage.ResultEthical
            or KierkegaardFaithStage.ResultKept => [KierkegaardFaithAction.Leave],
        KierkegaardFaithStage.RedesignedAct1A =>
            [KierkegaardFaithAction.ChooseAct1Cross, KierkegaardFaithAction.ChooseAct1Defer],
        KierkegaardFaithStage.RedesignedAct1B =>
            [KierkegaardFaithAction.ConfirmAct1Voucher, KierkegaardFaithAction.ConfirmAct1DeclineFromB],
        KierkegaardFaithStage.RedesignedAct1C =>
            [KierkegaardFaithAction.ConfirmAct1DeclineFromC],
        KierkegaardFaithStage.RedesignedAct2A =>
            [KierkegaardFaithAction.ChooseAct2OpenGate, KierkegaardFaithAction.ChooseAct2UniversalLaw,
                KierkegaardFaithAction.ChooseAct2DeferElders],
        KierkegaardFaithStage.RedesignedAct2B =>
            [KierkegaardFaithAction.ConfirmAct2Voucher, KierkegaardFaithAction.ConfirmAct2DeclineFromB],
        KierkegaardFaithStage.RedesignedAct2C =>
            [KierkegaardFaithAction.ConfirmAct2Universal, KierkegaardFaithAction.ConfirmAct2DeclineFromC],
        KierkegaardFaithStage.RedesignedAct2D =>
            [KierkegaardFaithAction.ConfirmAct2DeclineFromD],
        _ => [],
    };

    public static bool TryPrepare(KierkegaardFaithState state, KierkegaardFaithAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != KierkegaardFaithAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(KierkegaardFaithState state, KierkegaardFaithAction action)
    {
        switch (action)
        {
            case KierkegaardFaithAction.FaithLeap:
                state.Standard = KierkegaardFaithStandard.Faith;
                state.EdgeCommitted = true;
                state.Stage = KierkegaardFaithStage.ResultFaith;
                break;
            case KierkegaardFaithAction.EthicalUniversal:
                state.Standard = KierkegaardFaithStandard.Ethical;
                state.EdgeCommitted = true;
                state.Stage = KierkegaardFaithStage.ResultEthical;
                break;
            case KierkegaardFaithAction.KeepSocrates:
                state.Standard = KierkegaardFaithStandard.Socratic;
                state.FixedDeclined = true;
                state.Stage = KierkegaardFaithStage.ResultKept;
                break;
            case KierkegaardFaithAction.Leave:
                state.Closed = true;
                break;
            case KierkegaardFaithAction.ChooseAct1Cross:
                state.Stage = KierkegaardFaithStage.RedesignedAct1B;
                break;
            case KierkegaardFaithAction.ChooseAct1Defer:
                state.Stage = KierkegaardFaithStage.RedesignedAct1C;
                break;
            case KierkegaardFaithAction.ConfirmAct1Voucher:
                state.EarlySwitchToSartreAct2 = true;
                state.GrantsBridgeVoucher = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case KierkegaardFaithAction.ConfirmAct1DeclineFromB:
            case KierkegaardFaithAction.ConfirmAct1DeclineFromC:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            case KierkegaardFaithAction.ChooseAct2OpenGate:
                state.Stage = KierkegaardFaithStage.RedesignedAct2B;
                break;
            case KierkegaardFaithAction.ChooseAct2UniversalLaw:
                state.Stage = KierkegaardFaithStage.RedesignedAct2C;
                break;
            case KierkegaardFaithAction.ChooseAct2DeferElders:
                state.Stage = KierkegaardFaithStage.RedesignedAct2D;
                break;
            case KierkegaardFaithAction.ConfirmAct2Voucher:
                state.OpensSartreAct3 = true;
                state.GrantsBridgeVoucher = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case KierkegaardFaithAction.ConfirmAct2Universal:
                state.OpensSartreAct3 = true;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case KierkegaardFaithAction.ConfirmAct2DeclineFromB:
            case KierkegaardFaithAction.ConfirmAct2DeclineFromC:
            case KierkegaardFaithAction.ConfirmAct2DeclineFromD:
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = KierkegaardFaithAction.None;
    }

    public static bool TryCommitPending(KierkegaardFaithState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == KierkegaardFaithAction.None) return false;
        KierkegaardFaithAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is KierkegaardFaithAction.FaithLeap or KierkegaardFaithAction.EthicalUniversal;
        bool declines = action == KierkegaardFaithAction.KeepSocrates;
        bool early158 = state.ActIndex == 1 && state.EdgeId == "WESTERN_EDGE_158";
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        // 158 is Kierkegaard's own first-act scene, not a fixed slot. Keeping
        // Socrates records the refusal in the scene without spending a second
        // fixed position or blocking the second act's Sartre room.
        if (declines && !early158 && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(KierkegaardFaithState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        // The 158 direction has already moved the player onto Kierkegaard. This
        // is his own first-act scene: it records the choice without spending a
        // second fixed slot, and leaves the second-act Sartre room untouched.
        if (state.ActIndex == 1 && state.EdgeId == "WESTERN_EDGE_158")
            return (!state.Closed || state.EdgeCommitted || state.FixedDeclined)
                && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_158")
                && journey.LastFixedAct == 1
                && journey.CurrentNodeId == KierkegaardFaithState.AdoptedNodeId;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        int declined = state.ActIndex;
        if (!state.EdgeCommitted && !state.FixedDeclined)
            return journey.LastFixedAct == state.ActIndex && !adopted && !journey.DeclinedFixedActs.Contains(declined)
                && journey.CurrentNodeId == KierkegaardFaithState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.FixedDeclined && adopted && journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                && journey.CurrentNodeId == KierkegaardFaithState.AdoptedNodeId;
        return !adopted && journey.LastFixedAct == state.ActIndex && journey.DeclinedFixedActs.Contains(declined)
            && journey.CurrentNodeId == KierkegaardFaithState.SourceNodeId;
    }

    public static string DescriptionKey(KierkegaardFaithState state) => state.Stage switch
    {
        KierkegaardFaithStage.Invitation => "INVITATION",
        KierkegaardFaithStage.ResultFaith => "RESULT_FAITH",
        KierkegaardFaithStage.ResultEthical => "RESULT_ETHICAL",
        KierkegaardFaithStage.ResultKept => "RESULT_KEPT",
        _ => UpperSnake(state.Stage.ToString()),
    };

    public static string StageKey(KierkegaardFaithStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(KierkegaardFaithAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
