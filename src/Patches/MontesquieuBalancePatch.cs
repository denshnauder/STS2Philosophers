using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class MontesquieuBalancePatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        MontesquieuBalanceState? saved = shared.MontesquieuBalance;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !MontesquieuBalanceFlow.IsRouteConsistent(saved, journey)) return null;
        MontesquieuBalance? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        MontesquieuBalanceState? saved = shared.MontesquieuBalance;
        MontesquieuBalance? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;
        // If redesigned Zeno (ENC-219) branched to Marcus Aurelius (Page B) or Augustine (Page C),
        // Montesquieu must NOT appear in Act 1 '?' or Act 2 fixed.
        // Page D (OriginalLock) leaves Montesquieu eligible in Act 1 '?' and Act 2 fixed.
        if (shared.ZenoCivicChallenge is { IsRedesigned: true, Closed: true, Stage: ZenoCivicStage.PublicRule or ZenoCivicStage.ConditionalException })
            return null;

        PlatoCivicSeal? seal = run.Players[0].Relics.OfType<PlatoCivicSeal>().SingleOrDefault();
        bool hasDivisionSeal = seal is not null && seal.ResolveVariant() == PlatoCivicSealVariant.Division;
        bool isChecksRoute = string.Equals(journey?.RouteId, "CHECKS_AND_JUSTICE", StringComparison.Ordinal);

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();

        // Act 1 map question on the Division (CHECKS_AND_JUSTICE) line:
        // eligible only at real map question nodes (not at fixed act boundaries).
        if (!FixedEntryScope.Active && run.CurrentActIndex == 0 && isChecksRoute)
        {
            bool earlyEdgeEligible = journey is not null
                && !journey.ResolvedQuestionActs.Contains(1)
                && graph.GetEligibleEdges(journey, "Question")
                    .Any(edge => edge.EdgeId == MontesquieuBalanceState.EarlyQuestionEdgeId);
            MontesquieuBalanceTriggerContext earlyContext = new(
                RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
                run.CurrentActIndex, true, 1, journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
                earlyEdgeEligible, saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
                saved is not null && journey is not null && MontesquieuBalanceFlow.IsRouteConsistent(saved, journey),
                canonical is not null,
                RouteAct: 1, IsEarlyQuestion: true, HasDivisionSeal: hasDivisionSeal);
            if (!MontesquieuBalanceTriggerPolicy.ShouldInsert(earlyContext)) return null;
            var earlyCandidate = saved ?? MontesquieuBalanceState.CreateActOneQuestion(
                $"MONTESQUIEU_BALANCE:{run.Rng.Seed}:1");
            if (journey is null || !MontesquieuBalanceFlow.IsRouteConsistent(earlyCandidate, journey)) return null;
            shared.MontesquieuBalance = earlyCandidate;
            Log.Info("[STS2Philosophers] Presenting Montesquieu's act-one balance question.");
            return canonical;
        }

        // Act 2 fixed (after Ancient) on CHECKS_AND_JUSTICE, or legacy route-act placement.
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "MONTESQUIEU" ? 2
                : route.ActThreeFigure == "MONTESQUIEU" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        if (routeAct == 2 && !FixedEntryScope.Active) return null;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct
                    && edge.ToNodeId == MontesquieuBalanceState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? MontesquieuBalanceState.ActTwoFixedEdgeId
            : MontesquieuBalanceState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        MontesquieuBalanceTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, MontesquieuBalanceState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && MontesquieuBalanceFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct, IsEarlyQuestion: false, HasDivisionSeal: hasDivisionSeal);
        if (!MontesquieuBalanceTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? MontesquieuBalanceState.CreateAt($"MONTESQUIEU_BALANCE:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : MontesquieuBalanceState.Create($"MONTESQUIEU_BALANCE:{run.Rng.Seed}:1"));
        if (journey is null || !MontesquieuBalanceFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.MontesquieuBalance = candidate;
        Log.Info("[STS2Philosophers] Presenting Montesquieu's balance event.");
        return canonical;
    }

    private static MontesquieuBalance? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<MontesquieuBalance>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] MontesquieuBalance is unavailable: {exception}");
            return null;
        }
    }
}
