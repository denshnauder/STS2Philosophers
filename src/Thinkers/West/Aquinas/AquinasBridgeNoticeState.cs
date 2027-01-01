using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum AquinasBridgeNoticeStage
{
    Invitation, Audit, BrokenBridge, ResultPublished, ResultEmergency, ResultKept, ResultDeclined,
    // ENC-230 redesigned Act 3 fixed pages (Version == 2).
    RedesignedOpening,
    RedesignedPublicRevision,
    RedesignedOneTimeException,
    RedesignedDeclined,
}

internal enum AquinasBridgeNoticeAction
{
    None, AcceptInvitation, DeclineInvitation, AuditAuthority, AuditPublication,
    PublishCorrection, VerifyException, KeepOldRule, Leave,
    // ENC-230 redesigned Act 3 fixed actions (Version == 2).
    ChoosePublicRevision,
    ChooseOneTimeException,
    ChooseDeclineRedesigned,
    ConfirmPublicRevision,
    ConfirmOneTimeException,
    BidFarewellRedesigned,
}

internal enum AquinasAudit { None, Authority, Publication }
internal enum AquinasRule { None, Published, Emergency, Kept, Declined }
internal enum AquinasRedesignedEntryKind { None, NightRaidGate, VaultOldSword }

internal sealed class AquinasBridgeNoticeState
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;
    public const string SourceNodeId = "ARISTOTLE__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string AdoptedNodeId = "THOMAS_AQUINAS__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_016";
    public const string CompletionEdgeId = "WESTERN_EDGE_045";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public AquinasBridgeNoticeStage Stage { get; set; }
    public AquinasBridgeNoticeAction PendingAction { get; set; }
    public List<AquinasBridgeNoticeAction> ConfirmedActions { get; set; } = [];
    public AquinasAudit Audit { get; set; }
    public AquinasRule Rule { get; set; }
    public AquinasRedesignedEntryKind EntryKind { get; set; } = AquinasRedesignedEntryKind.None;
    public bool FixedSlotResolved { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsSideGateKey => IsRedesigned && Closed && ConfirmedActions is not null
        && (ConfirmedActions.Contains(AquinasBridgeNoticeAction.ConfirmPublicRevision)
            || ConfirmedActions.Contains(AquinasBridgeNoticeAction.ConfirmOneTimeException));

    [JsonIgnore]
    public AquinasSideGateKeyVariant GrantedKeyVariant =>
        ConfirmedActions is not null && ConfirmedActions.Contains(AquinasBridgeNoticeAction.ConfirmOneTimeException)
            ? AquinasSideGateKeyVariant.OneTimeException
            : AquinasSideGateKeyVariant.PublicRevision;

    public static AquinasBridgeNoticeState Create(string id) => new() { InstanceId = id };

    public static AquinasBridgeNoticeState CreateRedesigned(string id, AquinasRedesignedEntryKind entryKind) => new()
    {
        Version = RedesignedVersion,
        InstanceId = id,
        EntryKind = entryKind,
        Stage = AquinasBridgeNoticeStage.RedesignedOpening,
        PendingAction = AquinasBridgeNoticeAction.None,
        ConfirmedActions = [],
        Audit = AquinasAudit.None,
        Rule = AquinasRule.None,
        FixedSlotResolved = false,
        EdgeCommitted = false,
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }

    public bool IsUsable()
    {
        if (Version == RedesignedVersion) return IsUsableRedesigned();
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || !Enum.IsDefined(Audit) || !Enum.IsDefined(Rule)
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != AquinasBridgeNoticeAction.None
            || PendingAction != AquinasBridgeNoticeAction.None
                && !AquinasBridgeNoticeFlow.Options(Stage).Contains(PendingAction)) return false;
        AquinasBridgeNoticeAction[] history = Closed
            ? ConfirmedActions.Take(ConfirmedActions.Count - 1).ToArray()
            : ConfirmedActions.ToArray();
        if (Closed && (ConfirmedActions.Count == 0
            || ConfirmedActions[^1] != AquinasBridgeNoticeAction.Leave)) return false;
        AquinasBridgeNoticeAction auditAction = Audit switch
        {
            AquinasAudit.Authority => AquinasBridgeNoticeAction.AuditAuthority,
            AquinasAudit.Publication => AquinasBridgeNoticeAction.AuditPublication,
            _ => AquinasBridgeNoticeAction.None,
        };
        AquinasBridgeNoticeAction finalAction = Rule switch
        {
            AquinasRule.Published => AquinasBridgeNoticeAction.PublishCorrection,
            AquinasRule.Emergency => AquinasBridgeNoticeAction.VerifyException,
            AquinasRule.Kept => AquinasBridgeNoticeAction.KeepOldRule,
            AquinasRule.Declined => AquinasBridgeNoticeAction.DeclineInvitation,
            _ => AquinasBridgeNoticeAction.None,
        };
        AquinasBridgeNoticeAction[] expected = Stage switch
        {
            AquinasBridgeNoticeStage.Invitation => [],
            AquinasBridgeNoticeStage.Audit => [AquinasBridgeNoticeAction.AcceptInvitation],
            AquinasBridgeNoticeStage.BrokenBridge when auditAction != AquinasBridgeNoticeAction.None =>
                [AquinasBridgeNoticeAction.AcceptInvitation, auditAction],
            AquinasBridgeNoticeStage.ResultDeclined => [AquinasBridgeNoticeAction.DeclineInvitation],
            >= AquinasBridgeNoticeStage.ResultPublished and <= AquinasBridgeNoticeStage.ResultKept
                when auditAction != AquinasBridgeNoticeAction.None && finalAction != AquinasBridgeNoticeAction.None =>
                [AquinasBridgeNoticeAction.AcceptInvitation, auditAction, finalAction],
            _ => [AquinasBridgeNoticeAction.None],
        };
        bool result = Stage >= AquinasBridgeNoticeStage.ResultPublished;
        bool adopted = Stage is AquinasBridgeNoticeStage.ResultPublished or AquinasBridgeNoticeStage.ResultEmergency;
        return history.SequenceEqual(expected) && FixedSlotResolved == result && EdgeCommitted == adopted
            && Rule == (Stage switch
            {
                AquinasBridgeNoticeStage.ResultPublished => AquinasRule.Published,
                AquinasBridgeNoticeStage.ResultEmergency => AquinasRule.Emergency,
                AquinasBridgeNoticeStage.ResultKept => AquinasRule.Kept,
                AquinasBridgeNoticeStage.ResultDeclined => AquinasRule.Declined,
                _ => AquinasRule.None,
            })
            && (Stage is not AquinasBridgeNoticeStage.Invitation and not AquinasBridgeNoticeStage.Audit
                || Audit == AquinasAudit.None)
            && (Stage != AquinasBridgeNoticeStage.ResultDeclined || Audit == AquinasAudit.None)
            && (!Closed || result);
    }

    private bool IsUsableRedesigned()
    {
        if (string.IsNullOrWhiteSpace(InstanceId)
            || EntryKind == AquinasRedesignedEntryKind.None || !Enum.IsDefined(EntryKind)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || ConfirmedActions is null || ConfirmedActions.Count > 2
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != AquinasBridgeNoticeAction.None
            || PendingAction != AquinasBridgeNoticeAction.None
                && !AquinasBridgeNoticeFlow.Options(Stage).Contains(PendingAction)) return false;
        AquinasBridgeNoticeStage replay = AquinasBridgeNoticeStage.RedesignedOpening;
        bool closed = false;
        bool adopted = false;
        foreach (AquinasBridgeNoticeAction action in ConfirmedActions)
        {
            if (closed || !AquinasBridgeNoticeFlow.Options(replay).Contains(action)) return false;
            replay = AquinasBridgeNoticeFlow.NextRedesigned(replay, action);
            if (action is AquinasBridgeNoticeAction.ConfirmPublicRevision
                or AquinasBridgeNoticeAction.ConfirmOneTimeException
                or AquinasBridgeNoticeAction.BidFarewellRedesigned)
            {
                closed = true;
                adopted = action is AquinasBridgeNoticeAction.ConfirmPublicRevision or AquinasBridgeNoticeAction.ConfirmOneTimeException;
            }
        }
        return replay == Stage && closed == Closed && FixedSlotResolved == closed && EdgeCommitted == adopted;
    }
}

