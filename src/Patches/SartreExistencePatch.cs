using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class SartreExistencePatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        SartreExistenceState? saved = shared.SartreExistence;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !SartreExistenceFlow.IsRouteConsistent(saved, journey)) return null;
        SartreExistence? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        SartreExistenceState? saved = shared.SartreExistence;
        SartreExistence? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-236: Redesigned Act 2 fixed Sartre (after Act 1 ? Kierkegaard) and Act 3 fixed Sartre (after Act 2 Kierkegaard).
        if (fixedEntry && journey is not null)
        {
            if (run.CurrentActIndex == 1
                && shared.KierkegaardFaith is { IsRedesigned: true, EarlySwitchToSartreAct2: true, Closed: true }
                && run.Players[0].GetRelicById(ModelDb.GetId<KierkegaardBridgeVoucher>()) is not null)
            {
                var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                    ? saved
                    : SartreExistenceState.CreateRedesignedAct2($"SARTRE_EXISTENCE:{run.Rng.Seed}:2");
                if (!SartreExistenceFlow.IsRouteConsistent(act2, journey)) return null;
                shared.SartreExistence = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Sartre after Act 1 ? Kierkegaard.");
                return canonical;
            }
            if (run.CurrentActIndex == 2
                && shared.KierkegaardFaith is { IsRedesigned: true, OpensSartreAct3: true, Closed: true }
                && (run.Players[0].GetRelicById(ModelDb.GetId<KierkegaardBridgeVoucher>()) is not null
                    || run.Players[0].GetRelicById(ModelDb.GetId<SocratesBalanceWeight>()) is not null))
            {
                var act3 = saved is { IsRedesigned: true, ActIndex: 3 }
                    ? saved
                    : SartreExistenceState.CreateRedesignedAct3($"SARTRE_EXISTENCE:{run.Rng.Seed}:3");
                if (!SartreExistenceFlow.IsRouteConsistent(act3, journey)) return null;
                shared.SartreExistence = act3;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Sartre after Act 2 Kierkegaard.");
                return canonical;
            }
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "JEAN_PAUL_SARTRE" ? 2
                : route.ActThreeFigure == "JEAN_PAUL_SARTRE" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        if (journey is not null && run.CurrentActIndex == 1
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_158")) routeAct = 2;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == SartreExistenceState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? SartreExistenceState.CompletionEdgeId
            : SartreExistenceState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        SartreExistenceTriggerContext context = new(
            RunManager.Instance.IsInProgress, fixedEntry || NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, SartreExistenceState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && SartreExistenceFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!SartreExistenceTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? SartreExistenceState.CreateAt($"SARTRE_EXISTENCE:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !SartreExistenceFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.SartreExistence = candidate;
        Log.Info("[STS2Philosophers] Presenting Sartre's existence room.");
        return canonical;
    }

    private static SartreExistence? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<SartreExistence>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] SartreExistence is unavailable: {exception}");
            return null;
        }
    }
}
