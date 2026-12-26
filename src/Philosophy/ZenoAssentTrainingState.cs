using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum ZenoAssentTrainingStage
{
    Invitation,
    ResultAssentBoundary,
    ResultControlScope,
    ResultDeclined,
}

internal enum ZenoAssentTrainingAction
{
    None,
    EstablishAssentBoundary,
    ReviseControlScope,
    Decline,
    AcceptBoltSubKey,
    ConfirmControlScope,
    Leave,
}

internal sealed class ZenoAssentTrainingState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public ZenoAssentTrainingStage Stage { get; set; }
    public ZenoAssentTrainingAction PendingAction { get; set; }
    public List<ZenoAssentTrainingAction> ConfirmedActions { get; set; } = [];
    public bool CompletedAssent { get; set; }
    public bool GrantsBoltSubKey { get; set; }
    public bool Closed { get; set; }

    public static ZenoAssentTrainingState Create(string instanceId) => new()
    {
        InstanceId = instanceId,
        Stage = ZenoAssentTrainingStage.Invitation,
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
            || Closed && PendingAction != ZenoAssentTrainingAction.None
            || PendingAction != ZenoAssentTrainingAction.None
                && !ZenoAssentTrainingFlow.Options(Stage).Contains(PendingAction))
            return false;
        var r = Create(InstanceId);
        foreach (ZenoAssentTrainingAction action in ConfirmedActions)
        {
            if (r.Closed || !ZenoAssentTrainingFlow.Options(r.Stage).Contains(action)) return false;
            ZenoAssentTrainingFlow.Apply(r, action);
        }
        return Stage == r.Stage && Closed == r.Closed
            && CompletedAssent == r.CompletedAssent
            && GrantsBoltSubKey == r.GrantsBoltSubKey;
    }
}

internal static class ZenoAssentTrainingFlow
{
    public static IReadOnlyList<ZenoAssentTrainingAction> Options(ZenoAssentTrainingStage stage) => stage switch
    {
        ZenoAssentTrainingStage.Invitation =>
            [ZenoAssentTrainingAction.EstablishAssentBoundary, ZenoAssentTrainingAction.ReviseControlScope,
                ZenoAssentTrainingAction.Decline],
        ZenoAssentTrainingStage.ResultAssentBoundary =>
            [ZenoAssentTrainingAction.AcceptBoltSubKey, ZenoAssentTrainingAction.Leave],
        ZenoAssentTrainingStage.ResultControlScope =>
            [ZenoAssentTrainingAction.ConfirmControlScope],
        ZenoAssentTrainingStage.ResultDeclined =>
            [ZenoAssentTrainingAction.Leave],
        _ => [],
    };

    public static bool TryPrepare(ZenoAssentTrainingState state, ZenoAssentTrainingAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != ZenoAssentTrainingAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPending(ZenoAssentTrainingState state)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction == ZenoAssentTrainingAction.None
            || !Options(state.Stage).Contains(state.PendingAction)) return false;
        Apply(state, state.PendingAction);
        return true;
    }

    public static void Apply(ZenoAssentTrainingState state, ZenoAssentTrainingAction action)
    {
        switch (action)
        {
            case ZenoAssentTrainingAction.EstablishAssentBoundary:
                state.Stage = ZenoAssentTrainingStage.ResultAssentBoundary;
                break;
            case ZenoAssentTrainingAction.ReviseControlScope:
                state.Stage = ZenoAssentTrainingStage.ResultControlScope;
                break;
            case ZenoAssentTrainingAction.Decline:
                state.Stage = ZenoAssentTrainingStage.ResultDeclined;
                break;
            case ZenoAssentTrainingAction.AcceptBoltSubKey:
                state.CompletedAssent = true;
                state.GrantsBoltSubKey = true;
                state.Closed = true;
                break;
            case ZenoAssentTrainingAction.ConfirmControlScope:
                state.CompletedAssent = true;
                state.Closed = true;
                break;
            case ZenoAssentTrainingAction.Leave:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = ZenoAssentTrainingAction.None;
    }

    public static string StageKey(ZenoAssentTrainingStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(ZenoAssentTrainingAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
