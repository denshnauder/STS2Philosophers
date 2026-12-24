using System.Text.Json;

namespace STS2Philosophers;

internal static class DescartesIntuitionBranchChecks
{
    public static void Run()
    {
        CheckHusserlAct1AndAct2Flows();
        CheckHeideggerFlows();
        CheckMerleauPontyFlows();
        CheckGadamerAndRicoeurFlows();
        CheckBeauvoirFlow();
        CheckRelicStates();
        Console.WriteLine("DescartesIntuitionBranchChecks passed.");
    }

    private static void CheckHusserlAct1AndAct2Flows()
    {
        var graph = WesternRouteGraph.LoadEmbedded();

        // Act 1 ? Husserl: B -> EpocheClip + OpensHeideggerAct2
        var act1B = HusserlEpocheState.CreateRedesignedAt("HUSSERL_EPOCHE:1:1", 1);
        var j1 = new WesternJourneyState { CurrentNodeId = HusserlEpocheState.SourceNodeId, LastFixedAct = 1 };
        Assert(HusserlEpocheFlow.TryPrepare(act1B, HusserlEpocheAction.ChooseAct1Appearance)
            && HusserlEpocheFlow.TryCommitPending(act1B, j1, graph));
        Assert(HusserlEpocheFlow.TryPrepare(act1B, HusserlEpocheAction.ConfirmAct1Appearance)
            && HusserlEpocheFlow.TryCommitPending(act1B, j1, graph));
        Assert(act1B.Closed && act1B.GrantsEpocheClip && act1B.OpensHeideggerAct2 && !act1B.OpensMerleauPontyAct2);

        // Act 1 ? Husserl: C -> Keep lens + OpensMerleauPontyAct2
        var act1C = HusserlEpocheState.CreateRedesignedAt("HUSSERL_EPOCHE:2:1", 1);
        var j2 = new WesternJourneyState { CurrentNodeId = HusserlEpocheState.SourceNodeId, LastFixedAct = 1 };
        Assert(HusserlEpocheFlow.TryPrepare(act1C, HusserlEpocheAction.ChooseAct1Embodied)
            && HusserlEpocheFlow.TryCommitPending(act1C, j2, graph));
        Assert(HusserlEpocheFlow.TryPrepare(act1C, HusserlEpocheAction.ConfirmAct1Embodied)
            && HusserlEpocheFlow.TryCommitPending(act1C, j2, graph));
        Assert(act1C.Closed && !act1C.GrantsEpocheClip && act1C.OpensMerleauPontyAct2);

        // Act 1 ? Husserl: D -> Farewell closes so Act 2 does not repeat
        var act1D = HusserlEpocheState.CreateRedesignedAt("HUSSERL_EPOCHE:3:1", 1);
        var j3 = new WesternJourneyState { CurrentNodeId = HusserlEpocheState.SourceNodeId, LastFixedAct = 1 };
        Assert(HusserlEpocheFlow.TryPrepare(act1D, HusserlEpocheAction.ChooseAct1StayWindow)
            && HusserlEpocheFlow.TryCommitPending(act1D, j3, graph));
        Assert(HusserlEpocheFlow.TryPrepare(act1D, HusserlEpocheAction.ConfirmAct1Farewell)
            && HusserlEpocheFlow.TryCommitPending(act1D, j3, graph));
        Assert(act1D.Closed && act1D.FixedDeclined && !act1D.OpensHeideggerAct2 && !act1D.OpensMerleauPontyAct2);

        // Act 2 fixed Husserl: B -> EpocheClip + OpensHeideggerAct3; C -> OpensMerleauPontyAct3
        var act2B = HusserlEpocheState.CreateRedesignedAt("HUSSERL_EPOCHE:4:2", 2);
        var j4 = new WesternJourneyState { CurrentNodeId = HusserlEpocheState.SourceNodeId, LastFixedAct = 2 };
        Assert(HusserlEpocheFlow.TryPrepare(act2B, HusserlEpocheAction.ChooseAct2Appearance)
            && HusserlEpocheFlow.TryCommitPending(act2B, j4, graph));
        Assert(HusserlEpocheFlow.TryPrepare(act2B, HusserlEpocheAction.ConfirmAct2Appearance)
            && HusserlEpocheFlow.TryCommitPending(act2B, j4, graph));
        Assert(act2B.Closed && act2B.GrantsEpocheClip && act2B.OpensHeideggerAct3);

        var act2C = HusserlEpocheState.CreateRedesignedAt("HUSSERL_EPOCHE:5:2", 2);
        var j5 = new WesternJourneyState { CurrentNodeId = HusserlEpocheState.SourceNodeId, LastFixedAct = 2 };
        Assert(HusserlEpocheFlow.TryPrepare(act2C, HusserlEpocheAction.ChooseAct2Embodied)
            && HusserlEpocheFlow.TryCommitPending(act2C, j5, graph));
        Assert(HusserlEpocheFlow.TryPrepare(act2C, HusserlEpocheAction.ConfirmAct2Embodied)
            && HusserlEpocheFlow.TryCommitPending(act2C, j5, graph));
        Assert(act2C.Closed && !act2C.GrantsEpocheClip && act2C.OpensMerleauPontyAct3);
    }

