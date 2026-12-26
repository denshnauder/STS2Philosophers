using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum NewtonTwoSitesStage
{
    Invitation, SiteChoice, FirstReading, OtherSite, Decision,
    ResultConditional, ResultRechecked, ResultLocal, ResultDeclined,
    // ENC-236 redesigned Act 2 fixed pages (Version == 2).
    Act2BatteryWharf, Act2DropExperiment, Act2TideShipping, Act2Decline,
    // ENC-236 redesigned Act 3 fixed pages (Version == 3).
    Act3BatteryWharf, Act3DropExperiment, Act3TideShipping, Act3Decline,
}

internal enum NewtonTwoSitesAction
{
    None, Accept, Decline, MeasureDrop, MeasureTide, RecordError,
    RevealOther, ConditionRelation, RecheckOtherSite, KeepLocal, Leave,
    // ENC-236 redesigned Act 2 fixed actions (Version == 2).
    ChooseAct2Drop, ChooseAct2Tide, ChooseAct2Decline,
    TakeTideRulerAct2, DeclineAct2B, GainTideGoldAct2, DeclineAct2C, DeclineAct2D,
    // ENC-236 redesigned Act 3 fixed actions (Version == 3).
    ChooseAct3Drop, ChooseAct3Tide, ChooseAct3Decline,
    TakeTideRulerAct3, DeclineAct3B, GainTideGoldAct3, DeclineAct3D,
}

internal enum NewtonSite { None, Drop, Tide }

internal enum NewtonDisposition { None, Conditional, Rechecked, Local }

// ENC-128 event state and pure replay flow.
internal sealed class NewtonTwoSitesState : IJsonOnDeserialized
{
    public const int RedesignedAct2Version = 2;
    public const int RedesignedAct3Version = 3;
    public const string SourceNodeId = "SOCRATES__KNOWLEDGE_AND_DOUBT__CORE";
    public const string AdoptedNodeId = "ISAAC_NEWTON__KNOWLEDGE_AND_DOUBT__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_049";
    public const string EarlyCompletionEdgeId = "WESTERN_EDGE_166";
    public const string EarlySourceNodeId = "FRANCIS_BACON__KNOWLEDGE_AND_DOUBT__CORE";

    public int Version { get; set; } = 0;
    public bool EarlyBacon { get; set; }
    public int ActIndex { get; set; } = 3;
    public string InstanceId { get; set; } = "";
    public string SextusInstanceId { get; set; } = "";
    public string DescartesInstanceId { get; set; } = "";
    public NewtonTwoSitesStage Stage { get; set; } = (NewtonTwoSitesStage)(-1);
    public NewtonTwoSitesAction PendingAction { get; set; } = (NewtonTwoSitesAction)(-1);
    public List<NewtonTwoSitesAction> ConfirmedActions { get; set; } = null!;
    public NewtonSite FirstSite { get; set; } = NewtonSite.None;
    public NewtonSite CalibrationSite { get; set; } = NewtonSite.None;
    public NewtonDisposition Disposition { get; set; } = NewtonDisposition.None;
    public bool FixedSlotResolved { get; set; }
    public bool EdgeCommitted { get; set; }
    public bool GoldRewardApplied { get; set; }

    private bool? _closed;
    public bool Closed
    {
        get => _closed ?? false;
        set => _closed = value;
    }

    [JsonIgnore] public bool IsRedesignedAct2 => Version == RedesignedAct2Version;
    [JsonIgnore] public bool IsRedesignedAct3 => Version == RedesignedAct3Version;
    [JsonIgnore] public bool IsRedesigned => IsRedesignedAct2 || IsRedesignedAct3;
    [JsonIgnore] public bool GrantsTideRuler => Closed && ConfirmedActions is not null
        && ((IsRedesignedAct2 && ConfirmedActions.Contains(NewtonTwoSitesAction.TakeTideRulerAct2))
            || (IsRedesignedAct3 && ConfirmedActions.Contains(NewtonTwoSitesAction.TakeTideRulerAct3)));
    [JsonIgnore] public bool NeedsGoldReward => Closed && !GoldRewardApplied && ConfirmedActions is not null
        && ((IsRedesignedAct2 && ConfirmedActions.Contains(NewtonTwoSitesAction.GainTideGoldAct2))
            || (IsRedesignedAct3 && ConfirmedActions.Contains(NewtonTwoSitesAction.GainTideGoldAct3)));
    [JsonIgnore] public bool OpensKuhnAndPopper => IsRedesignedAct2 && Closed && ConfirmedActions is not null
        && (ConfirmedActions.Contains(NewtonTwoSitesAction.TakeTideRulerAct2)
            || ConfirmedActions.Contains(NewtonTwoSitesAction.GainTideGoldAct2));

    public static NewtonTwoSitesState CreateRedesignedAct2(string instanceId) => new()
    {
        Version = RedesignedAct2Version, InstanceId = instanceId, EarlyBacon = true, ActIndex = 2,
        Stage = NewtonTwoSitesStage.Act2BatteryWharf, PendingAction = NewtonTwoSitesAction.None,
        ConfirmedActions = new(), Closed = false,
    };

