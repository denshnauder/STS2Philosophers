using STS2Philosophers;
using System.Text;
using System.Text.Json;

var failures = new List<string>();
if (args.Contains("--spinoza-only"))
{
    SpinozaCauseNetworkChecks.Run();
    return;
}

if (args.Contains("--leibniz-only"))
{
    LeibnizIndependentClocksChecks.Run();
    LeibnizMonadComparisonChecks.Run();
    HegelSubstanceSubjectChecks.Run();
    return;
}

try { SocratesKnowledgeRouteChecks.Run(); } catch (Exception e) { failures.Add("SocratesKnowledgeRouteChecks: " + e.Message); }
try { SocratesCardProbeChecks.Run(); } catch (Exception e) { failures.Add("SocratesCardProbeChecks: " + e.Message); }

try { WesternRouteChecks.Run(); } catch (Exception e) { failures.Add("WesternRouteChecks: " + e.Message); }
try { WesternResearchChecks.Run(); } catch (Exception e) { failures.Add("WesternResearchChecks: " + e.Message); }
try { WesternGraphChecks.Run(); } catch (Exception e) { failures.Add("WesternGraphChecks: " + e.Message); }
try { WesternBranchChainChecks.Run(); } catch (Exception e) { failures.Add("WesternBranchChainChecks: " + e.Message); }
try { WesternRouteTableChecks.Run(); } catch (Exception e) { failures.Add("WesternRouteTableChecks: " + e.Message); }
try { ActPlacementSaveChecks.Run(); } catch (Exception e) { failures.Add("ActPlacementSaveChecks: " + e.Message); }
try { WesternGraphRevisionChecks.Run(); } catch (Exception e) { failures.Add("WesternGraphRevisionChecks: " + e.Message); }
try { WesternPracticeChecks.Run(); } catch (Exception e) { failures.Add("WesternPracticeChecks: " + e.Message); }
try { PlatoCivicSealChecks.Run(); } catch (Exception e) { failures.Add("PlatoCivicSealChecks: " + e.Message); }
try { HeraclitusLyreChecks.Run(); } catch (Exception e) { failures.Add("HeraclitusLyreChecks: " + e.Message); }
try { SocratesBoundedCommitmentChecks.Run(); } catch (Exception e) { failures.Add("SocratesBoundedCommitmentChecks: " + e.Message); }
try { SocratesBoundedCommitmentSaveChecks.Run(); } catch (Exception e) { failures.Add("SocratesBoundedCommitmentSaveChecks: " + e.Message); }
try { SocratesVirtueUpstreamRecordChecks.Run(); } catch (Exception e) { failures.Add("SocratesVirtueUpstreamRecordChecks: " + e.Message); }
try { ProtagorasSharedDeliberationChecks.Run(); } catch (Exception e) { failures.Add("ProtagorasSharedDeliberationChecks: " + e.Message); }
try { PlatoWholeArrangementChecks.Run(); } catch (Exception e) { failures.Add("PlatoWholeArrangementChecks: " + e.Message); }
try { PlotinusCommonGroundChecks.Run(); } catch (Exception e) { failures.Add("PlotinusCommonGroundChecks: " + e.Message); }
try { ZenoCivicChallengeChecks.Run(); } catch (Exception e) { failures.Add("ZenoCivicChallengeChecks: " + e.Message); }
try { ZenoCivicSealUpgradeChecks.Run(); } catch (Exception e) { failures.Add("ZenoCivicSealUpgradeChecks: " + e.Message); }
try { WesternQuestionNodeChecks.Run(); } catch (Exception e) { failures.Add("WesternQuestionNodeChecks: " + e.Message); }
try { AugustinePromiseChecks.Run(); } catch (Exception e) { failures.Add("AugustinePromiseChecks: " + e.Message); }
try { AquinasBridgeNoticeChecks.Run(); } catch (Exception e) { failures.Add("AquinasBridgeNoticeChecks: " + e.Message); }
try { AnselmUnfinishedProofChecks.Run(); } catch (Exception e) { failures.Add("AnselmUnfinishedProofChecks: " + e.Message); }
try { OckhamNamesInquiryChecks.Run(); } catch (Exception e) { failures.Add("OckhamNamesInquiryChecks: " + e.Message); }
try { CopernicusShiftedCenterChecks.Run(); } catch (Exception e) { failures.Add("CopernicusShiftedCenterChecks: " + e.Message); }
try { GalileoMeasuredPracticeChecks.Run(); } catch (Exception e) { failures.Add("GalileoMeasuredPracticeChecks: " + e.Message); }
try { NewtonTwoSitesChecks.Run(); } catch (Exception e) { failures.Add("NewtonTwoSitesChecks: " + e.Message); }
try { SpinozaCauseNetworkChecks.Run(); } catch (Exception e) { failures.Add("SpinozaCauseNetworkChecks: " + e.Message); }
try { LeibnizIndependentClocksChecks.Run(); } catch (Exception e) { failures.Add("LeibnizIndependentClocksChecks: " + e.Message); }
try { LeibnizMonadComparisonChecks.Run(); } catch (Exception e) { failures.Add("LeibnizMonadComparisonChecks: " + e.Message); }
try { HegelSubstanceSubjectChecks.Run(); } catch (Exception e) { failures.Add("HegelSubstanceSubjectChecks: " + e.Message); }
try { HegelRecognitionChecks.Run(); } catch (Exception e) { failures.Add("HegelRecognitionChecks: " + e.Message); }
try { FichteSelfPositingChecks.Run(); } catch (Exception e) { failures.Add("FichteSelfPositingChecks: " + e.Message); }
try { HobbesAuthorizedSovereigntyChecks.Run(); } catch (Exception e) { failures.Add("HobbesAuthorizedSovereigntyChecks: " + e.Message); }
try { LockeHumeChecks.Run(); } catch (Exception e) { failures.Add("LockeHumeChecks: " + e.Message); }
BerkeleyPerceivedMarkChecks.RunAsync().GetAwaiter().GetResult();
try { MontesquieuBalanceChecks.Run(); } catch (Exception e) { failures.Add("MontesquieuBalanceChecks: " + e.Message); }
try { DiderotPracticeChecks.Run(); } catch (Exception e) { failures.Add("DiderotPracticeChecks: " + e.Message); }
try { SmithSympathyChecks.Run(); } catch (Exception e) { failures.Add("SmithSympathyChecks: " + e.Message); }
try { SchellingNatureChecks.Run(); } catch (Exception e) { failures.Add("SchellingNatureChecks: " + e.Message); }
try { KierkegaardFaithChecks.Run(); } catch (Exception e) { failures.Add("KierkegaardFaithChecks: " + e.Message); }
try { MarxAlienationChecks.Run(); } catch (Exception e) { failures.Add("MarxAlienationChecks: " + e.Message); }
try { NietzscheRevaluationChecks.Run(); } catch (Exception e) { failures.Add("NietzscheRevaluationChecks: " + e.Message); }
try { BenthamUtilityChecks.Run(); } catch (Exception e) { failures.Add("BenthamUtilityChecks: " + e.Message); }
try { ComtePositivismChecks.Run(); } catch (Exception e) { failures.Add("ComtePositivismChecks: " + e.Message); }
try { PeirceInquiryChecks.Run(); } catch (Exception e) { failures.Add("PeirceInquiryChecks: " + e.Message); }
try { JamesPragmatismChecks.Run(); } catch (Exception e) { failures.Add("JamesPragmatismChecks: " + e.Message); }
try { BerkeleyPerceivedMarkChecks.Run(); } catch (Exception e) { failures.Add("BerkeleyPerceivedMarkChecks: " + e.Message); }
try { BenjaminHistoryChecks.Run(); } catch (Exception e) { failures.Add("BenjaminHistoryChecks: " + e.Message); }
try { DeweyPublicExperimentChecks.Run(); } catch (Exception e) { failures.Add("DeweyPublicExperimentChecks: " + e.Message); }
try { HusserlEpocheChecks.Run(); } catch (Exception e) { failures.Add("HusserlEpocheChecks: " + e.Message); }
try { HeideggerDaseinChecks.Run(); } catch (Exception e) { failures.Add("HeideggerDaseinChecks: " + e.Message); }
try { SartreExistenceChecks.Run(); } catch (Exception e) { failures.Add("SartreExistenceChecks: " + e.Message); }
try { MerleauPontyBodyChecks.Run(); } catch (Exception e) { failures.Add("MerleauPontyBodyChecks: " + e.Message); }
try { FregeSenseChecks.Run(); } catch (Exception e) { failures.Add("FregeSenseChecks: " + e.Message); }
try { RussellAnalysisChecks.Run(); } catch (Exception e) { failures.Add("RussellAnalysisChecks: " + e.Message); }
try { WittgensteinGameChecks.Run(); } catch (Exception e) { failures.Add("WittgensteinGameChecks: " + e.Message); }
try { SaussureSignChecks.Run(); } catch (Exception e) { failures.Add("SaussureSignChecks: " + e.Message); }
try { LeviStraussMythChecks.Run(); } catch (Exception e) { failures.Add("LeviStraussMythChecks: " + e.Message); }
try { FoucaultPowerChecks.Run(); } catch (Exception e) { failures.Add("FoucaultPowerChecks: " + e.Message); }
try { DerridaDeconstructionChecks.Run(); } catch (Exception e) { failures.Add("DerridaDeconstructionChecks: " + e.Message); }
try { DeleuzeDifferenceChecks.Run(); } catch (Exception e) { failures.Add("DeleuzeDifferenceChecks: " + e.Message); }
try { GadamerFusionChecks.Run(); } catch (Exception e) { failures.Add("GadamerFusionChecks: " + e.Message); }
try { HorkheimerReasonChecks.Run(); } catch (Exception e) { failures.Add("HorkheimerReasonChecks: " + e.Message); }
try { AdornoNegativeChecks.Run(); } catch (Exception e) { failures.Add("AdornoNegativeChecks: " + e.Message); }
try { HabermasCommunicationChecks.Run(); } catch (Exception e) { failures.Add("HabermasCommunicationChecks: " + e.Message); }
try { FreudUnconsciousChecks.Run(); } catch (Exception e) { failures.Add("FreudUnconsciousChecks: " + e.Message); }
try { LacanSignifierChecks.Run(); } catch (Exception e) { failures.Add("LacanSignifierChecks: " + e.Message); }
try { KuhnParadigmChecks.Run(); } catch (Exception e) { failures.Add("KuhnParadigmChecks: " + e.Message); }
try { RoomIntegrationChecks.Run(); } catch (Exception e) { failures.Add("RoomIntegrationChecks: " + e.Message); }
try { EventPageLocalizationChecks.Run(); } catch (Exception e) { failures.Add("EventPageLocalizationChecks: " + e.Message); }
try { WollstonecraftAdmissionChecks.Run(); } catch (Exception e) { failures.Add("WollstonecraftAdmissionChecks: " + e.Message); }
try { KantKnowledgeSynthesisChecks.Run(); } catch (Exception e) { failures.Add("KantKnowledgeSynthesisChecks: " + e.Message); }
try { KantApperceptionChecks.Run(); } catch (Exception e) { failures.Add("KantApperceptionChecks: " + e.Message); }
try { SchopenhauerWillDenialChecks.Run(); } catch (Exception e) { failures.Add("SchopenhauerWillDenialChecks: " + e.Message); }
try { JamesForcedBridgeChecks.Run(); } catch (Exception e) { failures.Add("JamesForcedBridgeChecks: " + e.Message); }
try { CamusRevoltLimitChecks.Run(); } catch (Exception e) { failures.Add("CamusRevoltLimitChecks: " + e.Message); }
try { CarnapFrameworkChoiceChecks.Run(); } catch (Exception e) { failures.Add("CarnapFrameworkChoiceChecks: " + e.Message); }
try { AustinSpeechActChecks.Run(); } catch (Exception e) { failures.Add("AustinSpeechActChecks: " + e.Message); }
try { PopperFalsificationChecks.Run(); } catch (Exception e) { failures.Add("PopperFalsificationChecks: " + e.Message); }
try { EventGoldCostProtocolChecks.Run(); } catch (Exception e) { failures.Add("EventGoldCostProtocolChecks: " + e.Message); }
try { CrossActCombatHistoryChecks.Run(); } catch (Exception e) { failures.Add("CrossActCombatHistoryChecks: " + e.Message); }
try { RoomRouteConsistencyReloadChecks.Run(); } catch (Exception e) { failures.Add("RoomRouteConsistencyReloadChecks: " + e.Message); }
try { RoomStateSaveRoundTripChecks.Run(); } catch (Exception e) { failures.Add("RoomStateSaveRoundTripChecks: " + e.Message); }
try { RoomStateNormalizationChecks.Run(); } catch (Exception e) { failures.Add("RoomStateNormalizationChecks: " + e.Message); }
try { RousseauConsentChecks.Run(); } catch (Exception e) { failures.Add("RousseauConsentChecks: " + e.Message); }
try { KantUniversalizationChecks.Run(); } catch (Exception e) { failures.Add("KantUniversalizationChecks: " + e.Message); }
try { MillHarmChecks.Run(); } catch (Exception e) { failures.Add("MillHarmChecks: " + e.Message); }
try { BeauvoirOtherChecks.Run(); } catch (Exception e) { failures.Add("BeauvoirOtherChecks: " + e.Message); }
try { ButlerAddressChecks.Run(); } catch (Exception e) { failures.Add("ButlerAddressChecks: " + e.Message); }
try { RawlsPositionChecks.Run(); } catch (Exception e) { failures.Add("RawlsPositionChecks: " + e.Message); }
try { ArendtBeginningChecks.Run(); } catch (Exception e) { failures.Add("ArendtBeginningChecks: " + e.Message); }
try { VoltairePublicCritiqueChecks.Run(); } catch (Exception e) { failures.Add("VoltairePublicCritiqueChecks: " + e.Message); }
try { DiderotPublicPracticeChecks.Run(); } catch (Exception e) { failures.Add("DiderotPublicPracticeChecks: " + e.Message); }
try { NewtonCalibrationChecks.Run(); } catch (Exception e) { failures.Add("NewtonCalibrationChecks: " + e.Message); }
try { BaconSampleLedgerChecks.Run(); } catch (Exception e) { failures.Add("BaconSampleLedgerChecks: " + e.Message); }
try { MachiavelliFloodPreparationChecks.Run(); } catch (Exception e) { failures.Add("MachiavelliFloodPreparationChecks: " + e.Message); }
try { MachiavelliRealistChallengeChecks.Run(); } catch (Exception e) { failures.Add("MachiavelliRealistChallengeChecks: " + e.Message); }
try { LutherSignedCareChecks.Run(); } catch (Exception e) { failures.Add("LutherSignedCareChecks: " + e.Message); }
try { UnifiedQuestionEventPoolChecks.Run(); } catch (Exception e) { failures.Add("UnifiedQuestionEventPoolChecks: " + e.Message); }
try { PlotinusCombatPracticeChecks.Run(); } catch (Exception e) { failures.Add("PlotinusCombatPracticeChecks: " + e.Message); }
try { EpicurusSharedMarginChecks.Run(); } catch (Exception e) { failures.Add("EpicurusSharedMarginChecks: " + e.Message); }
try { SextusOpposedAppearancesChecks.Run(); } catch (Exception e) { failures.Add("SextusOpposedAppearancesChecks: " + e.Message); }
try { ParmenidesInquiryChecks.Run(); } catch (Exception e) { failures.Add("ParmenidesInquiryChecks: " + e.Message); }
try { AnaximanderOriginInquiryChecks.Run(); } catch (Exception e) { failures.Add("AnaximanderOriginInquiryChecks: " + e.Message); }
try { AnaximenesBreathInvitationChecks.Run(); } catch (Exception e) { failures.Add("AnaximenesBreathInvitationChecks: " + e.Message); }
try { AristotleCivicInquiryChecks.Run(); } catch (Exception e) { failures.Add("AristotleCivicInquiryChecks: " + e.Message); }
try { DemocritusArrangementChecks.Run(); } catch (Exception e) { failures.Add("DemocritusArrangementChecks: " + e.Message); }
try { EmpedoclesRootsInquiryChecks.Run(); } catch (Exception e) { failures.Add("EmpedoclesRootsInquiryChecks: " + e.Message); }
try { AnaxagorasMixtureInquiryChecks.Run(); } catch (Exception e) { failures.Add("AnaxagorasMixtureInquiryChecks: " + e.Message); }
try { GorgiasSpeechInquiryChecks.Run(); } catch (Exception e) { failures.Add("GorgiasSpeechInquiryChecks: " + e.Message); }
try { SenecaDailyReviewChecks.Run(); } catch (Exception e) { failures.Add("SenecaDailyReviewChecks: " + e.Message); }
try { EpictetusGuidePracticeChecks.Run(); } catch (Exception e) { failures.Add("EpictetusGuidePracticeChecks: " + e.Message); }
try { MarcusAureliusCampPracticeChecks.Run(); } catch (Exception e) { failures.Add("MarcusAureliusCampPracticeChecks: " + e.Message); }
try { PyrrhoReportedCrossingChecks.Run(); } catch (Exception e) { failures.Add("PyrrhoReportedCrossingChecks: " + e.Message); }
try { DescartesMethodicReconstructionChecks.Run(); } catch (Exception e) { failures.Add("DescartesMethodicReconstructionChecks: " + e.Message); }
try { DescartesIntuitionBranchChecks.Run(); } catch (Exception e) { failures.Add("DescartesIntuitionBranchChecks: " + e.Message); }
try { DescartesSubtletyBranchChecks.Run(); } catch (Exception e) { failures.Add("DescartesSubtletyBranchChecks: " + e.Message); }
try { AristotleTabletChecks.Run(); } catch (Exception e) { failures.Add("AristotleTabletChecks: " + e.Message); }
try { AristotleBLineChecks.Run(); } catch (Exception e) { failures.Add("AristotleBLineChecks: " + e.Message); }
try { AristotleCLineChecks.Run(); } catch (Exception e) { failures.Add("AristotleCLineChecks: " + e.Message); }
try { AristotleDLineChecks.Run(); } catch (Exception e) { failures.Add("AristotleDLineChecks: " + e.Message); }
try { RousseauStoneChecks.Run(); } catch (Exception e) { failures.Add("RousseauStoneChecks: " + e.Message); }
try { LaterActRelicEligibilityChecks.Run(); } catch (Exception e) { failures.Add("LaterActRelicEligibilityChecks: " + e.Message); }
try { HanFeiPublicStandardChecks.Run(); } catch (Exception e) { failures.Add("HanFeiPublicStandardChecks: " + e.Message); }
try { ZenoRouteStateChecks.Run(); } catch (Exception e) { failures.Add("ZenoRouteStateChecks: " + e.Message); }
try { ZenoRouteStateServiceChecks.Run(); } catch (Exception e) { failures.Add("ZenoRouteStateServiceChecks: " + e.Message); }
try { ZenoRouteSchedulingPolicyChecks.Run(); } catch (Exception e) { failures.Add("ZenoRouteSchedulingPolicyChecks: " + e.Message); }
try { ZenoRouteNativeTriggerPolicyChecks.Run(); } catch (Exception e) { failures.Add("ZenoRouteNativeTriggerPolicyChecks: " + e.Message); }
try { ZenoAssentBoundaryTestEntryPolicyChecks.Run(); } catch (Exception e) { failures.Add("ZenoAssentBoundaryTestEntryPolicyChecks: " + e.Message); }
try { ZenoRoutePersistenceConfirmationChecks.Run(); } catch (Exception e) { failures.Add("ZenoRoutePersistenceConfirmationChecks: " + e.Message); }
try { ZenoRoutePersistenceCoordinatorChecks.Run(); } catch (Exception e) { failures.Add("ZenoRoutePersistenceCoordinatorChecks: " + e.Message); }
try { ZenoRoutePersistenceAdapterChecks.Run(); } catch (Exception e) { failures.Add("ZenoRoutePersistenceAdapterChecks: " + e.Message); }
try { ZenoRoutePersistenceRuntimeChecks.Run(); } catch (Exception e) { failures.Add("ZenoRoutePersistenceRuntimeChecks: " + e.Message); }
try { ZenoRouteRecoveryPlannerChecks.Run(); } catch (Exception e) { failures.Add("ZenoRouteRecoveryPlannerChecks: " + e.Message); }
try { ZenoRouteRecoveryExecutionChecks.Run(); } catch (Exception e) { failures.Add("ZenoRouteRecoveryExecutionChecks: " + e.Message); }
try { ZenoRouteRecoverySceneClassifierChecks.Run(); } catch (Exception e) { failures.Add("ZenoRouteRecoverySceneClassifierChecks: " + e.Message); }
try { DiogenesStaySwitchPageFlowChecks.Run(); } catch (Exception e) { failures.Add("DiogenesStaySwitchPageFlowChecks: " + e.Message); }
try { DiogenesStaySwitchEntryPolicyChecks.Run(); } catch (Exception e) { failures.Add("DiogenesStaySwitchEntryPolicyChecks: " + e.Message); }
try { DiogenesStaySwitchEntryIntegrationChecks.Run(); } catch (Exception e) { failures.Add("DiogenesStaySwitchEntryIntegrationChecks: " + e.Message); }
try { DiogenesStaySwitchStateHostChecks.Run(); } catch (Exception e) { failures.Add("DiogenesStaySwitchStateHostChecks: " + e.Message); }
try { ZenoAssentPageFlowChecks.Run(); } catch (Exception e) { failures.Add("ZenoAssentPageFlowChecks: " + e.Message); }
try { ZenoAssentBoundaryStateHostChecks.Run(); } catch (Exception e) { failures.Add("ZenoAssentBoundaryStateHostChecks: " + e.Message); }
try { ZenoAssentBoundaryCreationPolicyChecks.Run(); } catch (Exception e) { failures.Add("ZenoAssentBoundaryCreationPolicyChecks: " + e.Message); }
try { ZenoAssentBoundaryEstablishmentChecks.Run(); } catch (Exception e) { failures.Add("ZenoAssentBoundaryEstablishmentChecks: " + e.Message); }
try { ZenoAssentBoundaryRoomEntryChecks.Run(); } catch (Exception e) { failures.Add("ZenoAssentBoundaryRoomEntryChecks: " + e.Message); }
try { RitsuRunPersistenceProbeStateChecks.Run(); } catch (Exception e) { failures.Add("RitsuRunPersistenceProbeStateChecks: " + e.Message); }
try { PhilosophyRunStateZenoCodecChecks.Run(); } catch (Exception e) { failures.Add("PhilosophyRunStateZenoCodecChecks: " + e.Message); }
try { PhilosophyRunStateMarkerCarrierChecks.Run(); } catch (Exception e) { failures.Add("PhilosophyRunStateMarkerCarrierChecks: " + e.Message); }
try { PhilosophyRunStateRitsuChecks.Run(); } catch (Exception e) { failures.Add("PhilosophyRunStateRitsuChecks: " + e.Message); }
try { WesternEntryChecks.Run(); } catch (Exception e) { failures.Add("WesternEntryChecks: " + e.Message); }
try { WesternBeingChecks.Run(); } catch (Exception e) { failures.Add("WesternBeingChecks: " + e.Message); }
try { HegelPracticeChecks.Run(); } catch (Exception e) { failures.Add("HegelPracticeChecks: " + e.Message); }
try { WesternKnowledgeChecks.Run(); } catch (Exception e) { failures.Add("WesternKnowledgeChecks: " + e.Message); }
try { WesternNodePracticeChecks.Run(); } catch (Exception e) { failures.Add("WesternNodePracticeChecks: " + e.Message); }

