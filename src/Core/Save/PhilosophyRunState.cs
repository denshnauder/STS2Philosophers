using System.Text.Json.Serialization;

namespace STS2Philosophers;

internal sealed class PhilosophyRunState
{
    public CurrentDoctrine? CurrentDoctrine { get; set; }
    public bool PhilosophersGazeFlowInProgress { get; set; }
    public string? PhilosophersGazeFlowPage { get; set; }
    public int PhilosophersGazeFixedEntryAct { get; set; }
    public List<ThoughtImprint> ThoughtImprints { get; set; } = [];
    public Dictionary<int, ActBehaviorState> ActBehaviorStates { get; set; } = [];
    public Dictionary<string, GeneratedCandidates> GeneratedCandidates { get; set; } = [];
    public WesternJourneyState? WesternJourney { get; set; }
    public SocratesVirtueUpstreamRecord? SocratesVirtueUpstream { get; set; }
    public DiogenesPracticeLedger? DiogenesPractice { get; set; }
    public ProtagorasSharedDeliberationState? ProtagorasSharedDeliberation { get; set; }
    public PlatoWholeArrangementState? PlatoWholeArrangement { get; set; }
    public EpicurusSharedMarginState? EpicurusSharedMargin { get; set; }
    public PlotinusCommonGroundState? PlotinusCommonGround { get; set; }
    public ZenoCivicChallengeState? ZenoCivicChallenge { get; set; }
    public AugustinePromiseState? AugustinePromise { get; set; }
    public SextusOpposedAppearancesState? SextusOpposedAppearances { get; set; }
    public ParmenidesInquiryState? ParmenidesInquiry { get; set; }
    public AnaximanderOriginInquiryState? AnaximanderOriginInquiry { get; set; }
    public AnaximenesBreathInvitationState? AnaximenesBreathInvitation { get; set; }
    public AristotleCivicInquiryState? AristotleCivicInquiry { get; set; }
    public AquinasBridgeNoticeState? AquinasBridgeNotice { get; set; }
    public DemocritusArrangementState? DemocritusArrangement { get; set; }
    public EmpedoclesRootsInquiryState? EmpedoclesRootsInquiry { get; set; }
    public AnaxagorasMixtureInquiryState? AnaxagorasMixtureInquiry { get; set; }
    public GorgiasSpeechInquiryState? GorgiasSpeechInquiry { get; set; }
    public DescartesMethodicReconstructionState? DescartesMethodicReconstruction { get; set; }
    public HanFeiPublicStandardState? HanFeiPublicStandard { get; set; }
    public DiogenesStaySwitchEntryRecord? DiogenesStaySwitchEntry { get; set; }
    public DiogenesSelfSufficiencyState? DiogenesSelfSufficiency { get; set; }
    public ZenoAssentTrainingState? ZenoAssentTraining { get; set; }
    public SenecaDailyReviewState? SenecaDailyReview { get; set; }
    public EpictetusGuidePracticeState? EpictetusGuidePractice { get; set; }
    public MarcusAureliusCampPracticeState? MarcusAureliusCampPractice { get; set; }
    public PyrrhoReportedCrossingState? PyrrhoReportedCrossing { get; set; }
    public MachiavelliFloodPreparationState? MachiavelliFloodPreparation { get; set; }
    public MachiavelliFortuneAfterState? MachiavelliFortuneAfter { get; set; }
    public GalileoMeasuredPracticeState? GalileoMeasuredPractice { get; set; }
    public CopernicusShiftedCenterState? CopernicusShiftedCenter { get; set; }
    public BaconSampleLedgerState? BaconSampleLedger { get; set; }
    public LutherSignedCareState? LutherSignedCare { get; set; }
    public OckhamNamesInquiryState? OckhamNamesInquiry { get; set; }
    public AnselmUnfinishedProofState? AnselmUnfinishedProof { get; set; }
    public NewtonTwoSitesState? NewtonTwoSites { get; set; }
    public SpinozaCauseNetworkState? SpinozaCauseNetwork { get; set; }
    public LeibnizMonadComparisonState? LeibnizMonadComparison { get; set; }
    public HegelSubstanceSubjectState? HegelSubstanceSubject { get; set; }
    public HegelRecognitionState? HegelRecognition { get; set; }
    public LeibnizHarmonyState? LeibnizHarmony { get; set; }
    public HobbesAuthorizedSovereigntyState? HobbesAuthorizedSovereignty { get; set; }
    public LockeCargoIdentityState? LockeCargoIdentity { get; set; }
    /// <summary>Berkeley's independent second-act question after Locke's fixed room.</summary>
    public BerkeleyPerceivedMarkState? BerkeleyPerceivedMark { get; set; }
    public HumeInductionState? HumeInduction { get; set; }
    public WollstonecraftAdmissionState? WollstonecraftAdmission { get; set; }
    public KantApperceptionState? KantApperception { get; set; }
    public KantKnowledgeSynthesisState? KantKnowledgeSynthesis { get; set; }
    public SchopenhauerWillDenialState? SchopenhauerWillDenial { get; set; }
    public JamesForcedBridgeState? JamesForcedBridge { get; set; }
    public CamusRevoltLimitState? CamusRevoltLimit { get; set; }
    public CarnapFrameworkChoiceState? CarnapFrameworkChoice { get; set; }
    public AustinSpeechActState? AustinSpeechAct { get; set; }
    public PopperFalsificationState? PopperFalsification { get; set; }
    public RousseauConsentState? RousseauConsent { get; set; }
    public KantUniversalizationState? KantUniversalization { get; set; }
    public MillHarmState? MillHarm { get; set; }
    public MontesquieuBalanceState? MontesquieuBalance { get; set; }
    public SmithSympathyState? SmithSympathy { get; set; }
    public SchellingNatureState? SchellingNature { get; set; }
    public KierkegaardFaithState? KierkegaardFaith { get; set; }
    public MarxAlienationState? MarxAlienation { get; set; }
    public NietzscheRevaluationState? NietzscheRevaluation { get; set; }
    public BenthamUtilityState? BenthamUtility { get; set; }
    public ComtePositivismState? ComtePositivism { get; set; }
    public PeirceInquiryState? PeirceInquiry { get; set; }
    /// <summary>James's independent second-act question after Peirce's fixed room.</summary>
    public JamesPragmatismState? JamesPragmatism { get; set; }
    public DeweyPublicExperimentState? DeweyPublicExperiment { get; set; }
    public RouteTurnQuestionState? RouteTurnQuestion { get; set; }
    public HusserlEpocheState? HusserlEpoche { get; set; }
    public HeideggerDaseinState? HeideggerDasein { get; set; }
    public SartreExistenceState? SartreExistence { get; set; }
    public MerleauPontyBodyState? MerleauPontyBody { get; set; }
    public FregeSenseState? FregeSense { get; set; }
    public RussellAnalysisState? RussellAnalysis { get; set; }
    public WittgensteinGameState? WittgensteinGame { get; set; }
    public SaussureSignState? SaussureSign { get; set; }
    public LeviStraussMythState? LeviStraussMyth { get; set; }
    public FoucaultPowerState? FoucaultPower { get; set; }
    /// <summary>Benjamin's independent second-act perspective after Foucault's fixed room.</summary>
    public BenjaminHistoryState? BenjaminHistory { get; set; }
    public DerridaDeconstructionState? DerridaDeconstruction { get; set; }
    public DeleuzeDifferenceState? DeleuzeDifference { get; set; }
    public GadamerFusionState? GadamerFusion { get; set; }
    public HorkheimerReasonState? HorkheimerReason { get; set; }
    public AdornoNegativeState? AdornoNegative { get; set; }
    public HabermasCommunicationState? HabermasCommunication { get; set; }
    public FreudUnconsciousState? FreudUnconscious { get; set; }
    public LacanSignifierState? LacanSignifier { get; set; }
    public KuhnParadigmState? KuhnParadigm { get; set; }
    public FichteSelfPositingState? FichteSelfPositing { get; set; }
    public BeauvoirOtherState? BeauvoirOther { get; set; }
    public ButlerAddressState? ButlerAddress { get; set; }
    public RawlsPositionState? RawlsPosition { get; set; }
    public ArendtBeginningState? ArendtBeginning { get; set; }
    public VoltaireToleranceState? VoltairePublicCritique { get; set; }
    public DiderotPracticeState? DiderotPublicPractice { get; set; }

