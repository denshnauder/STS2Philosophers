using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum DiogenesSelfSufficiencyStage
{
    Invitation,
    ResultZeno,
    ResultSelfSufficient,
    ResultDeclined,
}

internal enum DiogenesSelfSufficiencyAction
{
    None,
    TurnToZeno,
    KeepSelfSufficiency,
    Decline,
    AcceptEmptyPack,
    AcceptSelfSufficientReward,
    Leave,
}

internal sealed class DiogenesSelfSufficiencyState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const decimal SelfSufficientHealAmount = 8m;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public DiogenesSelfSufficiencyStage Stage { get; set; }
    public DiogenesSelfSufficiencyAction PendingAction { get; set; }
    public List<DiogenesSelfSufficiencyAction> ConfirmedActions { get; set; } = [];
    public bool SwitchedToZeno { get; set; }
    public bool GrantsEmptyPack { get; set; }
    public bool NeedsSelfSufficientReward { get; set; }
    public bool SelfSufficientRewardApplied { get; set; }
    public bool Closed { get; set; }

    public static DiogenesSelfSufficiencyState Create(string instanceId) => new()
    {
        InstanceId = instanceId,
        Stage = DiogenesSelfSufficiencyStage.Invitation,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || ConfirmedActions is null || ConfirmedActions.Count > 2
            || ConfirmedActions.Any(a => !Enum.IsDefined(a))
            || Closed && PendingAction != DiogenesSelfSufficiencyAction.None
            || PendingAction != DiogenesSelfSufficiencyAction.None
                && !DiogenesSelfSufficiencyFlow.Options(Stage).Contains(PendingAction))
            return false;
        var r = Create(InstanceId);
        foreach (DiogenesSelfSufficiencyAction action in ConfirmedActions)
        {
            if (r.Closed || !DiogenesSelfSufficiencyFlow.Options(r.Stage).Contains(action)) return false;
            DiogenesSelfSufficiencyFlow.Apply(r, action);
        }
        return Stage == r.Stage && Closed == r.Closed
            && SwitchedToZeno == r.SwitchedToZeno
            && GrantsEmptyPack == r.GrantsEmptyPack
            && NeedsSelfSufficientReward == r.NeedsSelfSufficientReward;
    }
}

internal static class DiogenesSelfSufficiencyFlow
{
    public static IReadOnlyList<DiogenesSelfSufficiencyAction> Options(DiogenesSelfSufficiencyStage stage) => stage switch
    {
        DiogenesSelfSufficiencyStage.Invitation =>
            [DiogenesSelfSufficiencyAction.TurnToZeno, DiogenesSelfSufficiencyAction.KeepSelfSufficiency,
                DiogenesSelfSufficiencyAction.Decline],
        DiogenesSelfSufficiencyStage.ResultZeno =>
            [DiogenesSelfSufficiencyAction.AcceptEmptyPack, DiogenesSelfSufficiencyAction.Leave],
        DiogenesSelfSufficiencyStage.ResultSelfSufficient =>
            [DiogenesSelfSufficiencyAction.AcceptSelfSufficientReward],
        DiogenesSelfSufficiencyStage.ResultDeclined =>
            [DiogenesSelfSufficiencyAction.Leave],
        _ => [],
    };

    public static bool TryPrepare(DiogenesSelfSufficiencyState state, DiogenesSelfSufficiencyAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != DiogenesSelfSufficiencyAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPending(DiogenesSelfSufficiencyState state)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction == DiogenesSelfSufficiencyAction.None
            || !Options(state.Stage).Contains(state.PendingAction)) return false;
        Apply(state, state.PendingAction);
        return true;
    }

    public static void Apply(DiogenesSelfSufficiencyState state, DiogenesSelfSufficiencyAction action)
    {
        switch (action)
        {
            case DiogenesSelfSufficiencyAction.TurnToZeno:
                state.Stage = DiogenesSelfSufficiencyStage.ResultZeno;
                break;
            case DiogenesSelfSufficiencyAction.KeepSelfSufficiency:
                state.Stage = DiogenesSelfSufficiencyStage.ResultSelfSufficient;
                break;
            case DiogenesSelfSufficiencyAction.Decline:
                state.Stage = DiogenesSelfSufficiencyStage.ResultDeclined;
                break;
            case DiogenesSelfSufficiencyAction.AcceptEmptyPack:
                state.SwitchedToZeno = true;
                state.GrantsEmptyPack = true;
                state.Closed = true;
                break;
            case DiogenesSelfSufficiencyAction.AcceptSelfSufficientReward:
                state.NeedsSelfSufficientReward = true;
                state.Closed = true;
                break;
            case DiogenesSelfSufficiencyAction.Leave:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = DiogenesSelfSufficiencyAction.None;
    }

    public static string StageKey(DiogenesSelfSufficiencyStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(DiogenesSelfSufficiencyAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