    public static NewtonTwoSitesState CreateRedesignedAct3(string instanceId) => new()
    {
        Version = RedesignedAct3Version, InstanceId = instanceId, EarlyBacon = false, ActIndex = 3,
        Stage = NewtonTwoSitesStage.Act3BatteryWharf, PendingAction = NewtonTwoSitesAction.None,
        ConfirmedActions = new(), Closed = false,
    };

    public static NewtonTwoSitesState Create(string instanceId, string sextusId, string descartesId) => new()
    {
        Version = 1,
        InstanceId = instanceId,
        EarlyBacon = false,
        ActIndex = 3,
        SextusInstanceId = sextusId,
        DescartesInstanceId = descartesId,
        Stage = NewtonTwoSitesStage.Invitation,
        PendingAction = NewtonTwoSitesAction.None,
        ConfirmedActions = new(),
        FirstSite = NewtonSite.None,
        CalibrationSite = NewtonSite.None,
        Disposition = NewtonDisposition.None,
        FixedSlotResolved = false,
        EdgeCommitted = false,
        Closed = false
    };

    public static NewtonTwoSitesState CreateEarly(string instanceId) => new()
    {
        Version = 1,
        InstanceId = instanceId,
        EarlyBacon = true,
        ActIndex = 2,
        SextusInstanceId = string.Empty,
        DescartesInstanceId = string.Empty,
        Stage = NewtonTwoSitesStage.Invitation,
        PendingAction = NewtonTwoSitesAction.None,
        ConfirmedActions = new(),
        FirstSite = NewtonSite.None,
        CalibrationSite = NewtonSite.None,
        Disposition = NewtonDisposition.None,
        FixedSlotResolved = false,
        EdgeCommitted = false,
        Closed = false
    };

    public void OnDeserialized() => NormalizeAfterLoad();

    public void NormalizeAfterLoad()
    {
        InstanceId ??= "";
        SextusInstanceId ??= "";
        DescartesInstanceId ??= "";
        if (ActIndex is < 1 or > 3) ActIndex = EarlyBacon ? 2 : 3;
        if (ConfirmedActions is null || _closed is null)
        {
            Version = 0;
        }
    }

    public bool IsUsable()
    {
        if (Version is RedesignedAct2Version or RedesignedAct3Version)
        {
            if (_closed is null || string.IsNullOrWhiteSpace(InstanceId) || ConfirmedActions is null
                || ConfirmedActions.Count > 2 || !Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction))
                return false;
            var r = Version == RedesignedAct2Version ? CreateRedesignedAct2(InstanceId) : CreateRedesignedAct3(InstanceId);
            foreach (var action in ConfirmedActions)
            {
                if (r.Closed || !NewtonTwoSitesFlow.Options(r.Stage).Contains(action)) return false;
                NewtonTwoSitesFlow.Apply(r, action);
            }
            return r.Stage == Stage && r.Closed == Closed
                && (PendingAction == NewtonTwoSitesAction.None
                    || (!Closed && NewtonTwoSitesFlow.Options(Stage).Contains(PendingAction)));
        }
        if (Version != 1 || _closed is null) return false;
        if (string.IsNullOrWhiteSpace(InstanceId)) return false;
        if (!EarlyBacon && (string.IsNullOrWhiteSpace(SextusInstanceId)
            || string.IsNullOrWhiteSpace(DescartesInstanceId))) return false;
        if (EarlyBacon && (!string.IsNullOrWhiteSpace(SextusInstanceId)
            || !string.IsNullOrWhiteSpace(DescartesInstanceId))) return false;
        if (ConfirmedActions is null) return false;
        if (ConfirmedActions.Count > 6) return false;
        if (!Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction) || !Enum.IsDefined(FirstSite)
            || !Enum.IsDefined(CalibrationSite) || !Enum.IsDefined(Disposition)) return false;

        var replay = EarlyBacon
            ? CreateEarly(InstanceId)
            : Create(InstanceId, SextusInstanceId, DescartesInstanceId);
        foreach (var action in ConfirmedActions)
        {
            if (!Enum.IsDefined(action)) return false;
            if (replay.Closed) return false;
            var options = NewtonTwoSitesFlow.Options(replay.Stage);
            if (!options.Contains(action)) return false;
            NewtonTwoSitesFlow.Apply(replay, action);
        }

        if (replay.Stage != Stage
            || replay.FirstSite != FirstSite
            || replay.CalibrationSite != CalibrationSite
            || replay.Disposition != Disposition
            || replay.FixedSlotResolved != FixedSlotResolved
            || replay.EdgeCommitted != EdgeCommitted
            || replay.EarlyBacon != EarlyBacon
            || replay.ActIndex != ActIndex
            || replay.Closed != Closed) return false;

        if (Closed)
        {
            if (PendingAction != NewtonTwoSitesAction.None) return false;
        }
        else
        {
            if (PendingAction != NewtonTwoSitesAction.None
                && !NewtonTwoSitesFlow.Options(Stage).Contains(PendingAction)) return false;
        }

        return true;
    }
}