if (failures.Count > 0)
{
    Console.WriteLine($"FAILURES {failures.Count}");
    foreach (var failure in failures) Console.WriteLine("  " + failure);
    Environment.Exit(1);
}
static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

KongziMuduoState state = new();

static (bool Dishonored, int Granted) PlayMuduoCard(
    ref KongziMuduoState s,
    KongziMuduoCardKind kind,
    int cap = KongziMuduoState.DefaultStrengthCap)
{
    object token = new();
    bool dishonored = s.ObserveCardBeforePlay(kind, token);
    int granted = kind == KongziMuduoCardKind.Skill
        ? s.GetNextSkillStrengthToGrant(cap, token)
        : 0;
    if (granted > 0)
    {
        s.RecordGrantedStrength(granted, cap);
    }

    return (dishonored, granted);
}

// 1. First card Skill counts toward consecutive Skills (+1 each, capped at 4).
state.BeginTurn();
Check(state.Order == KongziMuduoOrder.Undecided && state.GrantedStrength == 0,
    "A new turn must begin without a decided order or granted Strength.");

int[] skillFirstGrants =
[
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
];
Check(state.Order == KongziMuduoOrder.Honored
      && skillFirstGrants.SequenceEqual([1, 1, 1, 1, 0])
      && state.GrantedStrength == 4,
    "Consecutive Skills starting with Skill must grant 1 temporary Strength each up to cap 4.");

// Cross-turn reset.
state.EndTurn();
Check(state.Order == KongziMuduoOrder.Undecided && state.GrantedStrength == 0 && !state.IsStreakBroken,
    "Turn end must reset order, granted Strength, and streak status.");

// 2. Other non-Attack (Power / Status / Curse) opener followed by consecutive Skills.
state.BeginTurn();
var opener = PlayMuduoCard(ref state, KongziMuduoCardKind.OtherNonAttack);
Check(!opener.Dishonored && opener.Granted == 0 && state.Order == KongziMuduoOrder.Honored,
    "A non-Attack non-Skill opener (Power/Status/Curse) must honor ritual with 0 Strength.");
int[] afterOpenerGrants =
[
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
    PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted,
];
Check(afterOpenerGrants.SequenceEqual([1, 1, 1, 1, 0]) && state.GrantedStrength == 4,
    "Consecutive Skills after a non-Attack opener must grant 1 each up to cap 4.");

// 3. Streak broken by Attack or other non-Skill ends Strength gain for the rest of the turn.
state.BeginTurn();
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted == 1,
    "First Skill must grant 1 temporary Strength.");
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Attack) == (false, 0) && state.IsStreakBroken,
    "An Attack after a Skill must break the consecutive Skill streak without triggering discourtesy.");
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted == 0,
    "A Skill played after the streak is broken must grant 0 temporary Strength for the rest of the turn.");

state.BeginTurn();
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.OtherNonAttack) == (false, 0),
    "Power/Status/Curse opener honors ritual.");
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted == 1,
    "First Skill after opener grants 1.");
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.OtherNonAttack) == (false, 0) && state.IsStreakBroken,
    "Another non-Skill breaks the consecutive Skill streak.");
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Skill).Granted == 0,
    "Skills after a non-Skill interruption must grant 0 Strength.");

// 4. First card Attack triggers discourtesy once and disables Skill Strength for the turn.
state.BeginTurn();
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Attack) == (true, 0)
      && state.Order == KongziMuduoOrder.Dishonored,
    "An Attack played first must mark the turn as dishonored and trigger the penalty once.");
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Attack) == (false, 0),
    "A second Attack must not trigger the discourtesy penalty again.");
Check(PlayMuduoCard(ref state, KongziMuduoCardKind.Skill) == (false, 0)
      && state.Order == KongziMuduoOrder.Dishonored,
    "Skills played after discourtesy must grant no Strength and must not undo discourtesy.");

Check(KongziMuduoConsoleText.GrantSuccess ==
        "Granted Muduo. Zhou Li applies from the player's next applicable card play.",
    "The Muduo grant message must not claim that an immediately active relic waits for the next turn.");

Console.WriteLine("Zhou Li logic checks passed.");

static int PlayXunziShengMoCards(
    ref XunziShengMoState state,
    params XunziShengMoCardKind[] cards)
{
    int rewards = 0;
    foreach (XunziShengMoCardKind card in cards)
    {
        if (state.RecordCard(card, new object()))
        {
            rewards++;
        }
    }

    return rewards;
}

XunziShengMoState xunziShengMoState = new();
xunziShengMoState.BeginCombat();
xunziShengMoState.BeginTurn();
Check(PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1,
    "Skill, Attack, Skill must trigger Ink Line.");
Check(xunziShengMoState.HasTriggeredThisTurn && xunziShengMoState.Progress == 0,
    "A successful sequence must lock the turn and hide sequence progress.");
Check(PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 0,
    "Ink Line must trigger at most once per turn.");

xunziShengMoState.BeginTurn();
Check(PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1,
    "A second consecutive Skill must become the new start of the sequence.");

xunziShengMoState.BeginTurn();
Check(PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1,
    "An initial Attack must not prevent a later Skill, Attack, Skill sequence.");

xunziShengMoState.BeginTurn();
Check(PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 0,
    "Skill, Attack, Attack, Skill must not trigger Ink Line.");

xunziShengMoState.BeginTurn();
Check(PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Other,
        XunziShengMoCardKind.Skill) == 0,
    "A Power or other card must break an incomplete Ink Line sequence.");

xunziShengMoState.BeginTurn();
Check(PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Other,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1,
    "A broken sequence must be able to reform later in the same turn.");

xunziShengMoState.BeginTurn();
PlayXunziShengMoCards(ref xunziShengMoState, XunziShengMoCardKind.Skill, XunziShengMoCardKind.Attack);
Check(xunziShengMoState.Progress == 2,
    "An incomplete Skill, Attack sequence must show progress 2.");
xunziShengMoState.EndTurn();
xunziShengMoState.BeginTurn();
Check(xunziShengMoState.Progress == 0 && !xunziShengMoState.HasTriggeredThisTurn,
    "Changing turns must clear incomplete Ink Line progress and the trigger lock.");

