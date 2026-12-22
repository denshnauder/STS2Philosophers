using STS2Philosophers;

internal static class RawlsPositionChecks
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static PhilosophyRunState Reload(PhilosophyRunState shared) =>
        PhilosophyRunStateCodec.Decode(PhilosophyRunStateCodec.Encode(shared));

    private static PhilosophyRunState Fixture(WesternRouteGraph graph, string required = RawlsPositionState.KantRequiredEdgeId)
    {
        string source = RawlsPositionFlow.SourceNodeIdOf(required);
        WesternJourneyState journey = graph.Start(WollstonecraftAdmissionState.SourceNodeId);
        journey.CurrentNodeId = source;
        journey.LastFixedAct = 2;
        journey.RouteId = required == RawlsPositionState.MillRequiredEdgeId
            ? "CONSEQUENCE_AND_FREEDOM" : "CHECKS_AND_JUSTICE";
        journey.RouteRules = true;
        ((HashSet<string>)journey.CompletedEdgeIds).Add(required);
        return new PhilosophyRunState
        {
            WesternJourney = journey,
            RawlsPosition = RawlsPositionState.Create("RAWLS_POSITION:TEST:3", required),
        };
    }

    private static PhilosophyRunState Commit(PhilosophyRunState shared, WesternRouteGraph graph,
        RawlsPositionAction action)
    {
        Check(RawlsPositionFlow.TryPrepare(shared.RawlsPosition!, action), $"Prepare {action}.");
        shared = Reload(shared);
        Check(RawlsPositionFlow.TryCommitPending(shared.RawlsPosition!, shared.WesternJourney!, graph),
            $"Commit {action}.");
        Check(!RawlsPositionFlow.TryCommitPending(shared.RawlsPosition!, shared.WesternJourney!, graph),
            "A confirmed Rawls action cannot replay.");
        shared = Reload(shared);
        Check(RawlsPositionFlow.IsRouteConsistent(shared.RawlsPosition!, shared.WesternJourney!),
            "Rawls survives reload.");
        return shared;
    }

    public static void Run()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        PhilosophyRunState shared = Fixture(graph);
        Check(RawlsPositionFlow.IsRouteConsistent(shared.RawlsPosition!, shared.WesternJourney!),
            "Rawls opens at Kant after 172.");
        Check(RawlsPositionFlow.IsRouteConsistent(Fixture(graph, RawlsPositionState.MillRequiredEdgeId).RawlsPosition!,
            Fixture(graph, RawlsPositionState.MillRequiredEdgeId).WesternJourney!),
            "Rawls also opens at Mill after 169.");

        // The draw is fixed when the room opens: a reload must not redraw it.
        var standing = shared.RawlsPosition!.Standing;
        Check(Reload(shared).RawlsPosition!.Standing == standing,
            "The standing must survive a reload unchanged.");
        Check(RawlsPositionFlow.StandingOf("RAWLS_POSITION:A:3") == RawlsPositionFlow.StandingOf("RAWLS_POSITION:A:3"),
            "The standing is a stable function of the instance id.");
        Check(Enum.IsDefined(standing), "The standing must be one of the three named ones.");

        // The rule is published before the standing is revealed to the player,
        // and the room only completes when the player acts on it.
        PhilosophyRunState published = Commit(shared, graph, RawlsPositionAction.DraftMinimum);
        Check(published.RawlsPosition!.Stage == RawlsPositionStage.RuleFrozen
            && published.RawlsPosition.Rule == RawlsRule.Minimum
            && !published.WesternJourney!.CompletedEdgeIds.Contains(RawlsPositionState.KantCompletionEdgeId),
            "Publishing the rule must not complete the room on its own.");

        PhilosophyRunState executed = Commit(published, graph, RawlsPositionAction.Execute);
        Check(executed.RawlsPosition!.Stage == RawlsPositionStage.ResultExecuted
            && executed.WesternJourney!.CompletedEdgeIds.Contains(RawlsPositionState.KantCompletionEdgeId),
            "Executing the published rule completes 173.");
        executed = Commit(executed, graph, RawlsPositionAction.Leave);
        Check(executed.RawlsPosition!.Closed, "Rawls closes after Leave.");

        // Reopening the scheme is paid work for everyone, and it is charged once.
        PhilosophyRunState amended = Commit(Fixture(graph), graph, RawlsPositionAction.DraftLottery);
        amended = Commit(amended, graph, RawlsPositionAction.AmendUniversally);
        Check(amended.RawlsPosition!.Cost == RawlsPositionState.AmendGoldCost
            && amended.WesternJourney!.CompletedEdgeIds.Contains(RawlsPositionState.KantCompletionEdgeId),
            "Reopening the scheme costs 25 gold and completes the room.");
        decimal gold = 100m;
        int charges = 0;
        var first = EventGoldCostProtocol.ApplyAsync(amended.RawlsPosition, () => (decimal?)gold,
            () => { gold -= amended.RawlsPosition.Cost; charges++; return Task.CompletedTask; },
            () => Task.FromResult(true)).GetAwaiter().GetResult();
        var second = EventGoldCostProtocol.ApplyAsync(amended.RawlsPosition, () => (decimal?)gold,
            () => { gold -= amended.RawlsPosition.Cost; charges++; return Task.CompletedTask; },
            () => Task.FromResult(true)).GetAwaiter().GetResult();
        Check(first == EventGoldCostOutcome.Settled && second == EventGoldCostOutcome.Settled
            && gold == 75m && charges == 1,
            "Reopening the scheme is charged exactly once and never twice on replay.");

        // Withdrawing spends the slot and writes nothing.
        PhilosophyRunState withdrawn = Commit(Fixture(graph), graph, RawlsPositionAction.DraftTotalDiscount);
        withdrawn = Commit(withdrawn, graph, RawlsPositionAction.Withdraw);
        Check(withdrawn.RawlsPosition!.FixedDeclined
            && withdrawn.WesternJourney!.DeclinedFixedActs.Contains(3)
            && !withdrawn.WesternJourney.CompletedEdgeIds.Contains(RawlsPositionState.KantCompletionEdgeId),
            "Withdrawing declines the act-three fixed slot and completes nothing.");

        // A tampered history is rejected; the record names the act it opened in.
        PhilosophyRunState tampered = Fixture(graph);
        tampered.RawlsPosition!.ConfirmedActions.Add(RawlsPositionAction.Execute);
        Check(!tampered.RawlsPosition.IsUsable(), "An outcome without its recorded actions must be rejected.");
        Check(RawlsPositionState.Create("RAWLS_POSITION:TEST:3", RawlsPositionState.KantRequiredEdgeId).ActIndex == 3,
            "Rawls's record names the act the room opens in.");
        Check(RawlsPositionState.Create("RAWLS_POSITION:TEST:3", "WESTERN_EDGE_999").RequiredEdgeId
            == RawlsPositionState.KantRequiredEdgeId,
            "An unknown line falls back to the Kant edge and is then rejected by the route check.");

        // ENC-231: Redesigned Version 2 flows (Kant & Mill openings, 4 pages, optional Veil Cloth)
        RunRedesignedChecks(graph);
        RunVeilClothStateChecks();
    }

    private static void RunRedesignedChecks(WesternRouteGraph graph)
    {
        // Kant opening -> Page A -> Page B -> GuaranteeMinimum (grants Veil Cloth)
        WesternJourneyState kantJourney = graph.Start(WollstonecraftAdmissionState.SourceNodeId);
        kantJourney.CurrentNodeId = "IMMANUEL_KANT__FREEDOM_AND_INSTITUTIONS__CORE";
        kantJourney.LastFixedAct = 2;
        kantJourney.RouteId = "CHECKS_AND_JUSTICE";
        kantJourney.RouteRules = true;
        ((HashSet<string>)kantJourney.CompletedEdgeIds).Add(RawlsPositionState.KantRequiredEdgeId);

        PhilosophyRunState kantRun = new()
        {
            WesternJourney = kantJourney,
            RawlsPosition = RawlsPositionState.CreateRedesigned(
                "RAWLS_POSITION:KANT:3", RawlsPositionState.KantRequiredEdgeId, RawlsOpeningSource.KantInstitutions),
        };
        Check(kantRun.RawlsPosition.IsRedesigned && kantRun.RawlsPosition.IsUsable(),
            "Redesigned Kant opening must be usable.");
        Check(RawlsPositionFlow.DescriptionKey(kantRun.RawlsPosition) == "BLIND_RATION_SACKS_KANT",
            "Kant opening must show Kant Page A description.");
        Check(RawlsPositionFlow.Options(kantRun.RawlsPosition.Stage).SequenceEqual([
                RawlsPositionAction.ChooseColdestParapet,
                RawlsPositionAction.ChooseDifferenceProviso,
                RawlsPositionAction.ChooseOpenDraw,
            ]),
            "Redesigned Page A must expose exactly B/C/D options.");

        kantRun = Commit(kantRun, graph, RawlsPositionAction.ChooseColdestParapet);
        Check(kantRun.RawlsPosition!.Stage == RawlsPositionStage.ColdestParapetFirst && !kantRun.RawlsPosition.Closed,
            "Choosing B enters ColdestParapetFirst.");
        Check(RawlsPositionFlow.Options(kantRun.RawlsPosition.Stage).SequenceEqual([
                RawlsPositionAction.GuaranteeMinimum,
                RawlsPositionAction.FarewellRedesigned,
            ]),
            "Page B must expose GuaranteeMinimum and FarewellRedesigned.");

        kantRun = Commit(kantRun, graph, RawlsPositionAction.GuaranteeMinimum);
        Check(kantRun.RawlsPosition!.Closed && kantRun.RawlsPosition.GrantsVeilCloth && kantRun.RawlsPosition.EdgeCommitted,
            "GuaranteeMinimum closes Rawls and grants Veil Cloth.");

        // Page B -> FarewellRedesigned (no Veil Cloth)
        PhilosophyRunState farewellB = new()
        {
            WesternJourney = graph.Start(WollstonecraftAdmissionState.SourceNodeId),
            RawlsPosition = RawlsPositionState.CreateRedesigned(
                "RAWLS_POSITION:FAREWELLB:3", RawlsPositionState.KantRequiredEdgeId, RawlsOpeningSource.KantInstitutions),
        };
        farewellB = Commit(farewellB, graph, RawlsPositionAction.ChooseColdestParapet);
        farewellB = Commit(farewellB, graph, RawlsPositionAction.FarewellRedesigned);
        Check(farewellB.RawlsPosition!.Closed && !farewellB.RawlsPosition.GrantsVeilCloth && farewellB.RawlsPosition.FixedDeclined,
            "Farewell from Page B closes Rawls without granting Veil Cloth.");

        // Mill opening -> Page A -> Page C -> RecordDistributionDifference (no Veil Cloth)
        WesternJourneyState millJourney = graph.Start(WollstonecraftAdmissionState.SourceNodeId);
        millJourney.CurrentNodeId = "JOHN_STUART_MILL__FREEDOM_AND_INSTITUTIONS__CORE";
        millJourney.LastFixedAct = 2;
        millJourney.RouteId = "CONSEQUENCE_AND_FREEDOM";
        ((HashSet<string>)millJourney.CompletedEdgeIds).Add(RawlsPositionState.EarlyMillRequiredEdgeId);

        PhilosophyRunState millRun = new()
        {
            WesternJourney = millJourney,
            RawlsPosition = RawlsPositionState.CreateRedesigned(
                "RAWLS_POSITION:MILL:3", RawlsPositionState.EarlyMillRequiredEdgeId, RawlsOpeningSource.MillBentham),
        };
        Check(RawlsPositionFlow.DescriptionKey(millRun.RawlsPosition) == "BLIND_RATION_SACKS_MILL",
            "Mill opening must show Mill Page A description.");
        millRun = Commit(millRun, graph, RawlsPositionAction.ChooseDifferenceProviso);
        Check(millRun.RawlsPosition!.Stage == RawlsPositionStage.DifferenceProviso,
            "Choosing C enters DifferenceProviso.");
        millRun = Commit(millRun, graph, RawlsPositionAction.RecordDistributionDifference);
        Check(millRun.RawlsPosition!.Closed && !millRun.RawlsPosition.GrantsVeilCloth && millRun.RawlsPosition.EdgeCommitted,
            "Page C closes Rawls without granting Veil Cloth.");

        // Page A -> Page D -> FarewellRedesigned (no Veil Cloth)
        PhilosophyRunState openDraw = new()
        {
            WesternJourney = graph.Start(WollstonecraftAdmissionState.SourceNodeId),
            RawlsPosition = RawlsPositionState.CreateRedesigned(
                "RAWLS_POSITION:OPENDRAW:3", RawlsPositionState.KantRequiredEdgeId, RawlsOpeningSource.KantInstitutions),
        };
        openDraw = Commit(openDraw, graph, RawlsPositionAction.ChooseOpenDraw);
        Check(openDraw.RawlsPosition!.Stage == RawlsPositionStage.OpenDrawRations,
            "Choosing D enters OpenDrawRations.");
        openDraw = Commit(openDraw, graph, RawlsPositionAction.FarewellRedesigned);
        Check(openDraw.RawlsPosition!.Closed && !openDraw.RawlsPosition.GrantsVeilCloth && openDraw.RawlsPosition.FixedDeclined,
            "Page D closes Rawls without granting Veil Cloth.");
    }

    private static void RunVeilClothStateChecks()
    {
        var cloth = new RawlsVeilClothState();
        cloth.BeginCombat();

        // Skip designation -> ResolvePostDraw returns None
        Check(cloth.ResolvePostDraw(wasDrawnNormally: false, costsX: false) == RawlsVeilResolution.None,
            "Skipping designation must resolve to None.");

        // Miss -> MissAddToHandAndBlock (no free play)
        cloth.BeginTurn();
        Check(cloth.TryRecordDesignation(), "Designation must succeed once per turn.");
        Check(!cloth.TryRecordDesignation(), "Second designation in same turn must fail.");
        Check(cloth.ResolvePostDraw(wasDrawnNormally: false, costsX: false) == RawlsVeilResolution.MissAddToHandAndBlock,
            "Missing designated card must trigger MissAddToHandAndBlock.");
        Check(!cloth.FreePlayPendingThisTurn && !cloth.TryConsumeFreePlay(),
            "Miss must not arm free play.");

        // Hit non-X -> HitFreeFirstPlay -> consumed once -> cannot consume twice -> reset at end of turn
        cloth.BeginTurn();
        Check(cloth.TryRecordDesignation(), "New turn allows designation.");
        Check(cloth.ResolvePostDraw(wasDrawnNormally: true, costsX: false) == RawlsVeilResolution.HitFreeFirstPlay,
            "Drawing designated non-X card must arm HitFreeFirstPlay.");
        Check(cloth.FreePlayPendingThisTurn && cloth.TryConsumeFreePlay(),
            "First play of designated card consumes free play.");
        Check(!cloth.FreePlayPendingThisTurn && !cloth.TryConsumeFreePlay(),
            "Second play of designated card in same turn is not free.");

        // Hit X-cost -> HitXCostNoDiscount
        cloth.BeginTurn();
        Check(cloth.TryRecordDesignation(), "New turn allows X-cost designation.");
        Check(cloth.ResolvePostDraw(wasDrawnNormally: true, costsX: true) == RawlsVeilResolution.HitXCostNoDiscount,
            "Drawing designated X-cost card must not discount cost.");
        Check(!cloth.FreePlayPendingThisTurn, "X-cost card must never arm free play.");

        // Unplayed free card resets at EndTurn
        cloth.BeginTurn();
        cloth.TryRecordDesignation();
        cloth.ResolvePostDraw(wasDrawnNormally: true, costsX: false);
        Check(cloth.FreePlayPendingThisTurn, "Free play armed before EndTurn.");
        cloth.EndTurn();
        Check(!cloth.FreePlayPendingThisTurn && !cloth.HasDesignatedThisTurn,
            "EndTurn must clear unplayed free play and turn state.");
    }
}
