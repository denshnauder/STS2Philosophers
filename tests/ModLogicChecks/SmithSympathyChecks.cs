using System.Text.Json;
using STS2Philosophers;

internal static class SmithSympathyChecks
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        var state = SmithSympathyState.Create("SMITH_SYMPATHY:TEST:1");
        Check(SmithSympathyFlow.Options(state.Stage).Count == 3,
            "Smith must offer sympathy, exchange, or keeping Plato's arrangement.");
        Check(SmithSympathyFlow.TryPrepare(state, SmithSympathyAction.SympathyOrder),
            "Sympathy must be selectable.");
        var journey = graph.Start(SmithSympathyState.SourceNodeId);
        journey.LastFixedAct = 2;
        Check(SmithSympathyFlow.IsRouteConsistent(state, journey),
            "The room must sit on the first-act fixed slot.");
        Check(SmithSympathyFlow.TryCommitPending(state, journey, graph),
            "Sympathy must take the first-act fixed link.");
        Check(state.Standard == SmithSympathyStandard.Sympathy && state.EdgeCommitted
            && state.Stage == SmithSympathyStage.ResultSympathy,
            "Sympathy must record its standard and stage.");
        Check(journey.CompletedEdgeIds.Contains(SmithSympathyState.CompletionEdgeId)
            && journey.CurrentNodeId == SmithSympathyState.AdoptedNodeId && journey.LastFixedAct == 3,
            "Adopting must move the journey to Smith and consume act one.");
        Check(SmithSympathyFlow.TryPrepare(state, SmithSympathyAction.Leave), "A finished room must close.");
        SmithSympathyFlow.Apply(state, SmithSympathyAction.Leave);
        Check(state.Closed && state.IsUsable(), "A closed room must stay replayable.");

        var kept = SmithSympathyState.Create("SMITH_SYMPATHY:TEST:2");
        SmithSympathyFlow.TryPrepare(kept, SmithSympathyAction.PreserveArrangement);
        var declined = graph.Start(SmithSympathyState.SourceNodeId);
        declined.LastFixedAct = 2;
        Check(SmithSympathyFlow.TryCommitPending(kept, declined, graph),
            "Keeping Plato's arrangement must decline the act's fixed slot.");
        Check(declined.DeclinedFixedActs.Contains(2)
            && declined.CurrentNodeId == SmithSympathyState.SourceNodeId,
            "Declining must leave the player on Plato's institutions node.");

        var tampered = SmithSympathyState.Create("SMITH_SYMPATHY:TEST:3");
        tampered.Standard = SmithSympathyStandard.Exchange;
        Check(!tampered.IsUsable(), "A standard without its recorded action must be rejected.");
        tampered.Version = SmithSympathyState.CurrentVersion + 1;
        Check(!tampered.IsUsable(), "An unknown version must be rejected.");
        // The act-one question already grants Smith on that branch; the act-two
        // fixed slot must not hand him out a second time.
        WesternRouteGraph earlyGraph = WesternRouteGraph.LoadEmbedded();
        WesternJourneyState early = earlyGraph.Start("PLATO__FREEDOM_AND_INSTITUTIONS__CORE");
        early.RouteId = "SYMPATHY_AND_PUBLIC_ACTION"; early.RouteRules = true;
        Check(earlyGraph.TryApply(early, "WESTERN_EDGE_174") && early.SeenThinkerIds.Contains("ADAM_SMITH"),
            "The act-one question hands Smith out on the sympathy branch.");
        Check(!earlyGraph.GetEligibleEdges(early, "Fixed").Any(edge => edge.EdgeId == "WESTERN_EDGE_116"),
            "Smith is not granted twice after the early question.");

        foreach (var (action, stage) in new[]
        {
            (SmithSympathyAction.SympathyOrder, SmithSympathyStage.ResultSympathy),
            (SmithSympathyAction.ExchangeOrder, SmithSympathyStage.ResultExchange),
            (SmithSympathyAction.PreserveArrangement, SmithSympathyStage.ResultArrangement),
        })
        {
            var result = SmithSympathyState.Create("SMITH_SYMPATHY:PAGE:" + stage);
            Check(SmithSympathyFlow.TryPrepare(result, action), "Every Smith result must be selectable.");
            SmithSympathyFlow.Apply(result, action);
            string key = $"SMITH_SYMPATHY.pages.{SmithSympathyFlow.DescriptionKey(result)}.description";
            foreach (string language in new[] { "eng", "zhs" })
            {
                using JsonDocument text = JsonDocument.Parse(File.ReadAllText(
                    $"content/STS2Philosophers/localization/{language}/events.json"));
                Check(text.RootElement.TryGetProperty(key, out _),
                    $"Smith's {stage} page key {key} must exist in {language}.");
            }
        }
        // ENC-218: Act 1 early question (3 pages: A -> B Sympathy / C Decline)
        WesternJourneyState earlyAcceptJourney = earlyGraph.Start(SmithSympathyState.SourceNodeId);
        earlyAcceptJourney.RouteId = "SYMPATHY_AND_PUBLIC_ACTION";
        earlyAcceptJourney.RouteRules = true;
        var earlyAccept = SmithSympathyState.CreateActOneQuestion("SMITH_SYMPATHY:EARLY:1");
        Check(earlyAccept.IsEarlyQuestion
              && SmithSympathyFlow.Options(earlyAccept).SequenceEqual(
                  [SmithSympathyAction.SympathyOrder, SmithSympathyAction.PreserveArrangement]),
            "Act 1 Smith question must expose only the two early options (B Sympathy / C Decline).");
        Check(SmithSympathyFlow.TryPrepare(earlyAccept, SmithSympathyAction.SympathyOrder)
              && SmithSympathyFlow.TryCommitPending(earlyAccept, earlyAcceptJourney, earlyGraph)
              && earlyAccept.EdgeCommitted
              && earlyAcceptJourney.CompletedEdgeIds.Contains(SmithSympathyState.EarlyQuestionEdgeId)
              && earlyAcceptJourney.CurrentNodeId == SmithSympathyState.AdoptedNodeId
              && earlyAcceptJourney.ResolvedQuestionActs.Contains(1),
            "Act 1 early accept must commit WESTERN_EDGE_174 and advance to Adam Smith.");
        Check(SmithSympathyFlow.TryPrepare(earlyAccept, SmithSympathyAction.Leave)
              && SmithSympathyFlow.TryCommitPending(earlyAccept, earlyAcceptJourney, earlyGraph)
              && earlyAccept.Closed
              && SmithSympathyFlow.DescriptionKey(earlyAccept) == "ACT1_B_RESULT",
            "Act 1 early accept must close on ACT1_B_RESULT.");
        Check(earlyAcceptJourney.TurnedAct == 1,
            "Act 1 early Smith accept must record TurnedAct = 1 for Act 2 Mill handover.");
        earlyAcceptJourney.LastFixedAct = 2;
        Check(earlyGraph.GetEligibleEdges(earlyAcceptJourney, "Fixed").Any(e => e.EdgeId == "WESTERN_EDGE_175"),
            "After Act 1 early Smith accept, Act 2 fixed must hand over to Mill via WESTERN_EDGE_175.");

        WesternJourneyState earlyDeclineJourney = earlyGraph.Start(SmithSympathyState.SourceNodeId);
        earlyDeclineJourney.RouteId = "SYMPATHY_AND_PUBLIC_ACTION";
        earlyDeclineJourney.RouteRules = true;
        var earlyDecline = SmithSympathyState.CreateActOneQuestion("SMITH_SYMPATHY:EARLY:2");
        Check(SmithSympathyFlow.TryPrepare(earlyDecline, SmithSympathyAction.PreserveArrangement)
              && SmithSympathyFlow.TryCommitPending(earlyDecline, earlyDeclineJourney, earlyGraph)
              && earlyDecline.FixedDeclined
              && earlyDeclineJourney.CurrentNodeId == SmithSympathyState.SourceNodeId
              && earlyDeclineJourney.ResolvedQuestionActs.Contains(1),
            "Act 1 early decline must keep Plato node and mark Act 1 question resolved.");
        Check(SmithSympathyFlow.TryPrepare(earlyDecline, SmithSympathyAction.Leave)
              && SmithSympathyFlow.TryCommitPending(earlyDecline, earlyDeclineJourney, earlyGraph)
              && earlyDecline.Closed
              && SmithSympathyFlow.DescriptionKey(earlyDecline) == "ACT1_C_RESULT",
            "Act 1 early decline must close on ACT1_C_RESULT.");

        // Trigger policy: Division seal (HasExchangeSeal == false) must never trigger Adam Smith
        SmithSympathyTriggerContext wrongSealContext = new(
            true, true, true, 0, true, 1, SmithSympathyState.SourceNodeId, 1,
            true, false, false, false, false, true, RouteAct: 1, IsEarlyQuestion: true, HasExchangeSeal: false);
        Check(!SmithSympathyTriggerPolicy.ShouldInsert(wrongSealContext),
            "Adam Smith must not trigger without the Exchange variant of Civic Seal.");
    }
}