    [JsonIgnore]
    public ZenoRouteDecodeResult ZenoRoutePayload { get; private set; } = new(
        ZenoRoutePayloadClassification.PreFeatureLegacy,
        null,
        null);

    [JsonIgnore]
    public string? ZenoRouteOriginalEncodedState { get; private set; }

    [JsonIgnore]
    public IReadOnlyList<string> PreservedSaveMarkerEntries { get; private set; } = [];

    [JsonIgnore]
    internal ZenoRouteValidationCatalog ZenoRouteValidationCatalog { get; private set; } =
        ZenoRouteValidationCatalogs.SaveRestore;

    public bool HasData => PhilosophersGazeFlowInProgress
        || PhilosophersGazeFixedEntryAct > 0
        || CurrentDoctrine is not null
        || ThoughtImprints.Count > 0
        || ActBehaviorStates.Count > 0
        || GeneratedCandidates.Count > 0
        || WesternJourney is not null
        || SocratesVirtueUpstream is not null
        || DiogenesPractice is not null
        || ProtagorasSharedDeliberation is not null
        || PlatoWholeArrangement is not null
        || EpicurusSharedMargin is not null
        || PlotinusCommonGround is not null
        || ZenoCivicChallenge is not null
        || AugustinePromise is not null
        || SextusOpposedAppearances is not null
        || ParmenidesInquiry is not null
        || AnaximanderOriginInquiry is not null
        || AnaximenesBreathInvitation is not null
        || AristotleCivicInquiry is not null
        || AquinasBridgeNotice is not null
        || DemocritusArrangement is not null
        || EmpedoclesRootsInquiry is not null
        || AnaxagorasMixtureInquiry is not null
        || GorgiasSpeechInquiry is not null
        || DescartesMethodicReconstruction is not null
        || HanFeiPublicStandard is not null
        || DiogenesStaySwitchEntry is not null
        || DiogenesSelfSufficiency is not null
        || ZenoAssentTraining is not null
        || SenecaDailyReview is not null
        || EpictetusGuidePractice is not null
        || MarcusAureliusCampPractice is not null
        || PyrrhoReportedCrossing is not null
        || MachiavelliFloodPreparation is not null
        || MachiavelliFortuneAfter is not null
        || GalileoMeasuredPractice is not null
        || CopernicusShiftedCenter is not null
        || BaconSampleLedger is not null
        || LutherSignedCare is not null
        || OckhamNamesInquiry is not null
        || AnselmUnfinishedProof is not null
        || NewtonTwoSites is not null
        || SpinozaCauseNetwork is not null
        || LeibnizMonadComparison is not null
        || HegelSubstanceSubject is not null
        || HegelRecognition is not null
        || LeibnizHarmony is not null
        || HobbesAuthorizedSovereignty is not null
        || LockeCargoIdentity is not null
        || BerkeleyPerceivedMark is not null
        || HumeInduction is not null
        || WollstonecraftAdmission is not null
        || KantApperception is not null
        || KantKnowledgeSynthesis is not null
        || SchopenhauerWillDenial is not null
        || JamesForcedBridge is not null
        || CamusRevoltLimit is not null
        || CarnapFrameworkChoice is not null
        || AustinSpeechAct is not null
        || PopperFalsification is not null
        || RousseauConsent is not null
        || KantUniversalization is not null
        || MillHarm is not null
        || MontesquieuBalance is not null
        || SmithSympathy is not null
        || SchellingNature is not null
        || KierkegaardFaith is not null
        || MarxAlienation is not null
        || NietzscheRevaluation is not null
        || BenthamUtility is not null
        || ComtePositivism is not null
        || PeirceInquiry is not null
        || JamesPragmatism is not null
        || DeweyPublicExperiment is not null
        || HusserlEpoche is not null
        || HeideggerDasein is not null
        || SartreExistence is not null
        || MerleauPontyBody is not null
        || FregeSense is not null
        || RussellAnalysis is not null
        || WittgensteinGame is not null
        || SaussureSign is not null
        || LeviStraussMyth is not null
        || FoucaultPower is not null
        || BenjaminHistory is not null
        || DerridaDeconstruction is not null
        || DeleuzeDifference is not null
        || GadamerFusion is not null
        || HorkheimerReason is not null
        || AdornoNegative is not null
        || HabermasCommunication is not null
        || FreudUnconscious is not null
        || LacanSignifier is not null
        || KuhnParadigm is not null
        || FichteSelfPositing is not null
        || BeauvoirOther is not null
        || ButlerAddress is not null
        || RawlsPosition is not null
        || ArendtBeginning is not null
        || VoltairePublicCritique is not null
        || DiderotPublicPractice is not null
        || ZenoRoutePayload.Classification != ZenoRoutePayloadClassification.PreFeatureLegacy
        || PreservedSaveMarkerEntries.Count > 0;

