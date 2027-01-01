using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum AristotleCivicInquiryStage
{
    Invitation, Arrangement, CentralChallenge, RotationChallenge,
    SharedDecision, KeptControl, ExtendedTurn, KeptRoll,
    ResultAdopted, ResultKept, ResultStopped, ResultDeclined,
    SoleSealBranch, RotationBranch, OriginalLedger,
}

internal enum AristotleCivicInquiryAction
{
    None, AcceptInvitation, DeclineInvitation, Centralize, Rotate,
    ShareDecision, KeepControl, GiveTurn, KeepRoll, AdoptInquiry, KeepPlato, StopInquiry, Leave,
    OpenSoleSeal, OpenRotation, KeepOriginalLedger,
    ConfirmSoleSeal, ConfirmRotation, FarewellAristotle,
}

internal sealed class AristotleCivicInquiryState
{
    public const int LegacyVersion = 1;
    public const int RedesignedVersion = 2;
    public const string RequiredNodeId = "PLATO__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string AdoptedNodeId = "ARISTOTLE__FREEDOM_AND_INSTITUTIONS__CORE";
    public const string EdgeId = "WESTERN_EDGE_016";
    public int Version { get; set; } = LegacyVersion;
    public string InstanceId { get; set; } = string.Empty;
    public AristotleCivicInquiryStage Stage { get; set; }
    public AristotleCivicInquiryAction PendingAction { get; set; }
    public List<AristotleCivicInquiryAction> ConfirmedActions { get; set; } = [];
    public bool Closed { get; set; }
    [JsonIgnore] public bool IsRedesigned => Version == RedesignedVersion;
    [JsonIgnore] public bool GrantsSoleSealLedger => IsRedesigned && Closed && Stage == AristotleCivicInquiryStage.SoleSealBranch;
    [JsonIgnore] public bool GrantsRotationLedger => IsRedesigned && Closed && Stage == AristotleCivicInquiryStage.RotationBranch;

    public static AristotleCivicInquiryState Create(string instanceId) => new() { InstanceId = instanceId };
    public static AristotleCivicInquiryState CreateRedesigned(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        Stage = AristotleCivicInquiryStage.Invitation,
    };
    public void NormalizeAfterLoad() { InstanceId ??= string.Empty; ConfirmedActions ??= []; }
    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ConfirmedActions is null
                || ConfirmedActions.Count > 2 || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
            var replay = AristotleCivicInquiryStage.Invitation;
            bool closed = false;
            foreach (var action in ConfirmedActions)
            {
                if (closed || !AristotleCivicInquiryFlow.RedesignedOptions(replay).Contains(action)) return false;
                closed = action is AristotleCivicInquiryAction.ConfirmSoleSeal
                    or AristotleCivicInquiryAction.ConfirmRotation
                    or AristotleCivicInquiryAction.FarewellAristotle;
                replay = AristotleCivicInquiryFlow.Next(replay, action);
            }
            return replay == Stage && closed == Closed
                && (PendingAction == AristotleCivicInquiryAction.None
                    || (!Closed && AristotleCivicInquiryFlow.RedesignedOptions(Stage).Contains(PendingAction)));
        }

        if (Version != LegacyVersion || string.IsNullOrWhiteSpace(InstanceId) || ConfirmedActions is null
            || ConfirmedActions.Count > 6 || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
        var legacyReplay = AristotleCivicInquiryStage.Invitation;
        bool legacyClosed = false;
        foreach (var action in ConfirmedActions)
        {
            if (legacyClosed || !AristotleCivicInquiryFlow.Options(legacyReplay).Contains(action)) return false;
            legacyClosed = action == AristotleCivicInquiryAction.Leave;
            legacyReplay = AristotleCivicInquiryFlow.Next(legacyReplay, action);
        }
        return legacyReplay == Stage && legacyClosed == Closed
            && (PendingAction == AristotleCivicInquiryAction.None
                || (!Closed && AristotleCivicInquiryFlow.Options(Stage).Contains(PendingAction)));
    }
}

internal static class AristotleCivicInquiryFlow
{
    public static IReadOnlyList<AristotleCivicInquiryAction> Options(AristotleCivicInquiryState state) =>
        state.IsRedesigned ? RedesignedOptions(state.Stage) : Options(state.Stage);

