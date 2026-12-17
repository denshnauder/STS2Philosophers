using STS2Philosophers;

internal static class MontesquieuBalanceChecks
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static WesternJourneyState Journey(WesternRouteGraph graph)
    {
        // The room opens in the second act, after the boundary moved the
        // position on.
        WesternJourneyState journey = graph.Start(MontesquieuBalanceState.SourceNodeId);
        journey.LastFixedAct = 2;
        return journey;
    }

    internal static void Run()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        var state = MontesquieuBalanceState.Create("MONTESQUIEU_BALANCE:TEST:1");
        Check(MontesquieuBalanceFlow.Options(state.Stage).Count == 3,
            "The room must offer separation, faction balance, or keeping the unified arrangement.");

        Check(MontesquieuBalanceFlow.TryPrepare(state, MontesquieuBalanceAction.SeparatePowers),
            "Separation must be selectable.");
        var separated = Journey(graph);
        Check(MontesquieuBalanceFlow.IsRouteConsistent(state, separated),
            "The room must sit on the first-act fixed slot.");
        Check(MontesquieuBalanceFlow.TryCommitPending(state, separated, graph),
            "Separation must take the first-act fixed link.");
        Check(state.Standard == MontesquieuBalanceStandard.Separation && state.EdgeCommitted
            && state.Stage == MontesquieuBalanceStage.ResultSeparation,
            "Separation must record its standard and stage.");
        Check(separated.CompletedEdgeIds.Contains(MontesquieuBalanceState.CompletionEdgeId)
            && separated.CurrentNodeId == MontesquieuBalanceState.AdoptedNodeId
            && separated.LastFixedAct == 3,
            "Adopting must move the journey to Montesquieu and consume act one.");
        Check(MontesquieuBalanceFlow.IsRouteConsistent(state, separated),
            "The committed room must stay route-consistent.");
        Check(MontesquieuBalanceFlow.TryPrepare(state, MontesquieuBalanceAction.Leave),
            "A finished room must close.");
        MontesquieuBalanceFlow.Apply(state, MontesquieuBalanceAction.Leave);
        Check(state.Closed && state.IsUsable(), "A closed room must stay replayable.");

        var kept = MontesquieuBalanceState.Create("MONTESQUIEU_BALANCE:TEST:2");
        kept.ActIndex = 2;
        MontesquieuBalanceFlow.TryPrepare(kept, MontesquieuBalanceAction.PreservePrivilege);
        var declinedJourney = Journey(graph);
        Check(MontesquieuBalanceFlow.TryCommitPending(kept, declinedJourney, graph),
            "Keeping the unified arrangement must decline the act's fixed slot.");
        Check(declinedJourney.DeclinedFixedActs.Contains(2)
            && declinedJourney.CurrentNodeId == MontesquieuBalanceState.SourceNodeId,
            "Declining must leave the player on Plato's institutions node.");

        // An early turn already put the run on Montesquieu in act one. The act-two
        // fixed edge must not hand the same figure out a second time.
        var turned = WesternRouteGraph.LoadEmbedded().Start("PLATO__FREEDOM_AND_INSTITUTIONS__CORE");
        turned.RouteRules = true;
        Check(WesternRouteGraph.LoadEmbedded().TryApply(turned, "WESTERN_EDGE_171"),
            "The act-one question must be able to turn the run early.");
        Check(turned.CurrentNodeId == MontesquieuBalanceState.AdoptedNodeId
            && turned.SeenThinkerIds.Contains("MONTESQUIEU"),
            "The early turn stands on Montesquieu and has seen him.");
        Check(!WesternRouteGraph.LoadEmbedded().GetEligibleEdges(turned, "Fixed")
                .Any(edge => edge.EdgeId == "WESTERN_EDGE_114"),
            "The act-two fixed edge must not re-adopt a figure the run already met.");

        var voltairian = MontesquieuBalanceState.Create("MONTESQUIEU_BALANCE:TEST:4");
        VoltaireToleranceState segment = voltairian.Voltaire!;
        Check(segment is { Closed: false } && segment.IsUsable(),
            "A new room must carry an open Voltaire segment.");
        Check(VoltaireToleranceFlow.Options(segment.Stage).Count == 3,
            "Voltaire must offer protection, restriction, or keeping the balance.");
        Check(!VoltaireToleranceFlow.TryPrepare(segment, VoltaireToleranceAction.Leave),
            "Voltaire must not close before a verdict.");
        Check(VoltaireToleranceFlow.TryPrepare(segment, VoltaireToleranceAction.ProtectSpeech),
            "Protecting the pamphlet must be selectable.");
        VoltaireToleranceFlow.Apply(segment, VoltaireToleranceAction.ProtectSpeech);
        Check(segment.Conclusion == VoltaireToleranceConclusion.Protect
            && segment.Stage == VoltaireToleranceStage.ResultProtect,
            "Protection must record its conclusion.");
        Check(VoltaireToleranceFlow.TryPrepare(segment, VoltaireToleranceAction.Leave),
            "A verdict page must close.");
        VoltaireToleranceFlow.Apply(segment, VoltaireToleranceAction.Leave);
        Check(segment.Closed && segment.IsUsable(), "A closed Voltaire segment must stay replayable.");
        var reopened = MontesquieuBalanceState.Create("MONTESQUIEU_BALANCE:TEST:5");
        reopened.Inspecting = true;
        reopened.Voltaire!.Closed = true;
        Check(!reopened.IsUsable(), "Inspecting a closed Voltaire segment must be rejected.");

        // Sol P1: a prepared action is persisted before it is applied, so a crash
        // leaves a legal pending action. Recovery applies exactly that action, and
        // the pending action must always be one of the page's own options.
        foreach (VoltaireToleranceStage stage in Enum.GetValues<VoltaireToleranceStage>())
        {
            var page = VoltaireToleranceState.Create("VOLTAIRE_TOLERANCE:PENDING:1");
            if (stage != VoltaireToleranceStage.Invitation)
                VoltaireToleranceFlow.Apply(page, VoltaireToleranceAction.ProtectSpeech);
            if (page.Stage != stage) continue;
            foreach (VoltaireToleranceAction action in VoltaireToleranceFlow.Options(stage))
            {
                var pending = VoltaireToleranceState.Create("VOLTAIRE_TOLERANCE:PENDING:2");
                if (stage != VoltaireToleranceStage.Invitation)
                    VoltaireToleranceFlow.Apply(pending, VoltaireToleranceAction.ProtectSpeech);
                Check(VoltaireToleranceFlow.TryPrepare(pending, action),
                    $"The legal {action} choice must be preparable on {stage}.");
                var restored = System.Text.Json.JsonSerializer.Deserialize<VoltaireToleranceState>(
                    System.Text.Json.JsonSerializer.Serialize(pending))!;
                Check(restored.IsUsable() && !restored.Closed
                    && restored.PendingAction == action
                    && VoltaireToleranceFlow.Options(restored.Stage).Contains(restored.PendingAction),
                    "A pending segment action must survive a reload as a recoverable choice.");
                VoltaireToleranceFlow.Apply(restored, restored.PendingAction);
                Check(restored.PendingAction == VoltaireToleranceAction.None && restored.IsUsable(),
                    "Applying the recovered action must clear the pending slot.");
            }
        }

        var tampered = MontesquieuBalanceState.Create("MONTESQUIEU_BALANCE:TEST:3");
        tampered.Standard = MontesquieuBalanceStandard.Balance;
        Check(!tampered.IsUsable(), "A standard without its recorded action must be rejected.");
        tampered.Version = MontesquieuBalanceState.CurrentVersion + 1;
        Check(!tampered.IsUsable(), "An unknown state version must be rejected.");

        // ENC-217: Act 1 early question (3 pages: A -> B Interlock / C Decline)
        WesternJourneyState earlyAcceptJourney = graph.Start(MontesquieuBalanceState.SourceNodeId);
        earlyAcceptJourney.RouteId = "CHECKS_AND_JUSTICE";
        var earlyAccept = MontesquieuBalanceState.CreateActOneQuestion("MONTESQUIEU_BALANCE:EARLY:1");
        Check(earlyAccept.IsEarlyQuestion
              && MontesquieuBalanceFlow.Options(earlyAccept).SequenceEqual(
                  [MontesquieuBalanceAction.BalanceFactions, MontesquieuBalanceAction.PreservePrivilege]),
            "Act 1 Montesquieu question must expose only the two early options (B Interlock / C Decline).");
        Check(MontesquieuBalanceFlow.TryPrepare(earlyAccept, MontesquieuBalanceAction.BalanceFactions)
              && MontesquieuBalanceFlow.TryCommitPending(earlyAccept, earlyAcceptJourney, graph)
              && earlyAccept.EdgeCommitted
              && earlyAcceptJourney.CompletedEdgeIds.Contains(MontesquieuBalanceState.EarlyQuestionEdgeId)
              && earlyAcceptJourney.CurrentNodeId == MontesquieuBalanceState.AdoptedNodeId
              && earlyAcceptJourney.ResolvedQuestionActs.Contains(1),
            "Act 1 early accept must commit WESTERN_EDGE_171 and advance to Montesquieu.");
        Check(MontesquieuBalanceFlow.TryPrepare(earlyAccept, MontesquieuBalanceAction.Leave)
              && MontesquieuBalanceFlow.TryCommitPending(earlyAccept, earlyAcceptJourney, graph)
              && earlyAccept.Closed
              && MontesquieuBalanceFlow.DescriptionKey(earlyAccept) == "ACT1_B_RESULT",
            "Act 1 early accept must close on ACT1_B_RESULT.");
        earlyAcceptJourney.LastFixedAct = 2;
        Check(graph.GetEligibleEdges(earlyAcceptJourney, "Fixed").Any(e => e.EdgeId == "WESTERN_EDGE_172"),
            "After Act 1 early Montesquieu accept, Act 2 fixed must open Kant via WESTERN_EDGE_172.");

        WesternJourneyState earlyDeclineJourney = graph.Start(MontesquieuBalanceState.SourceNodeId);
        earlyDeclineJourney.RouteId = "CHECKS_AND_JUSTICE";
        var earlyDecline = MontesquieuBalanceState.CreateActOneQuestion("MONTESQUIEU_BALANCE:EARLY:2");
        Check(MontesquieuBalanceFlow.TryPrepare(earlyDecline, MontesquieuBalanceAction.PreservePrivilege)
              && MontesquieuBalanceFlow.TryCommitPending(earlyDecline, earlyDeclineJourney, graph)
              && earlyDecline.FixedDeclined
              && earlyDeclineJourney.CurrentNodeId == MontesquieuBalanceState.SourceNodeId
              && earlyDeclineJourney.ResolvedQuestionActs.Contains(1),
            "Act 1 early decline must keep Plato node and mark Act 1 question resolved.");
        Check(MontesquieuBalanceFlow.TryPrepare(earlyDecline, MontesquieuBalanceAction.Leave)
              && MontesquieuBalanceFlow.TryCommitPending(earlyDecline, earlyDeclineJourney, graph)
              && earlyDecline.Closed
              && MontesquieuBalanceFlow.DescriptionKey(earlyDecline) == "ACT1_C_RESULT",
            "Act 1 early decline must close on ACT1_C_RESULT.");

        // Trigger policy: Exchange seal (HasDivisionSeal == false) must never trigger Montesquieu
        MontesquieuBalanceTriggerContext wrongSealContext = new(
            true, true, true, 0, true, 1, MontesquieuBalanceState.SourceNodeId, 1,
            true, false, false, false, false, true, RouteAct: 1, IsEarlyQuestion: true, HasDivisionSeal: false);
        Check(!MontesquieuBalanceTriggerPolicy.ShouldInsert(wrongSealContext),
            "Montesquieu must not trigger without the Division variant of Civic Seal.");

        // ENC-217: Declining Montesquieu -> Act 2 Aristotle civic inquiry -> declining Aristotle -> Act 3 Kant
        WesternJourneyState arisJourney = graph.Start(MontesquieuBalanceState.SourceNodeId);
        arisJourney.RouteId = "CHECKS_AND_JUSTICE";
        arisJourney.RouteRules = true;
        arisJourney.LastFixedAct = 2;
        arisJourney.DeclinedFixedActs.Add(2);
        var arisDecline = AristotleCivicInquiryState.Create("ARISTOTLE_CIVIC_INQUIRY:CHECKS:1");
        Check(AristotleCivicInquiryFlow.TryPrepare(arisDecline, AristotleCivicInquiryAction.DeclineInvitation)
              && AristotleCivicInquiryFlow.TryCommitPending(arisDecline, arisJourney, graph)
              && AristotleCivicInquiryFlow.TryPrepare(arisDecline, AristotleCivicInquiryAction.Leave)
              && AristotleCivicInquiryFlow.TryCommitPending(arisDecline, arisJourney, graph)
              && arisDecline.Closed
              && arisJourney.CurrentNodeId == AristotleCivicInquiryState.RequiredNodeId,
            "Declining Aristotle after declining Montesquieu must keep Plato node and close Aristotle cleanly.");
        var kantReturn = KantUniversalizationState.CreateAt("KANT_UNIVERSALIZATION:CHECKS:3", 3, "WESTERN_EDGE_115");
        kantReturn.RoutePlaced = true;
        kantReturn.RouteSourceNodeId = AristotleCivicInquiryState.RequiredNodeId;
        Check(KantUniversalizationFlow.IsRouteConsistent(kantReturn, arisJourney)
              && KantUniversalizationFlow.TryPrepare(kantReturn, KantUniversalizationAction.StateMaxim)
              && KantUniversalizationFlow.TryCommitPending(kantReturn, arisJourney, graph)
              && KantUniversalizationFlow.TryPrepare(kantReturn, KantUniversalizationAction.UniversalRule)
              && KantUniversalizationFlow.TryCommitPending(kantReturn, arisJourney, graph)
              && arisJourney.CurrentNodeId == KantUniversalizationState.AdoptedNodeId
              && arisJourney.CompletedEdgeIds.Contains("WESTERN_EDGE_115"),
            "After declining Montesquieu and Aristotle, Act 3 Kant must accept the retained Division seal path.");
    }
}