    internal void SetCurrentZenoRouteState(ZenoRouteFeatureState state)
    {
        ZenoRoutePayload = new ZenoRouteDecodeResult(
            ZenoRoutePayloadClassification.Current,
            state,
            null);
        ZenoRouteOriginalEncodedState = null;
    }

    internal void SetCurrentZenoRouteState(
        ZenoRouteFeatureState state,
        ZenoRouteValidationCatalog catalog)
    {
        ZenoRouteValidationCatalog = catalog;
        SetCurrentZenoRouteState(state);
    }

    internal void SetZenoRouteValidationCatalog(ZenoRouteValidationCatalog catalog)
    {
        ZenoRouteValidationCatalog = catalog;
    }

    internal void RestoreZenoRoutePayload(ZenoRouteDecodeResult result, string? originalEncodedState)
    {
        ZenoRoutePayload = result;
        ZenoRouteOriginalEncodedState = result.Classification is
            ZenoRoutePayloadClassification.Current or ZenoRoutePayloadClassification.PreFeatureLegacy
            ? null
            : originalEncodedState;
    }

    internal void PreserveSaveMarkerEntries(IEnumerable<string> entries)
    {
        PreservedSaveMarkerEntries = entries.ToArray();
    }

    public ActBehaviorState GetOrCreateActBehaviorState(int actIndex)
    {
        if (!ActBehaviorStates.TryGetValue(actIndex, out ActBehaviorState? state))
        {
            state = new ActBehaviorState { ActIndex = actIndex };
            ActBehaviorStates.Add(actIndex, state);
        }

        return state;
    }

