using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum SaussureSignStage
{
    Invitation, ResultLangue, ResultSign, ResultKept,
    // Redesigned ENC-233 Act 1 ?
    Act1Invitation,
    Act1PositionResult,
    Act1WaitResult,
    // Redesigned ENC-233 Act 2 fixed
    Act2Invitation,
    Act2ContrastResult,
    Act2LangueResult,
    Act2KeepResult,
}

internal enum SaussureSignAction
{
    None, LanguageParole, SignArbitrary, KeepAristotle, Leave,
    // Act 1 ?
    Act1Position,
    Act1WaitRed,
    ConfirmAct1Contrast,
    DeclineAct1Saussure,
    ConfirmAct1Wait,
    // Act 2 fixed
    Act2Contrast,
    Act2Langue,
    Act2Keep,
    ConfirmAct2Contrast,
    LeaveAct2B,
    ConfirmAct2Langue,
    LeaveAct2C,
    LeaveAct2D,
}

internal enum SaussureSignStandard { None, Langue, Sign, Aristotelian }

internal sealed class SaussureSignState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const string SourceNodeId = "ARISTOTLE__LANGUAGE_AND_MEANING__CORE";
    public const string AdoptedNodeId = "FERDINAND_DE_SAUSSURE__LANGUAGE_AND_MEANING__CORE";
    public const string RequiredEdgeId = "";
    public const string CompletionEdgeId = "WESTERN_EDGE_080";

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public bool IsRedesigned { get; set; }
    public SaussureSignStage Stage { get; set; }
    public SaussureSignAction PendingAction { get; set; }
    public List<SaussureSignAction> ConfirmedActions { get; set; } = [];
    public SaussureSignStandard Standard { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool QuestionDeclined { get; set; }
    public bool Closed { get; set; }

    public int ActIndex { get; set; } = 1;
    public string EdgeId { get; set; } = CompletionEdgeId;
    public string SourceNode { get; set; } = SaussureSignState.SourceNodeId;
    public string TargetNode { get; set; } = SaussureSignState.AdoptedNodeId;

    [JsonIgnore]
    public bool Adopted => IsRedesigned && ConfirmedActions is not null
        && (ConfirmedActions.Contains(SaussureSignAction.ConfirmAct1Contrast)
            || ConfirmedActions.Contains(SaussureSignAction.ConfirmAct2Contrast)
            || ConfirmedActions.Contains(SaussureSignAction.ConfirmAct2Langue));

    [JsonIgnore]
    public bool GrantsContrastType => IsRedesigned && ConfirmedActions is not null
        && (ConfirmedActions.Contains(SaussureSignAction.ConfirmAct1Contrast)
            || ConfirmedActions.Contains(SaussureSignAction.ConfirmAct2Contrast));

    public static SaussureSignState Create(string instanceId) => CreateAt(instanceId, 2, CompletionEdgeId);

    public static SaussureSignState CreateAt(string instanceId, int actIndex, string edgeId) =>
        new() { InstanceId = instanceId, ActIndex = actIndex, EdgeId = edgeId };

    public static SaussureSignState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        InstanceId = instanceId,
        IsRedesigned = true,
        ActIndex = actIndex,
        EdgeId = CompletionEdgeId,
        Stage = actIndex == 1 ? SaussureSignStage.Act1Invitation : SaussureSignStage.Act2Invitation,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        EdgeId ??= CompletionEdgeId;
        SourceNode = string.IsNullOrWhiteSpace(SourceNode) ? SaussureSignState.SourceNodeId : SourceNode;
        TargetNode = string.IsNullOrWhiteSpace(TargetNode) ? SaussureSignState.AdoptedNodeId : TargetNode;
        if (ActIndex is < 1 or > 3) ActIndex = 1;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(Standard)
            || ConfirmedActions is null || ConfirmedActions.Count > 3
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != SaussureSignAction.None
            || PendingAction != SaussureSignAction.None
                && !SaussureSignFlow.Options(Stage).Contains(PendingAction)) return false;
        var replay = IsRedesigned
            ? CreateRedesignedAt(InstanceId, ActIndex)
            : CreateAt(InstanceId, ActIndex, EdgeId);
        foreach (SaussureSignAction action in ConfirmedActions)
        {
            if (replay.Closed || !SaussureSignFlow.Options(replay.Stage).Contains(action)) return false;
            SaussureSignFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Standard == replay.Standard && EdgeCommitted == replay.EdgeCommitted
            && QuestionDeclined == replay.QuestionDeclined && Closed == replay.Closed;
    }
}

internal static class SaussureSignFlow
{
    public static IReadOnlyList<SaussureSignAction> Options(SaussureSignStage stage) => stage switch
    {
        // Legacy
        SaussureSignStage.Invitation =>
            [SaussureSignAction.LanguageParole, SaussureSignAction.SignArbitrary,
                SaussureSignAction.KeepAristotle],
        SaussureSignStage.ResultLangue or SaussureSignStage.ResultSign
            or SaussureSignStage.ResultKept => [SaussureSignAction.Leave],
        // Act 1 ?
        SaussureSignStage.Act1Invitation =>
            [SaussureSignAction.Act1Position, SaussureSignAction.Act1WaitRed],
        SaussureSignStage.Act1PositionResult =>
            [SaussureSignAction.ConfirmAct1Contrast, SaussureSignAction.DeclineAct1Saussure],
        SaussureSignStage.Act1WaitResult =>
            [SaussureSignAction.ConfirmAct1Wait],
        // Act 2 fixed
        SaussureSignStage.Act2Invitation =>
            [SaussureSignAction.Act2Contrast, SaussureSignAction.Act2Langue, SaussureSignAction.Act2Keep],
        SaussureSignStage.Act2ContrastResult =>
            [SaussureSignAction.ConfirmAct2Contrast, SaussureSignAction.LeaveAct2B],
        SaussureSignStage.Act2LangueResult =>
            [SaussureSignAction.ConfirmAct2Langue, SaussureSignAction.LeaveAct2C],
        SaussureSignStage.Act2KeepResult =>
            [SaussureSignAction.LeaveAct2D],
        _ => [],
    };