    internal static IReadOnlyList<AristotleCivicInquiryAction> RedesignedOptions(AristotleCivicInquiryStage stage) => stage switch
    {
        AristotleCivicInquiryStage.Invitation => [AristotleCivicInquiryAction.OpenSoleSeal,
            AristotleCivicInquiryAction.OpenRotation, AristotleCivicInquiryAction.KeepOriginalLedger],
        AristotleCivicInquiryStage.SoleSealBranch => [AristotleCivicInquiryAction.ConfirmSoleSeal],
        AristotleCivicInquiryStage.RotationBranch => [AristotleCivicInquiryAction.ConfirmRotation],
        AristotleCivicInquiryStage.OriginalLedger => [AristotleCivicInquiryAction.FarewellAristotle],
        _ => [],
    };
    public static IReadOnlyList<AristotleCivicInquiryAction> Options(AristotleCivicInquiryStage stage) => stage switch
    {
        AristotleCivicInquiryStage.Invitation => [AristotleCivicInquiryAction.AcceptInvitation, AristotleCivicInquiryAction.DeclineInvitation],
        AristotleCivicInquiryStage.Arrangement => [AristotleCivicInquiryAction.Centralize, AristotleCivicInquiryAction.Rotate, AristotleCivicInquiryAction.StopInquiry],
        AristotleCivicInquiryStage.CentralChallenge => [AristotleCivicInquiryAction.ShareDecision, AristotleCivicInquiryAction.KeepControl, AristotleCivicInquiryAction.StopInquiry],
        AristotleCivicInquiryStage.RotationChallenge => [AristotleCivicInquiryAction.GiveTurn, AristotleCivicInquiryAction.KeepRoll, AristotleCivicInquiryAction.StopInquiry],
        AristotleCivicInquiryStage.SharedDecision or AristotleCivicInquiryStage.KeptControl
            or AristotleCivicInquiryStage.ExtendedTurn or AristotleCivicInquiryStage.KeptRoll =>
            [AristotleCivicInquiryAction.AdoptInquiry, AristotleCivicInquiryAction.KeepPlato],
        AristotleCivicInquiryStage.ResultAdopted or AristotleCivicInquiryStage.ResultKept
            or AristotleCivicInquiryStage.ResultStopped or AristotleCivicInquiryStage.ResultDeclined => [AristotleCivicInquiryAction.Leave],
        _ => [],
    };
    internal static AristotleCivicInquiryStage Next(AristotleCivicInquiryStage stage, AristotleCivicInquiryAction action) => action switch
    {
        AristotleCivicInquiryAction.AcceptInvitation => AristotleCivicInquiryStage.Arrangement,
        AristotleCivicInquiryAction.DeclineInvitation => AristotleCivicInquiryStage.ResultDeclined,
        AristotleCivicInquiryAction.Centralize => AristotleCivicInquiryStage.CentralChallenge,
        AristotleCivicInquiryAction.Rotate => AristotleCivicInquiryStage.RotationChallenge,
        AristotleCivicInquiryAction.ShareDecision => AristotleCivicInquiryStage.SharedDecision,
        AristotleCivicInquiryAction.KeepControl => AristotleCivicInquiryStage.KeptControl,
        AristotleCivicInquiryAction.GiveTurn => AristotleCivicInquiryStage.ExtendedTurn,
        AristotleCivicInquiryAction.KeepRoll => AristotleCivicInquiryStage.KeptRoll,
        AristotleCivicInquiryAction.AdoptInquiry => AristotleCivicInquiryStage.ResultAdopted,
        AristotleCivicInquiryAction.KeepPlato => AristotleCivicInquiryStage.ResultKept,
        AristotleCivicInquiryAction.StopInquiry => AristotleCivicInquiryStage.ResultStopped,
        AristotleCivicInquiryAction.OpenSoleSeal => AristotleCivicInquiryStage.SoleSealBranch,
        AristotleCivicInquiryAction.OpenRotation => AristotleCivicInquiryStage.RotationBranch,
        AristotleCivicInquiryAction.KeepOriginalLedger => AristotleCivicInquiryStage.OriginalLedger,
        _ => stage,
    };
    public static bool TryPrepare(AristotleCivicInquiryState state, AristotleCivicInquiryAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != AristotleCivicInquiryAction.None
            || !Options(state).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }
    private static bool ResolvesFixed(AristotleCivicInquiryAction action) => action is
        AristotleCivicInquiryAction.AdoptInquiry or AristotleCivicInquiryAction.KeepPlato
        or AristotleCivicInquiryAction.StopInquiry or AristotleCivicInquiryAction.DeclineInvitation
        or AristotleCivicInquiryAction.ConfirmSoleSeal or AristotleCivicInquiryAction.ConfirmRotation
        or AristotleCivicInquiryAction.FarewellAristotle;
    private static bool IsAdoptAction(AristotleCivicInquiryAction action) => action is
        AristotleCivicInquiryAction.AdoptInquiry or AristotleCivicInquiryAction.ConfirmSoleSeal
        or AristotleCivicInquiryAction.ConfirmRotation;
    private static bool ResolvedMatches(WesternJourneyState journey, bool adopted) =>
        journey.LastFixedAct == 2 && (adopted
            ? journey.CurrentNodeId == AristotleCivicInquiryState.AdoptedNodeId
                && journey.CompletedEdgeIds.Contains(AristotleCivicInquiryState.EdgeId)
                && !journey.DeclinedFixedActs.Contains(2)
            : journey.CurrentNodeId == AristotleCivicInquiryState.RequiredNodeId
                && journey.DeclinedFixedActs.Contains(2)
                && !journey.CompletedEdgeIds.Contains(AristotleCivicInquiryState.EdgeId));
    public static bool TryCommitPending(AristotleCivicInquiryState state, WesternJourneyState journey, WesternRouteGraph graph)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction == AristotleCivicInquiryAction.None) return false;
        var action = state.PendingAction;
        bool wasResolved = state.ConfirmedActions.Any(ResolvesFixed);
        bool adopted = state.ConfirmedActions.Any(IsAdoptAction);
        if (wasResolved)
        {
            if (!ResolvedMatches(journey, adopted)) return false;
        }
        else if (ResolvesFixed(action) && ResolvedMatches(journey, IsAdoptAction(action))) { }
        else
        {
            bool checksAfterMontesquieuDecline = journey.RouteRules
                && journey.RouteId == "CHECKS_AND_JUSTICE"
                && journey.LastFixedAct is 1 or 2;
            if ((!checksAfterMontesquieuDecline && journey.LastFixedAct != 1)
                || journey.CurrentNodeId != AristotleCivicInquiryState.RequiredNodeId
                || journey.RetainedEnding || journey.CompletedEdgeIds.Contains(AristotleCivicInquiryState.EdgeId)) return false;
            if (ResolvesFixed(action))
            {
                if (checksAfterMontesquieuDecline)
                {
                    if (IsAdoptAction(action))
                    {
                        journey.CompletedEdgeIds.Add(AristotleCivicInquiryState.EdgeId);
                        journey.SeenThinkerIds.Add("ARISTOTLE");
                        journey.CurrentNodeId = AristotleCivicInquiryState.AdoptedNodeId;
                        journey.LastFixedAct = 2;
                        journey.DeclinedFixedActs.Remove(2);
                    }
                    else
                    {
                        journey.LastFixedAct = 2;
                        journey.DeclinedFixedActs.Add(2);
                    }
                }
                else if (!(IsAdoptAction(action)
                    ? graph.TryApply(journey, AristotleCivicInquiryState.EdgeId) : graph.TryDecline(journey, "Fixed", 2)))
                {
                    return false;
                }
            }
        }
        state.Stage = Next(state.Stage, action);
        state.Closed = action is AristotleCivicInquiryAction.Leave
            or AristotleCivicInquiryAction.ConfirmSoleSeal
            or AristotleCivicInquiryAction.ConfirmRotation
            or AristotleCivicInquiryAction.FarewellAristotle;
        state.ConfirmedActions.Add(action);
        state.PendingAction = AristotleCivicInquiryAction.None;
        return true;
    }
    public static string StageKey(AristotleCivicInquiryState state) => state.IsRedesigned
        ? state.Stage switch
        {
            AristotleCivicInquiryStage.Invitation => "REDESIGN_A",
            AristotleCivicInquiryStage.SoleSealBranch => "REDESIGN_B",
            AristotleCivicInquiryStage.RotationBranch => "REDESIGN_C",
            AristotleCivicInquiryStage.OriginalLedger => "REDESIGN_D",
            _ => "REDESIGN_A",
        }
        : StageKey(state.Stage);
    public static string DescriptionKey(AristotleCivicInquiryState state) => state.IsRedesigned
        ? state.Stage switch
        {
            AristotleCivicInquiryStage.Invitation => "REDESIGN_A",
            AristotleCivicInquiryStage.SoleSealBranch => state.Closed ? "REDESIGN_B_RESULT" : "REDESIGN_B",
            AristotleCivicInquiryStage.RotationBranch => state.Closed ? "REDESIGN_C_RESULT" : "REDESIGN_C",
            AristotleCivicInquiryStage.OriginalLedger => state.Closed ? "REDESIGN_D_RESULT" : "REDESIGN_D",
            _ => "REDESIGN_A",
        }
        : StageKey(state.Stage);
    public static string StageKey(AristotleCivicInquiryStage stage) => ToUpperSnake(stage.ToString());
    public static string ActionKey(AristotleCivicInquiryAction action) => ToUpperSnake(action.ToString());
    private static string ToUpperSnake(string value) => string.Concat(value.SelectMany((character, index) =>
        index > 0 && char.IsUpper(character) ? new[] { '_', character } : new[] { char.ToUpperInvariant(character) }));
}
