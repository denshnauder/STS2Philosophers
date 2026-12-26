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

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