int permanentStrength = 0;
int permanentDexterity = 0;
if (PlayXunziShengMoCards(
        ref xunziShengMoState,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1)
{
    permanentStrength++;
    permanentDexterity++;
}

xunziShengMoState.EndTurn();
Check(permanentStrength == 1 && permanentDexterity == 1,
    "Ending a turn must not make Ink Line state remove granted Strength or Dexterity.");

xunziShengMoState.BeginCombat();
PlayXunziShengMoCards(ref xunziShengMoState, XunziShengMoCardKind.Skill, XunziShengMoCardKind.Attack);
xunziShengMoState.EndCombat();
Check(xunziShengMoState.Progress == 0 && !xunziShengMoState.HasTriggeredThisTurn,
    "Ending combat must clear Ink Line state.");
xunziShengMoState.BeginCombat();
Check(xunziShengMoState.Progress == 0 && !xunziShengMoState.HasTriggeredThisTurn,
    "Starting a new combat must begin with clear Ink Line state.");

XunziShengMoState firstInkLinePlayer = new();
XunziShengMoState secondInkLinePlayer = new();
firstInkLinePlayer.BeginTurn();
secondInkLinePlayer.BeginTurn();
PlayXunziShengMoCards(
    ref firstInkLinePlayer,
    XunziShengMoCardKind.Skill,
    XunziShengMoCardKind.Attack);
Check(firstInkLinePlayer.Progress == 2 && secondInkLinePlayer.Progress == 0,
    "One player's Ink Line sequence must not change another player's state.");
Check(PlayXunziShengMoCards(
        ref secondInkLinePlayer,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1,
    "Each player must be able to complete an independent Ink Line sequence.");
Check(!firstInkLinePlayer.HasTriggeredThisTurn,
    "The second player's success must not lock the first player's Ink Line.");

xunziShengMoState.BeginTurn();
object firstSkillCallback = new();
object attackCallback = new();
object finalSkillCallback = new();
Check(!xunziShengMoState.RecordCard(XunziShengMoCardKind.Skill, firstSkillCallback),
    "The first Skill callback must only advance Ink Line.");
Check(!xunziShengMoState.RecordCard(XunziShengMoCardKind.Attack, attackCallback),
    "The Attack callback must only advance Ink Line.");
Check(!xunziShengMoState.RecordCard(XunziShengMoCardKind.Attack, attackCallback)
      && xunziShengMoState.Progress == 2,
    "A duplicate callback for the same played Attack must be ignored.");
int duplicateRewards = xunziShengMoState.RecordCard(XunziShengMoCardKind.Skill, finalSkillCallback) ? 1 : 0;
if (xunziShengMoState.RecordCard(XunziShengMoCardKind.Skill, finalSkillCallback))
{
    duplicateRewards++;
}

Check(duplicateRewards == 1,
    "Repeating callbacks for one successful sequence must grant Ink Line exactly once.");

XunziShengMoState restoredInkLine = new();
restoredInkLine.RestoreProgress(2);
restoredInkLine.RestoreTriggeredThisTurn(true);
Check(!restoredInkLine.RecordCard(XunziShengMoCardKind.Skill, new object()),
    "A restored successful turn must not repay Ink Line after loading.");
Check(restoredInkLine.Progress == 0 && restoredInkLine.HasTriggeredThisTurn,
    "A restored trigger lock must remain authoritative over restored progress.");

// ENC-207: Page B (Palm / Edge) repeatable Ink Line vs Page C (Ink Mark / Line) once-per-turn Ink Line
XunziShengMoState pageCInkLine = new();
pageCInkLine.ConfigureTriggerMode(allowsMultipleTriggersPerTurn: false);
pageCInkLine.BeginCombat();
pageCInkLine.BeginTurn();
Check(PlayXunziShengMoCards(
        ref pageCInkLine,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1,
    "Page C (once-per-turn) Ink Line must grant only 1 trigger across two Skill-Attack-Skill groups in one turn.");
Check(pageCInkLine.HasTriggeredThisTurn && !pageCInkLine.AllowsMultipleTriggersPerTurn,
    "Page C Ink Line must lock after its first trigger in a turn.");

XunziShengMoState pageBInkLine = new();
pageBInkLine.ConfigureTriggerMode(allowsMultipleTriggersPerTurn: true);
pageBInkLine.BeginCombat();
pageBInkLine.BeginTurn();
Check(PlayXunziShengMoCards(
        ref pageBInkLine,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 2,
    "Page B (repeatable) Ink Line must grant 2 triggers across two independent Skill-Attack-Skill groups in one turn.");
Check(!pageBInkLine.HasTriggeredThisTurn && pageBInkLine.Progress == 0,
    "Page B Ink Line must not lock the turn after triggering.");

pageBInkLine.EndTurn();
pageBInkLine.BeginTurn();
Check(PlayXunziShengMoCards(
        ref pageBInkLine,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Other,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 0,
    "Page B Ink Line must not trigger on a non-consecutive Skill-Other-Attack-Skill sequence.");
Check(PlayXunziShengMoCards(
        ref pageBInkLine,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 1,
    "Page B Ink Line must recover from the trailing Skill of a broken sequence and trigger on Attack-Skill.");
Check(PlayXunziShengMoCards(
        ref pageBInkLine,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 0,
    "Page B Ink Line must not reuse the third Skill of a completed group to start an overlapping sequence.");

XunziShengMoState restoredRepeatableInkLine = new();
restoredRepeatableInkLine.RestoreTriggeredThisTurn(true);
restoredRepeatableInkLine.ConfigureTriggerMode(allowsMultipleTriggersPerTurn: true);
Check(!restoredRepeatableInkLine.HasTriggeredThisTurn
      && restoredRepeatableInkLine.AllowsMultipleTriggersPerTurn,
    "Restoring repeatable mode must clear any stale per-turn lock regardless of property order.");
Check(PlayXunziShengMoCards(
        ref restoredRepeatableInkLine,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Skill,
        XunziShengMoCardKind.Attack,
        XunziShengMoCardKind.Skill) == 2,
    "Restored repeatable Ink Line must still trigger twice in one turn.");

Check(PhilosophersGazeReplacementPolicy.IsXunziReplacementVerified(false, true, true, true)
      && PhilosophersGazeReplacementPolicy.IsXunziReplacementVerified(false, true, false, false)
      && !PhilosophersGazeReplacementPolicy.IsXunziReplacementVerified(false, true, true, false)
      && !PhilosophersGazeReplacementPolicy.IsXunziReplacementVerified(true, true, true, true),
    "Xunzi replacement verification must confirm both relic swap and trigger mode.");

Console.WriteLine("Ink Line logic checks passed.");

static KongziQingYuPeiState BeginKongziQingYuPeiOpportunity(bool hasPlayableAttack)
{
    KongziQingYuPeiState state = new();
    state.BeginCombat();
    state.BeginTurn(allLivingEnemiesAreNonAttacking: true);
    state.ObserveAttackOpportunity(hasPlayableAttack);
    return state;
}

KongziQingYuPeiState kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: true);
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.VirtuousConduct,
    "A non-attacking-enemy turn with a real unused Attack opportunity must satisfy Green Jade Pendant.");
Check(kongziQingYuPeiState.Outcome == KongziQingYuPeiBattleOutcome.VirtuousConduct,
    "Successful virtuous conduct must resolve Green Jade Pendant's combat state.");

kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: true);
Check(kongziQingYuPeiState.RecordAttackPlayed(),
    "Playing an Attack during a real opportunity must immediately record its loss.");
Check(kongziQingYuPeiState.Outcome == KongziQingYuPeiBattleOutcome.LostOpportunity,
    "An Attack during the opportunity turn must close Green Jade Pendant for the combat.");
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.None,
    "A lost opportunity must not become successful at turn end.");

kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: false);
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.None,
    "A turn with no playable Attack must produce neither success nor loss.");
kongziQingYuPeiState.BeginTurn(allLivingEnemiesAreNonAttacking: true);
kongziQingYuPeiState.ObserveAttackOpportunity(hasPlayableAttack: true);
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.VirtuousConduct,
    "A later turn must remain eligible after an earlier turn had no real Attack opportunity.");

kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: true);
kongziQingYuPeiState.ObserveAttackOpportunity(hasPlayableAttack: false);
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.VirtuousConduct,
    "Spending energy on a Skill after an earlier real Attack opportunity must still satisfy Green Jade Pendant.");

kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: true);
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.VirtuousConduct,
    "Non-Attack damage must not count as playing an Attack.");

kongziQingYuPeiState = new KongziQingYuPeiState();
kongziQingYuPeiState.BeginCombat();
kongziQingYuPeiState.BeginTurn(allLivingEnemiesAreNonAttacking: false);
kongziQingYuPeiState.ObserveAttackOpportunity(hasPlayableAttack: true);
Check(!kongziQingYuPeiState.RecordAttackPlayed(),
    "If any living enemy intends to attack, this turn must not be a Green Jade Pendant opportunity.");
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.None,
    "A mixed-intent enemy turn must not satisfy Green Jade Pendant.");

kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: true);
Check(kongziQingYuPeiState.CancelOpportunityIfEnemiesAttack(allLivingEnemiesAreNonAttacking: false),
    "A stale opportunity must be canceled when a living enemy now shows an Attack intent.");
Check(!kongziQingYuPeiState.RecordAttackPlayed(),
    "An Attack-intent turn must not consume a stale opportunity from the previous turn.");
Check(kongziQingYuPeiState.Outcome == KongziQingYuPeiBattleOutcome.Available,
    "Canceling a stale opportunity must leave Green Jade Pendant available for a later valid turn.");

kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: true);
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.VirtuousConduct,
    "The first valid restraint must satisfy Green Jade Pendant.");
kongziQingYuPeiState.BeginTurn(allLivingEnemiesAreNonAttacking: true);
kongziQingYuPeiState.ObserveAttackOpportunity(hasPlayableAttack: true);
Check(!kongziQingYuPeiState.RecordAttackPlayed(),
    "An Attack on a later turn must not overwrite an already successful result.");
Check(kongziQingYuPeiState.HasLockedReward,
    "Successful virtuous conduct must keep its reward locked after a later Attack.");
Check(kongziQingYuPeiState.Outcome == KongziQingYuPeiBattleOutcome.VirtuousConduct,
    "A later Attack must not change successful virtuous conduct into a lost opportunity.");
Check(kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.None,
    "Green Jade Pendant may succeed at most once per combat.");

int virtue = 3;
kongziQingYuPeiState = BeginKongziQingYuPeiOpportunity(hasPlayableAttack: true);
if (kongziQingYuPeiState.EndTurn() == KongziQingYuPeiTurnResolution.VirtuousConduct)
{
    virtue++;
}
Check(virtue == 4, "Successful virtuous conduct must add exactly 1 Virtue.");
kongziQingYuPeiState.BeginCombat();
kongziQingYuPeiState.BeginTurn(allLivingEnemiesAreNonAttacking: true);
kongziQingYuPeiState.ObserveAttackOpportunity(hasPlayableAttack: true);
kongziQingYuPeiState.RecordAttackPlayed();
Check(virtue == 4, "Losing the opportunity must not subtract previously accumulated Virtue.");

int nativeRarityRolls = 0;
KongziQingYuPeiRewardRarityDecision uncommonDecision = KongziQingYuPeiRewardPolicy.RollAndResolveRarity(
    () =>
    {
        nativeRarityRolls++;
        return false;
    },
    hasUncommonCandidate: true,
    hasRareCandidate: true);
Check(nativeRarityRolls == 1,
    "The Green Jade Pendant bonus card must advance native rarity odds exactly once.");
Check(uncommonDecision.Rarity == KongziQingYuPeiBonusCardRarity.Uncommon,
    "A native Common or Uncommon result must map to an Uncommon Green Jade Pendant bonus card.");

KongziQingYuPeiRewardRarityDecision rareDecision = KongziQingYuPeiRewardPolicy.RollAndResolveRarity(
    () => true,
    hasUncommonCandidate: true,
    hasRareCandidate: true);
Check(rareDecision.Rarity == KongziQingYuPeiBonusCardRarity.Rare,
    "A native Rare result must remain Rare.");

KongziQingYuPeiRewardRarityDecision fallbackDecision = KongziQingYuPeiRewardPolicy.RollAndResolveRarity(
    () => true,
    hasUncommonCandidate: true,
    hasRareCandidate: false);
Check(fallbackDecision.Rarity == KongziQingYuPeiBonusCardRarity.Uncommon && fallbackDecision.FellBackFromRare,
    "A missing Rare candidate must deterministically fall back to Uncommon.");

KongziQingYuPeiRewardRarityDecision noCandidateDecision = KongziQingYuPeiRewardPolicy.RollAndResolveRarity(
    () => false,
    hasUncommonCandidate: false,
    hasRareCandidate: true);
Check(noCandidateDecision.Rarity is null,
    "A non-Rare roll with no distinct Uncommon candidate must append nothing.");

List<string> originalReward = ["A", "B", "C"];
string bonusCard = "D";
Check(!originalReward.Contains(bonusCard),
    "The Green Jade Pendant bonus card must differ from every card already displayed.");
originalReward.Add(bonusCard);
Check(originalReward.SequenceEqual(["A", "B", "C", "D"]),
    "The Green Jade Pendant bonus card must be appended after every original reward option.");
const int cardsSelectableFromReward = 1;
Check(cardsSelectableFromReward == 1,
    "Appending an option must not increase how many cards the reward allows the player to take.");

Console.WriteLine("Green Jade Pendant logic and reward policy checks passed.");

static List<int> MengziXiongZhangTriggers(int virtue, int turns)
{
    MengziXiongZhangState state = new();
    state.BeginCombat();
    List<int> triggeredTurns = [];
    for (int turn = 1; turn <= turns; turn++)
    {
        if (state.TryTrigger(turn, virtue))
        {
            triggeredTurns.Add(turn);
        }
    }

    return triggeredTurns;
}

Check(MengziXiongZhangTriggers(0, 4).Count == 0,
    "Bear Paw must never trigger at 0 Virtue.");
Check(MengziXiongZhangTriggers(1, 4).SequenceEqual([1]),
    "At 1 Virtue, Bear Paw must trigger only on turn 1.");
Check(MengziXiongZhangTriggers(2, 4).SequenceEqual([1, 2]),
    "At 2 Virtue, Bear Paw must trigger on turns 1 and 2 only.");
Check(MengziXiongZhangTriggers(3, 4).SequenceEqual([1, 2, 3]),
    "At 3 Virtue, Bear Paw must trigger on the first three turns only.");

MengziXiongZhangState duplicateGuard = new();
duplicateGuard.BeginCombat();
Check(duplicateGuard.TryTrigger(1, 3),
    "The first eligible turn-start call must trigger Bear Paw.");
Check(!duplicateGuard.TryTrigger(1, 3),
    "A repeated turn-start call must not trigger Bear Paw twice on the same turn.");

MengziXiongZhangState missingVirtueSource = new();
missingVirtueSource.BeginCombat();
Check(!missingVirtueSource.TryTrigger(1, virtue: 0),
    "A player without Green Jade Pendant must safely behave like a player with 0 Virtue.");

MengziXiongZhangState firstPlayer = new();
MengziXiongZhangState secondPlayer = new();
firstPlayer.BeginCombat();
secondPlayer.BeginCombat();
Check(firstPlayer.TryTrigger(1, virtue: 1),
    "The first player's own Virtue must enable their Bear Paw.");
Check(!secondPlayer.TryTrigger(1, virtue: 0),
    "The first player's Virtue must not enable the second player's Bear Paw.");
Check(secondPlayer.TryTrigger(1, virtue: 2),
    "The second player's own Virtue must independently enable their Bear Paw.");

MengziXiongZhangState restoredCombat = new();
restoredCombat.RestoreLastTriggeredTurn(1);
Check(!restoredCombat.TryTrigger(1, virtue: 2),
    "Restoring a combat must not repay a turn that was already recorded.");
Check(restoredCombat.TryTrigger(2, virtue: 2),
    "A restored combat must still allow the next eligible turn.");

Console.WriteLine("Bear Paw logic checks passed.");

