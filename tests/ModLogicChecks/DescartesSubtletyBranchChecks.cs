using System.Text.Json;

namespace STS2Philosophers;

internal static class DescartesSubtletyBranchChecks
{
    public static void Run()
    {
        CheckFreudFlows();
        CheckLacanFlows();
        CheckButlerFlow();
        CheckRelicStates();
        Console.WriteLine("DescartesSubtletyBranchChecks passed.");
    }

    private static void CheckFreudFlows()
    {
        var graph = WesternRouteGraph.LoadEmbedded();
        var j = new WesternJourneyState { CurrentNodeId = FreudUnconsciousState.SourceNodeId, LastFixedAct = 1 };

        // Act 1 ? Freud: 2 options on Page A; B -> DreamFolder + OpensLacanAct2
        var act1B = FreudUnconsciousState.CreateRedesignedAt("FREUD_UNCONSCIOUS:1:1", 1);
        Assert(FreudUnconsciousFlow.Options(act1B.Stage).Count == 2);
        Assert(FreudUnconsciousFlow.TryPrepare(act1B, FreudUnconsciousAction.ChooseAct1ProbeSlip)
            && FreudUnconsciousFlow.TryCommitPending(act1B, j, graph));
        Assert(FreudUnconsciousFlow.TryPrepare(act1B, FreudUnconsciousAction.ConfirmAct1RecordSlip)
            && FreudUnconsciousFlow.TryCommitPending(act1B, j, graph));
        Assert(act1B.Closed && act1B.GrantsDreamFolder && act1B.OpensLacanAct2);

        // Act 1 ? Freud: C -> Decline closes so Act 2 does not repeat
        var act1C = FreudUnconsciousState.CreateRedesignedAt("FREUD_UNCONSCIOUS:2:1", 1);
        Assert(FreudUnconsciousFlow.TryPrepare(act1C, FreudUnconsciousAction.ChooseAct1IgnoreSlip)
            && FreudUnconsciousFlow.TryCommitPending(act1C, j, graph));
        Assert(FreudUnconsciousFlow.TryPrepare(act1C, FreudUnconsciousAction.ConfirmAct1Decline)
            && FreudUnconsciousFlow.TryCommitPending(act1C, j, graph));
        Assert(act1C.Closed && act1C.FixedDeclined && !act1C.GrantsDreamFolder && !act1C.OpensLacanAct2);

        // Act 2 fixed Freud: B -> DreamFolder + OpensLacanAct3; C -> Keep lens + OpensLacanAct3
        var act2B = FreudUnconsciousState.CreateRedesignedAt("FREUD_UNCONSCIOUS:3:2", 2);
        Assert(FreudUnconsciousFlow.TryPrepare(act2B, FreudUnconsciousAction.ChooseAct2DecodeDream)
            && FreudUnconsciousFlow.TryCommitPending(act2B, j, graph));
        Assert(FreudUnconsciousFlow.TryPrepare(act2B, FreudUnconsciousAction.ConfirmAct2DreamRewrite)
            && FreudUnconsciousFlow.TryCommitPending(act2B, j, graph));
        Assert(act2B.Closed && act2B.GrantsDreamFolder && act2B.OpensLacanAct3);

        var act2C = FreudUnconsciousState.CreateRedesignedAt("FREUD_UNCONSCIOUS:4:2", 2);
        Assert(FreudUnconsciousFlow.TryPrepare(act2C, FreudUnconsciousAction.ChooseAct2CombineSlips)
            && FreudUnconsciousFlow.TryCommitPending(act2C, j, graph));
        Assert(FreudUnconsciousFlow.TryPrepare(act2C, FreudUnconsciousAction.ConfirmAct2UnconsciousReading)
            && FreudUnconsciousFlow.TryCommitPending(act2C, j, graph));
        Assert(act2C.Closed && !act2C.GrantsDreamFolder && act2C.OpensLacanAct3);
    }

