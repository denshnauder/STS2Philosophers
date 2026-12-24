using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum WittgensteinGameStage
{
    Invitation, ResultGame, ResultPicture, ResultKept,
    // Redesigned ENC-233 Act 2 Early Wittgenstein
    Act2EarlyInvitation,
    Act2EarlyPictureResult,
    Act2EarlyBoundaryResult,
    Act2EarlyKeepResult,
    // Redesigned ENC-233 Act 3 Late Wittgenstein (from Early Wittgenstein / Carnap)
    Act3LateInvitation,
    Act3LateGameResult,
    Act3LateUsageResult,
    Act3LateDictResult,
    // Redesigned ENC-233 Act 3 Picture & Expression (from Act 2 Russell)
    Act3RussellInvitation,
    Act3RussellPictureResult,
    Act3RussellBoundaryResult,
    Act3RussellKeepResult,
}

internal enum WittgensteinGameAction
{
    None, LanguageGame, PictureTheory, KeepRussell, Leave,
    // Act 2 Early
    Act2EarlyPicture,
    Act2EarlyBoundary,
    Act2EarlyKeep,
    ConfirmAct2EarlyPicture,
    LeaveAct2EarlyB,
    ConfirmAct2EarlyBoundary,
    LeaveAct2EarlyC,
    LeaveAct2EarlyD,
    // Act 3 Late
    Act3LateGame,
    Act3LateUsage,
    Act3LateDict,
    ConfirmAct3LateGame,
    LeaveAct3LateB,
    ConfirmAct3LateUsage,
    LeaveAct3LateD,
    // Act 3 Russell
    Act3RussellPicture,
    Act3RussellBoundary,
    Act3RussellKeep,
    ConfirmAct3RussellPicture,
    LeaveAct3RussellB,
    ConfirmAct3RussellBoundary,
    LeaveAct3RussellD,
}

internal enum WittgensteinGameStandard { None, Game, Picture, Russellian }