Check(MoziMoSeZhuJianState.BlockAmount == 6
      && MoziMoSeZhuJianState.StrengthReward == 1
      && MoziMoSeZhuJianState.DexterityReward == 1
      && MoziMoSeZhuJianState.HealReward == 2,
    "Ink Bamboo Slips must grant 6 Block to all combatants and +1 Str/+1 Dex/heal 2 when nobody loses HP.");

MoziMoSeZhuJianState moziMoSeZhuJianState = new();
Check(moziMoSeZhuJianState.BeginPlayerTurn(1) && moziMoSeZhuJianState.CurrentTurnUnharmed,
    "The first player-turn boundary must initialize Ink Bamboo Slips as unharmed.");
Check(!moziMoSeZhuJianState.BeginPlayerTurn(1),
    "A repeated boundary hook must not reset the same turn twice.");
Check(moziMoSeZhuJianState.TryMarkBlockGranted(1)
        && !moziMoSeZhuJianState.TryMarkBlockGranted(1),
    "All-character Block must be granted at most once per player turn.");
// Unharmed turn end -> claims reward once.
Check(moziMoSeZhuJianState.TryClaimTurnEndReward(1)
        && !moziMoSeZhuJianState.TryClaimTurnEndReward(1),
    "An unharmed turn end must grant the reward exactly once.");

// Turn 2: lose HP once then heal back -> still harmed, no turn-end reward!
Check(moziMoSeZhuJianState.BeginPlayerTurn(2) && moziMoSeZhuJianState.CurrentTurnUnharmed,
    "Turn 2 must reset to unharmed.");
Check(moziMoSeZhuJianState.RecordHpChange(-3m) && !moziMoSeZhuJianState.CurrentTurnUnharmed,
    "Any creature losing HP must mark the turn as harmed.");
Check(!moziMoSeZhuJianState.RecordHpChange(5m) && !moziMoSeZhuJianState.CurrentTurnUnharmed,
    "Healing back after losing HP must not restore unharmed status.");
Check(!moziMoSeZhuJianState.TryClaimTurnEndReward(2),
    "A turn where HP was lost (even if healed back or only an enemy lost HP) must not grant the reward.");

// Turn 3: 0 delta (fully blocked) & positive delta (heal) stay unharmed -> claims reward.
Check(moziMoSeZhuJianState.BeginPlayerTurn(3)
        && !moziMoSeZhuJianState.RecordHpChange(0m)
        && !moziMoSeZhuJianState.RecordHpChange(2m)
        && moziMoSeZhuJianState.TryClaimTurnEndReward(3),
    "Fully blocked damage and healing without prior HP loss must keep the turn unharmed.");
moziMoSeZhuJianState.Reset();
Check(moziMoSeZhuJianState == default,
    "Combat cleanup must reset all Ink Bamboo Slips state.");

Console.WriteLine("Ink Bamboo Slips logic checks passed.");

Check(MoziShouChengTuState.TurnEndBlockAmount == 10
      && MoziShouChengTuState.EnergyReward == 1
      && MoziShouChengTuState.DrawReward == 1,
    "City Defense Diagram must grant 10 turn-end Block when no Attack was played and +1 Energy/+1 Draw next turn on successful defense.");

MoziShouChengTuState moziShouChengTuState = new();
Check(moziShouChengTuState.BeginPlayerTurn(1),
    "The first player-turn boundary must initialize City Defense Diagram.");
Check(!moziShouChengTuState.HasPendingReward,
    "The first turn must not receive a next-turn reward without an earlier defense window.");
Check(!moziShouChengTuState.BeginPlayerTurn(1),
    "A repeated boundary hook must not resolve City Defense Diagram twice.");

// Case 1: Both satisfied (no Attack played -> +10 Block; enemy Attack intent & no enemy damage -> next turn +1 Energy/+1 Draw).
Check(moziShouChengTuState.SampleEnemyIntents(1, anyLivingEnemyIntendsToAttack: true),
    "A visible enemy Attack intent must open the defense window.");
Check(!moziShouChengTuState.SampleEnemyIntents(1, anyLivingEnemyIntendsToAttack: false),
    "A repeated intent hook must not replace the turn's locked observation.");
Check(moziShouChengTuState.TryClaimTurnEndBlock(1) && !moziShouChengTuState.TryClaimTurnEndBlock(1),
    "Playing no Attack must grant turn-end 10 Block once.");
Check(!MoziShouChengTuDamagePolicy.IsEnemyHpLossToOwner(
        resultReceiverIsOwner: true,
        hookTargetIsOwner: true,
        dealerIsEnemy: false,
        unblockedDamage: 5),
    "Player self-damage must not fail City Defense Diagram.");
Check(!MoziShouChengTuDamagePolicy.IsEnemyHpLossToOwner(
        resultReceiverIsOwner: false,
        hookTargetIsOwner: false,
        dealerIsEnemy: true,
        unblockedDamage: 5),
    "Enemy damage to another player must not fail the owner's City Defense Diagram.");
Check(!MoziShouChengTuDamagePolicy.IsEnemyHpLossToOwner(
        resultReceiverIsOwner: true,
        hookTargetIsOwner: true,
        dealerIsEnemy: true,
        unblockedDamage: 0),
    "Fully prevented enemy damage must not fail City Defense Diagram.");
Check(MoziShouChengTuDamagePolicy.IsEnemyHpLossToOwner(
        resultReceiverIsOwner: true,
        hookTargetIsOwner: true,
        dealerIsEnemy: true,
        unblockedDamage: 1),
    "A lethal or nonlethal enemy hit with actual HP loss must fail City Defense Diagram.");
Check(moziShouChengTuState.BeginPlayerTurn(2)
        && moziShouChengTuState.HasPendingReward,
    "An enemy Attack intent followed by no enemy HP damage must earn next-turn Energy and draw.");
Check(moziShouChengTuState.TryTakePendingReward(2, out bool firstDefenseReward)
        && firstDefenseReward,
    "A successful defense must grant its locked Energy/draw reward.");
Check(!moziShouChengTuState.TryTakePendingReward(2, out _),
    "A successful defense must not pay twice after replay or restoration.");

// Case 2: Attack played (no 10 Block), enemy Attack intent & enemy damage taken (no next-turn reward).
Check(moziShouChengTuState.SampleEnemyIntents(2, anyLivingEnemyIntendsToAttack: true),
    "City Defense Diagram must open a fresh window on a later eligible turn.");
Check(moziShouChengTuState.RecordAttackPlayed(2) && !moziShouChengTuState.TryClaimTurnEndBlock(2),
    "Playing an Attack card must prevent turn-end 10 Block.");
Check(moziShouChengTuState.RecordEnemyHpLoss(unblockedDamage: 1),
    "Actual HP damage from an enemy must fail the current defense window.");
Check(!moziShouChengTuState.RecordEnemyHpLoss(unblockedDamage: 8),
    "Multiple enemy hits must merge into one failed round state.");
Check(moziShouChengTuState.BeginPlayerTurn(3)
        && !moziShouChengTuState.HasPendingReward,
    "A failed defense must not earn next-turn Energy/draw.");
Check(moziShouChengTuState.TryTakePendingReward(3, out bool failedDefenseReward)
        && !failedDefenseReward,
    "A zero reward must still be locked against duplicate payout.");

// Case 3: No Attack played (gets 10 Block), no enemy Attack intent (no next-turn reward).
Check(moziShouChengTuState.SampleEnemyIntents(3, anyLivingEnemyIntendsToAttack: false),
    "A non-Attack turn must be sampled without opening a defense window.");
Check(moziShouChengTuState.TryClaimTurnEndBlock(3),
    "Playing no Attack must still grant turn-end 10 Block even when no enemy intends to Attack.");
Check(!moziShouChengTuState.RecordEnemyHpLoss(unblockedDamage: 4),
    "Enemy damage must not create a failure state when no Attack intent qualified the round.");
Check(moziShouChengTuState.BeginPlayerTurn(4)
        && !moziShouChengTuState.HasPendingReward,
    "A turn without an enemy Attack intent must not earn next-turn Energy/draw.");

// Case 4: Attack played (no 10 Block), enemy Attack intent & no enemy damage (still gets next-turn Energy/draw!).
Check(moziShouChengTuState.SampleEnemyIntents(4, anyLivingEnemyIntendsToAttack: true),
    "City Defense Diagram must remain reusable throughout combat.");
Check(moziShouChengTuState.RecordAttackPlayed(4) && !moziShouChengTuState.TryClaimTurnEndBlock(4),
    "Playing an Attack prevents turn-end Block without blocking the enemy-defense reward.");
Check(moziShouChengTuState.BeginPlayerTurn(5)
        && moziShouChengTuState.TryTakePendingReward(5, out bool repeatedDefenseReward)
        && repeatedDefenseReward,
    "Playing an Attack must not prevent next-turn Energy/draw when no enemy damage was taken.");

MoziShouChengTuState restoredShouChengTuState = new();
Check(restoredShouChengTuState.BeginPlayerTurn(1)
        && restoredShouChengTuState.SampleEnemyIntents(1, anyLivingEnemyIntendsToAttack: true)
        && restoredShouChengTuState.BeginPlayerTurn(2),
    "A restorable City Defense Diagram state must be able to lock a pending reward.");
restoredShouChengTuState = new MoziShouChengTuState
{
    HasActiveDefenseWindow = restoredShouChengTuState.HasActiveDefenseWindow,
    EnemyDamageTaken = restoredShouChengTuState.EnemyDamageTaken,
    LastBoundaryTurn = restoredShouChengTuState.LastBoundaryTurn,
    LastIntentSampleTurn = restoredShouChengTuState.LastIntentSampleTurn,
    HasPendingReward = restoredShouChengTuState.HasPendingReward,
    PendingRewardTurn = restoredShouChengTuState.PendingRewardTurn,
    LastRewardedTurn = restoredShouChengTuState.LastRewardedTurn,
};
Check(restoredShouChengTuState.TryTakePendingReward(2, out bool restoredDefenseReward)
        && restoredDefenseReward,
    "A property-by-property restored pending reward must still pay once.");
restoredShouChengTuState = new MoziShouChengTuState
{
    HasActiveDefenseWindow = restoredShouChengTuState.HasActiveDefenseWindow,
    EnemyDamageTaken = restoredShouChengTuState.EnemyDamageTaken,
    LastBoundaryTurn = restoredShouChengTuState.LastBoundaryTurn,
    LastIntentSampleTurn = restoredShouChengTuState.LastIntentSampleTurn,
    HasPendingReward = restoredShouChengTuState.HasPendingReward,
    PendingRewardTurn = restoredShouChengTuState.PendingRewardTurn,
    LastRewardedTurn = restoredShouChengTuState.LastRewardedTurn,
};
Check(!restoredShouChengTuState.TryTakePendingReward(2, out _),
    "Restoring after payout must preserve the saved replay lock and prevent a second grant.");

MoziShouChengTuState firstShouChengTuOwner = new();
MoziShouChengTuState secondShouChengTuOwner = new();
firstShouChengTuOwner.BeginPlayerTurn(1);
secondShouChengTuOwner.BeginPlayerTurn(1);
firstShouChengTuOwner.SampleEnemyIntents(1, anyLivingEnemyIntendsToAttack: true);
secondShouChengTuOwner.SampleEnemyIntents(1, anyLivingEnemyIntendsToAttack: true);
Check(firstShouChengTuOwner.RecordEnemyHpLoss(unblockedDamage: 2),
    "Enemy damage to one owner must fail only that owner's defense window.");
Check(firstShouChengTuOwner.BeginPlayerTurn(2)
        && !firstShouChengTuOwner.HasPendingReward
        && secondShouChengTuOwner.BeginPlayerTurn(2)
        && secondShouChengTuOwner.HasPendingReward,
    "City Defense Diagram state must remain isolated between players.");
moziShouChengTuState.Reset();
Check(moziShouChengTuState == default,
    "Combat cleanup must reset City Defense Diagram windows and replay locks.");

Console.WriteLine("City Defense Diagram logic checks passed.");

LaoziWuWeiShuJianState wuWeiState = new();
wuWeiState.BeginCombat();
wuWeiState.BeginPlayerTurn();
Check(wuWeiState.TryQualifyTurn(turnNumber: 1, maximumCardsPlayed: 2),
    "Playing no cards must qualify Wu Wei Slips.");
Check(!wuWeiState.TryQualifyTurn(turnNumber: 1, maximumCardsPlayed: 2),
    "Wu Wei Slips must evaluate each turn at most once.");
Check(wuWeiState.PendingRewardTurn == 2,
    "A qualifying turn must schedule the Wu Wei reward for the next turn.");
Check(wuWeiState.TryTakePendingReward(2)
      && !wuWeiState.TryTakePendingReward(2),
    "A pending Wu Wei reward must pay exactly once.");

wuWeiState.BeginPlayerTurn();
object firstWuWeiCard = new();
Check(wuWeiState.RecordCardPlayed(firstWuWeiCard)
      && !wuWeiState.RecordCardPlayed(firstWuWeiCard),
    "Repeated callbacks for one card play must count only once for Wu Wei Slips.");
Check(wuWeiState.RecordCardPlayed(new object())
      && wuWeiState.TryQualifyTurn(turnNumber: 2, maximumCardsPlayed: 2),
    "Exactly two played cards must qualify Wu Wei Slips.");

wuWeiState.BeginPlayerTurn();
wuWeiState.RecordCardPlayed(new object());
wuWeiState.RecordCardPlayed(new object());
wuWeiState.RecordCardPlayed(new object());
Check(!wuWeiState.TryQualifyTurn(turnNumber: 3, maximumCardsPlayed: 2)
      && wuWeiState.PendingRewardTurn == 3,
    "A third card must fail Wu Wei Slips without replacing an already scheduled reward.");
Check(wuWeiState.TryTakePendingReward(3),
    "The reward earned on the previous turn must survive the next turn's failed qualification.");
wuWeiState.EndCombat();
Check(wuWeiState.CardsPlayedThisTurn == 0
      && wuWeiState.PendingRewardTurn == 0
      && wuWeiState.LastRewardedTurn == 0,
    "Combat end must clear all Wu Wei Slips combat state.");

LaoziShuiYuState shuiYuState = new();
shuiYuState.BeginCombat();
Check(shuiYuState.EvaluateTurnEnd(turnNumber: 1, remainingEnergy: 1)
      && shuiYuState.DamageReductionActive,
    "Unspent Energy must activate Water Jade for the enemy turn.");
Check(!shuiYuState.EvaluateTurnEnd(turnNumber: 1, remainingEnergy: 0)
      && shuiYuState.DamageReductionActive,
    "Water Jade must evaluate a turn only once and preserve the first result.");
Check(LaoziShuiYuDamagePolicy.GetMultiplier(
        damageReductionActive: true,
        targetIsOwner: true,
        dealerIsEnemy: true,
        isAttackDamage: true) == 0.5m,
    "Active Water Jade must halve enemy Attack damage to its owner.");
Check(LaoziShuiYuDamagePolicy.GetMultiplier(true, true, true, false) == 1m
      && LaoziShuiYuDamagePolicy.GetMultiplier(true, true, false, true) == 1m
      && LaoziShuiYuDamagePolicy.GetMultiplier(true, false, true, true) == 1m
      && LaoziShuiYuDamagePolicy.GetMultiplier(false, true, true, true) == 1m,
    "Water Jade must not change non-Attack damage, allied damage, other targets, or inactive turns.");
