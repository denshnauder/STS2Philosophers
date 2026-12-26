using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal enum SpinozaCauseNetworkStage
{
    Invitation,
    Attribution,
    WeatherRevealed,
    Decision,
    ResultIntervened,
    ResultReordered,
    ResultCorrected,
    ResultDeclined,
    // ENC-228 redesigned Marcus Act 3 fixed pages (Version == 2).
    LensAndJournal,
    PassiveToActive,
    KeepOldDiscipline,
    // ENC-235 redesigned Heraclitus Act 1 question pages (Version == 3).
    Act1Rockfall,
    Act1CausalChain,
    Act1Declined,
    // ENC-235 redesigned Heraclitus Act 2 fixed pages (Version == 4).
    Act2SluiceHouse,
    Act2Intervene,
    Act2Reorder,
    Act2Decline,
}

internal enum SpinozaCauseNetworkAction
{
    None,
    Accept,
    Decline,
    BlameEnemy,
    TraceChains,
    Continue,
    Intervene,
    Reorder,
    CorrectRecord,
    Leave,
    // ENC-228 redesigned Marcus Act 3 fixed actions (Version == 2).
    DissectResentment,
    KeepSelfExamination,
    UnderstandCauses,
    BidFarewellFromLens,
    LeaveRedesigned,
    // ENC-235 redesigned Heraclitus Act 1 question actions (Version == 3).
    TraceSeepage,
    ClearStones,
    AcceptGrindingFrameAct1,
    DeclineGrindingFrameAct1,
    LeaveAct1Declined,
    // ENC-235 redesigned Heraclitus Act 2 fixed actions (Version == 4).
    BuildDiversionDam,
    ReorderSluices,
    LeaveOldHabit,
    AdoptIntervene,
    BidFarewellAct2B,
    AdoptReorder,
    BidFarewellAct2C,
    BidFarewellAct2D,
}

internal enum SpinozaAttribution { None, BlameEnemy, TraceChains }

internal enum SpinozaDisposition { None, Intervened, Reordered, Corrected }

internal sealed class SpinozaCauseNetworkState : IJsonOnDeserialized
{
    public const int RedesignedMarcusVersion = 2;
    public const int RedesignedHeraclitusAct1Version = 3;
    public const int RedesignedHeraclitusAct2Version = 4;
    public const string SourceNodeId = "DESCARTES__SELF_AND_OTHER__CORE";
    public const string AdoptedNodeId = "BARUCH_SPINOZA__BEING_AND_CHANGE__CORE";
    public const string CompletionEdgeId = "WESTERN_EDGE_023";

    public string SourceNode { get; set; } = SourceNodeId;
    public string AdoptEdge { get; set; } = CompletionEdgeId;
    public string SourceThinker { get; set; } = "DESCARTES";

    private bool? _closed;

    public int Version { get; set; }
    public string InstanceId { get; set; } = "";
    public SpinozaCauseNetworkStage Stage { get; set; } = (SpinozaCauseNetworkStage)(-1);
    public SpinozaCauseNetworkAction PendingAction { get; set; } = (SpinozaCauseNetworkAction)(-1);
    public List<SpinozaCauseNetworkAction> ConfirmedActions { get; set; } = null!;
    public SpinozaAttribution FirstAttribution { get; set; }
    public SpinozaDisposition Disposition { get; set; }
    public bool FixedSlotResolved { get; set; }
    public bool EdgeCommitted { get; set; }

    public bool Closed
    {
        get => _closed ?? false;
        set => _closed = value;
    }

    [JsonIgnore]
    public bool IsRedesignedMarcus => Version == RedesignedMarcusVersion;

    [JsonIgnore]
    public bool IsRedesignedHeraclitusAct1 => Version == RedesignedHeraclitusAct1Version;

    [JsonIgnore]
    public bool IsRedesignedHeraclitusAct2 => Version == RedesignedHeraclitusAct2Version;

