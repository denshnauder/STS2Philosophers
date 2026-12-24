using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum BerkeleyMarkStage
{
    Invitation, Observed, ResultReject, ResultWitness, ResultScope,
    // ENC-232 redesigned pages (Version == 3).
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}

internal enum BerkeleyMarkAction
{
    None, CheckTouch, CheckSound, CheckReceipt, RejectMaterialSubstance, RequestSecondObserver, KeepPerceptionScope, Leave,
    // ENC-232 redesigned actions (Version == 3).
    ChooseHireWatchman,
    ChooseRewritePerceptionLog,
    ChooseFillBlindly,
    ConfirmHireWatchman,
    ConfirmRecordPerceptionScope,
    ConfirmFarewellRedesigned,
}

internal enum BerkeleyChannel { None, Touch, Sound, Receipt }
internal enum BerkeleyConclusion { None, RejectMaterialSubstance, SecondObserver, PerceptionScope }

internal sealed class BerkeleyPerceivedMarkState : IJsonOnDeserialized, IEventGoldCostState
{
    public const int CurrentVersion = 2;
    public const int RedesignedVersion = 3;
    public const string HiddenObjectId = "SEALED_SECOND_CRATE";
    public const decimal SecondObserverGoldCost = 75m;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public int ActIndex { get; set; } = 2;
    public BerkeleyMarkStage Stage { get; set; }
    public BerkeleyMarkAction PendingAction { get; set; }
    public List<BerkeleyMarkAction> ConfirmedActions { get; set; } = [];
    public BerkeleyChannel Channel { get; set; }
    public string? HiddenObject { get; set; }
    public BerkeleyConclusion Conclusion { get; set; }
    public bool Closed { get; set; }
    public bool CostAttempted { get; set; }
    public bool CostPaid { get; set; }
    public decimal CostGoldBefore { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;
    public decimal CostGoldAfter { get; set; } = EventGoldCostProtocol.NoGoldSnapshot;
    public bool UpgradeApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsSecondObserverSeal => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(BerkeleyMarkAction.ConfirmHireWatchman);

    [JsonIgnore]
    public bool GrantsDeckUpgrade => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(BerkeleyMarkAction.ConfirmRecordPerceptionScope);

    public decimal Cost => Conclusion == BerkeleyConclusion.SecondObserver
        ? SecondObserverGoldCost : 0m;

    public static BerkeleyPerceivedMarkState Create(string instanceId) => new() { InstanceId = instanceId };

    public static BerkeleyPerceivedMarkState CreateAt(string instanceId, int actIndex) =>
        new() { InstanceId = instanceId, ActIndex = actIndex };

    public static BerkeleyPerceivedMarkState CreateRedesignedAt(string instanceId, int actIndex) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        ActIndex = actIndex,
        Stage = BerkeleyMarkStage.RedesignedA,
        PendingAction = BerkeleyMarkAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        if (Version < CurrentVersion)
        {
            if (Conclusion == BerkeleyConclusion.SecondObserver)
            {
                CostAttempted = true;
                CostPaid = true;
            }
            CostGoldBefore = EventGoldCostProtocol.NoGoldSnapshot;
            CostGoldAfter = EventGoldCostProtocol.NoGoldSnapshot;
            Version = CurrentVersion;
        }
        InstanceId ??= string.Empty;
        if (ActIndex is < 1 or > 3) ActIndex = 2;
        ConfirmedActions ??= [];
        HiddenObject ??= null;
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId) || ActIndex is < 1 or > 3
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != BerkeleyMarkAction.None
                || PendingAction != BerkeleyMarkAction.None
                    && !BerkeleyPerceivedMarkFlow.Options(Stage).Contains(PendingAction))
            {
                return false;
            }
            var redesignedReplay = CreateRedesignedAt(InstanceId, ActIndex);
            foreach (BerkeleyMarkAction action in ConfirmedActions)
            {
                if (redesignedReplay.Closed || !BerkeleyPerceivedMarkFlow.Options(redesignedReplay.Stage).Contains(action))
                    return false;
                BerkeleyPerceivedMarkFlow.Apply(redesignedReplay, action);
            }
            return Stage == redesignedReplay.Stage
                && Conclusion == redesignedReplay.Conclusion
                && Closed == redesignedReplay.Closed;
        }

        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || !Enum.IsDefined(Channel) || !Enum.IsDefined(Conclusion)
            || ConfirmedActions is null || ConfirmedActions.Count > 4
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != BerkeleyMarkAction.None
            || PendingAction != BerkeleyMarkAction.None
                && !BerkeleyPerceivedMarkFlow.Options(Stage).Contains(PendingAction)
            || HiddenObject is not null && HiddenObject != HiddenObjectId) return false;

        var replay = CreateAt(InstanceId, ActIndex);
        foreach (BerkeleyMarkAction action in ConfirmedActions)
        {
            if (replay.Closed || !BerkeleyPerceivedMarkFlow.Options(replay.Stage).Contains(action)) return false;
            BerkeleyPerceivedMarkFlow.Apply(replay, action);
        }
        return Stage == replay.Stage && Channel == replay.Channel && HiddenObject == replay.HiddenObject
            && Conclusion == replay.Conclusion && Closed == replay.Closed;
    }
}