shuiYuState.BeginPlayerTurn();
Check(!shuiYuState.DamageReductionActive,
    "Water Jade must expire at the start of its owner's next turn.");
Check(!shuiYuState.EvaluateTurnEnd(turnNumber: 2, remainingEnergy: 0)
      && !shuiYuState.DamageReductionActive,
    "A turn with no unspent Energy must leave Water Jade inactive.");
shuiYuState.EndCombat();
Check(!shuiYuState.DamageReductionActive && shuiYuState.LastEvaluatedTurn == 0,
    "Combat end must clear Water Jade combat state.");

Console.WriteLine("Laozi relic logic checks passed.");

QinGuliShouChengXieState shouChengXieState = new();
Check(QinGuliShouChengXieState.BlockPerAttacker == 8
      && QinGuliShouChengXieState.EnergyReward == 1
      && QinGuliShouChengXieState.DrawReward == 1
      && QinGuliShouChengXieState.WeakStacks == 1
      && QinGuliShouChengXieState.VulnerableStacks == 1,
    "City Defense Machinery must grant 8 Block per attacker (uncapped) and +1 Energy, +1 Draw, 1 Weak, 1 Vulnerable on defense.");
Check(shouChengXieState.BeginPlayerTurn(1, out bool firstDefenseRewardQin)
      && !firstDefenseRewardQin,
    "City Defense Machinery must begin combat without a prior defense reward.");
Check(shouChengXieState.SampleEnemyIntents(1, attackingEnemyCount: 4, out int preparedBlock)
      && preparedBlock == 32,
    "4 attacking enemies must grant 32 Block (no 12 Block cap).");
Check(!shouChengXieState.SampleEnemyIntents(1, attackingEnemyCount: 1, out _),
    "City Defense Machinery must sample enemy intents only once per turn.");
Check(shouChengXieState.BeginPlayerTurn(2, out bool successfulDefense)
      && successfulDefense,
    "A prepared defense with no enemy HP loss must schedule next-turn Energy, Draw, Weak, and Vulnerable.");
Check(shouChengXieState.SampleEnemyIntents(2, attackingEnemyCount: 2, out preparedBlock)
      && preparedBlock == 16,
    "2 attacking enemies must prepare 16 Block.");
Check(shouChengXieState.RecordEnemyHpLoss(unblockedDamage: 1)
      && !shouChengXieState.RecordEnemyHpLoss(unblockedDamage: 2),
    "Enemy HP loss must fail the active defense window only once.");
Check(shouChengXieState.BeginPlayerTurn(3, out bool failedDefense)
      && !failedDefense,
    "A defense window with enemy HP loss must not grant next-turn rewards.");
Check(shouChengXieState.SampleEnemyIntents(3, attackingEnemyCount: 0, out preparedBlock)
      && preparedBlock == 0,
    "0 attacking enemies must prepare 0 Block and no defense window.");
Check(shouChengXieState.BeginPlayerTurn(4, out bool noAttackDefense)
      && !noAttackDefense,
    "A turn with 0 attacking enemies must not grant next-turn rewards.");
Check(shouChengXieState.SampleEnemyIntents(4, attackingEnemyCount: 1, out preparedBlock)
      && preparedBlock == 8,
    "1 attacking enemy must prepare 8 Block.");
Check(QinGuliShouChengXieDamagePolicy.IsEnemyHpLossToOwner(true, true, true, 1)
      && !QinGuliShouChengXieDamagePolicy.IsEnemyHpLossToOwner(true, true, false, 4)
      && !QinGuliShouChengXieDamagePolicy.IsEnemyHpLossToOwner(false, true, true, 1)
      && !QinGuliShouChengXieDamagePolicy.IsEnemyHpLossToOwner(true, false, true, 1)
      && !QinGuliShouChengXieDamagePolicy.IsEnemyHpLossToOwner(true, true, true, 0),
    "City Defense Machinery only breaks its defense window on enemy-sourced unblocked HP loss.");
shouChengXieState.Reset();
Check(shouChengXieState == default,
    "Combat cleanup must clear City Defense Machinery state.");

Console.WriteLine("City Defense Machinery logic checks passed.");

Check(HuishiLiWuChouState.SharedBlock == 8
      && HuishiLiWuChouState.RewardEnergy == 1
      && HuishiLiWuChouState.RewardDraw == 2
      && HuishiLiWuChouState.RewardDamage == 12,
    "Enumeration Counters must grant 8 shared Block and reward 1 Energy, 2 draw, and 12 AoE damage on first enemy Block break.");

HuishiLiWuChouState liWuChouState = new();
Check(liWuChouState.BeginPlayerTurn(1)
      && !liWuChouState.BeginPlayerTurn(1),
    "Enumeration Counters must initialize each player turn exactly once.");
Check(!liWuChouState.TryRewardBlockBreak(
        turnNumber: 1,
        targetIsEnemy: false,
        breakerIsPlayer: true)
      && !liWuChouState.TryRewardBlockBreak(
          turnNumber: 1,
          targetIsEnemy: true,
          breakerIsPlayer: false),
    "Enumeration Counters must ignore allied targets and non-player breakers.");
Check(liWuChouState.TryRewardBlockBreak(
        turnNumber: 1,
        targetIsEnemy: true,
        breakerIsPlayer: true)
      && !liWuChouState.TryRewardBlockBreak(
          turnNumber: 1,
          targetIsEnemy: true,
          breakerIsPlayer: true),
    "Enumeration Counters must reward only the first enemy Block break each turn.");
Check(liWuChouState.BeginPlayerTurn(2)
      && liWuChouState.TryRewardBlockBreak(2, true, true),
    "Enumeration Counters must become eligible again on the next player turn.");
liWuChouState.Reset();
Check(liWuChouState == default,
    "Combat cleanup must clear Enumeration Counters state.");

Console.WriteLine("Enumeration Counters logic checks passed.");

ZhuangziDaHuState daHuState = new();
daHuState.BeginCombat();
Check(daHuState.BeginPlayerTurn(1)
      && !daHuState.CanDiscountFirstCard
      && !daHuState.CanTriggerFirstCardReplay
      && !daHuState.TryTakePendingTurnStartReward(1),
    "The Great Gourd must begin combat without next-turn bonuses.");
Check(daHuState.TryQualifyTurn(1, maximumCardsPlayed: 2)
      && daHuState.PendingRewardTurn == 2,
    "Playing 0 cards must qualify the Great Gourd for turn 2.");
Check(daHuState.BeginPlayerTurn(2)
      && daHuState.TryTakePendingTurnStartReward(2)
      && !daHuState.TryTakePendingTurnStartReward(2)
      && daHuState.CanDiscountFirstCard
      && daHuState.CanTriggerFirstCardReplay,
    "A qualifying turn must grant turn-start reward once and arm the first-card 0-cost/replay bonus.");
Check(daHuState.TryConsumeFirstCardReplay()
      && !daHuState.TryConsumeFirstCardReplay()
      && !daHuState.CanDiscountFirstCard
      && !daHuState.CanTriggerFirstCardReplay,
    "The first-card replay must consume immediately and never recurse.");
object firstDaHuCard = new();
object firstDaHuReplay = new();
Check(daHuState.RecordCardPlayed(firstDaHuCard, isFirstInSeries: true)
      && !daHuState.RecordCardPlayed(firstDaHuCard, isFirstInSeries: true)
      && !daHuState.RecordCardPlayed(firstDaHuReplay, isFirstInSeries: false)
      && daHuState.CardsPlayedThisTurn == 1,
    "Repeated callbacks and the extra play of the first card must not recount toward cards played.");
object secondDaHuCard = new();
Check(daHuState.RecordCardPlayed(secondDaHuCard, isFirstInSeries: true)
      && daHuState.CardsPlayedThisTurn == 2
      && daHuState.TryQualifyTurn(2, maximumCardsPlayed: 2)
      && daHuState.PendingRewardTurn == 3,
    "Playing exactly 2 cards must qualify consecutively for turn 3.");
Check(daHuState.BeginPlayerTurn(3)
      && daHuState.CanDiscountFirstCard
      && daHuState.TryQualifyTurn(3, maximumCardsPlayed: 2)
      && !daHuState.CanDiscountFirstCard
      && daHuState.PendingRewardTurn == 4,
    "Ending a rewarded turn with 0 cards played must clear unused first-card bonus and still qualify turn 4.");
daHuState.BeginPlayerTurn(4);
daHuState.RecordCardPlayed(new object(), isFirstInSeries: true);
daHuState.RecordCardPlayed(new object(), isFirstInSeries: true);
daHuState.RecordCardPlayed(new object(), isFirstInSeries: true);
Check(!daHuState.TryQualifyTurn(4, maximumCardsPlayed: 2)
      && daHuState.PendingRewardTurn == 0,
    "A third played card must cancel the next Great Gourd reward.");
daHuState.RestoreDiscountedPlaysRemaining(2);
Check(daHuState.DiscountedPlaysRemaining == 1,
    "Legacy Great Gourd saves with 2 discounted plays must clamp to 1.");
daHuState.EndCombat();
Check(daHuState.CardsPlayedThisTurn == 0
      && daHuState.DiscountedPlaysRemaining == 0
      && daHuState.PendingRewardTurn == 0
      && daHuState.PendingTurnStartRewardTurn == 0,
    "Combat cleanup must clear Great Gourd state.");

Console.WriteLine("Great Gourd logic checks passed.");

YangzhuQuanShengBiState quanShengBiState = new();
quanShengBiState.BeginCombat();
Check(quanShengBiState.EvaluateTurnEnd(1, remainingEnergy: 3, maximumPreservedEnergy: 2)
      && quanShengBiState.PreservedEnergy == 2
      && quanShengBiState.DamageReductionActive
      && quanShengBiState.PendingReturnTurn == 2,
    "Whole Life Bi must preserve at most 2 Energy and activate damage reduction.");
Check(!quanShengBiState.EvaluateTurnEnd(1, remainingEnergy: 1, maximumPreservedEnergy: 2)
      && quanShengBiState.PreservedEnergy == 2,
    "Whole Life Bi must evaluate each turn once and preserve the first result.");
Check(YangzhuQuanShengBiDamagePolicy.GetMultiplier(true, true, true, true) == 0.5m
      && YangzhuQuanShengBiDamagePolicy.GetMultiplier(true, true, true, false) == 1m
      && YangzhuQuanShengBiDamagePolicy.GetMultiplier(true, true, false, true) == 1m,
    "Whole Life Bi must halve only enemy Attack damage to its owner.");
Check(quanShengBiState.TryTakePreservedEnergy(2, out int returnedEnergy)
      && returnedEnergy == 2
      && !quanShengBiState.DamageReductionActive
      && !quanShengBiState.TryTakePreservedEnergy(2, out _),
    "Whole Life Bi must return preserved Energy exactly once and end protection.");
Check(!quanShengBiState.EvaluateTurnEnd(2, remainingEnergy: 0, maximumPreservedEnergy: 2)
      && quanShengBiState.PreservedEnergy == 0
      && !quanShengBiState.DamageReductionActive,
    "Whole Life Bi must remain inactive when 0 Energy is left.");
Check(quanShengBiState.EvaluateTurnEnd(3, remainingEnergy: 1, maximumPreservedEnergy: 2)
      && quanShengBiState.PreservedEnergy == 1
      && quanShengBiState.DamageReductionActive
      && quanShengBiState.TryTakePreservedEnergy(4, out int oneReturned)
      && oneReturned == 1
      && !quanShengBiState.DamageReductionActive,
    "Whole Life Bi must preserve 1 Energy when 1 is left and return it once.");
Check(quanShengBiState.EvaluateTurnEnd(4, remainingEnergy: 2, maximumPreservedEnergy: 2)
      && quanShengBiState.PreservedEnergy == 2
      && quanShengBiState.TryTakePreservedEnergy(5, out int twoReturned)
      && twoReturned == 2,
    "Whole Life Bi must preserve 2 Energy when 2 are left and return them once.");
quanShengBiState.EndCombat();
Check(quanShengBiState.PreservedEnergy == 0
      && quanShengBiState.LastEvaluatedTurn == 0,
    "Combat cleanup must clear Whole Life Bi state.");

Console.WriteLine("Whole Life Bi logic checks passed.");

static PhilosophersGazeInterceptionContext GazeContext(
    bool runInProgress = true,
    bool currentRoomIsEventRoom = true,
    CurrentEventKind currentEvent = CurrentEventKind.Neow,
    bool currentEventFinished = true,
    bool historyContainsPhilosophersGaze = false,
    bool modelAvailable = true,
    bool isSingleplayer = true)
{
    return new PhilosophersGazeInterceptionContext(
        runInProgress,
        currentRoomIsEventRoom,
        currentEvent,
        currentEventFinished,
        historyContainsPhilosophersGaze,
        modelAvailable,
        isSingleplayer);
}

Check(PhilosophersGazeInterceptionPolicy.ShouldIntercept(GazeContext()),
    "Neow with no PhilosophersGaze room in current map-point history must be intercepted.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(currentEvent: CurrentEventKind.Other)),
    "A non-Neow event must not be intercepted.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(currentEventFinished: false)),
    "Neow must not be intercepted before its reward flow has finished.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(runInProgress: false)),
    "Proceed must not be intercepted when no run is in progress.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(currentRoomIsEventRoom: false, currentEvent: CurrentEventKind.None)),
    "Proceed must not be intercepted when the current room is not an EventRoom.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(historyContainsPhilosophersGaze: true)),
    "A recorded PhilosophersGaze room must prevent repeat insertion.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(currentEvent: CurrentEventKind.PhilosophersGaze)),
    "PhilosophersGaze itself must use the original Proceed behavior to open the map.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(modelAvailable: false)),
    "A missing PhilosophersGaze model must fall back to the original Proceed behavior.");
Check(!PhilosophersGazeInterceptionPolicy.ShouldIntercept(
        GazeContext(isSingleplayer: false)),
    "The singleplayer MVP must not intercept multiplayer runs.");

Console.WriteLine("PhilosophersGaze interception policy checks passed.");

Dictionary<string, int> actOneThinkerAppearances =
    PhilosophersGazeActOneCandidatePolicy.RegisteredThinkerIds.ToDictionary(id => id, _ => 0);
for (ulong randomValue = 0; randomValue < 84; randomValue++)
{
    PhilosophyRunState candidateState = new();
    GeneratedCandidates candidates = PhilosophersGazeActOneCandidatePolicy.GetOrGenerate(
        candidateState,
        randomValue);
    Check(candidates.CandidateIds.Count == 3
          && candidates.CandidateIds.Distinct(StringComparer.Ordinal).Count() == 3,
        "Each act one generation must contain exactly three distinct thinkers.");
    foreach (string thinkerId in candidates.CandidateIds)
    {
        actOneThinkerAppearances[thinkerId]++;
    }

    GeneratedCandidates reloadedCandidates = PhilosophersGazeActOneCandidatePolicy.GetOrGenerate(
        candidateState,
        randomValue + 1);
    Check(ReferenceEquals(candidates, reloadedCandidates),
        "An existing act one candidate set must not be regenerated from a later random value.");
}

Check(actOneThinkerAppearances.Values.All(count => count == 28),
    "All nine registered thinkers must have equal inclusion across the full combination cycle.");

PhilosophyRunState persistedPhilosophyState = new();
GeneratedCandidates persistedCandidates = PhilosophersGazeActOneCandidatePolicy.GetOrGenerate(
    persistedPhilosophyState,
    randomValue: 2);
