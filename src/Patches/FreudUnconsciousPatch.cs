using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class FreudUnconsciousPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        FreudUnconsciousState? saved = shared.FreudUnconscious;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !FreudUnconsciousFlow.IsRouteConsistent(saved, journey)) return null;
        FreudUnconscious? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        FreudUnconsciousState? saved = shared.FreudUnconscious;
        FreudUnconscious? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-232: Redesigned Act 1 ? Freud and Act 2 fixed Freud on Descartes Subtlety branch.
        bool hasSubtletyLens = run.Players[0].Relics.OfType<DescartesThinkingLens>()
            .Any(relic => relic.ResolveVariant() == DescartesLensVariant.Subtlety);
        if (hasSubtletyLens && journey is { TurnedAct: 0 })
        {
            if (!FixedEntryScope.Active && run.CurrentActIndex == 0)
            {
                var act1 = saved ?? FreudUnconsciousState.CreateRedesignedAt($"FREUD_UNCONSCIOUS:{run.Rng.Seed}:1", 1);
                if (!FreudUnconsciousFlow.IsRouteConsistent(act1, journey)) return null;
                shared.FreudUnconscious = act1;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 1 question Freud.");
                return canonical;
            }
            if (FixedEntryScope.Active && run.CurrentActIndex == 1)
            {
                var act2 = saved ?? FreudUnconsciousState.CreateRedesignedAt($"FREUD_UNCONSCIOUS:{run.Rng.Seed}:2", 2);
                if (!FreudUnconsciousFlow.IsRouteConsistent(act2, journey)) return null;
                shared.FreudUnconscious = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Freud.");
                return canonical;
            }
            return null;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "SIGMUND_FREUD" ? 2
                : route.ActThreeFigure == "SIGMUND_FREUD" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == FreudUnconsciousState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? FreudUnconsciousState.CompletionEdgeId
            : FreudUnconsciousState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        FreudUnconsciousTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsChosen(run, journey, graph,
                    FreudUnconsciousState.CompletionEdgeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && FreudUnconsciousFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct);
        if (!FreudUnconsciousTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? FreudUnconsciousState.CreateAt($"FREUD_UNCONSCIOUS:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : FreudUnconsciousState.Create($"FREUD_UNCONSCIOUS:{run.Rng.Seed}:1"));
        if (journey is null || !FreudUnconsciousFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.FreudUnconscious = candidate;
        Log.Info("[STS2Philosophers] Presenting Freud's unconscious question.");
        return canonical;
    }

    private static FreudUnconscious? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<FreudUnconscious>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] FreudUnconscious is unavailable: {exception}");
            return null;
        }
    }
}
