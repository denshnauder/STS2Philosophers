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

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