internal sealed class WittgensteinGameState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "BERTRAND_RUSSELL__LANGUAGE_AND_MEANING__CORE";
    public const string AdoptedNodeId = "LUDWIG_WITTGENSTEIN__LANGUAGE_AND_MEANING__CORE";
    public const string RequiredEdgeId = "WESTERN_EDGE_078";
    public const string CompletionEdgeId = "WESTERN_EDGE_079";
    public const string EarlySourceNodeId = "ARISTOTLE__LANGUAGE_AND_MEANING__CORE";
    public const string EarlyCompletionEdgeId = "WESTERN_EDGE_152";
    public const string LateFormalCompletionEdgeId = "WESTERN_EDGE_185";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool IsRedesigned { get; set; }
    public bool RussellOpening { get; set; }
    public int ActIndex { get; set; } = 3;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public bool FixedMode { get; set; }
    public string FixedSourceNodeId { get; set; } = string.Empty;
    public bool FixedDeclined { get; set; }
    public WittgensteinGameStage Stage { get; set; }
    public WittgensteinGameAction PendingAction { get; set; }
    public List<WittgensteinGameAction> ConfirmedActions { get; set; } = [];
    public WittgensteinGameStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool QuestionDeclined { get; set; }
    public bool CardRemovalResolved { get; set; }
    public bool Closed { get; set; }

    [JsonIgnore]
    public bool AdoptedEarlyAct2 => IsRedesigned && ActIndex == 2 && ConfirmedActions is not null
        && (ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct2EarlyPicture)
            || ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct2EarlyBoundary));

    [JsonIgnore]
    public bool AdoptedLateAct3 => IsRedesigned && ActIndex == 3 && !RussellOpening && ConfirmedActions is not null
        && (ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct3LateGame)
            || ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct3LateUsage));

    [JsonIgnore]
    public bool GrantsGameRuleCard => IsRedesigned && ConfirmedActions is not null
        && (ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct2EarlyPicture)
            || ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct3LateGame)
            || ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct3RussellPicture));

    [JsonIgnore]
    public bool GrantsCardRemoval => IsRedesigned && ConfirmedActions is not null
        && (ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct2EarlyBoundary)
            || ConfirmedActions.Contains(WittgensteinGameAction.ConfirmAct3RussellBoundary));

    public static WittgensteinGameState Create(string instanceId) =>
        CreateAt(instanceId, 3, CompletionEdgeId, fixedMode: false);

    public static WittgensteinGameState CreateAt(string instanceId, int actIndex, string edgeId, bool fixedMode) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId, FixedMode = fixedMode };

    public static WittgensteinGameState CreateRedesignedAct2Early(string instanceId) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        ActIndex = 2,
        FixedMode = true,
        EdgeId = EarlyCompletionEdgeId,
        Stage = WittgensteinGameStage.Act2EarlyInvitation,
    };

    public static WittgensteinGameState CreateRedesignedAct3Late(string instanceId) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        RussellOpening = false,
        ActIndex = 3,
        FixedMode = true,
        EdgeId = CompletionEdgeId,
        Stage = WittgensteinGameStage.Act3LateInvitation,
    };

    public static WittgensteinGameState CreateRedesignedAct3Russell(string instanceId) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        RussellOpening = true,
        ActIndex = 3,
        FixedMode = true,
        EdgeId = LateFormalCompletionEdgeId,
        Stage = WittgensteinGameStage.Act3RussellInvitation,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        FixedSourceNodeId ??= string.Empty;
        if (ActIndex is < 2 or > 3) ActIndex = 3;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != WittgensteinGameAction.None
            || PendingAction != WittgensteinGameAction.None
                && !WittgensteinGameFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = IsRedesigned
            ? (ActIndex == 2
                ? CreateRedesignedAct2Early(InstanceId)
                : RussellOpening
                    ? CreateRedesignedAct3Russell(InstanceId)
                    : CreateRedesignedAct3Late(InstanceId))
            : CreateAt(InstanceId, ActIndex, EdgeId, FixedMode);
        foreach (WittgensteinGameAction action in ConfirmedActions)
        {
            if (replay.Closed || !WittgensteinGameFlow.Options(replay.Stage).Contains(action)) return false;
            WittgensteinGameFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && QuestionDeclined == replay.QuestionDeclined && FixedDeclined == replay.FixedDeclined
            && Closed == replay.Closed;
    }
}

internal static class WittgensteinGameFlow
{
    public static IReadOnlyList<WittgensteinGameAction> Options(WittgensteinGameStage stage) => stage switch
    {
        // Legacy
        WittgensteinGameStage.Invitation =>
            [WittgensteinGameAction.LanguageGame, WittgensteinGameAction.PictureTheory,
                WittgensteinGameAction.KeepRussell],
        WittgensteinGameStage.ResultGame or WittgensteinGameStage.ResultPicture
            or WittgensteinGameStage.ResultKept => [WittgensteinGameAction.Leave],
        // Act 2 Early
        WittgensteinGameStage.Act2EarlyInvitation =>
            [WittgensteinGameAction.Act2EarlyPicture, WittgensteinGameAction.Act2EarlyBoundary,
                WittgensteinGameAction.Act2EarlyKeep],
        WittgensteinGameStage.Act2EarlyPictureResult =>
            [WittgensteinGameAction.ConfirmAct2EarlyPicture, WittgensteinGameAction.LeaveAct2EarlyB],
        WittgensteinGameStage.Act2EarlyBoundaryResult =>
            [WittgensteinGameAction.ConfirmAct2EarlyBoundary, WittgensteinGameAction.LeaveAct2EarlyC],
        WittgensteinGameStage.Act2EarlyKeepResult =>
            [WittgensteinGameAction.LeaveAct2EarlyD],
        // Act 3 Late
        WittgensteinGameStage.Act3LateInvitation =>
            [WittgensteinGameAction.Act3LateGame, WittgensteinGameAction.Act3LateUsage,
                WittgensteinGameAction.Act3LateDict],
        WittgensteinGameStage.Act3LateGameResult =>
            [WittgensteinGameAction.ConfirmAct3LateGame, WittgensteinGameAction.LeaveAct3LateB],
        WittgensteinGameStage.Act3LateUsageResult =>
            [WittgensteinGameAction.ConfirmAct3LateUsage],
        WittgensteinGameStage.Act3LateDictResult =>
            [WittgensteinGameAction.LeaveAct3LateD],
        // Act 3 Russell
        WittgensteinGameStage.Act3RussellInvitation =>
            [WittgensteinGameAction.Act3RussellPicture, WittgensteinGameAction.Act3RussellBoundary,
                WittgensteinGameAction.Act3RussellKeep],
        WittgensteinGameStage.Act3RussellPictureResult =>
            [WittgensteinGameAction.ConfirmAct3RussellPicture, WittgensteinGameAction.LeaveAct3RussellB],
        WittgensteinGameStage.Act3RussellBoundaryResult =>
            [WittgensteinGameAction.ConfirmAct3RussellBoundary],
        WittgensteinGameStage.Act3RussellKeepResult =>
            [WittgensteinGameAction.LeaveAct3RussellD],
        _ => [],
    };