    private static void CheckHeideggerFlows()
    {
        var graph = WesternRouteGraph.LoadEmbedded();

        // Act 2 B -> GrantsNotchedHammer + OpensGadamerAct3
        var sB = HeideggerDaseinState.CreateRedesignedAt("HEIDEGGER_DASEIN:1:2", 2);
        var j = new WesternJourneyState { CurrentNodeId = HeideggerDaseinState.SourceNodeId, LastFixedAct = 2 };
        Assert(HeideggerDaseinFlow.TryPrepare(sB, HeideggerDaseinAction.ChooseTraceWorkflow)
            && HeideggerDaseinFlow.TryCommitPending(sB, j, graph));
        Assert(HeideggerDaseinFlow.TryPrepare(sB, HeideggerDaseinAction.ConfirmRecordSituation)
            && HeideggerDaseinFlow.TryCommitPending(sB, j, graph));
        Assert(sB.Closed && sB.GrantsNotchedHammer && sB.OpensGadamerAct3);

        // Act 2 C -> GrantsDeckUpgrade + OpensGadamerAct3
        var sC = HeideggerDaseinState.CreateRedesignedAt("HEIDEGGER_DASEIN:2:2", 2);
        Assert(HeideggerDaseinFlow.TryPrepare(sC, HeideggerDaseinAction.ChooseRecordCareLedger)
            && HeideggerDaseinFlow.TryCommitPending(sC, j, graph));
        Assert(HeideggerDaseinFlow.TryPrepare(sC, HeideggerDaseinAction.ConfirmRecordDasein)
            && HeideggerDaseinFlow.TryCommitPending(sC, j, graph));
        Assert(sC.Closed && sC.GrantsDeckUpgrade && sC.OpensGadamerAct3);

        // Act 3 B -> terminal (OpensGadamerAct3 == false)
        var s3 = HeideggerDaseinState.CreateRedesignedAt("HEIDEGGER_DASEIN:3:3", 3);
        Assert(HeideggerDaseinFlow.TryPrepare(s3, HeideggerDaseinAction.ChooseTraceWorkflow)
            && HeideggerDaseinFlow.TryCommitPending(s3, j, graph));
        Assert(HeideggerDaseinFlow.TryPrepare(s3, HeideggerDaseinAction.ConfirmRecordSituation)
            && HeideggerDaseinFlow.TryCommitPending(s3, j, graph));
        Assert(s3.Closed && s3.GrantsNotchedHammer && !s3.OpensGadamerAct3);
    }

    private static void CheckMerleauPontyFlows()
    {
        var graph = WesternRouteGraph.LoadEmbedded();
        var j = new WesternJourneyState { CurrentNodeId = MerleauPontyBodyState.SourceNodeId, LastFixedAct = 2 };

        var sB = MerleauPontyBodyState.CreateRedesignedAt("MERLEAU_PONTY_BODY:1:2", 2);
        Assert(MerleauPontyBodyFlow.TryPrepare(sB, MerleauPontyBodyAction.ChooseWalkWithCane)
            && MerleauPontyBodyFlow.TryCommitPending(sB, j, graph));
        Assert(MerleauPontyBodyFlow.TryPrepare(sB, MerleauPontyBodyAction.ConfirmBodyPerception)
            && MerleauPontyBodyFlow.TryCommitPending(sB, j, graph));
        Assert(sB.Closed && sB.GrantsBlindCane && sB.OpensBeauvoirAct3);

        var sC = MerleauPontyBodyState.CreateRedesignedAt("MERLEAU_PONTY_BODY:2:2", 2);
        Assert(MerleauPontyBodyFlow.TryPrepare(sC, MerleauPontyBodyAction.ChooseParallelNotes)
            && MerleauPontyBodyFlow.TryCommitPending(sC, j, graph));
        Assert(MerleauPontyBodyFlow.TryPrepare(sC, MerleauPontyBodyAction.ConfirmObjectiveContrast)
            && MerleauPontyBodyFlow.TryCommitPending(sC, j, graph));
        Assert(sC.Closed && sC.GrantsContrastHeal && sC.OpensBeauvoirAct3);

        var s3 = MerleauPontyBodyState.CreateRedesignedAt("MERLEAU_PONTY_BODY:3:3", 3);
        Assert(MerleauPontyBodyFlow.TryPrepare(s3, MerleauPontyBodyAction.ChooseWalkWithCane)
            && MerleauPontyBodyFlow.TryCommitPending(s3, j, graph));
        Assert(MerleauPontyBodyFlow.TryPrepare(s3, MerleauPontyBodyAction.ConfirmBodyPerception)
            && MerleauPontyBodyFlow.TryCommitPending(s3, j, graph));
        Assert(s3.Closed && s3.GrantsBlindCane && !s3.OpensBeauvoirAct3);
    }