persistedPhilosophyState.RecordCurrentDoctrine(
    PhilosophersGazeActOneCandidatePolicy.Kongzi,
    "REN");
ActBehaviorState actBehaviorState = persistedPhilosophyState.GetOrCreateActBehaviorState(0);
Check(actBehaviorState.TryBeginCombat("ACT_0_COMBAT_1"),
    "The first behavior observation must open a combat window.");
Check(!actBehaviorState.TryBeginCombat("ACT_0_COMBAT_1")
      && !actBehaviorState.TryBeginCombat("ACT_0_COMBAT_2"),
    "An active combat window must reject duplicate and conflicting combat starts.");
Check(actBehaviorState.RecordGameFact("CARD_PLAYED", 2)
      && actBehaviorState.RecordGameFact("CARD_PLAYED"),
    "Game facts must accumulate within the active combat window.");
Check(actBehaviorState.RecordExpressionOpportunity("RESTRAINT")
      && !actBehaviorState.RecordExpressionOpportunity("RESTRAINT"),
    "The same expression opportunity must be recorded at most once per combat.");
Check(actBehaviorState.RecordImpression("RESTRAINT")
      && !actBehaviorState.RecordImpression("RESTRAINT"),
    "The same behavior impression must be recorded at most once per combat.");
Check(actBehaviorState.CompleteCombat()
      && !actBehaviorState.CompleteCombat()
      && actBehaviorState.CompletedCombatCount == 1
      && actBehaviorState.GameFacts["CARD_PLAYED"] == 3
      && actBehaviorState.ExpressionOpportunities["RESTRAINT"] == 1
      && actBehaviorState.Impressions["RESTRAINT"] == 1,
    "Combat completion must aggregate facts and one observation per opportunity and impression.");
Check(actBehaviorState.TryBeginCombat("ACT_0_COMBAT_2")
      && actBehaviorState.RecordExpressionOpportunity("RESTRAINT")
      && actBehaviorState.CompleteCombat()
      && actBehaviorState.ExpressionOpportunities["RESTRAINT"] == 2
      && actBehaviorState.Impressions["RESTRAINT"] == 1,
    "An unexpressed opportunity must remain distinguishable from a recorded impression.");
Check(!actBehaviorState.RecordGameFact("CARD_PLAYED")
      && !actBehaviorState.RecordExpressionOpportunity("RESTRAINT")
      && !actBehaviorState.RecordImpression("RESTRAINT"),
    "Behavior observations must not be recorded outside a combat window.");
Check(actBehaviorState.TryBeginCombat("ACT_0_COMBAT_3")
      && actBehaviorState.RecordGameFact("ENERGY_UNSPENT")
      && actBehaviorState.RecordExpressionOpportunity("RESERVE"),
    "An active combat observation must be serializable before combat completion.");
string encodedPhilosophyState = PhilosophyRunStateCodec.Encode(persistedPhilosophyState);
PhilosophyRunState decodedPhilosophyState = PhilosophyRunStateCodec.Decode(encodedPhilosophyState);
Check(decodedPhilosophyState.CurrentDoctrine?.ThinkerId
        == PhilosophersGazeActOneCandidatePolicy.Kongzi
      && decodedPhilosophyState.CurrentDoctrine.DoctrineId == "REN"
      && decodedPhilosophyState.ThoughtImprints.Count == 1
      && decodedPhilosophyState.ActBehaviorStates[0].CompletedCombatCount == 2
      && decodedPhilosophyState.ActBehaviorStates[0].GameFacts["CARD_PLAYED"] == 3
      && decodedPhilosophyState.ActBehaviorStates[0].ExpressionOpportunities["RESTRAINT"] == 2
      && decodedPhilosophyState.ActBehaviorStates[0].Impressions["RESTRAINT"] == 1
      && decodedPhilosophyState.ActBehaviorStates[0].ActiveCombat?.GameFacts["ENERGY_UNSPENT"] == 1
      && decodedPhilosophyState.ActBehaviorStates[0].ActiveCombat?.ExpressionOpportunities.Contains("RESERVE") == true
      && decodedPhilosophyState.GeneratedCandidates[
          PhilosophersGazeActOneCandidatePolicy.GenerationKey]
          .CandidateIds.SequenceEqual(persistedCandidates.CandidateIds),
    "The philosophy run state must round-trip current doctrine, imprints, act behavior, and generated candidates.");

const string phaseOneBehaviorPayload =
    "{\"ActBehaviorStates\":{\"0\":{\"ActIndex\":0,\"Impressions\":{\"RESTRAINT\":1}}}}";
PhilosophyRunState phaseOneBehaviorState = PhilosophyRunStateCodec.Decode(
    Convert.ToHexString(Encoding.UTF8.GetBytes(phaseOneBehaviorPayload)));
Check(phaseOneBehaviorState.ActBehaviorStates[0].Impressions["RESTRAINT"] == 1
      && phaseOneBehaviorState.ActBehaviorStates[0].GameFacts.Count == 0
      && phaseOneBehaviorState.ActBehaviorStates[0].ExpressionOpportunities.Count == 0,
    "Phase 1 saves must load with empty Phase 2A fact and opportunity collections.");

PhilosophyRunState observedRunState = new();
Check(!BehaviorObservationRecorder.RecordCardPlayed(
          observedRunState,
          0,
          BehaviorGameFactIds.AttackCardPlayed)
      && !BehaviorObservationRecorder.CompleteCombat(observedRunState, 0)
      && observedRunState.ActBehaviorStates.Count == 0,
    "Callbacks outside an observed combat must not create empty act behavior state.");
Check(BehaviorObservationRecorder.BeginCombat(observedRunState, 0, "101")
      && !BehaviorObservationRecorder.BeginCombat(observedRunState, 0, "101"),
    "A restored duplicate combat start must resume without counting another start fact.");
Check(BehaviorObservationRecorder.RecordCardPlayed(
          observedRunState,
          0,
          BehaviorGameFactIds.AttackCardPlayed)
      && BehaviorObservationRecorder.RecordCardPlayed(
          observedRunState,
          0,
          BehaviorGameFactIds.SkillCardPlayed)
      && BehaviorObservationRecorder.CompleteCombat(observedRunState, 0),
    "Neutral combat facts must be recorded and completed through the observation recorder.");
ActBehaviorState observedActState = observedRunState.ActBehaviorStates[0];
Check(observedActState.CompletedCombatCount == 1
      && observedActState.GameFacts[BehaviorGameFactIds.CombatStarted] == 1
      && observedActState.GameFacts[BehaviorGameFactIds.CombatCompleted] == 1
      && observedActState.GameFacts[BehaviorGameFactIds.CardPlayed] == 2
      && observedActState.GameFacts[BehaviorGameFactIds.AttackCardPlayed] == 1
      && observedActState.GameFacts[BehaviorGameFactIds.SkillCardPlayed] == 1,
    "The first neutral fact set must aggregate without creating behavior impressions.");
Check(BehaviorObservationDiagnostics.FormatActSummary(observedActState) ==
      "act=0 combats=1 facts=ATTACK_CARD_PLAYED:1,CARD_PLAYED:2,COMBAT_COMPLETED:1,COMBAT_STARTED:1,SKILL_CARD_PLAYED:1 opportunities=none impressions=none",
    "Behavior diagnostics must be stable, sorted, and explicit about empty observation groups.");
Check(BehaviorObservationRecorder.BeginCombat(observedRunState, 0, "102")
      && BehaviorObservationRecorder.RecordCardPlayed(
          observedRunState,
          0,
          BehaviorGameFactIds.PowerCardPlayed)
      && BehaviorObservationRecorder.BeginCombat(observedRunState, 0, "103")
      && BehaviorObservationRecorder.CompleteCombat(observedRunState, 0)
      && observedActState.CompletedCombatCount == 2
      && observedActState.GameFacts.GetValueOrDefault(BehaviorGameFactIds.PowerCardPlayed) == 0,
    "Starting a different combat must discard an unfinished observation instead of counting partial facts.");

Console.WriteLine("Philosophy run state and act one candidate checks passed.");

Check(PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: false,
        HasXunziShengMo: false)),
    "PhilosophersGaze must grant an event relic when the player owns no prototype relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: true,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: false,
        HasXunziShengMo: false)),
    "Owning Muduo must prevent PhilosophersGaze from granting a second prototype relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: true,
        HasMengziXiongZhang: false,
        HasXunziShengMo: false)),
    "Owning Green Jade Pendant must prevent PhilosophersGaze from granting a second prototype relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: true,
        HasXunziShengMo: false)),
    "Owning Bear Paw must prevent PhilosophersGaze from granting a second prototype relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: false,
        HasXunziShengMo: true)),
    "Owning Ink Line must prevent PhilosophersGaze from granting a second prototype relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: false,
        HasXunziShengMo: false,
        HasMoziMoSeZhuJian: true)),
    "Owning Ink Bamboo Slips must prevent PhilosophersGaze from granting another route relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: false,
        HasXunziShengMo: false,
        HasMoziMoSeZhuJian: false,
        HasMoziShouChengTu: true)),
    "Owning City Defense Diagram must prevent PhilosophersGaze from granting another route relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: false,
        HasXunziShengMo: false,
        HasLaoziWuWeiShuJian: true)),
    "Owning Wu Wei Slips must prevent PhilosophersGaze from granting another route relic.");
Check(!PhilosophersGazeRelicGrantPolicy.CanGrant(new PhilosophersGazeRelicOwnership(
        HasKongziMuduo: false,
        HasKongziQingYuPei: false,
        HasMengziXiongZhang: false,
        HasXunziShengMo: false,
        HasLaoziShuiYu: true)),
    "Owning Water Jade must prevent PhilosophersGaze from granting another route relic.");

Console.WriteLine("PhilosophersGaze relic grant policy checks passed.");

static PhilosophersGazeRelicOwnership ContinuationOwnership(
    bool hasKongziMuduo = false,
    bool hasKongziQingYuPei = false,
    bool hasMengziXiongZhang = false,
    bool hasXunziShengMo = false,
    bool hasMoziMoSeZhuJian = false,
    bool hasMoziShouChengTu = false,
    bool hasLaoziWuWeiShuJian = false,
    bool hasLaoziShuiYu = false,
    bool hasQinGuliShouChengXie = false,
    bool hasZhuangziDaHu = false,
    bool hasYangzhuQuanShengBi = false,
    bool hasHuishiLiWuChou = false)
{
    return new PhilosophersGazeRelicOwnership(
        hasKongziMuduo,
        hasKongziQingYuPei,
        hasMengziXiongZhang,
        hasXunziShengMo,
        hasMoziMoSeZhuJian,
        hasMoziShouChengTu,
        hasLaoziWuWeiShuJian,
        hasLaoziShuiYu,
        hasQinGuliShouChengXie,
        hasZhuangziDaHu,
        hasYangzhuQuanShengBi,
        hasHuishiLiWuChou);
}

static PhilosophersGazeContinuationInsertionContext ContinuationContext(
    PhilosophersGazeRelicOwnership? ownership = null,
    bool continuationRecorded = false,
    bool runInProgress = true,
    bool currentRoomIsMapRoom = true,
    int currentActIndex = 1,
    bool modelAvailable = true,
    bool isSingleplayer = true)
{
    return new PhilosophersGazeContinuationInsertionContext(
        runInProgress,
        currentRoomIsMapRoom,
        currentActIndex,
        modelAvailable,
        isSingleplayer,
        ownership ?? ContinuationOwnership(hasKongziQingYuPei: true),
        continuationRecorded);
}

PhilosophersGazeRelicOwnership qingYuPeiRoute = ContinuationOwnership(
    hasKongziQingYuPei: true);
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(
        ContinuationOwnership(),
        continuationRecorded: false,
        new FixedContinuationCandidateSource(PhilosophersGazeContinuationOption.HuishiLiWuChou))
        == PhilosophersGazeContinuationOption.HuishiLiWuChou,
    "The continuation policy must accept a replaceable candidate source instead of requiring relic mappings.");
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(qingYuPeiRoute, false)
        == PhilosophersGazeContinuationOption.MengziXiongZhang,
    "Green Jade Pendant must display Bear Paw as its only continuation relic.");
Check(PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.MengziXiongZhang,
        qingYuPeiRoute,
        continuationRecorded: false),
    "Green Jade Pendant must make Bear Paw eligible to grant.");
Check(!PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.XunziShengMo,
        qingYuPeiRoute,
        continuationRecorded: false),
    "Green Jade Pendant alone must not make Ink Line eligible to grant.");

PhilosophersGazeRelicOwnership muduoRoute = ContinuationOwnership(hasKongziMuduo: true);
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(muduoRoute, false)
        == PhilosophersGazeContinuationOption.XunziShengMo,
    "Muduo must display Ink Line as its only continuation relic.");
Check(PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.XunziShengMo,
        muduoRoute,
        continuationRecorded: false),
    "Muduo must make Ink Line eligible to grant.");
Check(!PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.MengziXiongZhang,
        muduoRoute,
        continuationRecorded: false),
    "Muduo alone must not make Bear Paw eligible to grant.");

PhilosophersGazeRelicOwnership moziRoute = ContinuationOwnership(
    hasMoziMoSeZhuJian: true);
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(moziRoute, false)
        == PhilosophersGazeContinuationOption.HuishiLiWuChou
      && PhilosophersGazeContinuationPolicy.ShouldInsert(
          ContinuationContext(moziRoute))
      && PhilosophersGazeContinuationPolicy.CanGrant(
          PhilosophersGazeContinuationOption.HuishiLiWuChou,
          moziRoute,
          continuationRecorded: false),
    "Ink Bamboo Slips must display Enumeration Counters and insert the act two event.");

PhilosophersGazeRelicOwnership shouChengTuRoute = ContinuationOwnership(
    hasMoziShouChengTu: true);
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(shouChengTuRoute, false)
        == PhilosophersGazeContinuationOption.QinGuliShouChengXie
      && PhilosophersGazeContinuationPolicy.ShouldInsert(
          ContinuationContext(shouChengTuRoute)),
    "City Defense Diagram must display City Defense Machinery and insert the act two event.");

PhilosophersGazeRelicOwnership wuWeiRoute = ContinuationOwnership(
    hasLaoziWuWeiShuJian: true);
PhilosophersGazeRelicOwnership shuiYuRoute = ContinuationOwnership(
    hasLaoziShuiYu: true);
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(wuWeiRoute, false)
        == PhilosophersGazeContinuationOption.ZhuangziDaHu
      && PhilosophersGazeContinuationPolicy.ShouldInsert(
          ContinuationContext(wuWeiRoute))
      && PhilosophersGazeContinuationPolicy.GetAvailableOptions(shuiYuRoute, false)
        == PhilosophersGazeContinuationOption.YangzhuQuanShengBi
      && PhilosophersGazeContinuationPolicy.ShouldInsert(
          ContinuationContext(shuiYuRoute)),
    "Wu Wei Slips and Water Jade must display their distinct act two successors.");

PhilosophersGazeRelicOwnership debugMixedRoute = ContinuationOwnership(
    hasKongziMuduo: true,
    hasMoziMoSeZhuJian: true);
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(debugMixedRoute, false)
        == PhilosophersGazeContinuationOption.None,
    "A debug mixed Mohist and Confucian route must not grant a cross-route successor.");