    public void RecordCurrentDoctrine(
        string thinkerId,
        string doctrineId,
        IEnumerable<string>? routeTags = null)
    {
        List<string> recordedRouteTags = routeTags?
            .Distinct(StringComparer.Ordinal)
            .ToList() ?? [];
        CurrentDoctrine = new CurrentDoctrine
        {
            ThinkerId = thinkerId,
            DoctrineId = doctrineId,
        };

        ThoughtImprint? existing = ThoughtImprints.FirstOrDefault(imprint =>
            string.Equals(imprint.ThinkerId, thinkerId, StringComparison.Ordinal)
            && string.Equals(imprint.DoctrineId, doctrineId, StringComparison.Ordinal));
        if (existing is null)
        {
            ThoughtImprints.Add(new ThoughtImprint
            {
                ThinkerId = thinkerId,
                DoctrineId = doctrineId,
                RouteTags = recordedRouteTags,
                RelationshipState = ThoughtImprintRelationship.Current,
            });
        }
        else
        {
            existing.RouteTags = recordedRouteTags;
            existing.RelationshipState = ThoughtImprintRelationship.Current;
        }
    }

    internal SocratesVirtueRecordWriteResult OpenSocratesVirtueOpportunity(
        string opportunityId,
        string combatId,
        int actIndex)
    {
        if (string.IsNullOrWhiteSpace(opportunityId)
            || string.IsNullOrWhiteSpace(combatId)
            || actIndex < 0)
        {
            return SocratesVirtueRecordWriteResult.Rejected;
        }

        if (SocratesVirtueUpstream is not null)
        {
            return SocratesVirtueUpstream.MatchesOpportunity(opportunityId, combatId, actIndex)
                ? SocratesVirtueRecordWriteResult.Unchanged
                : SocratesVirtueRecordWriteResult.Rejected;
        }

        if (!string.Equals(CurrentDoctrine?.ThinkerId, SocratesVirtueUpstreamRecord.SocratesThinkerId, StringComparison.Ordinal)
            || !string.Equals(CurrentDoctrine?.DoctrineId, WesternEntryPolicy.RelicIdFor(SocratesVirtueUpstreamRecord.VirtueProblemId), StringComparison.Ordinal)
            || !string.Equals(WesternJourney?.CurrentNodeId, SocratesVirtueUpstreamRecord.VirtueRouteNodeId, StringComparison.Ordinal))
        {
            return SocratesVirtueRecordWriteResult.Rejected;
        }

        SocratesVirtueUpstream = SocratesVirtueUpstreamRecord.Open(opportunityId, combatId, actIndex);
        return SocratesVirtueRecordWriteResult.Recorded;
    }