internal static class AquinasBridgeNoticeFlow
{
    public static AquinasBridgeNoticeStage NextRedesigned(AquinasBridgeNoticeStage stage, AquinasBridgeNoticeAction action) => (stage, action) switch
    {
        (AquinasBridgeNoticeStage.RedesignedOpening, AquinasBridgeNoticeAction.ChoosePublicRevision) => AquinasBridgeNoticeStage.RedesignedPublicRevision,
        (AquinasBridgeNoticeStage.RedesignedOpening, AquinasBridgeNoticeAction.ChooseOneTimeException) => AquinasBridgeNoticeStage.RedesignedOneTimeException,
        (AquinasBridgeNoticeStage.RedesignedOpening, AquinasBridgeNoticeAction.ChooseDeclineRedesigned) => AquinasBridgeNoticeStage.RedesignedDeclined,
        _ => stage,
    };

    public static IReadOnlyList<AquinasBridgeNoticeAction> Options(AquinasBridgeNoticeStage stage) => stage switch
    {
        AquinasBridgeNoticeStage.Invitation => [AquinasBridgeNoticeAction.AcceptInvitation,
            AquinasBridgeNoticeAction.DeclineInvitation],
        AquinasBridgeNoticeStage.Audit => [AquinasBridgeNoticeAction.AuditAuthority,
            AquinasBridgeNoticeAction.AuditPublication],
        AquinasBridgeNoticeStage.BrokenBridge => [AquinasBridgeNoticeAction.PublishCorrection,
            AquinasBridgeNoticeAction.VerifyException, AquinasBridgeNoticeAction.KeepOldRule],
        >= AquinasBridgeNoticeStage.ResultPublished and <= AquinasBridgeNoticeStage.ResultDeclined =>
            [AquinasBridgeNoticeAction.Leave],
        // ENC-230 redesigned Act 3 fixed options.
        AquinasBridgeNoticeStage.RedesignedOpening =>
            [AquinasBridgeNoticeAction.ChoosePublicRevision, AquinasBridgeNoticeAction.ChooseOneTimeException, AquinasBridgeNoticeAction.ChooseDeclineRedesigned],
        AquinasBridgeNoticeStage.RedesignedPublicRevision => [AquinasBridgeNoticeAction.ConfirmPublicRevision],
        AquinasBridgeNoticeStage.RedesignedOneTimeException => [AquinasBridgeNoticeAction.ConfirmOneTimeException],
        AquinasBridgeNoticeStage.RedesignedDeclined => [AquinasBridgeNoticeAction.BidFarewellRedesigned],
        _ => [],
    };