    [JsonIgnore]
    public bool IsRedesignedHeraclitus => IsRedesignedHeraclitusAct1 || IsRedesignedHeraclitusAct2;

    [JsonIgnore]
    public bool GrantsClearLens => IsRedesignedMarcus && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(SpinozaCauseNetworkAction.UnderstandCauses);

    [JsonIgnore]
    public bool GrantsGrindingFrame => Closed && ConfirmedActions is not null
        && ((IsRedesignedHeraclitusAct1 && ConfirmedActions.Contains(SpinozaCauseNetworkAction.AcceptGrindingFrameAct1))
            || (IsRedesignedHeraclitusAct2 && ConfirmedActions.Contains(SpinozaCauseNetworkAction.AdoptIntervene)));

    [JsonIgnore]
    public bool OpensSchellingAct2 => IsRedesignedHeraclitusAct1 && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(SpinozaCauseNetworkAction.AcceptGrindingFrameAct1);

    [JsonIgnore]
    public bool OpensSchellingAct3 => IsRedesignedHeraclitusAct2 && Closed && ConfirmedActions is not null
        && (ConfirmedActions.Contains(SpinozaCauseNetworkAction.AdoptIntervene)
            || ConfirmedActions.Contains(SpinozaCauseNetworkAction.AdoptReorder));

    [JsonIgnore]
    public bool OpensLeibnizAct2Question => IsRedesignedHeraclitusAct2 && Closed && ConfirmedActions is not null
        && ConfirmedActions.Contains(SpinozaCauseNetworkAction.AdoptIntervene);

    [JsonIgnore]
    public bool AdoptedAct2 => OpensSchellingAct3;

    public static SpinozaCauseNetworkState Create(string instanceId) => new()
    {
        Version = 1,
        InstanceId = instanceId,
        Stage = SpinozaCauseNetworkStage.Invitation,
        PendingAction = SpinozaCauseNetworkAction.None,
        ConfirmedActions = new List<SpinozaCauseNetworkAction>(),
        FirstAttribution = SpinozaAttribution.None,
        Disposition = SpinozaDisposition.None,
        FixedSlotResolved = false,
        EdgeCommitted = false,
        Closed = false
    };

    public static SpinozaCauseNetworkState CreateRedesignedMarcus(string instanceId) => new()
    {
        Version = RedesignedMarcusVersion,
        InstanceId = instanceId,
        SourceNode = "MARCUS_AURELIUS__CAMP_PRACTICE",
        SourceThinker = "MARCUS_AURELIUS",
        AdoptEdge = CompletionEdgeId,
        Stage = SpinozaCauseNetworkStage.LensAndJournal,
        PendingAction = SpinozaCauseNetworkAction.None,
        ConfirmedActions = new List<SpinozaCauseNetworkAction>(),
        FirstAttribution = SpinozaAttribution.None,
        Disposition = SpinozaDisposition.None,
        FixedSlotResolved = false,
        EdgeCommitted = false,
        Closed = false
    };

    public static SpinozaCauseNetworkState CreateRedesignedHeraclitusAct1(string instanceId) => new()
    {
        Version = RedesignedHeraclitusAct1Version,
        InstanceId = instanceId,
        SourceNode = "HERACLITUS__BEING_AND_CHANGE__CORE",
        SourceThinker = "HERACLITUS",
        AdoptEdge = "WESTERN_EDGE_110",
        Stage = SpinozaCauseNetworkStage.Act1Rockfall,
        PendingAction = SpinozaCauseNetworkAction.None,
        ConfirmedActions = new List<SpinozaCauseNetworkAction>(),
        FirstAttribution = SpinozaAttribution.None,
        Disposition = SpinozaDisposition.None,
        FixedSlotResolved = false,
        EdgeCommitted = false,
        Closed = false
    };