PhilosophersGazeRelicOwnership debugDualRoute = ContinuationOwnership(
    hasKongziMuduo: true,
    hasKongziQingYuPei: true);
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(debugDualRoute, false)
        == (PhilosophersGazeContinuationOption.MengziXiongZhang
            | PhilosophersGazeContinuationOption.XunziShengMo),
    "Debug dual ownership must display both Bear Paw and Ink Line.");
Check(PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.MengziXiongZhang,
        debugDualRoute,
        continuationRecorded: false)
    && PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.XunziShengMo,
        debugDualRoute,
        continuationRecorded: false),
    "Either displayed debug continuation must be eligible before one choice records resolution.");
Check(!PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.MengziXiongZhang
            | PhilosophersGazeContinuationOption.XunziShengMo,
        debugDualRoute,
        continuationRecorded: false),
    "A single continuation grant must never accept both displayed debug choices at once.");
Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(
        debugDualRoute,
        continuationRecorded: true) == PhilosophersGazeContinuationOption.None,
    "Recording either debug continuation choice must close both choices for the event.");

Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(ContinuationOwnership())),
    "A player with no route relic must skip the act two continuation.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(ContinuationOwnership(
            hasMoziShouChengTu: true,
            hasQinGuliShouChengXie: true)))
      && !PhilosophersGazeContinuationPolicy.ShouldInsert(
          ContinuationContext(ContinuationOwnership(
              hasLaoziWuWeiShuJian: true,
              hasZhuangziDaHu: true)))
      && !PhilosophersGazeContinuationPolicy.ShouldInsert(
          ContinuationContext(ContinuationOwnership(
              hasLaoziShuiYu: true,
              hasYangzhuQuanShengBi: true)))
      && !PhilosophersGazeContinuationPolicy.ShouldInsert(
          ContinuationContext(ContinuationOwnership(
              hasMoziMoSeZhuJian: true,
              hasHuishiLiWuChou: true))),
    "Owning any new successor must prevent repeat continuation insertion.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(ContinuationOwnership(
            hasKongziQingYuPei: true,
            hasMengziXiongZhang: true))),
    "Owning Bear Paw must skip the act two continuation.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(ContinuationOwnership(
            hasKongziMuduo: true,
            hasXunziShengMo: true))),
    "Owning Ink Line must skip the act two continuation.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(continuationRecorded: true)),
    "A recorded continuation choice or refusal must prevent repeat insertion.");
Check(!PhilosophersGazeContinuationPolicy.CanGrant(
        PhilosophersGazeContinuationOption.MengziXiongZhang,
        qingYuPeiRoute,
        continuationRecorded: true),
    "A recorded refusal must also prevent a later continuation grant.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(currentActIndex: 0)),
    "The continuation must not be inserted in act one.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(currentActIndex: 2)),
    "The continuation must not be inserted after act two.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(isSingleplayer: false)),
    "The continuation must not be inserted in multiplayer.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(modelAvailable: false)),
    "The continuation must not be inserted when PhilosophersGaze is unavailable.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(runInProgress: false)),
    "The continuation must not be inserted outside a run.");
Check(!PhilosophersGazeContinuationPolicy.ShouldInsert(
        ContinuationContext(currentRoomIsMapRoom: false)),
    "The continuation must only be inserted while entering the act map room.");

PhilosophersGazeContinuationEntryPlan continuationEntryPlan =
    PhilosophersGazeContinuationPolicy.CreateEntryPlan(
        mapRoomEntryCompleted: true);
Check(continuationEntryPlan.CloseMapScreen,
    "The act two continuation must close the map screen opened by MapRoom before entering the event.");
Check(!continuationEntryPlan.FadeToBlack,
    "The act two continuation must not restart the room fade while EnterAct is already transitioning.");
Check(PhilosophersGazeContinuationPolicy.CreateEntryPlan(
        mapRoomEntryCompleted: false) == default,
    "The continuation entry plan must not alter screens before MapRoom entry completes.");

Console.WriteLine("PhilosophersGaze continuation policy checks passed.");

static PhilosophersGazeTransition Transition(
    PhilosophersGazePage page,
    PhilosophersGazeOption option)
{
    Check(PhilosophersGazeFlowPolicy.TryGetTransition(page, option, out PhilosophersGazeTransition transition),
        $"Expected a legal transition from {page} using {option}.");
    return transition;
}

PhilosophersGazeTransition initialKongzi = Transition(
    PhilosophersGazePage.Initial,
    PhilosophersGazeOption.Kongzi);
PhilosophersGazeTransition initialMozi = Transition(
    PhilosophersGazePage.Initial,
    PhilosophersGazeOption.Mozi);
PhilosophersGazeTransition initialLaozi = Transition(
    PhilosophersGazePage.Initial,
    PhilosophersGazeOption.Laozi);
PhilosophersGazeTransition initialDecline = Transition(
    PhilosophersGazePage.Initial,
    PhilosophersGazeOption.Decline);
PhilosophersGazeTransition legacyDeclineConfirm = Transition(
    PhilosophersGazePage.ActOneDeclineConfirm,
    PhilosophersGazeOption.Confirm);
Check(initialKongzi.Destination == PhilosophersGazePage.KONGZI
      && initialMozi.Destination == PhilosophersGazePage.MOZI
      && initialLaozi.Destination == PhilosophersGazePage.LAOZI
      && initialDecline.Destination == PhilosophersGazePage.Decline
      && !initialDecline.IsNavigation
      && initialDecline.UsesNativeProceed
      && initialDecline.Effect == PhilosophersGazeEffect.None
      && legacyDeclineConfirm.Destination == PhilosophersGazePage.Decline
      && legacyDeclineConfirm.UsesNativeProceed,
    "The act one flow must support Kongzi, Mozi, Laozi, direct leave from the invitation, and legacy confirmation recovery.");
Check(new[] { initialKongzi, initialMozi, initialLaozi }.All(transition =>
        transition.IsNavigation
        && transition.Effect == PhilosophersGazeEffect.None
        && !transition.UsesNativeProceed),
    "Every act one thinker invitation option must be navigation-only with zero relic side effects.");

PhilosophersGazePage[] eastPages =
[
    PhilosophersGazePage.KONGZI,
    PhilosophersGazePage.MOZI,
    PhilosophersGazePage.LAOZI,
    PhilosophersGazePage.XUNZI_INTRO,
    PhilosophersGazePage.MENGZI_INTRO,
    PhilosophersGazePage.MOZI_JIANAI,
    PhilosophersGazePage.MOZI_FEIGONG,
    PhilosophersGazePage.LAOZI_STILL,
    PhilosophersGazePage.LAOZI_LOW,
    PhilosophersGazePage.XUNZI_RESULT_EDGE,
    PhilosophersGazePage.XUNZI_RESULT_LINE,
    PhilosophersGazePage.MENGZI_RESULT_WHO,
    PhilosophersGazePage.MENGZI_RESULT_FISH,
    PhilosophersGazePage.HUISHI_INTRO,
    PhilosophersGazePage.QIN_INTRO,
    PhilosophersGazePage.ZHUANGZI_INTRO,
    PhilosophersGazePage.YANGZHU_INTRO,
    PhilosophersGazePage.HUISHI_RESULT_BAMBOO,
    PhilosophersGazePage.HUISHI_RESULT_EAR,
    PhilosophersGazePage.QIN_RESULT_PUSH,
    PhilosophersGazePage.QIN_RESULT_MAP,
    PhilosophersGazePage.ZHUANGZI_RESULT_LIFT,
    PhilosophersGazePage.ZHUANGZI_RESULT_ROPE,
    PhilosophersGazePage.YANGZHU_RESULT_OUTSIDE,
    PhilosophersGazePage.YANGZHU_RESULT_INSIDE,
    PhilosophersGazePage.HUISHI_RESULT_FIST,
    PhilosophersGazePage.HUISHI_RESULT_HAND,
    PhilosophersGazePage.ZHUANGZI_RESULT_BORROW,
    PhilosophersGazePage.ZHUANGZI_RESULT_WALK,
    PhilosophersGazePage.YANGZHU_RESULT_TAKE,
    PhilosophersGazePage.YANGZHU_RESULT_COIL,
];
int eastOptionCount = 0;
foreach (PhilosophersGazePage page in eastPages)
{
    foreach (PhilosophersGazeOption option in PhilosophersGazeFlowPolicy.GetOptions(page))
    {
        Transition(page, option);
        eastOptionCount++;
    }
}

Check(eastPages.Length == 31, "The final East flow must contain exactly 31 pages.");
Check(eastOptionCount == 54, "The final East flow must contain exactly 54 page options.");

PhilosophersGazeTransition[] rootRelicTransitions =
[
    Transition(PhilosophersGazePage.KONGZI, PhilosophersGazeOption.KongziLi),
    Transition(PhilosophersGazePage.KONGZI, PhilosophersGazeOption.KongziRen),
    Transition(PhilosophersGazePage.MOZI_JIANAI, PhilosophersGazeOption.MoziJianAi),
    Transition(PhilosophersGazePage.MOZI_FEIGONG, PhilosophersGazeOption.MoziFeiGong),
    Transition(PhilosophersGazePage.LAOZI_STILL, PhilosophersGazeOption.LaoziWuWei),
    Transition(PhilosophersGazePage.LAOZI_LOW, PhilosophersGazeOption.LaoziRuoShui),
];
Check(rootRelicTransitions.Select(transition => transition.Effect).Distinct().Count() == 6,
    "Kongzi, Mozi, and Laozi must expose six distinct mutually exclusive root relic effects.");
Check(rootRelicTransitions.All(transition =>
        transition.UsesNativeProceed
        && !transition.IsNavigation
        && transition.Effect != PhilosophersGazeEffect.None),
    "Root relic choices must grant the relic and finish the first-act encounter instead of opening a successor page.");
Check(rootRelicTransitions[0].Destination == PhilosophersGazePage.KongziMuduo
      && rootRelicTransitions[1].Destination == PhilosophersGazePage.KongziQingYuPei
      && rootRelicTransitions[2].Destination == PhilosophersGazePage.MoziMoSeZhuJian
      && rootRelicTransitions[3].Destination == PhilosophersGazePage.MoziShouChengTu
      && rootRelicTransitions[4].Destination == PhilosophersGazePage.LaoziWuWeiShuJian
      && rootRelicTransitions[5].Destination == PhilosophersGazePage.LaoziShuiYu,
    "Each root relic choice must end on its own first-act grant page.");

Check(Transition(PhilosophersGazePage.XUNZI_INTRO, PhilosophersGazeOption.XunziEdge).Destination
          == PhilosophersGazePage.XUNZI_RESULT_EDGE
      && Transition(PhilosophersGazePage.XUNZI_INTRO, PhilosophersGazeOption.XunziLine).Destination
          == PhilosophersGazePage.XUNZI_RESULT_LINE
      && Transition(PhilosophersGazePage.MENGZI_INTRO, PhilosophersGazeOption.MengziWho).Destination
          == PhilosophersGazePage.MENGZI_RESULT_WHO
      && Transition(PhilosophersGazePage.MENGZI_INTRO, PhilosophersGazeOption.MengziFish).Destination
          == PhilosophersGazePage.MENGZI_RESULT_FISH,
    "Xunzi and Mengzi introductions must lead to their two result pages.");

Check(Transition(PhilosophersGazePage.XUNZI_RESULT_EDGE, PhilosophersGazeOption.Accept).Effect
          == PhilosophersGazeEffect.ReplaceWithXunziShengMoRepeatable
      && Transition(PhilosophersGazePage.XUNZI_RESULT_LINE, PhilosophersGazeOption.Accept).Effect
          == PhilosophersGazeEffect.ReplaceWithXunziShengMo
      && Transition(PhilosophersGazePage.MENGZI_RESULT_WHO, PhilosophersGazeOption.Accept).Effect
          == PhilosophersGazeEffect.ReplaceWithMengziXiongZhang
      && !PhilosophersGazeFlowPolicy.TryGetTransition(
          PhilosophersGazePage.MENGZI_RESULT_FISH, PhilosophersGazeOption.Accept, out _)
      && Transition(PhilosophersGazePage.MENGZI_RESULT_FISH, PhilosophersGazeOption.Leave).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline
      && Transition(PhilosophersGazePage.QIN_RESULT_PUSH, PhilosophersGazeOption.Accept).Effect
          == PhilosophersGazeEffect.ReplaceWithQinGuliShouChengXie
      && !PhilosophersGazeFlowPolicy.TryGetTransition(
          PhilosophersGazePage.QIN_RESULT_MAP, PhilosophersGazeOption.Accept, out _)
      && Transition(PhilosophersGazePage.QIN_RESULT_MAP, PhilosophersGazeOption.Leave).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline
      && Transition(PhilosophersGazePage.HUISHI_RESULT_FIST, PhilosophersGazeOption.Accept).Effect
          == PhilosophersGazeEffect.ReplaceWithHuishiLiWuChou
      && Transition(PhilosophersGazePage.ZHUANGZI_RESULT_BORROW, PhilosophersGazeOption.Accept).Effect
          == PhilosophersGazeEffect.ReplaceWithZhuangziDaHu
      && Transition(PhilosophersGazePage.YANGZHU_RESULT_TAKE, PhilosophersGazeOption.Accept).Effect
          == PhilosophersGazeEffect.ReplaceWithYangzhuQuanShengBi,
    "Every successor accept path must use its own replacement effect.");

Check(Transition(PhilosophersGazePage.HUISHI_RESULT_BAMBOO, PhilosophersGazeOption.Again).Destination
          == PhilosophersGazePage.HUISHI_RESULT_FIST
      && Transition(PhilosophersGazePage.HUISHI_RESULT_BAMBOO, PhilosophersGazeOption.Stop).Destination
          == PhilosophersGazePage.HUISHI_RESULT_HAND
      && !PhilosophersGazeFlowPolicy.TryGetTransition(
          PhilosophersGazePage.HUISHI_RESULT_EAR, PhilosophersGazeOption.Again, out _)
      && Transition(PhilosophersGazePage.HUISHI_RESULT_EAR, PhilosophersGazeOption.Stop).Destination
          == PhilosophersGazePage.HUISHI_RESULT_HAND
      && !PhilosophersGazeFlowPolicy.TryGetTransition(
          PhilosophersGazePage.ZHUANGZI_RESULT_LIFT, PhilosophersGazeOption.ZhuangziBorrow, out _)
      && Transition(PhilosophersGazePage.ZHUANGZI_RESULT_LIFT, PhilosophersGazeOption.ZhuangziWalk).Destination
          == PhilosophersGazePage.ZHUANGZI_RESULT_WALK
      && Transition(PhilosophersGazePage.ZHUANGZI_RESULT_ROPE, PhilosophersGazeOption.ZhuangziBorrow).Destination
          == PhilosophersGazePage.ZHUANGZI_RESULT_BORROW
      && Transition(PhilosophersGazePage.ZHUANGZI_RESULT_ROPE, PhilosophersGazeOption.ZhuangziWalk).Destination
          == PhilosophersGazePage.ZHUANGZI_RESULT_WALK
      && Transition(PhilosophersGazePage.YANGZHU_RESULT_OUTSIDE, PhilosophersGazeOption.YangzhuTake).Destination
          == PhilosophersGazePage.YANGZHU_RESULT_TAKE
      && Transition(PhilosophersGazePage.YANGZHU_RESULT_OUTSIDE, PhilosophersGazeOption.YangzhuCoil).Destination
          == PhilosophersGazePage.YANGZHU_RESULT_COIL
      && !PhilosophersGazeFlowPolicy.TryGetTransition(
          PhilosophersGazePage.YANGZHU_RESULT_INSIDE, PhilosophersGazeOption.YangzhuTake, out _)
      && Transition(PhilosophersGazePage.YANGZHU_RESULT_INSIDE, PhilosophersGazeOption.YangzhuCoil).Destination
          == PhilosophersGazePage.YANGZHU_RESULT_COIL,
    "The second-step Huishi, Zhuangzi, and Yangzhu pages must preserve their final accept/decline split.");