    internal SocratesVirtueRecordWriteResult CommitSocratesVirtueAction(
        string opportunityId,
        SocratesVirtueAction action,
        int retainedHitPointLoss,
        int consumedPotionCount)
    {
        return SocratesVirtueUpstream?.Commit(
            opportunityId,
            action,
            retainedHitPointLoss,
            consumedPotionCount) ?? SocratesVirtueRecordWriteResult.Rejected;
    }

    internal bool CancelSocratesVirtueOpportunity(string opportunityId)
    {
        if (SocratesVirtueUpstream is null
            || SocratesVirtueUpstream.Action != SocratesVirtueAction.None
            || !string.Equals(SocratesVirtueUpstream.OpportunityId, opportunityId, StringComparison.Ordinal))
        {
            return false;
        }

        SocratesVirtueUpstream = null;
        return true;
    }

    internal bool TryGetSocratesVirtueMaterial(out SocratesVirtueMaterial? material)
    {
        material = null;
        return SocratesVirtueUpstream?.TryGetMaterial(out material) == true;
    }

    internal void NormalizeAfterLoad()
    {
        ThoughtImprints ??= [];
        ActBehaviorStates ??= [];
        GeneratedCandidates ??= [];
        WesternJourney?.NormalizeAfterLoad();
        if (SocratesVirtueUpstream is not null && !SocratesVirtueUpstream.IsValid())
        {
            throw new InvalidDataException("The Socrates virtue upstream record was invalid.");
        }
        ProtagorasSharedDeliberation?.NormalizeAfterLoad();
        PlatoWholeArrangement?.NormalizeAfterLoad();
        EpicurusSharedMargin?.NormalizeAfterLoad();
        PlotinusCommonGround?.NormalizeAfterLoad();
        ZenoCivicChallenge?.NormalizeAfterLoad();
        AugustinePromise?.NormalizeAfterLoad();
        SextusOpposedAppearances?.NormalizeAfterLoad();
        ParmenidesInquiry?.NormalizeAfterLoad();
        AnaximanderOriginInquiry?.NormalizeAfterLoad();
        AnaximenesBreathInvitation?.NormalizeAfterLoad();
        AristotleCivicInquiry?.NormalizeAfterLoad();
        AquinasBridgeNotice?.NormalizeAfterLoad();
        DemocritusArrangement?.NormalizeAfterLoad();
        EmpedoclesRootsInquiry?.NormalizeAfterLoad();
        AnaxagorasMixtureInquiry?.NormalizeAfterLoad();
        GorgiasSpeechInquiry?.NormalizeAfterLoad();
        DescartesMethodicReconstruction?.NormalizeAfterLoad();
        HanFeiPublicStandard?.NormalizeAfterLoad();
        SenecaDailyReview?.NormalizeAfterLoad();
        EpictetusGuidePractice?.NormalizeAfterLoad();
        MarcusAureliusCampPractice?.NormalizeAfterLoad();
        PyrrhoReportedCrossing?.NormalizeAfterLoad();
        MachiavelliFloodPreparation?.NormalizeAfterLoad();
        MachiavelliFortuneAfter?.NormalizeAfterLoad();
        GalileoMeasuredPractice?.NormalizeAfterLoad();
        CopernicusShiftedCenter?.NormalizeAfterLoad();
        BaconSampleLedger?.NormalizeAfterLoad();
        LutherSignedCare?.NormalizeAfterLoad();
        OckhamNamesInquiry?.NormalizeAfterLoad();
        AnselmUnfinishedProof?.NormalizeAfterLoad();
        NewtonTwoSites?.NormalizeAfterLoad();
        SpinozaCauseNetwork?.NormalizeAfterLoad();
        LeibnizMonadComparison?.NormalizeAfterLoad();
        HegelSubstanceSubject?.NormalizeAfterLoad();
        HegelRecognition?.NormalizeAfterLoad();
        LeibnizHarmony?.NormalizeAfterLoad();
        HobbesAuthorizedSovereignty?.NormalizeAfterLoad();
        LockeCargoIdentity?.NormalizeAfterLoad();
        BerkeleyPerceivedMark?.NormalizeAfterLoad();
        HumeInduction?.NormalizeAfterLoad();
        WollstonecraftAdmission?.NormalizeAfterLoad();
        KantApperception?.NormalizeAfterLoad();
        KantKnowledgeSynthesis?.NormalizeAfterLoad();
        SchopenhauerWillDenial?.NormalizeAfterLoad();
        JamesForcedBridge?.NormalizeAfterLoad();
        CamusRevoltLimit?.NormalizeAfterLoad();
        CarnapFrameworkChoice?.NormalizeAfterLoad();
        AustinSpeechAct?.NormalizeAfterLoad();
        PopperFalsification?.NormalizeAfterLoad();
        RousseauConsent?.NormalizeAfterLoad();
        KantUniversalization?.NormalizeAfterLoad();
        MillHarm?.NormalizeAfterLoad();
        MontesquieuBalance?.NormalizeAfterLoad();
        SmithSympathy?.NormalizeAfterLoad();
        SchellingNature?.NormalizeAfterLoad();
        KierkegaardFaith?.NormalizeAfterLoad();
        MarxAlienation?.NormalizeAfterLoad();
        NietzscheRevaluation?.NormalizeAfterLoad();
        BenthamUtility?.NormalizeAfterLoad();
        ComtePositivism?.NormalizeAfterLoad();
        PeirceInquiry?.NormalizeAfterLoad();
        JamesPragmatism?.NormalizeAfterLoad();
        DeweyPublicExperiment?.NormalizeAfterLoad();
        HusserlEpoche?.NormalizeAfterLoad();
        RouteTurnQuestion?.NormalizeAfterLoad();
        HeideggerDasein?.NormalizeAfterLoad();
        SartreExistence?.NormalizeAfterLoad();
        MerleauPontyBody?.NormalizeAfterLoad();
        FregeSense?.NormalizeAfterLoad();
        RussellAnalysis?.NormalizeAfterLoad();
        WittgensteinGame?.NormalizeAfterLoad();
        SaussureSign?.NormalizeAfterLoad();
        LeviStraussMyth?.NormalizeAfterLoad();
        FoucaultPower?.NormalizeAfterLoad();
        BenjaminHistory?.NormalizeAfterLoad();
        DerridaDeconstruction?.NormalizeAfterLoad();
        DeleuzeDifference?.NormalizeAfterLoad();
        GadamerFusion?.NormalizeAfterLoad();
        HorkheimerReason?.NormalizeAfterLoad();
        AdornoNegative?.NormalizeAfterLoad();
        HabermasCommunication?.NormalizeAfterLoad();
        FreudUnconscious?.NormalizeAfterLoad();
        LacanSignifier?.NormalizeAfterLoad();
        KuhnParadigm?.NormalizeAfterLoad();
        FichteSelfPositing?.NormalizeAfterLoad();
        BeauvoirOther?.NormalizeAfterLoad();
        ButlerAddress?.NormalizeAfterLoad();
        RawlsPosition?.NormalizeAfterLoad();
        ArendtBeginning?.NormalizeAfterLoad();
        VoltairePublicCritique?.NormalizeAfterLoad();
        DiderotPublicPractice?.NormalizeAfterLoad();
        foreach (ActBehaviorState behaviorState in ActBehaviorStates.Values)
        {
            behaviorState.NormalizeAfterLoad();
        }
    }
}

