using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class RussellAnalysisPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        RussellAnalysisState? saved = shared.RussellAnalysis;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !RussellAnalysisFlow.IsRouteConsistent(saved, journey)) return null;
        RussellAnalysis? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        RussellAnalysisState? saved = shared.RussellAnalysis;
        RussellAnalysis? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-233: Redesigned Act 2 fixed Russell (after Act 1 Frege B) & Act 3 fixed Russell (after Act 2 Frege B/C or Ockham).
        if (FixedEntryScope.Active && journey is not null && shared.FregeSense is { IsRedesigned: true, Closed: true, Adopted: true } frege)
        {
            var player = run.Players[0];
            if (run.CurrentActIndex == 1 && frege.ActIndex == 1
                && player.GetRelicById(ModelDb.GetId<FregeTwinStarTag>()) is not null)
            {
                var act2 = saved ?? RussellAnalysisState.CreateRedesignedAt($"RUSSELL_ANALYSIS:{run.Rng.Seed}:2", 2);
                if (!RussellAnalysisFlow.IsRouteConsistent(act2, journey)) return null;
                shared.RussellAnalysis = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Russell.");
                return canonical;
            }
            if (run.CurrentActIndex == 2 && frege.ActIndex == 2)
            {
                bool hasEligibleRelic = player.GetRelicById(ModelDb.GetId<FregeTwinStarTag>()) is not null
                    || player.GetRelicById(ModelDb.GetId<OckhamNameScraper>()) is not null
                    || player.GetRelicById(ModelDb.GetId<GorgiasSealedWaxStamp>()) is not null
                    || player.Relics.OfType<AristotleCategoryTablet>()
                        .Any(relic => relic.ResolveVariant() == AristotleTabletVariant.Reference);
                if (!hasEligibleRelic) return null;
                var act3 = saved ?? RussellAnalysisState.CreateRedesignedAt($"RUSSELL_ANALYSIS:{run.Rng.Seed}:3", 3);
                if (!RussellAnalysisFlow.IsRouteConsistent(act3, journey)) return null;
                shared.RussellAnalysis = act3;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Russell.");
                return canonical;
            }
            return null;
        }
        if (shared.FregeSense is { IsRedesigned: true }) return null;

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "BERTRAND_RUSSELL" ? 2
                : route.ActThreeFigure == "BERTRAND_RUSSELL" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        if (journey is { TurnedAct: 1, RouteId: "FORMAL_LANGUAGE" }
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_183")) routeAct = 2;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == RussellAnalysisState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? RussellAnalysisState.CompletionEdgeId
            : RussellAnalysisState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        RussellAnalysisTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, RussellAnalysisState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && RussellAnalysisFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!RussellAnalysisTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? RussellAnalysisState.CreateAt($"RUSSELL_ANALYSIS:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !RussellAnalysisFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.RussellAnalysis = candidate;
        Log.Info("[STS2Philosophers] Presenting Russell's analysis room.");
        return canonical;
    }

    private static RussellAnalysis? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<RussellAnalysis>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] RussellAnalysis is unavailable: {exception}");
            return null;
        }
    }
}