    public static bool IsRouteConsistent(AquinasBridgeNoticeState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (!journey.CompletedEdgeIds.Contains(AquinasBridgeNoticeState.RequiredEdgeId)
            || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_017")) return false;
        if (!state.FixedSlotResolved)
            return journey.LastFixedAct >= 2 && journey.CurrentNodeId == AquinasBridgeNoticeState.SourceNodeId
                && !journey.DeclinedFixedActs.Contains(3)
                && !journey.CompletedEdgeIds.Contains(AquinasBridgeNoticeState.CompletionEdgeId);
        return journey.LastFixedAct == 3 && (state.EdgeCommitted
            ? journey.CurrentNodeId == AquinasBridgeNoticeState.AdoptedNodeId
                && journey.CompletedEdgeIds.Contains(AquinasBridgeNoticeState.CompletionEdgeId)
            : journey.CurrentNodeId == AquinasBridgeNoticeState.SourceNodeId
                && journey.DeclinedFixedActs.Contains(3)
                && !journey.CompletedEdgeIds.Contains(AquinasBridgeNoticeState.CompletionEdgeId));
    }

    public static bool TryPrepare(AquinasBridgeNoticeState state, AquinasBridgeNoticeAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != AquinasBridgeNoticeAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPending(AquinasBridgeNoticeState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == AquinasBridgeNoticeAction.None)
            return false;
        AquinasBridgeNoticeAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            bool adoptsRedesigned = action is AquinasBridgeNoticeAction.ConfirmPublicRevision or AquinasBridgeNoticeAction.ConfirmOneTimeException;
            bool declinesRedesigned = action == AquinasBridgeNoticeAction.BidFarewellRedesigned;
            if (adoptsRedesigned)
            {
                if (!journey.CompletedEdgeIds.Contains(AquinasBridgeNoticeState.CompletionEdgeId))
                    graph.TryApply(journey, AquinasBridgeNoticeState.CompletionEdgeId);
                if (journey.LastFixedAct < 3) journey.LastFixedAct = 3;
                state.Rule = action == AquinasBridgeNoticeAction.ConfirmPublicRevision
                    ? AquinasRule.Published : AquinasRule.Emergency;
            }
            else if (declinesRedesigned)
            {
                if (!journey.DeclinedFixedActs.Contains(3))
                    graph.TryDecline(journey, "Fixed", 3);
                if (journey.LastFixedAct < 3) journey.LastFixedAct = 3;
                state.Rule = AquinasRule.Declined;
            }
            state.Stage = NextRedesigned(state.Stage, action);
            state.Closed = adoptsRedesigned || declinesRedesigned;
            state.FixedSlotResolved |= state.Closed;
            state.EdgeCommitted |= adoptsRedesigned;
            state.ConfirmedActions.Add(action);
            state.PendingAction = AquinasBridgeNoticeAction.None;
            return IsRouteConsistent(state, journey);
        }

        bool adopts = action is AquinasBridgeNoticeAction.PublishCorrection or AquinasBridgeNoticeAction.VerifyException;
        bool declines = action is AquinasBridgeNoticeAction.DeclineInvitation or AquinasBridgeNoticeAction.KeepOldRule;
        if (adopts && !graph.TryApply(journey, AquinasBridgeNoticeState.CompletionEdgeId)
            || declines && !graph.TryDecline(journey, "Fixed", 3)) return false;
        switch (action)
        {
            case AquinasBridgeNoticeAction.AcceptInvitation: state.Stage = AquinasBridgeNoticeStage.Audit; break;
            case AquinasBridgeNoticeAction.DeclineInvitation:
                state.Rule = AquinasRule.Declined; state.Stage = AquinasBridgeNoticeStage.ResultDeclined; break;
            case AquinasBridgeNoticeAction.AuditAuthority:
                state.Audit = AquinasAudit.Authority; state.Stage = AquinasBridgeNoticeStage.BrokenBridge; break;
            case AquinasBridgeNoticeAction.AuditPublication:
                state.Audit = AquinasAudit.Publication; state.Stage = AquinasBridgeNoticeStage.BrokenBridge; break;
            case AquinasBridgeNoticeAction.PublishCorrection:
                state.Rule = AquinasRule.Published; state.Stage = AquinasBridgeNoticeStage.ResultPublished; break;
            case AquinasBridgeNoticeAction.VerifyException:
                state.Rule = AquinasRule.Emergency; state.Stage = AquinasBridgeNoticeStage.ResultEmergency; break;
            case AquinasBridgeNoticeAction.KeepOldRule:
                state.Rule = AquinasRule.Kept; state.Stage = AquinasBridgeNoticeStage.ResultKept; break;
            case AquinasBridgeNoticeAction.Leave: state.Closed = true; break;
            default: return false;
        }
        state.FixedSlotResolved |= adopts || declines;
        state.EdgeCommitted |= adopts;
        state.ConfirmedActions.Add(action);
        state.PendingAction = AquinasBridgeNoticeAction.None;
        return IsRouteConsistent(state, journey);
    }