    public static bool TryPrepare(SaussureSignState state, SaussureSignAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != SaussureSignAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(SaussureSignState state, SaussureSignAction action)
    {
        switch (action)
        {
            case SaussureSignAction.LanguageParole:
                state.Standard = SaussureSignStandard.Langue;
                state.EdgeCommitted = true;
                state.Stage = SaussureSignStage.ResultLangue;
                break;
            case SaussureSignAction.SignArbitrary:
                state.Standard = SaussureSignStandard.Sign;
                state.EdgeCommitted = true;
                state.Stage = SaussureSignStage.ResultSign;
                break;
            case SaussureSignAction.KeepAristotle:
                state.Standard = SaussureSignStandard.Aristotelian;
                state.QuestionDeclined = true;
                state.Stage = SaussureSignStage.ResultKept;
                break;
            case SaussureSignAction.Leave:
                state.Closed = true;
                break;
            // Act 1 ?
            case SaussureSignAction.Act1Position:
                state.Stage = SaussureSignStage.Act1PositionResult;
                break;
            case SaussureSignAction.Act1WaitRed:
                state.Stage = SaussureSignStage.Act1WaitResult;
                break;
            case SaussureSignAction.ConfirmAct1Contrast:
                state.Standard = SaussureSignStandard.Sign;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case SaussureSignAction.DeclineAct1Saussure:
            case SaussureSignAction.ConfirmAct1Wait:
                state.Standard = SaussureSignStandard.Aristotelian;
                state.QuestionDeclined = true;
                state.Closed = true;
                break;
            // Act 2 fixed
            case SaussureSignAction.Act2Contrast:
                state.Stage = SaussureSignStage.Act2ContrastResult;
                break;
            case SaussureSignAction.Act2Langue:
                state.Stage = SaussureSignStage.Act2LangueResult;
                break;
            case SaussureSignAction.Act2Keep:
                state.Stage = SaussureSignStage.Act2KeepResult;
                break;
            case SaussureSignAction.ConfirmAct2Contrast:
                state.Standard = SaussureSignStandard.Sign;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case SaussureSignAction.ConfirmAct2Langue:
                state.Standard = SaussureSignStandard.Langue;
                state.EdgeCommitted = true;
                state.Closed = true;
                break;
            case SaussureSignAction.LeaveAct2B:
            case SaussureSignAction.LeaveAct2C:
            case SaussureSignAction.LeaveAct2D:
                state.Standard = SaussureSignStandard.Aristotelian;
                state.QuestionDeclined = true;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = SaussureSignAction.None;
    }

    public static bool TryCommitPending(SaussureSignState state, WesternJourneyState journey,
        WesternRouteGraph graph)
    {
        if (!IsRouteConsistent(state, journey) || state.PendingAction == SaussureSignAction.None) return false;
        SaussureSignAction action = state.PendingAction;
        if (state.IsRedesigned)
        {
            Apply(state, action);
            if (!journey.SeenThinkerIds.Contains("FERDINAND_DE_SAUSSURE"))
                journey.SeenThinkerIds.Add("FERDINAND_DE_SAUSSURE");
            return IsRouteConsistent(state, journey);
        }
        bool adopts = action is SaussureSignAction.LanguageParole or SaussureSignAction.SignArbitrary;
        bool declines = action == SaussureSignAction.KeepAristotle;
        if (adopts && !journey.CompletedEdgeIds.Contains(state.EdgeId)
            && !graph.TryApply(journey, state.EdgeId)) return false;
        if (declines && !journey.DeclinedFixedActs.Contains(state.ActIndex)
            && !graph.TryDecline(journey, "Fixed", state.ActIndex)) return false;
        Apply(state, action);
        return IsRouteConsistent(state, journey);
    }

    public static bool IsRouteConsistent(SaussureSignState state, WesternJourneyState journey)
    {
        if (!state.IsUsable() || journey.RetainedEnding) return false;
        if (state.IsRedesigned) return true;
        if (SaussureSignState.RequiredEdgeId.Length > 0
            && !journey.CompletedEdgeIds.Contains(SaussureSignState.RequiredEdgeId)) return false;
        int act = state.ActIndex;
        int declined = act;
        bool adopted = journey.CompletedEdgeIds.Contains(state.EdgeId);
        if (!state.EdgeCommitted && !state.QuestionDeclined)
            return journey.LastFixedAct == act && !adopted && !journey.DeclinedFixedActs.Contains(declined)
                && journey.CurrentNodeId == state.SourceNode;
        if (state.EdgeCommitted)
            return !state.QuestionDeclined && adopted && journey.LastFixedAct == act + 1
                && journey.CurrentNodeId == state.TargetNode;
        return !adopted && journey.LastFixedAct == act
            && journey.DeclinedFixedActs.Contains(declined)
            && journey.CurrentNodeId == state.SourceNode;
    }

    public static string DescriptionKey(SaussureSignState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(SaussureSignStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(SaussureSignAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
