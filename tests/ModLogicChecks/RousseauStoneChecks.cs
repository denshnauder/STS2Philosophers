using STS2Philosophers;

internal static class RousseauStoneChecks
{
    public static void Run()
    {
        CheckVariantsParse();
        CheckEquality();
        CheckLabor();
        CheckIconoclast();
        CheckEmpirical();
        CheckPreparedness();
        CheckActOneFlow();
        CheckEqualityBranch();
        CheckLaborBranch();
        CheckIconoclastBranch();
        CheckEmpiricalAndPreparednessBranches();
    }

    private static void CheckVariantsParse()
    {
        foreach (RousseauStoneVariant v in Enum.GetValues<RousseauStoneVariant>())
        {
            string enc = RousseauUncarvedStoneState.EncodeVariant(v);
            Assert(RousseauUncarvedStoneState.ParseVariant(enc) == v, $"Round-trip failed for {v}.");
        }
    }

    private static void CheckEquality()
    {
        var s = new RousseauUncarvedStoneState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(!s.TryClaimEqualityTurnStart(10, 6), "Diff 4 must not trigger.");
        Assert(s.TryClaimEqualityTurnStart(6, 3), "Diff 3 must trigger.");
        Assert(!s.TryClaimEqualityTurnStart(5, 5), "Once per turn.");
    }

    private static void CheckLabor()
    {
        var s = new RousseauUncarvedStoneState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(!s.ObserveLaborTurnEnd(1), "Remaining energy > 0 must not arm.");
        Assert(!s.TryClaimLaborNextTurnReward(), "Unarmed must not claim.");
        Assert(s.ObserveLaborTurnEnd(0), "0 energy left must arm.");
        s.BeginTurn();
        Assert(s.TryClaimLaborNextTurnReward(), "Next turn must claim reward.");
        Assert(!s.TryClaimLaborNextTurnReward(), "Claim once.");
    }

    private static void CheckIconoclast()
    {
        var s = new RousseauUncarvedStoneState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(!s.TryClaimIconoclastPlay(1), "Cost 1 must not trigger.");
        Assert(s.TryClaimIconoclastPlay(2), "Cost 2 must trigger.");
        Assert(!s.TryClaimIconoclastPlay(3), "Once per turn.");
    }

    private static void CheckEmpirical()
    {
        var s = new RousseauUncarvedStoneState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(s.TryClaimEmpiricalInspect(), "Empirical inspect once per turn.");
        Assert(!s.TryClaimEmpiricalInspect(), "Not twice.");
    }

    private static void CheckPreparedness()
    {
        var s = new RousseauUncarvedStoneState();
        s.BeginCombat();
        Assert(s.TryClaimPreparednessCombatStart(), "Combat start once.");
        Assert(!s.TryClaimPreparednessCombatStart(), "Not twice.");
        s.BeginTurn();
        Assert(s.TryClaimPreparednessRetain(), "Retain once per turn.");
        Assert(!s.TryClaimPreparednessRetain(), "Not twice.");
    }

