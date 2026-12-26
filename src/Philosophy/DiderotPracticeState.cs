using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum DiderotPracticeStage
{
    Invitation, ResultSystem, ResultSample, ResultRefuse,
    // ENC-234 redesigned Act 2 ? (4 pages), Version == 2.
    RedesignedA,
    RedesignedB,
    RedesignedC,
    RedesignedD,
}
internal enum DiderotPracticeAction
{
    None, CollectIntoSystem, KeepSample, RefuseSummary, Leave,
    ChoosePublishEncyclopedia,
    ChooseKeepIndependentSample,
    ChooseCloseNotebook,
    ConfirmWorkshopLooseleaf,
    ConfirmFarewellFromB,
    ConfirmKeepIndependentSample,
    ConfirmFarewellFromD,
}
internal enum DiderotPracticeConclusion { None, System, Sample, Refused }

internal sealed class DiderotPracticeState : IJsonOnDeserialized
{
    public const int CurrentVersion = 1;
    public const int RedesignedVersion = 2;

    public int Version { get; set; } = CurrentVersion;
    public string InstanceId { get; set; } = string.Empty;
    public DiderotPracticeStage Stage { get; set; }
    public DiderotPracticeAction PendingAction { get; set; }
    public List<DiderotPracticeAction> ConfirmedActions { get; set; } = [];
    public DiderotPracticeConclusion Conclusion { get; set; }
    public bool Closed { get; set; }
    public bool UpgradeApplied { get; set; }

    [JsonIgnore]
    public bool IsRedesigned => Version == RedesignedVersion;

    [JsonIgnore]
    public bool GrantsWorkshopLooseleaf => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(DiderotPracticeAction.ConfirmWorkshopLooseleaf);

    [JsonIgnore]
    public bool GrantsDeckUpgrade => IsRedesigned && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(DiderotPracticeAction.ConfirmKeepIndependentSample);

    public static DiderotPracticeState Create(string instanceId) => new() { InstanceId = instanceId };

    public static DiderotPracticeState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedVersion,
        InstanceId = instanceId,
        Stage = DiderotPracticeStage.RedesignedA,
        PendingAction = DiderotPracticeAction.None,
        ConfirmedActions = [],
        Closed = false,
    };

    public void NormalizeAfterLoad()
    {
        InstanceId ??= string.Empty;
        ConfirmedActions ??= [];
    }

    void IJsonOnDeserialized.OnDeserialized() => NormalizeAfterLoad();

    public bool IsUsable()
    {
        if (IsRedesigned)
        {
            if (string.IsNullOrWhiteSpace(InstanceId)
                || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
                || ConfirmedActions is null || ConfirmedActions.Count > 2
                || ConfirmedActions.Any(action => !Enum.IsDefined(action))
                || Closed && PendingAction != DiderotPracticeAction.None
                || PendingAction != DiderotPracticeAction.None
                    && !DiderotPracticeFlow.Options(Stage).Contains(PendingAction))
                return false;
            var replay = CreateRedesignedAct2(InstanceId);
            foreach (DiderotPracticeAction action in ConfirmedActions)
            {
                if (replay.Closed || !DiderotPracticeFlow.Options(replay.Stage).Contains(action)) return false;
                DiderotPracticeFlow.Apply(replay, action);
            }
            return Stage == replay.Stage && Conclusion == replay.Conclusion && Closed == replay.Closed;
        }
        if (Version != CurrentVersion || string.IsNullOrWhiteSpace(InstanceId)
            || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)
            || !Enum.IsDefined(Conclusion) || ConfirmedActions is null || ConfirmedActions.Count > 2
            || ConfirmedActions.Any(action => !Enum.IsDefined(action))
            || Closed && PendingAction != DiderotPracticeAction.None
            || PendingAction != DiderotPracticeAction.None
                && !DiderotPracticeFlow.Options(Stage).Contains(PendingAction)) return false;
        var legacyReplay = Create(InstanceId);
        foreach (DiderotPracticeAction action in ConfirmedActions)
        {
            if (legacyReplay.Closed || !DiderotPracticeFlow.Options(legacyReplay.Stage).Contains(action)) return false;
            DiderotPracticeFlow.Apply(legacyReplay, action);
        }
        return Stage == legacyReplay.Stage && Conclusion == legacyReplay.Conclusion && Closed == legacyReplay.Closed;
    }
}

