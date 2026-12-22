using STS2Philosophers;

internal static class KantUniversalizationChecks
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static PhilosophyRunState Reload(PhilosophyRunState shared) =>
        PhilosophyRunStateCodec.Decode(PhilosophyRunStateCodec.Encode(shared));

    private static PhilosophyRunState Fixture(WesternRouteGraph graph)
    {
        WesternJourneyState journey = graph.Start("PLATO__FREEDOM_AND_INSTITUTIONS__CORE");
        Check(graph.TryApply(journey, "WESTERN_EDGE_019"), "019 must be completed first.");
        Check(graph.TryApply(journey, "WESTERN_EDGE_020"), "020 must be completed first.");
        Check(graph.TryApply(journey, "WESTERN_EDGE_021"), "021 must be completed first.");
        return new PhilosophyRunState
        {
            WesternJourney = journey,
            KantUniversalization = KantUniversalizationState.Create("KANT_UNIVERSALIZATION:TEST:3"),
        };
    }

    private static PhilosophyRunState Commit(PhilosophyRunState shared, WesternRouteGraph graph,
        KantUniversalizationAction action)
    {
        Check(KantUniversalizationFlow.TryPrepare(shared.KantUniversalization!, action), $"Prepare {action}.");
        shared = Reload(shared);
        Check(KantUniversalizationFlow.TryCommitPending(shared.KantUniversalization!, shared.WesternJourney!, graph),
            $"Commit {action}.");
        Check(!KantUniversalizationFlow.TryCommitPending(shared.KantUniversalization!, shared.WesternJourney!, graph),
            "A confirmed Kant action cannot replay.");
        shared = Reload(shared);
        Check(KantUniversalizationFlow.IsRouteConsistent(shared.KantUniversalization!, shared.WesternJourney!),
            "Kant survives reload.");
        return shared;
    }

    public static void Run()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        PhilosophyRunState shared = Fixture(graph);
        Check(KantUniversalizationFlow.IsRouteConsistent(shared.KantUniversalization!, shared.WesternJourney!),
            "Kant opens at Rousseau's freedom node after 021.");
        shared = Commit(shared, graph, KantUniversalizationAction.StateMaxim);
        shared = Commit(shared, graph, KantUniversalizationAction.UniversalRule);
        Check(shared.WesternJourney!.CompletedEdgeIds.Contains(KantUniversalizationState.CompletionEdgeId)
            && shared.WesternJourney.CurrentNodeId == KantUniversalizationState.AdoptedNodeId
            && shared.WesternJourney.LastFixedAct == 3
            && shared.KantUniversalization!.Maxim == KantMaxim.Universal
            && shared.KantUniversalization.Loss == KantUniversalizationLoss.Exemption,
            "The equal rule completes 022 and records the lost exemption.");
        shared = Commit(shared, graph, KantUniversalizationAction.Leave);
        Check(shared.KantUniversalization!.Closed, "Kant closes after Leave.");

        shared = Fixture(graph);
        shared = Commit(shared, graph, KantUniversalizationAction.KeepRousseau);
        Check(shared.WesternJourney!.DeclinedFixedActs.Contains(3)
            && !shared.WesternJourney.CompletedEdgeIds.Contains(KantUniversalizationState.CompletionEdgeId)
            && shared.WesternJourney.CurrentNodeId == KantUniversalizationState.SourceNodeId
            && shared.WesternJourney.LastFixedAct == 3,
            "Declining Kant spends only the act-three fixed slot.");
        shared = Commit(shared, graph, KantUniversalizationAction.Leave);

        // The act-two Kant room refuses in place. TryDecline(Fixed, 2) leaves
        // LastFixedAct at 2; requiring act + 1 froze the visible KeepRousseau
        // button, so this path is pinned separately from the act-three refusal.
        WesternJourneyState actTwoJourney = graph.Start("PLATO__FREEDOM_AND_INSTITUTIONS__CORE");
        Check(graph.TryApply(actTwoJourney, "WESTERN_EDGE_171"),
            "The checks line's first-act turn must reach Montesquieu.");
        actTwoJourney.LastFixedAct = 2;
        var actTwoKant = KantUniversalizationState.CreateAt(
            "KANT_UNIVERSALIZATION:TEST:2", 2, "WESTERN_EDGE_172");
        actTwoKant.RoutePlaced = true;
        actTwoKant.RouteSourceNodeId = "MONTESQUIEU__FREEDOM_AND_INSTITUTIONS__CORE";
        Check(KantUniversalizationFlow.IsRouteConsistent(actTwoKant, actTwoJourney),
            "Kant opens on the checks line's act-two 172 handover.");
        Check(KantUniversalizationFlow.TryPrepare(actTwoKant, KantUniversalizationAction.KeepRousseau)
            && KantUniversalizationFlow.TryCommitPending(actTwoKant, actTwoJourney, graph),
            "Kant's act-two KeepRousseau must commit, not freeze on a forced act-three position.");
        Check(actTwoKant.FixedDeclined && actTwoKant.Stage == KantUniversalizationStage.ResultKept
            && actTwoJourney.LastFixedAct == 2
            && actTwoJourney.DeclinedFixedActs.Contains(2)
            && !actTwoJourney.CompletedEdgeIds.Contains("WESTERN_EDGE_172"),
            "The act-two refusal spends slot 2 in place and leaves 172 uncommitted.");

        shared = Fixture(graph);
        shared.WesternJourney!.CompletedEdgeIds.Remove(KantUniversalizationState.RequiredEdgeId);
        Check(!KantUniversalizationFlow.IsRouteConsistent(shared.KantUniversalization!, shared.WesternJourney!),
            "Kant cannot open without 021.");

        KantUniversalizationTriggerContext context = new(true, true, true, 2, true, 1,
            KantUniversalizationState.SourceNodeId, 2, true, true, false, false, false, false, true);
        Check(KantUniversalizationTriggerPolicy.ShouldInsert(context),
            "Kant is offered after a real act-three combat.");
        Check(!KantUniversalizationTriggerPolicy.ShouldInsert(context with { CurrentActIndex = 1 }),
            "Kant is not an act-two event.");
        Check(!KantUniversalizationTriggerPolicy.ShouldInsert(context with { RequiredEdgeCompleted = false }),
            "Kant requires 021.");
        Check(!KantUniversalizationTriggerPolicy.ShouldInsert(context with { CompletionEdgeEligible = false }),
            "Kant requires an eligible 022.");
        RunRedesignedEnc229Checks();
    }

    private static void RunRedesignedEnc229Checks()
    {
        // 1. KantCityGateRuleState (Weigh & Urgent)
        var s = new KantCityGateRuleState();
        Check(!s.ObserveWeighCardPlayed(1), "1st card has no previous card.");
        Check(s.ObserveWeighCardPlayed(1), "2nd card same cost -> draw 1 (1/2).");
        Check(!s.ObserveWeighCardPlayed(2), "Different cost -> no draw.");
        Check(s.ObserveWeighCardPlayed(2), "Same cost 2 -> draw 1 (2/2).");
        Check(!s.ObserveWeighCardPlayed(2), "3rd same-cost match capped at 2 per turn.");
        s.BeginTurn();
        Check(!s.ObserveWeighCardPlayed(2) && s.ObserveWeighCardPlayed(2), "Next turn resets cap and previous cost.");

        s.BeginCombat();
        Check(!s.TryClaimUrgentHighCostPlay(true, 1), "Cost < 2 cannot trigger Urgent.");
        Check(!s.TryClaimUrgentHighCostPlay(false, 2), "Power card cannot trigger Urgent.");
        Check(s.TryClaimUrgentHighCostPlay(true, 2), "1st >=2-cost Attack/Skill claims Urgent.");
        Check(!s.TryClaimUrgentHighCostPlay(true, 3), "2nd >=2-cost card in same turn does not retrigger.");
        s.BeginTurn();
        Check(s.TryClaimUrgentHighCostPlay(true, 2), "Next turn resets Urgent.");

        // 2. All 3 redesigned entries x 3 exits
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        foreach (KantRedesignedEntryKind kind in new[]
            { KantRedesignedEntryKind.Act2GateRule, KantRedesignedEntryKind.Act3GateRule, KantRedesignedEntryKind.Act3GranaryIou })
        {
            foreach (var (first, second, expectRule, expectVariant) in new[]
            {
                (KantUniversalizationAction.ChooseWeighBranch, KantUniversalizationAction.ConfirmWeighRule, true, KantCityGateRuleVariant.Weigh),
                (KantUniversalizationAction.ChooseUrgentBranch, KantUniversalizationAction.ConfirmUrgentRule, true, KantCityGateRuleVariant.Urgent),
                (KantUniversalizationAction.ChooseDeclineBranch, KantUniversalizationAction.BidFarewellRedesigned, false, KantCityGateRuleVariant.Weigh),
            })
            {
                WesternJourneyState journey = graph.Start("PLATO__FREEDOM_AND_INSTITUTIONS__CORE");
                var run = new PhilosophyRunState
                {
                    WesternJourney = journey,
                    KantUniversalization = KantUniversalizationState.CreateRedesigned($"KANT:ENC229:{kind}", kind),
                };
                run = Commit(run, graph, first);
                run = Commit(run, graph, second);
                var st = run.KantUniversalization!;
                Check(st.IsRedesigned && st.Closed && st.GrantsGateRule == expectRule
                    && (!expectRule || st.GrantedRuleVariant == expectVariant)
                    && st.OpensRawls == (kind == KantRedesignedEntryKind.Act2GateRule && expectRule),
                    $"ENC-229 {kind}/{second} flags must match.");
            }
        }

        // 3. Bilingual checks
        foreach (string lang in new[] { "eng", "zhs" })
        {
            using var ev = System.Text.Json.JsonDocument.Parse(File.ReadAllText($"content/STS2Philosophers/localization/{lang}/events.json"));
            foreach (string prefix in new[] { "ACT2_GATE", "ACT3_GATE", "ACT3_GRANARY" })
            foreach (string suffix in new[] { "A", "B", "C", "D" })
                Check(ev.RootElement.TryGetProperty($"KANT_UNIVERSALIZATION.pages.{prefix}_{suffix}.description", out var v)
                    && !string.IsNullOrWhiteSpace(v.GetString()), $"{lang} missing {prefix}_{suffix}.");

            using var rel = System.Text.Json.JsonDocument.Parse(File.ReadAllText($"content/STS2Philosophers/localization/{lang}/relics.json"));
            foreach (string k in new[] { "title", "description", "flavor", "weigh.suffix", "weigh.body", "urgent.suffix", "urgent.body", "urgent.selectionPrompt" })
                Check(rel.RootElement.TryGetProperty($"KANT_CITY_GATE_RULE.{k}", out var v) && !string.IsNullOrWhiteSpace(v.GetString()),
                    $"{lang} missing KANT_CITY_GATE_RULE.{k}.");
        }
    }
}
