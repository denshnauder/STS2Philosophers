using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class BenthamUtilityPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        BenthamUtilityState? saved = shared.BenthamUtility;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !BenthamUtilityFlow.IsRouteConsistent(saved, journey)) return null;
        BenthamUtility? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        BenthamUtilityState? saved = shared.BenthamUtility;
        BenthamUtility? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-236: Redesigned Bentham Act 1 ? (early) and Act 2 fixed after Socrates Weigh weight.
        if (journey is { TurnedAct: 0 }
            && run.Players[0].GetRelicById(ModelDb.GetId<SocratesBalanceWeight>()) is SocratesBalanceWeight weight
            && weight.ResolveVariant() == SocratesWeightVariant.Weigh)
        {
            if (!fixedEntry && run.CurrentActIndex == 0
                && shared.ProtagorasSharedDeliberation is not { IsRedesigned: true, Closed: true })
            {
                var act1 = saved is { IsRedesigned: true, ActIndex: 1 }
                    ? saved
                    : BenthamUtilityState.CreateRedesignedAct1($"BENTHAM_UTILITY:{run.Rng.Seed}:1");
                if (!BenthamUtilityFlow.IsRouteConsistent(act1, journey)) return null;
                shared.BenthamUtility = act1;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 1 ? Bentham.");
                return canonical;
            }
            if (fixedEntry && run.CurrentActIndex == 1
                && saved is not { IsRedesigned: true, ActIndex: 1 }
                && shared.ProtagorasSharedDeliberation is not { IsRedesigned: true, SwitchedToPlato: true }
                && shared.ProtagorasSharedDeliberation is not { IsRedesigned: true, DeclinedLine: true }
                && run.Players[0].GetRelicById(ModelDb.GetId<ProtagorasDualCounter>()) is null)
            {
                var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                    ? saved
                    : BenthamUtilityState.CreateRedesignedAct2($"BENTHAM_UTILITY:{run.Rng.Seed}:2");
                if (!BenthamUtilityFlow.IsRouteConsistent(act2, journey)) return null;
                shared.BenthamUtility = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Bentham.");
                return canonical;
            }
            return null;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "JEREMY_BENTHAM" ? 2
                : route.ActThreeFigure == "JEREMY_BENTHAM" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        bool early = journey?.CurrentNodeId == BenthamUtilityState.AdoptedNodeId;
        string? targetNodeId = null;
        string? roomSourceNodeId = null;
        string edgeId;
        if (routeAct >= 2 && early)
        {
            WesternGraphEdge[] forwardEdges = graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.FromNodeId == BenthamUtilityState.AdoptedNodeId)
                .ToArray();
            WesternGraphEdge? forward = forwardEdges.FirstOrDefault(edge =>
                    edge.RouteIds?.Contains(journey!.RouteId) == true)
                ?? forwardEdges.FirstOrDefault();
            edgeId = forward?.EdgeId ?? BenthamUtilityState.CompletionEdgeId;
            targetNodeId = forward?.ToNodeId ?? BenthamUtilityState.AdoptedNodeId;
            roomSourceNodeId = BenthamUtilityState.AdoptedNodeId;
        }
        else
        {
            edgeId = routeAct >= 2
                ? graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.Act == routeAct && edge.ToNodeId == BenthamUtilityState.AdoptedNodeId)
                    .Select(edge => edge.EdgeId).FirstOrDefault()
                    ?? BenthamUtilityState.CompletionEdgeId
                : BenthamUtilityState.CompletionEdgeId;
            targetNodeId = BenthamUtilityState.AdoptedNodeId;
            roomSourceNodeId = BenthamUtilityState.SourceNodeId;
        }
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        BenthamUtilityTriggerContext context = new(
            RunManager.Instance.IsInProgress, fixedEntry || NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsChosen(run, journey, graph,
                    BenthamUtilityState.CompletionEdgeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && BenthamUtilityFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct);
        if (!BenthamUtilityTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? BenthamUtilityState.CreateAt($"BENTHAM_UTILITY:{run.Rng.Seed}:{routeAct}", routeAct, edgeId,
                targetNodeId, roomSourceNodeId)
            : BenthamUtilityState.Create($"BENTHAM_UTILITY:{run.Rng.Seed}:1"));
        if (journey is null || !BenthamUtilityFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.BenthamUtility = candidate;
        Log.Info("[STS2Philosophers] Presenting Bentham's utility room.");
        return canonical;
    }

    private static BenthamUtility? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<BenthamUtility>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] BenthamUtility is unavailable: {exception}");
            return null;
        }
    }
}