    private static void CheckLacanFlows()
    {
        var graph = WesternRouteGraph.LoadEmbedded();
        var j = new WesternJourneyState { CurrentNodeId = LacanSignifierState.SourceNodeId, LastFixedAct = 2 };

        // Act 2 B -> RevisedSlip + OpensButlerAct3
        var l2B = LacanSignifierState.CreateRedesignedAt("LACAN_SIGNIFIER:1:2", 2);
        Assert(LacanSignifierFlow.TryPrepare(l2B, LacanSignifierAction.ChooseAct2TraceRegistry)
            && LacanSignifierFlow.TryCommitPending(l2B, j, graph));
        Assert(LacanSignifierFlow.TryPrepare(l2B, LacanSignifierAction.ConfirmAct2TurnNormRepetition)
            && LacanSignifierFlow.TryCommitPending(l2B, j, graph));
        Assert(l2B.Closed && l2B.GrantsRevisedSlip && l2B.OpensButlerAct3);

        // Act 2 C -> DeckRemoval, does NOT open Butler
        var l2C = LacanSignifierState.CreateRedesignedAt("LACAN_SIGNIFIER:2:2", 2);
        Assert(LacanSignifierFlow.TryPrepare(l2C, LacanSignifierAction.ChooseAct2LeaveDoubtBlank)
            && LacanSignifierFlow.TryCommitPending(l2C, j, graph));
        Assert(LacanSignifierFlow.TryPrepare(l2C, LacanSignifierAction.ConfirmAct2KeepUnverifiedGap)
            && LacanSignifierFlow.TryCommitPending(l2C, j, graph));
        Assert(l2C.Closed && l2C.GrantsDeckRemoval && !l2C.OpensButlerAct3);

        // Act 3 B -> RevisedSlip (terminal)
        var l3B = LacanSignifierState.CreateRedesignedAt("LACAN_SIGNIFIER:3:3", 3);
        Assert(LacanSignifierFlow.TryPrepare(l3B, LacanSignifierAction.ChooseAct3SplitLines)
            && LacanSignifierFlow.TryCommitPending(l3B, j, graph));
        Assert(LacanSignifierFlow.TryPrepare(l3B, LacanSignifierAction.ConfirmAct3SplitSpeakerSignifier)
            && LacanSignifierFlow.TryCommitPending(l3B, j, graph));
        Assert(l3B.Closed && l3B.GrantsRevisedSlip && !l3B.OpensButlerAct3);
    }

    private static void CheckButlerFlow()
    {
        var graph = WesternRouteGraph.LoadEmbedded();
        var j = new WesternJourneyState { CurrentNodeId = ButlerAddressState.LacanSourceNodeId, LastFixedAct = 3 };

        // Page B must keep 2 options (Reregister + Farewell) and charge 0 gold
        var b1 = ButlerAddressState.CreateRedesignedAct3("BUTLER_ADDRESS:1:3");
        Assert(ButlerAddressFlow.TryPrepare(b1, ButlerAddressAction.ChooseReprintNewColumns)
            && ButlerAddressFlow.TryCommitPending(b1, j, graph));
        Assert(ButlerAddressFlow.Options(b1.Stage).Count == 2);
        Assert(ButlerAddressFlow.TryPrepare(b1, ButlerAddressAction.ConfirmReregister)
            && ButlerAddressFlow.TryCommitPending(b1, j, graph));
        Assert(b1.Closed && b1.GrantsReprintedRegistry && b1.Cost == 0m);

        var roundTrip = JsonSerializer.Deserialize<ButlerAddressState>(JsonSerializer.Serialize(b1));
        Assert(roundTrip is not null && roundTrip.IsUsable() && roundTrip.GrantsReprintedRegistry);

        // Page B farewell keeps current relic
        var b2 = ButlerAddressState.CreateRedesignedAct3("BUTLER_ADDRESS:2:3");
        Assert(ButlerAddressFlow.TryPrepare(b2, ButlerAddressAction.ChooseReprintNewColumns)
            && ButlerAddressFlow.TryCommitPending(b2, j, graph));
        Assert(ButlerAddressFlow.TryPrepare(b2, ButlerAddressAction.ConfirmFarewellFromReregister)
            && ButlerAddressFlow.TryCommitPending(b2, j, graph));
        Assert(b2.Closed && b2.FixedDeclined && !b2.GrantsReprintedRegistry);

        // Page C upgrades 1 card
        var b3 = ButlerAddressState.CreateRedesignedAct3("BUTLER_ADDRESS:3:3");
        Assert(ButlerAddressFlow.TryPrepare(b3, ButlerAddressAction.ChooseSelfDeclaredProcess)
            && ButlerAddressFlow.TryCommitPending(b3, j, graph));
        Assert(ButlerAddressFlow.TryPrepare(b3, ButlerAddressAction.ConfirmSelfDeclaredProcess)
            && ButlerAddressFlow.TryCommitPending(b3, j, graph));
        Assert(b3.Closed && b3.GrantsDeckUpgrade);
    }

    private static void CheckRelicStates()
    {
        var folder = new FreudDreamFolderState();
        folder.BeginCombat();
        Assert(!folder.TryClaimReveal());
        folder.RecordPressedCard();
        Assert(folder.TryClaimReveal() && !folder.TryClaimReveal());

        var slip = new LacanRevisedSlipState();
        slip.BeginCombat();
        Assert(slip.TryClaimFirstSingleTargetAttack() && !slip.TryClaimFirstSingleTargetAttack());
        slip.BeginTurn();
        Assert(slip.TryClaimFirstSingleTargetAttack());

        var reg = new ButlerReprintedRegistryState();
        reg.BeginCombat();
        Assert(reg.TryClaimSelection() && !reg.TryClaimSelection());
        Assert(reg.TryClaimPlayBonus() && !reg.TryClaimPlayBonus());
        reg.BeginTurn();
        Assert(reg.TryClaimSelection() && reg.TryClaimPlayBonus());
    }

    private static void Assert(bool condition)
    {
        if (!condition) throw new InvalidOperationException("DescartesSubtletyBranchChecks assertion failed.");
    }
}