internal sealed class CurrentDoctrine
{
    public string ThinkerId { get; set; } = string.Empty;
    public string DoctrineId { get; set; } = string.Empty;
}

internal sealed class ThoughtImprint
{
    public string ThinkerId { get; set; } = string.Empty;
    public string DoctrineId { get; set; } = string.Empty;
    public List<string> RouteTags { get; set; } = [];
    public string RelationshipState { get; set; } = string.Empty;
}

internal static class ThoughtImprintRelationship
{
    public const string Current = "CURRENT";
}

internal sealed class ActBehaviorState
{
    public int ActIndex { get; set; }
    public int CompletedCombatCount { get; set; }
    public Dictionary<string, int> GameFacts { get; set; } = [];
    public Dictionary<string, int> ExpressionOpportunities { get; set; } = [];
    public Dictionary<string, int> Impressions { get; set; } = [];
    public CombatBehaviorState? ActiveCombat { get; set; }

    public bool TryBeginCombat(string combatId)
    {
        if (string.IsNullOrWhiteSpace(combatId))
        {
            return false;
        }

        if (ActiveCombat is not null)
        {
            return false;
        }

        ActiveCombat = new CombatBehaviorState { CombatId = combatId };
        return true;
    }

    public bool RecordGameFact(string factId, int amount = 1)
    {
        if (ActiveCombat is null
            || string.IsNullOrWhiteSpace(factId)
            || amount <= 0)
        {
            return false;
        }

        ActiveCombat.GameFacts[factId] = ActiveCombat.GameFacts.GetValueOrDefault(factId) + amount;
        return true;
    }