internal static class DiderotPracticeFlow
{
    public static IReadOnlyList<DiderotPracticeAction> Options(DiderotPracticeStage stage) => stage switch
    {
        DiderotPracticeStage.Invitation =>
            [DiderotPracticeAction.CollectIntoSystem, DiderotPracticeAction.KeepSample,
                DiderotPracticeAction.RefuseSummary],
        DiderotPracticeStage.ResultSystem or DiderotPracticeStage.ResultSample
            or DiderotPracticeStage.ResultRefuse => [DiderotPracticeAction.Leave],
        DiderotPracticeStage.RedesignedA =>
            [DiderotPracticeAction.ChoosePublishEncyclopedia, DiderotPracticeAction.ChooseKeepIndependentSample, DiderotPracticeAction.ChooseCloseNotebook],
        DiderotPracticeStage.RedesignedB =>
            [DiderotPracticeAction.ConfirmWorkshopLooseleaf, DiderotPracticeAction.ConfirmFarewellFromB],
        DiderotPracticeStage.RedesignedC =>
            [DiderotPracticeAction.ConfirmKeepIndependentSample],
        DiderotPracticeStage.RedesignedD =>
            [DiderotPracticeAction.ConfirmFarewellFromD],
        _ => [],
    };

    public static bool TryPrepare(DiderotPracticeState state, DiderotPracticeAction action)
    {
        if (!state.IsUsable() || state.Closed || state.PendingAction != DiderotPracticeAction.None
            || !Options(state.Stage).Contains(action)) return false;
        state.PendingAction = action;
        return true;
    }

    public static void Apply(DiderotPracticeState state, DiderotPracticeAction action)
    {
        switch (action)
        {
            case DiderotPracticeAction.CollectIntoSystem:
                state.Conclusion = DiderotPracticeConclusion.System;
                state.Stage = DiderotPracticeStage.ResultSystem;
                break;
            case DiderotPracticeAction.KeepSample:
                state.Conclusion = DiderotPracticeConclusion.Sample;
                state.Stage = DiderotPracticeStage.ResultSample;
                break;
            case DiderotPracticeAction.RefuseSummary:
                state.Conclusion = DiderotPracticeConclusion.Refused;
                state.Stage = DiderotPracticeStage.ResultRefuse;
                break;
            case DiderotPracticeAction.Leave:
                state.Closed = true;
                break;
            case DiderotPracticeAction.ChoosePublishEncyclopedia:
                state.Stage = DiderotPracticeStage.RedesignedB;
                break;
            case DiderotPracticeAction.ChooseKeepIndependentSample:
                state.Stage = DiderotPracticeStage.RedesignedC;
                break;
            case DiderotPracticeAction.ChooseCloseNotebook:
                state.Stage = DiderotPracticeStage.RedesignedD;
                break;
            case DiderotPracticeAction.ConfirmWorkshopLooseleaf:
                state.Conclusion = DiderotPracticeConclusion.System;
                state.Closed = true;
                break;
            case DiderotPracticeAction.ConfirmKeepIndependentSample:
                state.Conclusion = DiderotPracticeConclusion.Sample;
                state.Closed = true;
                break;
            case DiderotPracticeAction.ConfirmFarewellFromB:
            case DiderotPracticeAction.ConfirmFarewellFromD:
                state.Conclusion = DiderotPracticeConclusion.Refused;
                state.Closed = true;
                break;
        }
        state.ConfirmedActions.Add(action);
        state.PendingAction = DiderotPracticeAction.None;
    }

    public static string DescriptionKey(DiderotPracticeState state) => UpperSnake(state.Stage.ToString());
    public static string StageKey(DiderotPracticeStage stage) => UpperSnake(stage.ToString());
    public static string ActionKey(DiderotPracticeAction action) => UpperSnake(action.ToString());
    private static string UpperSnake(string value) => string.Concat(value.SelectMany((c, i) =>
        i > 0 && char.IsUpper(c) ? new[] { '_', c } : new[] { char.ToUpperInvariant(c) }));
}
