using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class HusserlEpochePatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        HusserlEpocheState? saved = shared.HusserlEpoche;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !HusserlEpocheFlow.IsRouteConsistent(saved, journey)) return null;
        HusserlEpoche? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        HusserlEpocheState? saved = shared.HusserlEpoche;
        HusserlEpoche? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-232: Redesigned Act 3 fixed Husserl after Act 2 Hume Page C (holding HumeRouteLedger).
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && journey is not null
            && shared.HumeInduction is { IsRedesigned: true, OpensHusserlAct3: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<HumeRouteLedger>()) is not null)
        {
            var act3 = saved ?? HusserlEpocheState.CreateRedesignedAct3($"HUSSERL_EPOCHE:{run.Rng.Seed}:3");
            if (!HusserlEpocheFlow.IsRouteConsistent(act3, journey)) return null;
            shared.HusserlEpoche = act3;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Husserl after Act 2 Hume.");
            return canonical;
        }

        // ENC-232: Redesigned Act 1 ? Husserl and Act 2 fixed Husserl on Descartes Intuition branch.
        bool hasIntuitionLens = run.Players[0].Relics.OfType<DescartesThinkingLens>()
            .Any(relic => relic.ResolveVariant() == DescartesLensVariant.Intuition);
        if (hasIntuitionLens && journey is { TurnedAct: 0 })
        {
            if (!FixedEntryScope.Active && run.CurrentActIndex == 0)
            {
                var act1 = saved ?? HusserlEpocheState.CreateRedesignedAt($"HUSSERL_EPOCHE:{run.Rng.Seed}:1", 1);
                if (!HusserlEpocheFlow.IsRouteConsistent(act1, journey)) return null;
                shared.HusserlEpoche = act1;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 1 question Husserl.");
                return canonical;
            }
            if (FixedEntryScope.Active && run.CurrentActIndex == 1)
            {
                var act2 = saved ?? HusserlEpocheState.CreateRedesignedAt($"HUSSERL_EPOCHE:{run.Rng.Seed}:2", 2);
                if (!HusserlEpocheFlow.IsRouteConsistent(act2, journey)) return null;
                shared.HusserlEpoche = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Husserl.");
                return canonical;
            }
            return null;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "EDMUND_HUSSERL" ? 2
                : route.ActThreeFigure == "EDMUND_HUSSERL" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == HusserlEpocheState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? HusserlEpocheState.CompletionEdgeId
            : HusserlEpocheState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        HusserlEpocheTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, HusserlEpocheState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && HusserlEpocheFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct);
        if (!HusserlEpocheTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? HusserlEpocheState.CreateAt($"HUSSERL_EPOCHE:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : HusserlEpocheState.Create($"HUSSERL_EPOCHE:{run.Rng.Seed}:1"));
        if (journey is null || !HusserlEpocheFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.HusserlEpoche = candidate;
        Log.Info("[STS2Philosophers] Presenting HusserlEpoche room.");
        return canonical;
    }

    private static HusserlEpoche? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<HusserlEpoche>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] HusserlEpoche is unavailable: {exception}");
            return null;
        }
    }
}
