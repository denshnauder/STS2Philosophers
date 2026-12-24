using STS2Philosophers;

internal static class AristotleBLineChecks
{
    public static void Run()
    {
        CheckFregeTwinStarTagState();
        CheckGorgiasSealedWaxStampState();
        CheckOckhamNameScraperState();
        CheckRussellDefiniteBadgeState();
        CheckFregeRedesignedFlows();
        CheckGorgiasAndOckhamRedesignedFlows();
        CheckRussellRedesignedFlows();
    }

    private static void CheckFregeTwinStarTagState()
    {
        var s = new FregeTwinStarTagState();
        s.BeginCombat();
        s.BeginTurn();
        object enemy1 = new();
        object enemy2 = new();

        Assert(!s.WouldTriggerSecondDifferentAttack(enemy1, "STRIKE"), "First attack must not boost.");
        Assert(!s.ObserveAttackPlayed(enemy1, "STRIKE"), "First attack on enemy1 must not trigger.");
        Assert(!s.WouldTriggerSecondDifferentAttack(enemy1, "STRIKE"), "Same-named second attack must not boost.");
        Assert(!s.ObserveAttackPlayed(enemy1, "STRIKE"), "Same-named second attack must not trigger.");
        Assert(!s.WouldTriggerSecondDifferentAttack(enemy2, "BASH"), "First attack on enemy2 must not boost.");
        Assert(s.WouldTriggerSecondDifferentAttack(enemy1, "BASH"), "2nd differently-named attack on enemy1 must boost.");
        Assert(s.ObserveAttackPlayed(enemy1, "BASH"), "2nd differently-named attack on enemy1 must trigger.");
        Assert(!s.WouldTriggerSecondDifferentAttack(enemy1, "CLEAVE"), "Only once per turn.");
        Assert(!s.ObserveAttackPlayed(enemy1, "CLEAVE"), "3rd attack must not trigger again.");

        s.BeginTurn();
        Assert(!s.TriggeredThisTurn, "BeginTurn must reset trigger.");
    }

    private static void CheckGorgiasSealedWaxStampState()
    {
        var s = new GorgiasSealedWaxStampState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(s.TryClaimTurnDeclaration(), "First declaration in turn must succeed.");
        Assert(!s.TryClaimTurnDeclaration(), "Second declaration in same turn must fail.");
        s.BeginTurn();
        Assert(s.TryClaimTurnDeclaration(), "Next turn declaration must succeed.");
    }

    private static void CheckOckhamNameScraperState()
    {
        var s = new OckhamNameScraperState();
        s.BeginCombat();
        Assert(s.TryClaimCombatStartTrim(), "Combat start trim must succeed once.");
        Assert(!s.TryClaimCombatStartTrim(), "Combat start trim must not repeat in same combat.");

        s.BeginTurn();
        Assert(!s.TryClaimTurnStartBonus(16), "16 cards must not trigger bonus.");
        Assert(s.TryClaimTurnStartBonus(15), "15 cards must trigger bonus.");
        Assert(!s.TryClaimTurnStartBonus(12), "Bonus must trigger at most once per turn.");
        s.BeginTurn();
        Assert(s.TryClaimTurnStartBonus(10), "Next turn with <= 15 cards must trigger.");
    }

    private static void CheckRussellDefiniteBadgeState()
    {
        Assert(RussellDefiniteBadgeState.ParseVariant("LOGICAL_ATOMISM") == RussellDefiniteBadgeVariant.LogicalAtomism, "Atomism parse.");
        Assert(RussellDefiniteBadgeState.ParseVariant("DEFINITE_DESCRIPTION") == RussellDefiniteBadgeVariant.DefiniteDescription, "Definite parse.");
        var s = new RussellDefiniteBadgeState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(s.TryClaimDefiniteFirstPlay(), "Definite first play must claim once.");
        Assert(!s.TryClaimDefiniteFirstPlay(), "Definite must not trigger twice in same turn.");
        Assert(s.TryClaimAtomismCombatStart(), "Atomism combat start must claim once.");
        Assert(!s.TryClaimAtomismCombatStart(), "Atomism combat start must not repeat.");
    }

    private static void CheckFregeRedesignedFlows()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        var journey = new WesternJourneyState { CurrentNodeId = FregeSenseState.SourceNodeId, LastFixedAct = 1 };

        // Act 1 ? accept
        var act1 = FregeSenseState.CreateRedesignedAt("FREGE_SENSE:1:1", 1);
        Assert(act1.IsUsable() && act1.Stage == FregeSenseStage.Act1Invitation, "Act 1 Frege initial stage.");
        Assert(FregeSenseFlow.TryPrepare(act1, FregeSenseAction.Act1Align)
            && FregeSenseFlow.TryCommitPending(act1, journey, graph)
            && act1.Stage == FregeSenseStage.Act1Aligned, "Act 1 Frege -> Page B.");
        Assert(FregeSenseFlow.TryPrepare(act1, FregeSenseAction.ConfirmAct1Align)
            && FregeSenseFlow.TryCommitPending(act1, journey, graph)
            && act1.Closed && act1.Adopted && act1.GrantsTwinStarTag, "Act 1 Frege B confirm grants tag.");

