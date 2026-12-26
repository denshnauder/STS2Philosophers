using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Modding;

namespace STS2Philosophers;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    private const string HarmonyId = "localdeveloper.sts2minimalmod.philosophersgaze";
    private static int _harmonyInitialized;

    public static void Initialize()
    {
        PhilosophyRunStateRitsuStore.Initialize();
        RitsuRunPersistenceProbe.Initialize();

        // Register the event relics for unlock/inspection bookkeeping without placing them in
        // the normal shared or character reward grab bags.
        ModHelper.AddModelToPool<EventRelicPool, KongziMuduo>();
        ModHelper.AddModelToPool<EventRelicPool, KongziQingYuPei>();
        ModHelper.AddModelToPool<EventRelicPool, MengziXiongZhang>();
        ModHelper.AddModelToPool<EventRelicPool, XunziShengMo>();
        ModHelper.AddModelToPool<EventRelicPool, HanFeiZhuBiBu>();
        ModHelper.AddModelToPool<EventRelicPool, MoziMoSeZhuJian>();
        ModHelper.AddModelToPool<EventRelicPool, MoziShouChengTu>();
        ModHelper.AddModelToPool<EventRelicPool, LaoziWuWeiShuJian>();
        ModHelper.AddModelToPool<EventRelicPool, LaoziShuiYu>();
        ModHelper.AddModelToPool<EventRelicPool, QinGuliShouChengXie>();
        ModHelper.AddModelToPool<EventRelicPool, ZhuangziDaHu>();
        ModHelper.AddModelToPool<EventRelicPool, YangzhuQuanShengBi>();
        ModHelper.AddModelToPool<EventRelicPool, HuishiLiWuChou>();
        ModHelper.AddModelToPool<EventRelicPool, HeraclitusLyre>();
        ModHelper.AddModelToPool<EventRelicPool, AnaximenesBreath>();
        ModHelper.AddModelToPool<EventRelicPool, SocratesQuestionCup>();
        ModHelper.AddModelToPool<EventRelicPool, SocratesBalanceWeight>();
        ModHelper.AddModelToPool<EventRelicPool, PlatoCivicSeal>();
        ModHelper.AddModelToPool<EventRelicPool, MontesquieuThreeCabinetCharter>();
        ModHelper.AddModelToPool<EventRelicPool, SmithSpectatorLedger>();
        ModHelper.AddModelToPool<EventRelicPool, ZenoBoltSubKey>();
        ModHelper.AddModelToPool<EventRelicPool, MillFurnaceOrderStub>();
        ModHelper.AddModelToPool<EventRelicPool, AristotleRotationLedger>();
        ModHelper.AddModelToPool<EventRelicPool, VoltaireBannedPamphlet>();
        ModHelper.AddModelToPool<EventRelicPool, MarcusCampaignJournal>();
        ModHelper.AddModelToPool<EventRelicPool, AugustinePromiseWax>();
        ModHelper.AddModelToPool<EventRelicPool, LutherCrossedSignature>();
        ModHelper.AddModelToPool<EventRelicPool, HobbesNightWatchMasterKey>();
        ModHelper.AddModelToPool<EventRelicPool, ArendtBlankSeat>();
        ModHelper.AddModelToPool<EventRelicPool, SpinozaClearLens>();
        ModHelper.AddModelToPool<EventRelicPool, KantCityGateRule>();
        ModHelper.AddModelToPool<EventRelicPool, AquinasSideGateKey>();
        ModHelper.AddModelToPool<EventRelicPool, RawlsVeilCloth>();
        ModHelper.AddModelToPool<EventRelicPool, LockeCargoLedger>();
        ModHelper.AddModelToPool<EventRelicPool, BerkeleySecondObserverSeal>();
        ModHelper.AddModelToPool<EventRelicPool, HumeRouteLedger>();
        ModHelper.AddModelToPool<EventRelicPool, HusserlEpocheClip>();
        ModHelper.AddModelToPool<EventRelicPool, FichteSelfPositedRuler>();
        ModHelper.AddModelToPool<EventRelicPool, HegelMutualHammerMark>();
        ModHelper.AddModelToPool<EventRelicPool, MarxLaborLedger>();
        ModHelper.AddModelToPool<EventRelicPool, HeideggerNotchedHammer>();
        ModHelper.AddModelToPool<EventRelicPool, MerleauPontyBlindCane>();
        ModHelper.AddModelToPool<EventRelicPool, GadamerLayeredBlueprint>();
        ModHelper.AddModelToPool<EventRelicPool, RicoeurDoubleTestimony>();
        ModHelper.AddModelToPool<EventRelicPool, BeauvoirTwoSignatures>();
        ModHelper.AddModelToPool<EventRelicPool, FreudDreamFolder>();
        ModHelper.AddModelToPool<EventRelicPool, LacanRevisedSlip>();
        ModHelper.AddModelToPool<EventRelicPool, ButlerReprintedRegistry>();
        ModHelper.AddModelToPool<EventRelicPool, DescartesThinkingLens>();
        ModHelper.AddModelToPool<EventRelicPool, AristotleCategoryTablet>();
        ModHelper.AddModelToPool<EventRelicPool, FregeTwinStarTag>();
        ModHelper.AddModelToPool<EventRelicPool, GorgiasSealedWaxStamp>();
        ModHelper.AddModelToPool<EventRelicPool, OckhamNameScraper>();
        ModHelper.AddModelToPool<EventRelicPool, RussellDefiniteBadge>();
        ModHelper.AddModelToPool<EventRelicPool, WittgensteinGameRuleCard>();
        ModHelper.AddModelToPool<EventRelicPool, CarnapTranslationTable>();
        ModHelper.AddModelToPool<EventRelicPool, AustinWitnessSeal>();
        ModHelper.AddModelToPool<EventRelicPool, SaussureContrastType>();
        ModHelper.AddModelToPool<EventRelicPool, LeviStraussWovenSpline>();
        ModHelper.AddModelToPool<EventRelicPool, DerridaMarginPencil>();
        ModHelper.AddModelToPool<EventRelicPool, RousseauUncarvedStone>();
        ModHelper.AddModelToPool<EventRelicPool, WollstonecraftCoSeatPass>();
        ModHelper.AddModelToPool<EventRelicPool, HorkheimerPunchCard>();
        ModHelper.AddModelToPool<EventRelicPool, AdornoNotchedRecord>();
        ModHelper.AddModelToPool<EventRelicPool, HabermasCouncilPlacard>();
        ModHelper.AddModelToPool<EventRelicPool, NietzscheRecarvedPriceTag>();
        ModHelper.AddModelToPool<EventRelicPool, FoucaultPeephole>();
        ModHelper.AddModelToPool<EventRelicPool, BenjaminSplicedNegative>();
        ModHelper.AddModelToPool<EventRelicPool, BaconCounterexampleBox>();
        ModHelper.AddModelToPool<EventRelicPool, DiderotWorkshopLooseleaf>();
        ModHelper.AddModelToPool<EventRelicPool, ComteThreeColumnJournal>();
        ModHelper.AddModelToPool<EventRelicPool, KuhnNewScale>();
        ModHelper.AddModelToPool<EventRelicPool, MachiavelliSluiceModel>();
        ModHelper.AddModelToPool<EventRelicPool, SpinozaGrindingFrame>();
        ModHelper.AddModelToPool<EventRelicPool, LeibnizTwinPocketWatch>();
        ModHelper.AddModelToPool<EventRelicPool, AnaximanderUnmarkedBeaker>();
        ModHelper.AddModelToPool<EventRelicPool, SchellingSproutingMold>();
        ModHelper.AddModelToPool<EventRelicPool, DeleuzeRhizomeMap>();
        ModHelper.AddModelToPool<EventRelicPool, ParmenidesFixedCup>();
        ModHelper.AddModelToPool<EventRelicPool, DemocritusVoidBoard>();
        ModHelper.AddModelToPool<EventRelicPool, EmpedoclesFourRootsBox>();
        ModHelper.AddModelToPool<EventRelicPool, EpicurusBreadKnife>();
        ModHelper.AddModelToPool<EventRelicPool, AnaxagorasMixtureVial>();
        ModHelper.AddModelToPool<EventRelicPool, CopernicusHeliocentricAstrolabe>();
        ModHelper.AddModelToPool<EventRelicPool, GalileoInclinedRuler>();
        ModHelper.AddModelToPool<EventRelicPool, NewtonTideRuler>();
        ModHelper.AddModelToPool<EventRelicPool, PopperFalsificationCard>();
        ModHelper.AddModelToPool<EventRelicPool, PeirceTestVial>();
        ModHelper.AddModelToPool<EventRelicPool, JamesBridgePass>();
        ModHelper.AddModelToPool<EventRelicPool, DeweyTrialCharter>();
        ModHelper.AddModelToPool<EventRelicPool, SextusSuspendedScale>();
        ModHelper.AddModelToPool<EventRelicPool, PyrrhoBridgeStaff>();
        ModHelper.AddModelToPool<EventRelicPool, AnselmBlankProofPage>();
        ModHelper.AddModelToPool<EventRelicPool, SchopenhauerReturnReceipt>();
        ModHelper.AddModelToPool<EventRelicPool, CamusDetentionFragment>();
        ModHelper.AddModelToPool<EventRelicPool, KierkegaardBridgeVoucher>();
        ModHelper.AddModelToPool<EventRelicPool, SartreUnsignedPass>();
        ModHelper.AddModelToPool<EventRelicPool, BenthamUtilityBoard>();
        ModHelper.AddModelToPool<EventRelicPool, ProtagorasDualCounter>();
        ModHelper.AddModelToPool<EventRelicPool, DiogenesEmptyPack>();
        ModHelper.AddModelToPool<EventRelicPool, SenecaEveningTablet>();
        ModHelper.AddModelToPool<EventRelicPool, PlotinusLayeredPattern>();

        if (Interlocked.Exchange(ref _harmonyInitialized, 1) == 0)
        {
            new Harmony(HarmonyId).PatchAll(typeof(Entry).Assembly);
        }

        Log.Info("[STS2Philosophers] Initialized successfully. Confucian, Mohist, and Daoist relic prototypes are available for singleplayer testing.");
    }
}