internal static class BerkeleyPerceivedMarkFlow
{
    public static IReadOnlyList<BerkeleyMarkAction> Options(BerkeleyMarkStage stage) => stage switch
    {
        // Legacy Version 2
        BerkeleyMarkStage.Invitation =>
            [BerkeleyMarkAction.CheckTouch, BerkeleyMarkAction.CheckSound, BerkeleyMarkAction.CheckReceipt],
        BerkeleyMarkStage.Observed =>
            [BerkeleyMarkAction.RejectMaterialSubstance, BerkeleyMarkAction.RequestSecondObserver,
                BerkeleyMarkAction.KeepPerceptionScope],
        BerkeleyMarkStage.ResultReject or BerkeleyMarkStage.ResultWitness or BerkeleyMarkStage.ResultScope =>
            [BerkeleyMarkAction.Leave],
        // Redesigned Version 3 (ENC-232)
        BerkeleyMarkStage.RedesignedA =>
            [BerkeleyMarkAction.ChooseHireWatchman, BerkeleyMarkAction.ChooseRewritePerceptionLog, BerkeleyMarkAction.ChooseFillBlindly],
        BerkeleyMarkStage.RedesignedB =>
            [BerkeleyMarkAction.ConfirmHireWatchman],
        BerkeleyMarkStage.RedesignedC =>
            [BerkeleyMarkAction.ConfirmRecordPerceptionScope],
        BerkeleyMarkStage.RedesignedD =>
            [BerkeleyMarkAction.ConfirmFarewellRedesigned],
        _ => [],
    };

    public static bool TryPrepare(BerkeleyPerceivedMarkState state, BerkeleyMarkAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != BerkeleyMarkAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static bool TryCommitPending(BerkeleyPerceivedMarkState state)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction == BerkeleyMarkAction.None
            || !Options(state.Stage).Contains(state.PendingAction)) return false;
        Apply(state, state.PendingAction);
        return true;
    }

    public static void Apply(BerkeleyPerceivedMarkState state, BerkeleyMarkAction action)
    {
        switch (action)
        {
            // Legacy Version 2
            case BerkeleyMarkAction.CheckTouch:
                state.Channel = BerkeleyChannel.Touch;
                state.HiddenObject = BerkeleyPerceivedMarkState.HiddenObjectId;
                state.Stage = BerkeleyMarkStage.Observed;
                break;
            case BerkeleyMarkAction.CheckSound:
                state.Channel = BerkeleyChannel.Sound;
                state.HiddenObject = BerkeleyPerceivedMarkState.HiddenObjectId;
                state.Stage = BerkeleyMarkStage.Observed;
                break;
            case BerkeleyMarkAction.CheckReceipt:
                state.Channel = BerkeleyChannel.Receipt;
                state.HiddenObject = BerkeleyPerceivedMarkState.HiddenObjectId;
                state.Stage = BerkeleyMarkStage.Observed;
                break;
            case BerkeleyMarkAction.RejectMaterialSubstance:
                state.Conclusion = BerkeleyConclusion.RejectMaterialSubstance;
                state.Stage = BerkeleyMarkStage.ResultReject;
                break;
            case BerkeleyMarkAction.RequestSecondObserver:
                state.Conclusion = BerkeleyConclusion.SecondObserver;
                state.Stage = BerkeleyMarkStage.ResultWitness;
                break;
            case BerkeleyMarkAction.KeepPerceptionScope:
                state.Conclusion = BerkeleyConclusion.PerceptionScope;
                state.Stage = BerkeleyMarkStage.ResultScope;
                break;
            case BerkeleyMarkAction.Leave:
                state.Closed = true;
                break;

            // Redesigned Version 3 (ENC-232)
            case BerkeleyMarkAction.ChooseHireWatchman:
                state.Stage = BerkeleyMarkStage.RedesignedB;
                break;
            case BerkeleyMarkAction.ChooseRewritePerceptionLog:
                state.Stage = BerkeleyMarkStage.RedesignedC;
                break;
            case BerkeleyMarkAction.ChooseFillBlindly:
                state.Stage = BerkeleyMarkStage.RedesignedD;
                break;
            case BerkeleyMarkAction.ConfirmHireWatchman:
                state.Conclusion = BerkeleyConclusion.SecondObserver;
                state.Closed = true;
                break;
            case BerkeleyMarkAction.ConfirmRecordPerceptionScope:
                state.Conclusion = BerkeleyConclusion.PerceptionScope;
                state.Closed = true;
                break;
            case BerkeleyMarkAction.ConfirmFarewellRedesigned:
                state.Conclusion = BerkeleyConclusion.RejectMaterialSubstance;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = BerkeleyMarkAction.None;
    }

    public static string DescriptionKey(BerkeleyPerceivedMarkState state) => state.Stage switch
    {
        BerkeleyMarkStage.RedesignedA => "REDESIGNED_A",
        BerkeleyMarkStage.RedesignedB => "REDESIGNED_B",
        BerkeleyMarkStage.RedesignedC => "REDESIGNED_C",
        BerkeleyMarkStage.RedesignedD => "REDESIGNED_D",
        BerkeleyMarkStage.Invitation => "INVITATION",
        BerkeleyMarkStage.Observed => "OBSERVED",
        BerkeleyMarkStage.ResultReject => "RESULT_REJECT",
        BerkeleyMarkStage.ResultWitness => "RESULT_WITNESS",
        BerkeleyMarkStage.ResultScope => "RESULT_SCOPE",
        _ => "INVITATION",
    };
}
