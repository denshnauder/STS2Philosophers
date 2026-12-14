using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class SmithSympathyPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        SmithSympathyState? saved = shared.SmithSympathy;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !SmithSympathyFlow.IsRouteConsistent(saved, journey)) return null;
        SmithSympathy? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        SmithSympathyState? saved = shared.SmithSympathy;
        SmithSympathy? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        // Once Adam Smith has been resolved in Act 1 (accepted via WESTERN_EDGE_174 or declined),
        // never re-open Smith in Act 2 — Act 2 fixed hands directly over to Mill when accepted.
        if (saved is { Closed: true }
            || journey?.CompletedEdgeIds.Contains(SmithSympathyState.EarlyQuestionEdgeId) == true)
            return null;

        PlatoCivicSeal? seal = run.Players[0].Relics.OfType<PlatoCivicSeal>().SingleOrDefault();
        bool hasExchangeSeal = seal is not null && seal.ResolveVariant() == PlatoCivicSealVariant.Exchange;
        bool isSympathyRoute = string.Equals(journey?.RouteId, "SYMPATHY_AND_PUBLIC_ACTION", StringComparison.Ordinal);

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();

        // Act 1 map question on the Exchange (SYMPATHY_AND_PUBLIC_ACTION) line:
        // eligible only at real map question nodes (not at fixed act boundaries).
        if (!FixedEntryScope.Active && run.CurrentActIndex == 0 && isSympathyRoute)
        {
            bool earlyEdgeEligible = journey is not null
                && !journey.ResolvedQuestionActs.Contains(1)
                && graph.GetEligibleEdges(journey, "Question")
                    .Any(edge => edge.EdgeId == SmithSympathyState.EarlyQuestionEdgeId);
            SmithSympathyTriggerContext earlyContext = new(
                RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
                run.CurrentActIndex, true, 1, journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
                earlyEdgeEligible, saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
                saved is not null && journey is not null && SmithSympathyFlow.IsRouteConsistent(saved, journey),
                canonical is not null,
                RouteAct: 1, IsEarlyQuestion: true, HasExchangeSeal: hasExchangeSeal);
            if (!SmithSympathyTriggerPolicy.ShouldInsert(earlyContext)) return null;
            var earlyCandidate = saved ?? SmithSympathyState.CreateActOneQuestion(
                $"SMITH_SYMPATHY:{run.Rng.Seed}:1");
            if (journey is null || !SmithSympathyFlow.IsRouteConsistent(earlyCandidate, journey)) return null;
            shared.SmithSympathy = earlyCandidate;
            Log.Info("[STS2Philosophers] Presenting Smith's act-one sympathy question.");
            return canonical;
        }

        // Act 2 fixed (after Ancient) on SYMPATHY_AND_PUBLIC_ACTION, or legacy route-act placement.
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "ADAM_SMITH" ? 2
                : route.ActThreeFigure == "ADAM_SMITH" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        if (routeAct == 2 && !FixedEntryScope.Active) return null;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == SmithSympathyState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? SmithSympathyState.ActTwoFixedEdgeId
            : SmithSympathyState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        SmithSympathyTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, SmithSympathyState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && SmithSympathyFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct, IsEarlyQuestion: false, HasExchangeSeal: hasExchangeSeal);
        if (!SmithSympathyTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? SmithSympathyState.CreateAt($"SMITH_SYMPATHY:{run.Rng.Seed}:{routeAct}", routeAct, edgeId,
                SmithSympathyState.AdoptedNodeId, SmithSympathyState.SourceNodeId)
            : SmithSympathyState.Create($"SMITH_SYMPATHY:{run.Rng.Seed}:1"));
        if (journey is null || !SmithSympathyFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.SmithSympathy = candidate;
        Log.Info("[STS2Philosophers] Presenting Smith's sympathy event.");
        return canonical;
    }

    private static SmithSympathy? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<SmithSympathy>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] SmithSympathy is unavailable: {exception}");
            return null;
        }
    }
}