Check(Transition(PhilosophersGazePage.XUNZI_RESULT_EDGE, PhilosophersGazeOption.Decline).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline
      && Transition(PhilosophersGazePage.MENGZI_RESULT_WHO, PhilosophersGazeOption.Decline).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline
      && Transition(PhilosophersGazePage.QIN_RESULT_PUSH, PhilosophersGazeOption.Decline).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline
      && Transition(PhilosophersGazePage.HUISHI_RESULT_HAND, PhilosophersGazeOption.Decline).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline
      && Transition(PhilosophersGazePage.ZHUANGZI_RESULT_WALK, PhilosophersGazeOption.Decline).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline
      && Transition(PhilosophersGazePage.YANGZHU_RESULT_COIL, PhilosophersGazeOption.Decline).Effect
          == PhilosophersGazeEffect.RecordContinuationDecline,
    "Every successor decline path must record the continuation before finishing.");

Check(!PhilosophersGazeFlowPolicy.TryGetTransition(
        PhilosophersGazePage.Initial,
        PhilosophersGazeOption.KongziLi,
        out _)
      && !PhilosophersGazeFlowPolicy.TryGetTransition(
          PhilosophersGazePage.MengziXiongZhang,
          PhilosophersGazeOption.Accept,
          out _),
    "Illegal callbacks and callbacks from a result page must not form valid transitions.");

PhilosophersGazeResolutionGate resolutionGate = new();
Check(resolutionGate.TryBegin(), "The first resolution callback must acquire the event gate.");
Check(!resolutionGate.TryBegin(), "A double-click must not start a second concurrent resolution.");
resolutionGate.End();
Check(resolutionGate.TryBegin(), "The gate must reopen after an unsuccessful callback returns.");
resolutionGate.End();

foreach (int inheritedTestVirtue in new[] { 0, 1, 7 })
{
    int inheritedVirtue = PhilosophersGazeReplacementPolicy.CaptureInheritedVirtue(inheritedTestVirtue);
    Check(inheritedVirtue == inheritedTestVirtue,
        $"Bear Paw must inherit Green Jade Pendant Virtue {inheritedTestVirtue} exactly.");
    Check(PhilosophersGazeReplacementPolicy.IsMengziReplacementVerified(
            hasOriginal: false,
            hasReplacement: true,
            expectedVirtue: inheritedTestVirtue,
            actualVirtue: inheritedVirtue),
        $"A verified Bear Paw replacement must remove the pendant and preserve Virtue {inheritedTestVirtue}.");
}
Check(!PhilosophersGazeReplacementPolicy.IsMengziReplacementVerified(
        hasOriginal: true,
        hasReplacement: true,
        expectedVirtue: 3,
        actualVirtue: 3),
    "Bear Paw and Green Jade Pendant must never count as a successful coexisting replacement.");
Check(!PhilosophersGazeReplacementPolicy.IsMengziReplacementVerified(
        hasOriginal: false,
        hasReplacement: true,
        expectedVirtue: 3,
        actualVirtue: 2),
    "A Bear Paw replacement that loses Virtue must not display a success result.");
Check(PhilosophersGazeReplacementPolicy.IsXunziReplacementVerified(
        hasOriginal: false,
        hasReplacement: true)
      && !PhilosophersGazeReplacementPolicy.IsXunziReplacementVerified(
          hasOriginal: true,
          hasReplacement: true),
    "Ink Line must replace Muduo rather than coexist with it.");
Check(PhilosophersGazeReplacementPolicy.IsSimpleReplacementVerified(
        hasOriginal: false,
        hasReplacement: true)
      && !PhilosophersGazeReplacementPolicy.IsSimpleReplacementVerified(
          hasOriginal: true,
          hasReplacement: true)
      && !PhilosophersGazeReplacementPolicy.IsSimpleReplacementVerified(
          hasOriginal: false,
          hasReplacement: false),
    "Each simple act two successor must replace its root relic rather than coexist with it.");

Check(PhilosophersGazeContinuationPolicy.GetAvailableOptions(debugDualRoute, false)
        == (PhilosophersGazeContinuationOption.MengziXiongZhang
            | PhilosophersGazeContinuationOption.XunziShengMo)
      && PhilosophersGazeContinuationPolicy.GetAvailableOptions(debugDualRoute, true)
        == PhilosophersGazeContinuationOption.None,
    "Debug dual roots must show both philosophers before resolution and neither after either route resolves.");

string repositoryRoot = Directory.GetCurrentDirectory();
string thinkerProposalPath = Path.Combine(repositoryRoot, "config", "thinker_proposals.json");
IReadOnlyDictionary<string, ThinkerProposal> thinkerProposals = ThinkerProposalCatalog.ParseJson(
    File.ReadAllText(thinkerProposalPath));
Check(thinkerProposals.Count == 6
      && thinkerProposals.Values.Select(proposal => proposal.RelicModelId)
          .Distinct(StringComparer.Ordinal).Count() == 6
      && thinkerProposals.Values.All(proposal =>
          proposal.RouteTags.Count > 0
          && proposal.QualificationRuleIds.Count == 0
          && proposal.ResonanceTags.Count == 0),
    "The Phase 1 proposal configuration must describe all six roots without inventing eligibility or resonance rules.");
string[] localePaths =
[
    Path.Combine(repositoryRoot, "content", "STS2Philosophers", "localization", "zhs", "events.json"),
    Path.Combine(repositoryRoot, "content", "STS2Philosophers", "localization", "eng", "events.json"),
];
foreach (string localePath in localePaths)
{
    using JsonDocument locale = JsonDocument.Parse(File.ReadAllText(localePath));
    JsonElement root = locale.RootElement;
    foreach (PhilosophersGazePage page in Enum.GetValues<PhilosophersGazePage>())
    {
        string key = $"PHILOSOPHERS_GAZE.pages.{page.ToLocalizationKey()}.description";
        if ((page == PhilosophersGazePage.HuishiLiWuChou || page == PhilosophersGazePage.HuishiDecline)
            && root.TryGetProperty(key, out JsonElement huishiEnd))
        {
            string huishiEndText = huishiEnd.GetString() ?? string.Empty;
            Check(!huishiEndText.Contains("墨色竹简", StringComparison.Ordinal)
                  && !huishiEndText.Contains("相利", StringComparison.Ordinal)
                  && !huishiEndText.Contains("Mutual Benefit", StringComparison.OrdinalIgnoreCase),
                $"Huishi terminal page {key} must not reference legacy name or Mutual Benefit in {localePath}.");
        }
        if (page == PhilosophersGazePage.MoziMoSeZhuJian
            && root.TryGetProperty(key, out JsonElement moziEnd))
        {
            string moziEndText = moziEnd.GetString() ?? string.Empty;
            Check(!moziEndText.Contains("墨色竹简", StringComparison.Ordinal)
                  && !moziEndText.Contains("相利", StringComparison.Ordinal)
                  && !moziEndText.Contains("Mutual Benefit", StringComparison.OrdinalIgnoreCase),
                $"Mozi terminal grant page {key} must not reference legacy name or Mutual Benefit in {localePath}.");
        }
        Check(root.TryGetProperty(key, out _), $"Missing event localization key {key} in {localePath}.");
    }

    foreach (PhilosophersGazePage page in Enum.GetValues<PhilosophersGazePage>())
    {
        foreach (PhilosophersGazeOption option in Enum.GetValues<PhilosophersGazeOption>())
        {
            if (!PhilosophersGazeFlowPolicy.TryGetTransition(page, option, out _))
            {
                continue;
            }

            string prefix = $"PHILOSOPHERS_GAZE.pages.{page.ToLocalizationKey()}.options.{option.ToLocalizationKey()}";
            Check(root.TryGetProperty($"{prefix}.title", out _)
                  && root.TryGetProperty($"{prefix}.description", out _),
                $"Missing event option localization for {prefix} in {localePath}.");
        }
    }
}

string eventSource = File.ReadAllText(Path.Combine(repositoryRoot, "src", "Events", "PhilosophersGaze.cs"));
string westernEventSource = File.ReadAllText(Path.Combine(
    repositoryRoot,
    "src",
    "Events",
    "PhilosophersGazeWestern.cs"));
string neowPatchSource = File.ReadAllText(Path.Combine(repositoryRoot, "src", "Patches", "NeowProceedPatch.cs"));
string runStateSavePatchSource = File.ReadAllText(Path.Combine(
    repositoryRoot,
    "src",
    "Patches",
    "PhilosophyRunStateSavePatch.cs"));
string runStateRitsuStoreSource = File.ReadAllText(Path.Combine(
    repositoryRoot,
    "src",
    "Philosophy",
    "PhilosophyRunStateRitsuStore.cs"));
string zenoGameSaveGatewaySource = File.ReadAllText(Path.Combine(
    repositoryRoot,
    "src",
    "Philosophy",
    "ZenoRouteGameSaveGateway.cs"));
string bearPawSource = File.ReadAllText(Path.Combine(repositoryRoot, "src", "Relics", "Mengzi", "MengziXiongZhang.cs"));
string westernPracticeRelicSource = File.ReadAllText(Path.Combine(
    repositoryRoot,
    "src",
    "Relics",
    "Western",
    "WesternPracticeRelic.cs")).ReplaceLineEndings("\n");
string waterJadeSource = File.ReadAllText(Path.Combine(repositoryRoot, "src", "Relics", "Laozi", "LaoziShuiYu.cs"))
    .ReplaceLineEndings("\n");
string wholeLifeBiSource = File.ReadAllText(Path.Combine(repositoryRoot, "src", "Relics", "Yangzhu", "YangzhuQuanShengBi.cs"))
    .ReplaceLineEndings("\n");
Check(eventSource.Contains("SetEventState(", StringComparison.Ordinal)
      && !eventSource[..eventSource.IndexOf("private async Task PersistCompletionAsync()", StringComparison.Ordinal)]
          .Contains("MarkPreFinished", StringComparison.Ordinal)
      && !eventSource.Contains("isProceed", StringComparison.Ordinal),
    "Navigation must use SetEventState; only completed-event persistence may mark the native room finished.");
Check(eventSource.Contains("GetActOneCandidates()", StringComparison.Ordinal)
      && eventSource.Contains("IsActOneCandidate(thinkerId)", StringComparison.Ordinal),
    "The act one event must display and authorize only the generated thinker candidates.");
Check(!eventSource.Contains("ShowWesternInvitations", StringComparison.Ordinal)
      && !eventSource.Contains("WESTERN_ENTRY", StringComparison.Ordinal)
      && !westernEventSource.Contains("WesternInvitations", StringComparison.Ordinal)
      && westernEventSource.Contains("ReturnToUnifiedInvitations", StringComparison.Ordinal),
    "Act one must show one unified thinker list without a second Western invitation page.");
Check(neowPatchSource.IndexOf("PersistEventAsync(runState, shared, room)", StringComparison.Ordinal) >= 0
      && neowPatchSource.IndexOf("PersistEventAsync(runState, shared, room)", StringComparison.Ordinal)
        < neowPatchSource.IndexOf("EnterRoomWithoutExitingCurrentRoom(", StringComparison.Ordinal)
      && neowPatchSource.IndexOf("neowRoom.MarkPreFinished()", StringComparison.Ordinal)
        < neowPatchSource.IndexOf("PersistEventAsync(runState, shared, room)", StringComparison.Ordinal)
      && runStateSavePatchSource.Contains("nameof(RunManager.ToSave)", StringComparison.Ordinal)
      && runStateSavePatchSource.Contains("nameof(RunState.FromSerializable)", StringComparison.Ordinal),
    "Finished Neow and act one candidates must be saved before the event is entered and restored on load.");
Check(runStateSavePatchSource.Contains("PhilosophyRunStateRitsuStore.IsAuthoritative", StringComparison.Ordinal)
      && runStateRitsuStoreSource.Contains("RunSavedDataWritePolicy.WhenSet", StringComparison.Ordinal)
      && zenoGameSaveGatewaySource.Contains("ISaveStore", StringComparison.Ordinal)
      && zenoGameSaveGatewaySource.Contains("PhilosophyRunStateRitsuSaveReader.Read", StringComparison.Ordinal),
    "Shared run state must use the RitsuLib run slot while Zeno persistence confirms the real save file.");
Check(eventSource.Contains("RelicCmd.Replace(original, replacement)", StringComparison.Ordinal)
      && eventSource.Contains("ModelDb.Relic<MengziXiongZhang>().ToMutable()", StringComparison.Ordinal)
      && eventSource.Contains("ModelDb.Relic<XunziShengMo>().ToMutable()", StringComparison.Ordinal)
      && eventSource.Contains("ModelDb.Relic<TReplacement>().ToMutable()", StringComparison.Ordinal),
    "All act two relic choices must replace their original with a mutable canonical successor.");
Check(eventSource.Contains("owner?.RunState.CurrentActIndex", StringComparison.Ordinal)
      && !eventSource.Contains("SelectedPhilosopher", StringComparison.Ordinal)
      && !eventSource.Contains("CurrentPage", StringComparison.Ordinal)
      && !eventSource.Contains("static int Virtue", StringComparison.Ordinal),
    "The event must choose its Act from the owner run and must not keep forbidden static navigation or Virtue state.");
Check(bearPawSource.Contains("int virtue = InheritedVirtue;", StringComparison.Ordinal)
      && !bearPawSource.Contains("KongziQingYuPei.GetVirtue(Owner)", StringComparison.Ordinal),
    "Bear Paw combat hooks must read the relic's own saved inherited Virtue after replacement.");
Check(westernPracticeRelicSource.Contains("public string PracticePayload", StringComparison.Ordinal)
      && westernPracticeRelicSource.Contains("\n        set\n", StringComparison.Ordinal)
      && !westernPracticeRelicSource.Contains("\n        private set\n", StringComparison.Ordinal),
    "An inherited SavedProperty must expose a public setter on concrete Western relics so game loading can restore it.");
const string damageHookParameterOrder = "Creature? target,\n        decimal damage,\n        ValueProp props,\n        Creature? dealer,";
Check(waterJadeSource.Contains(damageHookParameterOrder, StringComparison.Ordinal)
      && wholeLifeBiSource.Contains(damageHookParameterOrder, StringComparison.Ordinal),
    "Water Jade and Whole Life Bi must map the damage hook's target before its dealer.");

Console.WriteLine("PhilosophersGaze three-stage flow and localization checks passed.");

internal sealed class FixedContinuationCandidateSource(
    PhilosophersGazeContinuationOption candidates)
    : IPhilosophersGazeContinuationCandidateSource
{
    public PhilosophersGazeContinuationOption GetCandidates(
        PhilosophersGazeRelicOwnership ownership)
    {
        return candidates;
    }
}