    public static string EntryPrefix(AquinasRedesignedEntryKind kind) => kind switch
    {
        AquinasRedesignedEntryKind.NightRaidGate => "NIGHT_RAID",
        AquinasRedesignedEntryKind.VaultOldSword => "VAULT_SWORD",
        _ => "NIGHT_RAID",
    };

    public static string StageKey(AquinasBridgeNoticeStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(AquinasBridgeNoticeAction action) => UpperSnake(action.ToString());
    public static string DescriptionKey(AquinasBridgeNoticeState state)
    {
        if (state.IsRedesigned)
        {
            string prefix = EntryPrefix(state.EntryKind);
            return state.Stage switch
            {
                AquinasBridgeNoticeStage.RedesignedOpening => $"{prefix}_A",
                AquinasBridgeNoticeStage.RedesignedPublicRevision => $"{prefix}_B",
                AquinasBridgeNoticeStage.RedesignedOneTimeException => $"{prefix}_C",
                AquinasBridgeNoticeStage.RedesignedDeclined => $"{prefix}_D",
                _ => $"{prefix}_A",
            };
        }
        return state.Stage == AquinasBridgeNoticeStage.BrokenBridge
            ? $"BROKEN_BRIDGE_{UpperSnake(state.Audit.ToString())}"
            : StageKey(state.Stage);
    }
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((character, index) =>
        index > 0 && char.IsUpper(character) ? new[] { '_', character } : new[] { char.ToUpperInvariant(character) }));
}