    private static void CheckActOneFlow()
    {
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(PhilosophersGazePage.ROUSSEAU_A, PhilosophersGazeOption.RousseauM1, out var t1) && t1.Destination == PhilosophersGazePage.ROUSSEAU_M1, "A -> M1.");
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(PhilosophersGazePage.ROUSSEAU_A, PhilosophersGazeOption.RousseauM2, out var t2) && t2.Destination == PhilosophersGazePage.ROUSSEAU_M2, "A -> M2.");
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(PhilosophersGazePage.ROUSSEAU_A, PhilosophersGazeOption.RousseauG, out var t3) && t3.Destination == PhilosophersGazePage.ROUSSEAU_G, "A -> G.");
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(PhilosophersGazePage.ROUSSEAU_M1, PhilosophersGazeOption.RousseauB, out var t4) && t4.Destination == PhilosophersGazePage.ROUSSEAU_B, "M1 -> B.");
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(PhilosophersGazePage.ROUSSEAU_M2, PhilosophersGazeOption.RousseauF, out var t5) && t5.Destination == PhilosophersGazePage.ROUSSEAU_F, "M2 -> F.");
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(PhilosophersGazePage.ROUSSEAU_B, PhilosophersGazeOption.RousseauStoneEquality, out var t6) && t6.Effect == PhilosophersGazeEffect.ObtainRousseauStoneEquality, "B -> Equality.");
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(PhilosophersGazePage.ROUSSEAU_F, PhilosophersGazeOption.RousseauDeclineStone, out var t7) && t7.Effect == PhilosophersGazeEffect.None, "Decline grants nothing.");
    }

    private static void CheckEqualityBranch()
    {
        var pass = new WollstonecraftCoSeatPassState();
        pass.BeginCombat();
        pass.BeginTurn();
        Assert(!pass.TryClaimFirstUnupgradedPlay(isUpgraded: true), "Upgraded card must not trigger Co-Seat Pass.");
        Assert(pass.TryClaimFirstUnupgradedPlay(isUpgraded: false), "First unupgraded card must trigger Co-Seat Pass.");
        Assert(!pass.TryClaimFirstUnupgradedPlay(isUpgraded: false), "Second unupgraded card same turn must not trigger.");
        pass.BeginTurn();
        Assert(pass.TryClaimFirstUnupgradedPlay(isUpgraded: false), "Next turn resets Co-Seat Pass.");

        // Act 1 ? Wollstonecraft -> Beauvoir Act 2
        var w1 = WollstonecraftAdmissionState.CreateRedesignedAct1("WOLLSTONECRAFT_ADMISSION:1:1");
        Assert(w1.IsUsable(), "Act 1 Wollstonecraft initial state usable.");
        Assert(WollstonecraftAdmissionFlow.TryPrepare(w1, WollstonecraftAdmissionAction.ChooseTearSplitExams), "Act 1 A -> B.");
        WollstonecraftAdmissionFlow.Apply(w1, w1.PendingAction);
        Assert(WollstonecraftAdmissionFlow.TryPrepare(w1, WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass), "Act 1 B -> confirm.");
        WollstonecraftAdmissionFlow.Apply(w1, w1.PendingAction);
        Assert(w1.Closed && w1.GrantsCoSeatPass && w1.OpensBeauvoirAct2 && !w1.OpensBeauvoirAct3 && w1.IsUsable(), "Act 1 confirm state.");

        // Act 2 fixed Wollstonecraft -> Beauvoir Act 3 (both B and C)
        var w2 = WollstonecraftAdmissionState.CreateRedesignedAct2("WOLLSTONECRAFT_ADMISSION:2:2");
        Assert(WollstonecraftAdmissionFlow.TryPrepare(w2, WollstonecraftAdmissionAction.ChooseFundCatchup), "Act 2 A -> C.");
        WollstonecraftAdmissionFlow.Apply(w2, w2.PendingAction);
        Assert(WollstonecraftAdmissionFlow.TryPrepare(w2, WollstonecraftAdmissionAction.ConfirmAct2CatchupAdopt), "Act 2 C -> adopt.");
        WollstonecraftAdmissionFlow.Apply(w2, w2.PendingAction);
        Assert(w2.Closed && !w2.GrantsCoSeatPass && w2.OpensBeauvoirAct3 && w2.IsUsable(), "Act 2 C opens Beauvoir Act 3 keeping stone.");

        // Act 2 fixed Beauvoir -> Butler Act 3
        var b2 = BeauvoirOtherState.CreateRedesignedAct2("BEAUVOIR_OTHER:1:2");
        Assert(BeauvoirOtherFlow.TryPrepare(b2, BeauvoirOtherAction.ChooseAuditRollCall), "Beauvoir Act 2 A -> B.");
        BeauvoirOtherFlow.Apply(b2, b2.PendingAction);
        Assert(BeauvoirOtherFlow.TryPrepare(b2, BeauvoirOtherAction.ConfirmShiftToNormRepetition), "Beauvoir Act 2 B -> confirm.");
        BeauvoirOtherFlow.Apply(b2, b2.PendingAction);
        Assert(b2.Closed && b2.GrantsTwoSignatures && b2.OpensButlerAct3 && b2.IsUsable(), "Beauvoir Act 2 opens Butler Act 3.");

        // Act 3 Butler alt opening
        var bt = ButlerAddressState.CreateRedesignedAct3("BUTLER_ADDRESS:1:3", fromBeauvoirOrFoucault: true);
        Assert(bt.FromBeauvoirOrFoucault && !bt.FromLacan && bt.IsUsable(), "Butler alt opening usable.");
    }

    private static void CheckLaborBranch()
    {
        var punch = new HorkheimerPunchCardState();
        punch.BeginCombat();
        punch.BeginTurn();
        Assert(punch.TryClaimTurnEnd(), "Punch card triggers once per turn end.");
        Assert(!punch.TryClaimTurnEnd(), "Punch card does not double trigger.");
        punch.BeginTurn();
        Assert(punch.TryClaimTurnEnd(), "Punch card resets next turn.");

        var record = new AdornoNotchedRecordState();
        record.BeginCombat();
        record.BeginTurn();
        Assert(record.RecordCardName("STRIKE") == (true, false), "1st distinct name.");
        Assert(record.RecordCardName("STRIKE") == (false, false), "Duplicate name ignored.");
        Assert(record.RecordCardName("DEFEND") == (true, false), "2nd distinct name.");
        Assert(record.RecordCardName("BASH") == (true, false), "3rd distinct name.");
        Assert(record.RecordCardName("POMMEL") == (true, true), "4th distinct name triggers draw-pile pick.");
        Assert(record.RecordCardName("SHURG") == (true, false), "5th distinct name gives buff only.");

        var placard = new HabermasCouncilPlacardState();
        placard.BeginCombat();
        Assert(placard.TryClaimCombatStart(), "Placard combat start once.");
        Assert(!placard.TryClaimCombatStart(), "Placard combat start not twice.");
        placard.BeginTurn();
        Assert(placard.TryClaimCardType(1), "Attack type first time.");
        Assert(!placard.TryClaimCardType(1), "Attack type second time ignored.");
        Assert(placard.TryClaimCardType(2), "Skill type first time.");
        Assert(placard.TryClaimCardType(3), "Power type first time.");

        // Marx Act 1 ? -> Horkheimer Act 2 -> Adorno / Habermas Act 3
        var m1 = MarxAlienationState.CreateRedesignedAct1("MARX_ALIENATION:1:1");
        Assert(MarxAlienationFlow.TryPrepare(m1, MarxAlienationAction.ChooseAct1AuditLedger), "Marx Act 1 A -> B.");
        MarxAlienationFlow.Apply(m1, m1.PendingAction);
        Assert(MarxAlienationFlow.TryPrepare(m1, MarxAlienationAction.ConfirmAct1LaborLedger), "Marx Act 1 B -> confirm.");
        MarxAlienationFlow.Apply(m1, m1.PendingAction);
        Assert(m1.Closed && m1.GrantsLaborLedger && m1.OpensHorkheimerAct2 && m1.IsUsable(), "Marx Act 1 opens Horkheimer Act 2.");

        var h2 = HorkheimerReasonState.CreateRedesignedAct2("HORKHEIMER_REASON:1:2");
        Assert(HorkheimerReasonFlow.TryPrepare(h2, HorkheimerReasonAction.ChooseAct2NegativeCritique), "Horkheimer Act 2 A -> B.");
        HorkheimerReasonFlow.Apply(h2, h2.PendingAction);
        Assert(HorkheimerReasonFlow.TryPrepare(h2, HorkheimerReasonAction.ConfirmAct2PunchCard), "Horkheimer Act 2 B -> confirm.");
        HorkheimerReasonFlow.Apply(h2, h2.PendingAction);
        Assert(h2.Closed && h2.GrantsPunchCard && h2.OpensAdornoAct3 && !h2.OpensHabermasAct3 && h2.IsUsable(), "Horkheimer Act 2 B opens Adorno Act 3.");

        var ad = AdornoNegativeState.CreateRedesignedAct3("ADORNO_NEGATIVE:1:3");
        Assert(AdornoNegativeFlow.TryPrepare(ad, AdornoNegativeAction.ChooseKeepNegativeCritique), "Adorno A -> B.");
        AdornoNegativeFlow.Apply(ad, ad.PendingAction);
        Assert(AdornoNegativeFlow.TryPrepare(ad, AdornoNegativeAction.ConfirmNotchedRecord), "Adorno B -> confirm.");
        AdornoNegativeFlow.Apply(ad, ad.PendingAction);
        Assert(ad.Closed && ad.GrantsNotchedRecord && ad.IsUsable(), "Adorno grants Notched Record.");

        var hb = HabermasCommunicationState.CreateRedesignedAct3("HABERMAS_COMMUNICATION:1:3");
        Assert(HabermasCommunicationFlow.TryPrepare(hb, HabermasCommunicationAction.ChooseDiscourseNorms), "Habermas A -> C.");
        HabermasCommunicationFlow.Apply(hb, hb.PendingAction);
        Assert(HabermasCommunicationFlow.TryPrepare(hb, HabermasCommunicationAction.ConfirmDiscourseNorms), "Habermas C -> confirm.");
        HabermasCommunicationFlow.Apply(hb, hb.PendingAction);
        Assert(hb.Closed && hb.GrantsColorlessCard && hb.IsUsable(), "Habermas C grants colorless card.");
    }

    private static void CheckIconoclastBranch()
    {
        Assert(NietzscheRecarvedPriceTagState.DiscountPrice(100m) == 75m, "25% discount on 100.");
        var tag = new NietzscheRecarvedPriceTagState();
        tag.BeginCombat();
        tag.BeginTurn();
        Assert(!tag.TryClaimLowCostAttack(isAttack: false, costsX: false, canonicalCost: 1), "Skill must not trigger.");
        Assert(!tag.TryClaimLowCostAttack(isAttack: true, costsX: false, canonicalCost: 2), "Cost 2 attack must not trigger.");
        Assert(tag.TryClaimLowCostAttack(isAttack: true, costsX: false, canonicalCost: 1), "Cost 1 attack triggers.");
        Assert(!tag.TryClaimLowCostAttack(isAttack: true, costsX: false, canonicalCost: 0), "Once per turn.");

        var peep = new FoucaultPeepholeState();
        peep.BeginCombat();
        peep.BeginTurn();
        Assert(peep.EvaluateTurnStart(2, 3) == (8m, 12m, 2), "2 attacking + 3 non-attacking -> 8 plating, 12 vigor, draw capped at 2.");
        Assert(peep.EvaluateTurnStart(1, 1) == (0m, 0m, 0), "Once per turn.");

        var neg = new BenjaminSplicedNegativeState();
        neg.BeginCombat();
        neg.BeginTurn();
        Assert(neg.TryClaimTurnEnd(), "Turn end once.");
        neg.ArmNextTurnStretch();
        neg.BeginTurn();
        Assert(neg.TryConsumeNextTurnStretch(), "Consumes next turn stretch.");
        Assert(!neg.TryConsumeNextTurnStretch(), "Consumes once.");

        // Nietzsche Act 1 ? -> Foucault Act 2 -> Benjamin preserves Foucault's Act 3 target
        var n1 = NietzscheRevaluationState.CreateRedesignedAct1("NIETZSCHE_REVALUATION:1:1");
        Assert(NietzscheRevaluationFlow.TryPrepare(n1, NietzscheRevaluationAction.ChooseAct1QuestionVirtue), "N1 A -> B.");
        NietzscheRevaluationFlow.Apply(n1, n1.PendingAction);
        Assert(NietzscheRevaluationFlow.TryPrepare(n1, NietzscheRevaluationAction.ConfirmAct1PriceTag), "N1 B -> confirm.");
        NietzscheRevaluationFlow.Apply(n1, n1.PendingAction);
        Assert(n1.Closed && n1.GrantsPriceTag && n1.OpensFoucaultAct2 && n1.IsUsable(), "N1 opens Foucault Act 2.");

        var f2 = FoucaultPowerState.CreateRedesignedAct2("FOUCAULT_POWER:1:2");
        Assert(FoucaultPowerFlow.TryPrepare(f2, FoucaultPowerAction.ChooseAct2RemovePeephole), "F2 A -> B.");
        FoucaultPowerFlow.Apply(f2, f2.PendingAction);
        Assert(FoucaultPowerFlow.TryPrepare(f2, FoucaultPowerAction.ConfirmAct2Peephole), "F2 B -> confirm.");
        FoucaultPowerFlow.Apply(f2, f2.PendingAction);
        Assert(f2.Closed && f2.GrantsPeephole && f2.OpensArendtAct3 && !f2.OpensButlerAct3 && f2.OpensBenjaminPool && f2.IsUsable(), "F2 B opens Arendt + Benjamin pool.");

        var bj = BenjaminHistoryState.CreateRedesignedAct2("BENJAMIN_HISTORY:1:2");
        Assert(BenjaminHistoryFlow.TryPrepare(bj, BenjaminHistoryAction.ChooseSpliceFragments), "BJ A -> B.");
        BenjaminHistoryFlow.Apply(bj, bj.PendingAction);
        Assert(BenjaminHistoryFlow.TryPrepare(bj, BenjaminHistoryAction.ConfirmSplicedNegative), "BJ B -> confirm.");
        BenjaminHistoryFlow.Apply(bj, bj.PendingAction);
        Assert(bj.Closed && bj.GrantsSplicedNegative && bj.IsUsable(), "BJ B grants Spliced Negative.");
        Assert(f2.OpensArendtAct3 && !f2.OpensButlerAct3, "Benjamin does not alter Foucault's Act 3 target.");
    }

    private static void CheckEmpiricalAndPreparednessBranches()
    {
        var box = new BaconCounterexampleBoxState();
        box.BeginCombat();
        box.BeginTurn();
        Assert(box.TryClaimTurnDraw(), "Bacon box once per turn.");
        Assert(!box.TryClaimTurnDraw(), "Not twice.");
        Assert(BaconCounterexampleBoxState.ShouldGrantDifferentTypeBonus(1, 2), "Different types trigger.");
        Assert(!BaconCounterexampleBoxState.ShouldGrantDifferentTypeBonus(1, 1), "Same type does not trigger.");

        Assert(DiderotWorkshopLooseleafState.ComputeTurnStartBonus(5) == (2m, 2m), "5 upgraded commons -> 1 stack.");
        Assert(DiderotWorkshopLooseleafState.ComputeTurnStartBonus(6) == (4m, 4m), "6 upgraded commons -> 2 stacks.");

        var comte = new ComteThreeColumnJournalState();
        comte.BeginCombat();
        Assert(!comte.ObserveCardType(true, false, false), "Attack 1/3.");
        Assert(!comte.ObserveCardType(false, true, false), "Skill 2/3.");
        Assert(comte.ObserveCardType(false, false, true), "Power 3/3 completes & resets.");
        Assert(comte.CompletedColumns == 0, "Resets to 0 after completion.");

        var kuhn = new KuhnNewScaleState();
        kuhn.BeginCombat();
        Assert(kuhn.TryClaimCombatStartUpgrade(), "Upgrade once at combat start.");
        kuhn.BeginTurn();
        Assert(!kuhn.TryClaimLowCostPlay(2), "Cost 2 does not trigger.");
        Assert(kuhn.TryClaimLowCostPlay(1), "Cost 1 triggers.");
        Assert(!kuhn.TryClaimLowCostPlay(0), "Once per turn.");

        var sluice = new MachiavelliSluiceModelState();
        sluice.BeginCombat();
        sluice.BeginTurn();
        Assert(sluice.TryClaimTurnEnd(), "Turn end once.");
        sluice.RecordRetainedCards(2);
        sluice.BeginTurn();
        Assert(sluice.EvaluateTurnStart(anyEnemyAttacking: true) == (true, 2), "Attacking enemy grants thorns + 2 retained energy.");
        Assert(sluice.EvaluateTurnStart(anyEnemyAttacking: true) == (false, 0), "Once per turn.");

        // Bacon Act 1 ? -> Comte Act 2 -> Kuhn Act 3
        var b1 = BaconSampleLedgerState.CreateRedesignedAct1("BACON_SAMPLE_LEDGER:1:1");
        Assert(BaconSampleLedgerFlow.TryPrepare(b1, BaconSampleLedgerAction.ChooseAct1TestWells), "B1 A -> B.");
        BaconSampleLedgerFlow.Apply(b1, b1.PendingAction);
        Assert(BaconSampleLedgerFlow.TryPrepare(b1, BaconSampleLedgerAction.ConfirmAct1CounterexampleBox), "B1 B -> confirm.");
        BaconSampleLedgerFlow.Apply(b1, b1.PendingAction);
        Assert(b1.Closed && b1.GrantsCounterexampleBox && b1.OpensComteAct2 && b1.IsUsable(), "B1 opens Comte Act 2.");

        var c2 = ComtePositivismState.CreateRedesignedAct2("COMTE_POSITIVISM:1:2");
        Assert(ComtePositivismFlow.TryPrepare(c2, ComtePositivismAction.ChooseAct2StageModel), "C2 A -> B.");
        ComtePositivismFlow.Apply(c2, c2.PendingAction);
        Assert(ComtePositivismFlow.TryPrepare(c2, ComtePositivismAction.ConfirmAct2ThreeColumnJournal), "C2 B -> confirm.");
        ComtePositivismFlow.Apply(c2, c2.PendingAction);
        Assert(c2.Closed && c2.GrantsThreeColumnJournal && c2.OpensKuhnAct3 && c2.IsUsable(), "C2 opens Kuhn Act 3.");

        var k3 = KuhnParadigmState.CreateRedesignedAct3("KUHN_PARADIGM:1:3", KuhnParadigmState.ComteCompletionEdgeId);
        Assert(KuhnParadigmFlow.TryPrepare(k3, KuhnParadigmAction.ChooseNewScale), "K3 A -> B.");
        KuhnParadigmFlow.Apply(k3, k3.PendingAction);
        Assert(KuhnParadigmFlow.TryPrepare(k3, KuhnParadigmAction.ConfirmNewScale), "K3 B -> confirm.");
        KuhnParadigmFlow.Apply(k3, k3.PendingAction);
        Assert(k3.Closed && k3.GrantsNewScale && k3.Cost == 75m && k3.IsUsable(), "K3 costs 75g and grants New Scale.");

        // Machiavelli Act 2 -> Act 3
        var m2 = MachiavelliFloodPreparationState.CreateRedesignedAct2("MACHIAVELLI_FLOOD_PREPARATION:1:2");
        Assert(MachiavelliFloodPreparationFlow.TryPrepare(m2, MachiavelliFloodPreparationAction.ChooseReinforceDike), "M2 A -> B.");
        MachiavelliFloodPreparationFlow.Apply(m2, m2.PendingAction);
        Assert(MachiavelliFloodPreparationFlow.TryPrepare(m2, MachiavelliFloodPreparationAction.ConfirmSluiceModel), "M2 B -> confirm.");
        MachiavelliFloodPreparationFlow.Apply(m2, m2.PendingAction);
        Assert(m2.Closed && m2.GrantsSluiceModel && m2.OpensFortuneAfterAct3 && m2.IsUsable(), "M2 opens Machiavelli Act 3.");

        var m3 = MachiavelliFortuneAfterState.CreateRedesignedAct3("MACHIAVELLI_FORTUNE_AFTER:1:3");
        Assert(MachiavelliFortuneAfterFlow.TryPrepare(m3, MachiavelliFortuneAfterAction.ChooseAdaptNewChannel), "M3 A -> C.");
        MachiavelliFortuneAfterFlow.Apply(m3, m3.PendingAction);
        Assert(MachiavelliFortuneAfterFlow.TryPrepare(m3, MachiavelliFortuneAfterAction.ConfirmAdaptNewChannel), "M3 C -> confirm.");
        MachiavelliFortuneAfterFlow.Apply(m3, m3.PendingAction);
        Assert(m3.Closed && m3.GrantsDeckTransform && m3.IsUsable(), "M3 C grants deck transform.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