        // Act 2 fixed script path (adopts without replacing relic)
        var act2 = FregeSenseState.CreateRedesignedAt("FREGE_SENSE:1:2", 2);
        Assert(FregeSenseFlow.TryPrepare(act2, FregeSenseAction.Act2Script)
            && FregeSenseFlow.TryCommitPending(act2, journey, graph)
            && act2.Stage == FregeSenseStage.Act2ScriptResult, "Act 2 Frege -> Page C.");
        Assert(FregeSenseFlow.TryPrepare(act2, FregeSenseAction.ConfirmAct2Script)
            && FregeSenseFlow.TryCommitPending(act2, journey, graph)
            && act2.Closed && act2.Adopted && !act2.GrantsTwinStarTag, "Act 2 Frege C adopts without tag.");
    }

    private static void CheckGorgiasAndOckhamRedesignedFlows()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        var journey = new WesternJourneyState { CurrentNodeId = GorgiasSpeechInquiryState.RequiredNodeId, LastFixedAct = 1 };

        var gorgias = GorgiasSpeechInquiryState.CreateRedesigned("GORGIAS_SPEECH_INQUIRY:1:1");
        Assert(GorgiasSpeechInquiryFlow.TryPrepare(gorgias, GorgiasSpeechInquiryAction.RecordRhetoric)
            && GorgiasSpeechInquiryFlow.TryCommitPending(gorgias, journey)
            && gorgias.Stage == GorgiasSpeechInquiryStage.RedesignRecord, "Gorgias -> Page B.");
        Assert(GorgiasSpeechInquiryFlow.TryPrepare(gorgias, GorgiasSpeechInquiryAction.SaveBoundaryRecord)
            && GorgiasSpeechInquiryFlow.TryCommitPending(gorgias, journey)
            && gorgias.Closed && gorgias.SavedBoundaryRecord && gorgias.GrantsWaxStamp, "Gorgias B saves record and grants wax stamp.");

        var ockham = OckhamNamesInquiryState.CreateRedesigned("OCKHAM_NAMES_INQUIRY:1:2", gorgias.InstanceId);
        Assert(OckhamNamesInquiryFlow.IsRouteConsistent(ockham, journey, gorgias), "Ockham consistent after Gorgias record.");
        Assert(OckhamNamesInquiryFlow.TryPrepare(ockham, OckhamNamesAction.ShaveUniversals)
            && OckhamNamesInquiryFlow.TryCommitPending(ockham, journey, gorgias, graph)
            && ockham.Stage == OckhamNamesStage.RedesignShave, "Ockham -> Page B.");
        Assert(OckhamNamesInquiryFlow.TryPrepare(ockham, OckhamNamesAction.AdoptScraper)
            && OckhamNamesInquiryFlow.TryCommitPending(ockham, journey, gorgias, graph)
            && ockham.Closed && ockham.GrantsNameScraper, "Ockham B grants Name Scraper.");
    }

    private static void CheckRussellRedesignedFlows()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        var journey = new WesternJourneyState { CurrentNodeId = RussellAnalysisState.SourceNodeId, LastFixedAct = 2 };

        var act2 = RussellAnalysisState.CreateRedesignedAt("RUSSELL_ANALYSIS:1:2", 2);
        Assert(RussellAnalysisFlow.TryPrepare(act2, RussellAnalysisAction.Act2Describe)
            && RussellAnalysisFlow.TryCommitPending(act2, journey, graph)
            && act2.Stage == RussellAnalysisStage.Act2Description, "Act 2 Russell -> Page B.");
        Assert(RussellAnalysisFlow.TryPrepare(act2, RussellAnalysisAction.ConfirmAct2Description)
            && RussellAnalysisFlow.TryCommitPending(act2, journey, graph)
            && act2.Closed && act2.Adopted
            && act2.GrantedBadgeVariant == RussellDefiniteBadgeVariant.DefiniteDescription,
            "Act 2 Russell B grants DefiniteDescription badge.");

        var act3 = RussellAnalysisState.CreateRedesignedAt("RUSSELL_ANALYSIS:1:3", 3);
        Assert(RussellAnalysisFlow.TryPrepare(act3, RussellAnalysisAction.Act3AtomismChoice)
            && RussellAnalysisFlow.TryCommitPending(act3, journey, graph)
            && act3.Stage == RussellAnalysisStage.Act3Atomism, "Act 3 Russell -> Page C.");
        Assert(RussellAnalysisFlow.Options(act3.Stage).Count == 1, "Act 3 Russell Page C has exactly 1 option per canvas.");
        Assert(RussellAnalysisFlow.TryPrepare(act3, RussellAnalysisAction.ConfirmAct3Atomism)
            && RussellAnalysisFlow.TryCommitPending(act3, journey, graph)
            && act3.Closed && act3.Adopted
            && act3.GrantedBadgeVariant == RussellDefiniteBadgeVariant.LogicalAtomism,
            "Act 3 Russell C grants LogicalAtomism badge.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
