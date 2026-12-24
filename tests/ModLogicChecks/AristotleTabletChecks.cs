namespace STS2Philosophers;

internal static class AristotleTabletChecks
{
    public static void Run()
    {
        CheckFlowTransitions();
        CheckReferenceVariantState();
        CheckDiagramVariantState();
        CheckContrastVariantState();
        Console.WriteLine("AristotleTabletChecks passed.");
    }

    private static void CheckFlowTransitions()
    {
        Assert(PhilosophersGazeFlowPolicy.GetOptions(PhilosophersGazePage.ARISTOTLE_A).Length == 4);
        Assert(PhilosophersGazeFlowPolicy.GetOptions(PhilosophersGazePage.ARISTOTLE_B).Length == 2);
        Assert(PhilosophersGazeFlowPolicy.GetOptions(PhilosophersGazePage.ARISTOTLE_C).Length == 2);
        Assert(PhilosophersGazeFlowPolicy.GetOptions(PhilosophersGazePage.ARISTOTLE_D).Length == 2);
        Assert(PhilosophersGazeFlowPolicy.GetOptions(PhilosophersGazePage.ARISTOTLE_E).Length == 1);

        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(
            PhilosophersGazePage.ARISTOTLE_B, PhilosophersGazeOption.AristotleTabletReference, out var tB)
            && tB.FinishesEvent && tB.Effect == PhilosophersGazeEffect.ObtainAristotleTabletReference);
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(
            PhilosophersGazePage.ARISTOTLE_C, PhilosophersGazeOption.AristotleTabletDiagram, out var tC)
            && tC.FinishesEvent && tC.Effect == PhilosophersGazeEffect.ObtainAristotleTabletDiagram);
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(
            PhilosophersGazePage.ARISTOTLE_D, PhilosophersGazeOption.AristotleTabletContrast, out var tD)
            && tD.FinishesEvent && tD.Effect == PhilosophersGazeEffect.ObtainAristotleTabletContrast);
        Assert(PhilosophersGazeFlowPolicy.TryGetTransition(
            PhilosophersGazePage.ARISTOTLE_B, PhilosophersGazeOption.AristotleDeclineTablet, out var tDec)
            && tDec.FinishesEvent && tDec.Effect == PhilosophersGazeEffect.None);
    }

    private static void CheckReferenceVariantState()
    {
        var s = new AristotleCategoryTabletState();
        s.BeginCombat();

        // Autoplay or X-cost must not lock tier
        Assert(s.ObserveReferenceCardPlayed(false, true, false, 1) == AristotleReferencePlayOutcome.None);
        Assert(s.ObserveReferenceCardPlayed(true, true, true, 1) == AristotleReferencePlayOutcome.None);
        Assert(s.LockedTierThisTurn == AristotleCostTier.None);

        // Lock 1-cost tier
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 1) == AristotleReferencePlayOutcome.LockedTier);
        Assert(s.LockedTierThisTurn == AristotleCostTier.One && s.RemainingTierCharges == 2);
        Assert(s.CanDiscountReference(true, false, 1));
        Assert(!s.CanDiscountReference(true, false, 2));
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 1) == AristotleReferencePlayOutcome.DiscountConsumed);
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 1) == AristotleReferencePlayOutcome.DiscountConsumed);
        Assert(!s.CanDiscountReference(true, false, 1));

        // Next turn: lock 0-cost tier -> next 2 0-cost cards draw 1 + 4 Stretch
        s.BeginTurn();
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 0) == AristotleReferencePlayOutcome.LockedTier);
        Assert(!s.CanDiscountReference(true, false, 0));
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 0) == AristotleReferencePlayOutcome.ZeroTierDrawAndStretch);
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 0) == AristotleReferencePlayOutcome.ZeroTierDrawAndStretch);
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 0) == AristotleReferencePlayOutcome.None);

        // Next turn: 2+ tier matches both 2 and 3 cost
        s.BeginTurn();
        Assert(s.ObserveReferenceCardPlayed(true, true, false, 2) == AristotleReferencePlayOutcome.LockedTier);
        Assert(s.CanDiscountReference(true, false, 3));
    }

    private static void CheckDiagramVariantState()
    {
        var s = new AristotleCategoryTabletState();
        s.BeginCombat();
        Assert(s.TryClaimDiagramOpening() && !s.TryClaimDiagramOpening());
        Assert(!s.ObserveDiagramCardPlayed(isAttack: false, isSkill: true));
        Assert(!s.ObserveDiagramCardPlayed(isAttack: true, isSkill: false));
        Assert(s.ObserveDiagramCardPlayed(isAttack: false, isSkill: true));
        // Only once per turn
        Assert(!s.ObserveDiagramCardPlayed(isAttack: true, isSkill: false));
        Assert(!s.ObserveDiagramCardPlayed(isAttack: false, isSkill: true));
        s.BeginTurn();
        Assert(!s.ObserveDiagramCardPlayed(isAttack: true, isSkill: false));
        Assert(!s.ObserveDiagramCardPlayed(isAttack: false, isSkill: false)); // Power breaks adjacency
        Assert(!s.ObserveDiagramCardPlayed(isAttack: false, isSkill: true));
    }

    private static void CheckContrastVariantState()
    {
        var s = new AristotleCategoryTabletState();
        s.BeginCombat();
        // 0 == 0 must not trigger
        Assert(!s.EvaluateContrastEndTurn());
        s.ObserveContrastCardPlayed(isAttack: true, isSkill: false);
        Assert(!s.EvaluateContrastEndTurn());
        s.ObserveContrastCardPlayed(isAttack: false, isSkill: true);
        Assert(s.EvaluateContrastEndTurn());
        s.BeginTurn();
        Assert(s.TryClaimContrastNextTurnReward() && !s.TryClaimContrastNextTurnReward());
    }

    private static void Assert(bool condition)
    {
        if (!condition) throw new InvalidOperationException("AristotleTabletChecks assertion failed.");
    }
}
