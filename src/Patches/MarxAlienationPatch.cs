using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class MarxAlienationPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        MarxAlienationState? saved = shared.MarxAlienation;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !MarxAlienationFlow.IsRouteConsistent(saved, journey)) return null;
        MarxAlienation? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        MarxAlienationState? saved = shared.MarxAlienation;
        MarxAlienation? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-234: Redesigned Rousseau Labor line (Act 1 ? and Act 2 fixed).
        RousseauUncarvedStone? stone = run.Players[0].GetRelicById(ModelDb.GetId<RousseauUncarvedStone>()) as RousseauUncarvedStone;
        if (stone is not null && stone.ResolveVariant() != RousseauStoneVariant.None && journey is { TurnedAct: 0 })
        {
            if (stone.ResolveVariant() != RousseauStoneVariant.Labor || journey is null)
                return null;

            if (!FixedEntryScope.Active && run.CurrentActIndex == 0)
            {
                var act1 = saved is { IsRedesigned: true, ActIndex: 1 }
                    ? saved
                    : MarxAlienationState.CreateRedesignedAct1($"MARX_ALIENATION:{run.Rng.Seed}:1");
                if (!MarxAlienationFlow.IsRouteConsistent(act1, journey)) return null;
                shared.MarxAlienation = act1;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 1 ? Marx.");
                return canonical;
            }

            if (FixedEntryScope.Active && run.CurrentActIndex == 1)
            {
                var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                    ? saved
                    : MarxAlienationState.CreateRedesignedAct2($"MARX_ALIENATION:{run.Rng.Seed}:2");
                if (!MarxAlienationFlow.IsRouteConsistent(act2, journey)) return null;
                shared.MarxAlienation = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Marx.");
                return canonical;
            }

            return null;
        }

        // ENC-232: Redesigned Act 3 fixed Marx after Act 2 Hegel (holding HegelMutualHammerMark or KantCityGateRule).
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && journey is not null
            && shared.HegelRecognition is { IsRedesigned: true, ActIndex: 2, Closed: true, EdgeCommitted: true }
            && (run.Players[0].GetRelicById(ModelDb.GetId<HegelMutualHammerMark>()) is not null
                || run.Players[0].GetRelicById(ModelDb.GetId<KantCityGateRule>()) is not null))
        {
            var act3 = saved ?? MarxAlienationState.CreateRedesignedAct3($"MARX_ALIENATION:{run.Rng.Seed}:3");
            if (!MarxAlienationFlow.IsRouteConsistent(act3, journey)) return null;
            shared.MarxAlienation = act3;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Marx after Act 2 Hegel.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "KARL_MARX" ? 2
                : route.ActThreeFigure == "KARL_MARX" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        // A line can reach Marx through a handover its route table does not
        // name: the early Kant/Hegel line ends on Hegel, and 155 is the actual
        // third-act fixed edge to Marx. The graph, not the route's figure
        // column, is the authority for a fixed handover that is already legal.
        if (journey is not null)
        {
            int currentAct = run.CurrentActIndex + 1;
            int handoverAct = graph.GetEligibleEdges(journey, "Fixed")
                .Where(edge => edge.Act == currentAct && edge.ToNodeId == MarxAlienationState.AdoptedNodeId)
                .Select(edge => edge.Act).DefaultIfEmpty(0).First();
            if (handoverAct > routeAct) routeAct = handoverAct;
        }
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == MarxAlienationState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? MarxAlienationState.CompletionEdgeId
            : MarxAlienationState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, routeAct >= 2 ? "Fixed" : "Question")
                .Any(edge => edge.EdgeId == edgeId);
        MarxAlienationTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            journey?.CompletedEdgeIds.Contains(MarxAlienationState.RequiredEdgeId) == true, edgeEligible,
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && MarxAlienationFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct);
        if (!MarxAlienationTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? MarxAlienationState.CreateAt($"MARX_ALIENATION:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : MarxAlienationState.Create($"MARX_ALIENATION:{run.Rng.Seed}:3"));
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            candidate.FixedMode = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !MarxAlienationFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.MarxAlienation = candidate;
        Log.Info("[STS2Philosophers] Presenting Marx's alienation question.");
        return canonical;
    }

    private static MarxAlienation? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<MarxAlienation>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] MarxAlienation is unavailable: {exception}");
            return null;
        }
    }
}