    private static void CheckGadamerAndRicoeurFlows()
    {
        var graph = WesternRouteGraph.LoadEmbedded();
        var j = new WesternJourneyState { CurrentNodeId = GadamerFusionState.SourceNodeId, LastFixedAct = 3 };

        // Gadamer B -> LayeredBlueprint
        var gB = GadamerFusionState.CreateRedesignedAct3("GADAMER_FUSION:1:3");
        Assert(GadamerFusionFlow.TryPrepare(gB, GadamerFusionAction.ChooseOverlayMap)
            && GadamerFusionFlow.TryCommitPending(gB, j, graph));
        Assert(GadamerFusionFlow.TryPrepare(gB, GadamerFusionAction.ConfirmHorizonFusion)
            && GadamerFusionFlow.TryCommitPending(gB, j, graph));
        Assert(gB.Closed && gB.GrantsLayeredBlueprint && !gB.GrantsDoubleTestimony);

        // Gadamer C -> in-page Ricoeur B -> DoubleTestimony
        var rB = GadamerFusionState.CreateRedesignedAct3("GADAMER_FUSION:2:3");
        Assert(GadamerFusionFlow.TryPrepare(rB, GadamerFusionAction.ChooseAnnotationLineage)
            && GadamerFusionFlow.TryCommitPending(rB, j, graph));
        Assert(GadamerFusionFlow.Options(rB.Stage).Count == 2);
        Assert(GadamerFusionFlow.TryPrepare(rB, GadamerFusionAction.ChooseReadInterlayerLedger)
            && GadamerFusionFlow.TryCommitPending(rB, j, graph));
        Assert(rB.Stage == GadamerFusionStage.RicoeurA);
        Assert(GadamerFusionFlow.TryPrepare(rB, GadamerFusionAction.ChooseConfrontAccounts)
            && GadamerFusionFlow.TryCommitPending(rB, j, graph));
        Assert(GadamerFusionFlow.TryPrepare(rB, GadamerFusionAction.ConfirmDoubleTestimony)
            && GadamerFusionFlow.TryCommitPending(rB, j, graph));
        Assert(rB.Closed && rB.GrantsDoubleTestimony && !rB.GrantsLayeredBlueprint);

        // Round-trip JSON usability
        var roundTrip = JsonSerializer.Deserialize<GadamerFusionState>(JsonSerializer.Serialize(rB));
        Assert(roundTrip is not null && roundTrip.IsUsable() && roundTrip.GrantsDoubleTestimony);

        // Gadamer C -> in-page Ricoeur C -> DeckTransform
        var rC = GadamerFusionState.CreateRedesignedAct3("GADAMER_FUSION:3:3");
        Assert(GadamerFusionFlow.TryPrepare(rC, GadamerFusionAction.ChooseAnnotationLineage)
            && GadamerFusionFlow.TryCommitPending(rC, j, graph));
        Assert(GadamerFusionFlow.TryPrepare(rC, GadamerFusionAction.ChooseReadInterlayerLedger)
            && GadamerFusionFlow.TryCommitPending(rC, j, graph));
        Assert(GadamerFusionFlow.TryPrepare(rC, GadamerFusionAction.ChooseDoubleFrame)
            && GadamerFusionFlow.TryCommitPending(rC, j, graph));
        Assert(GadamerFusionFlow.TryPrepare(rC, GadamerFusionAction.ConfirmKeepBothInterpretations)
            && GadamerFusionFlow.TryCommitPending(rC, j, graph));
        Assert(rC.Closed && rC.GrantsDeckTransform);
    }

