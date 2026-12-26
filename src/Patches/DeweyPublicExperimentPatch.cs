using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class DeweyPublicExperimentPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        DeweyPublicExperimentState? saved = shared.DeweyPublicExperiment;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !DeweyPublicExperimentFlow.IsRouteConsistent(saved, journey)) return null;
        DeweyPublicExperiment? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        DeweyPublicExperimentState? saved = shared.DeweyPublicExperiment;
        DeweyPublicExperiment? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-236: Redesigned Act 3 fixed Dewey after Peirce v2 adoption.
        if (fixedEntry && run.CurrentActIndex == 2 && journey is not null
            && shared.PeirceInquiry is { IsRedesigned: true, Closed: true, Adopted: true }
            && (run.Players[0].GetRelicById(ModelDb.GetId<PeirceTestVial>()) is not null
                || run.Players[0].GetRelicById(ModelDb.GetId<JamesBridgePass>()) is not null
                || run.Players[0].GetRelicById(ModelDb.GetId<SocratesQuestionCup>()) is not null))
        {
            var redesigned = saved is { IsRedesigned: true }
                ? saved
                : DeweyPublicExperimentState.CreateRedesigned($"DEWEY_PUBLIC_EXPERIMENT:{run.Rng.Seed}:3");
            if (!DeweyPublicExperimentFlow.IsRouteConsistent(redesigned, journey)) return null;
            shared.DeweyPublicExperiment = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Dewey after Peirce.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "JOHN_DEWEY" ? 2
                : route.ActThreeFigure == "JOHN_DEWEY" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == DeweyPublicExperimentState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? DeweyPublicExperimentState.CompletionEdgeId
            : DeweyPublicExperimentState.CompletionEdgeId;
        bool edgeEligible = journey is not null && WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Question")
            .Any(edge => edge.EdgeId == DeweyPublicExperimentState.CompletionEdgeId);
        DeweyPublicExperimentTriggerContext context = new(
            RunManager.Instance.IsInProgress, fixedEntry || NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            journey is not null && (journey.CompletedEdgeIds.Contains(DeweyPublicExperimentState.RequiredEdgeId)
                || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_070")), edgeEligible,
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && DeweyPublicExperimentFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!DeweyPublicExperimentTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? DeweyPublicExperimentState.CreateAt($"DEWEY_PUBLIC_EXPERIMENT:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : DeweyPublicExperimentState.Create($"DEWEY_PUBLIC_EXPERIMENT:{run.Rng.Seed}:3"));
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !DeweyPublicExperimentFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.DeweyPublicExperiment = candidate;
        Log.Info("[STS2Philosophers] Presenting Dewey's public-experiment room.");
        return canonical;
    }

    private static DeweyPublicExperiment? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<DeweyPublicExperiment>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] DeweyPublicExperiment is unavailable: {exception}");
            return null;
        }
    }
}