    public static bool TryPrepare(WittgensteinGameState state, WittgensteinGameAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != WittgensteinGameAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(WittgensteinGameState state, WittgensteinGameAction action)
    {
        switch (action)
        {
            case WittgensteinGameAction.LanguageGame:
                state.Standard = WittgensteinGameStandard.Game;
                state.EdgeCommitted = true;
                state.Stage = WittgensteinGameStage.ResultGame;
                break;
            case WittgensteinGameAction.PictureTheory:
                state.Standard = WittgensteinGameStandard.Picture;
                state.EdgeCommitted = true;
                state.Stage = WittgensteinGameStage.ResultPicture;
                break;
            case WittgensteinGameAction.KeepRussell:
                state.Standard = WittgensteinGameStandard.Russellian;
                if (state.FixedMode) state.FixedDeclined = true;
                else state.QuestionDeclined = true;
                state.Stage = WittgensteinGameStage.ResultKept;
                break;
            case WittgensteinGameAction.Leave:
                state.Closed = true;
                break;
            // Act 2 Early
            case WittgensteinGameAction.Act2EarlyPicture:
                state.Stage = WittgensteinGameStage.Act2EarlyPictureResult;
                break;
            case WittgensteinGameAction.Act2EarlyBoundary:
                state.Stage = WittgensteinGameStage.Act2EarlyBoundaryResult;
                break;
            case WittgensteinGameAction.Act2EarlyKeep:
                state.Stage = WittgensteinGameStage.Act2EarlyKeepResult;
                break;
            case WittgensteinGameAction.ConfirmAct2EarlyPicture:
                state.Standard = WittgensteinGameStandard.Picture;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case WittgensteinGameAction.ConfirmAct2EarlyBoundary:
                state.Standard = WittgensteinGameStandard.Picture;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case WittgensteinGameAction.LeaveAct2EarlyB:
            case WittgensteinGameAction.LeaveAct2EarlyC:
            case WittgensteinGameAction.LeaveAct2EarlyD:
                state.Standard = WittgensteinGameStandard.Russellian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            // Act 3 Late
            case WittgensteinGameAction.Act3LateGame:
                state.Stage = WittgensteinGameStage.Act3LateGameResult;
                break;
            case WittgensteinGameAction.Act3LateUsage:
                state.Stage = WittgensteinGameStage.Act3LateUsageResult;
                break;
            case WittgensteinGameAction.Act3LateDict:
                state.Stage = WittgensteinGameStage.Act3LateDictResult;
                break;
            case WittgensteinGameAction.ConfirmAct3LateGame:
            case WittgensteinGameAction.ConfirmAct3LateUsage:
                state.Standard = WittgensteinGameStandard.Game;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case WittgensteinGameAction.LeaveAct3LateB:
            case WittgensteinGameAction.LeaveAct3LateD:
                state.Standard = WittgensteinGameStandard.Russellian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
            // Act 3 Russell
            case WittgensteinGameAction.Act3RussellPicture:
                state.Stage = WittgensteinGameStage.Act3RussellPictureResult;
                break;
            case WittgensteinGameAction.Act3RussellBoundary:
                state.Stage = WittgensteinGameStage.Act3RussellBoundaryResult;
                break;
            case WittgensteinGameAction.Act3RussellKeep:
                state.Stage = WittgensteinGameStage.Act3RussellKeepResult;
                break;
            case WittgensteinGameAction.ConfirmAct3RussellPicture:
            case WittgensteinGameAction.ConfirmAct3RussellBoundary:
                state.Standard = WittgensteinGameStandard.Picture;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case WittgensteinGameAction.LeaveAct3RussellB:
            case WittgensteinGameAction.LeaveAct3RussellD:
                state.Standard = WittgensteinGameStandard.Russellian;
                state.FixedDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = WittgensteinGameAction.None;
    }

    public static bool TryCommitPending(WittgensteinGameState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == WittgensteinGameAction.None) return false;
        WittgensteinGameAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            if (!journey.SeenThinkerIds.Contains("LUDWIG_WITTGENSTEIN"))
                journey.SeenThinkerIds.Add("LUDWIG_WITTGENSTEIN");
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is WittgensteinGameAction.LanguageGame or WittgensteinGameAction.PictureTheory;
        bool declines = action == WittgensteinGameAction.KeepRussell;
        if (adopts && state.EdgeId.Length > 0 && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && state.FixedMode && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        if (declines && !state.FixedMode && !journey.ResolvedQuestionActs.Contains(3)
            && !graph.TryDecline(journey, "Question", 3)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(WittgensteinGameState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (state.FixedMode)
        {
            string source = state.FixedSourceNodeId.Length > 0
                ? state.FixedSourceNodeId
                : state.ActIndex == 2
                    ? WittgensteinGameState.EarlySourceNodeId
                    : WittgensteinGameState.AdoptedNodeId;
            bool hasEdge = state.EdgeId.Length > 0;
            bool adopted = hasEdge && journey.CompletedEdgeIds.Contains(state.EdgeId);
            bool declined = journey.DeclinedFixedActs.Contains(state.ActIndex);
            if (!state.EdgeCommitted && !state.FixedDeclined)
                return journey.LastFixedAct == state.ActIndex && !declined
                    && (!hasEdge || !adopted) && journey.CurrentNodeId == source;
            if (state.EdgeCommitted)
                return (!hasEdge || adopted) && !state.FixedDeclined
                    && journey.LastFixedAct == Math.Min(3, state.ActIndex + 1)
                    && journey.CurrentNodeId == WittgensteinGameState.AdoptedNodeId;
            return (!hasEdge || !adopted) && declined && journey.LastFixedAct == state.ActIndex
                && journey.CurrentNodeId == source;
        }
        if (!journey.CompletedEdgeIds.Contains(WittgensteinGameState.RequiredEdgeId)) return false;
        bool legacyAdopted = journey.CompletedEdgeIds.Contains(WittgensteinGameState.CompletionEdgeId);
        if (!state.EdgeCommitted && !state.QuestionDeclined)
            return journey.LastFixedAct == 3 && !legacyAdopted && !journey.ResolvedQuestionActs.Contains(3)
                && journey.CurrentNodeId == WittgensteinGameState.SourceNodeId;
        if (state.EdgeCommitted)
            return !state.QuestionDeclined && legacyAdopted && journey.LastFixedAct == 3
                && journey.ResolvedQuestionActs.Contains(3)
                && journey.CurrentNodeId == WittgensteinGameState.AdoptedNodeId;
        return !legacyAdopted && journey.LastFixedAct == 3
            && journey.ResolvedQuestionActs.Contains(3)
            && journey.CurrentNodeId == WittgensteinGameState.SourceNodeId;
    }

    public static string DescriptionKey(WittgensteinGameState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(WittgensteinGameStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(WittgensteinGameAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