    private static void CheckBeauvoirFlow()
    {
        var graph = WesternRouteGraph.LoadEmbedded();
        var j = new WesternJourneyState { CurrentNodeId = BeauvoirOtherState.MerleauSourceNodeId, LastFixedAct = 3 };

        // Page B must have 2 options (confirm + farewell)
        var b1 = BeauvoirOtherState.CreateRedesignedAct3("BEAUVOIR_OTHER:1:3");
        Assert(BeauvoirOtherFlow.TryPrepare(b1, BeauvoirOtherAction.ChooseRefitArmor)
            && BeauvoirOtherFlow.TryCommitPending(b1, j, graph));
        Assert(BeauvoirOtherFlow.Options(b1.Stage).Count == 2);
        Assert(BeauvoirOtherFlow.TryPrepare(b1, BeauvoirOtherAction.ConfirmRecordSubjectSituation)
            && BeauvoirOtherFlow.TryCommitPending(b1, j, graph));
        Assert(b1.Closed && b1.GrantsTwoSignatures);

        // Page B farewell keeps current relic
        var b2 = BeauvoirOtherState.CreateRedesignedAct3("BEAUVOIR_OTHER:2:3");
        Assert(BeauvoirOtherFlow.TryPrepare(b2, BeauvoirOtherAction.ChooseRefitArmor)
            && BeauvoirOtherFlow.TryCommitPending(b2, j, graph));
        Assert(BeauvoirOtherFlow.TryPrepare(b2, BeauvoirOtherAction.ConfirmFarewellFromSubject)
            && BeauvoirOtherFlow.TryCommitPending(b2, j, graph));
        Assert(b2.Closed && b2.FixedDeclined && !b2.GrantsTwoSignatures);

        // Page C transforms 1 card
        var b3 = BeauvoirOtherState.CreateRedesignedAct3("BEAUVOIR_OTHER:3:3");
        Assert(BeauvoirOtherFlow.TryPrepare(b3, BeauvoirOtherAction.ChooseRecordDualCondition)
            && BeauvoirOtherFlow.TryCommitPending(b3, j, graph));
        Assert(BeauvoirOtherFlow.TryPrepare(b3, BeauvoirOtherAction.ConfirmRecordAmbiguity)
            && BeauvoirOtherFlow.TryCommitPending(b3, j, graph));
        Assert(b3.Closed && b3.GrantsDeckTransform);
    }

    private static void CheckRelicStates()
    {
        var hammer = new HeideggerNotchedHammerState();
        hammer.BeginCombat();
        Assert(hammer.TryClaimFirstSkill());
        Assert(!hammer.TryClaimFirstSkill());
        hammer.BeginTurn();
        Assert(hammer.TryClaimFirstSkill());

        var cane = new MerleauPontyBlindCaneState();
        cane.BeginCombat();
        Assert(cane.TryClaimTopCheck() && !cane.TryClaimTopCheck());
        Assert(cane.TryClaimDiscardTrigger() && cane.TryClaimDiscardTrigger() && !cane.TryClaimDiscardTrigger());
        cane.BeginTurn();
        Assert(cane.TryClaimDiscardTrigger());

        var bp = new GadamerLayeredBlueprintState();
        bp.BeginCombat();
        Assert(bp.TryClaimOpeningDraw() && !bp.TryClaimOpeningDraw());
        Assert(!bp.ObserveCardTypePlayed(1));
        Assert(!bp.ObserveCardTypePlayed(1));
        Assert(bp.ObserveCardTypePlayed(2));
        Assert(!bp.ObserveCardTypePlayed(3));

        var testimony = new RicoeurDoubleTestimonyState();
        testimony.BeginCombat();
        Assert(testimony.TryClaimFirstAttack() && !testimony.TryClaimFirstAttack());
        Assert(testimony.TryClaimFirstSkill() && !testimony.TryClaimFirstSkill());

        var sig = new BeauvoirTwoSignaturesState();
        sig.BeginCombat();
        Assert(sig.TryClaimZeroCost() && !sig.TryClaimZeroCost());
        Assert(sig.TryClaimHighCost() && sig.RetainBlockNextTurn && !sig.TryClaimHighCost());
        sig.BeginTurn();
        Assert(sig.RetainBlockNextTurn);
        sig.ClearRetainBlockAfterTurnStart();
        Assert(!sig.RetainBlockNextTurn);
    }

    private static void Assert(bool condition)
    {
        if (!condition) throw new InvalidOperationException("DescartesIntuitionBranchChecks assertion failed.");
    }
}
