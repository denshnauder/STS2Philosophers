using STS2Philosophers;

internal static class ArendtBeginningChecks
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static PhilosophyRunState Reload(PhilosophyRunState shared) =>
        PhilosophyRunStateCodec.Decode(PhilosophyRunStateCodec.Encode(shared));

    private static PhilosophyRunState Fixture(WesternRouteGraph graph, string required = ArendtBeginningState.MillRequiredEdgeId)
    {
        string source = ArendtBeginningFlow.SourceNodeIdOf(required);
        WesternJourneyState journey = graph.Start(WollstonecraftAdmissionState.SourceNodeId);
        journey.CurrentNodeId = source;
        journey.LastFixedAct = 2;
        journey.RouteId = required == ArendtBeginningState.FoucaultRequiredEdgeId
            ? "GENEALOGY_AND_POWER" : "SYMPATHY_AND_PUBLIC_ACTION";
        journey.RouteRules = true;
        ((HashSet<string>)journey.CompletedEdgeIds).Add(required);
        return new PhilosophyRunState
        {
            WesternJourney = journey,
            ArendtBeginning = ArendtBeginningState.Create("ARENDT_BEGINNING:TEST:3", required),
        };
    }

    private static PhilosophyRunState Commit(PhilosophyRunState shared, WesternRouteGraph graph,
        ArendtBeginningAction action)
    {
        Check(ArendtBeginningFlow.TryPrepare(shared.ArendtBeginning!, action), $"Prepare {action}.");
        shared = Reload(shared);
        Check(ArendtBeginningFlow.TryCommitPending(shared.ArendtBeginning!, shared.WesternJourney!, graph),
            $"Commit {action}.");
        shared = Reload(shared);
        Check(ArendtBeginningFlow.IsRouteConsistent(shared.ArendtBeginning!, shared.WesternJourney!),
            "Arendt survives reload.");
        return shared;
    }

    public static void Run()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        Check(ArendtBeginningFlow.IsRouteConsistent(Fixture(graph).ArendtBeginning!,
            Fixture(graph).WesternJourney!), "Arendt opens at Mill after 175.");
        var foucault = Fixture(graph, ArendtBeginningState.FoucaultRequiredEdgeId);
        Check(ArendtBeginningFlow.IsRouteConsistent(foucault.ArendtBeginning!, foucault.WesternJourney!),
            "Arendt also opens at Foucault after 181.");

        // Whether anyone answers is fixed when the room opens.
        var answered = Fixture(graph).ArendtBeginning!.Answered;
        Check(Reload(Fixture(graph)).ArendtBeginning!.Answered == answered,
            "The answer must survive a reload unchanged.");
        Check(ArendtBeginningFlow.AnsweredOf("ARENDT_BEGINNING:A:3")
            == ArendtBeginningFlow.AnsweredOf("ARENDT_BEGINNING:A:3"),
            "The answer is a stable function of the instance id.");

        // Finishing alone earns supplies and begins nothing public.
        PhilosophyRunState alone = Commit(Fixture(graph), graph, ArendtBeginningAction.ObserveWaypoint);
        alone = Commit(alone, graph, ArendtBeginningAction.FinishAlone);
        Check(alone.ArendtBeginning!.Judgment == ArendtJudgment.Alone
            && alone.WesternJourney!.CompletedEdgeIds.Contains(ArendtBeginningState.MillCompletionEdgeId),
            "Finishing the tools alone enters Arendt's node and completes 176.");
        alone = Commit(alone, graph, ArendtBeginningAction.Leave);
        Check(alone.ArendtBeginning!.Closed, "Arendt closes after Leave.");

        // An unanswered invitation is recorded as an attempt, not as a success.
        PhilosophyRunState invited = Commit(Fixture(graph), graph, ArendtBeginningAction.ObserveWaypoint);
        invited = Commit(invited, graph, ArendtBeginningAction.InviteProposal);
        Check(invited.ArendtBeginning!.Judgment == ArendtJudgment.Invited
            && invited.WesternJourney!.CompletedEdgeIds.Contains(ArendtBeginningState.MillCompletionEdgeId),
            "Inviting a proposal enters the node whatever the others answer.");
        string key = ArendtBeginningFlow.DescriptionKey(invited.ArendtBeginning);
        Check(key == (invited.ArendtBeginning.Answered ? "RESULT_INVITED_RESPONDED" : "RESULT_INVITED_SILENT"),
            "The result must say whether anyone actually answered.");

        // Signing the standing order keeps the old arrangement.
        PhilosophyRunState signed = Commit(Fixture(graph), graph, ArendtBeginningAction.ObserveWaypoint);
        signed = Commit(signed, graph, ArendtBeginningAction.SignOrder);
        Check(signed.ArendtBeginning!.Judgment == ArendtJudgment.Signed
            && signed.WesternJourney!.CompletedEdgeIds.Contains(ArendtBeginningState.MillCompletionEdgeId),
            "Signing the order completes the room and records the risk.");

        PhilosophyRunState tampered = Fixture(graph);
        tampered.ArendtBeginning!.ConfirmedActions.Add(ArendtBeginningAction.InviteProposal);
        Check(!tampered.ArendtBeginning.IsUsable(), "An outcome without its recorded actions must be rejected.");
        Check(ArendtBeginningState.Create("ARENDT_BEGINNING:TEST:3", "WESTERN_EDGE_999").RequiredEdgeId
            == ArendtBeginningState.MillRequiredEdgeId,
            "An unknown line falls back to the Mill edge and is then rejected by the route check.");
        RunRedesignedEnc226Checks();
    }

    private static void RunRedesignedEnc226Checks()
    {
        // 1. ArendtBlankSeatState distinct-name deduplication & 3rd/5th thresholds
        var seat = new ArendtBlankSeatState();
        seat.ObservePlayedCard("STRIKE", out bool t3, out bool t5);
        Check(!t3 && !t5 && seat.DistinctCountThisTurn == 1, "1st distinct card.");
        seat.ObservePlayedCard("STRIKE", out t3, out t5);
        Check(!t3 && !t5 && seat.DistinctCountThisTurn == 1, "Duplicate name does not advance count.");
        seat.ObservePlayedCard("DEFEND", out t3, out t5);
        Check(!t3 && !t5 && seat.DistinctCountThisTurn == 2, "2nd distinct card.");
        seat.ObservePlayedCard("BASH", out t3, out t5);
        Check(t3 && !t5 && seat.DistinctCountThisTurn == 3, "3rd distinct card triggers Energy/Draw/Block.");
        seat.ObservePlayedCard("BASH", out t3, out t5);
        Check(!t3 && !t5, "Duplicate 3rd name does not retrigger.");
        seat.ObservePlayedCard("POMMEL", out t3, out t5);
        Check(!t3 && !t5 && seat.DistinctCountThisTurn == 4, "4th distinct card.");
        seat.ObservePlayedCard("SHRUG", out t3, out t5);
        Check(!t3 && t5 && seat.DistinctCountThisTurn == 5, "5th distinct card triggers hand upgrade.");
        seat.BeginTurn();
        Check(seat.DistinctCountThisTurn == 0 && !seat.ThirdRewardTriggered && !seat.FifthRewardTriggered,
            "Next turn clears distinct cards and triggers.");

        // 2. Redesigned Act 3 both openings & all 4 exits
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        foreach (ArendtOpeningSource source in new[] { ArendtOpeningSource.MillSmith, ArendtOpeningSource.Foucault })
        {
            var s = ArendtBeginningState.CreateRedesigned("ARENDT:ENC226:3", source);
            Check(ArendtBeginningFlow.DescriptionKey(s) == (source == ArendtOpeningSource.Foucault
                ? "STEPS_ROUND_SEAT_FOUCAULT" : "STEPS_ROUND_SEAT_MILL"),
                $"Opening key for {source}.");
            foreach (var (first, second, expectSeat) in new[]
            {
                (ArendtBeginningAction.StampCoRepairPact, ArendtBeginningAction.LaunchPublicInitiative, true),
                (ArendtBeginningAction.StampCoRepairPact, ArendtBeginningAction.BidFarewellFromPact, false),
                (ArendtBeginningAction.SignQuartermasterOrders, ArendtBeginningAction.MaintainStandingOrder, false),
                (ArendtBeginningAction.DeferToCouncil, ArendtBeginningAction.BidFarewellFromDispersed, false),
            })
            {
                WesternJourneyState journey = graph.Start(WollstonecraftAdmissionState.SourceNodeId);
                var run = new PhilosophyRunState
                {
                    WesternJourney = journey,
                    ArendtBeginning = ArendtBeginningState.CreateRedesigned("ARENDT:ENC226:3", source),
                };
                run = Commit(run, graph, first);
                run = Commit(run, graph, second);
                Check(run.ArendtBeginning!.IsRedesigned && run.ArendtBeginning.Closed
                    && run.ArendtBeginning.GrantsBlankSeat == expectSeat,
                    $"ENC-226 {source}/{second} GrantsBlankSeat={expectSeat}.");
            }
        }

        // 3. Bilingual event & relic checks
        foreach (string lang in new[] { "eng", "zhs" })
        {
            using var ev = System.Text.Json.JsonDocument.Parse(File.ReadAllText($"content/STS2Philosophers/localization/{lang}/events.json"));
            foreach (string k in new[]
            {
                "ARENDT_BEGINNING.pages.STEPS_ROUND_SEAT_MILL.description",
                "ARENDT_BEGINNING.pages.STEPS_ROUND_SEAT_FOUCAULT.description",
                "ARENDT_BEGINNING.pages.JOINT_WATCH_PACT.description",
                "ARENDT_BEGINNING.pages.ASSIGN_BY_ORDER.description",
                "ARENDT_BEGINNING.pages.DISPERSED_SEAT.description",
                "ARENDT_BEGINNING.pages.JOINT_WATCH_PACT.options.LAUNCH_PUBLIC_INITIATIVE.title",
                "ARENDT_BEGINNING.pages.JOINT_WATCH_PACT.options.LAUNCH_PUBLIC_INITIATIVE.description",
            }) Check(ev.RootElement.TryGetProperty(k, out var v) && !string.IsNullOrWhiteSpace(v.GetString()), $"{lang} missing {k}.");

            using var rel = System.Text.Json.JsonDocument.Parse(File.ReadAllText($"content/STS2Philosophers/localization/{lang}/relics.json"));
            foreach (string k in new[] { "title", "description", "flavor" })
                Check(rel.RootElement.TryGetProperty($"ARENDT_BLANK_SEAT.{k}", out var v) && !string.IsNullOrWhiteSpace(v.GetString()),
                    $"{lang} missing ARENDT_BLANK_SEAT.{k}.");
        }
    }
}