    public static SpinozaCauseNetworkState CreateRedesignedHeraclitusAct2(string instanceId) => new()
    {
        Version = RedesignedHeraclitusAct2Version,
        InstanceId = instanceId,
        SourceNode = "HERACLITUS__BEING_AND_CHANGE__CORE",
        SourceThinker = "HERACLITUS",
        AdoptEdge = "WESTERN_EDGE_110",
        Stage = SpinozaCauseNetworkStage.Act2SluiceHouse,
        PendingAction = SpinozaCauseNetworkAction.None,
        ConfirmedActions = new List<SpinozaCauseNetworkAction>(),
        FirstAttribution = SpinozaAttribution.None,
        Disposition = SpinozaDisposition.None,
        FixedSlotResolved = false,
        EdgeCommitted = false,
        Closed = false
    };

    public void OnDeserialized() => NormalizeAfterLoad();

    public void NormalizeAfterLoad()
    {
        InstanceId ??= "";
        SourceNode = string.IsNullOrWhiteSpace(SourceNode) ? SourceNodeId : SourceNode;
        AdoptEdge = string.IsNullOrWhiteSpace(AdoptEdge) ? CompletionEdgeId : AdoptEdge;
        SourceThinker = string.IsNullOrWhiteSpace(SourceThinker) ? "DESCARTES" : SourceThinker;
        if (ConfirmedActions is null || _closed is null)
        {
            Version = 0;
        }
    }

    public bool IsUsable()
    {
        if (Version == RedesignedMarcusVersion) return IsUsableRedesigned(CreateRedesignedMarcus(InstanceId));
        if (Version == RedesignedHeraclitusAct1Version) return IsUsableRedesigned(CreateRedesignedHeraclitusAct1(InstanceId));
        if (Version == RedesignedHeraclitusAct2Version) return IsUsableRedesigned(CreateRedesignedHeraclitusAct2(InstanceId));
        if (Version != 1) return false;
        if (string.IsNullOrWhiteSpace(InstanceId) || InstanceId.Length > 150) return false;
        if (_closed is null) return false;
        if (!Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
        if (!Enum.IsDefined(FirstAttribution) || !Enum.IsDefined(Disposition)) return false;
        if (ConfirmedActions is null || ConfirmedActions.Count > 5) return false;

        var replay = Create(InstanceId);
        foreach (var action in ConfirmedActions)
        {
            if (replay.Closed) return false;
            if (!SpinozaCauseNetworkFlow.Options(replay.Stage).Contains(action)) return false;
            SpinozaCauseNetworkFlow.Apply(replay, action);
        }

        if (replay.Stage != Stage) return false;
        if (replay.FirstAttribution != FirstAttribution) return false;
        if (replay.Disposition != Disposition) return false;
        if (replay.FixedSlotResolved != FixedSlotResolved) return false;
        if (replay.EdgeCommitted != EdgeCommitted) return false;
        if (replay.Closed != Closed) return false;

        if (Closed) return PendingAction == SpinozaCauseNetworkAction.None;
        return PendingAction == SpinozaCauseNetworkAction.None
            || SpinozaCauseNetworkFlow.Options(Stage).Contains(PendingAction);
    }

    private bool IsUsableRedesigned(SpinozaCauseNetworkState replay)
    {
        if (string.IsNullOrWhiteSpace(InstanceId) || InstanceId.Length > 150) return false;
        if (_closed is null) return false;
        if (!Enum.IsDefined(Stage) || !Enum.IsDefined(PendingAction)) return false;
        if (ConfirmedActions is null || ConfirmedActions.Count > 2) return false;

        foreach (var action in ConfirmedActions)
        {
            if (replay.Closed) return false;
            if (!SpinozaCauseNetworkFlow.Options(replay.Stage).Contains(action)) return false;
            SpinozaCauseNetworkFlow.Apply(replay, action);
        }

        if (replay.Stage != Stage || replay.Closed != Closed) return false;
        if (Closed) return PendingAction == SpinozaCauseNetworkAction.None;
        return PendingAction == SpinozaCauseNetworkAction.None
            || SpinozaCauseNetworkFlow.Options(Stage).Contains(PendingAction);
    }
}