    public bool RecordExpressionOpportunity(string impressionId)
    {
        return ActiveCombat is not null
            && !string.IsNullOrWhiteSpace(impressionId)
            && ActiveCombat.ExpressionOpportunities.Add(impressionId);
    }

    public bool RecordImpression(string impressionId)
    {
        return ActiveCombat is not null
            && !string.IsNullOrWhiteSpace(impressionId)
            && ActiveCombat.Impressions.Add(impressionId);
    }

    public bool CompleteCombat()
    {
        if (ActiveCombat is null)
        {
            return false;
        }

        foreach ((string factId, int amount) in ActiveCombat.GameFacts)
        {
            GameFacts[factId] = GameFacts.GetValueOrDefault(factId) + amount;
        }

        foreach (string impressionId in ActiveCombat.ExpressionOpportunities)
        {
            ExpressionOpportunities[impressionId] =
                ExpressionOpportunities.GetValueOrDefault(impressionId) + 1;
        }

        foreach (string impressionId in ActiveCombat.Impressions)
        {
            Impressions[impressionId] = Impressions.GetValueOrDefault(impressionId) + 1;
        }

        CompletedCombatCount++;
        ActiveCombat = null;
        return true;
    }

    public bool DiscardActiveCombat()
    {
        if (ActiveCombat is null)
        {
            return false;
        }

        ActiveCombat = null;
        return true;
    }

    internal void NormalizeAfterLoad()
    {
        GameFacts ??= [];
        ExpressionOpportunities ??= [];
        Impressions ??= [];
        ActiveCombat?.NormalizeAfterLoad();
    }
}

internal sealed class CombatBehaviorState
{
    public string CombatId { get; set; } = string.Empty;
    public Dictionary<string, int> GameFacts { get; set; } = [];
    public HashSet<string> ExpressionOpportunities { get; set; } = [];
    public HashSet<string> Impressions { get; set; } = [];

    internal void NormalizeAfterLoad()
    {
        GameFacts ??= [];
        ExpressionOpportunities ??= [];
        Impressions ??= [];
    }
}

internal sealed class GeneratedCandidates
{
    public string GenerationKey { get; set; } = string.Empty;
    public List<string> CandidateIds { get; set; } = [];
}
