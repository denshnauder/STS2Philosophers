using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum BenjaminHistoryStage
{
    Legacy = 0,
    RedesignedA = 1,
    RedesignedB = 2,
    RedesignedC = 3,
    RedesignedD = 4,
}

internal enum BenjaminHistoryAction
{
    None = 0,
    LegacyLeave = 1,
    ChooseSpliceFragments = 2,
    ChooseArchiveFragments = 3,
    ChooseBurnFragments = 4,
    ConfirmSplicedNegative = 5,
    ConfirmLeaveFromB = 6,
    ConfirmArchivePotion = 7,
    ConfirmFarewellFromD = 8,
}

/// <summary>
/// Benjamin's independent second-act question after Foucault's fixed room.
/// Preserves Foucault's chosen Act 3 successor (Arendt vs Butler) without ever changing it.
/// </summary>
internal sealed class BenjaminHistoryState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 2;
    public BenjaminHistoryStage Stage { get; set; }
    public BenjaminHistoryAction PendingAction { get; set; }
    public List<BenjaminHistoryAction> ConfirmedActions { get; set; } = [];
    public bool Closed { get; set; }
    public bool PotionRewardApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsSplicedNegative => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(BenjaminHistoryAction.ConfirmSplicedNegative);

    [JsonIgnore]
    public bool GrantsRandomPotion => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(BenjaminHistoryAction.ConfirmArchivePotion);

    public static BenjaminHistoryState CreateAt(string instanceId, int actIndex) =>
        new() { InstanceId = instanceId, ActIndex = actIndex };

    public static BenjaminHistoryState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = 2,
        Stage = BenjaminHistoryStage.RedesignedA,
        PendingAction = BenjaminHistoryAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
        if (ActIndex is < 1 or > 3) ActIndex = 2;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex != 2
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != BenjaminHistoryAction.None
                || PendingAction != BenjaminHistoryAction.None
                    && !BenjaminHistoryFlow.Options(Stage).Contains(PendingAction))
                return false;
            var replay = CreateRedesignedAct2(InstanceId);
            foreach (BenjaminHistoryAction action in ConfirmedActions)
            {
                if (replay.Closed || !BenjaminHistoryFlow.Options(replay.Stage).Contains(action)) return false;
                BenjaminHistoryFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && Closed == replay.Closed;
        }
        return Version == CurrentVersion && !string.IsNullOrWhiteSpace(InstanceId)
            && ActIndex is >= 1 and <= 3;
    }
}

internal static class BenjaminHistoryFlow
{
    public static IReadOnlyList<BenjaminHistoryAction> Options(BenjaminHistoryStage stage) => stage switch
    {
        BenjaminHistoryStage.Legacy => [BenjaminHistoryAction.LegacyLeave],
        BenjaminHistoryStage.RedesignedA =>
            [BenjaminHistoryAction.ChooseSpliceFragments, BenjaminHistoryAction.ChooseArchiveFragments, BenjaminHistoryAction.ChooseBurnFragments],
        BenjaminHistoryStage.RedesignedB =>
            [BenjaminHistoryAction.ConfirmSplicedNegative, BenjaminHistoryAction.ConfirmLeaveFromB],
        BenjaminHistoryStage.RedesignedC =>
            [BenjaminHistoryAction.ConfirmArchivePotion],
        BenjaminHistoryStage.RedesignedD =>
            [BenjaminHistoryAction.ConfirmFarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(BenjaminHistoryState state, BenjaminHistoryAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != BenjaminHistoryAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(BenjaminHistoryState state, BenjaminHistoryAction action)
    {
        switch (action)
        {
            case BenjaminHistoryAction.LegacyLeave:
                state.Closed = true;
                break;
            case BenjaminHistoryAction.ChooseSpliceFragments:
                state.Stage = BenjaminHistoryStage.RedesignedB;
                break;
            case BenjaminHistoryAction.ChooseArchiveFragments:
                state.Stage = BenjaminHistoryStage.RedesignedC;
                break;
            case BenjaminHistoryAction.ChooseBurnFragments:
                state.Stage = BenjaminHistoryStage.RedesignedD;
                break;
            case BenjaminHistoryAction.ConfirmSplicedNegative:
            case BenjaminHistoryAction.ConfirmLeaveFromB:
            case BenjaminHistoryAction.ConfirmArchivePotion:
            case BenjaminHistoryAction.ConfirmFarewellFromD:
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = BenjaminHistoryAction.None;
    }

    public static string DescriptionKey(BenjaminHistoryState state) => state.Stage switch
    {
        BenjaminHistoryStage.Legacy => "BENJAMIN",
        BenjaminHistoryStage.RedesignedA => "BENJAMIN_REDESIGNED_A",
        BenjaminHistoryStage.RedesignedB => "BENJAMIN_REDESIGNED_B",
        BenjaminHistoryStage.RedesignedC => "BENJAMIN_REDESIGNED_C",
        BenjaminHistoryStage.RedesignedD => "BENJAMIN_REDESIGNED_D",
        _ => "BENJAMIN",
    };

    public static string ActionKey(BenjaminHistoryAction action) => action == BenjaminHistoryAction.LegacyLeave
        ? "LEAVE"
        : UpperSnake(action.ToString());

    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
