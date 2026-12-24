using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class LeviStraussMythPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        LeviStraussMythState? saved = shared.LeviStraussMyth;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !LeviStraussMythFlow.IsRouteConsistent(saved, journey)) return null;
        LeviStraussMyth? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        LeviStraussMythState? saved = shared.LeviStraussMyth;
        LeviStraussMyth? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-233: Redesigned Act 2 fixed Levi-Strauss (after Act 1 Saussure B) & Act 3 fixed Levi-Strauss (after Act 2 Saussure B/C).
        if (FixedEntryScope.Active && journey is not null
            && shared.SaussureSign is { IsRedesigned: true, Closed: true, Adopted: true } saussure)
        {
            var player = run.Players[0];
            bool hasContrastType = player.GetRelicById(ModelDb.GetId<SaussureContrastType>()) is not null;
            bool hasContrastTablet = player.Relics.OfType<AristotleCategoryTablet>()
                .Any(relic => relic.ResolveVariant() == AristotleTabletVariant.Contrast);

            if (run.CurrentActIndex == 1 && saussure.ActIndex == 1 && hasContrastType)
            {
                var act2 = saved ?? LeviStraussMythState.CreateRedesignedAt($"LEVI_STRAUSS_MYTH:{run.Rng.Seed}:2", 2);
                if (!LeviStraussMythFlow.IsRouteConsistent(act2, journey)) return null;
                shared.LeviStraussMyth = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Levi-Strauss.");
                return canonical;
            }
            if (run.CurrentActIndex == 2 && saussure.ActIndex == 2 && (hasContrastType || hasContrastTablet))
            {
                var act3 = saved ?? LeviStraussMythState.CreateRedesignedAt($"LEVI_STRAUSS_MYTH:{run.Rng.Seed}:3", 3);
                if (!LeviStraussMythFlow.IsRouteConsistent(act3, journey)) return null;
                shared.LeviStraussMyth = act3;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Levi-Strauss.");
                return canonical;
            }
            return null;
        }
        if (shared.SaussureSign is { IsRedesigned: true }) return null;

        // Legacy path preserved below
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "CLAUDE_LEVI_STRAUSS" ? 2
                : route.ActThreeFigure == "CLAUDE_LEVI_STRAUSS" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        if (journey is { TurnedAct: 1, RouteId: "STRUCTURE_AND_EXCLUSION" }
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_186")) routeAct = 2;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == LeviStraussMythState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? LeviStraussMythState.CompletionEdgeId
            : LeviStraussMythState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        LeviStraussMythTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, LeviStraussMythState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && LeviStraussMythFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!LeviStraussMythTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? LeviStraussMythState.CreateAt($"LEVI_STRAUSS_MYTH:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !LeviStraussMythFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.LeviStraussMyth = candidate;
        Log.Info("[STS2Philosophers] Presenting Levi-Strauss myth room.");
        return canonical;
    }

    private static LeviStraussMyth? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<LeviStraussMyth>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] LeviStraussMyth is unavailable: {exception}");
            return null;
        }
    }
}
